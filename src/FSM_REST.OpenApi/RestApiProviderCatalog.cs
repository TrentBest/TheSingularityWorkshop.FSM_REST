using System.Text.Json;
using System.Text.Json.Serialization;

namespace TheSingularityWorkshop.FSM_REST.OpenApi;

/// <summary>
/// Describes one selectable REST provider without embedding credentials or runtime response data.
/// </summary>
public sealed record RestApiProviderDefinition
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public string? Description { get; init; }
    public string? Category { get; init; }
    public IReadOnlyList<string> Tags { get; init; } = Array.Empty<string>();
    [JsonConverter(typeof(JsonStringEnumConverter<RestApiProviderStatus>))]
    public RestApiProviderStatus Status { get; init; } = RestApiProviderStatus.Unverified;
    public RestApiProviderAuthentication Authentication { get; init; } = new();
    public required RestApiProviderKind Kind { get; init; }
    public Uri? OpenApiDefinitionUri { get; init; }
    public Uri? BaseUri { get; init; }
}

/// <summary>How well the provider profile and its source have been reviewed.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<RestApiProviderStatus>))]
public enum RestApiProviderStatus
{
    /// <summary>Legacy or imported profile whose verification state has not been recorded.</summary>
    Unverified,
    /// <summary>Profile and source details have been reviewed; this does not guarantee current uptime.</summary>
    Verified,
    /// <summary>Profile was contributed by the community and has not yet been independently verified.</summary>
    CommunityContributed,
    /// <summary>Exploratory profile whose source, behavior, or integration remains under evaluation.</summary>
    Experimental,
    /// <summary>Provider is known to be unavailable or retired.</summary>
    Unavailable
}

/// <summary>Non-secret description of the authentication expected by a provider.</summary>
public sealed record RestApiProviderAuthentication(
    [property: JsonConverter(typeof(JsonStringEnumConverter<RestApiProviderAuthenticationKind>))]
    RestApiProviderAuthenticationKind Kind = RestApiProviderAuthenticationKind.Unknown,
    string? Notes = null);

/// <summary>Authentication mechanisms a host may need to configure for a provider.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<RestApiProviderAuthenticationKind>))]
public enum RestApiProviderAuthenticationKind
{
    /// <summary>Authentication requirement has not been established.</summary>
    Unknown,
    /// <summary>Provider operation is publicly accessible without credentials.</summary>
    None,
    /// <summary>Provider requires an API key held by the host.</summary>
    ApiKey,
    /// <summary>Provider requires an OAuth 2.0 flow owned by the host.</summary>
    OAuth2,
    /// <summary>Provider uses a host-specific authentication adapter.</summary>
    HostManaged
}

/// <summary>The source used to obtain a provider's operation descriptors.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<RestApiProviderKind>))]
public enum RestApiProviderKind
{
    /// <summary>Load operations from an OpenAPI 3 JSON document.</summary>
    OpenApiJson,
    /// <summary>Operations are supplied by a host-owned adapter or descriptor bundle.</summary>
    Descriptors
}

