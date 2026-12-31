using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Web;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Shouldly;

using TrainLab.IntegrationTests.Infrastructure;
using TrainLab.Modules.Activities.Browsing;
using TrainLab.Modules.Strava.Client;
using TrainLab.Modules.Strava.Connections;
using TrainLab.Modules.Strava.Persistence;

using static TrainLab.IntegrationTests.Infrastructure.ImportTestHelpers;

namespace TrainLab.IntegrationTests.Strava;

[Collection(ApiCollection.Name)]
public sealed class StravaSyncTests : IDisposable
{
    private readonly WebApplicationFactory<Program> _app;
    private readonly FakeStrava _strava = new();

    public StravaSyncTests(TrainLabApiFactory factory)
    {
        // Same database as the other tests, plus Strava settings and the fake strava.com.
        _app = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Strava:ClientId", "test-client");
            builder.UseSetting("Strava:ClientSecret", "test-secret");
            builder.UseSetting("Strava:ApiBaseUrl", "https://strava.test");
            builder.ConfigureTestServices(services =>
                services.AddHttpClient<StravaClient>().ConfigurePrimaryHttpMessageHandler(() => _strava));
        });
    }

    // Each test gets its own host; stop it so its background sync can't pick up another test's users.
    public void Dispose() => _app.Dispose();

    private async Task<HttpClient> LoggedInClientAsync()
    {
        var client = _app.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var credentials = new { email = $"{Guid.NewGuid()}@test.local", password = "Test123!" };
        (await client.PostAsJsonAsync("/api/auth/register", credentials)).EnsureSuccessStatusCode();
        (await client.PostAsJsonAsync("/api/auth/login?useCookies=true", credentials)).EnsureSuccessStatusCode();
        return client;
    }

    /// <summary>Runs the OAuth dance like a browser would and returns where the app sent it at the end.</summary>
    private static async Task<string> ConnectAsync(HttpClient client, string scope = "read,activity:read_all")
    {
        var connect = await client.GetAsync("/api/strava/connect");
        connect.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        var authorize = connect.Headers.Location!;
        authorize.AbsolutePath.ShouldBe("/oauth/authorize");
        var state = HttpUtility.ParseQueryString(authorize.Query)["state"];

        var callback = await client.GetAsync(
            $"/api/strava/callback?code=one-time-code&scope={Uri.EscapeDataString(scope)}&state={Uri.EscapeDataString(state!)}");
        callback.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        return callback.Headers.Location!.OriginalString;
    }

    private static async Task<StravaStatusDto> WaitForSyncAsync(HttpClient client)
    {
        var watch = Stopwatch.StartNew();
        while (true)
        {
            var status = await client.GetFromJsonAsync<StravaStatusDto>("/api/strava/status", Json);
            if (status!.LastSyncedAt is not null && !status.Syncing)
                return status;
            if (watch.Elapsed > TimeSpan.FromSeconds(20))
                throw new TimeoutException("Strava sync did not finish.");
            await Task.Delay(200);
        }
    }

    private static string Activity(long id, DateTimeOffset start, int seconds, bool manual = false) => $$"""
        {
          "id": {{id}}, "name": "Run {{id}}", "sport_type": "Run", "type": "Run",
          "start_date": "{{start.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture)}}",
          "elapsed_time": {{seconds}}, "moving_time": {{seconds}}, "distance": 5000,
          "manual": {{(manual ? "true" : "false")}}, "trainer": false, "has_heartrate": true,
          "average_heartrate": 150, "max_heartrate": 170
        }
        """;

    [Fact]
    public async Task Connecting_syncs_new_activities_and_skips_duplicates_and_manual_entries()
    {
        var client = await LoggedInClientAsync();

        // A FIT upload that Garmin also sent to Strava.
        await ImportAsync(client, "treadmill_run.fit");
        var fit = (await client.GetFromJsonAsync<ActivityPageDto>("/api/activities", Json))!.Items.Single();

        var newRunStart = DateTimeOffset.UtcNow.AddDays(-3);
        _strava.ActivitiesJson = $"[{Activity(1, fit.StartedAt.AddSeconds(30), (int)fit.ElapsedSeconds)}," +
                                 $"{Activity(2, newRunStart, 1200)}," +
                                 $"{Activity(3, newRunStart.AddDays(1), 1800, manual: true)}]";
        _strava.StreamsJson[2] = """
            {
              "time": { "data": [0, 1, 2, 3] },
              "heartrate": { "data": [130, 131, 133, 134] },
              "velocity_smooth": { "data": [3.0, 3.1, 3.1, 3.2] }
            }
            """;

        (await ConnectAsync(client)).ShouldBe("/settings?strava=connected");
        var status = await WaitForSyncAsync(client);

        status.Connected.ShouldBeTrue();
        status.AthleteName.ShouldBe("Test Athlete");
        status.LastError.ShouldBeNull();
        status.Imported.ShouldBe(1);
        status.Duplicates.ShouldBe(1);
        status.Skipped.ShouldBe(1);

        var activities = (await client.GetFromJsonAsync<ActivityPageDto>("/api/activities", Json))!.Items;
        activities.Count.ShouldBe(2);
        var fromStrava = activities.Single(a => a.Id != fit.Id);
        fromStrava.Sport.ShouldBe("Running");
        fromStrava.AverageHeartRate.ShouldBe(150);

        // Only the new activity's streams were downloaded: duplicates are skipped before that.
        _strava.Requests.Count(r => r.EndsWith("/streams", StringComparison.Ordinal)).ShouldBe(1);

        // Tokens are encrypted at rest.
        using var scope = _app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<StravaDbContext>();
        var connection = await db.Connections.SingleAsync(c => c.AthleteId == 9001);
        connection.AccessTokenProtected.ShouldNotContain("access-1");
        connection.RefreshTokenProtected.ShouldNotContain("refresh-1");

        // Disconnect: revoked at Strava, forgotten here, activities kept.
        (await client.DeleteAsync("/api/strava/connection")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        _strava.Requests.ShouldContain("POST /oauth/deauthorize");
        (await client.GetFromJsonAsync<StravaStatusDto>("/api/strava/status", Json))!.Connected.ShouldBeFalse();
        (await client.GetFromJsonAsync<ActivityPageDto>("/api/activities", Json))!.Items.Count.ShouldBe(2);
    }

    [Fact]
    public async Task A_callback_without_the_matching_state_is_rejected()
    {
        var client = await LoggedInClientAsync();

        var response = await client.GetAsync("/api/strava/callback?code=x&scope=read,activity:read_all&state=forged");

        response.Headers.Location!.OriginalString.ShouldBe("/settings?strava=invalid-state");
        (await client.GetFromJsonAsync<StravaStatusDto>("/api/strava/status", Json))!.Connected.ShouldBeFalse();
    }

    [Fact]
    public async Task Connecting_without_activity_permission_is_refused()
    {
        var client = await LoggedInClientAsync();

        (await ConnectAsync(client, scope: "read")).ShouldBe("/settings?strava=missing-permission");
    }
}
