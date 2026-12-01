using FinancialTrackingAPI.Controllers;
using FinancialTrackingAPI.Interfaces;
using FinancialTrackingAPI.Models.Database;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace FinancialTrackingAPI.Services
{
    public class AuthHandler : IAuthHandler
    {
        private readonly ILogger<AuthHandler> _logger;
        private readonly IFinancialTrackingContext _context;
        private readonly IPasswordHasher<User> _hasher;

        public AuthHandler(ILogger<AuthHandler> logger, IFinancialTrackingContext context, IPasswordHasher<User> hasher)
        {
            _logger = logger;
            _context = context;
            _hasher = hasher;
        }

        public async Task<Guid> AddAsync(User user, CancellationToken cancellation)
        {
            throw new NotImplementedException();
        }

        public async Task<User?> GetAsync(string username, string password, CancellationToken cancellationToken)
        {
            var user = await _context.Users.AsNoTracking().SingleOrDefaultAsync(u => u.IsActive && u.Username == username, cancellationToken);
            if (user == null)
            {
                _logger.LogWarning($"Unable to find active user with username '{username}'");
                return null;
            }
            var hashResult = _hasher.VerifyHashedPassword(user, user.PasswordHash, password);
            if (hashResult == PasswordVerificationResult.Failed)
            {
                _logger.LogWarning($"Invalid password provided for user {username}");
                return null;
            }
            return user;
        }

        public async Task UpdatePasswordAsync(Guid id, string password, CancellationToken cancellation)
        {
            throw new NotImplementedException();
        }
    }
}
