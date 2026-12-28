using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

using Shouldly;

using TrainLab.Modules.Import.Uploads;

namespace TrainLab.IntegrationTests.Infrastructure;

/// <summary>Upload a golden file and wait for the import worker. Shared by feature tests.</summary>
public static class ImportTestHelpers
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    public record Me(string Id, string Email);

    public static async Task<Guid> GetUserIdAsync(HttpClient client)
    {
        var me = await client.GetFromJsonAsync<Me>("/api/me", Json);
        return Guid.Parse(me!.Id);
    }

    public static async Task<Guid> UploadAsync(HttpClient client, string fileName)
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

    public static async Task<ImportJobDto> WaitUntilFinishedAsync(HttpClient client, Guid jobId)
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

    /// <summary>Upload, wait, and assert the import completed.</summary>
    public static async Task ImportAsync(HttpClient client, string fileName)
    {
        var job = await WaitUntilFinishedAsync(client, await UploadAsync(client, fileName));
        job.Status.ShouldBe(ImportStatus.Completed, job.Error ?? "");
    }
}
