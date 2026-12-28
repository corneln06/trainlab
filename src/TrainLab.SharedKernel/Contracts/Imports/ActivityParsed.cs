using TrainLab.SharedKernel.Events;

namespace TrainLab.SharedKernel.Contracts.Imports;

/// <summary>
/// Published by the Import module after a FIT file was parsed successfully.
/// The Activities module stores it. RawFileId makes handling idempotent.
/// </summary>
public sealed record ActivityParsed(
    Guid UserId,
    Guid RawFileId,
    ParsedActivity Activity) : IDomainEvent;
