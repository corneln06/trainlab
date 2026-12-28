namespace TrainLab.Modules.Analytics.Calculations;

/// <summary>
/// Aerobic decoupling (Pa:HR): how much speed per heartbeat drops from the first
/// to the second half of a steady session. Below ~5 % means good aerobic endurance.
///
///   EF = average speed / average HR (per half, moving samples only)
///   decoupling % = (EF₁ − EF₂) / EF₁ · 100
/// </summary>
public static class DecouplingCalculator
{
    /// <summary>Shorter sessions say little about endurance.</summary>
    public static readonly TimeSpan MinimumMovingTime = TimeSpan.FromMinutes(20);

    /// <summary>Slower than this (≈ 1.8 km/h) counts as standing still.</summary>
    public const double MinimumSpeedMps = 0.5;

    public static double? Calculate(IReadOnlyList<HrSample> samples)
    {
        var moving = samples
            .Where(s => s.HeartRate is > 0 && s.SpeedMps is >= MinimumSpeedMps)
            .ToList();

        if (moving.Count < 2 || moving[^1].Time - moving[0].Time < MinimumMovingTime)
            return null;

        var half = moving.Count / 2;
        var first = EfficiencyFactor(moving.Take(half));
        var second = EfficiencyFactor(moving.Skip(half));

        return first <= 0 ? null : (first - second) / first * 100;
    }

    private static double EfficiencyFactor(IEnumerable<HrSample> samples)
    {
        var list = samples.ToList();
        return list.Average(s => s.SpeedMps!.Value) / list.Average(s => s.HeartRate!.Value);
    }
}
