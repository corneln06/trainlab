using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace TrainLab.Modules.Planning.Workouts;

public enum Intensity
{
    Rest,
    Recovery,
    Easy,
    Endurance,
    Tempo,
    Threshold,
    VO2Max,
    Race,
}

/// <summary>Stored status. "Missed" isn't stored: it's a Planned workout whose day has passed.</summary>
public enum WorkoutStatus
{
    Planned,
    Completed,
    Skipped,
}

public enum WorkoutSource
{
    Manual,
    Coach,
}

/// <summary>Sports a workout can be planned for. Names match the FIT SDK, so matching activities is exact.</summary>
public static class PlannedSports
{
    public const string Running = "Running";
    public const string Cycling = "Cycling";
    public const string Swimming = "Swimming";
    public const string Multisport = "Multisport";
    public const string Training = "Training";
    public const string Rest = "Rest";

    public static readonly IReadOnlySet<string> All =
        new HashSet<string> { Running, Cycling, Swimming, Multisport, Training, Rest };
}

/// <summary>One workout on one day of the plan.</summary>
public class PlannedWorkout
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }

    /// <summary>The day in the athlete's own time zone.</summary>
    public DateOnly Date { get; set; }

    public required string Sport { get; set; }
    public required string Title { get; set; }
    public string? Description { get; set; }
    public Intensity Intensity { get; set; }

    /// <summary>Structured steps as JSON (see Steps.WorkoutStep). Always read and written as a whole.</summary>
    public string StepsJson { get; set; } = "[]";

    /// <summary>Computed from the steps when saving.</summary>
    public int? PlannedSeconds { get; set; }
    public int? PlannedMeters { get; set; }

    public WorkoutStatus Status { get; set; } = WorkoutStatus.Planned;

    /// <summary>The Activities module's activity that fulfilled it. Plain column: no FK across modules.</summary>
    public Guid? CompletedActivityId { get; set; }

    public WorkoutSource Source { get; set; } = WorkoutSource.Manual;

    /// <summary>Event id in the athlete's TrainLab Google calendar (Phase 3e).</summary>
    public string? GoogleEventId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>Also used later to notice a coach proposal that was made against an older version.</summary>
    public DateTimeOffset UpdatedAt { get; set; }
}

public class PlannedWorkoutConfiguration : IEntityTypeConfiguration<PlannedWorkout>
{
    public void Configure(EntityTypeBuilder<PlannedWorkout> builder)
    {
        builder.ToTable("planned_workouts");
        builder.HasKey(w => w.Id);

        builder.Property(w => w.Sport).HasMaxLength(20);
        builder.Property(w => w.Title).HasMaxLength(120);
        builder.Property(w => w.Description).HasMaxLength(2000);
        builder.Property(w => w.Intensity).HasConversion<string>().HasMaxLength(20);
        builder.Property(w => w.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(w => w.Source).HasConversion<string>().HasMaxLength(20);
        builder.Property(w => w.StepsJson).HasColumnName("steps").HasColumnType("jsonb");
        builder.Property(w => w.GoogleEventId).HasMaxLength(200);

        // The calendar: "my workouts between these days".
        builder.HasIndex(w => new { w.UserId, w.Date });

        // An activity completes at most one planned workout.
        builder.HasIndex(w => w.CompletedActivityId)
            .IsUnique()
            .HasFilter("completed_activity_id IS NOT NULL");
    }
}