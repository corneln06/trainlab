namespace TrainLab.Modules.Analytics.Calculations;

/// <summary>
/// Which calendar day a moment belongs to, in the athlete's own time zone.
/// A run at 00:30 in Copenhagen is 23:30 UTC the day before; it should count for the local day.
/// </summary>
public static class LocalDates
{
    public static DateOnly ToLocalDate(DateTimeOffset moment, string timeZoneId) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(moment, Find(timeZoneId)).DateTime);

    /// <summary>IANA ids ("Europe/Copenhagen") work on every OS since .NET 6. Unknown ids fall back to UTC.</summary>
    public static TimeZoneInfo Find(string timeZoneId)
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException or ArgumentException)
        {
            return TimeZoneInfo.Utc;
        }
    }
}
