# HttpClientRestTransport

**Workshop moniker:** @TrentBest  
**Purpose:** Adapt the host-supplied HttpClient to the transport-neutral IRestTransport interface.

## Responsibilities
- Convert a RestRequest into an HttpRequestMessage.
- Apply body content and content type, then apply request headers to either request or content headers.
- Send with response-headers-first completion and propagate cancellation.
- Return status, reason phrase, headers, and body as RestResponse.
- Implement IRestBoundedResponseTransport so callers can cap retained response-body bytes while reading the response stream.

## Body materialization

The original IRestTransport.SendAsync(request, cancellationToken) overload continues to read the complete body for compatibility. The bounded overload accepts a positive byte limit, reads at most that limit plus one detection byte, retains no more than the configured limit, and stops reading once truncation is established. RestResponse.BodyTruncated reports truncation; BodyBytesRead includes the optional detection byte. The bounded overload currently supports limits up to Int32.MaxValue - 1, matching the in-memory representation.

A byte limit bounds application-level body retention and stream consumption by this adapter. It does not replace host controls for decompression, connection timeout, bandwidth, concurrency, or server-side resource use.

## Boundaries

The one-argument constructor wraps a host-configured HttpClient without taking ownership. The overload accepting ownsClient makes ownership explicit for construction adapters: when true, disposing the transport disposes the client. This framework-neutral ownership switch allows optional integration packages to adapt factory-created clients without adding framework dependencies to core. The adapter does not define authentication, retries, caching, or domain interpretation. A header that cannot be applied is rejected instead of silently discarded.

**Redirect safety:** HttpClientRestTransport uses the redirect behavior configured on its HttpClient. The core builder's default handler disables automatic redirects, so a 3xx response is returned for review. When constructing or supplying an HttpClient independently, the host must disable automatic redirects for endpoint inspection unless its redirect handler validates every target against the host access policy before sending another request. Otherwise an automatic redirect can bypass the inspector's initial-destination check.

## Source and verification
- Source: [HttpClientRestTransport.cs](HttpClientRestTransport.cs)
- Builder: [HttpClientRestTransportBuilder](HttpClientRestTransportBuilder.md)
- Contracts: [IRestTransport](IRestTransport.md), [IRestBoundedResponseTransport](IRestBoundedResponseTransport.md)
- UML: [Core architecture](../../docs/UML/FSM_REST.Core.UML.md), [request execution](../../docs/UML/RestRequestExecution.UML.md)
- Tests: [FSM_REST tests](../../tests/FSM_REST.Tests/)
- Provenance: manually authored companion.
