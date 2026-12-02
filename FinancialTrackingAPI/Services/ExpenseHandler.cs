using FinancialTrackingAPI.Interfaces;
using FinancialTrackingAPI.Models;
using FinancialTrackingAPI.Models.Database;
using FinancialTrackingAPI.Models.DTOs;
using Microsoft.EntityFrameworkCore;

namespace FinancialTrackingAPI.Services
{
    public class ExpenseHandler : IExpenseHandler
    {
        private readonly IFinancialTrackingContext _context;

        public ExpenseHandler(IFinancialTrackingContext context)
        {
            _context = context;
        }

        public async Task ApplyAutomaticExpensesAsync(CancellationToken cancellationToken)
        {
            await using var tx = await _context.Database.BeginTransactionAsync(cancellationToken);

            var today = DateOnly.FromDateTime(DateTime.Today);
            //subscription list should only be a handful so optimization doesn't noticably impact performance, and doing the logic in-line makes it unreadable
            var potentiallyDue = await _context.Budget.Include(b => b.Expenses)
                .Where(b =>
                    b.Category == BudgetCategory.Subscription
                    && b.AutomaticApplicationDay != null
                    && (b.AutomaticApplicationStart == null || b.AutomaticApplicationStart.Value <= today))
                .ToListAsync(cancellationToken);

            foreach (var subscription in potentiallyDue)
            {
                var lastApplication = subscription.Expenses.OrderByDescending(x => x.EntryDate).FirstOrDefault()?.EntryDate;
                var nextApplication = GetNextApplication(lastApplication ?? subscription.AutomaticApplicationStart?.AddDays(-1), subscription.AutomaticApplicationDay!.Value, today);
                while (lastApplication != nextApplication && nextApplication <= today)
                {
                    if (subscription.AutomaticApplicationStart == null || nextApplication >= subscription.AutomaticApplicationStart.Value)
                        subscription.Expenses.Add(new()
                        {
                            Category = subscription.Category,
                            Name = subscription.Name,
                            Description = "Automatically applied subscription",
                            AmountCents = subscription.AmountCents,
                            EntryDate = nextApplication,
                        });
                    lastApplication = nextApplication;
                    nextApplication = GetNextApplication(nextApplication, subscription.AutomaticApplicationDay!.Value, today);
                }
            }

            await _context.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
        }

        private DateOnly GetNextApplication(DateOnly? previousApplication, int dayOfMonth, DateOnly today)
        {
            //handling it this way means that we could have multiple applications on the same month if one falls prior to the normal day
            //potentially desired behavior in the event of missed payments
            //seems the best course given the specificity of applying on specific days instead of to the month as a whole

            if (previousApplication == null)
            {
                var lastMonth = today.AddMonths(-1);
                if (dayOfMonth <= today.Day)
                    return new DateOnly(today.Year, today.Month, dayOfMonth);
                else if (dayOfMonth <= DateTime.DaysInMonth(lastMonth.Year, lastMonth.Month))
                    return new DateOnly(lastMonth.Year, lastMonth.Month, dayOfMonth);
                else
                    return new DateOnly(lastMonth.Year, lastMonth.Month, DateTime.DaysInMonth(lastMonth.Year, lastMonth.Month));
            }
            else
            {
                var prevApplication = previousApplication.Value; //just for simplifying the code
                if (dayOfMonth > prevApplication.Day && prevApplication.Day < DateTime.DaysInMonth(prevApplication.Year, prevApplication.Month))
                {
                    if (dayOfMonth <= DateTime.DaysInMonth(prevApplication.Year, prevApplication.Month))
                        return new DateOnly(prevApplication.Year, prevApplication.Month, dayOfMonth);
                    else
                        return new DateOnly(prevApplication.Year, prevApplication.Month, DateTime.DaysInMonth(prevApplication.Year, prevApplication.Month));
                }
                else
                {
                    var nextMonth = prevApplication.AddMonths(1);
                    if (dayOfMonth <= DateTime.DaysInMonth(nextMonth.Year, nextMonth.Month))
                        return new DateOnly(nextMonth.Year, nextMonth.Month, dayOfMonth);
                    else
                        return new DateOnly(nextMonth.Year, nextMonth.Month, DateTime.DaysInMonth(nextMonth.Year, nextMonth.Month));

                }
            }
        }

