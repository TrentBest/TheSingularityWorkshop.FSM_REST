using TheSingularityWorkshop.FSM_REST;
using Xunit;

namespace TheSingularityWorkshop.FSM_REST.Tests;

public sealed class RestRequestBodyContractTests
{
    private static RestOperationDescriptor Operation(
        RestRequestBodyDescriptor? body) =>
        new("POST", "/items", "createItem", null, null,
            Array.Empty<RestParameterDescriptor>(), body);

    [Fact]
    public void RequestFactoryRejectsMissingRequiredBody()
    {
        var operation = Operation(new RestRequestBodyDescriptor(
            true, ["application/json"], "object", null));

        var exception = Assert.Throws<ArgumentException>(() =>
            RestRequestFactory.Create(operation, new Uri("https://example.test/api")));

        Assert.Equal("body", exception.ParamName);
    }

    [Fact]
    public void RequestFactoryAcceptsEmptyStringAsAnExplicitBody()
    {
        var operation = Operation(new RestRequestBodyDescriptor(
            true, ["application/json"], "object", null));

        var request = RestRequestFactory.Create(
            operation, new Uri("https://example.test/api"), body: string.Empty);

        Assert.Equal(string.Empty, request.Body);
        Assert.Null(request.ContentType);
    }

    [Fact]
    public void RequestFactoryUsesTransportJsonDefaultWhenCheckingDeclaredMediaTypes()
    {
        var operation = Operation(new RestRequestBodyDescriptor(
            true, ["application/json"], "object", null));

        var request = RestRequestFactory.Create(
            operation, new Uri("https://example.test/api"), body: "{}");

        Assert.Equal("{}", request.Body);
        Assert.Null(request.ContentType);
    }

    [Fact]
    public void RequestFactoryAcceptsDeclaredMediaTypeIgnoringCaseAndParameters()
    {
        var operation = Operation(new RestRequestBodyDescriptor(
            true, ["application/json"], "object", null));

        var request = RestRequestFactory.Create(
            operation,
            new Uri("https://example.test/api"),
            body: "{}",
            contentType: "Application/Json; charset=utf-8");

        Assert.Equal("Application/Json; charset=utf-8", request.ContentType);
    }

    [Theory]
    [InlineData("application/*", "application/problem+json")]
    [InlineData("*/*", "text/plain")]
    public void RequestFactorySupportsDeclaredMediaTypeWildcards(
        string accepted,
        string actual)
    {
        var operation = Operation(new RestRequestBodyDescriptor(
            true, [accepted], "object", null));

        var request = RestRequestFactory.Create(
            operation,
            new Uri("https://example.test/api"),
            body: "payload",
            contentType: actual);

        Assert.Equal(actual, request.ContentType);
    }

    [Fact]
    public void RequestFactoryRejectsUndeclaredRequestMediaType()
    {
        var operation = Operation(new RestRequestBodyDescriptor(
            true, ["application/json"], "object", null));

        var exception = Assert.Throws<ArgumentException>(() =>
            RestRequestFactory.Create(
                operation,
                new Uri("https://example.test/api"),
                body: "payload",
                contentType: "text/plain"));

        Assert.Equal("contentType", exception.ParamName);
    }

    [Fact]
    public void RequestFactoryRejectsMalformedRequestMediaType()
    {
        var operation = Operation(new RestRequestBodyDescriptor(
            false, ["application/json"], "object", null));

        Assert.Throws<ArgumentException>(() =>
            RestRequestFactory.Create(
                operation,
                new Uri("https://example.test/api"),
                body: "payload",
                contentType: "not a media type"));
    }

    [Fact]
    public void RequestFactoryRejectsContentTypeWithoutBody()
    {
        var operation = Operation(new RestRequestBodyDescriptor(
            false, ["application/json"], "object", null));

        Assert.Throws<ArgumentException>(() =>
            RestRequestFactory.Create(
                operation,
                new Uri("https://example.test/api"),
                contentType: "application/json"));
    }

    [Fact]
    public void RequestFactoryLeavesUndescribedBodyCompatible()
    {
        var request = RestRequestFactory.Create(
            Operation(null),
            new Uri("https://example.test/api"),
            body: "opaque",
            contentType: "application/octet-stream");

        Assert.Equal("opaque", request.Body);
        Assert.Equal("application/octet-stream", request.ContentType);
    }
}
