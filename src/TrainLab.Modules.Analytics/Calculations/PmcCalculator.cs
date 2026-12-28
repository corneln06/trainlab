namespace TrainLab.Modules.Analytics.Calculations;

/// <summary>One day of the Performance Management Chart.</summary>
public readonly record struct PmcDay(DateOnly Date, double Load, double Ctl, double Atl, double Tsb);

/// <summary>
/// Performance Management Chart, as exponentially weighted averages of daily load:
///   CTL (fitness)  = CTL_yesterday + (load − CTL_yesterday) / 42
///   ATL (fatigue)  = ATL_yesterday + (load − ATL_yesterday) / 7
///   TSB (form)     = CTL_yesterday − ATL_yesterday
/// Form uses yesterday's values: it describes how fresh you are going INTO today's session.
/// </summary>
public static class PmcCalculator
{
    public const int CtlDays = 42;
    public const int AtlDays = 7;

    /// <summary>
    /// Runs from the first day with load (or <paramref name="to"/> if there is none) to
    /// <paramref name="to"/>, filling rest days with load 0, and returns the days from
    /// <paramref name="from"/> on. Starting at the first load day matters: CTL needs the
    /// whole history, not just the visible window.
    /// </summary>
    public static IReadOnlyList<PmcDay> Calculate(IReadOnlyDictionary<DateOnly, double> dailyLoad, DateOnly from, DateOnly to)
    {
        if (to < from)
            return [];

        var start = dailyLoad.Count > 0 ? dailyLoad.Keys.Min() : from;
        if (start > from)
            start = from;

        var result = new List<PmcDay>();
        double ctl = 0, atl = 0;
        for (var day = start; day <= to; day = day.AddDays(1))
        {
            var load = dailyLoad.GetValueOrDefault(day);
            var tsb = ctl - atl;
            ctl += (load - ctl) / CtlDays;
            atl += (load - atl) / AtlDays;

            if (day >= from)
                result.Add(new PmcDay(day, load, ctl, atl, tsb));
        }
        return result;
    }
}
