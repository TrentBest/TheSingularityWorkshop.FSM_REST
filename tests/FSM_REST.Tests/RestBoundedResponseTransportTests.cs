using System.Net;
using System.Text;
using TheSingularityWorkshop.FSM_REST;
using Xunit;

namespace TheSingularityWorkshop.FSM_REST.Tests;

public sealed class RestBoundedResponseTransportTests
{
    [Fact]
    public async Task HttpClientTransportRetainsAtMostConfiguredBodyBytesAndDetectsTruncation()
    {
        var payload = Encoding.UTF8.GetBytes(new string('x', 1024));
        using var client = new HttpClient(new StaticResponseHandler(payload));
        using var transport = new HttpClientRestTransport(client);

        var response = await transport.SendAsync(
            new RestRequest("GET", new Uri("https://data.example.test/large")),
            maximumResponseBytes: 32);

        Assert.Equal(new string('x', 32), response.Body);
        Assert.True(response.BodyTruncated);
        Assert.Equal(33, response.BodyBytesRead);
        Assert.Equal("1024", response.Headers["Content-Length"]);
    }

    [Fact]
    public async Task HttpClientTransportDoesNotMarkBodyAtExactLimitAsTruncated()
    {
        var payload = Encoding.UTF8.GetBytes(new string('x', 32));
        using var client = new HttpClient(new StaticResponseHandler(payload));
        using var transport = new HttpClientRestTransport(client);

        var response = await transport.SendAsync(
            new RestRequest("GET", new Uri("https://data.example.test/exact")),
            maximumResponseBytes: 32);

        Assert.Equal(new string('x', 32), response.Body);
        Assert.False(response.BodyTruncated);
        Assert.Equal(32, response.BodyBytesRead);
    }

    [Fact]
    public async Task InspectorUsesBoundedTransportAndReportsPartialObservation()
    {
        var payload = Encoding.UTF8.GetBytes(new string('x', 128));
        using var client = new HttpClient(new StaticResponseHandler(payload));
        using var transport = new HttpClientRestTransport(client);
        var inspector = new RestEndpointInspector(
            transport,
            new AllowAllPolicy(),
            maximumPreviewCharacters: 8,
            maximumResponseBytes: 24);

        var result = await inspector.InspectAsync(new Uri("https://data.example.test/large"));

        Assert.Equal(new string('x', 8), result.BodyPreview);
        Assert.True(result.BodyPreviewTruncated);
        Assert.True(result.ResponseBodyTruncated);
        Assert.True(result.ResponseBodyByteLimitApplied);
        Assert.Contains(result.Diagnostics, item => item.Contains("configured byte limit"));
    }

    [Fact]
    public async Task BoundedTransportRejectsInvalidLimits()
    {
        using var client = new HttpClient(new StaticResponseHandler([]));
        using var transport = new HttpClientRestTransport(client);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            transport.SendAsync(
                new RestRequest("GET", new Uri("https://data.example.test/empty")),
                maximumResponseBytes: 0));
    }

    private sealed class StaticResponseHandler(byte[] body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(body)
            };
            response.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/plain");
            response.Content.Headers.ContentLength = body.Length;
            return Task.FromResult(response);
        }
    }

    private sealed class AllowAllPolicy : IRestEndpointAccessPolicy
    {
        public Task<bool> IsAllowedAsync(Uri endpoint, CancellationToken cancellationToken = default) =>
            Task.FromResult(true);
    }
}
