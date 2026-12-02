using FinancialTrackingAPI.Interfaces;
using FinancialTrackingAPI.Models;
using FinancialTrackingAPI.Models.Database;
using FinancialTrackingAPI.Models.DTOs;
using Microsoft.EntityFrameworkCore;

namespace FinancialTrackingAPI.Services
{
    public class BudgetHandler : IBudgetHandler
    {
        private readonly IFinancialTrackingContext _context;

        public BudgetHandler(IFinancialTrackingContext context)
        {
            _context = context;
        }

        public async Task<Guid> AddAsync(ProjectedExpenseDto dto, CancellationToken cancellationToken)
        {
            var tbl = FromDto(dto);
            tbl.Id = Guid.Empty;
            _context.Budget.Add(tbl);
            await _context.SaveChangesAsync(cancellationToken);
            return tbl.Id;
        }

        public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
        {
            var existing = await _context.Budget.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
            if (existing == null) throw new KeyNotFoundException("Unable to find specified id");
            _context.Budget.Remove(existing);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<List<ProjectedExpenseDto>> GetAsync(CancellationToken cancellationToken)
            => (await _context.Budget.ToListAsync(cancellationToken)).Select(ToDto).ToList();

        public async Task<Dictionary<BudgetCategory, List<string>>> GetCategoryNamesAsync(CancellationToken cancellationToken)
            => (await _context.Budget.ToListAsync(cancellationToken)).GroupBy(e => e.Category).ToDictionary(grp => grp.Key, grp => grp.Select(x => x.Name).Distinct().ToList());

        public async Task UpdateAsync(ProjectedExpenseDto dto, CancellationToken cancellationToken)
        {
            var newTbl = FromDto(dto);
            var existing = await _context.Budget.FirstOrDefaultAsync(e => e.Id == dto.Id, cancellationToken);
            if (existing == null) throw new KeyNotFoundException("Unable to find specified id");
            existing.Category = newTbl.Category;
            existing.Name = newTbl.Name;
            existing.AmountCents = newTbl.AmountCents;
            existing.AutomaticApplicationDay = newTbl.AutomaticApplicationDay;
            await _context.SaveChangesAsync(cancellationToken);
        }


        private ProjectedExpenseDto ToDto(BudgetedExpense tbl)
            => new()
            {
                Id = tbl.Id,
                Category = tbl.Category,
                Name = tbl.Name,
                Amount = tbl.AmountCents / 100M,
                AutomaticApplicationDay = tbl.AutomaticApplicationDay,
                AutomaticApplicationStart = tbl.AutomaticApplicationStart,
            };

        private BudgetedExpense FromDto(ProjectedExpenseDto dto)
        {
            if (dto.Category == null) throw new ArgumentException("Category must not be null", nameof(dto.Category));
            if (dto.Amount > long.MaxValue / 100M) throw new ArgumentException("Provided amount too large; unable to store", nameof(dto.Amount));
            if (decimal.Round(dto.Amount, 2) != dto.Amount) throw new ArgumentException("Provided amount contains more than two decimal places", nameof(dto.Amount));
            var automaticApplicationStart = dto.AutomaticApplicationStart ?? (dto.AutomaticApplicationDay != null ? DateOnly.FromDateTime(DateTime.Now) : null);
            return new()
            {
                Id = dto.Id,
                Category = dto.Category!.Value,
                Name = dto.Name,
                AmountCents = (long)(dto.Amount * 100),
                AutomaticApplicationDay = dto.AutomaticApplicationDay,
                AutomaticApplicationStart = automaticApplicationStart,
            };
        }


    }
}
