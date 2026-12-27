using FanFilm.Configuration;
using FanFilm.Core.Models;
using FanFilm.Core.Services;

namespace FanFilm.Providers;

/// <summary>
/// Scans user-configured local media directories for authorized video files.
/// Migrates the concept of original FanFilm sources/en/library.py and sources/pl/pobrane.py.
/// </summary>
public sealed class LocalLibrarySourceProvider : ISourceProvider, IProviderHealthCheck
{
    private static readonly HashSet<string> VideoExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp4", ".mkv", ".avi", ".mov", ".m4v", ".webm", ".ts", ".m2ts"
    };

    private static readonly string[] SubtitleExtensions = [".srt", ".vtt"];

    private readonly Func<FanFilmSettings> _settingsAccessor;

    public LocalLibrarySourceProvider(Func<FanFilmSettings> settingsAccessor)
    {
        _settingsAccessor = settingsAccessor;
    }

    public ProviderDescriptor Descriptor { get; } = new()
    {
        Id = "local-library",
        Name = "Local Library / Downloads",
        Language = "multi",
        Category = "local",
        EnabledByDefault = true,
        IsActiveImplementation = true,
        IsDemo = false,
        SupportsMovies = true,
        SupportsSeries = true,
        RequiresAuth = false,
        OriginalSourceFile = "resources/lib/sources/pl/pobrane.py, resources/lib/sources/en/library.py",
        MigrationStatus = ProviderMigrationStatus.FullyImplemented,
        Notes = "Scans user-configured authorized local directories for matching movie/episode files and sidecar subtitles (.srt/.vtt)."
    };

    public bool IsEnabled()
    {
        var s = _settingsAccessor();
        return s.EnableLocalLibraryProvider && s.LocalLibraryPaths.Count > 0;
    }

    public Task<ProviderHealthReport> CheckHealthAsync(CancellationToken ct = default)
    {
        var s = _settingsAccessor();
        if (!s.EnableLocalLibraryProvider || s.LocalLibraryPaths.Count == 0)
        {
            return Task.FromResult(new ProviderHealthReport(
                Descriptor.Id, Descriptor.Name, false, false, "unconfigured",
                "No local library directories configured.", 0, DateTimeOffset.UtcNow));
        }

        var existing = s.LocalLibraryPaths.Count(Directory.Exists);
        var healthy = existing > 0;
        return Task.FromResult(new ProviderHealthReport(
            Descriptor.Id, Descriptor.Name, true, healthy,
            healthy ? "healthy" : "unhealthy",
            $"{existing}/{s.LocalLibraryPaths.Count} configured directory(ies) accessible.",
            0, DateTimeOffset.UtcNow));
    }

    public Task<IReadOnlyList<SourceResult>> SearchAsync(SourceSearchRequest request, CancellationToken ct = default)
    {
        var settings = _settingsAccessor();
        var results = new List<SourceResult>();
        var targetNorm = TitleNormalizer.NormalizeForMatch(request.Title);
        var origNorm = TitleNormalizer.NormalizeForMatch(request.OriginalTitle);

        foreach (var root in settings.LocalLibraryPaths)
        {
            ct.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root))
            {
                continue;
            }

            foreach (var file in Directory.EnumerateFiles(root, "*.*", SearchOption.AllDirectories))
            {
                ct.ThrowIfCancellationRequested();
                var ext = Path.GetExtension(file);
                if (!VideoExtensions.Contains(ext))
                {
                    continue;
                }

                var fileName = Path.GetFileNameWithoutExtension(file);
                var fileNorm = TitleNormalizer.NormalizeForMatch(fileName);

                var titleMatched =
                    (!string.IsNullOrEmpty(targetNorm) && fileNorm.Contains(targetNorm, StringComparison.Ordinal)) ||
                    (!string.IsNullOrEmpty(origNorm) && fileNorm.Contains(origNorm, StringComparison.Ordinal));

                if (!titleMatched)
                {
                    continue;
                }

                if (request.MediaType == MediaType.Episode && request.Season.HasValue && request.Episode.HasValue)
                {
                    var (s, e) = TitleNormalizer.ExtractSeasonEpisode(fileName);
                    if (s != request.Season || e != request.Episode)
                    {
                        continue;
                    }
                }
                else if (request.Year.HasValue)
                {
                    var fileYear = TitleNormalizer.ExtractYear(fileName);
                    if (fileYear.HasValue && fileYear.Value != request.Year.Value)
                    {
                        continue;
                    }
                }

                var info = new FileInfo(file);
                var parsed = ReleaseInfoParser.Parse(Path.GetFileName(file));
                var subtitles = FindSidecarSubtitles(file);
                results.Add(new SourceResult
                {
                    Id = $"local:{Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(file)))[..12]}",
                    ProviderId = Descriptor.Id,
                    ProviderName = Descriptor.Name,
                    Title = Path.GetFileName(file),
                    Url = file,
                    StreamType = "local",
                    Quality = parsed.Quality,
                    QualityLabel = parsed.QualityLabel,
                    Language = parsed.AudioLabel is not null ? "pl" : settings.PreferredLanguage,
                    AudioLabel = parsed.AudioLabel,
                    Codec = parsed.VideoCodec,
                    Container = parsed.Container ?? ext.TrimStart('.').ToLowerInvariant(),
                    FileSizeBytes = info.Exists ? info.Length : null,
                    IsDirectPlayable = true,
                    RequiresAuth = false,
                    IsDemo = false,
                    Subtitles = subtitles
                });
            }
        }

        return Task.FromResult<IReadOnlyList<SourceResult>>(results);
    }

    private static List<SubtitleTrack> FindSidecarSubtitles(string videoFile)
    {
        var list = new List<SubtitleTrack>();
        var dir = Path.GetDirectoryName(videoFile);
        var stem = Path.GetFileNameWithoutExtension(videoFile);
        if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir))
        {
            return list;
        }

        foreach (var ext in SubtitleExtensions)
        {
            foreach (var sub in Directory.EnumerateFiles(dir, $"{stem}*{ext}"))
            {
                var subName = Path.GetFileNameWithoutExtension(sub);
                var suffix = subName.Length > stem.Length ? subName[stem.Length..].TrimStart('.', '-', '_') : string.Empty;
                list.Add(new SubtitleTrack
                {
                    Language = string.IsNullOrWhiteSpace(suffix) ? "und" : suffix,
                    Label = Path.GetFileName(sub),
                    Format = ext.TrimStart('.').ToLowerInvariant(),
                    Url = sub
                });
            }
        }

        return list;
    }

    public Task<PlaybackResolution?> ResolveAsync(SourceResult source, CancellationToken ct = default)
    {
        if (!File.Exists(source.Url))
        {
            return Task.FromResult<PlaybackResolution?>(null);
        }

        var ext = Path.GetExtension(source.Url).TrimStart('.').ToLowerInvariant();
        return Task.FromResult<PlaybackResolution?>(new PlaybackResolution
        {
            SourceId = source.Id,
            ProviderId = Descriptor.Id,
            ResolvedUrl = source.Url,
            StreamType = "local",
            Container = ext,
            MimeType = ext switch
            {
                "mkv" => "video/x-matroska",
                "webm" => "video/webm",
                "avi" => "video/x-msvideo",
                _ => "video/mp4"
            },
            SupportsDirectPlay = true,
            SupportsDirectStream = true
        });
    }

    private static SourceQuality DetectQuality(string name)
    {
        if (name.Contains("2160p", StringComparison.OrdinalIgnoreCase) || name.Contains("4k", StringComparison.OrdinalIgnoreCase))
        {
            return SourceQuality.UHD4K;
        }

        if (name.Contains("1080p", StringComparison.OrdinalIgnoreCase))
        {
            return SourceQuality.FullHD1080;
        }

        if (name.Contains("720p", StringComparison.OrdinalIgnoreCase))
        {
            return SourceQuality.HD720;
        }

        if (name.Contains("480p", StringComparison.OrdinalIgnoreCase))
        {
            return SourceQuality.SD;
        }

        return SourceQuality.Unknown;
    }
}
