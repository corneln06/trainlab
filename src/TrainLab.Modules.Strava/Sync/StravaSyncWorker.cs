using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using TrainLab.Modules.Strava.Persistence;

namespace TrainLab.Modules.Strava.Sync;

/// <summary>
/// Polls Strava: every SyncIntervalMinutes it queues all connected users, and it syncs whoever
/// is queued (also after "Sync now" or a new connection), one user at a time. Webhooks will
/// replace the timer once the app has a public URL.
/// </summary>
public sealed class StravaSyncWorker(
    StravaSyncQueue queue,
    IServiceScopeFactory scopeFactory,
    IOptions<StravaOptions> options,
    TimeProvider clock,
    ILogger<StravaSyncWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.IsConfigured)
        {
            logger.LogInformation("Strava is not configured (Strava:ClientId/ClientSecret); sync is off");
            return;
        }

        await Task.WhenAll(ScheduleAsync(stoppingToken), ProcessAsync(stoppingToken));
    }

    private async Task ScheduleAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(Math.Max(options.Value.SyncIntervalMinutes, 1)), clock);
        try
        {
            do
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<StravaDbContext>();
                foreach (var userId in await db.Connections.Select(c => c.UserId).ToListAsync(ct))
                    queue.Enqueue(userId);
            } while (await timer.WaitForNextTickAsync(ct));
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Scheduling Strava syncs failed; periodic sync stopped");
        }
    }

    private async Task ProcessAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            Guid userId;
            try
            {
                userId = await queue.DequeueAsync(ct);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<StravaSyncService>().SyncAsync(userId, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                // One user's failure must not stop syncing for everyone else.
                logger.LogError(ex, "Strava sync crashed for user {UserId}", userId);
            }
            finally
            {
                queue.Finished(userId);
            }
        }
    }
}
