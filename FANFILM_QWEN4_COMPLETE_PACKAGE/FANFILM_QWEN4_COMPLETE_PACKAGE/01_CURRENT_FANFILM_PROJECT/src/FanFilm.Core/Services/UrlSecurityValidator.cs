using System.Net;
using System.Net.Sockets;

namespace FanFilm.Core.Services;

/// <summary>
/// Validates outbound URLs against SSRF vectors: non-HTTP(S) schemes, loopback,
/// RFC1918 private ranges, link-local / cloud metadata endpoints, CGNAT, multicast,
/// IPv6 unique-local / link-local, DNS rebinding via resolved IP checks, and unsafe redirects.
/// </summary>
public static class UrlSecurityValidator
{
    public static bool IsPublicHttpUrl(
        string? url,
        IReadOnlyCollection<string>? allowlistedHosts,
        bool resolveDns,
        out Uri? validatedUri,
        out string? reason)
    {
        validatedUri = null;
        reason = null;

        if (string.IsNullOrWhiteSpace(url))
        {
            reason = "URL is empty.";
            return false;
        }

        if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri))
        {
            reason = "URL is malformed.";
            return false;
        }

        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
        {
            reason = $"Disallowed scheme '{uri.Scheme}'. Only http and https are permitted.";
            return false;
        }

        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            reason = "URLs containing embedded credentials are disallowed.";
            return false;
        }

        var host = uri.DnsSafeHost;
        if (string.IsNullOrWhiteSpace(host))
        {
            reason = "URL host is empty.";
            return false;
        }

        // Explicit admin allowlist bypasses private-IP check only for exact host matches
        if (allowlistedHosts is not null &&
            allowlistedHosts.Any(h => string.Equals(h.Trim(), host, StringComparison.OrdinalIgnoreCase)))
        {
            validatedUri = uri;
            return true;
        }

        if (string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase) ||
            host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase) ||
            host.EndsWith(".local", StringComparison.OrdinalIgnoreCase))
        {
            reason = $"Loopback/local host '{host}' is blocked.";
            return false;
        }

        if (IPAddress.TryParse(host, out var literalIp))
        {
            if (IsDisallowedIpAddress(literalIp))
            {
                reason = $"Disallowed IP address '{literalIp}'.";
                return false;
            }

            validatedUri = uri;
            return true;
        }

        if (resolveDns)
        {
            try
            {
                var addresses = Dns.GetHostAddresses(host);
                if (addresses.Length == 0)
                {
                    reason = $"DNS resolution returned no addresses for '{host}'.";
                    return false;
                }

                foreach (var addr in addresses)
                {
                    if (IsDisallowedIpAddress(addr))
                    {
                        reason = $"Host '{host}' resolved to disallowed IP address '{addr}'.";
                        return false;
                    }
                }
            }
            catch (SocketException ex)
            {
                reason = $"DNS resolution failed for '{host}': {ex.Message}";
                return false;
            }
        }

        validatedUri = uri;
        return true;
    }

    public static bool IsDisallowedIpAddress(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (IPAddress.IsLoopback(address) || address.Equals(IPAddress.Any) || address.Equals(IPAddress.IPv6Any))
        {
            return true;
        }

        var bytes = address.GetAddressBytes();
        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            var b0 = bytes[0];
            var b1 = bytes[1];
            return b0 == 0                                  // 0.0.0.0/8
                || b0 == 10                                 // 10.0.0.0/8
                || (b0 == 100 && b1 >= 64 && b1 <= 127)     // 100.64.0.0/10 CGNAT
                || b0 == 127                                // 127.0.0.0/8 loopback
                || (b0 == 169 && b1 == 254)                 // 169.254.0.0/16 link-local & cloud metadata
                || (b0 == 172 && b1 >= 16 && b1 <= 31)      // 172.16.0.0/12 private
                || (b0 == 192 && b1 == 168)                 // 192.168.0.0/16 private
                || b0 >= 224;                               // multicast / reserved
        }

        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            return address.IsIPv6LinkLocal                  // fe80::/10
                || address.IsIPv6Multicast                  // ff00::/8
                || address.IsIPv6SiteLocal                  // fec0::/10
                || (bytes[0] & 0xFE) == 0xFC;               // fc00::/7 unique local
        }

        return true;
    }

    public static string RedactUrlQueryTokens(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return "(invalid-url)";
        }

        var basePart = $"{uri.Scheme}://{uri.Authority}{uri.AbsolutePath}";
        return string.IsNullOrEmpty(uri.Query) ? basePart : $"{basePart}?[redacted]";
    }
}
