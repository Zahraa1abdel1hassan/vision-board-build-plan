using Microsoft.EntityFrameworkCore;
using VisionBoard.Api.Data;

namespace VisionBoard.Api.Services;

/// <summary>The calendar settings of an account.</summary>
public record UserCalendar(string TimeZone, DayOfWeek WeekStart)
{
    public DateOnly DateAt(DateTimeOffset instant) => DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTime(instant, TimeZoneInfo.FindSystemTimeZoneById(TimeZone)).DateTime);

    public static Task<UserCalendar> OfAsync(AppDbContext db, Guid userId, CancellationToken ct) =>
        db.Users.Where(u => u.Id == userId).Select(u => new UserCalendar(u.TimeZone, u.WeekStart)).SingleAsync(ct);
}
