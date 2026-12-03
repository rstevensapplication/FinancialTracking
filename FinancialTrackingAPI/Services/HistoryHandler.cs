using FinancialTrackingAPI.Interfaces;
using FinancialTrackingAPI.Models;
using FinancialTrackingAPI.Models.Database;
using FinancialTrackingAPI.Models.DTOs;
using Microsoft.EntityFrameworkCore;

namespace FinancialTrackingAPI.Services
{
    public class HistoryHandler : IHistoryHandler
    {
        private readonly IFinancialTrackingContext _context;
        public HistoryHandler(IFinancialTrackingContext context)
        {
            _context = context;
        }

        public async Task<List<CategoryHistoryDto>> GetAsync(DateOnly projectionDate, DateOnly start, DateOnly end, CancellationToken cancellationToken)
        {
            var today = DateTime.Today;
            var thisMonth = new DateOnly(today.Year, today.Month, 1);


            var trueStart = new DateOnly(start.Year, start.Month, 1);
            var trueEnd = new DateOnly(end.Year, end.Month, DateTime.DaysInMonth(end.Year, end.Month)); //must be last day of month to ensure at least one cycle
            var trueProjection = new DateOnly(projectionDate.Year, projectionDate.Month, 1);

            var monthCollection = new List<DateOnly>(); //must be used to build all the lists w/o reordering to keep count and index the same
            var cycleMonth = trueStart;
            while (cycleMonth < trueEnd)
            {
                monthCollection.Add(cycleMonth);
                cycleMonth = cycleMonth.AddMonths(1);
            }    

            var resources = await _context.Resources.Include(r => r.ResourceHistory).Where(x => x.ResourceHistory.Any()).ToListAsync(cancellationToken);
            var monthlyExpenses = await _context.Expenses
                .Where(e => e.EntryDate >= trueStart && e.EntryDate <= trueEnd && e.Category != BudgetCategory.Resource) //resources don't belong here
                .GroupBy(e => new {e.Category, e.Name, e.EntryDate.Year, e.EntryDate.Month})
                .Select(g => new { g.Key.Category, g.Key.Name, g.Key.Year, g.Key.Month, Cents = g.Sum(e => e.AmountCents) })
                .ToListAsync(cancellationToken);
            var monthlyBudget = await _context.Budget
                .Where(b => b.Category != BudgetCategory.Resource)
                .GroupBy(b => new { b.Category, b.Name })
                .Select(g => new { g.Key.Category, g.Key.Name, Cents = g.Sum(b => b.AmountCents)})
                .ToListAsync(cancellationToken);

            var ret = monthlyExpenses.GroupBy(e => e.Category).Select(grp =>
            {
                var dto = new CategoryHistoryDto() { Category = grp.Key };
                foreach (var nameGroup in grp.GroupBy(x => x.Name))
                {
                    var actualByName = new NameHistoryDto() { Name = nameGroup.Key, Actual = monthCollection.Select(x => new HistoryPointDto() { Date = x, Amount = x <= thisMonth ? 0 : null }).ToList() };
                    foreach (var dateGroup in nameGroup.GroupBy(x => new DateOnly(x.Year, x.Month, 1)))
                        actualByName.Actual.FirstOrDefault(x => x.Date == dateGroup.Key)?.Amount = dateGroup.Key <= thisMonth ? dateGroup.Sum(x => x.Cents / 100M) : null;
                    dto.ActualByName.Add(actualByName);
                }
                return dto;
            }).ToList();



            //add 0s for budgets w/o spending
            foreach (var grp in monthlyBudget.GroupBy(x => x.Category))
            {
                var categoryHistory = ret.FirstOrDefault(x => x.Category == grp.Key);
                if (categoryHistory == null)
                {
                    ret.Add(new()
                    {
                        Category = grp.Key,
                        Actual = monthCollection.Select(x => new HistoryPointDto { Date = x, Amount = x <= thisMonth ? 0 : null }).ToList(),
                        ActualByName = grp.Select(b => new NameHistoryDto()
                        {
                            Name = b.Name,
                            Actual = monthCollection.Select(x => new HistoryPointDto { Date = x, Amount = x <= thisMonth ? 0 : null }).ToList()
                        }).ToList()
                    });
                }
                else
                    foreach (var b in grp)
                    {
                        if (categoryHistory.ActualByName.Any(x => x.Name == b.Name)) continue;
                        categoryHistory.ActualByName.Add(new()
                        {
                            Name = b.Name,
                            Actual = monthCollection.Select(x => new HistoryPointDto { Date = x, Amount = x <= thisMonth ? 0 : null }).ToList()
                        });
                    }
            }



            if (resources.Any())
            {
                var resourceHistory = new CategoryHistoryDto() { Category = BudgetCategory.Resource };
                ret.Add(resourceHistory);
                foreach (var nameGroup in resources.GroupBy(r => r.Name))
                {
                    resourceHistory.ActualByName.Add(new()
                    {
                        Name = nameGroup.Key,
                        Actual = monthCollection.Select(x => new HistoryPointDto()
                        {
                            Date = x,
                            Amount = x > thisMonth ? 
                                null : 
                                nameGroup.Sum(g => g.ResourceHistory
                                    .Where(h => DateOnly.FromDateTime(h.CheckinDate) < x.AddMonths(1))
                                    .OrderByDescending(h => h.CheckinDate)
                                    .FirstOrDefault()?.AmountCents ?? 0) / 100M
                        }).ToList()
                    });
                }
            }

            foreach (var hist in ret)
                hist.Actual = hist.ActualByName.SelectMany(x => x.Actual).GroupBy(x => x.Date).Select(grp =>
                {
                    var items = grp.Where(x => x.Amount != null).ToList();
                    return new HistoryPointDto
                    {
                        Date = grp.Key,
                        Amount = items.Any() ? items.Sum(y => y.Amount) : null
                    };
                }).ToList();



            foreach (var categoryHistory in ret)
            {
                decimal? billProjection = null;
                for (int i = 0; i < monthCollection.Count; i++)
                {
                    if (monthCollection[i] <= trueProjection)
                        categoryHistory.Projected.Add(categoryHistory.Actual[i]);
                    else if (categoryHistory.Category == BudgetCategory.Resource)
                        categoryHistory.Projected.Add(new() 
                        { 
                            Date = monthCollection[i], 
                            Amount = 
                                (i == 0 ? 0 : categoryHistory.Projected.Last().Amount) 
                                + resources.Sum(r => r.IncomeCents / 100M)
                                - monthlyBudget.Sum(x => x.Cents) / 100M
                        });
                    else
                    {
                        if (billProjection == null)
                            billProjection = monthlyBudget.Where(x => x.Category == categoryHistory.Category).Sum(x => x.Cents) / 100M;
                        categoryHistory.Projected.Add(new() { Date = monthCollection[i], Amount = billProjection.Value });
                    }
                }

            }


            return ret;

        }
    }
}
