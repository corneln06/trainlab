namespace TrainLab.Modules.Analytics.Calculations;

/// <summary>The slice of a sample that the calculations need.</summary>
public readonly record struct HrSample(DateTimeOffset Time, int? HeartRate, double? SpeedMps);
