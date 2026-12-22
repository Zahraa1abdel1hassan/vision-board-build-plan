namespace VisionBoard.Api.Configuration;

/// <summary>
/// The real time moved by a number of days. Development only: it lets tests and previews run "in" 2027.
/// </summary>
public class ShiftedClock(int days) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => base.GetUtcNow().AddDays(days);
}
