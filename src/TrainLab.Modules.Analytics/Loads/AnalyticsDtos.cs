using TrainLab.Modules.Analytics.Calculations;

namespace TrainLab.Modules.Analytics.Loads;

public record ZoneTimeDto(string Zone, int Seconds);

public record ActivityLoadDto(
    Guid ActivityId,
    double? Load,
    LoadMethod? LoadMethod,
    double? IntensityFactor,
    double? DecouplingPercent,
    IReadOnlyList<ZoneTimeDto> TimeInZones)
{
    public static ActivityLoadDto From(ActivityLoad l) => new(
        l.ActivityId, l.Load, l.LoadMethod, l.IntensityFactor, l.DecouplingPercent,
        l.ZoneNames.Zip(l.ZoneSeconds, (z, s) => new ZoneTimeDto(z, s)).ToList());
}

public record PmcDayDto(DateOnly Date, double Load, double Ctl, double Atl, double Tsb)
{
    public static PmcDayDto From(PmcDay d) => new(
        d.Date, Math.Round(d.Load, 1), Math.Round(d.Ctl, 1), Math.Round(d.Atl, 1), Math.Round(d.Tsb, 1));
}

public record WeekDto(DateOnly WeekStart, double Load, double MovingSeconds, int Activities);

/// <summary>Pending = queued and not yet picked up by the worker.</summary>
public record RecalculationStatusDto(bool Pending);
