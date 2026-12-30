using Shouldly;

using TrainLab.Tools.BulkImport;

namespace TrainLab.UnitTests.Tools;

public sealed class FileBatcherTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("trainlab-bulk-");

    public void Dispose() => _folder.Delete(recursive: true);

    private FileInfo Create(string relativePath, int bytes)
    {
        var file = new FileInfo(Path.Combine(_folder.FullName, relativePath));
        file.Directory!.Create();
        File.WriteAllBytes(file.FullName, new byte[bytes]);
        return file;
    }

    [Fact]
    public void Finds_fit_files_in_subfolders_and_skips_others()
    {
        Create("a.fit", 10);
        Create("nested/B.FIT", 10);
        Create("notes.txt", 10);
        Create("empty.fit", 0);

        var found = FileBatcher.FindFitFiles(_folder.FullName).Select(f => f.Name).OrderBy(n => n, StringComparer.Ordinal);

        found.ShouldBe(["B.FIT", "a.fit"]);
    }

    [Fact]
    public void Batches_hold_at_most_twenty_files()
    {
        var files = Enumerable.Range(0, 45).Select(i => Create($"f{i}.fit", 10)).ToList();

        var batches = FileBatcher.Batch(files);

        batches.Select(b => b.Count).ShouldBe([20, 20, 5]);
    }
}
