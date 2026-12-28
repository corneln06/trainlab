using System.Net.Http.Json;

using Shouldly;

using TrainLab.IntegrationTests.Infrastructure;
using TrainLab.Modules.Maps.Routes;

using static TrainLab.IntegrationTests.Infrastructure.ImportTestHelpers;

namespace TrainLab.IntegrationTests.Maps;

[Collection(ApiCollection.Name)]
public class HeatmapTests
{
    private readonly TrainLabApiFactory _factory;

    public HeatmapTests(TrainLabApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Outdoor_run_shows_up_on_the_heatmap()
    {
        var client = await _factory.CreateLoggedInClientAsync();
        await ImportAsync(client, "outside_run.fit");

        var heatmap = await client.GetFromJsonAsync<HeatmapDto>("/api/maps/heatmap", Json);

        heatmap!.Activities.ShouldBe(1);
        heatmap.Cells.ShouldNotBeEmpty();
    }

    [Fact]
    public async Task Treadmill_run_has_no_route()
    {
        var client = await _factory.CreateLoggedInClientAsync();
        await ImportAsync(client, "treadmill_run.fit");

        var heatmap = await client.GetFromJsonAsync<HeatmapDto>("/api/maps/heatmap", Json);

        heatmap!.Activities.ShouldBe(0);
        heatmap.Cells.ShouldBeEmpty();
    }

    [Fact]
    public async Task Heatmap_is_per_user()
    {
        var alice = await _factory.CreateLoggedInClientAsync();
        var bob = await _factory.CreateLoggedInClientAsync();
        await ImportAsync(alice, "outside_run.fit");

        var heatmap = await bob.GetFromJsonAsync<HeatmapDto>("/api/maps/heatmap", Json);

        heatmap!.Cells.ShouldBeEmpty();
    }
}
