using FanFilm.Configuration;
using MediaBrowser.Model.Plugins;

namespace FanFilm.Jellyfin.Plugin.Configuration;

/// <summary>
/// XML-persisted Jellyfin plugin configuration (v2) mapped cleanly to FanFilmSettings.
/// </summary>
public sealed class PluginConfiguration : BasePluginConfiguration
{
    public int ConfigVersion { get; set; } = 2;
    public string PreferredLanguage { get; set; } = "pl";
    public string MetadataLanguage { get; set; } = "pl-PL";
    public string Region { get; set; } = "PL";

    public string TmdbApiKey { get; set; } = string.Empty;
    public string TraktClientId { get; set; } = string.Empty;
    public string TraktAccessToken { get; set; } = string.Empty;
    public string FanartApiKey { get; set; } = string.Empty;
    public string OpenSubtitlesApiKey { get; set; } = string.Empty;

    public bool EnableInternetArchiveProvider { get; set; } = true;
    public bool EnableLocalLibraryProvider { get; set; } = true;
    public bool EnableCustomFeedProvider { get; set; } = true;
    public bool EnableDemoCatalog { get; set; } = false;

    public string LocalLibraryPathsCsv { get; set; } = string.Empty;
    public string CustomFeedUrlsCsv { get; set; } = string.Empty;
    public string AllowlistedFeedHostsCsv { get; set; } = string.Empty;
    public int MaxFeedSizeBytes { get; set; } = 5 * 1024 * 1024;
    public int ProviderTimeoutSeconds { get; set; } = 10;
    public int MinimumQuality { get; set; } = 0;
    public string PreferredAudioLanguagesCsv { get; set; } = "pl,en";
    public bool SortSourcesByQuality { get; set; } = true;

    public int MetadataCacheMinutes { get; set; } = 360;
    public int SearchCacheMinutes { get; set; } = 30;
    public int CatalogCacheMinutes { get; set; } = 120;
    public int SourceCacheMinutes { get; set; } = 15;

    public string StrmExportPath { get; set; } = string.Empty;
    public bool AutoCreateNfoFiles { get; set; } = true;
    public string LogLevel { get; set; } = "Information";

    public FanFilmSettings ToSettings() => new()
    {
        ConfigVersion = ConfigVersion,
        PreferredLanguage = PreferredLanguage,
        MetadataLanguage = MetadataLanguage,
        Region = Region,
        TmdbApiKey = TmdbApiKey,
        TraktClientId = TraktClientId,
        TraktAccessToken = TraktAccessToken,
        FanartApiKey = FanartApiKey,
        OpenSubtitlesApiKey = OpenSubtitlesApiKey,
        EnableInternetArchiveProvider = EnableInternetArchiveProvider,
        EnableLocalLibraryProvider = EnableLocalLibraryProvider,
        EnableCustomFeedProvider = EnableCustomFeedProvider,
        EnableDemoCatalog = EnableDemoCatalog,
        LocalLibraryPaths = SplitCsv(LocalLibraryPathsCsv),
        CustomFeedUrls = SplitCsv(CustomFeedUrlsCsv),
        AllowlistedFeedHosts = SplitCsv(AllowlistedFeedHostsCsv),
        MaxFeedSizeBytes = MaxFeedSizeBytes,
        ProviderTimeoutSeconds = ProviderTimeoutSeconds,
        MinimumQuality = MinimumQuality,
        PreferredAudioLanguages = SplitCsv(PreferredAudioLanguagesCsv),
        SortSourcesByQuality = SortSourcesByQuality,
        MetadataCacheMinutes = MetadataCacheMinutes,
        SearchCacheMinutes = SearchCacheMinutes,
        CatalogCacheMinutes = CatalogCacheMinutes,
        SourceCacheMinutes = SourceCacheMinutes,
        StrmExportPath = StrmExportPath,
        AutoCreateNfoFiles = AutoCreateNfoFiles,
        LogLevel = LogLevel
    };

    private static List<string> SplitCsv(string? csv) =>
        string.IsNullOrWhiteSpace(csv)
            ? []
            : csv.Split([',', ';', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
}
