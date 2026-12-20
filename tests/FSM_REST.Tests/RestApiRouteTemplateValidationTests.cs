using TheSingularityWorkshop.FSM_REST;
using Xunit;

namespace TheSingularityWorkshop.FSM_REST.Tests;

public sealed class RestApiRouteTemplateValidationTests
{
    [Theory]
    [InlineData("/users/{id}", "/users/{userId}")]
    [InlineData("/users/{id}/orders/{orderId}", "/users/{user}/orders/{order}")]
    [InlineData("/files/{name}.json", "/files/{fileName}.json")]
    public void ApiRejectsEquivalentRouteTemplatesWithDifferentParameterNames(
        string firstPath,
        string secondPath)
    {
        var exception = Assert.Throws<ArgumentException>(() => Api(
            Operation("GET", firstPath, "first"),
            Operation("GET", secondPath, "second")));

        Assert.Equal("Operations", exception.ParamName);
        Assert.Contains("equivalent route template", exception.Message);
    }

    [Theory]
    [InlineData("/users/{}")]
    [InlineData("/users/{id")]
    [InlineData("/users/id}")]
    [InlineData("/users/{{id}}")]
    public void ApiRejectsMalformedRouteParameterTemplates(string path)
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            Api(Operation("GET", path, "getUser")));

        Assert.Equal("Operations", exception.ParamName);
        Assert.Contains("malformed route parameter template", exception.Message);
    }

    [Fact]
    public void ApiAllowsDifferentMethodsForSameRouteTemplate()
    {
        var api = Api(
            Operation("GET", "/users/{id}", "getUser"),
            Operation("POST", "/users/{userId}", "createUser"));

        Assert.Equal(2, api.OperationCount);
    }

    [Fact]
    public void ApiAllowsDifferentLiteralRouteSegments()
    {
        var api = Api(
            Operation("GET", "/users/{id}", "getUser"),
            Operation("GET", "/accounts/{accountId}", "getAccount"));

        Assert.Equal(2, api.OperationCount);
    }

    [Fact]
    public void ApiWithExpressionRevalidatesEquivalentRouteTemplates()
    {
        var api = Api(Operation("GET", "/users/{id}", "getUser"));

        var exception = Assert.Throws<ArgumentException>(() => api with
        {
            Operations =
            [
                Operation("GET", "/users/{id}", "getUser"),
                Operation("GET", "/users/{name}", "getUserByName")
            ]
        });

        Assert.Equal("Operations", exception.ParamName);
    }

    private static RestApiDescriptor Api(params RestOperationDescriptor[] operations) =>
        new("Test API", "1", operations);

    private static RestOperationDescriptor Operation(string method, string path, string id) =>
        new(method, path, id, null, null, Array.Empty<RestParameterDescriptor>(), null);
}
