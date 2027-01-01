using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using TrainLab.Infrastructure.Storage;
using TrainLab.Modules.Import.Parsing;
using TrainLab.Modules.Import.Persistence;
using TrainLab.Modules.Import.Uploads;
using TrainLab.SharedKernel.Contracts.Imports;
using TrainLab.SharedKernel.Events;

namespace TrainLab.Modules.Import.Processing;

public sealed class ImportWorker(
    IServiceScopeFactory scopeFactory,
    TimeProvider clock,
    ILogger<ImportWorker> logger) : BackgroundService
{
    private static readonly TimeSpan IdleDelay = TimeSpan.FromSeconds(2);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var recovered = false;

        while (!stoppingToken.IsCancellationRequested)
        {
            var processedJob = false;

            try
            {
                // Runs once, but inside the loop so a missing table at startup
                // (migrations not applied yet) just retries instead of killing the worker.
                if (!recovered)
                {
                    await RequeueInterruptedJobsAsync(stoppingToken);
                    recovered = true;
                }

                processedJob = await ProcessNextJobAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                // Never let an exception escape: that would stop the worker for good.
                logger.LogError(ex, "Import worker iteration failed");
            }

            // Busy: go straight to the next job. Idle: wait a moment.
            if (!processedJob)
            {
                try
                {
                    await Task.Delay(IdleDelay, clock, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }

    /// <summary>Jobs left in Processing by a crash or restart go back to the queue.</summary>
    private async Task RequeueInterruptedJobsAsync(CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ImportDbContext>();

        var requeued = await db.ImportJobs
            .Where(j => j.Status == ImportStatus.Processing)
            .ExecuteUpdateAsync(s => s.SetProperty(j => j.Status, ImportStatus.Queued), ct);

        if (requeued > 0)
            logger.LogWarning("Re-queued {Count} interrupted import job(s)", requeued);
    }

    /// <returns>true if a job was processed, false if the queue was empty.</returns>
    private async Task<bool> ProcessNextJobAsync(CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ImportDbContext>();
        var storage = scope.ServiceProvider.GetRequiredService<IFileStorage>();
        var parser = scope.ServiceProvider.GetRequiredService<IFitParser>();
        var events = scope.ServiceProvider.GetRequiredService<IEventPublisher>();

        var job = await db.ImportJobs
            .Where(j => j.Status == ImportStatus.Queued)
            .OrderBy(j => j.CreatedAt)
            .FirstOrDefaultAsync(ct);

        if (job is null)
            return false;

        // Claim the job before the slow part.
        job.Status = ImportStatus.Processing;
        job.StartedAt = clock.GetUtcNow();
        job.Attempts++;
        await db.SaveChangesAsync(ct);

        try
        {
            var rawFile = await db.RawFiles.SingleAsync(f => f.Id == job.RawFileId, ct);

            await using var stream = await storage.OpenReadAsync(rawFile.StorageKey, ct);
            var activity = parser.Parse(stream);

            // Hand the parsed file to the Activities module. Only once it is stored
            // does the job count as completed; if storing throws, the job fails.
            await events.PublishAsync(new ActivityParsed(job.UserId, ActivitySource.FitFile(rawFile.Id), activity), ct);

            job.Status = ImportStatus.Completed;
            job.Error = null;

            logger.LogInformation(
                "Import job {JobId} completed: {Sessions} session(s), {Records} records, started {Start}",
                job.Id, activity.Sessions.Count, activity.Records.Count, activity.StartTime);
        }
        catch (InvalidFitFileException ex)
        {
            job.Status = ImportStatus.Failed;
            job.Error = ex.Message;
            logger.LogInformation("Import job {JobId} rejected: {Reason}", job.Id, ex.Message);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            job.Status = ImportStatus.Failed;
            job.Error = "Unexpected error while processing the file.";
            logger.LogError(ex, "Import job {JobId} failed unexpectedly", job.Id);
        }

        job.FinishedAt = clock.GetUtcNow();
        // Record the outcome even if shutdown was requested meanwhile.
        await db.SaveChangesAsync(CancellationToken.None);
        return true;
    }
}