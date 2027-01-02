# RestResponse

**Workshop moniker:** @TrentBest  
**Purpose:** Represent the response observed at the transport boundary without assigning domain meaning.

## Responsibilities
- Store status code, reason phrase, headers, and the retained response body.
- Expose whether the status code is in the HTTP 2xx range.
- Offer JSON deserialization into a consumer-owned type using web defaults unless options are supplied.
- Expose **BodyTruncated** and **BodyBytesRead** when a bounded transport limits response materialization.

## Bounded body observations

**BodyTruncated** is true when the transport detected at least one byte beyond its configured retention limit. **BodyBytesRead** reports bytes consumed from the response stream, including the one-byte truncation probe; therefore it can be one greater than the retained body length when truncation is detected. It is null when the transport did not report bounded-read metadata.

The optional [IRestBoundedResponseTransport](IRestBoundedResponseTransport.md) capability lets consumers request a byte limit without changing the base IRestTransport contract. HttpClientRestTransport implements this capability. Its original overload remains unbounded for compatibility; callers that require a limit must use the bounded overload or a consumer such as RestEndpointInspector that detects and uses the capability.

## Boundaries
Deserialization is not schema validation. The caller interprets non-success status codes, domain errors, and the meaning of returned data. A truncated body is incomplete and should not be treated as a complete JSON document or artifact.

## Source and verification
- Source: [RestResponse.cs](RestResponse.cs)
- Request/transport: [RestRequest](RestRequest.md), [IRestTransport](IRestTransport.md), [IRestBoundedResponseTransport](IRestBoundedResponseTransport.md)
- UML: [core architecture](../../docs/UML/FSM_REST.Core.UML.md), [request execution](../../docs/UML/RestRequestExecution.UML.md)
- Tests: [FSM_REST tests](../../tests/FSM_REST.Tests/)
- Provenance: manually authored companion.
