# HTTP Ownership and REST Transport Boundaries

## Purpose

FSM_REST is the Workshop's reusable REST capability and transport substrate. It adds a neutral contract for describing operations, binding invocation values, constructing requests, crossing a replaceable transport boundary, and preserving response observations. It is not a second `HttpClient`, a generic HTTP policy framework, or an implementation of every remote API.

The canonical architecture decision and concrete consumer requirements are tracked in [issue #13](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/issues/13). This guide states what the current implementation owns and, just as importantly, what it does not yet promise.

## Ownership map

| Concern | Owner | Boundary |
|---|---|---|
| API and operation descriptions | FSM_REST | Method, relative operation path, parameters, request/response metadata, and supported description imports. |
| Invocation binding and request construction | FSM_REST | Binds supported scalar values and creates a concrete `RestRequest`; it does not decide domain meaning. |
| Ordinary REST transport seam | FSM_REST | `IRestTransport.SendAsync(RestRequest, CancellationToken)` is the reusable seam. |
| Default HTTP implementation | .NET `HttpClient` via FSM_REST adapter | `HttpClientRestTransport` uses the platform client rather than reimplementing HTTP. |
| Client construction and DI | FSM_REST optional integrations | Core builder and the separate `HttpClientFactory` package provide composition paths; caller-owned client lifetime remains caller-owned. |
| Remote API semantics and domain models | Remote domain owner / MicroBundle | Endpoint-specific behavior, schemas, interpretation, and data meaning remain outside the generic transport. |
| Authentication, credentials, authorization, destination policy | Host / domain owner | Explicitly supplied and governed by the consumer; not silently added by a generic builder. |
| Workflow sequencing and outcomes | Host / FSM_Execution | FSM_REST performs an exchange; it does not own the business workflow. |
| FSM state authority | FSM_API | FSM_REST does not create a second FSM engine. Its optional async lifecycle integration remains gated by the owner-thread contract in [issue #23](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/issues/23). |
| Narrative and visitor continuity | StoryBuilder | Repository Pages own technical truth; StoryBuilder owns shared canon and placement. |

## Ordinary REST request path

1. A domain-owned capability description supplies an API and operation descriptor.
2. The consumer binds the supported invocation values.
3. `RestRequestFactory` constructs the URI, headers, body, and content type under the current scalar contract.
4. The consumer selects an `IRestTransport` implementation.
5. The transport returns status, reason phrase, headers, and a text body as `RestResponse`.
6. The consuming domain interprets the response. An HTTP non-success status is still an observed HTTP response, not automatically a transport exception.

The default implementation is `HttpClientRestTransport`. Consumers may use `HttpClient` directly for framework/platform needs that are not reusable REST capability behavior; FSM_REST should not add a package merely to rename a platform API.

## Client and lifetime composition

- Use `HttpClientRestTransportBuilder` when the host wants FSM_REST's fluent construction path.
- Use the optional `TheSingularityWorkshop.FSM_Rest.HttpClientFactory` integration when the host already uses `IHttpClientFactory` and DI.
- A caller-supplied `HttpClient` remains caller-owned; disposing the FSM_REST transport must not dispose that client.
- A builder-created client and builder-owned handler have explicit disposal behavior. The optional factory integration leaves pooled handler lifetime with the framework factory.
- Authentication, credentials, retry policy, caching, endpoint-specific defaults, and business authorization remain explicit host/domain decisions. Do not mutate shared client defaults to smuggle policy into a reusable transport.

## Current contract limits

The current `RestRequest.Body` and `RestResponse.Body` are strings. The `HttpClient` adapter reads the response body as text, even though it requests headers-first response handling. This is suitable for ordinary textual REST exchanges; it is **not** a bounded-memory binary or streaming contract.

Do not use the string body to move arbitrary artifact bytes. The concrete Foundry / HeadlessAi / CiAi consumer requirement in [issue #13](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/issues/13) calls for a separately designed stream capability with:

- explicit upload/download direction and deterministic async stream/response ownership;
- bounded reads, byte ceilings, declared-length truncation detection, and cancellation/deadline semantics;
- status, repeated headers, content metadata, requested/final URI, and redirect observations;
- redirects disabled by default, with host policy required before following a hop;
- a connection seam that validates the actual connected remote IP before request bytes are sent, not merely a preflight DNS result;
- structured transport failures kept distinct from observed HTTP non-success responses.

That capability is not implemented by `IRestTransport` today. No public stream API, redirect-policy guarantee, DNS-rebinding defense, or bounded-memory guarantee should be inferred from the existing string contract. Keep this separate from the ordinary REST path until the consumer contract and adversarial tests are reviewed.

Other known boundaries include scalar-string parameter binding (no complete array/object style/explode semantics), no core JSON schema validation or typed-body serialization, and only a supported subset of OpenAPI JSON. The precise tested surface and remaining gaps are maintained in [DOMAIN_GAP_ASSESSMENT.md](DOMAIN_GAP_ASSESSMENT.md).

## FSM lifecycle boundary

`RestFsmExecutor` has an opt-in internal lifecycle model (`Ready → Sending → Completed / Failed / Cancelled`). It is not a durable request history, telemetry store, or public observer API. The executor awaits asynchronous transport work and then updates/destroys its FSM_API handle from the continuation; FSM_API's registry contract is designated-thread confined and has not yet established a supported cross-thread dispatcher or safe off-owner-thread destruction. Keep this path internal/opt-in and do not claim arbitrary async safety until the upstream contract and deterministic completion, failure, cancellation, and destruction tests are in place. See [FSM_REST #23](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/issues/23) and [FSM_API #29](https://github.com/TrentBest/FSM_API/issues/29).

## Verification

The current suite exercises descriptor immutability and validation, URI/path/query construction, malformed headers and cookie names, response-header preservation, content-header handling, cancellation, non-success responses, concurrent sends, disposal ownership, and builder/factory composition. See the exact test inventory and remaining P0/P1 work in [DOMAIN_GAP_ASSESSMENT.md](DOMAIN_GAP_ASSESSMENT.md). Source-integration evidence against FSM_API `development` is not the same as published-package compatibility; the development workflow deliberately separates those lanes.
