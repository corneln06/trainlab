namespace TrainLab.Modules.Strava.Sync;

/// <summary>
/// Strava's sport_type mapped to the names the FIT SDK uses, so a Strava run and a Garmin run
/// look the same to Analytics (zones are per sport) and to the activity filters.
/// </summary>
public static class StravaSports
{
    public static (string Sport, string? SubSport) Map(string sportType, bool trainer, bool hasGps) => sportType switch
    {
        "Run" => ("Running", trainer ? "Treadmill" : null),
        "TrailRun" => ("Running", "Trail"),
        "VirtualRun" => ("Running", "VirtualActivity"),
        "Ride" => ("Cycling", trainer ? "IndoorCycling" : null),
        "VirtualRide" => ("Cycling", "VirtualActivity"),
        "GravelRide" => ("Cycling", "GravelCycling"),
        "MountainBikeRide" => ("Cycling", "Mountain"),
        "EBikeRide" or "EMountainBikeRide" => ("EBiking", null),
        "Swim" => ("Swimming", hasGps ? "OpenWater" : "LapSwimming"),
        "Walk" => ("Walking", null),
        "Hike" => ("Hiking", null),
        "Rowing" or "VirtualRow" => ("Rowing", null),
        "NordicSki" => ("CrossCountrySkiing", null),
        "AlpineSki" => ("AlpineSkiing", null),
        "WeightTraining" => ("Training", "StrengthTraining"),
        "Yoga" => ("Training", "Yoga"),
        "Workout" or "Crossfit" or "HighIntensityIntervalTraining" => ("Training", null),
        _ => ("Generic", null),
    };
}
