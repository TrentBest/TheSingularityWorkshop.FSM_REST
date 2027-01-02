using System.Collections.ObjectModel;

namespace TheSingularityWorkshop.FSM_REST;

/// <summary>Immutable observations and diagnostics from inspecting one explicitly supplied endpoint.</summary>
public sealed record RestEndpointInspectionResult
{
    public RestEndpointInspectionResult(
        Uri requestedUri,
        string method,
        DateTimeOffset observedAtUtc,
        int? statusCode,
        string? reasonPhrase,
        IReadOnlyDictionary<string, string> headers,
        string? contentType,
        long? contentLength,
        string bodyPreview,
        bool bodyPreviewTruncated,
        string resourceKind,
        IReadOnlyList<string> diagnostics,
        string? transportFailureType = null,
        bool responseBodyTruncated = false,
        bool responseBodyByteLimitApplied = false)
    {
        RequestedUri = requestedUri ?? throw new ArgumentNullException(nameof(requestedUri));
        Method = method ?? throw new ArgumentNullException(nameof(method));
        ObservedAtUtc = observedAtUtc;
        StatusCode = statusCode;
        ReasonPhrase = reasonPhrase;
        Headers = new ReadOnlyDictionary<string, string>(
            new Dictionary<string, string>(headers ?? throw new ArgumentNullException(nameof(headers)), StringComparer.OrdinalIgnoreCase));
        ContentType = contentType;
        ContentLength = contentLength;
        BodyPreview = bodyPreview ?? throw new ArgumentNullException(nameof(bodyPreview));
        BodyPreviewTruncated = bodyPreviewTruncated;
        ResourceKind = resourceKind ?? throw new ArgumentNullException(nameof(resourceKind));
        Diagnostics = Array.AsReadOnly((diagnostics ?? throw new ArgumentNullException(nameof(diagnostics))).ToArray());
        TransportFailureType = transportFailureType;
        ResponseBodyTruncated = responseBodyTruncated;
        ResponseBodyByteLimitApplied = responseBodyByteLimitApplied;
    }

    public Uri RequestedUri { get; }
    public string Method { get; }
    public DateTimeOffset ObservedAtUtc { get; }
    public int? StatusCode { get; }
    public string? ReasonPhrase { get; }
    public IReadOnlyDictionary<string, string> Headers { get; }
    public string? ContentType { get; }
    public long? ContentLength { get; }
    public string BodyPreview { get; }
    public bool BodyPreviewTruncated { get; }
    public string ResourceKind { get; }
    public IReadOnlyList<string> Diagnostics { get; }
    public string? TransportFailureType { get; }

    /// <summary>Gets whether the transport stopped reading because the configured response byte limit was exceeded.</summary>
    public bool ResponseBodyTruncated { get; }

    /// <summary>Gets whether the transport confirmed that it enforced a response-body byte limit.</summary>
    public bool ResponseBodyByteLimitApplied { get; }

    public bool HasHttpResponse => StatusCode.HasValue;
    public bool IsSuccessStatusCode => StatusCode is >= 200 and < 300;
}
