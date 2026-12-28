using System.Globalization;
using System.Text.Json;
using FanFilm.Configuration;
using FanFilm.Core.Models;
using FanFilm.Core.Services;
using Microsoft.Extensions.Logging;

namespace FanFilm.Providers.Scrapers;

/// <summary>
/// Port of the shared "Polish REST API" scraper template used verbatim by
/// <c>pl/nopremium.py</c>, <c>pl/rapideo.py</c> and <c>pl/twojlimit.py</c>
/// (683 LOC each, differing only by domain, setting keys and cache key).
/// </summary>
/// <remarks>
/// The three Python modules are identical apart from <c>self.domains</c>, the
/// <c>/api/rest/*</c> URLs, the <c>control.setting("&lt;host&gt;.username")</c> keys
/// and the <c>cache.cache_get("&lt;host&gt;_authtoken")</c> key. Porting them as three
/// near-identical classes would triple the surface without adding behaviour, so this
/// single engine takes the host as configuration and the concrete providers below
/// only declare their identity — the honest translation of a shared template.
/// </remarks>
public abstract class PolishRestApiScraperBase : ScraperProviderBase
{
    protected const string LoginPath = "/api/rest/login";
    protected const string SearchPath = "/api/rest/search";
    protected const string FilesCheckPath = "/api/rest/files/check";
    protected const string FilesGetPath = "/api/rest/files/get";

    private string? _authToken;

    protected PolishRestApiScraperBase(
        Func<FanFilmSettings> settingsAccessor,
        HttpClient http,
        ILogger logger)
        : base(settingsAccessor, logger)
    {
        HttpClient = http;
    }

    /// <summary>Host used to build the <c>/api/rest/*</c> endpoints, e.g. <c>nopremium.pl</c>.</summary>
    public abstract string ApiHost { get; }

    /// <summary>Username/password setting keys, mirroring <c>&lt;host&gt;.username/.password</c>.</summary>
    public abstract (string UsernameSettingKey, string PasswordSettingKey) CredentialKeys { get; }

    protected override HttpClient HttpClient { get; }

    /// <summary>Builds a <c>https://&lt;ApiHost&gt;&lt;path&gt;</c> endpoint URL.</summary>
    protected new string BuildUrl(string path) => $"https://{ApiHost}{path}";

    /// <summary>Port of <c>login()</c>: reuses a cached authtoken, otherwise posts credentials.</summary>
    protected async Task<string?> EnsureAuthTokenAsync(CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(_authToken))
        {
            return _authToken;
        }

