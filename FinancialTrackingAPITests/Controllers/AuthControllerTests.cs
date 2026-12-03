using FinancialTrackingAPI.Controllers;
using FinancialTrackingAPI.Interfaces;
using FinancialTrackingAPI.Models.Database;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Net.Http.Headers;
using NSubstitute;
using System.Security.Claims;

namespace FinancialTrackingAPITests.Controllers
{
    public class AuthControllerTests
    {
        private readonly IAuthHandler _authHandler = Substitute.For<IAuthHandler>();
        private readonly IServiceProvider _services;
        private readonly AuthController _controller;

        public AuthControllerTests()
        {
            // needed so the tests use different contexts
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddDataProtection().UseEphemeralDataProtectionProvider();
            services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
                .AddCookie(options =>
                {
                    options.Cookie.HttpOnly = true;
                    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                    options.Cookie.SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Strict;
                    options.ExpireTimeSpan = TimeSpan.FromHours(2);
                    options.SlidingExpiration = true;
                });
            _services = services.BuildServiceProvider();

            _controller = new AuthController(_authHandler)
            {
                ControllerContext = new ControllerContext { HttpContext = NewHttpContext() }
            };
        }

        // Each request needs its own scope, as in the real pipeline; the auth handler is cached per scope.
        private HttpContext NewHttpContext() => new DefaultHttpContext { RequestServices = _services.CreateScope().ServiceProvider };

        [Fact]
        public async Task LoginAsync_WhenNoUserReturned_ReturnsUnauthorizedWithoutCookie()
        {
            _authHandler.GetAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns((User?)null);

            var result = await _controller.LoginAsync(new() { Username = "testuser", Password = "wrong" }, CancellationToken.None);

            Assert.Multiple(
                () => Assert.IsType<UnauthorizedResult>(result),
                () => Assert.Equal(0, _controller.Response.Headers.SetCookie.Count));
        }

        [Fact]
        public async Task LoginAsync_WhenValid_IssuesCookieThatAuthenticatesUser()
        {
            var user = new User { Id = Guid.NewGuid(), Username = "testuser", PasswordHash = "hash", IsActive = true };
            _authHandler.GetAsync("testuser", "secret", Arg.Any<CancellationToken>()).Returns(user);

            var result = await _controller.LoginAsync(new() { Username = "testuser", Password = "secret" }, CancellationToken.None);

            Assert.IsType<OkResult>(result);
            var cookie = SetCookieHeaderValue.Parse(Assert.Single(_controller.Response.Headers.SetCookie));

            // Send the cookie on a new request and confirm it authenticates as the same user.
            var nextRequest = NewHttpContext();
            nextRequest.Request.Headers.Cookie = $"{cookie.Name}={cookie.Value}";
            var auth = await nextRequest.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            Assert.Multiple(
                () => Assert.True(cookie.HttpOnly, "cookie should be HttpOnly"),
                () => Assert.True(cookie.Secure, "cookie should be Secure"),
                () => Assert.Equal(Microsoft.Net.Http.Headers.SameSiteMode.Strict, cookie.SameSite),
                () => Assert.True(auth.Succeeded, "cookie should authenticate the next request"),
                () => Assert.Equal(user.Id.ToString(), auth.Principal?.FindFirstValue(ClaimTypes.NameIdentifier)),
                () => Assert.Equal(user.Username, auth.Principal?.FindFirstValue(ClaimTypes.Name)));
        }

        [Fact]
        public async Task LogoutAsync_ExpiresCookie()
        {
            var result = await _controller.LogoutAsync(CancellationToken.None);

            Assert.IsType<OkResult>(result);
            var cookie = SetCookieHeaderValue.Parse(Assert.Single(_controller.Response.Headers.SetCookie));

            Assert.Multiple(
                () => Assert.Equal(CookieAuthenticationDefaults.CookiePrefix + CookieAuthenticationDefaults.AuthenticationScheme, cookie.Name.Value),
                () => Assert.True(cookie.Expires < DateTimeOffset.UtcNow, "cookie should already be expired"));
        }
    }
}
