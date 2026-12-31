using System.Security.Claims;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using TrainLab.Modules.Strava.Client;
using TrainLab.Modules.Strava.Persistence;
using TrainLab.Modules.Strava.Sync;
using TrainLab.SharedKernel.Users;

namespace TrainLab.Modules.Strava.Connections;

public static class StravaEndpoints
{
    public static IEndpointRouteBuilder MapStravaEndpoints(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/strava").WithTags("Strava");

        group.MapGet("/status", GetStatusAsync);
        group.MapGet("/connect", Connect);
        // Strava redirects the browser here from strava.com. The auth cookie is SameSite=Strict,
        // so it isn't sent on that cross-site navigation: the user comes from the signed state instead.
        group.MapGet("/callback", CallbackAsync).AllowAnonymous();
        group.MapPost("/sync", Sync);
        group.MapDelete("/connection", DisconnectAsync);

        return api;
    }

    private static async Task<Ok<StravaStatusDto>> GetStatusAsync(
        ClaimsPrincipal user, StravaDbContext db, StravaSyncQueue queue, IOptions<StravaOptions> options,
        CancellationToken ct)
    {
        var userId = user.GetUserId();
        var connection = await db.Connections.AsNoTracking().SingleOrDefaultAsync(c => c.UserId == userId, ct);
        if (connection is null)
            return TypedResults.Ok(StravaStatusDto.NotConnected(options.Value.IsConfigured));

        var counts = await db.SyncedActivities.AsNoTracking()
            .Where(a => a.UserId == userId)
            .GroupBy(a => a.Outcome)
            .Select(g => new { Outcome = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Outcome, g => g.Count, ct);

        return TypedResults.Ok(new StravaStatusDto(
            Configured: options.Value.IsConfigured,
            Connected: true,
            AthleteName: connection.AthleteName,
            ConnectedAt: connection.ConnectedAt,
            LastSyncedAt: connection.LastSyncedAt,
            Syncing: queue.IsBusy(userId),
            LastError: connection.LastError,
            Imported: counts.GetValueOrDefault(StravaSyncOutcome.Imported),
            Duplicates: counts.GetValueOrDefault(StravaSyncOutcome.Duplicate),
            Skipped: counts.GetValueOrDefault(StravaSyncOutcome.Manual) + counts.GetValueOrDefault(StravaSyncOutcome.Failed)));
    }

    /// <summary>Step 1: send the browser to Strava's consent page.</summary>
    private static RedirectHttpResult Connect(
        ClaimsPrincipal user, HttpContext http, OAuthState oauthState, StravaClient strava,
        IOptions<StravaOptions> options)
    {
        if (!options.Value.IsConfigured)
            return TypedResults.Redirect(ReturnUrl(options.Value, "not-configured"));

        var (state, nonce) = oauthState.Create(user.GetUserId());
        http.Response.Cookies.Append(OAuthState.CookieName, nonce, new CookieOptions
        {
            HttpOnly = true,
            // Lax: sent on Strava's top-level redirect back to us, unlike the Strict auth cookie.
            SameSite = SameSiteMode.Lax,
            Secure = http.Request.IsHttps,
            Path = "/api/strava/callback",
            MaxAge = OAuthState.Lifetime,
        });

        return TypedResults.Redirect(strava.AuthorizeUrl(state));
    }

    /// <summary>Step 2: Strava sends the browser back with a one-time code (or an error).</summary>
    private static async Task<RedirectHttpResult> CallbackAsync(
        HttpContext http, OAuthState oauthState, StravaClient strava, StravaTokenService tokens,
        StravaDbContext db, StravaSyncQueue queue, TimeProvider clock, IOptions<StravaOptions> options,
        ILoggerFactory loggers, CancellationToken ct,
        string? code = null, string? state = null, string? scope = null, string? error = null)
    {
        var settings = options.Value;
        var userId = oauthState.Validate(state, http.Request.Cookies[OAuthState.CookieName]);
        http.Response.Cookies.Delete(OAuthState.CookieName, new CookieOptions { Path = "/api/strava/callback" });

        if (userId is null)
            return TypedResults.Redirect(ReturnUrl(settings, "invalid-state"));
        if (error is not null || string.IsNullOrEmpty(code))
            return TypedResults.Redirect(ReturnUrl(settings, "denied"));

        // The athlete can untick permissions on Strava's page; without activity access there's nothing to sync.
        var granted = (scope ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (!granted.Any(s => s.StartsWith("activity:read", StringComparison.Ordinal)))
            return TypedResults.Redirect(ReturnUrl(settings, "missing-permission"));

        StravaTokenResponse response;
        try
        {
            response = await strava.ExchangeCodeAsync(code, ct);
        }
        catch (Exception ex) when (ex is StravaUnauthorizedException or StravaApiException or HttpRequestException)
        {
            loggers.CreateLogger(typeof(StravaEndpoints)).LogWarning(ex, "Strava code exchange failed");
            return TypedResults.Redirect(ReturnUrl(settings, "error"));
        }

        var athleteId = response.Athlete?.Id ?? 0;
        if (await db.Connections.AnyAsync(c => c.AthleteId == athleteId && c.UserId != userId, ct))
            return TypedResults.Redirect(ReturnUrl(settings, "linked-to-another-account"));

        var connection = await db.Connections.SingleOrDefaultAsync(c => c.UserId == userId, ct);
        if (connection is null)
        {
            connection = new StravaConnection
            {
                UserId = userId.Value,
                Scope = "",
                AccessTokenProtected = "",
                RefreshTokenProtected = "",
                ConnectedAt = clock.GetUtcNow(),
            };
            db.Connections.Add(connection);
        }

        connection.AthleteId = athleteId;
        connection.AthleteName = response.Athlete?.DisplayName;
        connection.Scope = string.Join(',', granted);
        connection.LastError = null;
        tokens.Store(connection, response);
        await db.SaveChangesAsync(ct);

        queue.Enqueue(userId.Value);
        return TypedResults.Redirect(ReturnUrl(settings, "connected"));
    }

    private static Results<Accepted, NotFound> Sync(ClaimsPrincipal user, StravaDbContext db, StravaSyncQueue queue)
    {
        var userId = user.GetUserId();
        if (!db.Connections.Any(c => c.UserId == userId))
            return TypedResults.NotFound();

        queue.Enqueue(userId);
        return TypedResults.Accepted("/api/strava/status");
    }

    /// <summary>Revokes access on Strava and forgets the tokens. Activities already in TrainLab stay.</summary>
    private static async Task<NoContent> DisconnectAsync(
        ClaimsPrincipal user, StravaDbContext db, StravaTokenService tokens, StravaClient strava,
        ILoggerFactory loggers, CancellationToken ct)
    {
        var userId = user.GetUserId();
        var connection = await db.Connections.SingleOrDefaultAsync(c => c.UserId == userId, ct);
        if (connection is null)
            return TypedResults.NoContent();

        try
        {
            await strava.DeauthorizeAsync(await tokens.GetAccessTokenAsync(connection, ct), ct);
        }
        catch (Exception ex) when (ex is StravaUnauthorizedException or StravaApiException or HttpRequestException
                                       or System.Security.Cryptography.CryptographicException)
        {
            // Still forget it locally: the user asked to disconnect.
            loggers.CreateLogger(typeof(StravaEndpoints)).LogWarning(ex, "Strava deauthorize failed");
        }

        await db.SyncedActivities.Where(a => a.UserId == userId).ExecuteDeleteAsync(ct);
        db.Connections.Remove(connection);
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }

    private static string ReturnUrl(StravaOptions settings, string result) =>
        $"{settings.AppReturnPath}?strava={Uri.EscapeDataString(result)}";
}

public sealed record StravaStatusDto(
    bool Configured,
    bool Connected,
    string? AthleteName,
    DateTimeOffset? ConnectedAt,
    DateTimeOffset? LastSyncedAt,
    bool Syncing,
    string? LastError,
    int Imported,
    int Duplicates,
    int Skipped)
{
    public static StravaStatusDto NotConnected(bool configured) =>
        new(configured, false, null, null, null, false, null, 0, 0, 0);
}
