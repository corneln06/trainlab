using Microsoft.EntityFrameworkCore;

using TrainLab.Modules.Profile.Persistence;
using TrainLab.SharedKernel.Contracts.Athletes;

namespace TrainLab.Modules.Profile.Zones;

/// <summary>Profile's implementation of the cross-module read API used by Analytics.</summary>
public sealed class AthleteMetricsProvider(ProfileDbContext db, ZoneSetLookup zones) : IAthleteMetricsProvider
{
    public async Task<AthleteMetrics> GetAsync(Guid userId, string sport, DateOnly date, CancellationToken ct)
    {
        var profile = await db.AthleteProfiles.AsNoTracking()
            .SingleOrDefaultAsync(p => p.UserId == userId, ct);

        int? lthr = null;
        IReadOnlyList<ZoneBound> bounds = [];

        // Zones exist only for running and cycling (LTHR-based, Friel).
        if (Enum.TryParse<Sport>(sport, ignoreCase: true, out var zoneSport))
        {
            var zoneSet = await zones.FindEffectiveAsync(userId, zoneSport, date, ct);
            if (zoneSet is not null)
            {
                lthr = zoneSet.Lthr;
                bounds = ZoneCalculator.Calculate(zoneSport, zoneSet.Lthr)
                    .Select(z => new ZoneBound(z.Name, z.MinBpm, z.MaxBpm))
                    .ToList();
            }
        }

        return new AthleteMetrics(profile?.RestingHr, profile?.MaxHr, lthr, bounds);
    }

    public async Task<string> GetTimeZoneAsync(Guid userId, CancellationToken ct)
    {
        var timeZone = await db.AthleteProfiles.AsNoTracking()
            .Where(p => p.UserId == userId)
            .Select(p => p.TimeZone)
            .SingleOrDefaultAsync(ct);

        // Same default as a new AthleteProfile.
        return timeZone ?? new Athletes.AthleteProfile().TimeZone;
    }
}
