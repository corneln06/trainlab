using Microsoft.EntityFrameworkCore;

using TrainLab.Modules.Activities.Persistence;
using TrainLab.SharedKernel.Contracts.Activities;

namespace TrainLab.Modules.Activities.Storing;

/// <summary>Activities' implementation of "is this workout already stored?".</summary>
public sealed class ActivityLookup(ActivitiesDbContext db) : IActivityLookup
{
    /// <summary>Longest workout we look back for (an ultra or a long ride that overlaps).</summary>
    private static readonly TimeSpan LookBack = TimeSpan.FromHours(24);

    public async Task<Guid?> FindSameWorkoutAsync(
        Guid userId, DateTimeOffset startedAt, double durationSeconds, CancellationToken ct)
    {
        var from = startedAt - LookBack;
        var to = startedAt.AddSeconds(Math.Max(durationSeconds, 0)) + SameWorkout.StartTolerance;

        var candidates = await db.Activities.AsNoTracking()
            .Where(a => a.UserId == userId && a.StartedAt >= from && a.StartedAt <= to)
            .Select(a => new { a.Id, a.StartedAt, a.ElapsedSeconds })
            .ToListAsync(ct);

        return candidates
            .Where(a => SameWorkout.Matches(a.StartedAt, a.ElapsedSeconds, startedAt, durationSeconds))
            .Select(a => (Guid?)a.Id)
            .FirstOrDefault();
    }
}
