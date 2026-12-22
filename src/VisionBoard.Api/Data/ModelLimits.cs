namespace VisionBoard.Api.Data;

/// <summary>Limits shared by request validation and the database schema.</summary>
public static class ModelLimits
{
    public const int Title = 150;
    public const int Description = 2000;
    public const int Quote = 500;
    public const int QuoteSource = 150;
    public const int Unit = 30;
    public const int Note = 1000;
    public const int ImageKey = 30;
    public const string ImageKeyPattern = "^[a-z][a-z-]{0,29}$";

    public const int MinYear = 2000;
    public const int MaxYear = 2100;
    public const int MaxDurationMinutes = 1440;
    public const int MaxTimesPerPeriod = 100;

    public const int GoalsPerBoard = 50;
    public const int StagesPerGoal = 24;
    public const int TasksPerStage = 50;
}
