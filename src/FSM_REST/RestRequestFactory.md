# RestRequestFactory

**Workshop moniker:** @TrentBest  
**Purpose:** Bind operation metadata and runtime values into a transport-ready `RestRequest`.

## Responsibilities
- Accept an operation plus values or an existing `RestOperationBinding`.
- Validate the base API URI, HTTP method token, relative operation path, and required inputs.
- Reject absolute/network paths, raw backslashes, query/fragment-bearing paths, and literal or percent-encoded dot segments that could escape or ambiguously redirect resolution away from the API base path.
- Apply supported path, query, header, and cookie parameter behavior as implemented.
- Treat a missing key and a `null` value as absent; required parameters fail when absent.
- Preserve explicit empty query/header/cookie values, while rejecting empty path values.
- Reject unsupported locations, invalid names, duplicate/ambiguous parameter names, and runtime values whose keys are not declared by the operation.
- Reject additional request headers whose runtime value is null, rather than leaking a null-reference failure from validation.
- Reject path-parameter values equal to `.` or `..`; URI escaping does not neutralize dot-segment normalization, which could otherwise move the resolved URI outside the configured base path.
- Percent-encode query plus signs as `%2B`; the current model does not support array or repeated parameter values.
- Enforce a declared request body's requiredness: `null` is absent; an empty string is an explicitly supplied body.
- When a body is present, validate its effective content type against the descriptor's media types. If omitted, the built-in HTTP transport's `application/json` default is used for validation; exact media types, `type/*`, and `*/*` are supported.
- Reject malformed explicit content types and content types supplied without a body. An absent descriptor or empty media-type list leaves the body media type unconstrained.
- Produce a request without performing network I/O.

## Boundaries
This factory does not send requests, authenticate, cache responses, retry, or interpret payloads. Parameter serialization is intentionally narrower than full OpenAPI style/explode support.

## Source and verification
- Source: [RestRequestFactory.cs](RestRequestFactory.cs)
- Binding: [RestOperationBinding](RestOperationBinding.md)
- Output: [RestRequest](RestRequest.md)
- UML: [core architecture](../../docs/UML/FSM_REST.Core.UML.md), [request execution](../../docs/UML/RestRequestExecution.UML.md)
- Tests: [FSM_REST tests](../../tests/FSM_REST.Tests/), including undeclared-runtime-parameter rejection and request-body requiredness/media-type boundaries.
- Provenance: manually authored companion.
