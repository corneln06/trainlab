using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using TrainLab.Modules.Analytics.Loads;
using TrainLab.SharedKernel.Contracts.Activities;

namespace TrainLab.Modules.Analytics.Recalculation;

/// <summary>
/// Recalculates every activity of a queued user, one activity at a time.
/// Runs in the background so saving zones stays instant even with years of history.
/// </summary>
public sealed class LoadRecalculationWorker(
    RecalculationQueue queue,
    IServiceScopeFactory scopeFactory,
    ILogger<LoadRecalculationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            Guid userId;
            try
            {
                userId = await queue.DequeueAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            try
            {
                var count = await RecalculateAsync(userId, stoppingToken);
                logger.LogInformation("Recalculated {Count} activities for user {UserId}", count, userId);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                // Never let one user's failure stop the worker.
                logger.LogError(ex, "Recalculation failed for user {UserId}", userId);
            }
        }
    }

    private async Task<int> RecalculateAsync(Guid userId, CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var history = scope.ServiceProvider.GetRequiredService<IActivityHistory>();

        var count = 0;
        await foreach (var activity in history.ReplayAsync(userId, ct))
        {
            // A fresh scope per activity keeps the DbContext's change tracker small.
            await using var activityScope = scopeFactory.CreateAsyncScope();
            var calculator = activityScope.ServiceProvider.GetRequiredService<ActivityLoadCalculator>();
            await calculator.CalculateAsync(activity, ct);
            count++;
        }
        return count;
    }
}
