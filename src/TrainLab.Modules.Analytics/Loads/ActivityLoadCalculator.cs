using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using TrainLab.Modules.Analytics.Calculations;
using TrainLab.Modules.Analytics.Persistence;
using TrainLab.SharedKernel.Contracts.Activities;
using TrainLab.SharedKernel.Contracts.Athletes;

namespace TrainLab.Modules.Analytics.Loads;

/// <summary>
/// Computes and saves load, intensity, decoupling and time in zones for one activity.
/// Used for new activities and when recalculating a user's history.
/// </summary>
public sealed class ActivityLoadCalculator(
    AnalyticsDbContext db,
    IAthleteMetricsProvider athletes,
    TimeProvider clock,
    ILogger<ActivityLoadCalculator> logger)
{
    public async Task CalculateAsync(ActivityStored e, CancellationToken ct)
    {
        // The import and a background recalculation can hit the same new activity at once;
        // if the other one inserted the row first, start over and update it instead.
        try
        {
            await CalculateOnceAsync(e, ct);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            await CalculateOnceAsync(e, ct);
        }
    }

    private async Task CalculateOnceAsync(ActivityStored e, CancellationToken ct)
    {
        var timeZone = await athletes.GetTimeZoneAsync(e.UserId, ct);
        var date = LocalDates.ToLocalDate(e.StartedAt, timeZone);
        var metrics = await athletes.GetAsync(e.UserId, e.Sport, date, ct);
        var samples = e.Samples.Select(s => new HrSample(s.Time, s.HeartRate, s.SpeedMps)).ToList();

        var load = TrainingLoadCalculator.Calculate(samples, metrics.RestingHr, metrics.MaxHr, metrics.Lthr);
        var heartRates = samples.Where(s => s.HeartRate is > 0).Select(s => s.HeartRate!.Value).ToList();
        double? intensity = metrics.Lthr is > 0 && heartRates.Count > 0
            ? heartRates.Average() / metrics.Lthr.Value
            : null;

        // Upsert: calculating the same activity again replaces the old numbers.
        var row = await db.ActivityLoads.SingleOrDefaultAsync(l => l.ActivityId == e.ActivityId, ct);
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

        await db.SaveChangesAsync(ct);

        logger.LogInformation(
            "Activity {ActivityId}: load {Load} ({Method}), decoupling {Decoupling}, day {Date}",
            e.ActivityId, row.Load, row.LoadMethod, row.DecouplingPercent, row.Date);
    }
}
