using System.Text.RegularExpressions;
using HtmlAgilityPack;

namespace FanFilm.Core.Services;

/// <summary>
/// Safe, reusable HTML extraction helpers for legacy FanFilm scrapers.
/// Replaces the Python <c>ptw.libraries.dom_parser</c> / <c>client.parseDOM</c>
/// helpers with a dependency-injected, culture-invariant .NET implementation.
/// </summary>
/// <remarks>
/// Matching is intentionally tolerant: legacy FanFilm pages were authored for
/// Kodi-era browsers and frequently contain unclosed tags, duplicated attributes
/// and mixed encoding, which HtmlAgilityPack normalizes on parse.
/// </remarks>
public static partial class DomParser
{
    /// <summary>Parses HTML into an <see cref="HtmlDocument"/> with legacy-tolerant options.</summary>
    public static HtmlDocument Parse(string? html)
    {
        var doc = new HtmlDocument
        {
            OptionAutoCloseOnEnd = true,
            OptionFixNestedTags = true,
            OptionDefaultStreamEncoding = System.Text.Encoding.UTF8,
            OptionOutputOriginalCase = false,
            OptionOutputAsXml = false
        };

        if (!string.IsNullOrWhiteSpace(html))
        {
            using var reader = new StringReader(html);
            doc.Load(reader);
        }

        return doc;
    }

    /// <summary>Selects nodes by tag name, optionally filtered by attribute presence/value.</summary>
    public static IReadOnlyList<HtmlNode> SelectNodes(
        HtmlDocument document,
        string tagName,
        string? attributeRequired = null,
        string? attributeEquals = null)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentException.ThrowIfNullOrWhiteSpace(tagName);

        var nodes = document.DocumentNode.SelectNodes($"//{tagName}");
        if (nodes is null)
        {
            return [];
        }

        IEnumerable<HtmlNode> result = nodes;

        if (!string.IsNullOrWhiteSpace(attributeRequired))
        {
            result = result.Where(n => n.Attributes[attributeRequired] is not null);
        }

        if (!string.IsNullOrWhiteSpace(attributeEquals))
        {
            result = result.Where(n =>
                string.Equals(n.GetAttributeValue(attributeRequired!, string.Empty), attributeEquals, StringComparison.OrdinalIgnoreCase));
        }

