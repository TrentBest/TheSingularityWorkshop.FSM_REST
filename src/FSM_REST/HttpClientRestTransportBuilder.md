<!-- The Singularity Workshop moniker -->
<p align="center"><a href="https://github.com/TrentBest"><img src="https://raw.githubusercontent.com/TrentBest/TheSingularityWorkshop.Visualize/development/docs/assets/moniker.svg" alt="The Singularity Workshop animated moniker" width="720" /></a></p>

# HttpClientRestTransportBuilder

**Workshop moniker:** @TrentBest  
**Purpose:** Fluent construction of the HTTP-backed `IRestTransport` adapter while keeping client ownership explicit.

## Choose a construction path

- `Create().Build()` creates a new `HttpClient` owned by the resulting transport. Its default `SocketsHttpHandler` has automatic redirects disabled.
- `UseClient(client)` wraps a host-owned client without changing its configuration or disposing it. The host must ensure automatic redirects are disabled for endpoint inspection, or provide equivalent per-hop destination authorization.
- `UseHandler(handler, disposeHandler: true)` creates a client around a supplied handler. The handler is disposed with the transport by default; pass `false` when the handler is managed elsewhere. The supplied handler must not silently follow redirects to destinations that have not passed host policy.

## Configure a builder-owned client

```csharp
using var transport = HttpClientRestTransportBuilder.Create()
    .ConfigureClient(client =>
    {
        client.BaseAddress = new Uri("https://api.example.test/");
        client.Timeout = TimeSpan.FromSeconds(15);
    })
    .Build();
```

## Supply an existing client

```csharp
var client = httpClientFactory.CreateClient("CatalogApi");
var transport = HttpClientRestTransportBuilder.Create()
    .UseClient(client)
    .Build();

// Dispose the transport when its scope ends. The caller remains responsible for client lifetime.
```

For named IHttpClientFactory clients, install the separate TheSingularityWorkshop.FSM_Rest.HttpClientFactory package. The core builder intentionally has no factory-specific overload or dependency.

## Redirect and endpoint-policy boundary

The default builder-owned handler returns a redirect response to FSM_REST instead of following it. This prevents an unreviewed redirect from silently crossing into a different host or network range.

If a host supplies its own `HttpClient` or `HttpMessageHandler`, it owns this guarantee. For inspection, automatic redirect following must be disabled unless the redirect mechanism validates every target with the host's endpoint policy before sending the next request. A public initial URL does not authorize a redirect target.

Disabling automatic redirects is deliberately conservative: callers receive the 3xx status and safe response metadata, then decide whether a new target is appropriate and obtain a fresh policy decision. The core inspector does not crawl or automatically replay the request.

## Lifetime and boundaries

- Dispose each built transport when its lifetime ends.
- A client supplied with `UseClient` remains caller-owned and is not disposed by the transport.
- `ConfigureClient` is only valid for a client created by the builder; combining it with `UseClient` or `UseFactory` throws rather than silently mutating shared configuration.
- Each builder is single-use and accepts only one client source. Create a new builder for each transport or to change between a caller-owned client and a supplied handler; this prevents silently abandoning a previously selected source.
- This is construction convenience, not a second transport abstraction. Authentication, retries, endpoint policy, and domain-specific behavior remain the host's responsibility.
- The current `RestRequest` / `RestResponse` contract materializes bodies as strings. This builder does not provide binary or streaming support.

## Source and verification

- Source: [HttpClientRestTransportBuilder.cs](HttpClientRestTransportBuilder.cs)
- Adapter: [HttpClientRestTransport](HttpClientRestTransport.md)
- Contract: [IRestTransport](IRestTransport.md)
- Tests: [FSM_REST tests](../../tests/FSM_REST.Tests/)
- Provenance: manually authored companion.

---

<!-- THE SINGULARITY WORKSHOP FOOTER -->
<p align="center"><img src="https://raw.githubusercontent.com/TrentBest/FSM_API/master/Documentation/Branding/TheSingularityWorkshop.png" alt="The Singularity Workshop avatar" width="200" /></p>
