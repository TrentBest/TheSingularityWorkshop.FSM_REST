# FSM_API Integration Assessment

**Owner / Workshop moniker:** @TrentBest  
**Scope:** FSM_REST development source against `FSM_API/development` (the upcoming 2.0 API); published 1.0.13 is retained only as a legacy compatibility checkpoint  
**Status:** Evidence-based design assessment; proposed consumer-facing improvements are not yet implemented.

## Executive finding

FSM_REST is intentionally coupled to FSM_API. That coupling should be a product advantage: REST invocations should be able to participate in the Workshop's state-machine model without requiring every consumer to hand-build the same lifecycle logic.

Alpha 5 establishes the first real integration through `RestFsmExecutor`. It registers a shared FSM definition in the `FSM_REST` processing group and records `Ready → Sending → Completed/Failed/Cancelled`. It correctly treats an HTTP non-2xx response as a completed transport exchange. Direct `IRestTransport.SendAsync` remains available.

The current integration is nevertheless narrow. It uses FSM_API to record internal phase changes, but keeps the `IStateContext` and `FSMHandle` private and returns only `RestResponse`. Consumers cannot observe or extend the lifecycle through the FSM contract. The current state machine therefore adds internal structure, but does not yet expose most of the value that motivated the direct dependency.

## What FSM_API already offers

The active integration target is the `development` branch of FSM_API, whose current source contract is the upcoming 2.0 API. The published 1.0.13 package is not the target for new FSM_REST development. The integration currently relies on these FSM_API capabilities:

- `FsmApi.Create.CreateFiniteStateMachine` and `FSMBuilder` for named reusable definitions, states, transitions, guards, and state actions.
- `IStateContext` for per-instance state data and validity.
- `FSMHandle` for current-state inspection, explicit stepping, forced transitions, reset, and instance identity.
- Processing groups and process-rate control for grouping and scheduling FSM instances.
- `FSM_API.Interaction.Update`, instance destruction, and deferred structural modification.
- Context invalidation during handle destruction, allowing lifecycle cleanup to be represented explicitly.

FSM_REST currently uses the builder, a private context, a handle, manual state stepping, and handle destruction. It does not expose state actions, guards, the handle, context, or processing-group participation as consumer extension points.

## Current implementation observations

### 1. The FSM is a lifecycle recorder, not an async workflow scheduler

The REST transport is asynchronous. FSM_API's state stepping is synchronous. The current separation—await the transport in ordinary async code, then step the FSM at meaningful lifecycle boundaries—is sound. FSM_API should not be made responsible for awaiting HTTP or owning transport policy.

The definition uses process rate `0` (event-driven/manual). Calling `FSMHandle.Update` for each transition is consistent with that model; putting every network operation on a frame/tick loop would add scheduling complexity without improving the transport contract.

### 2. Consumers cannot currently benefit from lifecycle visibility

The private execution context contains only `Name`, `IsValid`, and `TargetState`. The private handle is destroyed before the method returns. There is no consumer callback or result object that exposes the lifecycle state, operation identity, elapsed time, response, or failure.

Consequently, a consumer cannot naturally bind loading indicators, progress views, audit records, workflow guards, or downstream FSM transitions to the REST execution state without wrapping the executor independently.

### 3. FSM stepping failures need stronger verification

`FSMHandle.Update` catches exceptions raised during FSM stepping and reports them through FSM_API rather than rethrowing them. The executor checks that the FSM reached `Sending` and `Completed`, but its failure/cancellation recording path does not verify that the requested terminal state was actually reached.

A transport exception must remain the primary exception. Lifecycle-recording failures should remain secondary, but must be observable and must not silently claim that a terminal transition succeeded.

### 4. Shared definition identity and global registry need explicit protection

The definition name and processing group are fixed strings in a process-wide FSM_API registry. FSM_API's builder can return a builder for an existing definition with the same name/group. The current names are appropriately namespaced, but the collision risk is real: FSM_API's `CreateFiniteStateMachine` returns a builder for an existing name/group, and `FSMBuilder.BuildDefinition` registers the resulting definition under that same key. A collision can therefore replace a shared definition. The integration needs an explicit ownership/compatibility check rather than relying only on a long name.

### 5. Concurrency guarantees are not yet established

The source review confirms a concurrency concern, not just a missing test: FSM_API's `GetOrCreateBucketProcessingGroup` and `Register` directly mutate ordinary `Dictionary` instances, while `CreateInstance`/`DestroyInstance` mutate per-definition `List<FSMHandle>` collections. These operations are not protected by synchronization in the reviewed methods. REST requests can complete on different continuations, so concurrent create/step/destroy activity can overlap. The existing REST concurrency test proves response independence, not registry safety. A lock local to FSM_REST cannot protect the same process-wide registry from other FSM_API consumers; the durable fix belongs in FSM_API's shared registry/lifecycle contract. Until that is addressed or a safe usage boundary is proven, FSM_REST must not claim arbitrary concurrent FSM lifecycle safety. Never hold a registry lock across network I/O.

