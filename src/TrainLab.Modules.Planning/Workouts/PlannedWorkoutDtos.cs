using TrainLab.Modules.Planning.Steps;

namespace TrainLab.Modules.Planning.Workouts;

/// <summary>Create or replace a planned workout.</summary>
public sealed record PlannedWorkoutRequest(
    DateOnly Date,
    string Sport,
    string Title,
    string? Description,
    Intensity Intensity,
    IReadOnlyList<WorkoutStep>? Steps);

public sealed record WorkoutStatusRequest(WorkoutStatus Status);

/// <summary>Status as shown: Planned, Completed, Skipped or Missed (planned, day passed, not done).</summary>
public sealed record PlannedWorkoutDto(
    Guid Id,
    DateOnly Date,
    string Sport,
    string Title,
    string? Description,
    Intensity Intensity,
    IReadOnlyList<WorkoutStep> Steps,
    int? PlannedSeconds,
    int? PlannedMeters,
    string Status,
    Guid? CompletedActivityId,
    WorkoutSource Source,
    DateTimeOffset UpdatedAt)
{
    public const string Missed = "Missed";

    public static PlannedWorkoutDto From(PlannedWorkout w, DateOnly today) => new(
        w.Id, w.Date, w.Sport, w.Title, w.Description, w.Intensity, StepJson.Deserialize(w.StepsJson),
        w.PlannedSeconds, w.PlannedMeters,
        w.Status == WorkoutStatus.Planned && w.Date < today ? Missed : w.Status.ToString(),
        w.CompletedActivityId, w.Source, w.UpdatedAt);
}