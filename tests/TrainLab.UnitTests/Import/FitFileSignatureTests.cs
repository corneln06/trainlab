using Shouldly;

using TrainLab.Modules.Import.Uploads;

namespace TrainLab.UnitTests.Import;

public class FitFileSignatureTests
{
    private static FileStream OpenGoldenFile(string fileName) =>
        File.OpenRead(Path.Combine(AppContext.BaseDirectory, "TestData", "fit", fileName));

    [Theory]
    [InlineData("outside_run.fit")]
    [InlineData("treadmill_run.fit")]
    [InlineData("long_run.fit")]
    [InlineData("intervals_run.fit")]
    [InlineData("runwithpause.fit")]
    [InlineData("outdoor-cycling.fit")]
    [InlineData("swimpool_training.fit")]
    public async Task Real_fit_files_are_recognised(string fileName)
    {
        await using var stream = OpenGoldenFile(fileName);

        var result = await FitFileSignature.IsFitAsync(stream);

        result.ShouldBeTrue();
    }

    [Fact]
    public async Task File_that_is_not_fit_is_rejected()
    {
        await using var stream = OpenGoldenFile("not-a-fit.fit");

        var result = await FitFileSignature.IsFitAsync(stream);

        result.ShouldBeFalse();
    }

    [Fact]
    public async Task Truncated_file_with_valid_header_passes_signature_check()
    {
        // The header is intact; rejecting the broken body is the parser's job (I-03).
        await using var stream = OpenGoldenFile("corrupt-truncated.fit");

        var result = await FitFileSignature.IsFitAsync(stream);

        result.ShouldBeTrue();
    }

    [Fact]
    public async Task Empty_stream_is_rejected()
    {
        using var stream = new MemoryStream();

        var result = await FitFileSignature.IsFitAsync(stream);

        result.ShouldBeFalse();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(11)]
    public async Task Stream_shorter_than_header_is_rejected(int length)
    {
        var bytes = new byte[length];
        bytes[0] = 12; // valid header size, so only the length can make it fail
        using var stream = new MemoryStream(bytes);

        var result = await FitFileSignature.IsFitAsync(stream);

        result.ShouldBeFalse();
    }

    [Fact]
    public async Task Valid_header_size_without_fit_marker_is_rejected()
    {
        var bytes = new byte[12];
        bytes[0] = 12;
        using var stream = new MemoryStream(bytes);

        var result = await FitFileSignature.IsFitAsync(stream);

        result.ShouldBeFalse();
    }

    [Fact]
    public async Task Fit_marker_with_invalid_header_size_is_rejected()
    {
        var bytes = new byte[12];
        bytes[0] = 99;
        ".FIT"u8.CopyTo(bytes.AsSpan(8));
        using var stream = new MemoryStream(bytes);

        var result = await FitFileSignature.IsFitAsync(stream);

        result.ShouldBeFalse();
    }

    [Theory]
    [InlineData(12)]
    [InlineData(14)]
    public async Task Minimal_valid_header_is_recognised(byte headerSize)
    {
        var bytes = new byte[headerSize];
        bytes[0] = headerSize;
        ".FIT"u8.CopyTo(bytes.AsSpan(8));
        using var stream = new MemoryStream(bytes);

        var result = await FitFileSignature.IsFitAsync(stream);

        result.ShouldBeTrue();
    }
}