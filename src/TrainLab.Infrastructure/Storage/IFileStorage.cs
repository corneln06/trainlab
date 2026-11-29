namespace TrainLab.Infrastructure.Storage;

public interface IFileStorage
{
    Task<string> SaveAsync(Stream fileContent, CancellationToken ct = default);
    Task<Stream> OpenReadAsync(string key, CancellationToken ct = default);
    Task DeleteAsync(string key, CancellationToken ct = default);
}