### 6. Context ownership is correctly per invocation

Each request gets its own context and handle, while the immutable lifecycle definition is shared. This is the right conceptual split: definition is reusable behavior; context is invocation-specific state. The executor should preserve that ownership and ensure every handle is destroyed exactly once, including cancellation and exceptional paths.

## Recommended consumer-facing direction

The goal is not to force every REST consumer to use FSMs. Preserve the simple path:

```csharp
RestResponse response = await transport.SendAsync(request, cancellationToken);
```

Then make the FSM-backed path genuinely useful:

1. **Expose a typed execution lifecycle contract.** Provide a consumer-visible execution object or result that reports the FSM state and invocation data without exposing mutable global FSM internals.
2. **Allow per-invocation lifecycle observation.** Use FSM state actions against the invocation context to notify an optional observer at state entry/exit. Keep observer failures from corrupting transport outcomes; define their error semantics explicitly.
3. **Preserve one authoritative state model.** The public state value should be derived from the FSM handle/context, not maintained as a second independent state machine.
4. **Carry useful invocation context.** At minimum: operation/request identity, start/end timestamps or elapsed duration, response when received, exception when transport fails, and cancellation outcome. Avoid copying credentials or sensitive headers into diagnostic context by default.
5. **Support composition, not policy leakage.** Let a host or higher-level FSM react to REST lifecycle events. Do not move authentication, retries, caching, rate limits, endpoint selection, or business interpretation into the core executor.
6. **Keep async transport ownership outside FSM_API.** FSM_API governs state transitions; the async method owns awaiting, cancellation-token propagation, and transport exception propagation.
7. **Make cleanup and terminal-state evidence testable.** Verify every success/failure/cancellation path reaches the expected FSM state, destroys the handle once, invalidates its context, and preserves the original transport exception if cleanup or observation fails.

A later, carefully designed extension could let advanced consumers supply lifecycle behavior through a dedicated execution policy/observer contract. Avoid accepting arbitrary global FSM definition names or mutating shared definitions per request; FSM_API definitions are registered by name and processing group.

## Work sequence

### P0 — Prove the current integration

- Add tests that observe the actual FSM state reached for success, HTTP non-success, transport exception, requested cancellation, and cancellation not requested by the caller.
- Verify terminal-state transition failures are surfaced as secondary lifecycle failures without replacing the original transport exception.
- Test concurrent creation, state stepping, and destruction of many handles, not merely response independence.
- Verify definition initialization is idempotent and cannot silently adopt or mutate an incompatible pre-existing definition.
- Verify handle cleanup and context invalidation on all paths.

### P1 — Deliver consumer value

- Design the smallest public lifecycle observer/result contract that exposes useful state without leaking FSM_API's process-wide registry.
- Add state-entry hooks through the per-invocation context and define observer exception semantics.
- Include safe execution metadata and timing, with no implicit credential/header capture.
- Add consumer examples for loading/error UI state and for a higher-level FSM reacting to REST execution.

### P2 — Broaden only when consumers need it

- Consider retry attempts as explicit child executions or a higher-level workflow, not hidden transport behavior.
- Consider timeouts/deadlines and streaming/binary payload lifecycles only after their contracts are independently defined.
- Keep FSM_COS, GUI, OpenAPI, and concrete service policy in their existing optional boundaries.

## Architectural decision

**Use FSM_API as the authoritative lifecycle engine for the opt-in FSM-backed REST execution path, not as a mandatory wrapper around every transport call.** The default transport interface remains lightweight and framework-neutral. The FSM-backed path should expose enough lifecycle state and hooks that a Workshop consumer can compose it directly into its own FSM/Experience.

No FSM_API source change is proposed by this assessment. Any needed improvements to FSM_API itself should be justified by a demonstrated cross-consumer limitation and addressed in FSM_API, rather than worked around with reflection or access to internal registries here.


## Current integration evidence (2026-12-06)

The exact-head validation cycle for development commit `dcde9887444e7a254f0d6ade19b46d1b59246967` confirms that the architecture and source/package gap remain distinct:

