# FSM_REST Domain Gap Assessment

**Owner / Workshop moniker:** @TrentBest  
**Assessment scope:** implementation boundaries, exact-head verification, Pages handoff, and lifecycle/payload gaps. Evidence refreshed on `development` (2026-12-12), including source, tests, Pages artifact, CiAi observer, and policy results for the exact current revision.  
**Purpose:** distinguish implemented behavior from missing or unverified domain capability. This is an evidence-based working audit, not a claim of full REST/OpenAPI conformance.

## Executive finding

The core remains a useful and well-tested capability/transport substrate, but the remaining work is not cosmetic: lifecycle safety depends on the FSM_API owner-thread contract, stream/binary payload semantics need an explicit bounded-memory design, and published-package compatibility is still unproven. The current Pages artifact is build-validated but not deployed. The next source work must target independently testable REST contracts without pretending those upstream gates are solved.

## Current exact-head verification — 2026-12-12

The API descriptor identity increment was implemented at [`c11761247bb1069e25269150f2cc170f6066a07b`](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/commit/c11761247bb1069e25269150f2cc170f6066a07b) and is included in the final documentation/evidence head [`042966588e2e15cb606feb9b162dafa990fba3dd`](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/commit/042966588e2e15cb606feb9b162dafa990fba3dd). `RestApiDescriptor` rejects duplicate operation IDs and duplicate exact HTTP method/path pairs, including collection replacement through a record `with` expression. Four regression tests cover these rules.

