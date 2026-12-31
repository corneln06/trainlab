using TrainLab.SharedKernel.Events;

namespace TrainLab.SharedKernel.Contracts.Imports;

/// <summary>
/// Published when a workout was read from somewhere (a FIT file upload, Strava, ...).
/// The Activities module stores it. The source makes handling idempotent.
/// </summary>
public sealed record ActivityParsed(
    Guid UserId,
    ActivitySource Source,
    ParsedActivity Activity) : IDomainEvent;
