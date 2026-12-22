using System.ComponentModel.DataAnnotations;
using VisionBoard.Api.Entities;

namespace VisionBoard.Api.DTOs;

public class RegisterRequest
{
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; init; } = "";

    /// <summary>Optional; the email is used when omitted.</summary>
    // "@" is excluded so that nobody can take another person's email as a username.
    [RegularExpression("^[A-Za-z0-9_.-]{3,30}$")]
    public string? Username { get; init; }

    [Required, StringLength(80)]
    public string DisplayName { get; init; } = "";

    [Required, StringLength(128, MinimumLength = 10)]
    public string Password { get; init; } = "";

    [Required, RegularExpression("^(ar|en)$")]
    public string PreferredLanguage { get; init; } = "ar";

    [StringLength(64)]
    public string? TimeZone { get; init; }
}

public class LoginRequest
{
    /// <summary>Email address or username.</summary>
    [Required, StringLength(256)]
    public string Identifier { get; init; } = "";

    [Required, StringLength(128)]
    public string Password { get; init; } = "";

    public bool RememberMe { get; init; }
}

public class LanguageRequest
{
    [Required, RegularExpression("^(ar|en)$")]
    public string Language { get; init; } = "";
}

public record CurrentUserResponse(
    Guid Id,
    string Email,
    string Username,
    string DisplayName,
    string PreferredLanguage,
    string TimeZone,
    DayOfWeek WeekStart)
{
    public static CurrentUserResponse From(ApplicationUser user) => new(
        user.Id, user.Email!, user.UserName!, user.DisplayName,
        user.PreferredLanguage, user.TimeZone, user.WeekStart);
}
