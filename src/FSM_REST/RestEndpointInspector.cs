namespace TheSingularityWorkshop.FSM_REST;

/// <summary>Inspects a user-supplied HTTP endpoint using safe, read-only discovery methods.</summary>
/// <remarks>This first-stage inspector performs exactly one GET or HEAD request. It does not crawl links, follow discovered routes, infer credentials, or treat remote content as instructions. When the supplied transport implements <see cref="IRestBoundedResponseTransport"/>, response-body materialization is byte-limited before the character preview is created.</remarks>
public sealed class RestEndpointInspector
{
    private readonly IRestTransport _transport;
    private readonly IRestEndpointAccessPolicy _accessPolicy;
    private readonly int _maximumPreviewCharacters;
    private readonly long _maximumResponseBytes;

    public RestEndpointInspector(
        IRestTransport transport,
        IRestEndpointAccessPolicy accessPolicy,
        int maximumPreviewCharacters = 4096,
        long maximumResponseBytes = 65536)
    {
        _transport = transport ?? throw new ArgumentNullException(nameof(transport));
        _accessPolicy = accessPolicy ?? throw new ArgumentNullException(nameof(accessPolicy));
        if (maximumPreviewCharacters < 0)
            throw new ArgumentOutOfRangeException(nameof(maximumPreviewCharacters));
        if (maximumResponseBytes is < 1 or > int.MaxValue - 1)
            throw new ArgumentOutOfRangeException(nameof(maximumResponseBytes));
        _maximumPreviewCharacters = maximumPreviewCharacters;
        _maximumResponseBytes = maximumResponseBytes;
    }

    public async Task<RestEndpointInspectionResult> InspectAsync(
        Uri endpoint,
        string method = "GET",
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(endpoint);
        if (!endpoint.IsAbsoluteUri || (endpoint.Scheme != Uri.UriSchemeHttps && endpoint.Scheme != Uri.UriSchemeHttp))
            throw new ArgumentException("Endpoint must be an absolute HTTP or HTTPS URI.", nameof(endpoint));
        if (!string.IsNullOrEmpty(endpoint.UserInfo))
            throw new ArgumentException("Endpoint URI must not contain embedded credentials.", nameof(endpoint));

        method = (method ?? throw new ArgumentNullException(nameof(method))).ToUpperInvariant();
        if (method is not ("GET" or "HEAD"))
            throw new ArgumentException("Automatic endpoint inspection supports GET or HEAD only.", nameof(method));

        cancellationToken.ThrowIfCancellationRequested();
        if (!await _accessPolicy.IsAllowedAsync(endpoint, cancellationToken).ConfigureAwait(false))
            throw new UnauthorizedAccessException("The host access policy denied inspection of this endpoint.");

        var observedAt = DateTimeOffset.UtcNow;
        var safeEndpoint = SanitizeUriForObservation(endpoint);
        try
        {
            var request = new RestRequest(method, endpoint);
            var response = _transport is IRestBoundedResponseTransport boundedTransport
                ? await boundedTransport.SendAsync(request, _maximumResponseBytes, cancellationToken).ConfigureAwait(false)
                : await _transport.SendAsync(request, cancellationToken).ConfigureAwait(false);

            // Keep inspection observations useful without exposing cookies, authentication
            // challenges, or arbitrary server-defined headers that may contain secrets.
            var safeHeaders = SnapshotSafeHeaders(response.Headers);
            var contentType = safeHeaders.TryGetValue("Content-Type", out var type) ? type : null;
            long? contentLength = safeHeaders.TryGetValue("Content-Length", out var length)
                && long.TryParse(length, out var parsedLength) ? parsedLength : null;
            var preview = method == "HEAD" ? string.Empty : response.Body[..Math.Min(response.Body.Length, _maximumPreviewCharacters)];
            var responseBodyByteLimitApplied = response.BodyBytesRead.HasValue;
            var diagnostics = BuildDiagnostics(response.StatusCode, safeHeaders);
            if (response.BodyTruncated)
                diagnostics = diagnostics.Append("Response body exceeded the configured byte limit; the retained representation is incomplete.").ToArray();

            return new RestEndpointInspectionResult(
                safeEndpoint, method, observedAt, response.StatusCode, response.ReasonPhrase,
                safeHeaders, contentType, contentLength, preview,
                method != "HEAD" && (response.BodyTruncated || response.Body.Length > preview.Length),
                ClassifyResource(contentType), diagnostics,
                responseBodyTruncated: response.BodyTruncated,
                responseBodyByteLimitApplied: responseBodyByteLimitApplied);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or TimeoutException)
        {
            return new RestEndpointInspectionResult(
                safeEndpoint, method, observedAt, null, null,
                new Dictionary<string, string>(), null, null, string.Empty, false,
                "Unknown", [$"Transport failed: {exception.GetType().Name}."], exception.GetType().Name);
        }
    }

