using System.Text.Json;
using System.Text.Json.Serialization;

namespace TrainLab.Modules.Planning.Steps;

public enum StepKind
{
    WarmUp,
    Work,
    Recovery,
    Rest,
    CoolDown,

    /// <summary>Repeats its child steps <see cref="WorkoutStep.Times"/> times. The only kind with children.</summary>
    Repeat,
}

public enum TargetType
{
    None,

    /// <summary>Zone numbers of the athlete's zone set (1 = lowest).</summary>
    HeartRateZone,

    /// <summary>Beats per minute.</summary>
    HeartRate,

    /// <summary>Seconds per km; for swimming seconds per 100 m.</summary>
    Pace,

    /// <summary>Watts.</summary>
    Power,

    /// <summary>Perceived effort 1-10.</summary>
    Rpe,
}

/// <summary>How long a step lasts: by time or by distance (exactly one of them).</summary>
public sealed record StepDuration(int? Seconds = null, int? Meters = null);

/// <summary>What to aim for during a step. High is optional ("at least Low").</summary>
public sealed record StepTarget(TargetType Type, double? Low = null, double? High = null);

/// <summary>
/// One part of a structured workout: warm-up, an interval, a recovery, a cool-down, or a repeat
/// block around child steps. Sport is only set inside a multisport (brick) workout.
/// </summary>
public sealed record WorkoutStep(
    StepKind Kind,
    StepDuration? Duration = null,
    StepTarget? Target = null,
    int? Times = null,
    IReadOnlyList<WorkoutStep>? Steps = null,
    string? Sport = null,
    string? Note = null);

/// <summary>How steps are stored in the jsonb column: enums as names, so the data stays readable.</summary>
public static class StepJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static string Serialize(IReadOnlyList<WorkoutStep> steps) => JsonSerializer.Serialize(steps, Options);

    public static IReadOnlyList<WorkoutStep> Deserialize(string json) =>
        JsonSerializer.Deserialize<List<WorkoutStep>>(json, Options) ?? [];
}