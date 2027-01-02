using System.Net;
using TheSingularityWorkshop.FSM_REST;
using Xunit;

namespace TheSingularityWorkshop.FSM_REST.Tests;

public sealed class RestEndpointInspectorTests
{
    [Fact]
    public async Task InspectCapturesJsonResponseAndBoundsPreview()
    {
        var transport = new DelegateTransport((request, _) =>
        {
            Assert.Equal("GET", request.Method);
            return Task.FromResult(Response(200, "application/json; charset=utf-8", """{"value":"abcdef"}"""));
        });
        var inspector = new RestEndpointInspector(transport, new AllowAllPolicy(), maximumPreviewCharacters: 8);

        var result = await inspector.InspectAsync(new Uri("https://data.example.test/items"));

        Assert.Equal(200, result.StatusCode);
        Assert.Equal("Json", result.ResourceKind);
        Assert.Equal("{\"value\"", result.BodyPreview);
        Assert.True(result.BodyPreviewTruncated);
        Assert.True(result.IsSuccessStatusCode);
    }

    [Theory]
    [InlineData(401, "Authentication is required")]
    [InlineData(403, "do not attempt to bypass")]
    [InlineData(404, "not found")]
    [InlineData(406, "supported media types")]
    [InlineData(415, "content-type")]
    [InlineData(429, "rate-limited")]
    [InlineData(503, "server-side failure")]
    public async Task InspectTurnsHttpStatusIntoSafeDiagnostic(int status, string expected)
    {
        var headers = status == 429
            ? new Dictionary<string, string> { ["Content-Type"] = "text/plain", ["Retry-After"] = "30" }
            : new Dictionary<string, string> { ["Content-Type"] = "text/plain" };
        var inspector = new RestEndpointInspector(
            new DelegateTransport((_, _) => Task.FromResult(new RestResponse(status, "Observed", headers, "diagnostic body"))),
            new AllowAllPolicy());

        var result = await inspector.InspectAsync(new Uri("https://data.example.test/resource"));

        Assert.Equal(status, result.StatusCode);
        Assert.Contains(result.Diagnostics, item => item.Contains(expected, StringComparison.OrdinalIgnoreCase));
        if (status == 429)
            Assert.Contains(result.Diagnostics, item => item.Contains("30"));
    }

    [Fact]
    public async Task InspectionRedactsSensitiveQueryValuesFromObservedUri()
    {
        Uri? sentUri = null;
        var inspector = new RestEndpointInspector(
            new DelegateTransport((request, _) =>
            {
                sentUri = request.Uri;
                return Task.FromResult(Response(200, "application/json", "{}"));
            }),
            new AllowAllPolicy());

        var result = await inspector.InspectAsync(
            new Uri("https://data.example.test/items?category=roads&api_key=top-secret&access_token=also-secret"));

        Assert.Equal("category=roads", sentUri!.Query.TrimStart('?').Split('&')[0]);
        Assert.Contains("category=roads", result.RequestedUri.Query);
        Assert.Contains("api_key=%5BREDACTED%5D", result.RequestedUri.Query);
        Assert.Contains("access_token=%5BREDACTED%5D", result.RequestedUri.Query);
        Assert.DoesNotContain("top-secret", result.RequestedUri.ToString());
        Assert.DoesNotContain("also-secret", result.RequestedUri.ToString());
        Assert.Empty(result.RequestedUri.Fragment);
    }

    [Fact]
    public async Task InspectionExposesOnlyAllowlistedResponseHeaders()
    {
        var headers = new Dictionary<string, string>
        {
            ["Content-Type"] = "application/json",
            ["Content-Length"] = "2",
            ["Set-Cookie"] = "session=secret",
            ["WWW-Authenticate"] = "Bearer realm=private",
            ["X-Internal-Token"] = "do-not-disclose",
            ["Retry-After"] = "15"
        };
        var inspector = new RestEndpointInspector(
            new DelegateTransport((_, _) => Task.FromResult(
                new RestResponse(429, "Too Many Requests", headers, "{}"))),
            new AllowAllPolicy());

        var result = await inspector.InspectAsync(new Uri("https://data.example.test/resource"));

        Assert.Equal("application/json", result.Headers["Content-Type"]);
        Assert.Equal("15", result.Headers["Retry-After"]);
        Assert.False(result.Headers.ContainsKey("Set-Cookie"));
        Assert.False(result.Headers.ContainsKey("WWW-Authenticate"));
        Assert.False(result.Headers.ContainsKey("X-Internal-Token"));
    }

