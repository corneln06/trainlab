using TrainLab.SharedKernel.Events;

namespace TrainLab.SharedKernel.Contracts.Athletes;

/// <summary>
/// Published by Profile when something that affects training load changes
/// (resting/max HR, time zone, a new zone set). Analytics recalculates in the background.
/// </summary>
public sealed record AthleteMetricsChanged(Guid UserId) : IDomainEvent;
