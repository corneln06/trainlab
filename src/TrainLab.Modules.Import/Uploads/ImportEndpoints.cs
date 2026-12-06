using System.Security.Claims;
using System.Security.Cryptography;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using TrainLab.Infrastructure.Storage;
using TrainLab.Modules.Import.Persistence;
using TrainLab.SharedKernel.Users;

namespace TrainLab.Modules.Import.Uploads;

public static class ImportEndpoints
{
    private const int MaxFileNameLength = 255;
    private const long MultipartOverheadBytes = 1024 * 1024;

    public static IEndpointRouteBuilder MapImportEndpoints(this IEndpointRouteBuilder api)
    {
        var limits = api.ServiceProvider.GetRequiredService<IOptions<UploadOptions>>().Value;
        var maxRequestBytes =
            (long)limits.MaxFileSizeBytes * limits.MaxFilesPerRequest + MultipartOverheadBytes;

        api.MapPost("/imports", UploadAsync)

            .DisableAntiforgery()
            .WithFormOptions(multipartBodyLengthLimit: maxRequestBytes)
            .WithMetadata(new RequestSizeLimitAttribute(maxRequestBytes));

        api.MapGet("/imports", ListJobsAsync);
        api.MapGet("/imports/{id:guid}", GetJobAsync);
        return api;
    }

    private static async Task<Results<Accepted<ImportUploadResponse>, ValidationProblem>> UploadAsync(
        IFormFileCollection files,
        ClaimsPrincipal user,
        ImportDbContext db,
        IFileStorage storage,
        IOptions<UploadOptions> options,
        TimeProvider clock,
        CancellationToken ct)
    {
        var limits = options.Value;

        if (files.Count == 0)
            return ValidationError("files", "At least one file is required.");

        if (files.Count > limits.MaxFilesPerRequest)
            return ValidationError("files",
                $"At most {limits.MaxFilesPerRequest} files can be uploaded at once.");

        var userId = user.GetUserId();
        var now = clock.GetUtcNow();
        var seenHashes = new HashSet<string>();
        var results = new List<ImportFileResult>(files.Count);

        foreach (var file in files)
        {
            var fileName = Path.GetFileName(file.FileName);
            if (fileName.Length > MaxFileNameLength)
                fileName = fileName[..MaxFileNameLength];

            if (file.Length == 0)
            {
                results.Add(Rejected(fileName, "The file is empty."));
                continue;
            }

            if (file.Length > limits.MaxFileSizeBytes)
            {
                results.Add(Rejected(fileName,
                    $"The file is larger than {limits.MaxFileSizeBytes / (1024 * 1024)} MB."));
                continue;
            }

            await using var stream = file.OpenReadStream();

            if (!await FitFileSignature.IsFitAsync(stream, ct))
            {
                results.Add(Rejected(fileName, "Not a FIT file."));
                continue;
            }

            stream.Position = 0;
            var hash = Convert.ToHexStringLower(await SHA256.HashDataAsync(stream, ct));
            stream.Position = 0;

            var alreadyStored = await db.RawFiles
                .AnyAsync(f => f.UserId == userId && f.Sha256 == hash, ct);

            if (!seenHashes.Add(hash) || alreadyStored)
            {
                results.Add(new ImportFileResult(fileName, ImportFileOutcome.Duplicate, null, null));
                continue;
            }

            var storageKey = await storage.SaveAsync(stream, ct);

            var rawFile = new RawFile
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                StorageKey = storageKey,
                Sha256 = hash,
                OriginalFileName = fileName,
                SizeBytes = file.Length,
                UploadAt = now
            };

            var job = new ImportJob
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                RawFileId = rawFile.Id,
                Status = ImportStatus.Queued,
                CreatedAt = now
            };

            db.RawFiles.Add(rawFile);
            db.ImportJobs.Add(job);

            results.Add(new ImportFileResult(fileName, ImportFileOutcome.Queued, job.Id, null));
        }
        await db.SaveChangesAsync(ct);

        return TypedResults.Accepted((string?)null, new ImportUploadResponse(results));
    }

    private static ValidationProblem ValidationError(string field, string message) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { [field] = [message] });

    private static ImportFileResult Rejected(string fileName, string reason) =>
        new(fileName, ImportFileOutcome.Rejected, null, reason);
    private const int RecentJobsLimit = 50;

    private static async Task<Ok<List<ImportJobDto>>> ListJobsAsync(
        ClaimsPrincipal user, ImportDbContext db, CancellationToken ct)
    {
        var userId = user.GetUserId();

        var jobs = await (
                from j in db.ImportJobs
                join f in db.RawFiles on j.RawFileId equals f.Id
                where j.UserId == userId
                orderby j.CreatedAt descending
                select new ImportJobDto(j.Id, f.OriginalFileName, j.Status, j.Error, j.CreatedAt, j.FinishedAt))
            .Take(RecentJobsLimit)
            .ToListAsync(ct);

        return TypedResults.Ok(jobs);
    }

    private static async Task<Results<Ok<ImportJobDto>, NotFound>> GetJobAsync(
        Guid id, ClaimsPrincipal user, ImportDbContext db, CancellationToken ct)
    {
        var userId = user.GetUserId();

        var job = await (
                from j in db.ImportJobs
                join f in db.RawFiles on j.RawFileId equals f.Id
                where j.Id == id && j.UserId == userId
                select new ImportJobDto(j.Id, f.OriginalFileName, j.Status, j.Error, j.CreatedAt, j.FinishedAt))
            .SingleOrDefaultAsync(ct);

        return job is null ? TypedResults.NotFound() : TypedResults.Ok(job);
    }
}