namespace TheSingularityWorkshop.FSM_REST;

/// <summary>
/// A conservative, editable recipe proposal derived from one endpoint inspection.
/// </summary>
/// <remarks>
/// The draft carries only the observed origin, path, and read-only method. Query values,
/// fragments, headers, body previews, and credentials are never promoted into a recipe.
/// Query parameter names are informational only; callers must explicitly define parameters.
/// </remarks>
public sealed record RestEndpointRecipeDraft
{
    private RestEndpointRecipeDraft(Uri baseUri, string path, string method, string resourceKind,
        int? statusCode, IReadOnlyList<string> observedQueryParameterNames)
    {
        BaseUri = baseUri;
        Path = path;
        Method = method;
        ResourceKind = resourceKind;
        StatusCode = statusCode;
        ObservedQueryParameterNames = Array.AsReadOnly(observedQueryParameterNames.ToArray());
    }

    /// <summary>Gets the origin-only base URI.</summary>
    public Uri BaseUri { get; }
    /// <summary>Gets the observed escaped route, without query or fragment.</summary>
    public string Path { get; }
    /// <summary>Gets the observed read-only HTTP method.</summary>
    public string Method { get; }
    /// <summary>Gets the media classification hint; it is not a schema assertion.</summary>
    public string ResourceKind { get; }
    /// <summary>Gets the observed HTTP status, when available.</summary>
    public int? StatusCode { get; }
    /// <summary>Gets query parameter names for user review only; no values are retained or bound.</summary>
    public IReadOnlyList<string> ObservedQueryParameterNames { get; }

    /// <summary>Creates a draft from one completed GET or HEAD inspection.</summary>
    public static RestEndpointRecipeDraft FromInspection(RestEndpointInspectionResult inspection)
    {
        ArgumentNullException.ThrowIfNull(inspection);
        var method = inspection.Method.ToUpperInvariant();
        if (method is not ("GET" or "HEAD"))
            throw new ArgumentException("Only GET or HEAD observations can seed a read-only recipe draft.", nameof(inspection));

        var uri = inspection.RequestedUri;
        if (!uri.IsAbsoluteUri || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) ||
            !string.IsNullOrEmpty(uri.UserInfo))
            throw new ArgumentException("Inspection URI must be an absolute HTTP(S) URI without credentials.", nameof(inspection));

        var origin = new UriBuilder(uri.Scheme, uri.Host, uri.IsDefaultPort ? -1 : uri.Port, "/").Uri;
        var path = uri.GetComponents(UriComponents.Path, UriFormat.UriEscaped);
        var queryNames = uri.Query.TrimStart('?')
            .Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(pair => pair.Split('=', 2)[0])
            .Select(name => Uri.UnescapeDataString(name.Replace('+', ' ')))
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        return new RestEndpointRecipeDraft(origin, path, method,
            inspection.ResourceKind, inspection.StatusCode, queryNames);
    }

    /// <summary>
    /// Converts the proposal to a reusable recipe after the caller supplies its identity.
    /// Query parameters must be deliberately added by the caller after reviewing the source.
    /// </summary>
    public RestEndpointRecipe CreateRecipe(string name, string operationId, string? summary = null,
        string? description = null,
        IReadOnlyList<RestParameterDescriptor>? parameters = null,
        RestRequestBodyDescriptor? requestBody = null)
    {
        if (string.IsNullOrEmpty(Path))
            throw new InvalidOperationException(
                "The inspected URL is the origin root. Define an explicit route before creating a recipe; no route is invented.");
        return new RestEndpointRecipe(name, BaseUri, Path, Method, operationId, parameters, requestBody,
            summary ?? $"Observed {ResourceKind} endpoint", description);
    }
}
