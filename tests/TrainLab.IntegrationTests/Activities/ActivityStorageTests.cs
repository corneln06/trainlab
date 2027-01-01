using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Shouldly;

using TrainLab.IntegrationTests.Infrastructure;
using TrainLab.Modules.Activities.Persistence;
using TrainLab.SharedKernel.Contracts.Imports;
using TrainLab.SharedKernel.Events;

using static TrainLab.IntegrationTests.Infrastructure.ImportTestHelpers;

namespace TrainLab.IntegrationTests.Activities;

[Collection(ApiCollection.Name)]
public class ActivityStorageTests
{
    private readonly TrainLabApiFactory _factory;

    public ActivityStorageTests(TrainLabApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Completed_import_stores_the_activity_with_its_samples()
    {
        var client = await _factory.CreateLoggedInClientAsync();
        var userId = await GetUserIdAsync(client);

        await ImportAsync(client, "treadmill_run.fit");

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ActivitiesDbContext>();

        var activity = await db.Activities.SingleAsync(a => a.UserId == userId);
        activity.Sport.ShouldBe("Running");
        activity.ElapsedSeconds.ShouldBeGreaterThan(0);

        var sampleCount = await db.ActivitySamples.CountAsync(s => s.ActivityId == activity.Id);
        sampleCount.ShouldBeGreaterThan(1000);
    }

    [Fact]
    public async Task Failed_import_stores_nothing()
    {
        var client = await _factory.CreateLoggedInClientAsync();
        var userId = await GetUserIdAsync(client);

        var job = await WaitUntilFinishedAsync(client, await UploadAsync(client, "corrupt-truncated.fit"));
        job.Status.ShouldBe(Modules.Import.Uploads.ImportStatus.Failed);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ActivitiesDbContext>();
        (await db.Activities.CountAsync(a => a.UserId == userId)).ShouldBe(0);
    }

    [Fact]
    public async Task Handling_the_same_file_twice_stores_one_activity()
    {
        var userId = Guid.NewGuid();
        var rawFileId = Guid.NewGuid();
        var start = new DateTimeOffset(2026, 12, 1, 7, 0, 0, TimeSpan.Zero);
        var parsed = new ParsedActivity(
            start,
            [new ParsedSession("Running", null, start, 60, 60, 200, 140, 150)],
            [
                new ParsedRecord(start, 140, 3.3, 0, 10, null, 85, null, null),
                new ParsedRecord(start.AddSeconds(1), 141, 3.3, 3.3, 10, null, 85, null, null),
            ]);
        var domainEvent = new ActivityParsed(userId, ActivitySource.FitFile(rawFileId), parsed);

        for (var i = 0; i < 2; i++)
        {
            using var scope = _factory.Services.CreateScope();
            var publisher = scope.ServiceProvider.GetRequiredService<IEventPublisher>();
            await publisher.PublishAsync(domainEvent);
        }

        using var check = _factory.Services.CreateScope();
        var db = check.ServiceProvider.GetRequiredService<ActivitiesDbContext>();
        (await db.Activities.CountAsync(a => a.RawFileId == rawFileId)).ShouldBe(1);
    }

    [Fact]
    public async Task The_same_workout_from_strava_is_skipped_when_the_fit_file_is_already_stored()
    {
        var userId = Guid.NewGuid();
        var start = new DateTimeOffset(2026, 12, 2, 7, 0, 0, TimeSpan.Zero);
        static ParsedActivity Run(DateTimeOffset at) => new(
            at,
            [new ParsedSession("Running", null, at, 1800, 1790, 5000, 150, 170)],
            [new ParsedRecord(at, 140, 3.0, 0, 10, null, 85, null, null)]);

        using (var scope = _factory.Services.CreateScope())
        {
            var publisher = scope.ServiceProvider.GetRequiredService<IEventPublisher>();
            await publisher.PublishAsync(new ActivityParsed(userId, ActivitySource.FitFile(Guid.NewGuid()), Run(start)));
            // Strava's copy starts 40 seconds later: same workout.
            await publisher.PublishAsync(new ActivityParsed(userId, ActivitySource.Strava(123456), Run(start.AddSeconds(40))));
            // A different workout later that day is stored.
            await publisher.PublishAsync(new ActivityParsed(userId, ActivitySource.Strava(123457), Run(start.AddHours(8))));
        }

        using var check = _factory.Services.CreateScope();
        var db = check.ServiceProvider.GetRequiredService<ActivitiesDbContext>();
        var stored = await db.Activities.Where(a => a.UserId == userId).OrderBy(a => a.StartedAt).ToListAsync();
        stored.Select(a => a.Source).ShouldBe(["FitFile", "Strava"]);
        stored[1].ExternalId.ShouldBe("123457");
    }
}