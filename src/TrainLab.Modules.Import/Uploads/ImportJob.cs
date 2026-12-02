namespace TrainLab.Modules.Import.Uploads;

public class ImportJob
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid RawFileId { get; set; }
    public enum ImportStatus
    {
        Queued, Processing, Completed, Failed
    }

    public ImportStatus Status { get; set; } = ImportStatus.Queued;
    public string? Error { get; set; }
    public int Attempts { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }
}