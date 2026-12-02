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

        public async Task<Guid> AddAsync(string username, string password, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(username)) throw new ArgumentNullException(nameof(username));
            if (string.IsNullOrEmpty(password)) throw new ArgumentNullException(nameof(password));
            var user = new User() { Username = username };
            user.PasswordHash = _hasher.HashPassword(user, password);
            _context.Users.Add(user);
            await _context.SaveChangesAsync(cancellationToken);
            return user.Id;
        }

        public async Task<User?> GetAsync(string username, CancellationToken cancellationToken)
            => await _context.Users.FirstOrDefaultAsync(u => u.Username == username, cancellationToken);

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

        public async Task UpdatePasswordAsync(Guid id, string password, CancellationToken cancellationToken)
        {
            var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
            if (existingUser == null) throw new KeyNotFoundException("Unable to find specified user");
            existingUser.PasswordHash = _hasher.HashPassword(existingUser, password);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}
