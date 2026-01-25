namespace Rocket.OPML;

/// <summary>
/// Extension methods for resolving OPML includes.
/// </summary>
public static class IncludeResolver
{
    /// <summary>
    /// Resolves an include outline by fetching and parsing the referenced OPML document.
    /// </summary>
    /// <param name="outline">The include outline to resolve.</param>
    /// <param name="options">Parser options (must include HttpClientFactory for HTTP URLs).</param>
    /// <param name="baseUrl">Base URL for resolving relative URLs.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The resolved OPML document.</returns>
    /// <exception cref="InvalidOperationException">Thrown if the outline is not an include type or has no URL.</exception>
    /// <exception cref="HttpRequestException">Thrown if the HTTP request fails.</exception>
    public static async Task<OpmlDocument> ResolveIncludeAsync(
        this Outline outline,
        OpmlParserOptions options,
        Uri? baseUrl = null,
        CancellationToken cancellationToken = default)
    {
        if (!string.Equals(outline.Type, "include", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Outline is not an include type");
        }

        if (outline.Url is null)
        {
            throw new InvalidOperationException("Include outline has no URL");
        }

        var resolvedUri = outline.Url.Resolve(baseUrl) ?? outline.Url.Parsed;
        if (resolvedUri is null)
        {
            throw new InvalidOperationException($"Cannot resolve URL: {outline.Url.Original}");
        }

        Stream stream;

        if (resolvedUri.IsFile)
        {
            // File URL - validate path and open file
            var filePath = resolvedUri.LocalPath;
            ValidateFilePath(filePath);
            stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);
        }
        else if (resolvedUri.Scheme == Uri.UriSchemeHttp || resolvedUri.Scheme == Uri.UriSchemeHttps)
        {
            // HTTP(S) URL - use HttpClient
            if (options.HttpClientFactory is null)
            {
                throw new InvalidOperationException("HttpClientFactory is required for HTTP includes");
            }

            ValidateHttpUrl(resolvedUri);

            var client = options.HttpClientFactory.CreateClient("OPML");
            var response = await client.GetAsync(resolvedUri, cancellationToken);
            response.EnsureSuccessStatusCode();
            stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        }
        else
        {
            throw new InvalidOperationException($"Unsupported URL scheme: {resolvedUri.Scheme}");
        }

        try
        {
            var result = await OpmlDocument.ParseAsync(stream, options, cancellationToken);
            if (!result.IsSuccess)
            {
                var firstError = result.Errors.FirstOrDefault();
                throw new InvalidOperationException($"Failed to parse included document: {firstError?.Message ?? "Unknown error"}");
            }
            return result.Document!;
        }
        finally
        {
            await stream.DisposeAsync();
        }
    }

    private static void ValidateFilePath(string path)
    {
        // Prevent path traversal attacks
        var fullPath = Path.GetFullPath(path);
        if (fullPath.Contains("..", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Path traversal detected in file URL");
        }
    }

    private static void ValidateHttpUrl(Uri uri)
    {
        // Basic SSRF protection - block private/internal IPs
        if (uri.HostNameType == UriHostNameType.IPv4 || uri.HostNameType == UriHostNameType.IPv6)
        {
            if (System.Net.IPAddress.TryParse(uri.Host, out var ip))
            {
                if (IsPrivateOrReservedIp(ip))
                {
                    throw new InvalidOperationException("Cannot fetch from private or reserved IP addresses");
                }
            }
        }

        // Block common internal hostnames
        var host = uri.Host.ToLowerInvariant();
        if (host == "localhost" || host.EndsWith(".local", StringComparison.Ordinal) || host.EndsWith(".internal", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Cannot fetch from internal hostnames");
        }
    }

    private static bool IsPrivateOrReservedIp(System.Net.IPAddress ip)
    {
        var bytes = ip.GetAddressBytes();

        // IPv4 private ranges
        if (bytes.Length == 4)
        {
            // 10.0.0.0/8
            if (bytes[0] == 10) return true;

            // 172.16.0.0/12
            if (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31) return true;

            // 192.168.0.0/16
            if (bytes[0] == 192 && bytes[1] == 168) return true;

            // 127.0.0.0/8 (loopback)
            if (bytes[0] == 127) return true;

            // 169.254.0.0/16 (link-local)
            if (bytes[0] == 169 && bytes[1] == 254) return true;

            // 0.0.0.0/8
            if (bytes[0] == 0) return true;
        }

        return false;
    }
}
