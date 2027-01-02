namespace TheSingularityWorkshop.FSM_REST;

/// <summary>A portable user-authored request description for one endpoint.</summary>
/// <remarks>Stores request shape only, never runtime values, credentials, cookies, or authorization headers.</remarks>
public sealed record RestEndpointRecipe
{
    public RestEndpointRecipe(string name, Uri baseUri, string path, string method, string operationId,
        IReadOnlyList<RestParameterDescriptor>? parameters = null, RestRequestBodyDescriptor? requestBody = null,
        string? summary = null, string? description = null)
    {
        Name = Required(name, nameof(name));
        ArgumentNullException.ThrowIfNull(baseUri);
        if (!baseUri.IsAbsoluteUri || (baseUri.Scheme != Uri.UriSchemeHttp && baseUri.Scheme != Uri.UriSchemeHttps) ||
            !string.IsNullOrEmpty(baseUri.UserInfo) || !string.IsNullOrEmpty(baseUri.Query) || !string.IsNullOrEmpty(baseUri.Fragment))
            throw new ArgumentException("Base URI must be absolute HTTP(S) without credentials, query, or fragment.", nameof(baseUri));
        BaseUri = baseUri;
        Path = Required(path, nameof(path));
        if (Path.StartsWith('/') || Path.Contains('?') || Path.Contains('#') || Path.Contains('\\') ||
            Uri.TryCreate(Path, UriKind.Absolute, out _) ||
            Path.Split('/').Any(segment => Uri.UnescapeDataString(segment) is "." or ".."))
            throw new ArgumentException("Path must be a relative route without query, fragment, absolute URI, or dot segments.", nameof(path));
        Method = Required(method, nameof(method)).ToUpperInvariant();
        OperationId = Required(operationId, nameof(operationId));
        Parameters = Array.AsReadOnly((parameters ?? Array.Empty<RestParameterDescriptor>()).ToArray());
        if (Parameters.Any(parameter => parameter is null))
            throw new ArgumentException("Parameters cannot contain null entries.", nameof(parameters));
        RequestBody = requestBody;
        Summary = summary;
        Description = description;
    }

    public string Name { get; }
    public Uri BaseUri { get; }
    public string Path { get; }
    public string Method { get; }
    public string OperationId { get; }
    public IReadOnlyList<RestParameterDescriptor> Parameters { get; }
    public RestRequestBodyDescriptor? RequestBody { get; }
    public string? Summary { get; }
    public string? Description { get; }
    public bool RequiresExplicitExecutionApproval => Method is not ("GET" or "HEAD" or "OPTIONS");

    public RestOperationDescriptor Compile() =>
        new(Method, Path, OperationId, Summary ?? Name, Description, Parameters, RequestBody);

    /// <summary>Builds a request via the shared factory; it does not send the request.</summary>
    public RestRequest CreateRequest(IReadOnlyDictionary<string, string?>? parameters = null,
        IReadOnlyDictionary<string, string>? headers = null, string? body = null, string? contentType = null) =>
        RestRequestFactory.Create(Compile(), BaseUri, parameters, headers, body, contentType);

    private static string Required(string value, string parameterName) =>
        string.IsNullOrWhiteSpace(value) ? throw new ArgumentException("Value cannot be null or whitespace.", parameterName) : value;
}
