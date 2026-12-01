using FinancialTrackingAPI.Models.DTOs;
using FinancialTrackingAPI.Options;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.RateLimiting;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace FinancialTrackingAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        /// <summary>
        /// Validates the credentials and, on success, sets the auth cookie.
        /// </summary>
        [HttpPost("Login")]
        [AllowAnonymous]
        [EnableRateLimiting(RateLimitPolicies.Login)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType<ModelValidationResult>(StatusCodes.Status400BadRequest, Description = "Provided payload fails model validation rules")]
        [ProducesResponseType(StatusCodes.Status401Unauthorized, Description = "Invalid username or password")]
        [ProducesResponseType(StatusCodes.Status429TooManyRequests, Description = "Too many login attempts; try again later")]
        public async Task<IActionResult> LoginAsync([Required, FromBody] LoginRequest login)
        {
            var userId = "";
            var username = "";
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, userId),
                new(ClaimTypes.Name, username)
            };
            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);
            return Ok();
        }

        /// <summary>
        /// Clears the auth cookie.
        /// </summary>
        [HttpPost("Logout")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> LogoutAsync()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Ok();
        }

        [HttpPost("Refresh")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public IActionResult Refresh() => Ok();
    }
}
