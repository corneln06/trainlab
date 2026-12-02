namespace TrainLab.Modules.Import.Uploads;

public class RawFile
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public required string StorageKey { get; set; }
    public required string Sha256 { get; set; }
    public required string OriginalFileName { get; set; }
    public long SizeBytes { get; set; }
    public DateTimeOffset UploadAt { get; set; }
    
}