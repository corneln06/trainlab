using TrainLab.Modules.Analytics.Calculations;

namespace TrainLab.Modules.Analytics.Loads;

/// <summary>Analytics' own copy of what it computed for one activity.</summary>
public class ActivityLoad
{
    /// <summary>The Activities module's id. Plain key: no FK across modules.</summary>
    public Guid ActivityId { get; set; }
    public Guid UserId { get; set; }
    public required string Sport { get; set; }
    public DateTimeOffset StartedAt { get; set; }

    /// <summary>The day the load counts for in the PMC (UTC date of the start).</summary>
    public DateOnly Date { get; set; }

    public double MovingSeconds { get; set; }

    /// <summary>Null when the athlete has no LTHR for this sport or there is no HR.</summary>
    public double? Load { get; set; }
    public LoadMethod? LoadMethod { get; set; }

    /// <summary>Average HR / LTHR.</summary>
    public double? IntensityFactor { get; set; }

    public double? DecouplingPercent { get; set; }

    public string[] ZoneNames { get; set; } = [];
    public int[] ZoneSeconds { get; set; } = [];

    public DateTimeOffset CalculatedAt { get; set; }
}