/// <summary>
/// Validated, data-driven catalogue of REST providers that can be presented by a GUI or CLI picker.
/// </summary>
/// <remarks>
/// The catalogue is discovery metadata only. It never stores credentials, performs network requests,
/// chooses an authentication mechanism, or grants permission to contact a destination. Hosts must
/// apply their own destination/egress and authentication policies before connecting.
/// </remarks>
public sealed class RestApiProviderCatalog
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    private readonly IReadOnlyDictionary<string, RestApiProviderDefinition> _providers;

    private RestApiProviderCatalog(IEnumerable<RestApiProviderDefinition> providers)
    {
        var indexed = new Dictionary<string, RestApiProviderDefinition>(StringComparer.OrdinalIgnoreCase);
        foreach (var candidate in providers)
        {
            Validate(candidate);
            var provider = candidate with { Tags = Array.AsReadOnly(candidate.Tags.ToArray()) };
            if (!indexed.TryAdd(provider.Id, provider))
                throw new ArgumentException($"Provider id '{provider.Id}' is duplicated.", nameof(providers));
        }

        _providers = new System.Collections.ObjectModel.ReadOnlyDictionary<string, RestApiProviderDefinition>(indexed);
        Providers = Array.AsReadOnly(indexed.Values.OrderBy(value => value.Name, StringComparer.OrdinalIgnoreCase).ToArray());
    }

    /// <summary>Providers in stable, display-name order.</summary>
    public IReadOnlyList<RestApiProviderDefinition> Providers { get; }

    /// <summary>Loads and validates a catalogue from JSON.</summary>
    public static RestApiProviderCatalog Load(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        var entries = JsonSerializer.Deserialize<List<RestApiProviderDefinition>>(json, SerializerOptions)
            ?? throw new ArgumentException("The provider catalogue must be a JSON array.", nameof(json));
        return new RestApiProviderCatalog(entries);
    }

    /// <summary>Finds a provider by its stable, case-insensitive identifier.</summary>
    public bool TryGet(string id, out RestApiProviderDefinition? provider)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        return _providers.TryGetValue(id, out provider);
    }

    /// <summary>
    /// Filters providers by free text, exact category, and required tags.
    /// Text matches ID, name, or description; every requested tag must be present.
    /// Results retain the catalogue's stable display-name ordering.
    /// </summary>
    public IReadOnlyList<RestApiProviderDefinition> Find(
        string? searchText = null,
        string? category = null,
        IEnumerable<string>? tags = null,
        RestApiProviderStatus? status = null)
    {
        var requestedTags = tags?.Select(tag =>
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(tag);
            return tag.Trim();
        }).Distinct(StringComparer.OrdinalIgnoreCase).ToArray() ?? [];

        var normalizedSearch = searchText?.Trim();
        var normalizedCategory = category?.Trim();

        return Array.AsReadOnly(Providers.Where(provider =>
            (string.IsNullOrEmpty(normalizedSearch) ||
             Contains(provider.Id, normalizedSearch) ||
             Contains(provider.Name, normalizedSearch) ||
             Contains(provider.Description, normalizedSearch)) &&
            (string.IsNullOrEmpty(normalizedCategory) ||
             string.Equals(provider.Category, normalizedCategory, StringComparison.OrdinalIgnoreCase)) &&
            (status is null || provider.Status == status.Value) &&
            requestedTags.All(tag => provider.Tags.Contains(tag, StringComparer.OrdinalIgnoreCase)))
            .ToArray());
    }

    private static bool Contains(string? value, string searchText) =>
        value?.Contains(searchText, StringComparison.OrdinalIgnoreCase) == true;

    private static void Validate(RestApiProviderDefinition provider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        if (string.IsNullOrWhiteSpace(provider.Id) ||
            provider.Id.Length > 128 ||
            provider.Id.Any(character => !(char.IsAsciiLetterOrDigit(character) || character is '-' or '_' or '.')))
            throw new ArgumentException("Provider ids must be 1-128 ASCII letters, digits, dots, underscores, or hyphens.");
        if (string.IsNullOrWhiteSpace(provider.Name))
            throw new ArgumentException($"Provider '{provider.Id}' must have a display name.");
        if (provider.Category is not null && string.IsNullOrWhiteSpace(provider.Category))
            throw new ArgumentException($"Provider '{provider.Id}' category cannot be blank when supplied.");
        if (provider.Tags is null || provider.Tags.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException($"Provider '{provider.Id}' tags must be non-null, nonblank strings.");
        if (!Enum.IsDefined(provider.Status))
            throw new ArgumentOutOfRangeException(nameof(provider), provider.Status, "Unsupported provider status.");
        if (provider.Authentication is null)
            throw new ArgumentException($"Provider '{provider.Id}' authentication metadata cannot be null.");
        if (!Enum.IsDefined(provider.Authentication.Kind))
            throw new ArgumentOutOfRangeException(nameof(provider), provider.Authentication.Kind, "Unsupported authentication kind.");
        if (provider.Authentication.Notes is not null && string.IsNullOrWhiteSpace(provider.Authentication.Notes))
            throw new ArgumentException($"Provider '{provider.Id}' authentication notes cannot be blank when supplied.");

        switch (provider.Kind)
        {
            case RestApiProviderKind.OpenApiJson:
                RequireHttpUri(provider.OpenApiDefinitionUri, $"Provider '{provider.Id}' OpenAPI definition");
                break;
            case RestApiProviderKind.Descriptors:
                if (provider.BaseUri is not null)
                    RequireHttpUri(provider.BaseUri, $"Provider '{provider.Id}' base");
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(provider), provider.Kind, "Unsupported provider kind.");
        }

        if (provider.BaseUri is not null)
            RequireHttpUri(provider.BaseUri, $"Provider '{provider.Id}' base");
    }

    private static void RequireHttpUri(Uri? uri, string label)
    {
        if (uri is null || !uri.IsAbsoluteUri ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) ||
            !string.IsNullOrEmpty(uri.UserInfo))
            throw new ArgumentException($"{label} must be an absolute HTTP or HTTPS URI without embedded user information.");
    }
}
