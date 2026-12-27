using System.Security;
using System.Text;
using FanFilm.Configuration;
using FanFilm.Core.Models;
using FanFilm.Core.Services;

namespace FanFilm.Playback;

public sealed record LibraryExportResult(bool Success, string? StrmPath, string? NfoPath, string Message);

/// <summary>
/// Exports authorized playable items as native Jellyfin .strm + .nfo files
/// (movies, TV shows with tvshow.nfo, seasons including S00 specials, and episodes with episode .nfo).
/// </summary>
public sealed class LibraryExportService
{
    private readonly Func<FanFilmSettings> _settingsAccessor;

    public LibraryExportService(Func<FanFilmSettings> settingsAccessor)
    {
        _settingsAccessor = settingsAccessor;
    }

    public LibraryExportResult ExportMovie(MediaItem movie, PlaybackResolution resolution, string? overrideBasePath = null)
    {
        ArgumentNullException.ThrowIfNull(movie);
        ArgumentNullException.ThrowIfNull(resolution);

        var settings = _settingsAccessor();
        var basePath = string.IsNullOrWhiteSpace(overrideBasePath) ? settings.StrmExportPath : overrideBasePath;
        if (string.IsNullOrWhiteSpace(basePath))
        {
            return new LibraryExportResult(false, null, null, "StrmExportPath is not configured.");
        }

        var safeTitle = TitleNormalizer.SanitizeFileName(movie.Title);
        var folderName = movie.Year.HasValue ? $"{safeTitle} ({movie.Year.Value})" : safeTitle;
        var movieDir = Path.Combine(basePath, "Movies", folderName);
        Directory.CreateDirectory(movieDir);

        var strmPath = Path.Combine(movieDir, $"{folderName}.strm");
        File.WriteAllText(strmPath, resolution.ResolvedUrl.Trim() + Environment.NewLine, Encoding.UTF8);

        string? nfoPath = null;
        if (settings.AutoCreateNfoFiles)
        {
            nfoPath = Path.Combine(movieDir, $"{folderName}.nfo");
            File.WriteAllText(nfoPath, BuildMovieNfo(movie), Encoding.UTF8);
        }

        return new LibraryExportResult(true, strmPath, nfoPath, $"Exported movie '{movie.Title}' to Jellyfin library.");
    }

    public LibraryExportResult ExportEpisode(
        MediaItem series,
        int seasonNumber,
        int episodeNumber,
        string episodeTitle,
        PlaybackResolution resolution,
        string? episodeOverview = null,
        string? overrideBasePath = null)
    {
        ArgumentNullException.ThrowIfNull(series);
        ArgumentNullException.ThrowIfNull(resolution);

        var settings = _settingsAccessor();
        var basePath = string.IsNullOrWhiteSpace(overrideBasePath) ? settings.StrmExportPath : overrideBasePath;
        if (string.IsNullOrWhiteSpace(basePath))
        {
            return new LibraryExportResult(false, null, null, "StrmExportPath is not configured.");
        }

        var safeShow = TitleNormalizer.SanitizeFileName(series.Title);
        var showFolder = series.Year.HasValue ? $"{safeShow} ({series.Year.Value})" : safeShow;
        var showDir = Path.Combine(basePath, "Shows", showFolder);
        var seasonFolderName = seasonNumber == 0 ? "Specials" : $"Season {seasonNumber:D2}";
        var seasonDir = Path.Combine(showDir, seasonFolderName);
        Directory.CreateDirectory(seasonDir);

        if (settings.AutoCreateNfoFiles)
        {
            var showNfoPath = Path.Combine(showDir, "tvshow.nfo");
            if (!File.Exists(showNfoPath))
            {
                File.WriteAllText(showNfoPath, BuildTvShowNfo(series), Encoding.UTF8);
            }
        }

        var safeEp = TitleNormalizer.SanitizeFileName(episodeTitle, $"Episode {episodeNumber}");
        var baseName = $"{safeShow} - S{seasonNumber:D2}E{episodeNumber:D2} - {safeEp}";
        var strmPath = Path.Combine(seasonDir, $"{baseName}.strm");
        File.WriteAllText(strmPath, resolution.ResolvedUrl.Trim() + Environment.NewLine, Encoding.UTF8);

        string? nfoPath = null;
        if (settings.AutoCreateNfoFiles)
        {
            nfoPath = Path.Combine(seasonDir, $"{baseName}.nfo");
            File.WriteAllText(nfoPath, BuildEpisodeNfo(series.Title, seasonNumber, episodeNumber, episodeTitle, episodeOverview), Encoding.UTF8);
        }

        return new LibraryExportResult(true, strmPath, nfoPath, $"Exported episode S{seasonNumber:D2}E{episodeNumber:D2} of '{series.Title}'.");
    }

