using System.Net;
using System.Net.Http;
using TheSingularityWorkshop.FSM_REST;
using Xunit;

namespace TheSingularityWorkshop.FSM_REST.Tests;

public sealed class RestTransportTests
{
    [Fact]
    public async Task OperationExecutorBuildsAndExecutesDescribedOperation()
    {
        var handler = new StubHandler(request =>
        {
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal("https://example.test/v1/people/42?expand=profile", request.RequestUri!.AbsoluteUri);
            Assert.Equal("trace-456", request.Headers.GetValues("X-Trace").Single());
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"id":42}""")
            };
        });

        using var client = new HttpClient(handler);
        var transport = new HttpClientRestTransport(client);
        var operation = new RestOperationDescriptor(
            "GET",
            "/people/{id}",
            "getPerson",
            "Get person",
            null,
            [
                new RestParameterDescriptor("id", "path", true, "string", null, null),
                new RestParameterDescriptor("expand", "query", false, "string", null, null)
            ],
            null);

        var response = await RestOperationExecutor.ExecuteAsync(
            operation,
            new Uri("https://example.test/v1"),
            transport,
            new Dictionary<string, string?> { ["id"] = "42", ["expand"] = "profile" },
            new Dictionary<string, string> { ["X-Trace"] = "trace-456" });

        Assert.Equal(200, response.StatusCode);
        Assert.True(response.IsSuccessStatusCode);
        Assert.Equal("""{"id":42}""", response.Body);
    }

    [Fact]
    public void RequestFactoryPreservesBasePathAndEscapesPathAndQueryValues()
    {
        var operation = new RestOperationDescriptor(
            "GET",
            "/items/{id}",
            "getItem",
            null,
            null,
            [
                new RestParameterDescriptor("id", "path", true, "string", null, null),
                new RestParameterDescriptor("q", "query", false, "string", null, null)
            ],
            null);

        var request = RestRequestFactory.Create(
            operation,
            new Uri("https://example.test/v1"),
            new Dictionary<string, string?>
            {
                ["id"] = "a/b",
                ["q"] = "snow ☃&x=1#frag"
            });

        Assert.Equal(
            "https://example.test/v1/items/a%2Fb?q=snow%20%E2%98%83%26x%3D1%23frag",
            request.Uri.AbsoluteUri);
    }

    [Theory]
    [InlineData("/items/%")]
    [InlineData("/items/%2")]
    [InlineData("/items/%GG")]
    [InlineData("https://evil.example/items")]
    [InlineData("//evil.example/items")]
    [InlineData("/items?raw=1")]
    [InlineData("/items#fragment")]
    [InlineData(@"\\evil.example/items")]
    [InlineData(@"\evil.example/items")]
    [InlineData(@"/items\..\admin")]
    public void RequestFactoryRejectsMalformedOrNonRelativeOperationPaths(string path)
    {
        var operation = new RestOperationDescriptor(
            "GET", path, "getItem", null, null, Array.Empty<RestParameterDescriptor>(), null);

        Assert.Throws<ArgumentException>(() =>
            RestRequestFactory.Create(operation, new Uri("https://example.test/v1")));
    }

    [Theory]
    [InlineData(".")]
    [InlineData("..")]
    public void RequestFactoryRejectsDotSegmentPathParameterValues(string value)
    {
        var operation = new RestOperationDescriptor(
            "GET",
            "/{id}/items",
            "getItems",
            null,
            null,
            [new RestParameterDescriptor("id", "path", true, "string", null, null)],
            null);

        var exception = Assert.Throws<ArgumentException>(() =>
            RestRequestFactory.Create(
                operation,
                new Uri("https://example.test/api/v1"),
                new Dictionary<string, string?> { ["id"] = value }));

        Assert.Contains("dot segment", exception.Message);
    }

    [Fact]
    public void RequestFactoryRejectsNullAdditionalHeaderValues()
    {
        var operation = new RestOperationDescriptor(
            "GET",
            "/items",
            "getItems",
            null,
            null,
            Array.Empty<RestParameterDescriptor>(),
            null);

        var exception = Assert.Throws<ArgumentException>(() =>
            RestRequestFactory.Create(
                operation,
                new Uri("https://example.test/v1"),
                headers: new Dictionary<string, string> { ["X-Null"] = null! }));

        Assert.Contains("non-null value", exception.Message);
    }

    [Fact]
    public async Task HttpClientTransportExecutesRequestAndCapturesResponse()
    {
        var handler = new StubHandler(request =>
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("trace-123", request.Headers.GetValues("X-Trace").Single());

            return new HttpResponseMessage(HttpStatusCode.Created)
            {
                Content = new StringContent(
                    "{\"id\":42}",
                    System.Text.Encoding.UTF8,
                    "application/json")
            };
        });

        using var client = new HttpClient(handler);
        var transport = new HttpClientRestTransport(client);

        var response = await transport.SendAsync(
            new RestRequest(
                "POST",
                new Uri("https://example.test/users"),
                new Dictionary<string, string> { ["X-Trace"] = "trace-123" },
                "{\"name\":\"Ada\"}"));

        Assert.Equal(201, response.StatusCode);
        Assert.True(response.IsSuccessStatusCode);
        Assert.Equal("{\"id\":42}", response.Body);
        Assert.Equal("application/json; charset=utf-8", response.Headers["Content-Type"]);
    }

    [Fact]
    public async Task TransportRejectsContentHeaderWhenRequestHasNoBody()
    {
        using var client = new HttpClient(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)));
        var transport = new HttpClientRestTransport(client);

        var exception = await Assert.ThrowsAsync<ArgumentException>(() => transport.SendAsync(
            new RestRequest(
                "GET",
                new Uri("https://example.test/bodyless"),
                new Dictionary<string, string> { ["Content-Language"] = "en" })));

        Assert.Contains("Content-Language", exception.Message);
    }

    [Fact]
    public async Task HttpClientTransportAppliesContentHeadersToRequestContent()
    {
        var handler = new StubHandler(request =>
        {
            Assert.NotNull(request.Content);
            Assert.Equal("en", request.Content.Headers.GetValues("Content-Language").Single());
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

        using var client = new HttpClient(handler);
        var transport = new HttpClientRestTransport(client);

        await transport.SendAsync(new RestRequest(
            "POST",
            new Uri("https://example.test/content"),
            new Dictionary<string, string> { ["Content-Language"] = "en" },
            "payload",
            "text/plain"));
    }

    [Fact]
    public async Task TransportCombinesRepeatedResponseHeaderValues()
    {
        var handler = new StubHandler(_ =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("ok")
            };
            response.Headers.TryAddWithoutValidation("X-Trace", new[] { "first", "second" });
            return response;
        });

        using var client = new HttpClient(handler);
        var transport = new HttpClientRestTransport(client);

        var response = await transport.SendAsync(
            new RestRequest("GET", new Uri("https://example.test/headers")));

        Assert.Equal("first, second", response.Headers["X-Trace"]);
    }

    [Fact]
    public async Task TransportCombinesMatchingResponseAndContentHeaderValues()
    {
        var handler = new StubHandler(_ =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("ok")
            };
            response.Headers.TryAddWithoutValidation("X-Shared", "response-value");
            response.Content.Headers.TryAddWithoutValidation("X-Shared", "content-value");
            return response;
        });

        using var client = new HttpClient(handler);
        var transport = new HttpClientRestTransport(client);

        var response = await transport.SendAsync(
            new RestRequest("GET", new Uri("https://example.test/headers")));

        Assert.Equal("response-value, content-value", response.Headers["X-Shared"]);
    }

    [Fact]
    public async Task TransportResponseHeadersAreCaseInsensitive()
    {
        var handler = new StubHandler(_ =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK);
            response.Headers.TryAddWithoutValidation("X-Trace", "trace-789");
            return response;
        });

        using var client = new HttpClient(handler);
        var transport = new HttpClientRestTransport(client);

        var response = await transport.SendAsync(
            new RestRequest("GET", new Uri("https://example.test/header-casing")));

        Assert.Equal("trace-789", response.Headers["x-trace"]);
    }

    [Fact]
    public async Task TransportSupportsCustomValidHttpMethod()
    {
        var handler = new StubHandler(request =>
        {
            Assert.Equal("PURGE", request.Method.Method);
            return new HttpResponseMessage(HttpStatusCode.NoContent);
        });

        using var client = new HttpClient(handler);
        var transport = new HttpClientRestTransport(client);

        var response = await transport.SendAsync(
            new RestRequest("PURGE", new Uri("https://example.test/cache")));

        Assert.Equal((int)HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task TransportPreservesNonSuccessStatus()
    {
        var handler = new StubHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.NotFound)
            {
                Content = new StringContent("missing")
            });

        using var client = new HttpClient(handler);
        var transport = new HttpClientRestTransport(client);

        var response = await transport.SendAsync(
            new RestRequest("GET", new Uri("https://example.test/missing")));

        Assert.Equal(404, response.StatusCode);
        Assert.False(response.IsSuccessStatusCode);
        Assert.Equal("missing", response.Body);
    }

    [Fact]
    public async Task TransportHonorsCancellation()
    {
        using var client = new HttpClient(new BlockingHandler());
        var transport = new HttpClientRestTransport(client);
        using var cancellation = new CancellationTokenSource();

        var task = transport.SendAsync(
            new RestRequest("GET", new Uri("https://example.test/slow")),
            cancellation.Token);

        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
    }

    [Fact]
    public void TransportRejectsNullHttpClient()
    {
        Assert.Throws<ArgumentNullException>(() => new HttpClientRestTransport(null!));
    }

    [Fact]
    public async Task TransportRejectsNullRequest()
    {
        using var client = new HttpClient(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)));
        var transport = new HttpClientRestTransport(client);

        await Assert.ThrowsAsync<ArgumentNullException>(() => transport.SendAsync(null!));
    }

    [Fact]
    public async Task FsmExecutorTracksTransportCompletionWithoutReclassifyingHttpStatus()
    {
        var transport = new DelegateTransport((_, _) => Task.FromResult(
            new RestResponse(404, "Not Found", new Dictionary<string, string>(), "missing")));

        var response = await RestFsmExecutor.SendAsync(
            new RestRequest("GET", new Uri("https://example.test/missing")),
            transport);

        Assert.Equal(404, response.StatusCode);
        Assert.False(response.IsSuccessStatusCode);
    }

    [Fact]
    public async Task FsmExecutorPropagatesTransportFailure()
    {
        var transport = new DelegateTransport((_, _) =>
            Task.FromException<RestResponse>(new HttpRequestException("offline")));

        await Assert.ThrowsAsync<HttpRequestException>(() => RestFsmExecutor.SendAsync(
            new RestRequest("GET", new Uri("https://example.test/offline")),
            transport));
    }

    [Fact]
    public async Task TransportHonorsCancellationWhileReadingResponseBody()
    {
        var body = new CancellationAwareContent();
        using var client = new HttpClient(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = body
        }));
        using var transport = new HttpClientRestTransport(client);
        using var cancellation = new CancellationTokenSource();

        var send = transport.SendAsync(
            new RestRequest("GET", new Uri("https://example.test/slow-body")),
            cancellation.Token);

        await body.ReadStarted;
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => send);
    }

    [Fact]
    public async Task TransportHonorsCancellationBeforeSending()
    {
        var handlerCalled = false;
        using var client = new HttpClient(new StubHandler(_ =>
        {
            handlerCalled = true;
            return new HttpResponseMessage(HttpStatusCode.OK);
        }));
        var transport = new HttpClientRestTransport(client);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => transport.SendAsync(
            new RestRequest("GET", new Uri("https://example.test/cancelled")),
            cancellation.Token));

        Assert.False(handlerCalled);
    }

    [Fact]
    public async Task TransportPreservesNonJsonResponseBodyAsText()
    {
        const string body = "not-json: <service unavailable>";
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
        {
            Content = new StringContent(body, System.Text.Encoding.UTF8, "text/plain")
        });
        using var client = new HttpClient(handler);
        var transport = new HttpClientRestTransport(client);

        var response = await transport.SendAsync(
            new RestRequest("GET", new Uri("https://example.test/plain-error")));

        Assert.Equal((int)HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal(body, response.Body);
        Assert.Equal("text/plain; charset=utf-8", response.Headers["Content-Type"]);
    }

    [Fact]
    public async Task TransportPreservesLargeTextResponseBody()
    {
        var body = new string('x', 1_000_000);
        using var client = new HttpClient(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(body)
        }));
        var transport = new HttpClientRestTransport(client);

        var response = await transport.SendAsync(
            new RestRequest("GET", new Uri("https://example.test/large")));

        Assert.Equal(body.Length, response.Body.Length);
        Assert.Equal(body, response.Body);
    }

    [Fact]
    public void RestResponseDeserializesJsonNull()
    {
        var response = new RestResponse(
            200,
            "OK",
            new Dictionary<string, string>(),
            "null");

        Assert.Null(response.Deserialize<string>());
    }

    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("{\"value\":")]
    public void RestResponseRejectsEmptyOrMalformedJson(string body)
    {
        var response = new RestResponse(
            200,
            "OK",
            new Dictionary<string, string>(),
            body);

        Assert.Throws<System.Text.Json.JsonException>(() => response.Deserialize<Dictionary<string, object>>());
    }

    [Fact]
    public async Task TransportPreservesNoContentStatusAndEmptyBody()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.NoContent));

        using var client = new HttpClient(handler);
        var transport = new HttpClientRestTransport(client);

        var response = await transport.SendAsync(
            new RestRequest("GET", new Uri("https://example.test/empty")));

        Assert.Equal((int)HttpStatusCode.NoContent, response.StatusCode);
        Assert.True(response.IsSuccessStatusCode);
        Assert.Equal(string.Empty, response.Body);
    }


    [Fact]
    public async Task TransportSupportsConcurrentSends()
    {
        var sendCount = 0;
        using var client = new HttpClient(new StubHandler(_ =>
        {
            Interlocked.Increment(ref sendCount);
            return new HttpResponseMessage(HttpStatusCode.OK);
        }));
        using var transport = new HttpClientRestTransport(client);

        var requests = Enumerable.Range(0, 16)
            .Select(index => transport.SendAsync(new RestRequest(
                "GET",
                new Uri($"https://example.test/concurrent/{index}"))));

        var responses = await Task.WhenAll(requests);

        Assert.Equal(16, sendCount);
        Assert.All(responses, response => Assert.Equal((int)HttpStatusCode.OK, response.StatusCode));
    }

    [Fact]
    public async Task TransportDisposalDoesNotAbortActiveSendThroughCallerOwnedClient()
    {
        var handler = new GatedHandler();
        using var client = new HttpClient(handler);
        var transport = new HttpClientRestTransport(client);

        var send = transport.SendAsync(
            new RestRequest("GET", new Uri("https://example.test/active-send")));

        await handler.SendStarted;
        transport.Dispose();
        handler.Complete();

        var response = await send;

        Assert.Equal((int)HttpStatusCode.OK, response.StatusCode);
        await Assert.ThrowsAsync<ObjectDisposedException>(() => transport.SendAsync(
            new RestRequest("GET", new Uri("https://example.test/after-dispose"))));
    }

    [Fact]
    public void TransportConcurrentDisposeIsIdempotent()
    {
        var handler = new TrackingHandler();
        var transport = HttpClientRestTransportBuilder.Create()
            .UseHandler(handler)
            .Build();

        Parallel.For(0, 32, _ => transport.Dispose());

        Assert.Equal(1, handler.DisposeCount);
    }

    [Fact]
    public async Task BuilderDoesNotDisposeCallerOwnedClient()
    {
        using var client = new HttpClient(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)));
        var transport = HttpClientRestTransportBuilder.Create().UseClient(client).Build();

        transport.Dispose();
        transport.Dispose();

        await Assert.ThrowsAsync<ObjectDisposedException>(() => transport.SendAsync(
            new RestRequest("GET", new Uri("https://example.test/transport-disposed"))));

        using var response = await client.GetAsync("https://example.test/");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task BuilderDisposesClientItCreates()
    {
        var transport = HttpClientRestTransportBuilder.Create()
            .ConfigureClient(client => client.Timeout = TimeSpan.FromSeconds(3))
            .Build();

        transport.Dispose();

        await Assert.ThrowsAsync<ObjectDisposedException>(() => transport.SendAsync(
            new RestRequest("GET", new Uri("https://example.test/"))));
    }

    [Fact]
    public async Task BuilderUsesInjectedHandler()
    {
        var called = false;
        var handler = new StubHandler(_ =>
        {
            called = true;
            return new HttpResponseMessage(HttpStatusCode.Accepted);
        });

        using var transport = HttpClientRestTransportBuilder.Create()
            .UseHandler(handler)
            .Build();

        var response = await transport.SendAsync(
            new RestRequest("GET", new Uri("https://example.test/")));

        Assert.True(called);
        Assert.Equal((int)HttpStatusCode.Accepted, response.StatusCode);
    }





    [Fact]
    public void BuilderRejectsConfigurationOfCallerOwnedClient()
    {
        var client = new HttpClient(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)));
        var builder = HttpClientRestTransportBuilder.Create()
            .UseClient(client)
            .ConfigureClient(_ => { });

        Assert.Throws<InvalidOperationException>(() => builder.Build());
        client.Dispose();
    }


    [Fact]
    public void BuilderDisposesInjectedHandlerByDefault()
    {
        var handler = new TrackingHandler();

        var transport = HttpClientRestTransportBuilder.Create()
            .UseHandler(handler)
            .Build();

        transport.Dispose();

        Assert.True(handler.WasDisposed);
    }

    [Fact]
    public void BuilderCanLeaveInjectedHandlerOwnedExternally()
    {
        var handler = new TrackingHandler();

        var transport = HttpClientRestTransportBuilder.Create()
            .UseHandler(handler, disposeHandler: false)
            .Build();

        transport.Dispose();

        Assert.False(handler.WasDisposed);
        handler.Dispose();
        Assert.True(handler.WasDisposed);
    }

    [Fact]
    public void BuilderDisposesCreatedClientWhenConfigurationThrows()
    {
        var handler = new TrackingHandler();
        var builder = HttpClientRestTransportBuilder.Create()
            .UseHandler(handler)
            .ConfigureClient(_ => throw new InvalidOperationException("configuration failed"));

        Assert.Throws<InvalidOperationException>(() => builder.Build());
        Assert.True(handler.WasDisposed);
    }

    [Fact]
    public void BuilderCannotBuildTwice()
    {
        var builder = HttpClientRestTransportBuilder.Create()
            .UseHandler(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)));

        using var transport = builder.Build();

        Assert.Throws<InvalidOperationException>(() => builder.Build());
        Assert.Throws<InvalidOperationException>(() => builder.ConfigureClient(_ => { }));
    }



    [Fact]
    public void BuilderRejectsReplacingAnAlreadySelectedClientSource()
    {
        var firstHandler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK));
        var secondHandler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK));
        var builder = HttpClientRestTransportBuilder.Create().UseHandler(firstHandler);

        using var callerClient = new HttpClient();
        Assert.Throws<InvalidOperationException>(() => builder.UseHandler(secondHandler));
        Assert.Throws<InvalidOperationException>(() => builder.UseClient(callerClient));
        secondHandler.Dispose();
        using var transport = builder.Build();
    }

    [Fact]
    public void BuilderRejectsNullCallerOwnedClientWithoutConsumingBuilder()
    {
        var builder = HttpClientRestTransportBuilder.Create();
        Assert.Throws<ArgumentNullException>(() => builder.UseClient(null!));

        using var transport = builder.UseHandler(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK))).Build();
    }

    [Fact]
    public void BuilderRejectsNullHandler()
    {
        Assert.Throws<ArgumentNullException>(() =>
            HttpClientRestTransportBuilder.Create().UseHandler(null!));
    }


    [Fact]
    public void BuilderRejectsNullConfigurationCallback()
    {
        Assert.Throws<ArgumentNullException>(() =>
            HttpClientRestTransportBuilder.Create().ConfigureClient(null!));
    }

    [Fact]
    public async Task TransportPreservesRepeatedSetCookieValuesWithoutCommaJoining()
    {
        var handler = new StubHandler(_ =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK);
            response.Headers.TryAddWithoutValidation(
                "Set-Cookie",
                new[] { "session=abc; Path=/; HttpOnly", "preference=dark; Path=/" });
            return response;
        });

        using var client = new HttpClient(handler);
        var transport = new HttpClientRestTransport(client);

        var result = await transport.SendAsync(
            new RestRequest("GET", new Uri("https://example.test/cookies")));

        Assert.Equal(
            new[] { "session=abc; Path=/; HttpOnly", "preference=dark; Path=/" },
            result.HeaderValues["set-cookie"]);
        Assert.Equal(
            new[] { "session=abc; Path=/; HttpOnly", "preference=dark; Path=/" },
            result.HeaderValues["Set-Cookie"]);
    }

    [Fact]
    public async Task TransportPreservesRepeatedValuesForOrdinaryResponseHeaders()
    {
        var handler = new StubHandler(_ =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK);
            response.Headers.TryAddWithoutValidation("X-Workshop-Trace", new[] { "first", "second" });
            return response;
        });

        using var client = new HttpClient(handler);
        var transport = new HttpClientRestTransport(client);

        var result = await transport.SendAsync(
            new RestRequest("GET", new Uri("https://example.test/headers")));

        Assert.Equal(new[] { "first", "second" }, result.HeaderValues["X-Workshop-Trace"]);
        Assert.Equal("first, second", result.Headers["X-Workshop-Trace"]);
    }

    private sealed class DelegateTransport(
        Func<RestRequest, CancellationToken, Task<RestResponse>> send) : IRestTransport
    {
        public Task<RestResponse> SendAsync(RestRequest request, CancellationToken cancellationToken = default) =>
            send(request, cancellationToken);
    }



    private sealed class GatedHandler : HttpMessageHandler
    {
        private readonly TaskCompletionSource _sendStarted =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource<HttpResponseMessage> _response =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task SendStarted => _sendStarted.Task;

        public void Complete() =>
            _response.TrySetResult(new HttpResponseMessage(HttpStatusCode.OK));

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            _sendStarted.TrySetResult();
            return await _response.Task.WaitAsync(cancellationToken);
        }
    }

    private sealed class TrackingHandler : HttpMessageHandler
    {
        private int _disposeCount;

        public bool WasDisposed => Volatile.Read(ref _disposeCount) > 0;
        public int DisposeCount => Volatile.Read(ref _disposeCount);

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                Interlocked.Increment(ref _disposeCount);
            base.Dispose(disposing);
        }
    }

    private sealed class CancellationAwareContent : HttpContent
    {
        private readonly TaskCompletionSource _readStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task ReadStarted => _readStarted.Task;

        protected override async Task SerializeToStreamAsync(
            Stream stream,
            System.Net.TransportContext? context,
            CancellationToken cancellationToken)
        {
            _readStarted.TrySetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        }

        protected override Task SerializeToStreamAsync(Stream stream, System.Net.TransportContext? context) =>
            SerializeToStreamAsync(stream, context, CancellationToken.None);

        protected override bool TryComputeLength(out long length)
        {
            length = 0;
            return false;
        }
    }

    private sealed class BlockingHandler : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        }
    }

    private sealed class StubHandler(
        Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(responder(request));
    }
}
