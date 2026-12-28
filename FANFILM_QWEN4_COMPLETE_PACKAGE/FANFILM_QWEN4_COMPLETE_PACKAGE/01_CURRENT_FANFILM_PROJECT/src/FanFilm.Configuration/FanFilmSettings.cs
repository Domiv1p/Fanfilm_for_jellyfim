namespace FanFilm.Configuration;

/// <summary>
/// Platform-independent configuration model for FanFilm for Jellyfin (v2.0.0.0).
/// Sensitive keys are never logged or exposed in unredacted diagnostics.
/// </summary>
public sealed class FanFilmSettings
{
    public int ConfigVersion { get; set; } = 2;
    public string PreferredLanguage { get; set; } = "pl";
    public string MetadataLanguage { get; set; } = "pl-PL";
    public string Region { get; set; } = "PL";

    // External metadata & account credentials (user-supplied, never embedded)
    public string TmdbApiKey { get; set; } = string.Empty;
    public string TraktClientId { get; set; } = string.Empty;
    public string TraktAccessToken { get; set; } = string.Empty;
    public string FanartApiKey { get; set; } = string.Empty;
    public string OpenSubtitlesApiKey { get; set; } = string.Empty;

    // Real authorized provider settings
    public bool EnableInternetArchiveProvider { get; set; } = true;
    public bool EnableLocalLibraryProvider { get; set; } = true;
    public bool EnableCustomFeedProvider { get; set; } = true;

    // Ported legacy FanFilm scrapers (resources/lib/sources/pl + /en).
    // Master switch for the whole scraper layer; individual providers stay
    // individually addressable through ProviderRegistry / GET /FanFilm/Providers.
    public bool EnableLegacyScrapers { get; set; } = true;

    // Explicit per-scraper overrides keyed by provider id (e.g. "pl-animezone").
    // A present key wins over EnableLegacyScrapers, so users can enable a single
    // scraper while the rest of the layer is off, or disable one noisy scraper.
    public Dictionary<string, bool> LegacyScraperOverrides { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    // Credentials for legacy scrapers that speak the Polish REST API protocol
    // (nopremium.pl / rapideo.pl / twojlimit.pl). Keys mirror the original Kodi
    // setting ids ("<host>.username" / "<host>.password"); values are never logged.
    public Dictionary<string, string> LegacyScraperCredentials { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    // Resolver layer (urlresolver9 port): legal/official resolvers only.
    public bool EnableResolverEngine { get; set; } = true;

    // Demo catalog strictly separated and OFF by default in production!
    public bool EnableDemoCatalog { get; set; } = false;
    public bool EnableOpenMediaProvider { get => EnableDemoCatalog; set => EnableDemoCatalog = value; }

    public List<string> LocalLibraryPaths { get; set; } = [];
    public List<string> CustomFeedUrls { get; set; } = [];
    public List<string> AllowlistedFeedHosts { get; set; } = [];
    public int MaxFeedSizeBytes { get; set; } = 5 * 1024 * 1024;
    public int ProviderTimeoutSeconds { get; set; } = 10;
    public int MinimumQuality { get; set; } = 0;
    public List<string> PreferredAudioLanguages { get; set; } = ["pl", "en"];
    public bool SortSourcesByQuality { get; set; } = true;

    // Caching
    public int MetadataCacheMinutes { get; set; } = 360;
    public int SearchCacheMinutes { get; set; } = 30;
    public int CatalogCacheMinutes { get; set; } = 120;
    public int SourceCacheMinutes { get; set; } = 15;

    // Jellyfin Library (.strm + .nfo) export
    public string StrmExportPath { get; set; } = string.Empty;
    public bool AutoCreateNfoFiles { get; set; } = true;
    public bool IncludeAdultContent { get; set; } = false;

    // Logging
    public string LogLevel { get; set; } = "Information";

    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();
        if (ProviderTimeoutSeconds is < 1 or > 120)
        {
            errors.Add("ProviderTimeoutSeconds must be between 1 and 120.");
        }

        if (MaxFeedSizeBytes is < 1024 or > 50 * 1024 * 1024)
        {
            errors.Add("MaxFeedSizeBytes must be between 1024 and 52428800 bytes.");
        }

        if (MetadataCacheMinutes < 0 || SearchCacheMinutes < 0 || CatalogCacheMinutes < 0 || SourceCacheMinutes < 0)
        {
            errors.Add("Cache durations cannot be negative.");
        }

        if (MinimumQuality is not (0 or 480 or 720 or 1080 or 2160))
        {
            errors.Add("MinimumQuality must be one of: 0, 480, 720, 1080, 2160.");
        }

        foreach (var url in CustomFeedUrls)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                errors.Add($"Invalid custom feed URL: {url}");
            }
        }

        return errors;
    }

    public object ToRedactedSummary() => new
    {
        ConfigVersion,
        PreferredLanguage,
        MetadataLanguage,
        Region,
        HasTmdbApiKey = !string.IsNullOrWhiteSpace(TmdbApiKey),
        HasTraktClientId = !string.IsNullOrWhiteSpace(TraktClientId),
        HasTraktAccessToken = !string.IsNullOrWhiteSpace(TraktAccessToken),
        HasFanartApiKey = !string.IsNullOrWhiteSpace(FanartApiKey),
        HasOpenSubtitlesApiKey = !string.IsNullOrWhiteSpace(OpenSubtitlesApiKey),
        EnableInternetArchiveProvider,
        EnableLocalLibraryProvider,
        EnableCustomFeedProvider,
        EnableLegacyScrapers,
        LegacyScraperOverridesCount = LegacyScraperOverrides.Count,
        LegacyScraperCredentialsCount = LegacyScraperCredentials.Count,
        EnableResolverEngine,
        EnableDemoCatalog,
        LocalLibraryPathsCount = LocalLibraryPaths.Count,
        CustomFeedUrlsCount = CustomFeedUrls.Count,
        AllowlistedFeedHostsCount = AllowlistedFeedHosts.Count,
        MaxFeedSizeBytes,
        ProviderTimeoutSeconds,
        MinimumQuality,
        PreferredAudioLanguages,
        SortSourcesByQuality,
        MetadataCacheMinutes,
        SearchCacheMinutes,
        CatalogCacheMinutes,
        SourceCacheMinutes,
        StrmExportPath,
        AutoCreateNfoFiles,
        LogLevel
    };

    public static string RedactSecret(string? secret)
    {
        if (string.IsNullOrWhiteSpace(secret))
        {
            return "(not set)";
        }

        return secret.Length <= 4 ? "****" : $"****{secret[^4..]}";
    }
}
