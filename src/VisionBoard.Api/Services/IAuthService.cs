using System.Security.Claims;
using VisionBoard.Api.DTOs;

namespace VisionBoard.Api.Services;

public enum RegisterStatus { Created, Duplicate, Invalid }

public record RegisterResult(
    RegisterStatus Status,
    CurrentUserResponse? User = null,
    IReadOnlyList<string>? ErrorCodes = null);

public interface IAuthService
{
    Task<RegisterResult> RegisterAsync(RegisterRequest request, CancellationToken ct);

    /// <summary>Signs in and returns the user, or null for every kind of failure.</summary>
    Task<CurrentUserResponse?> LoginAsync(LoginRequest request);

    Task LogoutAsync();
    Task<CurrentUserResponse?> GetCurrentUserAsync(ClaimsPrincipal principal);

    /// <summary>Saves the interface language of the signed-in user.</summary>
    Task SetLanguageAsync(Guid userId, string language, CancellationToken ct);
}
