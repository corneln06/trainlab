using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using Microsoft.Extensions.Options;

namespace TrainLab.Modules.Strava.Client;

/// <summary>Typed HttpClient for the few Strava endpoints TrainLab needs.</summary>
public sealed class StravaClient(HttpClient http, IOptions<StravaOptions> options, StravaRateLimit rateLimit)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    /// <summary>The data TrainLab analyses. Strava returns only the ones the activity has.</summary>
    private const string StreamKeys = "time,heartrate,velocity_smooth,distance,altitude,latlng,cadence,watts";

    private StravaOptions Settings => options.Value;

    public string AuthorizeUrl(string state) =>
        $"{Settings.ApiBaseUrl}/oauth/authorize" +
        $"?client_id={Uri.EscapeDataString(Settings.ClientId ?? "")}" +
        $"&redirect_uri={Uri.EscapeDataString(Settings.RedirectUri)}" +
        "&response_type=code&approval_prompt=auto" +
        $"&scope={Uri.EscapeDataString("read,activity:read_all")}" +
        $"&state={Uri.EscapeDataString(state)}";

    /// <summary>Trades the one-time code from the callback for tokens.</summary>
    public Task<StravaTokenResponse> ExchangeCodeAsync(string code, CancellationToken ct) =>
        PostTokenAsync(new Dictionary<string, string>
        {
            ["client_id"] = Settings.ClientId ?? "",
            ["client_secret"] = Settings.ClientSecret ?? "",
            ["code"] = code,
            ["grant_type"] = "authorization_code",
        }, ct);

    /// <summary>Access tokens live 6 hours; this gets a new one (and maybe a new refresh token).</summary>
    public Task<StravaTokenResponse> RefreshAsync(string refreshToken, CancellationToken ct) =>
        PostTokenAsync(new Dictionary<string, string>
        {
            ["client_id"] = Settings.ClientId ?? "",
            ["client_secret"] = Settings.ClientSecret ?? "",
            ["refresh_token"] = refreshToken,
            ["grant_type"] = "refresh_token",
        }, ct);

    /// <summary>Revokes TrainLab's access on Strava's side.</summary>
    public async Task DeauthorizeAsync(string accessToken, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{Settings.ApiBaseUrl}/oauth/deauthorize");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        using var response = await http.SendAsync(request, ct);
        // Already revoked on strava.com is fine too.
        if (!response.IsSuccessStatusCode && response.StatusCode != HttpStatusCode.Unauthorized)
            throw new StravaApiException($"Strava deauthorize failed ({(int)response.StatusCode}).");
    }

    /// <summary>Activities that started after the given time, oldest first (Strava sorts ascending with "after").</summary>
    public Task<List<StravaActivitySummary>> ListActivitiesAsync(
        string accessToken, DateTimeOffset after, int page, int perPage, CancellationToken ct) =>
        GetAsync<List<StravaActivitySummary>>(
            accessToken,
            $"/api/v3/athlete/activities?after={after.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture)}" +
            $"&page={page}&per_page={perPage}",
            ct);

    public Task<StravaStreams> GetStreamsAsync(string accessToken, long activityId, CancellationToken ct) =>
        GetAsync<StravaStreams>(
            accessToken,
            $"/api/v3/activities/{activityId.ToString(CultureInfo.InvariantCulture)}/streams" +
            $"?keys={StreamKeys}&key_by_type=true",
            ct,
            notFoundAsEmpty: true);

    private async Task<T> GetAsync<T>(string accessToken, string path, CancellationToken ct, bool notFoundAsEmpty = false)
        where T : new()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, Settings.ApiBaseUrl + path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await http.SendAsync(request, ct);
        rateLimit.Update(response.Headers);

        switch (response.StatusCode)
        {
            case HttpStatusCode.TooManyRequests:
                throw new StravaRateLimitedException("Strava's rate limit was reached.");
            case HttpStatusCode.Unauthorized:
            case HttpStatusCode.Forbidden:
                throw new StravaUnauthorizedException("Strava refused the access token. Connect Strava again.");
            case HttpStatusCode.NotFound when notFoundAsEmpty:
                return new T();
        }

        if (!response.IsSuccessStatusCode)
            throw new StravaApiException($"Strava request failed ({(int)response.StatusCode}).");

        return await response.Content.ReadFromJsonAsync<T>(Json, ct) ?? new T();
    }

    private async Task<StravaTokenResponse> PostTokenAsync(Dictionary<string, string> form, CancellationToken ct)
    {
        using var response = await http.PostAsync(
            $"{Settings.ApiBaseUrl}/oauth/token", new FormUrlEncodedContent(form), ct);

        if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized)
            throw new StravaUnauthorizedException("Strava rejected the authorization. Connect Strava again.");
        if (!response.IsSuccessStatusCode)
            throw new StravaApiException($"Strava token request failed ({(int)response.StatusCode}).");

        return await response.Content.ReadFromJsonAsync<StravaTokenResponse>(Json, ct)
            ?? throw new StravaApiException("Strava returned an empty token response.");
    }
}
