namespace TrainLab.Modules.Strava;

/// <summary>
/// Settings for the Strava API app. ClientId and ClientSecret come from user-secrets
/// (dev) or environment variables (prod), never from appsettings in the repo.
/// </summary>
public sealed class StravaOptions
{
    public const string SectionName = "Strava";

    public string? ClientId { get; set; }
    public string? ClientSecret { get; set; }

    /// <summary>Where Strava sends the browser back. Goes through the Vite proxy in development.</summary>
    public string RedirectUri { get; set; } = "http://localhost:5173/api/strava/callback";

    /// <summary>Frontend page to land on after connecting.</summary>
    public string AppReturnPath { get; set; } = "/settings";

    public string ApiBaseUrl { get; set; } = "https://www.strava.com";

    /// <summary>How often every connected account is checked for new activities.</summary>
    public int SyncIntervalMinutes { get; set; } = 30;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ClientId) && !string.IsNullOrWhiteSpace(ClientSecret);
}
