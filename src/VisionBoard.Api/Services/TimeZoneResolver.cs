namespace VisionBoard.Api.Services;

public static class TimeZoneResolver
{
    public const string Fallback = "UTC";

    /// <summary>
    /// Returns the id when it is a known IANA zone, otherwise UTC. The browser detects the zone,
    /// so an unknown value is not something the user could correct during registration.
    /// </summary>
    public static string Normalize(string? id) =>
        !string.IsNullOrWhiteSpace(id)
        && TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone)
        && zone.HasIanaId
            ? zone.Id
            : Fallback;
}
