using TheSingularityWorkshop.FSM_REST.OpenApi;
using Xunit;

namespace TheSingularityWorkshop.FSM_REST.Tests;

public sealed class RestApiProviderCatalogTests
{
    [Fact]
    public void LoadsProvidersInStableDisplayNameOrderAndLooksUpIdsCaseInsensitively()
    {
        const string json = """
        [
          { "id": "zeta", "name": "Zulu API", "kind": "Descriptors", "baseUri": "https://zulu.example/" },
          { "id": "alpha", "name": "Alpha API", "kind": "OpenApiJson", "openApiDefinitionUri": "https://alpha.example/openapi.json" }
        ]
        """;

        var catalog = RestApiProviderCatalog.Load(json);

        Assert.Equal(new[] { "Alpha API", "Zulu API" }, catalog.Providers.Select(provider => provider.Name));
        Assert.True(catalog.TryGet("ALPHA", out var alpha));
        Assert.Equal("alpha", alpha!.Id);
        Assert.False(catalog.TryGet("missing", out _));
    }

    [Fact]
    public void FindsProvidersByTextCategoryAndAllRequestedTags()
    {
        const string json = """
        [
          {
            "id": "usgs-tnm", "name": "USGS The National Map",
            "description": "Elevation and lidar product catalogue.",
            "category": "geospatial", "tags": ["elevation", "lidar"],
            "kind": "Descriptors", "baseUri": "https://tnm.example/"
          },
          {
            "id": "petstore-v3", "name": "Swagger Petstore",
            "description": "OpenAPI reference API.",
            "category": "developer-tools", "tags": ["openapi", "reference"],
            "kind": "OpenApiJson", "openApiDefinitionUri": "https://petstore.example/openapi.json"
          }
        ]
        """;

        var catalog = RestApiProviderCatalog.Load(json);

        Assert.Equal("usgs-tnm", Assert.Single(catalog.Find(searchText: "LIDAR")).Id);
        Assert.Equal("usgs-tnm", Assert.Single(catalog.Find(category: "GEOSPATIAL")).Id);
        Assert.Equal("usgs-tnm", Assert.Single(catalog.Find(tags: ["elevation", "LIDAR"])).Id);
        Assert.Empty(catalog.Find(category: "geospatial", tags: ["openapi"]));
        Assert.Equal(2, catalog.Find().Count);
    }

    [Fact]
    public void CatalogueExposesTagsAsAnImmutableSnapshot()
    {
        const string json = """
        [{ "id": "usgs", "name": "USGS", "kind": "Descriptors", "tags": ["elevation"] }]
        """;
        var catalog = RestApiProviderCatalog.Load(json);
        var tags = catalog.Providers.Single().Tags;

        Assert.Equal(new[] { "elevation" }, tags);
        var mutableView = Assert.IsAssignableFrom<IList<string>>(tags);
        Assert.Throws<NotSupportedException>(() => mutableView[0] = "changed");
        Assert.Equal("elevation", catalog.Providers.Single().Tags[0]);
    }


    [Fact]
    public void LoadsProviderVerificationAndAuthenticationMetadataAndFiltersByStatus()
    {
        const string json = """
        [
          {
            "id": "verified-public", "name": "Verified Public API",
            "kind": "Descriptors", "status": "Verified",
            "authentication": { "kind": "None", "notes": "Read-only public endpoint." }
          },
          {
            "id": "experimental-keyed", "name": "Experimental API",
            "kind": "Descriptors", "status": "Experimental",
            "authentication": { "kind": "ApiKey", "notes": "Host must supply a key." }
          },
          { "id": "legacy", "name": "Legacy API", "kind": "Descriptors" }
        ]
        """;

        var catalog = RestApiProviderCatalog.Load(json);

        var verified = Assert.Single(catalog.Find(status: RestApiProviderStatus.Verified));
        Assert.Equal(RestApiProviderAuthenticationKind.None, verified.Authentication.Kind);
        Assert.Equal("Read-only public endpoint.", verified.Authentication.Notes);

        var experimental = Assert.Single(catalog.Find(status: RestApiProviderStatus.Experimental));
        Assert.Equal(RestApiProviderAuthenticationKind.ApiKey, experimental.Authentication.Kind);

        var legacy = catalog.Providers.Single(provider => provider.Id == "legacy");
        Assert.Equal(RestApiProviderStatus.Unverified, legacy.Status);
        Assert.Equal(RestApiProviderAuthenticationKind.Unknown, legacy.Authentication.Kind);
    }

    [Theory]
    [InlineData("""[{ "id": "bad id", "name": "Bad", "kind": "Descriptors" }]""")]
    [InlineData("""[{ "id": "bad", "name": "Bad", "kind": "Descriptors", "baseUri": "file:///tmp" }]""")]
    [InlineData("""[{ "id": "bad", "name": "Bad", "kind": "OpenApiJson" }]""")]
    [InlineData("""[{ "id": "bad", "name": "Bad", "kind": "Unknown" }]""")]
    [InlineData("""[{ "id": "bad", "name": "Bad", "kind": "Descriptors", "tags": [""] }]""")]
    [InlineData("""[{ "id": "bad", "name": "Bad", "kind": "Descriptors", "category": " " }]""")]
    [InlineData("""[{ "id": "bad", "name": "Bad", "kind": "Descriptors", "status": "Trusted" }]""")]
    [InlineData("""[{ "id": "bad", "name": "Bad", "kind": "Descriptors", "authentication": { "kind": "Password" } }]""")]
    [InlineData("""[{ "id": "bad", "name": "Bad", "kind": "Descriptors", "authentication": null }]""")]]
    public void RejectsInvalidProviderDefinitions(string json)
    {
        Assert.ThrowsAny<Exception>(() => RestApiProviderCatalog.Load(json));
    }

    [Fact]
    public void RejectsDuplicateIdsWithoutCaseSensitivity()
    {
        const string json = """
        [
          { "id": "same", "name": "First", "kind": "Descriptors" },
          { "id": "SAME", "name": "Second", "kind": "Descriptors" }
        ]
        """;

        Assert.Throws<ArgumentException>(() => RestApiProviderCatalog.Load(json));
    }

    [Fact]
    public void RejectsCredentialsEmbeddedInProviderUris()
    {
        const string json = """
        [{ "id": "unsafe", "name": "Unsafe", "kind": "OpenApiJson", "openApiDefinitionUri": "https://user:secret@example.test/openapi.json" }]
        """;

        Assert.Throws<ArgumentException>(() => RestApiProviderCatalog.Load(json));
    }
}
