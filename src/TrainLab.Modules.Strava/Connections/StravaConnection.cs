using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace TrainLab.Modules.Strava.Connections;

/// <summary>A user's link to their Strava account. One per user.</summary>
public class StravaConnection
{
    public Guid UserId { get; set; }

    public long AthleteId { get; set; }
    public string? AthleteName { get; set; }

    /// <summary>Scopes the athlete granted, e.g. "read,activity:read_all".</summary>
    public required string Scope { get; set; }

    /// <summary>Encrypted with ASP.NET Core Data Protection; never stored in plain text.</summary>
    public required string AccessTokenProtected { get; set; }

    /// <summary>Encrypted. Strava may return a new one on every refresh.</summary>
    public required string RefreshTokenProtected { get; set; }

    public DateTimeOffset AccessTokenExpiresAt { get; set; }
    public DateTimeOffset ConnectedAt { get; set; }

    /// <summary>Start time of the newest activity already looked at; the next sync asks for newer ones.</summary>
    public DateTimeOffset? SyncedUpTo { get; set; }

    public DateTimeOffset? LastSyncedAt { get; set; }

    /// <summary>Why the last sync stopped early, shown on the Settings page. Null when it went fine.</summary>
    public string? LastError { get; set; }
}

public class StravaConnectionConfiguration : IEntityTypeConfiguration<StravaConnection>
{
    public void Configure(EntityTypeBuilder<StravaConnection> builder)
    {
        builder.ToTable("connections");
        builder.HasKey(c => c.UserId);
        builder.HasIndex(c => c.AthleteId);

        builder.Property(c => c.AthleteName).HasMaxLength(200);
        builder.Property(c => c.Scope).HasMaxLength(200);
        builder.Property(c => c.LastError).HasMaxLength(500);
    }
}
