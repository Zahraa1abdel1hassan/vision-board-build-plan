using System.ComponentModel.DataAnnotations;

namespace VisionBoard.Api.Configuration;

public class AuthOptions
{
    public const string Section = "Auth";

    /// <summary>Sessions slide: activity in the second half of the period renews it.</summary>
    [Range(1, 90)]
    public int SessionDays { get; set; } = 7;

    /// <summary>Login and registration attempts allowed per client IP per minute.</summary>
    [Range(1, int.MaxValue)]
    public int AttemptsPerMinute { get; set; } = 10;
}
