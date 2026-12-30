using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

using TrainLab.Tools.BulkImport;

// Uploads every .fit file in a folder (and its subfolders) to a running TrainLab API.
//
//   TRAINLAB_EMAIL=me@example.com TRAINLAB_PASSWORD=... \
//   dotnet run --project src/TrainLab.Tools.BulkImport -- ~/Garmin/export
//
// Optional: TRAINLAB_URL (default http://localhost:5222).
// Credentials come from environment variables so they never end up in shell history or the repo.

if (args.Length != 1)
{
    Console.Error.WriteLine("Usage: dotnet run --project src/TrainLab.Tools.BulkImport -- <folder with .fit files>");
    return 2;
}
if (!Directory.Exists(args[0]))
{
    Console.Error.WriteLine($"Folder not found: {args[0]}");
    Console.Error.WriteLine("If it's a watch: newer Garmins connect over MTP and don't show up as a disk. Copy the files off first.");
    return 2;
}

var baseUrl = Environment.GetEnvironmentVariable("TRAINLAB_URL") ?? "http://localhost:5222";
var email = Environment.GetEnvironmentVariable("TRAINLAB_EMAIL");
var password = Environment.GetEnvironmentVariable("TRAINLAB_PASSWORD");
if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
{
    Console.Error.WriteLine("Set TRAINLAB_EMAIL and TRAINLAB_PASSWORD first.");
    return 2;
}

var files = FileBatcher.FindFitFiles(args[0]);
Console.WriteLine($"Found {files.Count} .fit files in {args[0]}.");
if (files.Count == 0)
    return 0;

// The cookie container keeps the login cookie for the following requests.
using var http = new HttpClient(new HttpClientHandler { CookieContainer = new CookieContainer() })
{
    BaseAddress = new Uri(baseUrl),
    Timeout = TimeSpan.FromMinutes(5),
};

var login = await http.PostAsJsonAsync("/api/auth/login?useCookies=true", new { email, password });
if (!login.IsSuccessStatusCode)
{
    Console.Error.WriteLine($"Login failed ({(int)login.StatusCode}). Check the email, password and TRAINLAB_URL.");
    return 1;
}

var json = new JsonSerializerOptions(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
var totals = new Dictionary<string, int>();
var batches = FileBatcher.Batch(files);

for (var i = 0; i < batches.Count; i++)
{
    using var content = new MultipartFormDataContent();
    foreach (var file in batches[i])
    {
        var part = new ByteArrayContent(await File.ReadAllBytesAsync(file.FullName));
        part.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        content.Add(part, "files", file.Name);
    }

    var response = await http.PostAsync("/api/imports", content);
    if (response.StatusCode != HttpStatusCode.Accepted)
    {
        Console.Error.WriteLine($"Batch {i + 1}: upload failed ({(int)response.StatusCode}): {await response.Content.ReadAsStringAsync()}");
        totals["Failed batch"] = totals.GetValueOrDefault("Failed batch") + batches[i].Count;
        continue;
    }

    var body = await response.Content.ReadFromJsonAsync<UploadResponse>(json);
    foreach (var result in body?.Files ?? [])
    {
        totals[result.Outcome] = totals.GetValueOrDefault(result.Outcome) + 1;
        if (result.Outcome == "Rejected")
            Console.WriteLine($"  rejected {result.FileName}: {result.Reason}");
    }
    Console.WriteLine($"Batch {i + 1}/{batches.Count} uploaded ({batches[i].Count} files).");
}

Console.WriteLine();
foreach (var (outcome, count) in totals.OrderBy(t => t.Key))
    Console.WriteLine($"{outcome,-13} {count}");
Console.WriteLine("Queued files are processed in the background; watch them on the Import page.");
return 0;

namespace TrainLab.Tools.BulkImport
{
    internal record UploadResponse(List<FileResult> Files);

    internal record FileResult(string FileName, string Outcome, Guid? JobId, string? Reason);
}
