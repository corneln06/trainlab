using System.Runtime.CompilerServices;

using Microsoft.EntityFrameworkCore;

using TrainLab.Modules.Activities.Persistence;
using TrainLab.SharedKernel.Contracts.Activities;

namespace TrainLab.Modules.Activities.Storing;

/// <summary>Activities' implementation of the cross-module replay API.</summary>
public sealed class ActivityHistory(ActivitiesDbContext db) : IActivityHistory
{
    public async IAsyncEnumerable<ActivityStored> ReplayAsync(
        Guid userId, [EnumeratorCancellation] CancellationToken ct)
    {
        var activities = await db.Activities.AsNoTracking()
            .Where(a => a.UserId == userId)
            .OrderBy(a => a.StartedAt)
            .Select(a => new { a.Id, a.Sport, a.StartedAt, a.TimerSeconds })
            .ToListAsync(ct);

        foreach (var a in activities)
        {
            var samples = await db.ActivitySamples.AsNoTracking()
                .Where(s => s.ActivityId == a.Id)
                .OrderBy(s => s.Time)
                .Select(s => new StoredSample(s.Time, s.HeartRate, s.SpeedMps, s.Latitude, s.Longitude))
                .ToListAsync(ct);

            yield return new ActivityStored(a.Id, userId, a.Sport, a.StartedAt, a.TimerSeconds, samples);
        }
    }
}
