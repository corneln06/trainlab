using TrainLab.Modules.Planning.Workouts;

namespace TrainLab.Modules.Planning.Steps;

/// <summary>
/// Checks that a list of steps describes a workout someone can actually do. Used for hand-made
/// workouts now and for the coach's proposals later, so the rules live in one place.
/// </summary>
public static class StepRules
{
    public const int MaxSteps = 50;
    public const int MaxRepeat = 50;
    public const int MaxTotalSeconds = 10 * 3600;
    public const int MaxStepMeters = 300_000;
    public const int MaxNoteLength = 200;

    /// <summary>Sports a step may switch to inside a multisport workout.</summary>
    public static readonly IReadOnlySet<string> LegSports = new HashSet<string> { "Running", "Cycling", "Swimming" };

    /// <summary>Human-readable problems; empty means valid. Paths look like "steps[1].steps[0]".</summary>
    public static List<string> Validate(IReadOnlyList<WorkoutStep> steps, string workoutSport)
    {
        var errors = new List<string>();
        var multisport = workoutSport == PlannedSports.Multisport;

        for (var i = 0; i < steps.Count; i++)
            ValidateStep(steps[i], $"steps[{i}]", nested: false, multisport, errors);

        if (StepCalculator.ExpandedCount(steps) > MaxSteps)
            errors.Add($"A workout can have at most {MaxSteps} steps once repeats are counted out.");
        if (StepCalculator.TotalSeconds(steps) > MaxTotalSeconds)
            errors.Add("A workout can last at most 10 hours.");

        return errors;
    }

    private static void ValidateStep(WorkoutStep step, string path, bool nested, bool multisport, List<string> errors)
    {
        if (step.Note is { Length: > MaxNoteLength })
            errors.Add($"{path}: the note can be at most {MaxNoteLength} characters.");

        if (step.Sport is not null && !multisport)
            errors.Add($"{path}: only steps of a multisport workout can have their own sport.");
        if (step.Sport is not null && !LegSports.Contains(step.Sport))
            errors.Add($"{path}: sport must be Running, Cycling or Swimming.");

        if (step.Kind == StepKind.Repeat)
        {
            if (nested)
                errors.Add($"{path}: a repeat can't be inside another repeat.");
            if (step.Times is not (>= 1 and <= MaxRepeat))
                errors.Add($"{path}: repeat between 1 and {MaxRepeat} times.");
            if (step.Duration is not null)
                errors.Add($"{path}: a repeat takes its length from its steps, not its own duration.");
            if (step.Steps is not { Count: > 0 })
                errors.Add($"{path}: a repeat needs at least one step.");
            else
                for (var i = 0; i < step.Steps.Count; i++)
                    ValidateStep(step.Steps[i], $"{path}.steps[{i}]", nested: true, multisport, errors);
            return;
        }

        if (step.Times is not null || step.Steps is { Count: > 0 })
            errors.Add($"{path}: only a repeat can have 'times' and child steps.");

        switch (step.Duration)
        {
            case null or { Seconds: null, Meters: null }:
                errors.Add($"{path}: set a duration in seconds or a distance in meters.");
                break;
            case { Seconds: not null, Meters: not null }:
                errors.Add($"{path}: use either seconds or meters, not both.");
                break;
            case { Seconds: { } s } when s is < 1 or > MaxTotalSeconds:
                errors.Add($"{path}: duration must be between 1 second and 10 hours.");
                break;
            case { Meters: { } m } when m is < 1 or > MaxStepMeters:
                errors.Add($"{path}: distance must be between 1 m and 300 km.");
                break;
        }

        if (step.Target is { } target)
            ValidateTarget(target, path, errors);
    }

    private static void ValidateTarget(StepTarget target, string path, List<string> errors)
    {
        if (target.Type == TargetType.None)
        {
            if (target.Low is not null || target.High is not null)
                errors.Add($"{path}: a step without a target can't have target values.");
            return;
        }

        if (target.Low is not { } low)
        {
            errors.Add($"{path}: the target needs a value.");
            return;
        }
        if (target.High is { } high && high < low)
            errors.Add($"{path}: the upper target value is below the lower one.");

        var (min, max, wholeNumbers, name) = target.Type switch
        {
            TargetType.HeartRateZone => (1, 7, true, "Heart rate zone"),
            TargetType.HeartRate => (30, 230, true, "Heart rate"),
            TargetType.Pace => (30, 1800, false, "Pace (seconds per km or per 100 m)"),
            TargetType.Power => (1, 2000, true, "Power"),
            TargetType.Rpe => (1, 10, true, "RPE"),
            _ => (0, 0, false, target.Type.ToString()),
        };

        foreach (var value in new[] { target.Low, target.High })
        {
            if (value is not { } v)
                continue;
            if (v < min || v > max)
                errors.Add($"{path}: {name} must be between {min} and {max}.");
            else if (wholeNumbers && v != Math.Floor(v))
                errors.Add($"{path}: {name} must be a whole number.");
        }
    }
}