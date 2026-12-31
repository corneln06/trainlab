using System.Collections.Concurrent;
using System.Threading.Channels;

namespace TrainLab.Modules.Strava.Sync;

/// <summary>
/// Users waiting for a Strava sync, plus the one being synced right now. In memory: the periodic
/// timer re-queues every connected user anyway, so nothing is lost for long after a restart.
/// </summary>
public sealed class StravaSyncQueue
{
    private readonly Channel<Guid> _channel = Channel.CreateUnbounded<Guid>();
    private readonly ConcurrentDictionary<Guid, byte> _pending = new();
    private readonly ConcurrentDictionary<Guid, byte> _running = new();

    public void Enqueue(Guid userId)
    {
        if (_pending.TryAdd(userId, 0))
            _channel.Writer.TryWrite(userId);
    }

    public bool IsBusy(Guid userId) => _pending.ContainsKey(userId) || _running.ContainsKey(userId);

    public async ValueTask<Guid> DequeueAsync(CancellationToken ct)
    {
        var userId = await _channel.Reader.ReadAsync(ct);
        _running.TryAdd(userId, 0);
        _pending.TryRemove(userId, out _);
        return userId;
    }

    public void Finished(Guid userId) => _running.TryRemove(userId, out _);
}
