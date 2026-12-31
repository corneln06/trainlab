using System.Globalization;

namespace TrainLab.SharedKernel.Contracts.Imports;

/// <summary>
/// Where an activity came from. A FIT upload is identified by the Import module's raw file,
/// an activity from an external service by that service's id.
/// </summary>
public sealed record ActivitySource(string Kind, Guid? RawFileId, string? ExternalId)
{
    public const string FitFileKind = "FitFile";
    public const string StravaKind = "Strava";

    public static ActivitySource FitFile(Guid rawFileId) => new(FitFileKind, rawFileId, null);

    public static ActivitySource Strava(long stravaActivityId) =>
        new(StravaKind, null, stravaActivityId.ToString(CultureInfo.InvariantCulture));

    public override string ToString() => RawFileId is { } id ? $"{Kind}:{id}" : $"{Kind}:{ExternalId}";
}
