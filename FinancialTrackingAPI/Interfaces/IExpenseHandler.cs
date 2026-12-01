using FinancialTrackingAPI.Models;
using FinancialTrackingAPI.Models.DTOs;

namespace FinancialTrackingAPI.Interfaces
{
    public interface IExpenseHandler
    {
        /// <summary>
        /// makes round trip to db and caches item in memory for later writes
        /// </summary>
        /// <param name="id"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken);
        Task<List<ExpenseEntryDto>> SearchAsync(Guid? id, DateOnly? start, DateOnly? end, BudgetCategory? category, string? name, CancellationToken cancellationToken);
        Task<List<ExpenseEntryDto>> BulkAddAsync(List<ExpenseEntryDto> dtos, CancellationToken cancellationToken);
        Task UpdateAsync(ExpenseEntryDto dto, CancellationToken cancellationToken);
        Task DeleteAsync(Guid id, CancellationToken cancellationToken);
        Task<Dictionary<BudgetCategory, List<string>>> GetRecentCategoryNamesAsync(DateOnly start, CancellationToken cancellationToken);
        Task ApplyAutomaticExpensesAsync(CancellationToken cancellationToken);

    }
}
