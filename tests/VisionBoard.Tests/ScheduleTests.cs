using VisionBoard.Api.Entities;
using VisionBoard.Api.Services;

namespace VisionBoard.Tests;

/// <summary>2027 starts on a Friday.</summary>
public class ScheduleTests
{
    private static DateOnly D(string date) => DateOnly.Parse(date);

    private static Stage Stage(int start = 1, int end = 3) =>
        new() { Title = "S", StartMonth = start, EndMonth = end };

    private static TaskItem Task(Frequency frequency, int times = 1) =>
        new() { Title = "T", Frequency = frequency, TimesPerPeriod = times };

    private static TaskState? State(
        TaskItem task, string today, string[]? done = null, Stage? stage = null,
        DayOfWeek weekStart = DayOfWeek.Monday, int year = 2027) =>
        Schedule.StateOn(D(today), task, stage ?? Stage(), year, (done ?? []).Select(D), weekStart);

    [Theory]
    [InlineData(DayOfWeek.Monday, "2027-01-17", "2027-01-11", "2027-01-17")]
    [InlineData(DayOfWeek.Sunday, "2027-01-17", "2027-01-17", "2027-01-23")]
    [InlineData(DayOfWeek.Saturday, "2027-01-17", "2027-01-16", "2027-01-22")]
    [InlineData(DayOfWeek.Monday, "2027-01-01", "2026-12-28", "2027-01-03")]
    public void Weeks_begin_on_the_chosen_day(DayOfWeek weekStart, string date, string from, string to) =>
        Assert.Equal(new DateRange(D(from), D(to)), Schedule.PeriodOf(Frequency.Weekly, D(date), weekStart));

    [Theory]
    [InlineData("2027-02-10", "2027-02-01", "2027-02-28")]
    [InlineData("2028-02-29", "2028-02-01", "2028-02-29")]
    [InlineData("2027-12-31", "2027-12-01", "2027-12-31")]
    public void Months_follow_the_calendar(string date, string from, string to) =>
        Assert.Equal(new DateRange(D(from), D(to)), Schedule.PeriodOf(Frequency.Monthly, D(date), DayOfWeek.Monday));

    [Fact]
    public void A_one_time_task_is_due_until_it_is_done_once()
    {
        var task = Task(Frequency.Once);
        Assert.True(State(task, "2027-03-31")!.IsDue);
        Assert.False(State(task, "2027-03-31", ["2027-01-02"])!.IsDue);
        Assert.Null(State(task, "2027-04-01")); // its stage is over
    }

    [Fact]
    public void A_weekly_task_stays_due_until_its_quota_is_reached()
    {
        var task = Task(Frequency.Weekly, 3);
        Assert.Equal(new TaskState(0, 3, true), State(task, "2027-01-13"));
        Assert.Equal(new TaskState(2, 3, true), State(task, "2027-01-13", ["2027-01-11", "2027-01-13"]));
        Assert.Equal(new TaskState(3, 3, false),
            State(task, "2027-01-13", ["2027-01-11", "2027-01-12", "2027-01-13"]));
    }

    [Fact]
    public void A_monthly_task_stays_due_until_its_quota_is_reached()
    {
        var task = Task(Frequency.Monthly, 2);
        Assert.Equal(new TaskState(1, 2, true), State(task, "2027-01-31", ["2027-01-01"]));
        Assert.Equal(new TaskState(2, 2, false), State(task, "2027-01-31", ["2027-01-01", "2027-01-31"]));
        Assert.Equal(new TaskState(0, 2, true), State(task, "2027-02-01", ["2027-01-01", "2027-01-31"]));
    }

    [Fact]
    public void Missed_periods_do_not_accumulate()
    {
        Assert.Equal(new TaskState(0, 3, true), State(Task(Frequency.Weekly, 3), "2027-03-17"));
        Assert.Equal(new TaskState(0, 1, true), State(Task(Frequency.Monthly), "2027-03-17"));
    }

    [Fact]
    public void A_daily_task_is_due_once_a_day()
    {
        var task = Task(Frequency.Weekly, 7);
        Assert.False(State(task, "2027-01-13", ["2027-01-13"])!.IsDue);
        Assert.Equal(new TaskState(1, 7, true), State(task, "2027-01-14", ["2027-01-13"]));
    }

    [Theory]
    [InlineData(7, "2027-01-01", 3)] // Friday to Sunday
    [InlineData(2, "2027-01-01", 2)]
    [InlineData(5, "2027-03-31", 3)] // Monday to Wednesday
    [InlineData(10, "2027-01-13", 10)] // a full week keeps the chosen number
    public void Weeks_cut_by_the_stage_ask_for_at_most_one_a_day(int times, string today, int quota) =>
        Assert.Equal(quota, State(Task(Frequency.Weekly, times), today)!.Quota);

    [Fact]
    public void Tasks_are_not_due_outside_their_stage_and_year()
    {
        var task = Task(Frequency.Weekly);
        Assert.Null(State(task, "2026-12-31"));
        Assert.Null(State(task, "2027-01-15", stage: Stage(2, 3)));
        Assert.Null(State(task, "2027-01-15", year: 2028));
    }

