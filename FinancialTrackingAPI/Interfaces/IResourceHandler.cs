using FinancialTrackingAPI.Models.DTOs;

namespace FinancialTrackingAPI.Interfaces
{
    public interface IResourceHandler
    {
        Task CheckInAsync(Guid id, decimal amount, CancellationToken cancellationToken);
        Task<List<ResourceStateDto>> GetCheckinReadyAsync(CancellationToken cancellationToken);
        Task<List<ResourceStateDto>> GetAllAsync(CancellationToken cancellationToken);
        Task<Guid> AddAsync(ResourceDto dto, CancellationToken cancellationToken);
        Task UpdateAsync(ResourceDto dto, CancellationToken cancellationToken);
        Task DeleteAsync(Guid id, CancellationToken cancellationToken);

    }
}
