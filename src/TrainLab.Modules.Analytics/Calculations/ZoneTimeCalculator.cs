using TrainLab.SharedKernel.Contracts.Athletes;

namespace TrainLab.Modules.Analytics.Calculations;

/// <summary>Seconds spent in each heart-rate zone, with the same gap rule as the load.</summary>
public static class ZoneTimeCalculator
{
    public static int[] Calculate(IReadOnlyList<HrSample> samples, IReadOnlyList<ZoneBound> zones)
    {
        var seconds = new double[zones.Count];
        if (zones.Count == 0)
            return [];

        for (var i = 0; i < samples.Count - 1; i++)
        {
            if (samples[i].HeartRate is not > 0)
                continue;

            var dt = samples[i + 1].Time - samples[i].Time;
            if (dt <= TimeSpan.Zero)
                continue;
            if (dt > TrainingLoadCalculator.MaxGap)
                dt = TrainingLoadCalculator.MaxGap;

            var zone = IndexOf(samples[i].HeartRate!.Value, zones);
            seconds[zone] += dt.TotalSeconds;
        }

        return seconds.Select(s => (int)Math.Round(s)).ToArray();
    }

    public static int IndexOf(int hr, IReadOnlyList<ZoneBound> zones)
    {
        for (var i = 0; i < zones.Count; i++)
        {
            if (zones[i].MaxBpm is null || hr <= zones[i].MaxBpm)
                return i;
        }
        return zones.Count - 1;
    }
}
