using TrainLab.SharedKernel.Events;

namespace TrainLab.SharedKernel.Contracts.Activities;

/// <summary>
/// Published by the Activities module once an activity and its samples are saved.
/// Analytics (load, decoupling) and Maps (heatmap) build on it without reading Activities' tables.
/// </summary>
public sealed record ActivityStored(
    Guid ActivityId,
    Guid UserId,
    string Sport,
    DateTimeOffset StartedAt,
    double TimerSeconds,
    IReadOnlyList<StoredSample> Samples) : IDomainEvent;

/// <summary>The per-second values downstream modules need.</summary>
public sealed record StoredSample(
    DateTimeOffset Time,
    int? HeartRate,
    double? SpeedMps,
    double? Latitude,
    double? Longitude);
