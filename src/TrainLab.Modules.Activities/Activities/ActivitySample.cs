namespace TrainLab.Modules.Activities.Activities;

public class ActivitySample
{
    public Guid ActivityId { get; set; }
    public DateTimeOffset Time  { get; set; }
    public int? HeartRate { get; set; }
    public double? SpeedMps { get; set; }
    public double? DistanceMeters { get; set; }
    public double? AltitudeMeters { get; set; }
    public int? Power { get; set; }
    public int? Cadence { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
}