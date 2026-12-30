namespace TrainLab.Tools.BulkImport;

/// <summary>Finds .fit files and splits them into upload batches the API accepts.</summary>
public static class FileBatcher
{
    /// <summary>Same limits as the API's UploadOptions defaults.</summary>
    public const int MaxFilesPerBatch = 20;
    public const long MaxFileBytes = 20 * 1024 * 1024;

    /// <summary>Batches also stay under this many bytes, well below the request size limit.</summary>
    public const long MaxBatchBytes = 100 * 1024 * 1024;

    public static List<FileInfo> FindFitFiles(string folder) =>
        new DirectoryInfo(folder)
            .EnumerateFiles("*", SearchOption.AllDirectories)
            .Where(f => f.Extension.Equals(".fit", StringComparison.OrdinalIgnoreCase))
            .Where(f => f.Length is > 0 and <= MaxFileBytes)
            .OrderBy(f => f.LastWriteTimeUtc) // oldest first: the PMC builds up in order
            .ToList();

    public static List<List<FileInfo>> Batch(IEnumerable<FileInfo> files)
    {
        var batches = new List<List<FileInfo>>();
        var current = new List<FileInfo>();
        long currentBytes = 0;

        foreach (var file in files)
        {
            if (current.Count == MaxFilesPerBatch || (current.Count > 0 && currentBytes + file.Length > MaxBatchBytes))
            {
                batches.Add(current);
                current = [];
                currentBytes = 0;
            }
            current.Add(file);
            currentBytes += file.Length;
        }

        if (current.Count > 0)
            batches.Add(current);
        return batches;
    }
}
