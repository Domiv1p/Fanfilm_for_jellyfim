using System.Diagnostics;
using FanFilm.Configuration;
using FanFilm.Core.Models;
using FanFilm.Core.Services;
using Microsoft.Extensions.Logging;

namespace FanFilm.Providers;

/// <summary>
/// Base class for every ported legacy FanFilm scraper.
/// Mirrors the Python <c>class source</c> contract (<c>movie</c> / <c>tvshow</c> /
/// <c>episode</c> / <c>sources</c> / <c>resolve</c>) while adding the cross-cutting
/// concerns required by the Ultimate Master Prompt: error isolation, timeouts,
/// cancellation, logging, health checks and DI-friendly configuration.
/// </summary>
/// <remarks>
/// Subclasses only declare metadata (id, name, language, domains, base link,
/// capabilities) and the fetch/parse strategy. Everything else — retry policy,
/// SSRF validation, timing, exception handling and descriptor assembly — is
/// inherited, so a scraper cannot accidentally skip them.
/// </remarks>
public abstract class ScraperProviderBase : ISourceProvider, IProviderHealthCheck
{
    private readonly Func<FanFilmSettings> _settingsAccessor;
    private readonly ILogger _logger;

    protected ScraperProviderBase(Func<FanFilmSettings> settingsAccessor, ILogger logger)
    {
        _settingsAccessor = settingsAccessor ?? throw new ArgumentNullException(nameof(settingsAccessor));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    // ---- Subclass-declared metadata (the "source.__init__" contract) ----

    /// <summary>Stable identifier, e.g. <c>pl-animezone</c>.</summary>
    public abstract string ProviderId { get; }

    /// <summary>Human-readable name, e.g. <c>AnimeZone</c>.</summary>
    public abstract string ProviderName { get; }

    /// <summary><c>pl</c>, <c>en</c> or <c>multi</c>.</summary>
    public abstract string Language { get; }

    /// <summary>Hosts the scraper is allowed to talk to (suffix-aware matching).</summary>
    public abstract IReadOnlyList<string> Domains { get; }

    /// <summary>Canonical base URL used to build request URLs.</summary>
    public abstract string BaseLink { get; }

    /// <summary>True when the scraper serves movies, false for series-only scrapers.</summary>
    public abstract bool SupportsMovies { get; }

    /// <summary>True when the scraper serves series/episodes.</summary>
    public abstract bool SupportsSeries { get; }

    /// <summary>Set when the scraper requires a user-supplied API key or account.</summary>
    public virtual bool RequiresAuth => false;

    /// <summary>Relative path of the original Python implementation, for provenance.</summary>
    public virtual string? OriginalSourceFile => null;

    /// <summary>True when the scraper is reachable without any credentials (keyless).</summary>
    public virtual bool IsKeyless => true;

    /// <summary>Optional API-key holder consulted by <see cref="IsConfigured"/>.</summary>
    protected virtual Func<FanFilmSettings, string?>? KeySelector => null;

    // ---- ISourceProvider ----

    public ProviderDescriptor Descriptor => new()
    {
        Id = ProviderId,
        Name = ProviderName,
        Language = Language,
        Category = SupportsSeries ? "legacy-pl" : "legacy-en",
        EnabledByDefault = IsEnabledByDefault,
        IsActiveImplementation = true,
        IsDemo = false,
        SupportsMovies = SupportsMovies,
        SupportsSeries = SupportsSeries,
        RequiresAuth = RequiresAuth,
        OriginalSourceFile = OriginalSourceFile,
        MigrationStatus = MigrationStatus,
        Notes = Notes
    };

    /// <summary>Subclasses opt in to being active by default (settings can still disable them).</summary>
    protected virtual bool IsEnabledByDefault => true;

    public abstract ProviderMigrationStatus MigrationStatus { get; }

    public virtual string Notes =>
        $"Ported from {OriginalSourceFile ?? ProviderId} (domains: {string.Join(", ", Domains)}).";

    /// <summary>Whether the scraper is switched on in configuration.</summary>
    public virtual bool IsEnabled() => _settingsAccessor().EnableLegacyScrapers;

    /// <summary>Whether the scraper has everything it needs to actually run.</summary>
    public virtual bool IsConfigured() =>
        IsKeyless || KeySelector?.Invoke(_settingsAccessor()) is { Length: > 0 };

    public Task<ProviderHealthReport> CheckHealthAsync(CancellationToken ct = default) =>
        ProbeHealthAsync(ct);

    /// <summary>Default health probe: verifies the base link answers, reporting latency honestly.</summary>
    protected virtual async Task<ProviderHealthReport> ProbeHealthAsync(CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();

        try
        {
            var html = await FetchHtmlAsync(BaseLink, ct).ConfigureAwait(false);
            sw.Stop();

            var healthy = !string.IsNullOrEmpty(html);
            return new ProviderHealthReport(
                ProviderId,
                ProviderName,
                IsEnabled(),
                healthy,
                healthy ? "healthy" : "unreachable",
                healthy ? $"Base link responded ({html!.Length} chars)." : "Base link returned no content.",
                sw.ElapsedMilliseconds,
                DateTimeOffset.UtcNow);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            sw.Stop();
            return new ProviderHealthReport(
                ProviderId,
                ProviderName,
                IsEnabled(),
                false,
                "error",
                ex.Message,
                sw.ElapsedMilliseconds,
                DateTimeOffset.UtcNow);
        }
    }

    public abstract Task<IReadOnlyList<SourceResult>> SearchAsync(SourceSearchRequest request, CancellationToken ct = default);

    public abstract Task<PlaybackResolution?> ResolveAsync(SourceResult source, CancellationToken ct = default);

    // ---- Shared infrastructure for subclasses ----

    protected Func<FanFilmSettings> Settings => _settingsAccessor;

    protected ILogger Logger => _logger;

    /// <summary>Shared HttpClient for all scrapers (safe: TLS, gzip/brotli, pooled).</summary>
    protected abstract HttpClient HttpClient { get; }

    /// <summary>Builds a request URL from a path relative to <see cref="BaseLink"/>.</summary>
    protected string BuildUrl(string relativeOrAbsolute)
    {
        if (Uri.TryCreate(relativeOrAbsolute, UriKind.Absolute, out var absolute))
        {
            return absolute.ToString();
        }

        return new Uri(new Uri(BaseLink.TrimEnd('/') + "/"), relativeOrAbsolute.TrimStart('/')).ToString();
    }

    /// <summary>Fetches HTML honouring the configured provider timeout and the scraper's own domains.</summary>
    protected async Task<string?> FetchHtmlAsync(string url, CancellationToken ct)
    {
        var timeout = TimeSpan.FromSeconds(Math.Clamp(Settings().ProviderTimeoutSeconds, 1, 120));
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(timeout);

        try
        {
            return await HttpRetryHelper.GetStringSafeWithRedirectsAsync(
                HttpClient,
                url,
                Domains,
                maxBytes: HttpRetryHelper.DefaultMaxResponseBytes,
                cancellationToken: cts.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            _logger.LogWarning("Scraper {ProviderId} timed out fetching {Url}.", ProviderId, UrlSecurityValidator.RedactUrlQueryTokens(url));
            return null;
        }
        catch (InvalidOperationException ex)
        {
            // SSRF / size guard — a scraper must not throw at the aggregator.
            _logger.LogWarning(ex, "Scraper {ProviderId} blocked fetching {Url}.", ProviderId, UrlSecurityValidator.RedactUrlQueryTokens(url));
            return null;
        }
    }

    /// <summary>Parses fetched HTML with the tolerant <see cref="DomParser"/>.</summary>
    protected static HtmlAgilityPack.HtmlDocument ParseHtml(string? html) => DomParser.Parse(html);

    /// <summary>Builds a <see cref="SourceResult"/> with quality parsed from a legacy label.</summary>
    protected SourceResult CreateSource(
        string url,
        string title,
        string? qualityLabel = null,
        string language = "pl",
        string streamType = "direct",
        bool isDirectPlayable = true)
    {
        var parsed = SourceQualityParser.Parse(qualityLabel ?? title);

        return new SourceResult
        {
            ProviderId = ProviderId,
            ProviderName = ProviderName,
            Title = DomParser.DecodeText(title),
            Url = url,
            StreamType = streamType,
            Quality = parsed.Quality,
            QualityLabel = string.IsNullOrWhiteSpace(qualityLabel) ? parsed.QualityLabel : qualityLabel!,
            Language = language,
            AudioLabel = parsed.AudioTag,
            Container = parsed.Container,
            Codec = parsed.Codec,
            IsDirectPlayable = isDirectPlayable
        };
    }

    /// <summary>Wraps a scraper call so one bad page never breaks aggregation.</summary>
    protected async Task<IReadOnlyList<SourceResult>> GuardAsync(
        Func<Task<IReadOnlyList<SourceResult>>> operation,
        string context,
        CancellationToken ct)
    {
        try
        {
            return await operation().ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Scraper {ProviderId} failed during {Context}.", ProviderId, context);
            return [];
        }
    }
}