namespace FanFilm.Core.Models;

public enum ProviderMigrationStatus
{
    FullyImplemented,
    PartiallyImplemented,
    NotImplemented,
    BlockedByExternalDependency,
    IncompatibleWithJellyfinApi,
    NotLegallyReusable
}

public enum SourceQuality
{
    Unknown = 0,
    SD = 480,
    HD720 = 720,
    FullHD1080 = 1080,
    UHD4K = 2160
}

public sealed class SubtitleTrack
{
    public string Language { get; set; } = "und";
    public string Label { get; set; } = string.Empty;
    public string Format { get; set; } = "srt";
    public string Url { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
}

public sealed class SourceResult
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string ProviderId { get; set; } = string.Empty;
    public string ProviderName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string StreamType { get; set; } = "direct"; // direct, hls, local, dash
    public SourceQuality Quality { get; set; } = SourceQuality.Unknown;
    public string QualityLabel { get; set; } = "Auto";
    public string Language { get; set; } = "en";
    public string? AudioLabel { get; set; } // e.g., PL Lektor, PL Dubbing, EN Original
    public string? Container { get; set; }
    public string? Codec { get; set; }
    public long? FileSizeBytes { get; set; }
    public bool IsDirectPlayable { get; set; } = true;
    public bool RequiresAuth { get; set; }
    public bool IsDemo { get; set; }
    public string AvailabilityStatus { get; set; } = "available";
    public DateTimeOffset CheckedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public int Score { get; set; }
    public Dictionary<string, string> Headers { get; set; } = [];
    public List<SubtitleTrack> Subtitles { get; set; } = [];
}

public sealed record ProviderHealthReport(
    string ProviderId,
    string ProviderName,
    bool Enabled,
    bool Healthy,
    string Status,
    string Message,
    long LatencyMs,
    DateTimeOffset CheckedAtUtc);

public sealed class ProviderDescriptor
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Language { get; set; } = "multi";
    public string Category { get; set; } = "authorized"; // local, custom, public-domain, demo, legacy-pl, legacy-en
    public bool EnabledByDefault { get; set; }
    public bool IsActiveImplementation { get; set; }
    public bool IsDemo { get; set; }
    public bool SupportsMovies { get; set; }
    public bool SupportsSeries { get; set; }
    public bool RequiresAuth { get; set; }
    public string? OriginalSourceFile { get; set; }
    public ProviderMigrationStatus MigrationStatus { get; set; } = ProviderMigrationStatus.NotLegallyReusable;
    public string Notes { get; set; } = string.Empty;
}

public sealed class ProviderSearchError
{
    public string ProviderId { get; set; } = string.Empty;
    public string ProviderName { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool TimedOut { get; set; }
}

public sealed class AggregatedSourcesResult
{
    public string MediaTitle { get; set; } = string.Empty;
    public MediaType MediaType { get; set; }
    public int? Year { get; set; }
    public int? Season { get; set; }
    public int? Episode { get; set; }
    public List<SourceResult> Sources { get; set; } = [];
    public List<ProviderSearchError> Errors { get; set; } = [];
    public TimeSpan Elapsed { get; set; }
}

public sealed class PlaybackResolution
{
    public string SourceId { get; set; } = string.Empty;
    public string ProviderId { get; set; } = string.Empty;
    public string ResolvedUrl { get; set; } = string.Empty;
    public string StreamType { get; set; } = "direct";
    public string? Container { get; set; }
    public bool SupportsDirectPlay { get; set; } = true;
    public bool SupportsDirectStream { get; set; } = true;
    public string? MimeType { get; set; }
    public Dictionary<string, string> Headers { get; set; } = [];
    public List<SubtitleTrack> Subtitles { get; set; } = [];
    public DateTimeOffset ResolvedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
