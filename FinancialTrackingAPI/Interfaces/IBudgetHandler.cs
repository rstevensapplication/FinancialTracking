using FinancialTrackingAPI.Models;
using FinancialTrackingAPI.Models.DTOs;

namespace FinancialTrackingAPI.Interfaces
{
    public interface IBudgetHandler
    {
        Task<List<ProjectedExpenseDto>> GetAsync(CancellationToken cancellationToken);
        Task<Guid> AddAsync(ProjectedExpenseDto dto, CancellationToken cancellationToken);
        Task UpdateAsync(ProjectedExpenseDto dto, CancellationToken cancellationToken);
        Task DeleteAsync(Guid id, CancellationToken cancellationToken);
        Task<Dictionary<BudgetCategory, List<string>>> GetCategoryNamesAsync(CancellationToken cancellationToken);

        Task<List<ProjectedExpenseDto>> GetSuggestedAsync(DateOnly start, DateOnly end, CancellationToken cancellationToken);
    }
}
