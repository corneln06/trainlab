using Microsoft.AspNetCore.DataProtection;

using TrainLab.Modules.Strava.Client;
using TrainLab.Modules.Strava.Persistence;

namespace TrainLab.Modules.Strava.Connections;

/// <summary>
/// Encrypts tokens before they reach the database and hands out a valid access token,
/// refreshing it when it is about to expire.
/// </summary>
public sealed class StravaTokenService(
    IDataProtectionProvider dataProtection,
    StravaClient strava,
    StravaDbContext db,
    TimeProvider clock)
{
    /// <summary>Refresh this long before Strava's expiry, so a sync never starts with a dying token.</summary>
    private static readonly TimeSpan RefreshMargin = TimeSpan.FromMinutes(5);

    private readonly IDataProtector _protector = dataProtection.CreateProtector("TrainLab.Strava.Tokens.v1");

    public void Store(StravaConnection connection, StravaTokenResponse tokens)
    {
        connection.AccessTokenProtected = _protector.Protect(tokens.AccessToken);
        connection.RefreshTokenProtected = _protector.Protect(tokens.RefreshToken);
        connection.AccessTokenExpiresAt = DateTimeOffset.FromUnixTimeSeconds(tokens.ExpiresAt);
    }

    public string Protect(string token) => _protector.Protect(token);

    public async Task<string> GetAccessTokenAsync(StravaConnection connection, CancellationToken ct)
    {
        if (connection.AccessTokenExpiresAt - clock.GetUtcNow() > RefreshMargin)
            return _protector.Unprotect(connection.AccessTokenProtected);

        var tokens = await strava.RefreshAsync(_protector.Unprotect(connection.RefreshTokenProtected), ct);
        Store(connection, tokens);
        await db.SaveChangesAsync(ct);
        return tokens.AccessToken;
    }
}
