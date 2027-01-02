using System.Collections.ObjectModel;
using System.Text;

namespace TheSingularityWorkshop.FSM_REST;

/// <summary>Adapts <see cref="HttpClient"/> to the framework-neutral <see cref="IRestTransport"/> contract.</summary>
/// <remarks>This is an adapter, not the definition of FSM_REST. Hosts can supply their own transport implementation. Concurrent sends are supported. Disposal is thread-safe and idempotent, but callers must coordinate disposal with active sends; disposing the transport may interrupt in-flight requests.</remarks>
public sealed class HttpClientRestTransport : IRestBoundedResponseTransport, IDisposable
{
    private readonly HttpClient _client;
    private readonly bool _ownsClient;
    private int _disposed;

    /// <summary>Creates a transport using the supplied <see cref="HttpClient"/> without taking ownership of it.</summary>
    /// <param name="client">HTTP client owned and configured by the host.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="client"/> is null.</exception>
    public HttpClientRestTransport(HttpClient client) : this(client, ownsClient: false) { }

    /// <summary>Creates a transport with an explicit client ownership policy.</summary>
    /// <param name="client">The configured HTTP client.</param>
    /// <param name="ownsClient">True when disposing this transport should dispose the client; otherwise false.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="client"/> is null.</exception>
    public HttpClientRestTransport(HttpClient client, bool ownsClient)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
        _ownsClient = ownsClient;
    }

    /// <summary>Sends a request and captures the complete response body as text.</summary>
    /// <remarks>This compatibility overload materializes the full body. Use the bounded overload when response size must be limited.</remarks>
    public Task<RestResponse> SendAsync(RestRequest request, CancellationToken cancellationToken = default) =>
        SendCoreAsync(request, maximumResponseBytes: null, cancellationToken);

    /// <summary>Sends a request while retaining at most the specified number of response-body bytes.</summary>
    /// <param name="request">Request to send.</param>
    /// <param name="maximumResponseBytes">Maximum body bytes retained; must be between 1 and Int32.MaxValue - 1.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>The observed response and whether its body exceeded the limit.</returns>
    public Task<RestResponse> SendAsync(
        RestRequest request,
        long maximumResponseBytes,
        CancellationToken cancellationToken = default)
    {
        if (maximumResponseBytes is < 1 or > int.MaxValue - 1)
            throw new ArgumentOutOfRangeException(nameof(maximumResponseBytes),
                "The response byte limit must be between 1 and Int32.MaxValue - 1.");
        return SendCoreAsync(request, maximumResponseBytes, cancellationToken);
    }

    private async Task<RestResponse> SendCoreAsync(
        RestRequest request,
        long? maximumResponseBytes,
        CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();
        using var message = new HttpRequestMessage(new HttpMethod(request.Method), request.Uri);

        if (request.Body is not null)
            message.Content = new StringContent(request.Body, Encoding.UTF8, request.ContentType ?? "application/json");

        if (request.Headers is not null)
        {
            foreach (var header in request.Headers)
            {
                if (message.Headers.TryAddWithoutValidation(header.Key, header.Value))
                    continue;

                // HttpClient separates request headers from entity/content headers.
                // Do not silently drop a valid content header just because it was supplied
                // through the transport-neutral request header collection.
                if (message.Content is not null
                    && message.Content.Headers.TryAddWithoutValidation(header.Key, header.Value))
                    continue;

                throw new ArgumentException(
                    $"Request header '{header.Key}' could not be applied to the HTTP request.",
                    nameof(request));
            }
        }

        using var response = await _client.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var headerValues = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        CaptureHeaders(response.Headers, headers, headerValues);
        CaptureHeaders(response.Content.Headers, headers, headerValues);

        string body;
        bool bodyTruncated = false;
        long? bodyBytesRead = null;
        if (maximumResponseBytes is null)
        {
            body = await response.Content.ReadAsStringAsync(cancellationToken);
        }
        else
        {
            await using var bodyStream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var boundedBody = await ReadBoundedBodyAsync(bodyStream, maximumResponseBytes.Value, cancellationToken);
            body = DecodeBody(boundedBody.Bytes, response.Content.Headers.ContentType?.CharSet);
            bodyTruncated = boundedBody.Truncated;
            bodyBytesRead = boundedBody.BytesRead;
        }

        var immutableHeaderValues = new ReadOnlyDictionary<string, IReadOnlyList<string>>(
            headerValues.ToDictionary(
                pair => pair.Key,
                pair => (IReadOnlyList<string>)Array.AsReadOnly(pair.Value.ToArray()),
                StringComparer.OrdinalIgnoreCase));

        return new RestResponse((int)response.StatusCode, response.ReasonPhrase, headers, body)
        {
            HeaderValues = immutableHeaderValues,
            BodyTruncated = bodyTruncated,
            BodyBytesRead = bodyBytesRead
        };
    }

    private static async Task<(byte[] Bytes, long BytesRead, bool Truncated)> ReadBoundedBodyAsync(
        Stream stream,
        long maximumResponseBytes,
        CancellationToken cancellationToken)
    {
        // Read one extra byte to detect truncation without retaining it in the response.
        var maximumRead = maximumResponseBytes + 1;
        using var retained = new MemoryStream((int)Math.Min(maximumResponseBytes, 8192));
        var buffer = new byte[8192];
        long totalRead = 0;

        while (totalRead < maximumRead)
        {
            var requested = (int)Math.Min(buffer.Length, maximumRead - totalRead);
            var read = await stream.ReadAsync(buffer.AsMemory(0, requested), cancellationToken);
            if (read == 0)
                break;

            var retainCount = (int)Math.Min(read, Math.Max(0, maximumResponseBytes - retained.Length));
            if (retainCount > 0)
                retained.Write(buffer, 0, retainCount);
            totalRead += read;
        }

        return (retained.ToArray(), totalRead, totalRead > maximumResponseBytes);
    }

    private static string DecodeBody(byte[] bytes, string? charset)
    {
        Encoding encoding = Encoding.UTF8;
        if (!string.IsNullOrWhiteSpace(charset))
        {
            try
            {
                encoding = Encoding.GetEncoding(charset.Trim().Trim('"'));
            }
            catch (ArgumentException)
            {
                // Unknown or unsupported server charset: use a deterministic UTF-8 fallback.
            }
        }

        return encoding.GetString(bytes);
    }

    private static void CaptureHeaders(
        System.Net.Http.Headers.HttpHeaders source,
        IDictionary<string, string> flattened,
        IDictionary<string, List<string>> values)
    {
        foreach (var header in source)
        {
            var currentValues = header.Value.ToArray();
            var flattenedValue = string.Join(", ", currentValues);
            if (flattened.TryGetValue(header.Key, out var existing))
                flattened[header.Key] = string.IsNullOrEmpty(existing) ? flattenedValue : $"{existing}, {flattenedValue}";
            else
                flattened[header.Key] = flattenedValue;

            if (!values.TryGetValue(header.Key, out var collected))
            {
                collected = new List<string>();
                values.Add(header.Key, collected);
            }

            collected.AddRange(currentValues);
        }
    }

    /// <summary>Disposes this transport once, disposing the client only when this transport owns it.</summary>
    /// <remarks>Thread-safe and idempotent. Callers must coordinate disposal with active sends; disposal may interrupt in-flight requests.</remarks>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;
        if (_ownsClient)
            _client.Dispose();
    }
}