    [Fact]
    public void Archived_paused_and_completed_work_is_not_due()
    {
        var archived = Task(Frequency.Weekly);
        archived.IsArchived = true;
        var paused = Task(Frequency.Weekly);
        paused.IsActive = false;
        var completed = Stage();
        completed.IsCompleted = true;
        var archivedStage = Stage();
        archivedStage.IsArchived = true;

        Assert.Null(State(archived, "2027-01-15"));
        Assert.Null(State(paused, "2027-01-15"));
        Assert.Null(State(Task(Frequency.Weekly), "2027-01-15", stage: completed));
        Assert.Null(State(Task(Frequency.Weekly), "2027-01-15", stage: archivedStage));
    }

    [Theory]
    [InlineData(Frequency.Once, 1, 1)]
    [InlineData(Frequency.Monthly, 2, 6)]
    [InlineData(Frequency.Weekly, 7, 90)] // every day from January to March
    [InlineData(Frequency.Weekly, 1, 14)] // 12 full weeks and one at each end
    public void Planned_completions_cover_the_whole_stage(Frequency frequency, int times, int expected) =>
        Assert.Equal(expected, Schedule.MissingFrom(Task(frequency, times), Stage(), 2027, [], DayOfWeek.Monday));
}

public class ProgressTests
{
    private static readonly Guid GoalId = Guid.NewGuid();

    private static TaskItem Task(Frequency frequency, int times = 1) =>
        new() { Id = Guid.NewGuid(), Title = "T", Frequency = frequency, TimesPerPeriod = times };

    private static Stage Stage(int start, int end, params TaskItem[] tasks) =>
        new() { Title = "S", StartMonth = start, EndMonth = end, Tasks = [.. tasks] };

    private static Goal Goal(decimal? target, params Stage[] stages) =>
        new() { Id = GoalId, Title = "G", NumericTarget = target, Stages = [.. stages] };

    private static CompletionFact Done(TaskItem task, string date, decimal? amount = null) =>
        new(GoalId, task.Id, DateOnly.Parse(date), amount);

    private static GoalProgress Of(Goal goal, params CompletionFact[] completions) =>
        ProgressCalculator.Of(goal, 2027, completions, DayOfWeek.Monday);

    [Theory]
    [InlineData(3, 105)]
    [InlineData(7, 245)]
    [InlineData(10, 350)]
    public void Thirty_five_a_month_adds_up(int months, int expected)
    {
        var task = Task(Frequency.Monthly);
        var goal = Goal(350, Stage(1, 10, task));
        var completions = Enumerable.Range(1, months).Select(m => Done(task, $"2027-{m:00}-10", 35)).ToArray();

        Assert.Equal(new GoalProgress(expected, 350, expected / 350m), Of(goal, completions));
    }

    [Fact]
    public void Numeric_progress_uses_the_recorded_amounts_and_never_passes_100_percent()
    {
        var task = Task(Frequency.Monthly);
        var goal = Goal(50, Stage(1, 10, task));
        Assert.Equal(new GoalProgress(20, 50, 0.4m), Of(goal, Done(task, "2027-01-10", 20), Done(task, "2027-02-10")));
        Assert.Equal(new GoalProgress(60, 50, 1), Of(goal, Done(task, "2027-01-10", 60)));
    }

    [Fact]
    public void Percentage_is_completed_out_of_planned_including_future_stages()
    {
        var first = Task(Frequency.Monthly, 2); // 6 planned
        var future = Task(Frequency.Monthly); // 2 planned
        var goal = Goal(null, Stage(1, 3, first), Stage(11, 12, future));
        Assert.Equal(new GoalProgress(2, 8, 0.25m), Of(goal, Done(first, "2027-01-05"), Done(first, "2027-01-06")));
    }

    [Fact]
    public void Doing_everything_planned_reaches_100_percent()
    {
        var daily = Task(Frequency.Weekly, 7);
        var everyDay = Enumerable.Range(0, 31)
            .Select(i => Done(daily, new DateOnly(2027, 1, 1).AddDays(i).ToString("yyyy-MM-dd"))).ToArray();
        Assert.Equal(new GoalProgress(31, 31, 1), Of(Goal(null, Stage(1, 1, daily)), everyDay));
    }

    [Theory]
    [InlineData("archived")]
    [InlineData("paused")]
    [InlineData("completed stage")]
    public void Dropped_work_keeps_what_was_done_and_removes_the_rest(string how)
    {
        var kept = Task(Frequency.Monthly); // 3 planned
        var dropped = Task(Frequency.Monthly); // 3 planned, 1 done
        var stage = Stage(1, 3, dropped);
        var goal = Goal(null, Stage(1, 3, kept), stage);
        var done = Done(dropped, "2027-01-05");
        Assert.Equal(new GoalProgress(1, 6, 1 / 6m), Of(goal, done));

        if (how == "archived") stage.Tasks.Clear(); // archived tasks are not loaded with the board
        if (how == "paused") dropped.IsActive = false;
        if (how == "completed stage") stage.IsCompleted = true;
        Assert.Equal(new GoalProgress(1, 4, 0.25m), Of(goal, done));
    }

    [Fact]
    public void Completions_outside_the_current_plan_still_count()
    {
        var task = Task(Frequency.Monthly);
        // Done twice in January and once in February, then changed to once a month from February.
        var goal = Goal(null, Stage(2, 3, task));
        Assert.Equal(new GoalProgress(3, 4, 0.75m),
            Of(goal, Done(task, "2027-01-05"), Done(task, "2027-01-06"), Done(task, "2027-02-05")));
    }

    [Fact]
    public void A_goal_without_tasks_is_at_zero() => Assert.Equal(new GoalProgress(0, 0, 0), Of(Goal(null)));
}
