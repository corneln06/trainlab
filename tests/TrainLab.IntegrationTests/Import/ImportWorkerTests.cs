using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

using Shouldly;

using TrainLab.IntegrationTests.Infrastructure;
using TrainLab.Modules.Import.Uploads;

namespace TrainLab.IntegrationTests.Import;

[Collection(ApiCollection.Name)]
public class ImportWorkerTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(20);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly TrainLabApiFactory _factory;

    public ImportWorkerTests(TrainLabApiFactory factory) => _factory = factory;

    private static async Task<Guid> UploadAsync(HttpClient client, string fileName)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "TestData", "fit", fileName);
        using var content = new MultipartFormDataContent();
        var part = new ByteArrayContent(await File.ReadAllBytesAsync(path));
        part.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        content.Add(part, "files", fileName);

        var response = await client.PostAsync("/api/imports", content);
        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);

        var body = await response.Content.ReadFromJsonAsync<ImportUploadResponse>(Json);
        var result = body!.Files.ShouldHaveSingleItem();
        result.Outcome.ShouldBe(ImportFileOutcome.Queued);
        return result.JobId!.Value;
    }

    private static async Task<ImportJobDto> WaitUntilFinishedAsync(HttpClient client, Guid jobId)
    {
        var watch = Stopwatch.StartNew();
        while (true)
        {
            var job = await client.GetFromJsonAsync<ImportJobDto>($"/api/imports/{jobId}", Json);
            job.ShouldNotBeNull();

            if (job.Status is ImportStatus.Completed or ImportStatus.Failed)
                return job;

            if (watch.Elapsed > Timeout)
                throw new TimeoutException($"Job {jobId} still {job.Status} after {Timeout.TotalSeconds}s.");

            await Task.Delay(200);
        }
    }

    [Fact]
    public async Task Valid_file_is_processed_to_completed()
    {
        var client = await _factory.CreateLoggedInClientAsync();
        var jobId = await UploadAsync(client, "treadmill_run.fit");

        var job = await WaitUntilFinishedAsync(client, jobId);

        job.Status.ShouldBe(ImportStatus.Completed);
        job.Error.ShouldBeNull();
        job.FinishedAt.ShouldNotBeNull();
    }

    [Fact]
    public async Task Truncated_file_ends_as_failed_with_a_reason()
    {
        var client = await _factory.CreateLoggedInClientAsync();
        var jobId = await UploadAsync(client, "corrupt-truncated.fit");

        var job = await WaitUntilFinishedAsync(client, jobId);

        job.Status.ShouldBe(ImportStatus.Failed);
        job.Error.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Job_list_contains_the_upload_with_its_file_name()
    {
        var client = await _factory.CreateLoggedInClientAsync();
        var jobId = await UploadAsync(client, "outdoor-cycling.fit");

        var jobs = await client.GetFromJsonAsync<List<ImportJobDto>>("/api/imports", Json);

        var job = jobs.ShouldNotBeNull().ShouldHaveSingleItem();
        job.Id.ShouldBe(jobId);
        job.FileName.ShouldBe("outdoor-cycling.fit");
    }

    [Fact]
    public async Task Users_cannot_see_each_others_jobs()
    {
        var alice = await _factory.CreateLoggedInClientAsync();
        var bob = await _factory.CreateLoggedInClientAsync();
        var jobId = await UploadAsync(alice, "treadmill_run.fit");

        var response = await bob.GetAsync($"/api/imports/{jobId}");

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}