using System.Net;
using System.Net.Http.Json;

using Shouldly;

using TrainLab.IntegrationTests.Infrastructure;
using TrainLab.Modules.Activities.Browsing;
using TrainLab.Modules.Analytics.Calculations;
using TrainLab.Modules.Analytics.Loads;

using static TrainLab.IntegrationTests.Infrastructure.ImportTestHelpers;

namespace TrainLab.IntegrationTests.Analytics;

[Collection(ApiCollection.Name)]
public class AnalyticsTests
{
    private readonly TrainLabApiFactory _factory;

    public AnalyticsTests(TrainLabApiFactory factory) => _factory = factory;

    private static async Task SetUpAthleteAsync(HttpClient client)
    {
        (await client.PutAsJsonAsync("/api/profile", new
        {
            sex = "Male",
            birthYear = 1998,
            weightKg = 70.0,
            restingHr = 50,
            maxHr = 195,
            timeZone = "Europe/Copenhagen",
        }, Json)).EnsureSuccessStatusCode();

        (await client.PostAsJsonAsync("/api/zones", new
        {
            sport = "Running",
            lthr = 170,
            effectiveFrom = "2020-01-01",
        }, Json)).EnsureSuccessStatusCode();
    }

    private static async Task<Guid> OnlyActivityIdAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<ActivityPageDto>("/api/activities", Json))!.Items.Single().Id;

    [Fact]
    public async Task Import_with_zones_gets_a_training_load_and_time_in_zones()
    {
        var client = await _factory.CreateLoggedInClientAsync();
        await SetUpAthleteAsync(client);
        await ImportAsync(client, "treadmill_run.fit");
        var id = await OnlyActivityIdAsync(client);

        var load = await client.GetFromJsonAsync<ActivityLoadDto>($"/api/analytics/activities/{id}", Json);

        load.ShouldNotBeNull();
        load.LoadMethod.ShouldBe(LoadMethod.NormalizedTrimp);
        load.Load!.Value.ShouldBeGreaterThan(0);
        load.IntensityFactor!.Value.ShouldBeInRange(0.4, 1.3);
        load.TimeInZones.Count.ShouldBe(7);
        load.TimeInZones.Sum(z => z.Seconds).ShouldBeGreaterThan(600);
    }

    [Fact]
    public async Task Import_without_zones_has_no_load_yet()
    {
        var client = await _factory.CreateLoggedInClientAsync();
        await ImportAsync(client, "treadmill_run.fit");
        var id = await OnlyActivityIdAsync(client);

        var load = await client.GetFromJsonAsync<ActivityLoadDto>($"/api/analytics/activities/{id}", Json);

        load!.Load.ShouldBeNull();
        load.TimeInZones.ShouldBeEmpty();
    }

    [Fact]
    public async Task Pmc_contains_the_activity_day()
    {
        var client = await _factory.CreateLoggedInClientAsync();
        await SetUpAthleteAsync(client);
        await ImportAsync(client, "treadmill_run.fit");
        var activity = (await client.GetFromJsonAsync<ActivityPageDto>("/api/activities", Json))!.Items.Single();

        var pmc = await client.GetFromJsonAsync<List<PmcDayDto>>("/api/analytics/pmc?days=730", Json);

        pmc.ShouldNotBeNull();
        var localDay = LocalDates.ToLocalDate(activity.StartedAt, "Europe/Copenhagen");
        var day = pmc.Single(d => d.Date == localDay);
        day.Load.ShouldBeGreaterThan(0);
        day.Ctl.ShouldBeGreaterThan(0);
        // "Today" is in the athlete's time zone, so it may be a day off from UTC.
        var utcToday = DateOnly.FromDateTime(DateTime.UtcNow);
        pmc[^1].Date.ShouldBeInRange(utcToday.AddDays(-1), utcToday.AddDays(1));
    }

    [Fact]
    public async Task Weekly_returns_the_requested_number_of_weeks()
    {
        var client = await _factory.CreateLoggedInClientAsync();

        var weeks = await client.GetFromJsonAsync<List<WeekDto>>("/api/analytics/weekly?weeks=8", Json);

        weeks!.Count.ShouldBe(8);
        weeks.Select(w => w.WeekStart.DayOfWeek).ShouldAllBe(d => d == DayOfWeek.Monday);
    }

    [Fact]
    public async Task Users_cannot_see_each_others_loads()
    {
        var alice = await _factory.CreateLoggedInClientAsync();
        var bob = await _factory.CreateLoggedInClientAsync();
        await ImportAsync(alice, "treadmill_run.fit");
        var id = await OnlyActivityIdAsync(alice);

        (await bob.GetAsync($"/api/analytics/activities/{id}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Adding_zones_later_recalculates_earlier_imports()
    {
        var client = await _factory.CreateLoggedInClientAsync();
        await ImportAsync(client, "treadmill_run.fit");
        var id = await OnlyActivityIdAsync(client);

        (await client.GetFromJsonAsync<ActivityLoadDto>($"/api/analytics/activities/{id}", Json))!
            .Load.ShouldBeNull();

        await SetUpAthleteAsync(client); // publishes AthleteMetricsChanged -> background recalculation

        var watch = System.Diagnostics.Stopwatch.StartNew();
        ActivityLoadDto? load;
        do
        {
            await Task.Delay(200);
            load = await client.GetFromJsonAsync<ActivityLoadDto>($"/api/analytics/activities/{id}", Json);
        } while (load!.Load is null && watch.Elapsed < TimeSpan.FromSeconds(20));

        load.Load.ShouldNotBeNull();
        load.TimeInZones.Count.ShouldBe(7);
    }

    [Fact]
    public async Task Recalculate_can_be_requested_manually()
    {
        var client = await _factory.CreateLoggedInClientAsync();

        var response = await client.PostAsync("/api/analytics/recalculate", null);

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
    }
}