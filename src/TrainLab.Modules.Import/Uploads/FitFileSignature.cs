namespace TrainLab.Modules.Import.Uploads;

public class FitFileSignature
{
    private const int MinHeaderSize = 12;
    public static async Task<bool> IsFitAsync(Stream stream,
        CancellationToken ct = default)
    {
        byte[] buffer = new byte[MinHeaderSize];
        var read = await stream.ReadAtLeastAsync(buffer, 12, throwOnEndOfStream: false,
             ct);
        if (read < MinHeaderSize)
        {
            return false;
        }
        if (buffer[0] is not (12 or 14))
        {
            return false;
        }

        if (!buffer.AsSpan(8, 4).SequenceEqual(".FIT"u8))
        {
            return false;
        }
        return true;
    }
}