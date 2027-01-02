using TheSingularityWorkshop.FSM_REST;
using Xunit;

namespace TheSingularityWorkshop.FSM_REST.Tests;

public sealed class RestEndpointRecipeDraftTests
{
    [Fact]
    public void DraftUsesObservedOriginAndRouteButDoesNotPersistQueryValues()
    {
        var inspection = new RestEndpointInspectionResult(
            new Uri("https://data.example.test/v2/items?category=roads&api_key=%5BREDACTED%5D#section"),
            "GET", DateTimeOffset.UtcNow, 200, "OK",
            new Dictionary<string, string> { ["Content-Type"] = "application/json" },
            "application/json", 42, "{\"items\":[]}", false, "Json", Array.Empty<string>());

        var draft = RestEndpointRecipeDraft.FromInspection(inspection);
        var recipe = draft.CreateRecipe("Road items", "get-road-items");

        Assert.Equal(new Uri("https://data.example.test/"), draft.BaseUri);
        Assert.Equal("v2/items", draft.Path);
        Assert.Equal("GET", recipe.Method);
        Assert.Equal("v2/items", recipe.Path);
        Assert.Equal(new[] { "category", "api_key" }, draft.ObservedQueryParameterNames);
        Assert.Empty(recipe.Parameters);
        Assert.DoesNotContain("roads", recipe.BaseUri.ToString());
        Assert.DoesNotContain("REDACTED", recipe.Path);
    }

    [Fact]
    public void DraftNeverPromotesObservedQueryValuesToRuntimeParameters()
    {
        var inspection = new RestEndpointInspectionResult(
            new Uri("https://data.example.test/items?token=%5BREDACTED%5D&limit=100"),
            "GET", DateTimeOffset.UtcNow, 200, "OK",
            new Dictionary<string, string>(), null, null, "", false, "Unknown", Array.Empty<string>());

        var draft = RestEndpointRecipeDraft.FromInspection(inspection);
        var recipe = draft.CreateRecipe("Items", "get-items");

        Assert.Equal(new[] { "token", "limit" }, draft.ObservedQueryParameterNames);
        Assert.Empty(recipe.Parameters);
    }

    [Fact]
    public void DraftDoesNotInventRouteForOriginRoot()
    {
        var inspection = new RestEndpointInspectionResult(
            new Uri("https://data.example.test/?format=json"),
            "GET", DateTimeOffset.UtcNow, 200, "OK",
            new Dictionary<string, string>(), null, null, "", false, "Json", Array.Empty<string>());

        var draft = RestEndpointRecipeDraft.FromInspection(inspection);
        Assert.Throws<InvalidOperationException>(() => draft.CreateRecipe("Root", "root"));
    }

    [Fact]
    public void DraftRejectsMutatingObservation()
    {
        var inspection = new RestEndpointInspectionResult(
            new Uri("https://data.example.test/items"),
            "POST", DateTimeOffset.UtcNow, 201, "Created",
            new Dictionary<string, string>(), null, null, "", false, "Json", Array.Empty<string>());

        Assert.Throws<ArgumentException>(() => RestEndpointRecipeDraft.FromInspection(inspection));
    }
    [Fact]
    public void DraftAcceptsOnlyExplicitlyAuthoredParameterDescriptors()
    {
        var inspection = new RestEndpointInspectionResult(
            new Uri("https://data.example.test/items?category=roads&limit=25"),
            "get", DateTimeOffset.UtcNow, 200, "OK",
            new Dictionary<string, string>(), null, null, "", false, "Json", Array.Empty<string>());
        var parameters = new[]
        {
            new RestParameterDescriptor("category", "query", true, "string", null, "Dataset category"),
            new RestParameterDescriptor("limit", "query", false, "integer", null, "Maximum results")
        };

        var draft = RestEndpointRecipeDraft.FromInspection(inspection);
        var recipe = draft.CreateRecipe("Items", "get-items", parameters: parameters);

        Assert.Equal("GET", recipe.Method);
        Assert.Equal(parameters, recipe.Parameters);
        Assert.Equal(2, recipe.Compile().Parameters.Count);
        Assert.DoesNotContain("roads", recipe.Path);
        Assert.DoesNotContain("25", recipe.Path);
    }

}
