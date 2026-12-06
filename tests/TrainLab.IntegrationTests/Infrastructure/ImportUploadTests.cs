using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Shouldly;

using TrainLab.IntegrationTests.Infrastructure;
using TrainLab.Modules.Import.Persistence;
using TrainLab.Modules.Import.Uploads;

namespace TrainLab.IntegrationTests.Import;

[Collection(ApiCollection.Name)]
public class ImportUploadTests
{
    private const string Endpoint = "/api/imports";

    // The API sends enums as strings ("Queued"), so the test must read them the same way.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly TrainLabApiFactory _factory;

    public ImportUploadTests(TrainLabApiFactory factory) => _factory = factory;

    // ---------- helpers ----------

    private static async Task<(byte[] Bytes, string Name)> GoldenFile(string fileName)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "TestData", "fit", fileName);
        return (await File.ReadAllBytesAsync(path), fileName);
    }

    private static MultipartFormDataContent Multipart(params (byte[] Bytes, string Name)[] files)
    {
        var content = new MultipartFormDataContent();
        foreach (var (bytes, name) in files)
        {
            var part = new ByteArrayContent(bytes);
            part.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            content.Add(part, "files", name); // "files" must match the handler parameter
        }
        return content;
    }

    private static async Task<ImportUploadResponse> ReadBody(HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<ImportUploadResponse>(Json);
        body.ShouldNotBeNull();
        return body;
    }

    // ---------- request-level ----------

    [Fact]
    public async Task Upload_requires_login()
    {
        var client = _factory.CreateClient();
        using var content = Multipart(await GoldenFile("treadmill_run.fit"));

        var response = await client.PostAsync(Endpoint, content);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Upload_without_files_returns_400()
    {
        var client = await _factory.CreateLoggedInClientAsync();
        using var content = new MultipartFormDataContent { { new StringContent("x"), "note" } };

        var response = await client.PostAsync(Endpoint, content);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Upload_with_too_many_files_returns_400()
    {
        var client = await _factory.CreateLoggedInClientAsync();
        var files = Enumerable.Range(1, 21)
            .Select(i => (new byte[] { 1, 2, 3 }, $"file{i}.fit"))
            .ToArray();
        using var content = Multipart(files);

        var response = await client.PostAsync(Endpoint, content);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    // ---------- per-file outcomes ----------

    [Fact]
    public async Task Valid_fit_file_is_queued_and_stored()
    {
        var client = await _factory.CreateLoggedInClientAsync();
        using var content = Multipart(await GoldenFile("treadmill_run.fit"));

        var response = await client.PostAsync(Endpoint, content);

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        var result = (await ReadBody(response)).Files.ShouldHaveSingleItem();
        result.FileName.ShouldBe("treadmill_run.fit");
        result.Outcome.ShouldBe(ImportFileOutcome.Queued);
        result.JobId.ShouldNotBeNull();

        // Check the database, not just the response.
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ImportDbContext>();

        var job = await db.ImportJobs.SingleAsync(j => j.Id == result.JobId);
        job.Status.ShouldBe(ImportStatus.Queued);

        var rawFile = await db.RawFiles.SingleAsync(f => f.Id == job.RawFileId);
        rawFile.OriginalFileName.ShouldBe("treadmill_run.fit");
        rawFile.Sha256.Length.ShouldBe(64);
        rawFile.UserId.ShouldBe(job.UserId);
    }

    [Fact]
    public async Task File_that_is_not_fit_is_rejected()
    {
        var client = await _factory.CreateLoggedInClientAsync();
        using var content = Multipart(await GoldenFile("not-a-fit.fit"));

        var response = await client.PostAsync(Endpoint, content);

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        var result = (await ReadBody(response)).Files.ShouldHaveSingleItem();
        result.Outcome.ShouldBe(ImportFileOutcome.Rejected);
        result.Reason.ShouldNotBeNullOrWhiteSpace();
        result.JobId.ShouldBeNull();
    }

    [Fact]
    public async Task Empty_file_is_rejected()
    {
        var client = await _factory.CreateLoggedInClientAsync();
        using var content = Multipart((Array.Empty<byte>(), "empty.fit"));

        var response = await client.PostAsync(Endpoint, content);

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        var result = (await ReadBody(response)).Files.ShouldHaveSingleItem();
        result.Outcome.ShouldBe(ImportFileOutcome.Rejected);
    }

    // ---------- duplicates ----------

    [Fact]
    public async Task Same_file_twice_in_one_request_is_queued_once()
    {
        var client = await _factory.CreateLoggedInClientAsync();
        var file = await GoldenFile("treadmill_run.fit");
        using var content = Multipart(file, file);

        var response = await client.PostAsync(Endpoint, content);

        var files = (await ReadBody(response)).Files;
        files.Count.ShouldBe(2);
        files[0].Outcome.ShouldBe(ImportFileOutcome.Queued);
        files[1].Outcome.ShouldBe(ImportFileOutcome.Duplicate);
    }

    [Fact]
    public async Task Same_file_in_a_second_request_is_duplicate()
    {
        var client = await _factory.CreateLoggedInClientAsync();
        var file = await GoldenFile("treadmill_run.fit");

        using (var first = Multipart(file))
        {
            var firstResponse = await client.PostAsync(Endpoint, first);
            firstResponse.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        }

        using var second = Multipart(file);
        var response = await client.PostAsync(Endpoint, second);

        var result = (await ReadBody(response)).Files.ShouldHaveSingleItem();
        result.Outcome.ShouldBe(ImportFileOutcome.Duplicate);
        result.JobId.ShouldBeNull();
    }

    [Fact]
    public async Task Same_file_from_two_users_is_queued_for_both()
    {
        var alice = await _factory.CreateLoggedInClientAsync();
        var bob = await _factory.CreateLoggedInClientAsync();
        var file = await GoldenFile("treadmill_run.fit");

        using var aliceContent = Multipart(file);
        using var bobContent = Multipart(file);
        var aliceResult = (await ReadBody(await alice.PostAsync(Endpoint, aliceContent))).Files.Single();
        var bobResult = (await ReadBody(await bob.PostAsync(Endpoint, bobContent))).Files.Single();

        aliceResult.Outcome.ShouldBe(ImportFileOutcome.Queued);
        bobResult.Outcome.ShouldBe(ImportFileOutcome.Queued);
    }

    [Fact]
    public async Task Mixed_batch_returns_one_result_per_file_in_order()
    {
        var client = await _factory.CreateLoggedInClientAsync();
        var run = await GoldenFile("treadmill_run.fit");
        var notFit = await GoldenFile("not-a-fit.fit");
        var ride = await GoldenFile("outdoor-cycling.fit");
        using var content = Multipart(run, notFit, ride, run);

        var response = await client.PostAsync(Endpoint, content);

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        var outcomes = (await ReadBody(response)).Files.Select(f => f.Outcome).ToList();
        outcomes.ShouldBe(new[]
        {
            ImportFileOutcome.Queued,
            ImportFileOutcome.Rejected,
            ImportFileOutcome.Queued,
            ImportFileOutcome.Duplicate
        });
    }
}