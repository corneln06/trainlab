using Microsoft.Extensions.Options;

namespace TrainLab.Infrastructure.Storage;

public  class LocalFileStorage(IOptions<StorageOptions> options) : IFileStorage
{
    private readonly string _root = Path.GetFullPath(options.Value.RootPath);
    public async Task<string> SaveAsync(Stream fileContent, CancellationToken ct = default)
    {
        string key = Guid.NewGuid().ToString("N");
        string filePath = PathFor(key);
        string folder = Path.GetDirectoryName(filePath)!;
        Directory.CreateDirectory(folder);
        
        await using var file = new FileStream(filePath, FileMode.CreateNew, FileAccess.Write);
        
         await fileContent.CopyToAsync(file, ct);

         return key;
    }

    public Task<Stream> OpenReadAsync(string key, CancellationToken ct = default)
    { 
        ct.ThrowIfCancellationRequested();
      return Task.FromResult<Stream>(File.OpenRead(PathFor(key)));
    }

    public Task DeleteAsync(string key, CancellationToken ct = default)
    {
       File.Delete(PathFor(key));
        return Task.CompletedTask;
    }

    private string PathFor(string key)
    {
        if ( key.Length < 2 || !key.All(char.IsAsciiLetterOrDigit))
        {
            throw new ArgumentException("Invalid storage key", nameof(key));
        }
        var fullPath = Path.GetFullPath(Path.Combine(_root, key[..2], key));
        if (!fullPath.StartsWith(_root + Path.DirectorySeparatorChar,
                StringComparison.Ordinal))
        {
            throw new ArgumentException("Invalid storage key", nameof(key));
        }
        return fullPath;
    }
}