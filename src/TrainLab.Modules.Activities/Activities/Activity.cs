namespace TrainLab.Modules.Activities.Activities;

/// <summary>One stored workout: the summary of one FIT file or one synced Strava activity.</summary>
public class Activity
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }

    /// <summary>Where it came from: "FitFile" or "Strava" (see ActivitySource).</summary>
    public string Source { get; set; } = "FitFile";

    /// <summary>The Import module's raw file, for FIT uploads. Plain column: no FK across modules. Unique.</summary>
    public Guid? RawFileId { get; set; }

    /// <summary>The id at the external service (e.g. the Strava activity id). Unique per user and source.</summary>
    public string? ExternalId { get; set; }

    public required string Sport { get; set; }
    public string? SubSport { get; set; }

    /// <summary>When the workout started (UTC).</summary>
    public DateTimeOffset StartedAt { get; set; }

    /// <summary>Clock time including pauses.</summary>
    public double ElapsedSeconds { get; set; }

    /// <summary>Moving time without pauses.</summary>
    public double TimerSeconds { get; set; }

    public double? DistanceMeters { get; set; }
    public int? AverageHeartRate { get; set; }
    public int? MaxHeartRate { get; set; }

    /// <summary>When the import stored it.</summary>
    public DateTimeOffset CreatedAt { get; set; }
}
