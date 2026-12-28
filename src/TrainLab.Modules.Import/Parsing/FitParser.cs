using Dynastream.Fit;

using TrainLab.SharedKernel.Contracts.Imports;

using FitDateTime = Dynastream.Fit.DateTime;

namespace TrainLab.Modules.Import.Parsing;

public sealed class FitParser : IFitParser
{
    // FIT stores positions in "semicircles": 2^31 semicircles = 180 degrees.
    private const double SemicirclesToDegrees = 180.0 / 2147483648.0;

    public ParsedActivity Parse(Stream stream)
    {
        var decoder = new Decode();
        var sessions = new List<ParsedSession>();
        var records = new List<ParsedRecord>();

        var broadcaster = new MesgBroadcaster();
        decoder.MesgEvent += broadcaster.OnMesg;
        decoder.MesgDefinitionEvent += broadcaster.OnMesgDefinition;
        broadcaster.SessionMesgEvent += (_, e) => sessions.Add(ToSession((SessionMesg)e.mesg));
        broadcaster.RecordMesgEvent += (_, e) =>
        {
            var record = ToRecord((RecordMesg)e.mesg);
            if (record is not null)
                records.Add(record);
        };

        try
        {
            if (!decoder.IsFIT(stream))
                throw new InvalidFitFileException("Not a FIT file.");

            stream.Position = 0;
            if (!decoder.CheckIntegrity(stream))
                throw new InvalidFitFileException("The file is corrupt or incomplete (checksum mismatch).");

            stream.Position = 0;
            if (!decoder.Read(stream))
                throw new InvalidFitFileException("The file could not be decoded.");
        }
        catch (Exception ex) when (ex is FitException or EndOfStreamException or IOException)
        {
            throw new InvalidFitFileException($"The file could not be decoded: {ex.Message}", ex);
        }

        if (sessions.Count == 0)
            throw new InvalidFitFileException("The file contains no activity (no session found).");

        records.Sort((a, b) => a.Timestamp.CompareTo(b.Timestamp));

        return new ParsedActivity(
            StartTime: sessions.Min(s => s.StartTime),
            Sessions: sessions,
            Records: records);
    }

    private static ParsedSession ToSession(SessionMesg m) => new(
        Sport: (m.GetSport() ?? Sport.Generic).ToString(),
        SubSport: m.GetSubSport()?.ToString(),
        StartTime: ToUtc(m.GetStartTime() ?? m.GetTimestamp()),
        ElapsedSeconds: m.GetTotalElapsedTime() ?? 0,
        TimerSeconds: m.GetTotalTimerTime() ?? 0,
        DistanceMeters: m.GetTotalDistance(),
        AverageHeartRate: m.GetAvgHeartRate(),
        MaxHeartRate: m.GetMaxHeartRate());

    private static ParsedRecord? ToRecord(RecordMesg m)
    {
        var timestamp = m.GetTimestamp();
        if (timestamp is null)
            return null;

        return new ParsedRecord(
            Timestamp: ToUtc(timestamp),
            HeartRate: m.GetHeartRate(),
            SpeedMps: m.GetEnhancedSpeed() ?? m.GetSpeed(),
            DistanceMeters: m.GetDistance(),
            AltitudeMeters: m.GetEnhancedAltitude() ?? m.GetAltitude(),
            Power: m.GetPower(),
            Cadence: m.GetCadence(),
            Latitude: m.GetPositionLat() * SemicirclesToDegrees,
            Longitude: m.GetPositionLong() * SemicirclesToDegrees);
    }

    private static DateTimeOffset ToUtc(FitDateTime fitTime) =>
        new(System.DateTime.SpecifyKind(fitTime.GetDateTime(), DateTimeKind.Utc));
}