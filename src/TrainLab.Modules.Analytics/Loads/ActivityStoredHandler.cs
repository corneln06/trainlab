using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using TrainLab.Modules.Analytics.Calculations;
using TrainLab.Modules.Analytics.Persistence;
using TrainLab.SharedKernel.Contracts.Activities;
using TrainLab.SharedKernel.Contracts.Athletes;
using TrainLab.SharedKernel.Events;

namespace TrainLab.Modules.Analytics.Loads;

/// <summary>Computes training load, decoupling and time in zones for a newly stored activity.</summary>
public sealed class ActivityStoredHandler(
    AnalyticsDbContext db,
    IAthleteMetricsProvider athletes,
    TimeProvider clock,
    ILogger<ActivityStoredHandler> logger) : IEventHandler<ActivityStored>
{
    public async Task HandleAsync(ActivityStored e, CancellationToken cancellationToken)
    {
        var date = DateOnly.FromDateTime(e.StartedAt.UtcDateTime);
        var metrics = await athletes.GetAsync(e.UserId, e.Sport, date, cancellationToken);
        var samples = e.Samples.Select(s => new HrSample(s.Time, s.HeartRate, s.SpeedMps)).ToList();

        var load = TrainingLoadCalculator.Calculate(samples, metrics.RestingHr, metrics.MaxHr, metrics.Lthr);
        var heartRates = samples.Where(s => s.HeartRate is > 0).Select(s => s.HeartRate!.Value).ToList();
        double? intensity = metrics.Lthr is > 0 && heartRates.Count > 0
            ? heartRates.Average() / metrics.Lthr.Value
            : null;

        // Upsert: handling the same activity again replaces the old numbers.
        var row = await db.ActivityLoads.SingleOrDefaultAsync(l => l.ActivityId == e.ActivityId, cancellationToken);
        if (row is null)
        {
            row = new ActivityLoad { ActivityId = e.ActivityId, Sport = e.Sport };
            db.ActivityLoads.Add(row);
        }

        row.UserId = e.UserId;
        row.Sport = e.Sport;
        row.StartedAt = e.StartedAt;
        row.Date = date;
        row.MovingSeconds = e.TimerSeconds;
        row.Load = load?.Load;
        row.LoadMethod = load?.Method;
        row.IntensityFactor = intensity;
        row.DecouplingPercent = DecouplingCalculator.Calculate(samples);
        row.ZoneNames = metrics.Zones.Select(z => z.Name).ToArray();
        row.ZoneSeconds = ZoneTimeCalculator.Calculate(samples, metrics.Zones);
        row.CalculatedAt = clock.GetUtcNow();

        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Activity {ActivityId}: load {Load} ({Method}), decoupling {Decoupling}",
            e.ActivityId, row.Load, row.LoadMethod, row.DecouplingPercent);
    }
}