    private static string BuildMovieNfo(MediaItem movie)
    {
        var sb = new StringBuilder();
        sb.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        sb.AppendLine("<movie>");
        sb.AppendLine($"  <title>{XmlEscape(movie.Title)}</title>");
        if (!string.IsNullOrWhiteSpace(movie.OriginalTitle))
        {
            sb.AppendLine($"  <originaltitle>{XmlEscape(movie.OriginalTitle)}</originaltitle>");
        }

        if (movie.Year.HasValue)
        {
            sb.AppendLine($"  <year>{movie.Year.Value}</year>");
        }

        if (!string.IsNullOrWhiteSpace(movie.Overview))
        {
            sb.AppendLine($"  <plot>{XmlEscape(movie.Overview)}</plot>");
        }

        if (movie.Rating.HasValue)
        {
            sb.AppendLine($"  <rating>{movie.Rating.Value:0.0}</rating>");
        }

        if (movie.RuntimeMinutes.HasValue)
        {
            sb.AppendLine($"  <runtime>{movie.RuntimeMinutes.Value}</runtime>");
        }

        foreach (var genre in movie.Genres)
        {
            sb.AppendLine($"  <genre>{XmlEscape(genre)}</genre>");
        }

        AppendIds(sb, movie.ExternalIds);
        sb.AppendLine("</movie>");
        return sb.ToString();
    }

    private static string BuildTvShowNfo(MediaItem series)
    {
        var sb = new StringBuilder();
        sb.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        sb.AppendLine("<tvshow>");
        sb.AppendLine($"  <title>{XmlEscape(series.Title)}</title>");
        if (series.Year.HasValue)
        {
            sb.AppendLine($"  <year>{series.Year.Value}</year>");
        }

        if (!string.IsNullOrWhiteSpace(series.Overview))
        {
            sb.AppendLine($"  <plot>{XmlEscape(series.Overview)}</plot>");
        }

        foreach (var genre in series.Genres)
        {
            sb.AppendLine($"  <genre>{XmlEscape(genre)}</genre>");
        }

        AppendIds(sb, series.ExternalIds);
        sb.AppendLine("</tvshow>");
        return sb.ToString();
    }

    private static string BuildEpisodeNfo(string showTitle, int season, int episode, string episodeTitle, string? overview)
    {
        var sb = new StringBuilder();
        sb.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        sb.AppendLine("<episodedetails>");
        sb.AppendLine($"  <showtitle>{XmlEscape(showTitle)}</showtitle>");
        sb.AppendLine($"  <title>{XmlEscape(episodeTitle)}</title>");
        sb.AppendLine($"  <season>{season}</season>");
        sb.AppendLine($"  <episode>{episode}</episode>");
        if (!string.IsNullOrWhiteSpace(overview))
        {
            sb.AppendLine($"  <plot>{XmlEscape(overview)}</plot>");
        }

        sb.AppendLine("</episodedetails>");
        return sb.ToString();
    }

    private static void AppendIds(StringBuilder sb, ExternalIds ids)
    {
        if (!string.IsNullOrWhiteSpace(ids.TmdbId))
        {
            sb.AppendLine($"  <uniqueid type=\"tmdb\" default=\"true\">{XmlEscape(ids.TmdbId)}</uniqueid>");
        }

        if (!string.IsNullOrWhiteSpace(ids.ImdbId))
        {
            sb.AppendLine($"  <uniqueid type=\"imdb\">{XmlEscape(ids.ImdbId)}</uniqueid>");
        }

        if (!string.IsNullOrWhiteSpace(ids.TvdbId))
        {
            sb.AppendLine($"  <uniqueid type=\"tvdb\">{XmlEscape(ids.TvdbId)}</uniqueid>");
        }
    }

    private static string XmlEscape(string? value) =>
        SecurityElement.Escape(value ?? string.Empty) ?? string.Empty;
}