        public async Task<List<ExpenseEntryDto>> BulkAddAsync(List<ExpenseEntryDto> dtos, CancellationToken cancellationToken)
        {
            var newItems = dtos.Select(dto =>
            {
                var newItem = FromDto(dto);
                newItem.Id = Guid.Empty;
                return newItem;
            }).ToList();
            await _context.Expenses.AddRangeAsync(newItems, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
            return newItems.Select(ToDto).ToList();
        }

        public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
        {
            var existing = await _context.Expenses.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
            if (existing == null) throw new KeyNotFoundException("Unable to find specified id");
            _context.Expenses.Remove(existing);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<Dictionary<BudgetCategory, List<string>>> GetRecentCategoryNamesAsync(DateOnly start, CancellationToken cancellationToken)
            => (await _context.Expenses.Where(e => e.EntryDate >= start).ToListAsync(cancellationToken)).GroupBy(e => e.Category).ToDictionary(grp => grp.Key, grp => grp.Select(x => x.Name).Distinct().ToList());

        public async Task<List<ExpenseEntryDto>> SearchAsync(Guid? id, DateOnly? start, DateOnly? end, BudgetCategory? category, string? name, CancellationToken cancellationToken)
            => (await _context.Expenses.Where(e =>
                (id == null || e.Id == id)
                && (start == null || e.EntryDate >= start)
                && (end == null || e.EntryDate <= end)
                && (category == null || e.Category == category)
                && (name == null || e.Name == name)).ToListAsync(cancellationToken)).Select(ToDto).ToList();

        public async Task UpdateAsync(ExpenseEntryDto dto, CancellationToken cancellationToken)
        {
            var newTbl = FromDto(dto);
            var existing = await _context.Expenses.FirstOrDefaultAsync(e => e.Id == dto.Id, cancellationToken);
            if (existing == null) throw new KeyNotFoundException("Unable to find specified id");
            existing.Category = newTbl.Category;
            existing.Name = newTbl.Name;
            existing.Description = newTbl.Description;
            existing.EntryDate = newTbl.EntryDate;
            existing.AmountCents = newTbl.AmountCents;
            await _context.SaveChangesAsync(cancellationToken);
        }



        private ExpenseEntryDto ToDto(Expense tbl)
            => new()
            {
                Id = tbl.Id,
                Category = tbl.Category,
                Name = tbl.Name,
                Description = tbl.Description,
                EntryDate = tbl.EntryDate,
                Amount = tbl.AmountCents / 100M
            };

        private Expense FromDto(ExpenseEntryDto dto)
        {
            if (dto.Category == null) throw new ArgumentException("Category must not be null", nameof(dto.Category));
            if (dto.Amount == null) throw new ArgumentException("Amount must not be null", nameof(dto.Amount));
            if (decimal.Round(dto.Amount.Value, 2) != dto.Amount) throw new ArgumentException("Provided amount contains more than two decimal places", nameof(dto.Amount));
            if (dto.Amount! > long.MaxValue / 100M) throw new ArgumentException("Provided amount too large; unable to store", nameof(dto.Amount));
            return new()
            {
                Id = dto.Id,
                Category = dto.Category.Value,
                Name = dto.Name ?? string.Empty,
                Description = dto.Description ?? string.Empty,
                EntryDate = dto.EntryDate ?? DateOnly.FromDateTime(DateTime.Now),
                AmountCents = (long)(dto.Amount * 100)
            };
        }

    }
}
