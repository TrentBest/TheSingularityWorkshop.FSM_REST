# FSM_REST Pages Experience

**Destination:** FSM_REST Capability Exchange  
**Owner:** TheSingularityWorkshop.FSM_REST  
**Branch:** `development`  
**Shared narrative coordination:** [StoryBuilder #21](https://github.com/TrentBest/StoryBuilder/issues/21)  
**StoryBuilder Pages contract:** [StoryBuilder #17](https://github.com/TrentBest/StoryBuilder/issues/17)

## Purpose

The Pages site is an explorable technical introduction to FSM_REST, not a replacement for the repository's API documentation. It should make the capability model tangible while preserving a clear path to source, tests, package metadata, and exact CI evidence.

StoryBuilder coordinates the Workshop visitor journey and authored narrative context. FSM_REST remains authoritative for REST descriptors, request construction, transport, response semantics, adapters, tests, package boundaries, and implementation limitations.

## Visitor route

1. **Capability Exchange entrance** — identify the reusable remote-capability boundary and choose a technical station.
2. **Operation Lab** — follow a source-grounded deterministic C# example: descriptor → binding → request → transport → response.
3. **Provider Hall** — inspect optional package boundaries and the two-provider StorefrontComparison sample.
4. **StoryBuilder handoff** — distinguish the real build record from fictional canon and follow the shared Workshop navigation.

The station pages use ordinary links and fragment navigation, require no JavaScript, remain readable with motion reduced, and adapt to narrow viewports. The layout is intended to feel like entering an instrument rather than reading a long README page.

## Evidence labels and truth boundaries

- The Operation Lab is a **source-checked illustrative walkthrough** of `samples/RestCapabilityDemo/Program.cs`. Its fixed request and response values are derived from the checked-in controlled handler. It is not a captured production trace, a live .NET process, or a third-party API call.
- The Provider Hall package map reflects the current project files and [architecture contract](ARCHITECTURE.md). Four projects are packable NuGet artifacts; the GUI adapter is a non-packable project.
- StorefrontComparison defaults to deterministic in-memory transports. Its optional Fred Meyer/Kroger path is read-only and requires credentials from a registered developer application. Walmart's shopper API access is not represented as generally available. The sample does not submit orders, payments, or cart writes.
- AnyApp and SingularityWarehouse are candidate adoption evaluations, not completed FSM_REST integrations.
- A Pages artifact proves that the static site was assembled and validated. It does not prove package compatibility, domain correctness, live-service availability, or a completed consumer integration.

## Deployment and provenance

`.github/workflows/pages.yml` follows the shared CiAi publication boundary:

- Pushes and pull requests targeting `development` assemble, validate, and upload the Pages artifact only.
- Validation checks required station pages, shared styles, local links, and local HTML fragments.
- The build writes `site/build-info.json` with repository, source ref, exact SHA, workflow, run ID, attempt, and run URL. The entrance also links its displayed source SHA and build run.
- Actual publication is a separate `workflow_dispatch` on `development` with the required boolean input `deploy=true`.
- The deploy job calls the pinned CiAi reusable workflow at `1f47f5b2a3e806ba0ab70fcc2d5ca53e48bdabdf`.

An ordinary push must never deploy. A successful artifact build and a Pages deployment are separate outcomes. No automatic publication is implied by a green build.

## Technical boundaries shown on the site

FSM_REST owns reusable operation/parameter/body/response descriptors, invocation binding, deterministic request construction, the `IRestTransport` contract, the default `HttpClientRestTransport` adapter, response status/header/text handling, and optional FSM_API lifecycle tracking.

Optional integrations remain optional: HttpClientFactory/DI, OpenAPI import, FSM_COS composition, and GUI mapping. The OpenAPI importer supports an initial OpenAPI 3.x JSON subset, not full OpenAPI conformance.

Hosts and domain providers retain credentials, authentication/authorization policy, retries, caching, rate limits, telemetry, application-specific models, and interpretation. A non-2xx HTTP response can still be a completed transport exchange. The current text-oriented body model must not be presented as a general binary or streaming transport contract.

## Source of truth

- [FSM_REST source](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/tree/development)
- [Architecture contract](ARCHITECTURE.md)
- [Consumer guide](CONSUMING.md)
- [Deterministic operation sample](../samples/RestCapabilityDemo/Program.md)
- [Storefront composition sample](../samples/StorefrontComparison/README.md)
- [FSM lifecycle semantics](RestFsmExecutor.md)
- [Domain completeness backlog](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/issues/15)
- [StoryBuilder ecosystem coordination](https://github.com/TrentBest/StoryBuilder/issues/21)
