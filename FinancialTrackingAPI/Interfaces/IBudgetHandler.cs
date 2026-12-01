using FinancialTrackingAPI.Models;
using FinancialTrackingAPI.Models.DTOs;

namespace FinancialTrackingAPI.Interfaces
{
    public interface IBudgetHandler
    {
        /// <summary>
        /// gets payload from database and caches into memory for future writes
        /// </summary>
        /// <param name="id"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken);
        Task<List<ProjectedExpenseDto>> GetAsync(CancellationToken cancellationToken);
        Task<Guid> AddAsync(ProjectedExpenseDto dto, CancellationToken cancellationToken);
        Task UpdateAsync(ProjectedExpenseDto dto, CancellationToken cancellationToken);
        Task DeleteAsync(Guid id, CancellationToken cancellationToken);
        Task<Dictionary<BudgetCategory, List<string>>> GetCategoryNamesAsync(CancellationToken cancellationToken);
    }
}
