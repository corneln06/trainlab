using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using TrainLab.Modules.Strava.Client;
using TrainLab.Modules.Strava.Connections;
using TrainLab.Modules.Strava.Persistence;
using TrainLab.SharedKernel.Contracts.Activities;
using TrainLab.SharedKernel.Contracts.Imports;
using TrainLab.SharedKernel.Events;

namespace TrainLab.Modules.Strava.Sync;

/// <summary>
/// Brings one user's new Strava activities into TrainLab: list what's new, skip what's already
/// here, download the streams of the rest and publish them as ActivityParsed.
/// </summary>
public sealed class StravaSyncService(
    StravaDbContext db,
    StravaClient strava,
    StravaTokenService tokens,
    StravaRateLimit rateLimit,
    IActivityLookup activities,
    IEventPublisher events,
    TimeProvider clock,
    ILogger<StravaSyncService> logger)
{
    private const int PageSize = 100;

    /// <summary>Activities are only fetched from this far back on the first sync.</summary>
    public static readonly TimeSpan FirstSyncHistory = TimeSpan.FromDays(365);

    public async Task<SyncResult> SyncAsync(Guid userId, CancellationToken ct)
    {
        var connection = await db.Connections.SingleOrDefaultAsync(c => c.UserId == userId, ct);
        if (connection is null)
            return new SyncResult(0, 0, 0);

        var result = new SyncResult(0, 0, 0);
        try
        {
            var accessToken = await tokens.GetAccessTokenAsync(connection, ct);
            var after = connection.SyncedUpTo ?? clock.GetUtcNow() - FirstSyncHistory;

            for (var page = 1; ; page++)
            {
                await WaitForBudgetAsync(ct);
                var batch = await strava.ListActivitiesAsync(accessToken, after, page, PageSize, ct);

                foreach (var summary in batch.OrderBy(a => a.StartDate))
                {
                    result = result.Add(await SyncOneAsync(userId, accessToken, summary, ct));

                    // Saved after every activity, so a stop halfway resumes from here.
                    if (connection.SyncedUpTo is null || summary.StartDate > connection.SyncedUpTo)
                        connection.SyncedUpTo = summary.StartDate;
                    await db.SaveChangesAsync(ct);
                }

                if (batch.Count < PageSize)
                    break;
            }

            connection.LastError = null;
        }
        catch (StravaRateLimitedException ex)
        {
            connection.LastError = ex.Message + " The sync continues automatically later.";
        }
        catch (StravaUnauthorizedException ex)
        {
            connection.LastError = ex.Message;
        }
        catch (Exception ex) when (ex is StravaApiException or HttpRequestException or TaskCanceledException
                                   && !ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Strava sync failed for user {UserId}", userId);
            connection.LastError = "Strava could not be reached. The sync will try again later.";
        }

        connection.LastSyncedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(CancellationToken.None);

        logger.LogInformation(
            "Strava sync for user {UserId}: {Imported} imported, {Duplicates} duplicates, {Skipped} skipped",
            userId, result.Imported, result.Duplicates, result.Skipped);
        return result;
    }

    private async Task<SyncResult> SyncOneAsync(
        Guid userId, string accessToken, StravaActivitySummary summary, CancellationToken ct)
    {
        if (await db.SyncedActivities.AnyAsync(a => a.StravaActivityId == summary.Id, ct))
            return new SyncResult(0, 0, 0);

        var record = new SyncedStravaActivity
        {
            StravaActivityId = summary.Id,
            UserId = userId,
            Name = Truncate(summary.Name, 300),
            SportType = Truncate(summary.Sport, 50),
            StartedAt = summary.StartDate,
            SyncedAt = clock.GetUtcNow(),
        };
        db.SyncedActivities.Add(record);

        if (summary.Manual)
        {
            record.Outcome = StravaSyncOutcome.Manual;
            return new SyncResult(0, 0, 1);
        }

        // Checked before downloading: Garmin usually got there first, and each download costs a request.
        if (await activities.FindSameWorkoutAsync(userId, summary.StartDate, summary.ElapsedTime, ct) is not null)
        {
            record.Outcome = StravaSyncOutcome.Duplicate;
            return new SyncResult(0, 1, 0);
        }

        await WaitForBudgetAsync(ct);
        var streams = await strava.GetStreamsAsync(accessToken, summary.Id, ct);
        var parsed = StravaActivityMapper.ToParsedActivity(summary, streams);

        await events.PublishAsync(new ActivityParsed(userId, ActivitySource.Strava(summary.Id), parsed), ct);
        record.Outcome = StravaSyncOutcome.Imported;
        return new SyncResult(1, 0, 0);
    }

    /// <summary>Waits out a full 15-minute window; stops for today if the daily budget is spent.</summary>
    private async Task WaitForBudgetAsync(CancellationToken ct)
    {
        var wait = rateLimit.WaitBeforeNextRequest()
            ?? throw new StravaRateLimitedException("Today's Strava request limit is used up.");
        if (wait > TimeSpan.Zero)
        {
            logger.LogInformation("Strava 15-minute limit nearly reached; waiting {Wait}", wait);
            await Task.Delay(wait, clock, ct);
        }
    }

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];
}

public sealed record SyncResult(int Imported, int Duplicates, int Skipped)
{
    public SyncResult Add(SyncResult other) =>
        new(Imported + other.Imported, Duplicates + other.Duplicates, Skipped + other.Skipped);
}