- [Package FSM REST run #49023642672](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/49023642672) completed successfully at the final head. Its `source-integration` job restored and built the solution against FSM_API and MicroBundleDomain development sources and passed **169/169 tests, 0 failed, 0 skipped**. Documentation contract (24 source companions and 25 UML target pages), architecture boundary, and 187 relative UML links also passed. Package-mode `build-and-test`, the Sith pre-publication gate, and `publish_nuget` were skipped; this is not published-package compatibility evidence.
- [Pages run #49023643057](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/49023643057) built and validated the Pages artifact and uploaded **29,804 bytes** (artifact ID `16637048542`). Its deploy job was skipped. This is artifact validation, not a live Pages deployment.
- [CiAi Commit Evidence run #49023642734](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/49023642734) resolved the exact source-integration run and attempt, built the pinned observer, validated the evidence, and uploaded its JSON/Markdown evidence successfully.
- [Sith Policy run #49023642675](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/49023642675) failed closed because the live branch inventory remains five: `development`, `master`, `chore/net10-dependency-alignment`, `docs/rest-textbook-theory`, and `release-prep/fsm-rest-1.0.0`. These remain owner-controlled reconciliation candidates; no branch was deleted.

StoryBuilder's latest observed development head is [`98a5d49079980eb6d0968d021d38a010bbe2da65`](https://github.com/TrentBest/StoryBuilder/commit/98a5d49079980eb6d0968d021d38a010bbe2da65); the inspected destination-register file records checked revision [`49a30acd95412720aacb7800211bf449e13284db`](https://github.com/TrentBest/StoryBuilder/blob/49a30acd95412720aacb7800211bf449e13284db/site/destinations.json). The `capability-exchange` destination remains **partial**. The exact-head evidence has been handed back through [StoryBuilder issue #21](https://github.com/TrentBest/StoryBuilder/issues/21); no live deployment or route health is claimed.

The historical checkpoints below remain evidence for their named revisions and must not be mistaken for runs against the final head.

## Historical exact-head verification — 2026-12-09

At current development revision `c5f91616a0cfa6c1f5c0f796366790dcd6aa3937`:

- [Package FSM REST run #48264014232](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/48264014232) completed its **source-integration** job successfully against the checked-out FSM_API and MicroBundleDomain development sources. The exact job log reports **165 passed, 0 failed, 0 skipped**. The separate published-package `build-and-test`, Sith publication gate, and `publish_nuget` jobs were skipped on this development push; this is not published-package compatibility evidence.
- [Pages run #48264014665](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/48264014665) successfully assembled, validated, and uploaded the Pages artifact from this exact source revision. Its deployment job was skipped. Artifact validation is not a live Pages deployment.
- [CiAi Commit Evidence run #48264014169](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/48264014169) completed successfully for the exact push evidence.
- Sith Policy remains fail-closed because the live branch inventory contains five branches rather than the required `development` + `master` pair. No branch was deleted by this work.

The previous exact-head evidence below remains historical evidence for its named revisions; it must not be mistaken for a run against the current head.

FSM_REST contains a neutral REST capability core, direct FSM_API lifecycle integration, deterministic request construction, a replaceable transport contract, an HttpClient adapter and builder, and separate HttpClientFactory, OpenAPI, FSM_COS, and GUI integration projects. The core and optional package projects target `.NET 10`. At exact development revision `169a357f42af044aac1f712027a83c276af660a8`, source integration against FSM_API `development` and MicroBundleDomain `development` passed **165/165 tests, 0 failed, 0 skipped** in [Package FSM REST #48263567062](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/48263567062). The exact Pages artifact passed at the same source revision in [Pages #48263567827](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/48263567827); it uploaded a 29,526-byte artifact (SHA-256 `76359587b6331206cef0077b5d84647950a52b0075678bbc19f052a6a81b2a83`) and skipped deployment. [CiAi exact-run observer #48263567761](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/48263567761) resolved the authoritative source run and uploaded evidence successfully. Sith failed closed in [#48263567046](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/48263567046) because five branches remain. The development workflow intentionally skips the published-package lane, so package-mode compatibility with FSM_API `1.0.13` remains unestablished. See [FSM_API Integration Assessment](FSM_API_INTEGRATION_ASSESSMENT.md), [HTTP Ownership and REST Transport Boundaries](HTTP_OWNERSHIP.md), and [issue #23](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/issues/23).

Passing CI proves the current tested behavior, not comprehensive protocol support. The previous **20/20** figure referred to production C# files with companion Markdown pages, not a unit-test count. Documentation coverage and test count are not proxies for domain completeness.

Track implementation work in [issue #15 — Domain completeness backlog](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/issues/15). The existing [issue #13](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/issues/13) remains the focused decision thread for Workshop HTTP ownership and streaming/binary semantics.

## Upstream FSM_API development contract

FSM_REST development targets [FSM_API/development](https://github.com/TrentBest/FSM_API/tree/development), the active source contract for the upcoming FSM_API 2.0 release. The upstream head observed on 2026-12-12 is `db8944eac3066079a7e27547ea4b8b99b28eb6d7` (commit: reconcile atlas layout implementation status). The current `FSM_API/FSM_API.Internal.cs` blob `228410effa5ef785cb7ed05ce91c72ee6e85afa7` still uses a mutable instance list and ordinary `Queue<Action>` for deferred structural work; `FSM_API/FSM_API.Interaction.cs` blob `6a934a568dfdcf2516f66a0cff57803f4acd3804` still performs `TickAll` and drains deferred work from `Update`, while explicit destruction remains synchronous. No supported asynchronous owner-thread dispatcher/step/destroy contract is established by this source recheck. The published FSM_API 1.0.13 package remains a legacy compatibility checkpoint and is not claimed to expose the development `FsmApi` entry point. See [FSM_API Integration Assessment](FSM_API_INTEGRATION_ASSESSMENT.md) for exact workflow evidence and release boundaries.

## Current implementation inventory

| Capability | Current state | Remaining gap / consequence |
|---|---|---|
| API and operation descriptors | Implemented; constructor invariants, immutable collection snapshots, and API-level operation identity are tested | Required method/path/operation identity text is nonblank; descriptor collections are snapshotted and reject null entries. `RestApiDescriptor` now rejects duplicate operation IDs and duplicate exact method/path pairs at construction and on `with`-expression replacement; comparisons preserve case and do not silently normalize caller metadata. Request construction additionally validates HTTP method-token syntax, path safety, supported parameter locations, unique binding names (including case-insensitive header collisions), path-placeholder declarations/bindings, and header/cookie token syntax. Remaining: define equivalent templated-path collision policy; validate response-key grammar and duplicate response declarations. |
| Runtime operation binding | Implemented | Scalar string values only. Missing/null and explicit-empty behavior is deliberate where representable. Typed values and repeated/collection values are not supported by the current dictionary model. |
| Path/query/header/cookie binding | Implemented for scalar strings | Tests cover base-path preservation, path/query escaping including Unicode and delimiters, malformed/non-relative paths, missing/undeclared path placeholders, malformed headers, CR/LF injection, and invalid cookie names. Remaining: URI normalization/canonicalization, encoded-separator policy, duplicate/case-collision precedence, and OpenAPI parameter overrides. Arrays/objects and full style/explode semantics remain unsupported. |
| Request body | Optional text body and content type | No streaming/binary request body, multipart contract, or core typed-body serialization/schema validation. Decide whether reusable extensions belong in optional providers. |
| Transport contract | `IRestTransport.SendAsync` with cancellation | No stream-oriented request/response contract or explicit middleware/interceptor seam. Add only where justified by concrete consumer needs. |
| HttpClient adapter | Implemented through `HttpClientRestTransport`; supports caller-owned clients and controlled handlers | Tests cover repeated response headers (including distinct `Set-Cookie` values), case-insensitive lookup, response/content header combination, content-header routing, custom methods, non-success and no-content responses, large/text bodies, cancellation before send and during body read, concurrent sends, concurrent disposal idempotency, and client/handler ownership. Remaining: redirect/final-URI policy and disposal racing an in-flight send. Keep caller ownership and adapter-owned disposal explicit. |
| Core HTTP builder | Implemented in core | Single-use builder supports builder-owned clients, caller-owned clients, and caller-supplied handlers without adding Microsoft.Extensions dependencies to core. |
| Optional HTTP factory integration | Implemented as a separate packable project | `TheSingularityWorkshop.FSM_Rest.HttpClientFactory` owns named `IHttpClientFactory` and DI registration, depends on core plus `Microsoft.Extensions.Http` 10.0.15, and leaves pooled-handler ownership with the framework factory. |
| Response | Status, reason phrase, headers, text body, and JSON deserialization helper | Tests cover JSON `null`, empty/malformed JSON, non-JSON text, large text, repeated headers, and status preservation. Remaining: streaming/binary bodies, media-type-aware typed results, schema validation, standardized problem-details interpretation, and a reusable typed transport-error model. Decide which belong in core versus adapters. |
| OpenAPI JSON import | Supported subset in optional `TheSingularityWorkshop.FSM_Rest.OpenApi` package | Not full OpenAPI conformance. Need fixture-driven fidelity tests and actionable diagnostics for unsupported constructs. |
| FSM_COS MicroBundle | Optional adapter exposes REST capability | Expand contract tests for identity, operation/provider mapping, metadata preservation, invalid descriptors, and MicroBundle compatibility. |
| GUI adapter | Optional mapping/execution path implemented in a non-packable project | Expand supported-input, missing/invalid-value, collision, execution-failure, result-publication, and metadata tests. Keep renderer and GUI policy outside core. |
| FSM_API lifecycle | Implemented as an opt-in `RestFsmExecutor` path | Current lifecycle is internal: `Ready → Sending → Completed / Failed / Cancelled`. The executor resumes after async transport with `ConfigureAwait(false)` and then steps/destroys the FSM_API handle from that continuation; FSM_API's designated-thread registry contract has no supported cross-thread dispatcher or safe off-owner-thread destruction proof. Keep the lifecycle internal/opt-in until the upstream owner-thread contract and deterministic completion/failure/cancellation/destruction tests exist; see [issue #23](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/issues/23). |
| Foundry / workflow boundary | FSM_REST is a capability and transport substrate | Verify host integration while keeping workflow sequencing/outcomes owned by Foundry; see [issue #12](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/issues/12). |
| Package/release compatibility | Packable projects target `net10.0`; Pages artifact build passes | Package-mode build is currently blocked by FSM_API source/package API drift. Re-establish source/package parity and pass exact-head package consumer, pack, dependency-graph, and optional-package smoke tests before release. No publication is authorized. |

## Domain boundaries to preserve

- Core remains framework-neutral: no FSM_COS, GUI, Unity, or concrete business-service dependency.
- `IRestTransport` remains the one shared runtime transport boundary. The core builder and optional factory are construction helpers, not competing transport abstractions. Microsoft.Extensions.Http remains an optional integration dependency, never a core dependency.
- A descriptor is reusable capability metadata; a binding is one invocation; request construction does not send network traffic.
- A transport reports an observed response. An HTTP non-2xx status is still a response, not automatically a transport exception or workflow failure.
- Authentication, credentials, retries, caching, rate limits, telemetry, service discovery, and server hosting are host/policy or optional-adapter concerns unless a concrete shared contract is justified.
- OpenAPI and future description-format importers stay in provider/adapter packages. Core must not silently imply that unsupported source-format semantics are represented.
- NuGet is code delivery, not a MicroBundle registry. A REST MicroBundle describes a capability; it does not store the remote response dataset.

## Remaining implementation sequence

### P0 — Remaining core correctness and contract proof

1. Continue closing the semantic-validation boundary: API descriptors now reject duplicate operation IDs and exact duplicate method/path pairs, while request factories retain checks for method tokens, path safety, supported parameter locations, duplicate binding names/header case collisions, and declared/bound path placeholders. Define equivalent templated-path collision policy and add response-key grammar/duplicate-response validation.
2. Close remaining request-construction edge cases around URI canonicalization and explicitly document the existing encoded-separator behavior (path parameter slashes are percent-encoded as `%2F`; downstream server decoding remains server-defined). Duplicate binding names and header case collisions are already rejected rather than resolved by precedence. Existing tests also cover base-path joining, Unicode/path/query escaping, malformed relative paths, missing/undeclared placeholders, header injection, invalid cookie names, and unsupported parameter locations.
3. Add explicit redirect/final-URI policy and a deterministic disposal-during-in-flight-send race test. Existing tests already cover repeated response headers (including Set-Cookie), content headers, custom methods, cancellation before/during body reads, concurrent sends, and concurrent idempotent disposal.
4. Keep string-response behavior explicit; add typed/media-aware interpretation or problem-details support only when a concrete consumer contract justifies it. Existing tests cover JSON null/empty/malformed bodies, non-JSON text, and large text preservation.
5. Keep the FSM_API async lifecycle gated on an upstream owner-thread dispatch/step/destroy contract. Do not hide thread-affinity hazards behind local locks or expose the internal executor as arbitrary async-safe.

### P1 — Payload and transport contracts

1. Resolve the streaming/binary design against actual consumer requirements in issue #13: direction, stream ownership/disposal, cancellation, status/headers, partial reads, bounded-memory behavior, and compatibility with the existing string contract.
2. Only after the contract is chosen, add deterministic streaming/binary adapter tests. Do not silently reinterpret `RestRequest.Body` or `RestResponse.Body`.
3. Decide the core/provider boundary for JSON request serialization, typed bodies, multipart/form-data, content negotiation, media-type-aware response handling, and structured transport errors.
4. Preserve the distinction between HTTP error responses and exceptions raised because a request could not be transported.
5. Do not add auth/retry/cache/telemetry middleware merely for breadth; evaluate it when real consumers establish a reusable contract.

### P1 — OpenAPI fidelity and adapter boundaries

1. Add fixture-driven OpenAPI tests for path/operation parameter overrides, missing/invalid/cyclic/local references, external references, security schemes/requirements, request bodies, responses, and unsupported constructs.
2. Verify unsupported arrays/objects, style/explode, server variables, composed schemas, callbacks/webhooks, and security constructs produce actionable warnings or errors rather than implied support.
3. Publish a supported-subset matrix and test package dependency boundaries so format-specific code stays out of core.
4. Test FSM_COS and GUI adapters independently; add Foundry execution-boundary and descriptor serialization/reflection round-trip proofs where actual consumers require them.

### P2 — Release and ecosystem proof

1. Derive supported target frameworks from actual Workshop consumers and test them rather than assuming the current target is sufficient.
2. Add package-content/metadata checks and consumer smoke tests for core and optional packages, including dependency graphs and accidental dependency exclusions.
3. Verify NuGet IDs/versions and source/package API parity before an explicitly authorized release.
4. Keep package packing and auditing in CI; keep publishing gated until explicit owner authorization.
5. Check documentation and examples against source and CI evidence. Mark live-service behavior as unverified unless it was actually exercised.

## Completion evidence

For each capability, record (1) the public contract and invariants, (2) positive/negative/boundary/adversarial tests, (3) deterministic fake versus external-service evidence, (4) known unsupported semantics, and (5) exact commit and CI run. A checkbox is complete only when evidence supports it.

## Previous exact-head validation (2026-12-07)

At FSM_REST development commit `7d4735047a882713e6fdddf0309b3f16bd3b1c97`, the authoritative source-integration job in [Package FSM REST run #47755422551](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/47755422551) checked out FSM_API `development`, built successfully, and passed **153 tests, 0 failed**. The legacy `build-and-test` package lane was **skipped by design** on development; the publication, pack, and Sith pre-publication jobs were also skipped. This is not package-consumer validation and does not erase the previously observed published 1.0.13 API mismatch.

The same exact-head [Pages build #47755422918](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/47755422918) validated local links, fragments, and exchange-console controls, then uploaded the static Pages artifact. The deploy job was skipped; no live Pages deployment occurred.

[CiAi #47755422599](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/47755422599) successfully built its pinned observer, resolved the exact FSM_REST run and attempt, and uploaded JSON/Markdown evidence. This confirms the source-integration lane's exact-head success; it is observer evidence, not release authorization.

[Sith #47755422614](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/47755422614) remains non-compliant: five live branches were observed, including `chore/net10-dependency-alignment`, `docs/rest-textbook-theory`, and `release-prep/fsm-rest-1.0.0`. These remain owner-controlled cleanup candidates; none were deleted.

The next runtime milestone remains the consumer-visible FSM lifecycle in [issue #23](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/issues/23), gated by FSM_API's registry and lifecycle safety contract. Do not add a duplicate FSM engine or claim consumer-visible lifecycle support before that contract is implemented and tested.

No package publication, Pages deployment, merge, tag, or branch deletion is authorized.


## Latest exact-head validation (2026-12-08)

At FSM_REST development commit `f28604af7a4e837543be431d8bde7c0261a2e68b`, source integration passed in [Package FSM REST #47954576285](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/47954576285): build succeeded with zero errors and **155 tests passed, 0 failed, 0 skipped**. Documentation contract validation checked 24 source companions and 25 UML target pages; architecture boundaries passed; REST contract diagram anchors passed; UML validation checked 187 relative Markdown links and image paths. Two non-blocking CS1591 warnings remain in the separately checked-out MicroBundleDomain source for public constructor XML comments. FSM_REST's obsolete unpinned-request factory warning was removed by preserving dependency version pins in RestMicroBundle.

The exact-head [Pages build #47954577031](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/47954577031) passed static assembly, link/fragment/control validation, and artifact upload. Deployment was skipped; no live Pages deployment occurred. [CiAi #47954577136](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/47954577136) passed its exact-run observation and uploaded JSON/Markdown evidence. [Sith #47954576294](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/47954576294) remains non-compliant because five live branches exist. The extra branches remain owner-controlled manual cleanup candidates and were not deleted.

The new REST-to-MicroBundle adapter tests prove that exact dependency versions are preserved and legacy unpinned declarations remain unpinned rather than receiving an invented version. This does not imply that an unpinned dependency can be published in an immutable dependency closure.

The legacy package-mode lane remains skipped by design on `development`; the historical published FSM_API 1.0.13 API mismatch remains a release-boundary concern. No merge, release, package publication, Pages deployment, tag, or branch deletion was performed.


## Latest exact-head validation — request-body contract (2026-12-08)

At FSM_REST development commit `b49d8f5a397dbabb6d0a4535bc08c41d09d32ded`, the core request factory now enforces declared request-body requiredness and media-type compatibility. Null is absence; an empty string is an explicitly supplied body. A declared media-type list is checked against the effective content type, using `application/json` when the caller omits it to match the built-in HTTP transport. Exact media types and `type/*` / `*/*` wildcards are supported. Explicit content types are syntax-checked even when no allowlist is declared. Operations without a body descriptor retain opaque-body compatibility; schema validation and serialization are not implied.

The new `RestRequestBodyContractTests` cover required-body rejection, explicit empty bodies, JSON default behavior, case-insensitive media types with parameters, wildcards, unsupported/malformed media types, content type without body, and compatibility for operations without a body descriptor.

Exact-head evidence:
- [Source-integrated build and tests #47970547455](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/47970547455): build succeeded; 165 passed, 0 failed, 0 skipped.
- Documentation contract checked 24 source companions and 25 UML target pages; architecture boundaries passed; 187 relative Markdown links and image paths passed.
- [Pages artifact #47970547890](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/47970547890): static assembly, validation, and upload passed; deploy skipped.
- [CiAi #47970547463](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/47970547463): exact-run observer passed and uploaded JSON/Markdown evidence.
- The only remaining build warnings are two CS1591 constructor comments in the separately checked-out MicroBundleDomain source. FSM_REST's own nullable warnings were removed in the final code checkpoint.

This closes the request-body construction gap only. Streaming/binary payloads, schema validation/serialization, full OpenAPI fidelity, and consumer-visible FSM lifecycle remain open work. Sith remains fail-closed because five live branches exist rather than exactly `development` and `master`; no branch was deleted. No merge, publication, tag, or deployment occurred.


## Documentation and visitor evidence reconciliation (2026-12-08)

The request-body implementation checkpoint `b49d8f5a397dbabb6d0a4535bc08c41d09d32ded` is included in the current development revision; the exact revision is recorded in the Pages build-info artifact. The exact-head source-integration run [#47981518813](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/47981518813) passed 165 tests; the Pages artifact [#47981519014](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/47981519014) and CiAi observer [#47981518720](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/47981518720) passed. Sith [#47981518945](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/47981518945) remains fail-closed on five branches. The visitor-facing Evidence Bench and Factory companion now distinguish the implementation checkpoint from the final docs/site head and point to the latest exact-head evidence. Pages deployment remains skipped; no package publication or branch cleanup occurred.


## Exact-head domain and package metadata reconciliation — 2026-12-08

At development revision `0523c85a8b665d553aa354dcb032cfd1094e4e79`, the domain contract now explicitly records FSM_API as a direct core dependency for the opt-in REST lifecycle and distinguishes FSM_API engine ownership from FSM_REST lifecycle mapping. The core package description was also corrected to describe the implemented FSM_API-governed execution path rather than call the entire package framework-agnostic. These are documentation/metadata alignment changes; they do not claim a new runtime lifecycle capability.

Exact-head evidence for that revision:
- [Source integration — Package FSM REST #48007551073](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/48007551073): build succeeded; **165 passed, 0 failed, 0 skipped**. The only warnings are two CS1591 constructor-comment warnings in the separately checked-out MicroBundleDomain dependency.
- [Pages artifact #48007551715](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/48007551715): static exhibit assembled, validated, and uploaded; deployment skipped.
- [CiAi exact-run observer #48007550931](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/48007550931): observer completed successfully and uploaded JSON/Markdown provenance.
- [Sith Policy #48007551014](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/48007551014): failed closed because five branches remain instead of exactly `development` and `master`.

### Lifecycle safety finding — upstream contract required

A closer review of `RestFsmExecutor.SendAsync` shows that it creates an FSM_API handle, awaits transport with `ConfigureAwait(false)`, and then calls `handle.Update` and `DestroyInstance` from the asynchronous continuation. FSM_API's current documented registry contract confines registry operations to its designated update thread; its deferred structural queue is not a cross-thread dispatcher, and `DestroyInstance` mutates the instance list synchronously. Therefore, the current async executor has not demonstrated that its post-await FSM_API operations run on the required owner thread. This is now explicitly tracked in [FSM_REST issue #23](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/issues/23) and cross-linked in [FSM_API issue #29](https://github.com/TrentBest/FSM_API/issues/29).

Do not expose a consumer-visible lifecycle handle/observer or claim arbitrary asynchronous lifecycle safety until FSM_API defines and tests a supported owner-thread dispatch/step/destroy contract and FSM_REST validates success, failure, cancellation, and cleanup against it. Do not mask the issue with a local lock, suppress cleanup failures, or introduce a second state machine. No upstream FSM_API runtime change is claimed.

The static Capability Exchange may continue to illustrate the intended lifecycle progression, but it must label that progression as a teaching model rather than a captured runtime trace. Package-mode compatibility remains a separate gate: the development workflow skips the legacy package lane, and published FSM_API 1.0.13 is not claimed compatible with the development FsmApi surface. No package publication, deployment, merge, tag, or branch deletion occurred.


## Latest exact-head validation — 2026-12-08 (FSM_REST `b1ca3f54ec4b1e7603299f07441fb4364faa6919`)

This section supersedes earlier workflow-status snapshots above for the current development head. It does not change the runtime capability inventory or imply package readiness.

- [Source integration — Package FSM REST #48007845014](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/48007845014): completed successfully; **165 passed, 0 failed, 0 skipped**. This is the source-integrated development lane against FSM_API/development, not a published-package consumer build.
- [Pages artifact #48007846267](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/48007846267): completed successfully; static experience assembly and validation passed and the artifact was uploaded. Deployment was skipped; this is not a live Pages deployment.
- [CiAi exact-run observer #48007845044](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/48007845044): completed successfully and uploaded exact-run evidence.
- [Sith Policy #48007844986](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/48007844986): failed closed because the repository still has five branches rather than exactly `development` and `master`: `chore/net10-dependency-alignment`, `docs/rest-textbook-theory`, and `release-prep/fsm-rest-1.0.0` remain alongside the two policy branches. These are owner-controlled reconciliation/deletion candidates; none were deleted.
- The package workflow's successful overall conclusion must not be read as package-mode success: on `development`, package-mode build/publication jobs are skipped by design. Published FSM_API `1.0.13` compatibility with the development `FsmApi` API remains unproven and is not claimed.

### Upstream lifecycle gate remains open

The latest available FSM_API #29 audit comment is still the 2026-12-08 owner-thread contract assessment. It establishes that the registry is confined to the designated update thread, `MoveInstance` defers structural mutation, `DestroyInstance` mutates synchronously, and the deferred queue is not a cross-thread dispatcher. The issue does not yet document a supported asynchronous owner-thread dispatch/step/destroy API or a completed deterministic regression fix.

FSM_REST therefore continues to keep its FSM lifecycle executor private and opt-in. Do not expose a consumer-visible lifecycle observer, claim arbitrary asynchronous caller safety, or represent the static Evidence Bench progression as a captured runtime trace until the upstream contract is implemented and consumer tests prove it. FSM_API owns registry/threading semantics; FSM_REST owns REST-specific lifecycle mapping. No local lock, swallowed cleanup exception, or duplicate FSM engine is an acceptable substitute.

The StoryBuilder roster was refreshed to the same FSM_REST head and exact evidence in its current development source. Its latest Pages and .NET workflows are still running/queued at the time of this assessment; the StoryBuilder Sith check has failed closed on its own branch inventory. The FSM_REST visitor route remains the Capability Exchange → Operation Instrument → Exchange Cycle → Provider Hall → Evidence Bench → StoryBuilder handoff. This is a static, offline teaching experience; no live service call, public Pages deployment, or runtime FSM telemetry is implied.

No merge, package publication, release/tag, Pages deployment, or branch deletion was performed.

## Upstream FSM_API owner-thread recheck — 2026-12-12

Rechecked the live FSM_API `development` source at [`db8944eac3066079a7e27547ea4b8b99b28eb6d7`](https://github.com/TrentBest/FSM_API/commit/db8944eac3066079a7e27547ea4b8b99b28eb6d7). The relevant source blobs are `FSM_API/FSM_API.Internal.cs` (`228410effa5ef785cb7ed05ce91c72ee6e85afa7`) and `FSM_API/FSM_API.Interaction.cs` (`6a934a568dfdcf2516f66a0cff57803f4acd3804`).

- The registry still stores live handles in mutable `List<FSMHandle>` collections.
- `DestroyInstance` removes the handle from the list and calls handle teardown synchronously; it does not marshal destruction to an owner-thread dispatcher.
- Deferred structural modifications still use an ordinary `Queue<Action>` with direct enqueue/dequeue; no thread-safe cross-thread dispatch contract is documented.
- `Interaction.Update` still calls `TickAll` and then `ProcessDeferredModifications`; this does not establish that an arbitrary async continuation may safely step or destroy a handle.
- No supported asynchronous owner-thread dispatch/step/destroy API or deterministic regression proof was found in this exact source review.

This is a source recheck, not a claim that the historical list-removal failure's trigger has been proven. FSM_REST must continue to avoid stepping or destroying the FSM_API handle from an arbitrary post-await continuation. Keep the lifecycle private and opt-in; do not substitute a local lock, duplicate lifecycle engine, or suppressed cleanup exception.

The current FSM_REST branch inventory remains exactly five: `development`, `master`, `chore/net10-dependency-alignment`, `docs/rest-textbook-theory`, and `release-prep/fsm-rest-1.0.0`. [Sith run #49023422498](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/49023422498) confirms the policy remains fail-closed. No branch was deleted.

No merge, package publication, release/tag, Pages deployment, or branch deletion was performed.


## Response descriptor identity invariant — 2026-12-12

The operation-level response collection now rejects duplicate status-code keys using ordinal, case-insensitive comparison. The invariant is applied both during construction and when a record `with` expression replaces `Responses`; distinct keys remain in their original supplied form and order. This prevents ambiguous response lookup metadata without silently normalizing provider-supplied keys.

The invariant deliberately does not claim format-specific response-key grammar validation or runtime response-schema validation. OpenAPI importer fixture coverage, unsupported response constructs, and runtime response-body validation remain separate domain gaps. Exact-head CI evidence is required before treating this implementation slice as verified.

## Exact implementation checkpoint — response identity validation (2026-12-12)

Development commit [`95b974f0d841cb35fd5edd5a8607030545b14deb`](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/commit/95b974f0d841cb35fd5edd5a8607030545b14deb) adds operation-level response status-key uniqueness. Duplicate keys are rejected with ordinal, case-insensitive comparison both in the constructor and in a record `with` replacement. Four regression tests cover exact duplicates, case variants, replacement revalidation, and preservation of distinct status keys.

Exact-head workflow evidence:
- [Package FSM REST #49045640573](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/49045640573): source-integration build and tests passed; **174 passed, 0 failed, 0 skipped**. Documentation contract passed (24 source companion documents and 25 UML target pages); architecture boundary check passed; 187 relative UML links/image paths validated.
- [Pages #49045640747](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/49045640747): artifact assembly/validation passed; artifact 16647570043, 29,819 bytes, SHA-256 `188965d9feee5224ba422af9bc0e75bd110b6cb6862be4668f0757d8532b1178`. Deployment was skipped.
- [Sith #49045640545](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/49045640545): failed closed because five branches remain.
- Package-mode `build-and-test`, the pre-publication gate, and `publish_nuget` were skipped. This does not establish compatibility with published FSM_API 1.0.13.

The change deliberately does not validate format-specific response-key grammar, OpenAPI response-reference fidelity, or runtime bodies against response schemas. These remain separate gaps.


## OpenAPI response-key boundary — 2026-12-12

The optional OpenAPI JSON importer now validates response-object keys at the format boundary before mapping them into neutral descriptors. It accepts exact three-digit HTTP status codes in the 100-599 range, 1XX-5XX range keys, and lowercase default. Malformed/out-of-range keys are skipped with a fidelity warning. Duplicate keys are also skipped with a warning instead of causing the entire document import to fail. The core RestResponseDescriptor remains format-neutral and retains the operation-level duplicate-key invariant.

Fixture coverage includes valid exact/range/default keys, malformed and out-of-range keys, and duplicate JSON properties. This does not add full OpenAPI validation or schema fidelity; external references, security, composed schemas, and other unsupported constructs remain separate gaps. Exact-head evidence at implementation commit `9d07cd34fc9677cf41082d880de271947325f6fd`: source integration passed 177/177 tests in [run #49045933627](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/49045933627), Pages artifact validation passed in [run #49045933934](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/49045933934), and CiAi exact-run evidence passed in [run #49045933535](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/49045933535). Pages deployment was skipped; Sith remains blocked by five branches in [run #49045933552](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/49045933552).


## OpenAPI nested schema fidelity — exact implementation checkpoint

At development commit [`673f2e75884864b1996b1c8fb71a70a3eab2b4b5`](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/commit/673f2e75884864b1996b1c8fb71a70a3eab2b4b5), the optional OpenAPI importer recursively inspects request, response, and parameter schemas. It emits fidelity warnings for nested references, composition, object/array structures, and validation keywords that the neutral scalar type/format descriptors cannot preserve. Two regression tests verify nested-reference/composition warnings and the warning-free simple scalar path. This is warning/reporting only: it does not resolve nested external references, implement JSON Schema validation, or claim full OpenAPI conformance.

- [Package FSM REST #49074134833](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/49074134833): exact-head source integration passed **179/179 tests, 0 failed, 0 skipped** against FSM_API and MicroBundleDomain development sources. Documentation contract passed (24 source companions, 25 UML target pages), architecture boundary passed, and 187 relative UML links/image paths were validated. Package-mode build and publication jobs were skipped; no published-package compatibility is claimed.
- [Pages #49074135161](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/49074135161): artifact assembly/validation passed and uploaded artifact **16659321772**, 29,978 bytes, SHA-256 `f56eddcc23752c033e67d1d077f704e9e7f1d46c382e221ea3d2ad181901f263`. Deployment was skipped; this is not a live Pages deployment.
- [CiAi #49074134803](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/49074134803): exact-run observer is still running at the time of this documentation refresh.
- [Sith #49074134861](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/49074134861): failed closed because five branches remain instead of the required `development` + `master` pair. No branch was deleted.

The Capability Exchange remains a 2D/static teaching destination and does not yet satisfy StoryBuilder's spatial 3D baseline. Readiness remains partial pending the spatial implementation, authorized Pages deployment, and independent live-route verification.
