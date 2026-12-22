using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using VisionBoard.Api.Configuration;
using VisionBoard.Api.DTOs;
using VisionBoard.Api.Services;

namespace VisionBoard.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IAuthService auth, IAntiforgery antiforgery, IWebHostEnvironment environment)
    : ControllerBase
{
    /// <summary>
    /// Issues an antiforgery token for the current identity. Tokens are bound to the signed-in user,
    /// so clients must call this again after login and after logout.
    /// </summary>
    [HttpGet("antiforgery")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult Antiforgery()
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        // Readable by JavaScript on purpose: the client echoes it in the X-XSRF-TOKEN header.
        // It is not a credential and is useless without the HttpOnly cookies.
        Response.Cookies.Append("XSRF-TOKEN", tokens.RequestToken!, new CookieOptions
        {
            HttpOnly = false,
            SameSite = SameSiteMode.Strict,
            Secure = Request.IsHttps || !environment.IsDevelopment(),
            Path = "/",
        });
        return NoContent();
    }

    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting(ServiceCollectionExtensions.AuthRateLimitPolicy)]
    [ProducesResponseType<CurrentUserResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken ct)
    {
        var result = await auth.RegisterAsync(request, ct);
        switch (result.Status)
        {
            case RegisterStatus.Created:
                return CreatedAtAction(nameof(Me), result.User);
            case RegisterStatus.Duplicate:
                // Does not say whether the email or the username is taken.
                return Problem(statusCode: StatusCodes.Status409Conflict,
                    title: "An account cannot be created with these details.");
            default:
                foreach (var code in result.ErrorCodes!)
                    ModelState.AddModelError(code.StartsWith("Password") ? "Password" : "", code);
                return ValidationProblem();
        }
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(ServiceCollectionExtensions.AuthRateLimitPolicy)]
    [ProducesResponseType<CurrentUserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Login(LoginRequest request) =>
        await auth.LoginAsync(request) is { } user
            ? Ok(user)
            : Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Incorrect login details.");

    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout()
    {
        await auth.LogoutAsync();
        return NoContent();
    }

    [HttpGet("me")]
    [ProducesResponseType<CurrentUserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Me() =>
        await auth.GetCurrentUserAsync(User) is { } user ? Ok(user) : Unauthorized();

    [HttpPut("me/language")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> SetLanguage(LanguageRequest request, CancellationToken ct)
    {
        await auth.SetLanguageAsync(Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!), request.Language, ct);
        return NoContent();
    }
}
