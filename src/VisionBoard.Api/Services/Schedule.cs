using VisionBoard.Api.Entities;

namespace VisionBoard.Api.Services;

/// <summary>Inclusive range of calendar dates.</summary>
public readonly record struct DateRange(DateOnly From, DateOnly To)
{
    public bool Contains(DateOnly date) => date >= From && date <= To;
}

/// <summary>Done and quota of a task's current period.</summary>
public record TaskState(int Done, int Quota, bool IsDue);

/// <summary>
/// When tasks repeat, when they are due and how goals progress. All dates are the user's local dates.
/// See docs/progress.md for the rules in words.
/// </summary>
public static class Schedule
{
    private const int DaysPerWeek = 7;

    /// <summary>The period of a repeating task that contains the date. A one-time task has a single endless one.</summary>
    public static DateRange PeriodOf(Frequency frequency, DateOnly date, DayOfWeek weekStart)
    {
        switch (frequency)
        {
            case Frequency.Weekly:
                var from = date.AddDays(-((date.DayOfWeek - weekStart + DaysPerWeek) % DaysPerWeek));
                return new DateRange(from, from.AddDays(DaysPerWeek - 1));
            case Frequency.Monthly:
                return MonthsOf(date.Year, date.Month, date.Month);
            default:
                return new DateRange(DateOnly.MinValue, DateOnly.MaxValue);
        }
    }

    public static DateRange DatesOf(Stage stage, int year) => MonthsOf(year, stage.StartMonth, stage.EndMonth);

    /// <summary>
    /// Completions wanted in a period. A week cut short by the start or end of the stage never asks for
    /// more than one completion per remaining day.
    /// </summary>
    public static int QuotaOf(TaskItem task, DateRange period, DateRange stage)
    {
        if (task.Frequency == Frequency.Once) return 1;
        var from = period.From > stage.From ? period.From : stage.From;
        var to = period.To < stage.To ? period.To : stage.To;
        if (from > to) return 0;
        return from == period.From && to == period.To
            ? task.TimesPerPeriod
            : Math.Min(task.TimesPerPeriod, to.DayNumber - from.DayNumber + 1);
    }

    /// <summary>Seven times a week is shown to users as "daily", so it is wanted once a day.</summary>
    public static bool IsDaily(TaskItem task) =>
        task is { Frequency: Frequency.Weekly, TimesPerPeriod: DaysPerWeek };

    /// <summary>Whether the task still counts as planned work. The goal and board are checked by the caller.</summary>
    public static bool IsPlanned(TaskItem task, Stage stage) =>
        task is { IsArchived: false, IsActive: true } && stage is { IsArchived: false, IsCompleted: false };

    /// <summary>Null when the task cannot be done today, for example because its stage has not started.</summary>
    public static TaskState? StateOn(
        DateOnly today, TaskItem task, Stage stage, int year, IEnumerable<DateOnly> completions, DayOfWeek weekStart)
    {
        var stageDates = DatesOf(stage, year);
        if (!IsPlanned(task, stage) || !stageDates.Contains(today)) return null;

        var period = PeriodOf(task.Frequency, today, weekStart);
        var inPeriod = completions.Where(period.Contains).ToList();
        var quota = QuotaOf(task, period, stageDates);
        var isDue = inPeriod.Count < quota && !(IsDaily(task) && inPeriod.Contains(today));
        return new TaskState(inPeriod.Count, quota, isDue);
    }

    /// <summary>Completions still wanted over the whole stage, past and future periods included.</summary>
    public static int MissingFrom(
        TaskItem task, Stage stage, int year, IEnumerable<DateOnly> completions, DayOfWeek weekStart)
    {
        if (!IsPlanned(task, stage)) return 0;
        var donePerPeriod = completions.CountBy(date => PeriodOf(task.Frequency, date, weekStart)).ToDictionary();
        var stageDates = DatesOf(stage, year);
        var missing = 0;
        for (var period = PeriodOf(task.Frequency, stageDates.From, weekStart);;
             period = PeriodOf(task.Frequency, period.To.AddDays(1), weekStart))
        {
            missing += Math.Max(0, QuotaOf(task, period, stageDates) - donePerPeriod.GetValueOrDefault(period));
            if (period.To >= stageDates.To) return missing;
        }
    }

    private static DateRange MonthsOf(int year, int first, int last) =>
        new(new DateOnly(year, first, 1), new DateOnly(year, last, DateTime.DaysInMonth(year, last)));
}