- [Package FSM REST run #47701325056](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/47701325056): documentation contract, architecture boundaries, REST contract diagram anchors, and UML/link checks passed. The ordinary package-mode build then failed at compile time with four CS0234 errors because published FSM_API `1.0.13` does not expose `TheSingularityWorkshop.FSM_API.FsmApi`.
- The same run's `source-integration` job succeeded against FSM_API `development`: build passed and **153 tests passed, 0 failed**. This is source-consumer evidence only; it does not prove compatibility with the published package.
- [Pages build #47701325387](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/47701325387) succeeded at this exact SHA. Its build job assembled, validated, and uploaded the static artifact. The deploy job was skipped because deployment requires a separate manual dispatch with explicit `deploy=true`; no Pages deployment occurred.
- [Sith Policy run #47701325063](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/47701325063) failed because five branches remain instead of exactly `master` and `development`: `chore/net10-dependency-alignment`, `docs/rest-textbook-theory`, and `release-prep/fsm-rest-1.0.0`, plus the two required branches. Branch deletion remains a maintainer action; none were deleted.
- [CiAi Commit Evidence run #47701325064](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/47701325064) built the pinned observer, resolved the exact required package workflow run/attempt, and uploaded its JSON/Markdown evidence artifact. Its policy evaluation correctly failed closed because the required package workflow concluded unsuccessfully. The observer did not misclassify that failed build as success.
- StoryBuilder [issue #31](https://github.com/TrentBest/StoryBuilder/issues/31) records FSM_REST as **Capability Exchange** in the Repository Experience Roster and Workshop Archive map. This is narrative coordination, not runtime integration evidence.

Upstream source inspection confirms the package mismatch: FSM_API `master`, corresponding to the published `1.0.13` package, exposes the legacy `TheSingularityWorkshop.FSM_API.FSM_API` facade; FSM_API `development` exposes `TheSingularityWorkshop.FSM_API.FsmApi`. Both project files currently declare version `1.0.13`, so equal version labels do not establish source/package API parity. The mismatch is coordinated in [FSM_API issue #50](https://github.com/TrentBest/FSM_API/issues/50); FSM_API registry lifecycle concerns remain tracked in [#29](https://github.com/TrentBest/FSM_API/issues/29) and [#30](https://github.com/TrentBest/FSM_API/issues/30).

Do not solve this by reverting FSM_REST to an obsolete API shape, claiming the source-integration job is a package-consumer proof, or inventing an unpublished dependency version. Coordinate the compatible public contract and version through FSM_API's own release gates, then validate both source and package modes against the same FSM_REST commit.

The FSM lifecycle is also not yet a complete consumer-facing feature: `RestFsmExecutor` keeps its context and handle private and returns only `RestResponse`. The next domain step is tracked in [FSM_REST issue #23](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/issues/23): expose useful per-invocation lifecycle observation while preserving FSM_API as the authoritative state engine, safe cleanup, and transport exception semantics. The current source integration passes its tests, but those tests do not prove process-wide FSM_API registry thread-safety, lifecycle fault injection, or consumer-visible composition.

FSM_REST remains **not ready for publication**. No NuGet package was published, no Pages deployment was authorized, and no branch was deleted.


## Active development target (2026-12-07)

**Authoritative upstream:** [FSM_API `development`](https://github.com/TrentBest/FSM_API/tree/development), observed at `db8944eac3066079a7e27547ea4b8b99b28eb6d7` during the 2026-12-12 recheck. This is the upcoming FSM_API 2.0 development contract. FSM_REST's source-integration workflow explicitly checks out this branch; it must remain the default integration lane while both repositories are actively developing.

The distinction is intentional:

- **Development source lane:** compile and test FSM_REST against the current FSM_API `development` source. This is the authoritative signal for ongoing implementation work.
- **Published-package lane:** validate the currently published FSM_API 1.0.13 package only as a legacy compatibility checkpoint. Its old `TheSingularityWorkshop.FSM_API.FSM_API` surface does not satisfy the `FsmApi` references used by FSM_REST's current integration.
- **Release boundary:** do not invent a package version, downgrade FSM_REST to the legacy facade, or publish either repository to make the lanes appear green. Package compatibility must be re-established against an explicitly authorized FSM_API 2.0 release candidate and the corresponding versioned package.

### FSM_API owner-thread source recheck — 2026-12-12

The latest inspected FSM_API `development` head is [`db8944eac3066079a7e27547ea4b8b99b28eb6d7`](https://github.com/TrentBest/FSM_API/commit/db8944eac3066079a7e27547ea4b8b99b28eb6d7). In this revision, `FSM_API.Internal` still keeps mutable instance lists and an ordinary `Queue<Action>`; explicit destruction still mutates the instance list and invokes teardown synchronously, while `Interaction.Update` ticks and drains deferred work. The inspected blobs are `FSM_API.Internal.cs` (`228410effa5ef785cb7ed05ce91c72ee6e85afa7`) and `FSM_API.Interaction.cs` (`6a934a568dfdcf2516f66a0cff57803f4acd3804`). No cross-thread owner-thread dispatcher/step/destroy contract is established by this recheck. The FSM_REST executor therefore remains private and opt-in; no local lock or duplicate lifecycle engine is introduced.

### Latest exact-head evidence

FSM_REST development commit `0af41da4172f956b6a2c4658c0078dde42a3ff5e` was validated by [Package FSM REST run #47727559896](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/47727559896):

- `source-integration` checked out FSM_API `development`, built successfully, and passed **153 tests, 0 failed**.
- The legacy package-mode build failed with four CS0234 errors because the published 1.0.13 package does not contain the 2.0 `FsmApi` namespace.
- The failure is a package/source compatibility gap, not evidence that the current source integration failed.
- The same exact-head [Pages artifact build #47727560102](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/47727560102) passed its static assembly, validation, and artifact upload. Deployment remained skipped by its manual gate.
- [CiAi evidence #47727559868](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/47727559868) correctly failed closed because its required legacy package workflow failed; the observer artifact was still uploaded.
- [Sith policy #47727559921](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/47727559921) still reports the five-branch inventory. The three non-policy branches remain maintainer cleanup candidates; no branch was deleted.

The build workflow is being adjusted so routine `development` pushes use the source-integration lane as the active build/test contract, while the legacy package-validation lane remains available on `master` and for explicit publication attempts. This prevents a known-unpublished 2.0 package from being treated as a prerequisite for ordinary development without weakening the publication gate.

The next implementation milestone remains the consumer-visible lifecycle contract tracked in [FSM_REST issue #23](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/issues/23), gated by FSM_API's registry safety and lifecycle guarantees. Do not duplicate the FSM engine or lifecycle state in FSM_REST.


## Previous exact-head validation (2026-12-07)

FSM_REST development commit `7d4735047a882713e6fdddf0309b3f16bd3b1c97` has a completed exact-head validation cycle:

- [Package FSM REST #47755422551](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/47755422551): `source-integration` checked out FSM_API `development`, built successfully, and passed **153 tests, 0 failed**. The legacy package-mode `build-and-test` job was skipped by design on `development`; no package compatibility pass is claimed.
- The same workflow skipped its publication and pre-publication policy jobs. No NuGet package was packed or published.
- [Pages build #47755422918](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/47755422918) passed static site assembly, local link/fragment validation, exchange-console control validation, and artifact upload. Its deploy job was skipped; no live Pages deployment occurred.
- [CiAi #47755422599](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/47755422599) built the pinned observer, resolved the exact successful source-integration workflow run/attempt, and uploaded its JSON/Markdown evidence artifact. Observer success is not a release or deployment approval.
- [Sith #47755422614](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/47755422614) failed closed because five live branches remain instead of exactly `development` and `master`. The three extra branches are listed in the branch reconciliation ledger and remain untouched.

The earlier package-mode failure against published FSM_API 1.0.13 remains valid historical evidence of source/package API drift. The current development workflow intentionally does not rerun that legacy package lane on each development push. The next technical gate is still FSM_API registry/lifecycle safety before FSM_REST exposes a consumer-visible invocation lifecycle; see [FSM_REST issue #23](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/issues/23).

No merge, release, package publication, Pages deployment, or branch deletion was initiated.


## Latest exact-head validation (2026-12-08)

FSM_REST development commit `f28604af7a4e837543be431d8bde7c0261a2e68b` passed source integration in [run #47954576285](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/47954576285), building against FSM_API `development` and MicroBundleDomain `development`. The run completed with zero build errors and **155/155 tests passing**. Documentation, architecture, REST diagram anchors, and UML links also passed. Two remaining XML-documentation warnings originate in the MicroBundleDomain source checkout; the FSM_REST warning for obsolete unpinned dependency construction is resolved.

The [Pages artifact build #47954577031](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/47954577031) and [CiAi exact-run observer #47954577136](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/47954577136) both passed. Pages deployment remains skipped. [Sith #47954576294](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/47954576294) remains fail-closed because the live repository has five branches rather than exactly `development` and `master`.

The source/package distinction is unchanged: development validates against FSM_API source; published 1.0.13 remains a historical legacy API surface and is not represented as compatible with the upcoming 2.0 facade. No package was packed or published by this development run.


## Latest exact-head validation — FSM_REST request-body increment (2026-12-08)

FSM_REST development commit `b49d8f5a397dbabb6d0a4535bc08c41d09d32ded` passed the source-integration lane against FSM_API `development` and MicroBundleDomain `development`: build succeeded and **165/165 tests passed** in [Package FSM REST #47970547455](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/47970547455). The request-body validation change is confined to REST request construction and does not alter FSM_API ownership, registry behavior, or the still-gated consumer-visible lifecycle contract in [FSM_REST issue #23](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/issues/23).

The exact-head [Pages artifact #47970547890](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/47970547890) and [CiAi observer #47970547463](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/47970547463) passed. Pages deployment remains skipped. Sith [#47970547431](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/47970547431) remains fail-closed because five branches are present. Two remaining CS1591 warnings originate in MicroBundleDomain constructor documentation; FSM_REST itself has no nullable warnings in this run.
