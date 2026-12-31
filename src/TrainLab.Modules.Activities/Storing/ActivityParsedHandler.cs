using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using TrainLab.Modules.Activities.Persistence;
using TrainLab.SharedKernel.Contracts.Activities;
using TrainLab.SharedKernel.Contracts.Imports;
using TrainLab.SharedKernel.Events;

namespace TrainLab.Modules.Activities.Storing;

/// <summary>Stores a parsed workout (FIT file or Strava) as an activity with its per-second samples.</summary>
public sealed class ActivityParsedHandler(
    ActivitiesDbContext db,
    IActivityLookup lookup,
    TimeProvider clock,
    IEventPublisher events,
    ILogger<ActivityParsedHandler> logger) : IEventHandler<ActivityParsed>
{
    public async Task HandleAsync(ActivityParsed domainEvent, CancellationToken cancellationToken)
    {
        var source = domainEvent.Source;

        // Idempotent: a retried import job or a second Strava sync must not store it twice.
        var exists = source.RawFileId is { } rawFileId
            ? await db.Activities.AnyAsync(a => a.RawFileId == rawFileId, cancellationToken)
            : await db.Activities.AnyAsync(
                a => a.UserId == domainEvent.UserId && a.Source == source.Kind && a.ExternalId == source.ExternalId,
                cancellationToken);
        if (exists)
        {
            logger.LogInformation("Activity from {Source} already stored", source);
            return;
        }

        var activity = ActivityMapper.ToActivity(
            domainEvent.Activity, domainEvent.UserId, source, clock.GetUtcNow());

        // The same workout from another source (Garmin syncs to Strava): keep the first one.
        var duplicateOf = await lookup.FindSameWorkoutAsync(
            activity.UserId, activity.StartedAt, activity.ElapsedSeconds, cancellationToken);
        if (duplicateOf is not null)
        {
            logger.LogInformation(
                "Skipped {Source}: same workout as activity {ActivityId}", source, duplicateOf);
            return;
        }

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
            "Stored activity {ActivityId} ({Sport}, {Samples} samples) from {Source}",
            activity.Id, activity.Sport, samples.Count, source);
    }
}