    [Fact]
    public async Task MethodNotAllowedIncludesServerDeclaredAllowHeader()
    {
        var inspector = new RestEndpointInspector(
            new DelegateTransport((_, _) => Task.FromResult(new RestResponse(
                405, "Method Not Allowed", new Dictionary<string, string> { ["Allow"] = "GET, HEAD" }, ""))),
            new AllowAllPolicy());

        var result = await inspector.InspectAsync(new Uri("https://data.example.test/resource"));

        Assert.Contains(result.Diagnostics, item => item.Contains("GET, HEAD"));
    }

    [Fact]
    public async Task HeadInspectionDoesNotExposeBodyPreview()
    {
        var inspector = new RestEndpointInspector(
            new DelegateTransport((request, _) =>
            {
                Assert.Equal("HEAD", request.Method);
                return Task.FromResult(Response(200, "application/pdf", "ignored"));
            }),
            new AllowAllPolicy());

        var result = await inspector.InspectAsync(new Uri("https://data.example.test/report.pdf"), "HEAD");

        Assert.Equal("Pdf", result.ResourceKind);
        Assert.Empty(result.BodyPreview);
        Assert.False(result.BodyPreviewTruncated);
    }

    [Fact]
    public async Task AccessPolicyDenialPreventsTransportCall()
    {
        var called = false;
        var inspector = new RestEndpointInspector(
            new DelegateTransport((_, _) =>
            {
                called = true;
                return Task.FromResult(Response(200, "application/json", "{}"));
            }),
            new DenyPolicy());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            inspector.InspectAsync(new Uri("https://private.example.test/")));

        Assert.False(called);
    }

    [Theory]
    [InlineData("file:///etc/passwd")]
    [InlineData("https://user:secret@example.test/data")]
    public async Task RejectsUnsupportedOrCredentialBearingUris(string value)
    {
        var inspector = new RestEndpointInspector(
            new DelegateTransport((_, _) => Task.FromResult(Response(200, "application/json", "{}"))),
            new AllowAllPolicy());

        await Assert.ThrowsAsync<ArgumentException>(() => inspector.InspectAsync(new Uri(value)));
    }

    [Theory]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    public async Task AutomaticInspectionRejectsMutatingMethods(string method)
    {
        var inspector = new RestEndpointInspector(
            new DelegateTransport((_, _) => Task.FromResult(Response(200, "application/json", "{}"))),
            new AllowAllPolicy());

        await Assert.ThrowsAsync<ArgumentException>(() =>
            inspector.InspectAsync(new Uri("https://data.example.test/resource"), method));
    }

    [Fact]
    public async Task TransportFailureIsReportedSeparatelyFromHttpStatus()
    {
        var inspector = new RestEndpointInspector(
            new DelegateTransport((_, _) => Task.FromException<RestResponse>(new HttpRequestException("network details"))),
            new AllowAllPolicy());

        var result = await inspector.InspectAsync(new Uri("https://data.example.test/offline"));

        Assert.False(result.HasHttpResponse);
        Assert.Null(result.StatusCode);
        Assert.Equal(nameof(HttpRequestException), result.TransportFailureType);
        Assert.DoesNotContain("network details", string.Join(" ", result.Diagnostics));
    }

    [Fact]
    public async Task CancellationIsNotConvertedIntoTransportFailure()
    {
        var inspector = new RestEndpointInspector(
            new DelegateTransport((_, token) => Task.FromCanceled<RestResponse>(token)),
            new AllowAllPolicy());
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            inspector.InspectAsync(new Uri("https://data.example.test/cancel"), cancellationToken: cancellation.Token));
    }

    private static RestResponse Response(int status, string contentType, string body) =>
        new(status, "Observed", new Dictionary<string, string>
        {
            ["Content-Type"] = contentType,
            ["Content-Length"] = body.Length.ToString()
        }, body);

    private sealed class AllowAllPolicy : IRestEndpointAccessPolicy
    {
        public Task<bool> IsAllowedAsync(Uri endpoint, CancellationToken cancellationToken = default) =>
            Task.FromResult(true);
    }

    private sealed class DenyPolicy : IRestEndpointAccessPolicy
    {
        public Task<bool> IsAllowedAsync(Uri endpoint, CancellationToken cancellationToken = default) =>
            Task.FromResult(false);
    }

    private sealed class DelegateTransport(
        Func<RestRequest, CancellationToken, Task<RestResponse>> send) : IRestTransport
    {
        public Task<RestResponse> SendAsync(RestRequest request, CancellationToken cancellationToken = default) =>
            send(request, cancellationToken);
    }
}