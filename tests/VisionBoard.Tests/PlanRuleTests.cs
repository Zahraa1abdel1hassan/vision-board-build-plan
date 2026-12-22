using System.ComponentModel.DataAnnotations;
using VisionBoard.Api.DTOs;
using VisionBoard.Api.Entities;
using VisionBoard.Api.Services;

namespace VisionBoard.Tests;

public class PlanRuleTests
{
    private static bool IsValid(object request) =>
        Validator.TryValidateObject(request, new ValidationContext(request), null, validateAllProperties: true);

    [Theory]
    [InlineData("2027-01-31T21:59:00Z", "Asia/Beirut", "2027-01-31")]
    [InlineData("2027-01-31T22:00:00Z", "Asia/Beirut", "2027-02-01")]
    [InlineData("2027-01-01T04:59:00Z", "America/New_York", "2026-12-31")]
    [InlineData("2027-07-01T20:59:00Z", "Asia/Beirut", "2027-07-01")] // summer time
    [InlineData("2027-07-01T21:00:00Z", "Asia/Beirut", "2027-07-02")]
    public void Local_date_follows_the_users_time_zone(string utc, string zone, string expected) =>
        Assert.Equal(DateOnly.Parse(expected), new UserCalendar(zone, DayOfWeek.Monday).DateAt(DateTimeOffset.Parse(utc)));

    [Theory]
    [InlineData(1, 12, true)]
    [InlineData(3, 3, true)]
    [InlineData(4, 3, false)]
    [InlineData(0, 3, false)]
    [InlineData(1, 13, false)]
    public void Stage_months(int start, int end, bool valid) =>
        Assert.Equal(valid, IsValid(new SaveStageRequest { Title = "x", StartMonth = start, EndMonth = end }));

    [Theory]
    [InlineData(Frequency.Once, 1, 10, true)]
    [InlineData(Frequency.Once, 2, 10, false)]
    [InlineData(Frequency.Weekly, 7, 10, true)]
    [InlineData(Frequency.Monthly, 0, 10, false)]
    [InlineData(Frequency.Monthly, 1, 0, false)]
    [InlineData((Frequency)9, 1, 10, false)]
    public void Task_recurrence(Frequency frequency, int times, int minutes, bool valid) =>
        Assert.Equal(valid, IsValid(new SaveTaskRequest
        {
            Title = "x", Frequency = frequency, TimesPerPeriod = times, DurationMinutes = minutes,
        }));

    [Fact]
    public void Numeric_target_needs_a_unit()
    {
        Assert.False(IsValid(new SaveGoalRequest { Title = "x", TargetMonth = 1, NumericTarget = 5 }));
        Assert.True(IsValid(new SaveGoalRequest { Title = "x", TargetMonth = 1, NumericTarget = 5, Unit = "km" }));
    }
}
