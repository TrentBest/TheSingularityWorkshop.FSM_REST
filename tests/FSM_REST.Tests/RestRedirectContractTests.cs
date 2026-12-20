using System.Net;
using TheSingularityWorkshop.FSM_REST;
using Xunit;

namespace TheSingularityWorkshop.FSM_REST.Tests;

public sealed class RestRedirectContractTests
{
    [Theory]
    [InlineData(HttpStatusCode.MovedPermanently)]
    [InlineData(HttpStatusCode.Found)]
    [InlineData(HttpStatusCode.TemporaryRedirect)]
    [InlineData(HttpStatusCode.PermanentRedirect)]
    public async Task TransportPreservesRedirectAsObservedHttpResponse(HttpStatusCode statusCode)
    {
        var sendCount = 0;
        var handler = new RedirectResponseHandler(() =>
        {
            Interlocked.Increment(ref sendCount);
            var response = new HttpResponseMessage(statusCode)
            {
                Content = new StringContent("redirect response body")
            };
            response.Headers.Location = new Uri("/new-location", UriKind.Relative);
            return response;
        });

        using var client = new HttpClient(handler);
        using var transport = new HttpClientRestTransport(client);

        var response = await transport.SendAsync(
            new RestRequest("GET", new Uri("https://example.test/original")));

        Assert.Equal((int)statusCode, response.StatusCode);
        Assert.False(response.IsSuccessStatusCode);
        Assert.Equal("/new-location", response.Headers["Location"]);
        Assert.Equal("redirect response body", response.Body);
        Assert.Equal(1, sendCount);
    }

    private sealed class RedirectResponseHandler(Func<HttpResponseMessage> createResponse)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(createResponse());
        }
    }
}