        return result.ToList();
    }

    /// <summary>Selects descendant nodes of <paramref name="root"/> by tag name.</summary>
    public static IReadOnlyList<HtmlNode> SelectNodes(HtmlNode root, string tagName)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentException.ThrowIfNullOrWhiteSpace(tagName);

        var nodes = root.SelectNodes($".//{tagName}");
        return nodes?.ToList() ?? [];
    }

    /// <summary>Selects nodes by an XPath expression (e.g. <c>//div[@class="x"]</c>).</summary>
    public static IReadOnlyList<HtmlNode> SelectXPath(HtmlDocument document, string xpath)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentException.ThrowIfNullOrWhiteSpace(xpath);

        return document.DocumentNode.SelectNodes(xpath)?.ToList() ?? [];
    }

    /// <summary>Extracts attribute values (default <c>href</c>) from the selected nodes.</summary>
    public static IReadOnlyList<string> SelectAttributeValues(
        IEnumerable<HtmlNode> nodes,
        string attributeName = "href")
    {
        ArgumentNullException.ThrowIfNull(nodes);

        var values = new List<string>();
        foreach (var node in nodes)
        {
            var value = node.GetAttributeValue(attributeName, null);
            if (!string.IsNullOrWhiteSpace(value))
            {
                values.Add(value.Trim());
            }
        }

        return values;
    }

    /// <summary>Extracts inner text (HTML-decoded, whitespace-collapsed) from nodes.</summary>
    public static IReadOnlyList<string> SelectInnerText(IEnumerable<HtmlNode> nodes)
    {
        ArgumentNullException.ThrowIfNull(nodes);

        var values = new List<string>();
        foreach (var node in nodes)
        {
            var text = DecodeText(node.InnerText);
            if (!string.IsNullOrWhiteSpace(text))
            {
                values.Add(text);
            }
        }

        return values;
    }

    /// <summary>Decodes HTML entities and collapses repeated whitespace.</summary>
    public static string DecodeText(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return string.Empty;
        }

        var decoded = input;
        try
        {
            decoded = HtmlEntity.DeEntitize(input);
        }
        catch (ArgumentOutOfRangeException)
        {
            decoded = input;
        }

        // &nbsp; (U+00A0) and other exotic spaces must collapse like ordinary whitespace,
        // otherwise legacy FanFilm titles keep non-breaking spaces after entity decoding.
        decoded = decoded.Replace('\u00A0', ' ').Replace('\u2007', ' ').Replace('\u202F', ' ');

        return WhitespaceRegex().Replace(decoded, " ").Trim();
    }

    /// <summary>Resolves a possibly relative <paramref name="href"/> against <paramref name="baseUrl"/>.</summary>
    public static string ResolveUrl(string? baseUrl, string? href)
    {
        if (string.IsNullOrWhiteSpace(href))
        {
            return string.Empty;
        }

        href = href.Trim();

        // Uri.TryCreate(..., UriKind.Absolute) also succeeds for a bare path by
        // synthesising a file:// URI, so the scheme must be checked explicitly.
        if (Uri.TryCreate(href, UriKind.Absolute, out var absolute) &&
            (absolute.Scheme == Uri.UriSchemeHttp || absolute.Scheme == Uri.UriSchemeHttps))
        {
            return absolute.ToString();
        }

        if (!string.IsNullOrWhiteSpace(baseUrl) &&
            Uri.TryCreate(baseUrl, UriKind.Absolute, out var baseUri) &&
            (baseUri.Scheme == Uri.UriSchemeHttp || baseUri.Scheme == Uri.UriSchemeHttps))
        {
            return Uri.TryCreate(baseUri, href, out var combined) ? combined.ToString() : string.Empty;
        }

        return href;
    }

    /// <summary>Host of an absolute URL, lowercased, without <c>www.</c> prefix.</summary>
    public static string? GetHost(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri))
        {
            return null;
        }

        var host = uri.DnsSafeHost.ToLowerInvariant();
        return host.StartsWith("www.", StringComparison.Ordinal) ? host[4..] : host;
    }

    /// <summary>True when <paramref name="url"/> host matches one of <paramref name="domains"/> (suffix-aware).</summary>
    public static bool HostMatchesAny(string? url, IEnumerable<string>? domains)
    {
        if (domains is null)
        {
            return false;
        }

        var host = GetHost(url);
        if (host is null)
        {
            return false;
        }

        foreach (var domain in domains)
        {
            if (string.IsNullOrWhiteSpace(domain))
            {
                continue;
            }

            var expected = domain.Trim().ToLowerInvariant();
            expected = expected.StartsWith("www.", StringComparison.Ordinal) ? expected[4..] : expected;

            if (string.Equals(host, expected, StringComparison.Ordinal) ||
                host.EndsWith("." + expected, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>First regex group match, or <c>null</c>. Used by resolvers that scrape JS payloads.</summary>
    public static string? FirstMatch(string? input, string pattern)
    {
        if (string.IsNullOrWhiteSpace(input) || string.IsNullOrWhiteSpace(pattern))
        {
            return null;
        }

        try
        {
            var match = Regex.Match(input, pattern, RegexOptions.None, TimeSpan.FromSeconds(2));
            return match.Success && match.Groups.Count > 1 ? match.Groups[1].Value : null;
        }
        catch (RegexMatchTimeoutException)
        {
            return null;
        }
    }

    [GeneratedRegex(@"[ \t\r\n]+", RegexOptions.Compiled)]
    private static partial Regex WhitespaceRegex();
}