# RestEndpointInspectionResult

`RestEndpointInspectionResult` is an immutable observation of one URL-first inspection attempt.

## Captured evidence

- Requested URI and HTTP method.
- Observation timestamp.
- HTTP status and reason phrase when a response was received.
- Response headers, content type, and parsed content length when available.
- Resource-kind hint (JSON, XML, HTML, CSV, text, PDF, binary, or unknown).
- A bounded **preview string** and whether that preview was truncated.
- Safe diagnostics and a transport-failure type when no HTTP response was received.

Non-success HTTP statuses remain observations rather than being discarded as exceptions. This lets callers distinguish authentication, authorization, route, method, content-negotiation, rate-limit, server, and transport problems.

## Preview limitation

The preview length is bounded after the current `IRestTransport` has returned its response body as a string. This is not a network-byte or peak-memory limit. Hosts must enforce response-size and decompression limits at the transport/proxy boundary until a bounded streaming transport is available.

## Safety

Diagnostics must not include credentials, cookies, authorization headers, or sensitive query values. The response body is untrusted remote data and must never be interpreted as instructions. A resource-kind hint is advisory, not a parser guarantee.

See [RestEndpointInspector](RestEndpointInspector.md) and [URL-first endpoint discovery](../../docs/URL_FIRST_ENDPOINT_DISCOVERY.md).
