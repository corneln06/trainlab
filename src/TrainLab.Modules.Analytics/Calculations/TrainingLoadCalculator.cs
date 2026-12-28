namespace TrainLab.Modules.Analytics.Calculations;

public enum LoadMethod
{
    /// <summary>Banister TRIMP, normalized so one hour at LTHR = 100.</summary>
    NormalizedTrimp,

    /// <summary>Fallback without resting/max HR: hrTSS-style, (HR/LTHR)² per hour × 100.</summary>
    HrTss,
}

public readonly record struct LoadResult(double Load, LoadMethod Method);

/// <summary>
/// Turns a heart-rate trace into one training-load number.
///
/// Banister TRIMP weights each minute by heart-rate reserve with an exponential,
/// so hard minutes count much more than easy ones:
///   TRIMP = Σ Δt[min] · x · 0.64 · e^(1.92·x),  x = (HR − rest) / (max − rest)
/// On its own the number depends on the athlete's HR range, so it is divided by the
/// TRIMP of one hour at lactate threshold and multiplied by 100. That puts it on the
/// same "100 = one hour at threshold" scale as TSS, which is what the PMC expects.
/// </summary>
public static class TrainingLoadCalculator
{
    /// <summary>Gaps longer than this (auto-pause, lost strap) count only this long.</summary>
    public static readonly TimeSpan MaxGap = TimeSpan.FromSeconds(10);

    // Banister's coefficients for men; the women's version uses 0.86 and 1.67.
    private const double A = 0.64;
    private const double B = 1.92;

    public static LoadResult? Calculate(IReadOnlyList<HrSample> samples, int? restingHr, int? maxHr, int? lthr)
    {
        if (lthr is not > 0 || samples.Count < 2)
            return null;

        if (restingHr is > 0 && maxHr is > 0 && maxHr > restingHr && lthr > restingHr)
        {
            var trimp = Integrate(samples, hr => Trimp(Reserve(hr, restingHr.Value, maxHr.Value)));
            var oneHourAtThreshold = 60 * Trimp(Reserve(lthr.Value, restingHr.Value, maxHr.Value));
            return new LoadResult(trimp / oneHourAtThreshold * 100, LoadMethod.NormalizedTrimp);
        }

        // Without resting/max HR: intensity factor squared, like TSS but from heart rate.
        var hrTss = Integrate(samples, hr => Math.Pow(hr / (double)lthr.Value, 2)) / 60 * 100;
        return new LoadResult(hrTss, LoadMethod.HrTss);
    }

    private static double Reserve(double hr, int rest, int max) => Math.Clamp((hr - rest) / (max - rest), 0, 1);

    private static double Trimp(double x) => x * A * Math.Exp(B * x);

    /// <summary>Σ f(HR) · Δt in minutes, using each sample's HR until the next sample.</summary>
    private static double Integrate(IReadOnlyList<HrSample> samples, Func<double, double> perMinute)
    {
        double total = 0;
        for (var i = 0; i < samples.Count - 1; i++)
        {
            if (samples[i].HeartRate is not > 0)
                continue;

            var dt = samples[i + 1].Time - samples[i].Time;
            if (dt <= TimeSpan.Zero)
                continue;
            if (dt > MaxGap)
                dt = MaxGap;

            total += perMinute(samples[i].HeartRate!.Value) * dt.TotalMinutes;
        }
        return total;
    }
}
