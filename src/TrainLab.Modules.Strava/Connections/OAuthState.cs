using System.Security.Cryptography;
using System.Text.Json;

using Microsoft.AspNetCore.DataProtection;

namespace TrainLab.Modules.Strava.Connections;

/// <summary>
/// The OAuth "state" parameter. Strava sends it back unchanged, so it carries who started the
/// connection, encrypted and with an expiry. The browser also gets a cookie with the same nonce:
/// a state that arrives without its cookie was started in someone else's browser, which stops an
/// attacker from linking their Strava account to a victim's TrainLab account (or the reverse).
/// </summary>
public sealed class OAuthState(IDataProtectionProvider dataProtection, TimeProvider clock)
{
    public const string CookieName = "trainlab_strava_oauth";
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

    private readonly ITimeLimitedDataProtector _protector =
        dataProtection.CreateProtector("TrainLab.Strava.OAuthState.v1").ToTimeLimitedDataProtector();

    public (string State, string Nonce) Create(Guid userId)
    {
        var nonce = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        var payload = JsonSerializer.Serialize(new Payload(userId, nonce));
        return (_protector.Protect(payload, clock.GetUtcNow().Add(Lifetime)), nonce);
    }

    /// <summary>The user who started the flow, or null if the state is forged, expired or from another browser.</summary>
    public Guid? Validate(string? state, string? cookieNonce)
    {
        if (string.IsNullOrEmpty(state) || string.IsNullOrEmpty(cookieNonce))
            return null;
        try
        {
            var payload = JsonSerializer.Deserialize<Payload>(_protector.Unprotect(state));
            return payload is not null
                && CryptographicOperations.FixedTimeEquals(
                    System.Text.Encoding.UTF8.GetBytes(payload.Nonce), System.Text.Encoding.UTF8.GetBytes(cookieNonce))
                ? payload.UserId
                : null;
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    private sealed record Payload(Guid UserId, string Nonce);
}
