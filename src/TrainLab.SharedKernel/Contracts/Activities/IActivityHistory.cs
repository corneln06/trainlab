namespace TrainLab.SharedKernel.Contracts.Activities;

/// <summary>
/// The Activities module's public read API: replays a user's stored activities in the
/// same shape as <see cref="ActivityStored"/>, so other modules can rebuild what they
/// derived from them (for example training load after the zones changed).
/// </summary>
public interface IActivityHistory
{
    /// <summary>Oldest first, one activity (with its samples) at a time, to keep memory flat.</summary>
    IAsyncEnumerable<ActivityStored> ReplayAsync(Guid userId, CancellationToken ct);
}
