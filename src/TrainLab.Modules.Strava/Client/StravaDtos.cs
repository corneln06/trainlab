using System.Text.Json;
using System.Text.Json.Serialization;

namespace TrainLab.Modules.Strava.Client;

// Only the fields TrainLab uses. Strava's JSON is snake_case; see StravaClient.Json.

public sealed record StravaTokenResponse(
    string AccessToken,
    string RefreshToken,
    long ExpiresAt,
    StravaAthlete? Athlete);

public sealed record StravaAthlete(long Id, string? Firstname, string? Lastname)
{
    public string DisplayName => $"{Firstname} {Lastname}".Trim();
}

/// <summary>An entry of GET /athlete/activities.</summary>
public sealed record StravaActivitySummary(
    long Id,
    string Name,
    string? SportType,
    string? Type,
    DateTimeOffset StartDate,
    double ElapsedTime,
    double MovingTime,
    double Distance,
    bool Manual,
    bool Trainer,
    bool HasHeartrate,
    double? AverageHeartrate,
    double? MaxHeartrate)
{
    /// <summary>sport_type is the detailed one (TrailRun, GravelRide); type is the older fallback.</summary>
    public string Sport => SportType ?? Type ?? "Workout";
}

/// <summary>
/// GET /activities/{id}/streams?key_by_type=true: one array per kind of data, all the same length,
/// indexed by "time" (seconds since the start).
/// </summary>
public sealed class StravaStreams
{
    [JsonExtensionData]
    public Dictionary<string, JsonElement> Streams { get; set; } = [];

    public IReadOnlyList<double?> Numbers(string key)
    {
        if (!Streams.TryGetValue(key, out var stream) || !stream.TryGetProperty("data", out var data))
            return [];
        return data.EnumerateArray()
            .Select(v => v.ValueKind == JsonValueKind.Number ? v.GetDouble() : (double?)null)
            .ToList();
    }

    public IReadOnlyList<(double Lat, double Lng)?> LatLng()
    {
        if (!Streams.TryGetValue("latlng", out var stream) || !stream.TryGetProperty("data", out var data))
            return [];
        return data.EnumerateArray()
            .Select(v => v.ValueKind == JsonValueKind.Array && v.GetArrayLength() == 2
                ? ((double, double)?)(v[0].GetDouble(), v[1].GetDouble())
                : null)
            .ToList();
    }
}
