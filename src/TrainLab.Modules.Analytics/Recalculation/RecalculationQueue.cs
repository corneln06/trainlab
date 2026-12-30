using System.Collections.Concurrent;
using System.Threading.Channels;

namespace TrainLab.Modules.Analytics.Recalculation;

/// <summary>
/// Users whose training history must be recalculated. In memory on purpose:
/// a request lost in a restart only means the user saves their zones again or
/// presses "Recalculate"; a database table would be more robust but is not needed yet.
/// A user already waiting is not queued twice.
/// </summary>
public sealed class RecalculationQueue
{
    private readonly Channel<Guid> _channel = Channel.CreateUnbounded<Guid>();
    private readonly ConcurrentDictionary<Guid, byte> _pending = new();

    public void Enqueue(Guid userId)
    {
        if (_pending.TryAdd(userId, 0))
            _channel.Writer.TryWrite(userId);
    }

    public bool IsPending(Guid userId) => _pending.ContainsKey(userId);

    public async ValueTask<Guid> DequeueAsync(CancellationToken ct)
    {
        var userId = await _channel.Reader.ReadAsync(ct);
        _pending.TryRemove(userId, out _);
        return userId;
    }
}