        var settings = Settings();
        var username = settings.LegacyScraperCredentials.TryGetValue(CredentialKeys.UsernameSettingKey, out var u) ? u : null;
        var password = settings.LegacyScraperCredentials.TryGetValue(CredentialKeys.PasswordSettingKey, out var p) ? p : null;

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            // The Python scraper degrades gracefully without credentials: the REST API
            // still answers the public search endpoint.
            return null;
        }

        var body = await PostFormAsync(BuildUrl(LoginPath), new Dictionary<string, string>
        {
            ["login"] = username,
            ["password"] = password
        }, ct).ConfigureAwait(false);

        if (string.IsNullOrWhiteSpace(body))
        {
            return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("authtoken", out var token) && token.ValueKind == JsonValueKind.String)
            {
                _authToken = token.GetString();
                return _authToken;
            }

            if (doc.RootElement.TryGetProperty("message", out var message) && message.ValueKind == JsonValueKind.String)
            {
                Logger.LogWarning("Scraper {ProviderId} login failed: {Message}", ProviderId, message.GetString());
            }
        }
        catch (JsonException ex)
        {
            Logger.LogWarning(ex, "Scraper {ProviderId} returned a non-JSON login response.", ProviderId);
        }

        return null;
    }

    protected async Task<string?> PostFormAsync(string url, IReadOnlyDictionary<string, string> form, CancellationToken ct)
    {
        var timeout = TimeSpan.FromSeconds(Math.Clamp(Settings().ProviderTimeoutSeconds, 1, 120));
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(timeout);

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new FormUrlEncodedContent(form)
            };

            using var response = await HttpClient.SendAsync(request, cts.Token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            return await HttpRetryHelper.ReadLimitedStringAsync(response, HttpRetryHelper.DefaultMaxResponseBytes, cts.Token)
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return null;
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Scraper {ProviderId} POST to {Url} failed.", ProviderId, url);
            return null;
        }
    }

    /// <summary>Port of <c>sources()</c>: maps REST file rows onto <see cref="SourceResult"/>.</summary>
    protected IReadOnlyList<SourceResult> MapRowsToSources(string? jsonBody, string language)
    {
        if (string.IsNullOrWhiteSpace(jsonBody))
        {
            return [];
        }

        var results = new List<SourceResult>();

        try
        {
            using var doc = JsonDocument.Parse(jsonBody);
            JsonElement files;

            if (doc.RootElement.ValueKind == JsonValueKind.Array)
            {
                files = doc.RootElement;
            }
            else if (doc.RootElement.TryGetProperty("files", out var filesElement))
            {
                files = filesElement;
            }
            else
            {
                return [];
            }

            if (files.ValueKind != JsonValueKind.Array)
            {
                return [];
            }

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var row in files.EnumerateArray())
            {
                var url = GetString(row, "url");
                var hosting = GetString(row, "hosting") ?? ProviderName;
                var fileName = GetString(row, "filename_long") ?? GetString(row, "filename");
                var size = GetString(row, "filesize");
                var translationLanguage = GetString(row, "translation", "language") ?? language;

                if (string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(fileName))
                {
                    continue;
                }

                // Python de-duplicates on (filesize, hosting) unless the row is "on account".
                var onAccount = row.TryGetProperty("on_account", out var oa) && oa.ValueKind == JsonValueKind.True;
                if (!onAccount && !seen.Add($"{size}|{hosting}"))
                {
                    continue;
                }

                var source = CreateSource(url, fileName, qualityLabel: null, language: translationLanguage);
                source.ProviderName = hosting;
                source.IsDirectPlayable = true;
                source.FileSizeBytes = ParseHumanSize(size);
                source.Container = System.IO.Path.GetExtension(fileName)?.TrimStart('.').ToLowerInvariant();

                results.Add(source);
            }
        }
        catch (JsonException ex)
        {
            Logger.LogWarning(ex, "Scraper {ProviderId} returned unparseable JSON.", ProviderId);
        }

        return results;
    }

    /// <summary>Port of <c>recalculate()</c> — human-readable byte size ("1.5 GB").</summary>
    public static string RecalculateSize(long bytes)
    {
        if (bytes <= 0)
        {
            return "0 B";
        }

        string[] units = ["B", "KB", "MB", "GB", "TB", "PB", "EB", "ZB", "YB"];
        var exponent = (int)Math.Floor(Math.Log(bytes, 1024));
        exponent = Math.Clamp(exponent, 0, units.Length - 1);
        var scaled = bytes / Math.Pow(1024, exponent);

        return string.Format(CultureInfo.InvariantCulture, "{0:0.##} {1}", scaled, units[exponent]);
    }

    private static long? ParseHumanSize(string? size)
    {
        if (string.IsNullOrWhiteSpace(size))
        {
            return null;
        }

        var digits = new string(size.TakeWhile(c => char.IsDigit(c) || c is '.' or ',').ToArray());
        if (long.TryParse(digits.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var value))
        {
            return value;
        }

        return null;
    }

    private static string? GetString(JsonElement element, string property, string? subProperty = null)
    {
        if (!element.TryGetProperty(property, out var value))
        {
            return null;
        }

        if (subProperty is not null && value.ValueKind == JsonValueKind.Object && value.TryGetProperty(subProperty, out var nested))
        {
            return nested.ValueKind == JsonValueKind.String ? nested.GetString() : null;
        }

        return value.ValueKind == JsonValueKind.String ? value.GetString() : null;
    }
}