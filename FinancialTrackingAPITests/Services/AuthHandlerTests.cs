using FinancialTrackingAPI.Models.Database;
using FinancialTrackingAPI.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace FinancialTrackingAPITests.Services
{
    public class AuthHandlerTests : IDisposable
    {
        private readonly TestDatabase _db = new();
        private readonly PasswordHasher<User> _hasher = new();

        public void Dispose() => _db.Dispose();

        private AuthHandler CreateHandler(FinancialTrackingContext context) => new(NullLogger<AuthHandler>.Instance, context, _hasher);

        private async Task<User> SeedUserAsync(string username, string password, bool isActive = true)
        {
            var user = new User { Username = username, IsActive = isActive };
            user.PasswordHash = _hasher.HashPassword(user, password);
            using var context = _db.CreateContext();
            context.Users.Add(user);
            await context.SaveChangesAsync();
            return user;
        }


        [Fact]
        public async Task GetAsync_WithValidCredentials_ReturnsUser()
        {
            var seeded = await SeedUserAsync("me", "secret");
            await SeedUserAsync("other", "secret");

            using var context = _db.CreateContext();
            var user = await CreateHandler(context).GetAsync("me", "secret", CancellationToken.None);

            Assert.NotNull(user);
            Assert.Multiple(
                () => Assert.Equal(seeded.Id, user.Id),
                () => Assert.Equal("me", user.Username));
        }

        [Fact]
        public async Task GetAsync_WithWrongPassword_ReturnsNull()
        {
            await SeedUserAsync("me", "secret");

            using var context = _db.CreateContext();
            Assert.Null(await CreateHandler(context).GetAsync("me", "Secret", CancellationToken.None));
        }

        [Fact]
        public async Task GetAsync_WithUnknownUser_ReturnsNull()
        {
            await SeedUserAsync("me", "secret");

            using var context = _db.CreateContext();
            Assert.Null(await CreateHandler(context).GetAsync("someone", "secret", CancellationToken.None));
        }

        [Fact]
        public async Task GetAsync_WithInactiveUser_ReturnsNull()
        {
            await SeedUserAsync("me", "secret", isActive: false);

            using var context = _db.CreateContext();
            Assert.Null(await CreateHandler(context).GetAsync("me", "secret", CancellationToken.None));
        }

        [Fact]
        public async Task GetAsyncByUsername_WithKnownUser_ReturnsUser()
        {
            var seeded = await SeedUserAsync("me", "secret");
            await SeedUserAsync("other", "secret");

            using var context = _db.CreateContext();
            var user = await CreateHandler(context).GetAsync("me", CancellationToken.None);

            Assert.Equal(seeded.Id, user?.Id);
        }

        [Fact]
        public async Task GetAsyncByUsername_WithUnknownUser_ReturnsNull()
        {
            await SeedUserAsync("me", "secret");

            using var context = _db.CreateContext();
            Assert.Null(await CreateHandler(context).GetAsync("someone", CancellationToken.None));
        }

        [Fact]
        public async Task GetAsyncByUsername_WithInactiveUser_ReturnsUser()
        {
            var seeded = await SeedUserAsync("me", "secret", isActive: false);

            using var context = _db.CreateContext();
            var user = await CreateHandler(context).GetAsync("me", CancellationToken.None);

            Assert.NotNull(user);
            Assert.Multiple(
                () => Assert.Equal(seeded.Id, user.Id),
                () => Assert.False(user.IsActive));
        }

        [Fact]
        public async Task AddAsync_PersistsActiveUserWithHashedPassword()
        {
            Guid returnedId;
            using (var context = _db.CreateContext())
                returnedId = await CreateHandler(context).AddAsync("me", "secret", CancellationToken.None);

            using var assertContext = _db.CreateContext();
            var stored = Assert.Single(assertContext.Users);
            Assert.Multiple(
                () => Assert.NotEqual(Guid.Empty, returnedId),
                () => Assert.Equal(returnedId, stored.Id),
                () => Assert.Equal("me", stored.Username),
                () => Assert.True(stored.IsActive),
                () => Assert.NotEqual("secret", stored.PasswordHash),
                () => Assert.Equal(PasswordVerificationResult.Success, _hasher.VerifyHashedPassword(stored, stored.PasswordHash, "secret")));
        }

        [Fact]
        public async Task AddAsync_AddedUserCanLogIn()
        {
            Guid id;
            using (var context = _db.CreateContext())
                id = await CreateHandler(context).AddAsync("me", "secret", CancellationToken.None);

            using var assertContext = _db.CreateContext();
            var loggedIn = await CreateHandler(assertContext).GetAsync("me", "secret", CancellationToken.None);

            Assert.Equal(id, loggedIn?.Id);
        }

        [Fact]
        public async Task AddAsync_EachUserGetsDistinctId()
        {
            using var context = _db.CreateContext();
            var handler = CreateHandler(context);
            var first = await handler.AddAsync("me", "secret", CancellationToken.None);
            var second = await handler.AddAsync("other", "secret", CancellationToken.None);

            Assert.NotEqual(first, second);
        }

        [Fact]
        public async Task AddAsync_WithExistingUsername_ThrowsAndKeepsOriginal()
        {
            var seeded = await SeedUserAsync("me", "secret", isActive: false);

            using (var context = _db.CreateContext())
                await Assert.ThrowsAsync<DbUpdateException>(() => CreateHandler(context).AddAsync("me", "other", CancellationToken.None));

            using var assertContext = _db.CreateContext();
            var stored = Assert.Single(assertContext.Users);
            Assert.Equal(seeded.Id, stored.Id);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public async Task AddAsync_WithMissingUsername_Throws(string? username)
        {
            using var context = _db.CreateContext();
            await Assert.ThrowsAsync<ArgumentNullException>(() => CreateHandler(context).AddAsync(username!, "secret", CancellationToken.None));
            Assert.Empty(context.Users);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public async Task AddAsync_WithMissingPassword_Throws(string? password)
        {
            using var context = _db.CreateContext();
            await Assert.ThrowsAsync<ArgumentNullException>(() => CreateHandler(context).AddAsync("me", password!, CancellationToken.None));
            Assert.Empty(context.Users);
        }

        [Fact]
        public async Task UpdatePasswordAsync_ReplacesPassword()
        {
            var seeded = await SeedUserAsync("me", "old");

            using (var context = _db.CreateContext())
                await CreateHandler(context).UpdatePasswordAsync(seeded.Id, "new", CancellationToken.None);

            using var assertContext = _db.CreateContext();
            var handler = CreateHandler(assertContext);
            var withNewPassword = await handler.GetAsync("me", "new", CancellationToken.None);
            var withOldPassword = await handler.GetAsync("me", "old", CancellationToken.None);

            Assert.Multiple(
                () => Assert.Equal(seeded.Id, withNewPassword?.Id),
                () => Assert.Null(withOldPassword));
        }

        [Fact]
        public async Task UpdatePasswordAsync_StoresHashNotPlainText()
        {
            var seeded = await SeedUserAsync("me", "old");

            using (var context = _db.CreateContext())
                await CreateHandler(context).UpdatePasswordAsync(seeded.Id, "new-password", CancellationToken.None);

            using var assertContext = _db.CreateContext();
            var stored = Assert.Single(assertContext.Users);
            Assert.Multiple(
                () => Assert.NotEqual("new-password", stored.PasswordHash),
                () => Assert.NotEqual(seeded.PasswordHash, stored.PasswordHash));
        }

        [Fact]
        public async Task UpdatePasswordAsync_LeavesOtherUsersAlone()
        {
            var target = await SeedUserAsync("me", "old");
            var other = await SeedUserAsync("other", "other-secret");

            using (var context = _db.CreateContext())
                await CreateHandler(context).UpdatePasswordAsync(target.Id, "new", CancellationToken.None);

            using var assertContext = _db.CreateContext();
            var otherStored = await assertContext.Users.FindAsync(other.Id);
            Assert.Equal(other.PasswordHash, otherStored?.PasswordHash);
        }

        [Fact]
        public async Task UpdatePasswordAsync_WithUnknownId_ThrowsKeyNotFound()
        {
            await SeedUserAsync("me", "secret");

            using var context = _db.CreateContext();
            await Assert.ThrowsAsync<KeyNotFoundException>(
                () => CreateHandler(context).UpdatePasswordAsync(Guid.NewGuid(), "new", CancellationToken.None));
        }
    }
}
