namespace TrainLab.Modules.Strava.Client;

/// <summary>Strava answered 429, or our own budget says stop. Try again later.</summary>
public sealed class StravaRateLimitedException(string message) : Exception(message);

/// <summary>The token was revoked or the athlete removed the app on strava.com.</summary>
public sealed class StravaUnauthorizedException(string message) : Exception(message);

public sealed class StravaApiException(string message) : Exception(message);
