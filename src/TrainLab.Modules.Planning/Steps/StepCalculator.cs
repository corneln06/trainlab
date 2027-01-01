namespace TrainLab.Modules.Planning.Steps;

/// <summary>Planned totals worked out from the steps (repeats counted out). Pure.</summary>
public static class StepCalculator
{
    /// <summary>Seconds of all time-based steps. Distance-based steps are not included (pace unknown).</summary>
    public static int TotalSeconds(IReadOnlyList<WorkoutStep> steps) =>
        Sum(steps, s => s.Duration?.Seconds ?? 0);

    /// <summary>Meters of all distance-based steps.</summary>
    public static int TotalMeters(IReadOnlyList<WorkoutStep> steps) =>
        Sum(steps, s => s.Duration?.Meters ?? 0);

    /// <summary>Number of steps when every repeat is written out.</summary>
    public static int ExpandedCount(IReadOnlyList<WorkoutStep> steps) => Sum(steps, _ => 1);

    private static int Sum(IReadOnlyList<WorkoutStep> steps, Func<WorkoutStep, int> value)
    {
        long total = 0;
        foreach (var step in steps)
        {
            total += step.Kind == StepKind.Repeat
                ? (long)Math.Max(step.Times ?? 0, 0) * Sum(step.Steps ?? [], value)
                : value(step);
        }
        return (int)Math.Min(total, int.MaxValue);
    }
}