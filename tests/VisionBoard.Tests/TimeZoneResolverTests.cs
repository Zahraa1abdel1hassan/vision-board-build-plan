using VisionBoard.Api.Services;

namespace VisionBoard.Tests;

public class TimeZoneResolverTests
{
    [Theory]
    [InlineData("Asia/Beirut", "Asia/Beirut")]
    [InlineData("America/New_York", "America/New_York")]
    [InlineData("UTC", "UTC")]
    [InlineData("Not/AZone", "UTC")]
    [InlineData("Middle East Standard Time", "UTC")] // Windows id, not IANA
    [InlineData("", "UTC")]
    [InlineData(null, "UTC")]
    public void Normalize_keeps_known_iana_zones_and_falls_back_to_utc(string? input, string expected) =>
        Assert.Equal(expected, TimeZoneResolver.Normalize(input));
}
