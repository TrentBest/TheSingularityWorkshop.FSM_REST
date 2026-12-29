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

    [Theory]
    [InlineData("""[{ "id": "bad id", "name": "Bad", "kind": "Descriptors" }]""")]
    [InlineData("""[{ "id": "bad", "name": "Bad", "kind": "Descriptors", "baseUri": "file:///tmp" }]""")]
    [InlineData("""[{ "id": "bad", "name": "Bad", "kind": "OpenApiJson" }]""")]
    [InlineData("""[{ "id": "bad", "name": "Bad", "kind": "Unknown" }]""")]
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
