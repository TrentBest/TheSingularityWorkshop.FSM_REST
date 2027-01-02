using TheSingularityWorkshop.FSM_REST;
using Xunit;

namespace TheSingularityWorkshop.FSM_REST.Tests;

public sealed class RestEndpointRecipeTests
{
    [Fact]
    public void CompilesRecipeAndUsesSharedFactoryForSafeParameterBinding()
    {
        var recipe = new RestEndpointRecipe("Public item lookup", new Uri("https://data.example.test/v1/"), "items/{itemId}", "GET", "get-item",
            new[] { new RestParameterDescriptor("itemId", "path", true, "string", null, null), new RestParameterDescriptor("format", "query", false, "string", null, null) });
        var request = recipe.CreateRequest(new Dictionary<string, string?> { ["itemId"] = "a/b", ["format"] = "json compact" });
        Assert.Equal("GET", request.Method);
        Assert.Equal("https://data.example.test/v1/items/a%2Fb?format=json%20compact", request.Uri.AbsoluteUri);
        Assert.False(recipe.RequiresExplicitExecutionApproval);
        Assert.Equal("get-item", recipe.Compile().OperationId);
    }

    [Fact]
    public void MutatingRecipeRequiresApprovalAndOnlyBuildsRequest()
    {
        var recipe = new RestEndpointRecipe("Create record", new Uri("https://data.example.test/api/"), "records", "POST", "create-record",
            requestBody: new RestRequestBodyDescriptor(true, new[] { "application/json" }, "object", null));
        Assert.True(recipe.RequiresExplicitExecutionApproval);
        var request = recipe.CreateRequest(body: "{}");
        Assert.Equal("POST", request.Method);
        Assert.Equal("{}", request.Body);
    }

    [Theory]
    [InlineData("file:///etc/passwd", "items")]
    [InlineData("https://user:secret@example.test/", "items")]
    [InlineData("https://example.test/api/?key=x", "items")]
    [InlineData("https://example.test/api/", "../admin")]
    [InlineData("https://example.test/api/", "https://other.test/items")]
    [InlineData("https://example.test/api/", "items?debug=true")]
    public void RejectsUnsafeBaseUrisAndRoutes(string baseUri, string path) =>
        Assert.Throws<ArgumentException>(() => new RestEndpointRecipe("Invalid", new Uri(baseUri), path, "GET", "invalid"));
}
