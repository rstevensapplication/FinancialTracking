using FinancialTrackingAPI.Models;
using FinancialTrackingAPI.Models.DTOs;

namespace FinancialTrackingAPI.Interfaces
{
    public interface IExpenseHandler
    {
        Task<List<ExpenseEntryDto>> SearchAsync(Guid? id, DateOnly? start, DateOnly? end, BudgetCategory? category, string? name, CancellationToken cancellationToken);
        Task<List<ExpenseEntryDto>> BulkAddAsync(List<ExpenseEntryDto> dtos, CancellationToken cancellationToken);
        Task UpdateAsync(ExpenseEntryDto dto, CancellationToken cancellationToken);
        Task DeleteAsync(Guid id, CancellationToken cancellationToken);
        Task<Dictionary<BudgetCategory, List<string>>> GetRecentCategoryNamesAsync(DateOnly start, CancellationToken cancellationToken);

        /// <summary>
        /// applys any automatic expenses up to current date. must be thread safe
        /// </summary>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        Task ApplyAutomaticExpensesAsync(CancellationToken cancellationToken);

    }
}
