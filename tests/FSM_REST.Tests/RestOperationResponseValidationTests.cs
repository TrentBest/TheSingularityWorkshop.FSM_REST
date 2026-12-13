using TheSingularityWorkshop.FSM_REST;
using Xunit;

namespace TheSingularityWorkshop.FSM_REST.Tests;

public sealed class RestOperationResponseValidationTests
{
    [Fact]
    public void OperationRejectsDuplicateResponseStatusKeys()
    {
        var responses = new[]
        {
            Response("200"),
            Response("200")
        };

        var exception = Assert.Throws<ArgumentException>(() => Operation(responses));

        Assert.Equal("Responses", exception.ParamName);
        Assert.Contains("200", exception.Message);
    }

    [Theory]
    [InlineData("default", "DEFAULT")]
    [InlineData("2XX", "2xx")]
    public void OperationRejectsCaseVariantDuplicateResponseKeys(string first, string second)
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            Operation([Response(first), Response(second)]));

        Assert.Equal("Responses", exception.ParamName);
    }

    [Fact]
    public void OperationWithExpressionRevalidatesReplacementResponses()
    {
        var operation = Operation([Response("200")]);

        var exception = Assert.Throws<ArgumentException>(() =>
            operation with { Responses = [Response("404"), Response("404")] });

        Assert.Equal("Responses", exception.ParamName);
    }

    [Fact]
    public void OperationPreservesDistinctResponseStatusKeys()
    {
        var responses = new[]
        {
            Response("200"),
            Response("201"),
            Response("2XX"),
            Response("default")
        };

        var operation = Operation(responses);

        Assert.Equal(new[] { "200", "201", "2XX", "default" },
            operation.ResponseDescriptors.Select(response => response.StatusCode));
    }

    private static RestOperationDescriptor Operation(
        IReadOnlyList<RestResponseDescriptor> responses) =>
        new("GET", "/items", "getItems", null, null,
            Array.Empty<RestParameterDescriptor>(), null, responses);

    private static RestResponseDescriptor Response(string statusCode) =>
        new(statusCode, null, Array.Empty<string>(), null, null);
}
