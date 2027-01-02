# IRestBoundedResponseTransport

**Workshop moniker:** @TrentBest  
**Purpose:** Optional transport capability for bounded response-body materialization.

## Contract

```csharp
public interface IRestBoundedResponseTransport : IRestTransport
{
    Task<RestResponse> SendAsync(
        RestRequest request,
        long maximumResponseBytes,
        CancellationToken cancellationToken = default);
}
```

An implementation must retain no more than the requested number of response-body bytes. It may read one additional byte to determine whether the response was truncated, but must not continue consuming the body after that determination. The returned `RestResponse` exposes `BodyTruncated` and `BodyBytesRead` so callers can distinguish a complete body from a bounded observation.

The capability is separate from `IRestTransport` to preserve existing transport implementations. Consumers that require a hard body-read limit should require this capability instead of silently assuming every transport enforces it.

## Security boundary

A byte limit bounds application-level body materialization; it does not replace host controls for connection timeouts, decompression behavior, concurrency, destination authorization, or total network bandwidth. Hosts remain responsible for those controls.

## Related contracts

- [IRestTransport](IRestTransport.md)
- [RestResponse](RestResponse.md)
- [HttpClientRestTransport](HttpClientRestTransport.md)

---
<!-- THE SINGULARITY WORKSHOP FOOTER -->
<p align="center"><img src="https://raw.githubusercontent.com/TrentBest/FSM_API/master/Documentation/Branding/TheSingularityWorkshop.png" alt="The Singularity Workshop avatar" width="200" /></p>