    private static Uri SanitizeUriForObservation(Uri endpoint)
    {
        if (string.IsNullOrEmpty(endpoint.Query))
            return endpoint;

        string[] sensitiveNames =
        [
            "access_token", "api_key", "apikey", "token", "key", "signature",
            "sig", "password", "passwd", "secret", "client_secret",
            "authorization", "auth", "code", "credential", "session"
        ];
        var safePairs = endpoint.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(pair =>
            {
                var separator = pair.IndexOf('=');
                var rawName = separator < 0 ? pair : pair[..separator];
                var name = Uri.UnescapeDataString(rawName.Replace('+', ' '));
                return sensitiveNames.Contains(name, StringComparer.OrdinalIgnoreCase)
                    ? rawName + "=" + Uri.EscapeDataString("[REDACTED]")
                    : pair;
            });
        var builder = new UriBuilder(endpoint) { Query = string.Join("&", safePairs), Fragment = string.Empty };
        return builder.Uri;
    }

    private static IReadOnlyDictionary<string, string> SnapshotSafeHeaders(
        IReadOnlyDictionary<string, string> headers)
    {
        // An explicit allowlist is safer than trying to enumerate every sensitive
        // header name a remote server or intermediary might emit.
        string[] allowed =
        [
            "Content-Type",
            "Content-Length",
            "Content-Disposition",
            "Accept-Ranges",
            "Last-Modified",
            "ETag",
            "Cache-Control",
            "Allow",
            "Retry-After"
        ];

        var snapshot = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var name in allowed)
        {
            if (headers.TryGetValue(name, out var value))
                snapshot[name] = value;
        }

        return snapshot;
    }

    private static string ClassifyResource(string? contentType)
    {
        if (string.IsNullOrWhiteSpace(contentType)) return "Unknown";
        var mediaType = contentType.Split(';', 2)[0].Trim().ToLowerInvariant();
        if (mediaType.Contains("json")) return "Json";
        if (mediaType.Contains("xml")) return "Xml";
        if (mediaType is "text/html" or "application/xhtml+xml") return "Html";
        if (mediaType is "text/csv" or "application/csv") return "Csv";
        if (mediaType.StartsWith("text/")) return "Text";
        if (mediaType == "application/pdf") return "Pdf";
        return "Binary";
    }

    private static IReadOnlyList<string> BuildDiagnostics(int statusCode, IReadOnlyDictionary<string, string> headers)
    {
        var diagnostics = new List<string>();
        switch (statusCode)
        {
            case 401: diagnostics.Add("Authentication is required; use a host-managed credential flow if access is authorized."); break;
            case 403: diagnostics.Add("The server refused this request; do not attempt to bypass its access controls."); break;
            case 404: diagnostics.Add("This resource was not found at the supplied URL; verify the URL or consult publisher documentation."); break;
            case 405:
                diagnostics.Add("The method is not allowed for this resource.");
                if (headers.TryGetValue("Allow", out var allowed)) diagnostics.Add($"Server-declared allowed methods: {allowed}.");
                break;
            case 406: diagnostics.Add("The server could not satisfy the requested representation; review supported media types."); break;
            case 415: diagnostics.Add("The server rejected the request media type; review its documented content-type requirements."); break;
            case 429:
                diagnostics.Add("The server rate-limited this request; respect the published retry guidance.");
                if (headers.TryGetValue("Retry-After", out var retry)) diagnostics.Add($"Retry-After: {retry}.");
                break;
        }

        if (statusCode >= 500) diagnostics.Add("The remote server reported a server-side failure; retry only under host rate and backoff policy.");
        if (statusCode is >= 200 and < 300) diagnostics.Add("HTTP response received; inspect the representation before defining a reusable endpoint recipe.");
        return diagnostics;
    }
}
