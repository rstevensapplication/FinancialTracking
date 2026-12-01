using FinancialTrackingAPI.Models.DTOs;

namespace FinancialTrackingAPI.Interfaces
{
    public interface IHistoryHandler
    {
        Task<List<CategoryHistoryDto>> GetAsync(DateOnly projectionDate, DateOnly start, DateOnly end, CancellationToken cancellationToken);
    }
}
