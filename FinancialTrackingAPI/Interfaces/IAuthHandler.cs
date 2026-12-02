using FinancialTrackingAPI.Models.Database;

namespace FinancialTrackingAPI.Interfaces
{
    public interface IAuthHandler
    {
        Task<User?> GetAsync(string username, CancellationToken cancellationToken);
        Task<User?> GetAsync(string username, string password, CancellationToken cancellationToken);
        Task<Guid> AddAsync(string username, string password, CancellationToken cancellationToken);
        Task UpdatePasswordAsync(Guid id, string password, CancellationToken cancellationToken);

    }
}
