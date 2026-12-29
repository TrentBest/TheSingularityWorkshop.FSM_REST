using TheSingularityWorkshop.FSM_REST;
using TheSingularityWorkshop.FSM_REST.GUI;
using Xunit;

namespace TheSingularityWorkshop.FSM_REST.Tests;

public sealed class RestGuiOperationMappingFactoryTests
{
    [Fact]
    public void GeneratesInputsFromEveryDeclaredParameter()
    {
        var operation = new RestOperationDescriptor(
            "GET", "/assets/{id}", "getAsset", "Get asset", null,
            [
                new RestParameterDescriptor("id", "path", true, "integer", null, "Asset identifier"),
                new RestParameterDescriptor("includeArchived", "query", false, "boolean", null, null),
                new RestParameterDescriptor("from", "query", false, "string", "date-time", "Start date")
            ],
            null);

        var mapping = RestGuiOperationMappingFactory.Create(operation, "views.asset");

        Assert.Equal("getAsset", mapping.OperationId);
        Assert.Equal("Get asset", mapping.Label);
        Assert.Equal("views.asset", mapping.ResultTarget);
        Assert.Collection(
            mapping.Inputs,
            input =>
            {
                Assert.Equal("id", input.ParameterName);
                Assert.Equal("Asset identifier", input.Label);
                Assert.Equal("number", input.ValueType);
                Assert.True(input.Required);
                Assert.Null(input.SourcePath);
            },
            input =>
            {
                Assert.Equal("includeArchived", input.ParameterName);
                Assert.Equal("includeArchived", input.Label);
                Assert.Equal("checkbox", input.ValueType);
                Assert.False(input.Required);
            },
            input =>
            {
                Assert.Equal("from", input.ParameterName);
                Assert.Equal("date-time", input.ValueType);
            });
    }

    [Fact]
    public void SupportsHostLabelOverridesAndEmptyParameterOperations()
    {
        var operation = new RestOperationDescriptor(
            "GET", "/health", "health", null, null, [], null);

        var mapping = RestGuiOperationMappingFactory.Create(
            operation,
            inputLabel: parameter => $"Input: {parameter.Name}");

        Assert.Equal("GET /health", mapping.Label);
        Assert.Empty(mapping.Inputs);
    }

    [Fact]
    public void GeneratesRequiredRequestBodyMapping()
    {
        var operation = new RestOperationDescriptor(
            "POST", "/assets", "createAsset", "Create asset", null, [],
            new RestRequestBodyDescriptor(true, ["application/json", "application/*"], "object", null));

        var mapping = RestGuiOperationMappingFactory.Create(operation);

        Assert.NotNull(mapping.RequestBody);
        Assert.Equal("$body", mapping.RequestBody.InputName);
        Assert.Equal("json", mapping.RequestBody.ValueType);
        Assert.Equal("application/json", mapping.RequestBody.ContentType);
        Assert.True(mapping.RequestBody.Required);
    }

    [Fact]
    public void MapsPasswordFormatToPasswordControl()
    {
        var operation = new RestOperationDescriptor(
            "GET", "/lookup", "lookup", null, null,
            [new RestParameterDescriptor("token", "query", true, "string", "password", "Access token")],
            null);

        var mapping = RestGuiOperationMappingFactory.Create(operation);

        Assert.Equal("password", mapping.Inputs.Single().ValueType);
    }
}
