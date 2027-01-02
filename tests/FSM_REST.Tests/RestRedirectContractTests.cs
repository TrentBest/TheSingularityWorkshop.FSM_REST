using System.Net;
using System.Net.Sockets;
using System.Text;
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


    [Fact]
    public async Task DefaultBuilderDoesNotAutomaticallyFollowRedirects()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var endpoint = (IPEndPoint)listener.LocalEndpoint;

        var serverTask = Task.Run(async () =>
        {
            using var server = await listener.AcceptTcpClientAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));
            using var stream = server.GetStream();
            using var reader = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);
            string? line;
            do
            {
                line = await reader.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(5));
            } while (!string.IsNullOrEmpty(line));

            var redirect = Encoding.ASCII.GetBytes(
                "HTTP/1.1 302 Found\\r\\nLocation: /redirected\\r\\nContent-Length: 0\\r\\nConnection: close\\r\\n\\r\\n");
            await stream.WriteAsync(redirect);
            await stream.FlushAsync();
        });

        using var transport = HttpClientRestTransportBuilder.Create().Build();
        var response = await transport.SendAsync(new RestRequest(
            "GET",
            new Uri($"http://127.0.0.1:{endpoint.Port}/original")));
        await serverTask;

        Assert.Equal((int)HttpStatusCode.Found, response.StatusCode);
        Assert.Equal("/redirected", response.Headers["Location"]);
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
