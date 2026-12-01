using FinancialTrackingAPI.Models.DTOs;

namespace FinancialTrackingAPI.Interfaces
{
    public interface IResourceHandler
    {
        /// <summary>
        /// makes round trip to db and caches objects in memory for later writes
        /// </summary>
        /// <param name="id"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken);
        Task CheckInAsync(Guid id, decimal amount, CancellationToken cancellationToken);
        Task<List<ResourceStateDto>> GetCheckinReadyAsync(CancellationToken cancellationToken);
        Task<List<ResourceStateDto>> GetAllAsync(CancellationToken cancellationToken);
        Task<Guid> AddAsync(ResourceDto dto, CancellationToken cancellationToken);
        Task UpdateAsync(ResourceDto dto, CancellationToken cancellationToken);
        Task DeleteAsync(Guid id, CancellationToken cancellation);

    }
}
