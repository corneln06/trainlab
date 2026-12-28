using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using TrainLab.Modules.Activities.Persistence;
using TrainLab.SharedKernel.Contracts.Activities;
using TrainLab.SharedKernel.Contracts.Imports;
using TrainLab.SharedKernel.Events;

namespace TrainLab.Modules.Activities.Storing;

/// <summary>Stores a parsed FIT file as an activity with its per-second samples.</summary>
public sealed class ActivityParsedHandler(
    ActivitiesDbContext db,
    TimeProvider clock,
    IEventPublisher events,
    ILogger<ActivityParsedHandler> logger) : IEventHandler<ActivityParsed>
{
    public async Task HandleAsync(ActivityParsed domainEvent, CancellationToken cancellationToken)
    {
        // Idempotent: a retried import job must not store the same file twice.
        var exists = await db.Activities
            .AnyAsync(a => a.RawFileId == domainEvent.RawFileId, cancellationToken);
        if (exists)
        {
            logger.LogInformation("Activity for raw file {RawFileId} already stored", domainEvent.RawFileId);
            return;
        }

        var activity = ActivityMapper.ToActivity(
            domainEvent.Activity, domainEvent.UserId, domainEvent.RawFileId, clock.GetUtcNow());
        var samples = ActivityMapper.ToSamples(domainEvent.Activity, activity.Id);

        db.Activities.Add(activity);
        db.ActivitySamples.AddRange(samples);
        await db.SaveChangesAsync(cancellationToken);

        // Let Analytics (training load) and Maps (heatmap) do their part. Best effort:
        // the activity is already saved, so a bug there must not fail the import.
        try
        {
            await events.PublishAsync(new ActivityStored(
                activity.Id, activity.UserId, activity.Sport, activity.StartedAt, activity.TimerSeconds,
                samples.Select(s => new StoredSample(s.Time, s.HeartRate, s.SpeedMps, s.Latitude, s.Longitude)).ToList()),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Follow-up processing failed for activity {ActivityId}", activity.Id);
        }

        logger.LogInformation(
            "Stored activity {ActivityId} ({Sport}, {Samples} samples) for raw file {RawFileId}",
            activity.Id, activity.Sport, samples.Count, domainEvent.RawFileId);
    }
}
