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

public record ImportUploadResponse(IReadOnlyList<ImportFileResult> Files);