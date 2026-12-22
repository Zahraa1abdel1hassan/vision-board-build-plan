using System.Linq.Expressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VisionBoard.Api.Entities;

namespace VisionBoard.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<Board> Boards => Set<Board>();
    public DbSet<Goal> Goals => Set<Goal>();
    public DbSet<Stage> Stages => Set<Stage>();
    public DbSet<TaskItem> Tasks => Set<TaskItem>();
    public DbSet<Completion> Completions => Set<Completion>();
    public DbSet<DailyNote> DailyNotes => Set<DailyNote>();
    public DbSet<Photo> Photos => Set<Photo>();
    public DbSet<TemplateCategory> TemplateCategories => Set<TemplateCategory>();
    public DbSet<Template> Templates => Set<Template>();
    public DbSet<TemplateVersion> TemplateVersions => Set<TemplateVersion>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configuration)
    {
        configuration.Properties<decimal>().HavePrecision(18, 2);
        configuration.Properties<Frequency>().HaveConversion<string>().HaveMaxLength(10);
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        ConfigureUsers(builder);
        ConfigureBoards(builder);
        ConfigureTemplates(builder);
    }

    private static void ConfigureUsers(ModelBuilder builder) => builder.Entity<ApplicationUser>(user =>
    {
        user.Property(u => u.DisplayName).HasMaxLength(80);
        user.Property(u => u.PreferredLanguage).HasMaxLength(2);
        user.Property(u => u.TimeZone).HasMaxLength(64);
        user.Property(u => u.Email).IsRequired();
        user.Property(u => u.NormalizedEmail).IsRequired();

        // Identity's own email index is not unique, so concurrent registrations could
        // otherwise both pass the RequireUniqueEmail check.
        user.HasIndex(u => u.NormalizedEmail).HasDatabaseName("EmailIndex").IsUnique();
    });

    private static void ConfigureBoards(ModelBuilder builder)
    {
        builder.Entity<Board>(board =>
        {
            board.Property(b => b.Title).HasMaxLength(ModelLimits.Title);
            board.Property(b => b.Subtitle).HasMaxLength(ModelLimits.Title);
            board.Property(b => b.Quote).HasMaxLength(ModelLimits.Quote);
            board.Property(b => b.QuoteSource).HasMaxLength(ModelLimits.QuoteSource);
            board.HasIndex(b => new { b.UserId, b.Year }).IsUnique();
            board.HasOne<ApplicationUser>().WithMany().HasForeignKey(b => b.UserId);
        });

        builder.Entity<Goal>(goal =>
        {
            goal.ToTable(t => t.HasCheckConstraint("CK_Goals_TargetMonth", "[TargetMonth] BETWEEN 1 AND 12"));
            goal.Property(g => g.Title).HasMaxLength(ModelLimits.Title);
            goal.Property(g => g.Description).HasMaxLength(ModelLimits.Description);
            goal.Property(g => g.Unit).HasMaxLength(ModelLimits.Unit);
            goal.Property(g => g.ImageKey).HasMaxLength(ModelLimits.ImageKey);
            // SQL Server allows only one cascade path from users to goals, and boards already
            // provide it. PhotoService clears these references before deleting a photo.
            goal.HasOne<Photo>().WithMany().HasForeignKey(g => g.PhotoId).OnDelete(DeleteBehavior.NoAction);
        });

        builder.Entity<Stage>(stage =>
        {
            stage.ToTable(t => t.HasCheckConstraint("CK_Stages_Months",
                "[StartMonth] >= 1 AND [EndMonth] <= 12 AND [StartMonth] <= [EndMonth]"));
            stage.Property(s => s.Title).HasMaxLength(ModelLimits.Title);
            stage.Property(s => s.Description).HasMaxLength(ModelLimits.Description);
            stage.Property(s => s.ExpectedOutcome).HasMaxLength(ModelLimits.Description);
        });

        builder.Entity<TaskItem>(task =>
        {
            task.ToTable("Tasks", t => t.HasCheckConstraint("CK_Tasks_Quota",
                "[TimesPerPeriod] >= 1 AND [DurationMinutes] >= 1"));
            task.Property(t => t.Title).HasMaxLength(ModelLimits.Title);
            task.Property(t => t.Description).HasMaxLength(ModelLimits.Description);
        });

        builder.Entity<Completion>(completion =>
        {
            completion.Property(c => c.TaskTitle).HasMaxLength(ModelLimits.Title);
            completion.Property(c => c.Note).HasMaxLength(ModelLimits.Note);
            completion.HasIndex(c => new { c.TaskId, c.UserLocalDate });
        });

        builder.Entity<DailyNote>(note =>
        {
            note.Property(n => n.Text).HasMaxLength(ModelLimits.Note);
            note.HasIndex(n => new { n.BoardId, n.UserLocalDate }).IsUnique();
            note.HasOne<Board>().WithMany().HasForeignKey(n => n.BoardId);
        });

        builder.Entity<Photo>(photo =>
        {
            photo.Property(p => p.StorageName).HasMaxLength(64);
            photo.Property(p => p.MimeType).HasMaxLength(30);
            photo.HasIndex(p => p.StorageName).IsUnique();
            photo.HasOne<ApplicationUser>().WithMany().HasForeignKey(p => p.OwnerId);
        });
    }

    private static void ConfigureTemplates(ModelBuilder builder)
    {
        builder.Entity<TemplateCategory>(category =>
        {
            category.Property(c => c.Key).HasMaxLength(50);
            category.HasIndex(c => c.Key).IsUnique();
            Localized(category, c => c.Name, ModelLimits.Title);
        });

        builder.Entity<Template>(template =>
        {
            template.Property(t => t.Key).HasMaxLength(50);
            template.HasIndex(t => t.Key).IsUnique();
            template.Property(t => t.ImageKey).HasMaxLength(ModelLimits.ImageKey);
            template.HasOne(t => t.Category).WithMany().OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<TemplateVersion>().HasIndex(v => new { v.TemplateId, v.Number }).IsUnique();

        builder.Entity<TemplateTranslation>(translation =>
        {
            translation.ToTable("TemplateTranslations");
            translation.HasIndex(t => new { t.VersionId, t.Language }).IsUnique();
            translation.Property(t => t.Language).HasMaxLength(2);
            translation.Property(t => t.Name).HasMaxLength(ModelLimits.Title);
            translation.Property(t => t.Summary).HasMaxLength(ModelLimits.Quote);
            translation.Property(t => t.BoardTitle).HasMaxLength(ModelLimits.Title);
            translation.Property(t => t.Subtitle).HasMaxLength(ModelLimits.Title);
            translation.Property(t => t.Quote).HasMaxLength(ModelLimits.Quote);
            translation.Property(t => t.QuoteSource).HasMaxLength(ModelLimits.QuoteSource);
        });

        builder.Entity<TemplateVersion>().HasMany(v => v.Translations).WithOne().HasForeignKey(t => t.VersionId);
        builder.Entity<TemplateVersion>().HasMany(v => v.Goals).WithOne().HasForeignKey(g => g.VersionId);

        builder.Entity<TemplateGoal>(goal =>
        {
            goal.ToTable("TemplateGoals");
            goal.Property(g => g.ImageKey).HasMaxLength(ModelLimits.ImageKey);
            goal.HasMany(g => g.Stages).WithOne().HasForeignKey(s => s.GoalId);
            Localized(goal, g => g.Title, ModelLimits.Title);
            Localized(goal, g => g.Description, ModelLimits.Description);
            Localized(goal, g => g.Unit, ModelLimits.Unit);
        });

        builder.Entity<TemplateStage>(stage =>
        {
            stage.ToTable("TemplateStages");
            stage.HasMany(s => s.Tasks).WithOne().HasForeignKey(t => t.StageId);
            Localized(stage, s => s.Title, ModelLimits.Title);
            Localized(stage, s => s.Description, ModelLimits.Description);
            Localized(stage, s => s.ExpectedOutcome, ModelLimits.Description);
        });

        builder.Entity<TemplateTask>(task =>
        {
            task.ToTable("TemplateTasks");
            Localized(task, t => t.Title, ModelLimits.Title);
            Localized(task, t => t.Description, ModelLimits.Description);
        });
    }

    private static void Localized<T>(
        EntityTypeBuilder<T> entity, Expression<Func<T, LocalizedText?>> property, int maxLength) where T : class =>
        entity.ComplexProperty(property, text =>
        {
            text.IsRequired();
            text.Property(t => t.Ar).HasMaxLength(maxLength);
            text.Property(t => t.En).HasMaxLength(maxLength);
        });
}
