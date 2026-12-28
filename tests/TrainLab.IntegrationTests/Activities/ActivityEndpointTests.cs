using System.Net;
using System.Net.Http.Json;

using Shouldly;

using TrainLab.IntegrationTests.Infrastructure;
using TrainLab.Modules.Activities.Browsing;

using static TrainLab.IntegrationTests.Infrastructure.ImportTestHelpers;

namespace TrainLab.IntegrationTests.Activities;

[Collection(ApiCollection.Name)]
public class ActivityEndpointTests
{
    private readonly TrainLabApiFactory _factory;

    public ActivityEndpointTests(TrainLabApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Activities_require_login()
    {
        var response = await _factory.CreateClient().GetAsync("/api/activities");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task List_is_newest_first_and_paged()
    {
        var client = await _factory.CreateLoggedInClientAsync();
        await ImportAsync(client, "treadmill_run.fit");
        await ImportAsync(client, "outdoor-cycling.fit");

        var page = await client.GetFromJsonAsync<ActivityPageDto>("/api/activities?pageSize=1", Json);

        page.ShouldNotBeNull();
        page.TotalCount.ShouldBe(2);
        page.Items.ShouldHaveSingleItem();

        var all = await client.GetFromJsonAsync<ActivityPageDto>("/api/activities", Json);
        all!.Items.Select(a => a.StartedAt).ShouldBeInOrder(SortDirection.Descending);
    }

    [Fact]
    public async Task List_can_filter_by_sport()
    {
        var client = await _factory.CreateLoggedInClientAsync();
        await ImportAsync(client, "treadmill_run.fit");
        await ImportAsync(client, "outdoor-cycling.fit");

        var rides = await client.GetFromJsonAsync<ActivityPageDto>("/api/activities?sport=Cycling", Json);

        rides!.Items.ShouldHaveSingleItem().Sport.ShouldBe("Cycling");
    }

    [Fact]
    public async Task Detail_and_samples_describe_the_activity()
    {
        var client = await _factory.CreateLoggedInClientAsync();
        await ImportAsync(client, "outside_run.fit");
        var id = (await client.GetFromJsonAsync<ActivityPageDto>("/api/activities", Json))!.Items.Single().Id;

        var detail = await client.GetFromJsonAsync<ActivityDetailDto>($"/api/activities/{id}", Json);
        detail!.HasGps.ShouldBeTrue();
        detail.SampleCount.ShouldBeGreaterThan(100);

        var samples = await client.GetFromJsonAsync<List<SamplePointDto>>(
            $"/api/activities/{id}/samples?maxPoints=200", Json);
        samples!.Count.ShouldBe(200);
        samples[0].OffsetSeconds.ShouldBeGreaterThanOrEqualTo(0);

        var route = await client.GetFromJsonAsync<List<double[]>>($"/api/activities/{id}/route?maxPoints=100", Json);
        route!.Count.ShouldBe(100);
    }

    [Fact]
    public async Task Users_cannot_see_each_others_activities()
    {
        var alice = await _factory.CreateLoggedInClientAsync();
        var bob = await _factory.CreateLoggedInClientAsync();
        await ImportAsync(alice, "treadmill_run.fit");
        var id = (await alice.GetFromJsonAsync<ActivityPageDto>("/api/activities", Json))!.Items.Single().Id;

        (await bob.GetAsync($"/api/activities/{id}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await bob.GetAsync($"/api/activities/{id}/samples")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await bob.GetFromJsonAsync<ActivityPageDto>("/api/activities", Json))!.TotalCount.ShouldBe(0);
    }
}
