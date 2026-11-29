using Microsoft.Extensions.Options;

using Shouldly;

using TrainLab.Infrastructure;
using TrainLab.Infrastructure.Storage;

namespace TrainLab.UnitTests.Storage;

public class LocalFileStorageTests : IDisposable
{
    private readonly string _root =
        Path.Combine(Path.GetTempPath(), "trainlab-tests", Guid.NewGuid().ToString("N"));

    private readonly LocalFileStorage _storage;

    public LocalFileStorageTests()
    {
        _storage = new LocalFileStorage(Options.Create(new StorageOptions { RootPath = _root }));
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public async Task Saved_file_can_be_read_back()
    {
        byte[] content = [1, 2, 3, 4, 5];

        var key = await _storage.SaveAsync(new MemoryStream(content));

        await using var stored = await _storage.OpenReadAsync(key);
        using var copy = new MemoryStream();
        await stored.CopyToAsync(copy);

        copy.ToArray().ShouldBe(content);
    }

    [Fact]
    public async Task File_is_stored_inside_the_root_folder()
    {
        var key = await _storage.SaveAsync(new MemoryStream([1, 2, 3]));

        var expectedPath = Path.Combine(_root, key[..2], key);
        File.Exists(expectedPath).ShouldBeTrue();
    }

    [Fact]
    public async Task Each_save_gets_a_new_key()
    {
        var first = await _storage.SaveAsync(new MemoryStream([1]));
        var second = await _storage.SaveAsync(new MemoryStream([1]));

        first.ShouldNotBe(second);
    }

    [Fact]
    public async Task Deleted_file_cannot_be_opened()
    {
        var key = await _storage.SaveAsync(new MemoryStream([1, 2, 3]));

        await _storage.DeleteAsync(key);

        await Should.ThrowAsync<FileNotFoundException>(() => _storage.OpenReadAsync(key));
    }

    [Fact]
    public async Task Deleting_twice_does_not_throw()
    {
        var key = await _storage.SaveAsync(new MemoryStream([1, 2, 3]));
        await _storage.DeleteAsync(key);

        await Should.NotThrowAsync(() => _storage.DeleteAsync(key));
    }

    [Theory]
    [InlineData("../secret")]
    [InlineData("..\\secret")]
    [InlineData("ab/cd")]
    [InlineData("/etc/passwd")]
    [InlineData("")]
    [InlineData("a")]
    public void Unsafe_keys_are_rejected(string key)
    {
        Should.Throw<ArgumentException>(() => _storage.OpenReadAsync(key));
        Should.Throw<ArgumentException>(() => _storage.DeleteAsync(key));
    }
}