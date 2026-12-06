namespace TrainLab.Modules.Import.Uploads;

public enum ImportFileOutcome
{
    Queued,
    Duplicate,
    Rejected
}

public record ImportFileResult(
    string FileName,
    ImportFileOutcome Outcome,
    Guid? JobId,
    string? Reason);

public record ImportJobDto(
    Guid Id,
    string FileName,
    ImportStatus Status,
    string? Error,
    DateTimeOffset CreatedAt,
    DateTimeOffset? FinishedAt);
public record ImportUploadResponse(IReadOnlyList<ImportFileResult> Files);