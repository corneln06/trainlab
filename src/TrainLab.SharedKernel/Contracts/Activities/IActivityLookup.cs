namespace TrainLab.SharedKernel.Contracts.Activities;

/// <summary>
/// Implemented by the Activities module. Lets other modules ask "is this workout already
/// stored?" before doing expensive work (e.g. downloading it from Strava).
/// </summary>
public interface IActivityLookup
{
    /// <summary>The id of a stored activity that is the same workout, if any.</summary>
    Task<Guid?> FindSameWorkoutAsync(
        Guid userId, DateTimeOffset startedAt, double durationSeconds, CancellationToken ct);
}
