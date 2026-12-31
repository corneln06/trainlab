using System.Collections.Concurrent;
using System.Net;
using System.Text;

namespace TrainLab.IntegrationTests.Strava;

/// <summary>
/// Stands in for strava.com: answers the token, activity list, streams and deauthorize calls
/// with canned JSON, and records what was asked. No real network traffic in tests.
/// </summary>
public sealed class FakeStrava : HttpMessageHandler
{
    public ConcurrentQueue<string> Requests { get; } = new();

    /// <summary>JSON array returned by GET /athlete/activities (page 1; later pages are empty).</summary>
    public string ActivitiesJson { get; set; } = "[]";

    /// <summary>Streams per Strava activity id.</summary>
    public ConcurrentDictionary<long, string> StreamsJson { get; } = new();

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var path = request.RequestUri!.AbsolutePath;
        var query = request.RequestUri.Query;
        Requests.Enqueue($"{request.Method} {path}");

        var response = (request.Method.Method, path) switch
        {
            ("POST", "/oauth/token") => Json("""
                {
                  "token_type": "Bearer",
                  "access_token": "access-1",
                  "refresh_token": "refresh-1",
                  "expires_at": 4102444800,
                  "athlete": { "id": 9001, "firstname": "Test", "lastname": "Athlete" }
                }
                """),
            ("POST", "/oauth/deauthorize") => Json("""{ "access_token": "access-1" }"""),
            ("GET", "/api/v3/athlete/activities") => Json(query.Contains("page=1") ? ActivitiesJson : "[]"),
            ("GET", _) when path.StartsWith("/api/v3/activities/", StringComparison.Ordinal) && path.EndsWith("/streams", StringComparison.Ordinal)
                => StreamsJson.TryGetValue(long.Parse(path.Split('/')[4]), out var streams)
                    ? Json(streams)
                    : new HttpResponseMessage(HttpStatusCode.NotFound),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound),
        };

        response.Headers.Add("X-ReadRateLimit-Limit", "100,1000");
        response.Headers.Add("X-ReadRateLimit-Usage", "1,1");
        return Task.FromResult(response);
    }

    private static HttpResponseMessage Json(string body) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(body, Encoding.UTF8, "application/json"),
    };
}
