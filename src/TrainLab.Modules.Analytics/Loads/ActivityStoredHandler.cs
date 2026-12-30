using TrainLab.SharedKernel.Contracts.Activities;
using TrainLab.SharedKernel.Events;

namespace TrainLab.Modules.Analytics.Loads;

/// <summary>A newly stored activity gets its training numbers straight away.</summary>
public sealed class ActivityStoredHandler(ActivityLoadCalculator calculator) : IEventHandler<ActivityStored>
{
    public Task HandleAsync(ActivityStored domainEvent, CancellationToken cancellationToken) =>
        calculator.CalculateAsync(domainEvent, cancellationToken);
}
