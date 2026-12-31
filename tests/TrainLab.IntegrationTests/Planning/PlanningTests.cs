using System.Net;
using System.Net.Http.Json;

using Shouldly;

using TrainLab.IntegrationTests.Infrastructure;
using TrainLab.Modules.Activities.Browsing;
using TrainLab.Modules.Planning.Workouts;

using static TrainLab.IntegrationTests.Infrastructure.ImportTestHelpers;

namespace TrainLab.IntegrationTests.Planning;

[Collection(ApiCollection.Name)]
public class PlanningTests
{
    private readonly TrainLabApiFactory _factory;

    public PlanningTests(TrainLabApiFactory factory) => _factory = factory;

    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    private static object Intervals(DateOnly date, string sport = "Running") => new
    {
        date,
        sport,
        title = "6 x 4 min threshold",
        description = "Keep the recoveries really easy.",
        intensity = "Threshold",
        steps = new object[]
        {
            new { kind = "WarmUp", duration = new { seconds = 900 }, target = new { type = "HeartRateZone", low = 1, high = 2 } },
            new
            {
                kind = "Repeat", times = 6, steps = new object[]
                {
                    new { kind = "Work", duration = new { seconds = 240 }, target = new { type = "HeartRateZone", low = 4, high = 4 } },
                    new { kind = "Recovery", duration = new { seconds = 120 } },
                },
            },
            new { kind = "CoolDown", duration = new { meters = 1000 } },
        },
    };

    private static async Task<PlannedWorkoutDto> CreateAsync(HttpClient client, object request)
    {
        var response = await client.PostAsJsonAsync("/api/planning/workouts", request, Json);
        response.StatusCode.ShouldBe(HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<PlannedWorkoutDto>(Json))!;
    }

    private static async Task<List<PlannedWorkoutDto>> ListAsync(HttpClient client, DateOnly from, DateOnly to) =>
        (await client.GetFromJsonAsync<List<PlannedWorkoutDto>>($"/api/planning/workouts?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}", Json))!;

    [Fact]
    public async Task A_workout_can_be_planned_changed_and_deleted()
    {
        var client = await _factory.CreateLoggedInClientAsync();

        var created = await CreateAsync(client, Intervals(Today.AddDays(2)));
        created.PlannedSeconds.ShouldBe(900 + 6 * 360);
        created.PlannedMeters.ShouldBe(1000);
        created.Status.ShouldBe("Planned");
        created.Source.ShouldBe(WorkoutSource.Manual);
        created.Steps.Count.ShouldBe(3);
        created.Steps[1].Steps!.Count.ShouldBe(2);

        var update = new
        {
            date = Today.AddDays(3),
            sport = "Running",
            title = "Easy run",
            description = (string?)null,
            intensity = "Easy",
            steps = new object[] { new { kind = "Work", duration = new { seconds = 2700 }, target = new { type = "HeartRateZone", low = 2, high = 2 } } }
        };
        var updated = await (await client.PutAsJsonAsync($"/api/planning/workouts/{created.Id}", update, Json))
            .Content.ReadFromJsonAsync<PlannedWorkoutDto>(Json);
        updated!.Title.ShouldBe("Easy run");
        updated.Date.ShouldBe(Today.AddDays(3));
        updated.PlannedSeconds.ShouldBe(2700);
        updated.PlannedMeters.ShouldBeNull();

        (await ListAsync(client, Today, Today.AddDays(6))).ShouldHaveSingleItem().Id.ShouldBe(created.Id);

        (await client.DeleteAsync($"/api/planning/workouts/{created.Id}")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await ListAsync(client, Today, Today.AddDays(6))).ShouldBeEmpty();
    }

    [Fact]
    public async Task Invalid_steps_are_rejected_with_the_reason()
    {
        var client = await _factory.CreateLoggedInClientAsync();
        var request = new
        {
            date = Today,
            sport = "Running",
            title = "Broken",
            intensity = "Easy",
            steps = new object[] { new { kind = "Work", duration = new { seconds = 60, meters = 200 } } }
        };

        var response = await client.PostAsJsonAsync("/api/planning/workouts", request, Json);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).ShouldContain("not both");
    }

    [Fact]
    public async Task A_rest_day_has_no_steps_and_intensity_rest()
    {
        var client = await _factory.CreateLoggedInClientAsync();

        await CreateAsync(client, new { date = Today, sport = "Rest", title = "Rest day", intensity = "Rest" });
        var wrong = await client.PostAsJsonAsync("/api/planning/workouts",
            new { date = Today, sport = "Rest", title = "Rest", intensity = "Easy" }, Json);

        wrong.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task A_planned_workout_in_the_past_without_activity_is_missed_and_can_be_skipped()
    {
        var client = await _factory.CreateLoggedInClientAsync();
        var workout = await CreateAsync(client, Intervals(Today.AddDays(-3)));

        workout.Status.ShouldBe("Missed");

        var skip = await client.PostAsJsonAsync($"/api/planning/workouts/{workout.Id}/status", new { status = "Skipped" }, Json);
        (await skip.Content.ReadFromJsonAsync<PlannedWorkoutDto>(Json))!.Status.ShouldBe("Skipped");

        var complete = await client.PostAsJsonAsync($"/api/planning/workouts/{workout.Id}/status", new { status = "Completed" }, Json);
        complete.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task An_imported_activity_completes_the_planned_workout_of_that_day()
    {
        var client = await _factory.CreateLoggedInClientAsync();
        // treadmill_run.fit was recorded on 28 Nov 2026 (morning UTC, same day in Copenhagen).
        var day = new DateOnly(2026, 11, 28);
        var ride = await CreateAsync(client, Intervals(day, sport: "Cycling"));
        var run = await CreateAsync(client, Intervals(day));

        await ImportAsync(client, "treadmill_run.fit");
        var activity = (await client.GetFromJsonAsync<ActivityPageDto>("/api/activities", Json))!.Items.Single();

        var plan = await ListAsync(client, day, day);
        plan.Single(w => w.Id == run.Id).Status.ShouldBe("Completed");
        plan.Single(w => w.Id == run.Id).CompletedActivityId.ShouldBe(activity.Id);
        // The ride wasn't done: a running activity doesn't complete it.
        plan.Single(w => w.Id == ride.Id).Status.ShouldBe("Missed");
    }

    [Fact]
    public async Task The_calendar_range_is_limited()
    {
        var client = await _factory.CreateLoggedInClientAsync();

        var response = await client.GetAsync($"/api/planning/workouts?from={Today:yyyy-MM-dd}&to={Today.AddDays(200):yyyy-MM-dd}");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Users_cannot_see_or_change_each_others_plans()
    {
        var alice = await _factory.CreateLoggedInClientAsync();
        var bob = await _factory.CreateLoggedInClientAsync();
        var workout = await CreateAsync(alice, Intervals(Today));

        (await ListAsync(bob, Today, Today)).ShouldBeEmpty();
        (await bob.GetAsync($"/api/planning/workouts/{workout.Id}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await bob.DeleteAsync($"/api/planning/workouts/{workout.Id}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await alice.GetAsync($"/api/planning/workouts/{workout.Id}")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}