using TrainLab.SharedKernel.Contracts.Athletes;

namespace TrainLab.Modules.Planning.Workouts;

/// <summary>Calendar days in the athlete's own time zone (from the profile; UTC if unknown).</summary>
public sealed class AthleteDays(IAthleteMetricsProvider athletes, TimeProvider clock)
{
    public async Task<DateOnly> TodayAsync(Guid userId, CancellationToken ct) =>
        ToLocalDate(clock.GetUtcNow(), await athletes.GetTimeZoneAsync(userId, ct));

    public async Task<DateOnly> LocalDateAsync(Guid userId, DateTimeOffset moment, CancellationToken ct) =>
        ToLocalDate(moment, await athletes.GetTimeZoneAsync(userId, ct));

    public static DateOnly ToLocalDate(DateTimeOffset moment, string timeZoneId)
    {
        TimeZoneInfo zone;
        try
        {
            zone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException or ArgumentException)
        {
            zone = TimeZoneInfo.Utc;
        }
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(moment, zone).DateTime);
    }
}