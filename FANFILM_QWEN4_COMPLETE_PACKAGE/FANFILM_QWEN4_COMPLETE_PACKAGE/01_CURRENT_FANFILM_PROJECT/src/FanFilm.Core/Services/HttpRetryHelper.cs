using System.Net;
using System.Text;

namespace FanFilm.Core.Services;

/// <summary>
/// Safe HTTP helper with TLS verification preserved, SSRF validation (including redirects),
/// response byte limits, transient retry backoff, and 429 Retry-After support.
/// </summary>
public static class HttpRetryHelper
{
    public const int DefaultMaxResponseBytes = 5 * 1024 * 1024; // 5 MiB

    public static async Task<string?> GetStringWithRetryAsync(
        HttpClient client,
        string url,
        int maxRetries = 2,
        CancellationToken cancellationToken = default)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new ArgumentException("Only HTTP/HTTPS URLs are permitted.", nameof(url));
        }

        for (var attempt = 0; attempt <= maxRetries; attempt++)
        {
            using var response = await client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
            if (response.IsSuccessStatusCode)
            {
                return await ReadLimitedStringAsync(response, DefaultMaxResponseBytes, cancellationToken).ConfigureAwait(false);
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            var isTransient = response.StatusCode == HttpStatusCode.TooManyRequests ||
                              response.StatusCode == HttpStatusCode.RequestTimeout ||
                              (int)response.StatusCode >= 500;

            if (!isTransient || attempt == maxRetries)
            {
                return null;
            }

            var delay = response.Headers.RetryAfter?.Delta
                ?? TimeSpan.FromMilliseconds(250 * Math.Pow(2, attempt));

            if (delay > TimeSpan.FromSeconds(5))
            {
                delay = TimeSpan.FromSeconds(5);
            }

            await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
        }

        return null;
    }

    /// <summary>
    /// Fetches a URL with SSRF validation on the initial target and every redirect hop,
    /// plus a hard response byte limit.
    /// </summary>
    public static async Task<string?> GetStringSafeWithRedirectsAsync(
        HttpClient client,
        string url,
        IReadOnlyCollection<string>? allowlistedHosts = null,
        int maxBytes = DefaultMaxResponseBytes,
        int maxRedirects = 4,
        CancellationToken cancellationToken = default)
    {
        var currentUrl = url;
        for (var hop = 0; hop <= maxRedirects; hop++)
        {
            if (!UrlSecurityValidator.IsPublicHttpUrl(currentUrl, allowlistedHosts, resolveDns: true, out var uri, out var reason))
            {
                throw new InvalidOperationException($"Blocked unsafe URL ({UrlSecurityValidator.RedactUrlQueryTokens(currentUrl)}): {reason}");
            }

            using var req = new HttpRequestMessage(HttpMethod.Get, uri);
            using var resp = await client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);

            if ((int)resp.StatusCode is >= 300 and < 400 && resp.Headers.Location is not null)
            {
                var next = resp.Headers.Location.IsAbsoluteUri
                    ? resp.Headers.Location.ToString()
                    : new Uri(uri!, resp.Headers.Location).ToString();
                currentUrl = next;
                continue;
            }

            if (!resp.IsSuccessStatusCode)
            {
                return null;
            }

            return await ReadLimitedStringAsync(resp, maxBytes, cancellationToken).ConfigureAwait(false);
        }

        throw new InvalidOperationException("Too many redirects while fetching feed.");
    }

    public static async Task<string> ReadLimitedStringAsync(HttpResponseMessage response, int maxBytes, CancellationToken ct)
    {
        if (response.Content.Headers.ContentLength.HasValue && response.Content.Headers.ContentLength.Value > maxBytes)
        {
            throw new InvalidOperationException($"Response exceeds maximum allowed size of {maxBytes} bytes.");
        }

        await using var stream = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
        using var ms = new MemoryStream();
        var buffer = new byte[16 * 1024];
        var total = 0;
        int read;
        while ((read = await stream.ReadAsync(buffer, ct).ConfigureAwait(false)) > 0)
        {
            total += read;
            if (total > maxBytes)
            {
                throw new InvalidOperationException($"Response exceeds maximum allowed size of {maxBytes} bytes.");
            }

            ms.Write(buffer, 0, read);
        }

        return Encoding.UTF8.GetString(ms.ToArray());
    }

    public static HttpClient CreateSafeHttpClient(TimeSpan? timeout = null, bool allowAutoRedirect = true)
    {
        var handler = new SocketsHttpHandler
        {
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate | DecompressionMethods.Brotli,
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            AllowAutoRedirect = allowAutoRedirect
        };

        var client = new HttpClient(handler)
        {
            Timeout = timeout ?? TimeSpan.FromSeconds(15)
        };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("FanFilmForJellyfin/2.0 (+https://github.com/jellyfin/jellyfin)");
        return client;
    }
}
