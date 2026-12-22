using Microsoft.AspNetCore.Identity;

namespace VisionBoard.Api.Entities;

/// <summary>Identity supplies the id, email, username and (through role tables) the role.</summary>
public class ApplicationUser : IdentityUser<Guid>
{
    public required string DisplayName { get; set; }
    public string PreferredLanguage { get; set; } = "ar";

    /// <summary>IANA time zone id, used for all calendar calculations.</summary>
    public string TimeZone { get; set; } = "UTC";

    public DayOfWeek WeekStart { get; set; } = DayOfWeek.Monday;
    public bool IsDisabled { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? LastActivityAtUtc { get; set; }
}
