using TrainLab.SharedKernel.Contracts.Athletes;
using TrainLab.SharedKernel.Events;

namespace TrainLab.Modules.Analytics.Recalculation;

/// <summary>Zones or heart-rate settings changed: queue the user for recalculation (fast, returns at once).</summary>
public sealed class AthleteMetricsChangedHandler(RecalculationQueue queue) : IEventHandler<AthleteMetricsChanged>
{
    public Task HandleAsync(AthleteMetricsChanged domainEvent, CancellationToken cancellationToken)
    {
        queue.Enqueue(domainEvent.UserId);
        return Task.CompletedTask;
    }
}
