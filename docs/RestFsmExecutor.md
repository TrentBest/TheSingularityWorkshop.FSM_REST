# RestFsmExecutor

**Owner / author:** Trent Best  
**Purpose:** Execute one REST request while using FSM_API to model that invocation's transport lifecycle.  
**Evidence:** Source-checked against `src/FSM_REST/RestFsmExecutor.cs` on `development`; CI evidence is recorded below.  
**Related:** [Architecture contract](ARCHITECTURE.md) · [FSM_API integration assessment](FSM_API_INTEGRATION_ASSESSMENT.md) · [Consumer lifecycle work](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/issues/23) · [Gallery](../Gallery.md) · [UML and use cases](UML/RestFsmExecutor.UML.md)

## What it does

`RestFsmExecutor.SendAsync` is the opt-in FSM-governed alternative to calling `IRestTransport.SendAsync` directly. It creates a distinct FSM_API instance for each invocation, moves that instance through the transport lifecycle, returns the received `RestResponse`, and destroys the instance in a `finally` block.

The reusable definition is registered once by the class's static initializer. Each request gets its own `ExecutionContext` and instance handle; concurrent invocations therefore do not share the per-request target state. This does not by itself establish thread-safety of FSM_API's process-wide registries.

## Lifecycle

```mermaid
stateDiagram-v2
    [*] --> Ready
    Ready --> Sending: request begins
    Sending --> Completed: transport returns response
    Sending --> Failed: transport throws
    Sending --> Cancelled: requested cancellation throws
    Completed --> [*]: instance destroyed
    Failed --> [*]: instance destroyed
    Cancelled --> [*]: instance destroyed
```

The current implementation advances the FSM by updating the invocation context's `TargetState` and calling `handle.Update(ProcessingGroup)`. It checks that the handle reached `Sending` and `Completed`; a mismatch raises `InvalidOperationException`. The FSM definition's transition guards compare the requested target state with the transition destination.

## Important semantic boundary

- **Completed means the transport returned a response.** An HTTP 404 or 500 is not automatically an FSM failure; inspect `RestResponse.IsSuccessStatusCode` and the response content separately.
- **Failed means transport/execution threw an exception** on the normal send path.
- **Cancelled means an `OperationCanceledException` occurred while the supplied cancellation token was requested.** An unrelated cancellation exception follows the general failure path.
- If recording `Failed` or `Cancelled` throws, the secondary exception is attached to the original exception's `Data` under `FSM_REST.LifecycleRecordingException` when possible; the original remains the one rethrown. If `DestroyInstance` throws while another exception is propagating, the cleanup exception is attached separately under `FSM_REST.CleanupException`. Separate keys prevent cleanup from overwriting a lifecycle-recording exception. If cleanup alone fails after an otherwise successful operation, that cleanup exception surfaces.
- The instance is destroyed in `finally`; the state is an execution lifecycle, not a durable request history or telemetry store.
- The static FSM definition and processing group are registered by the class initializer. This is source behavior, not a claim about cross-process persistence.

## Thread-affinity and safety gate

The transport call is asynchronous and the implementation awaits it with `ConfigureAwait(false)`. The continuation that resumes afterward is therefore not guaranteed to be the thread that owns the FSM_API registry. The current code then calls `handle.Update(ProcessingGroup)` and, in `finally`, `DestroyInstance(handle)` from that continuation. FSM_API's current registry/instance contract is designated-thread confined; it has not yet supplied a supported cross-thread dispatcher or safe off-owner-thread stepping/destruction contract. The existing overlap test proves response independence for two calls, not safety of shared FSM_API registries.

Consequently, this executor remains an **opt-in internal lifecycle path, not a supported arbitrary-async/concurrent consumer contract**. Direct `IRestTransport.SendAsync` remains the ordinary transport path. Do not add local locks around FSM_API registries, do not claim thread safety based on isolated response tests, and do not expose a public lifecycle observer until the upstream owner-thread contract and deterministic completion, failure, requested/unrequested cancellation, and destruction tests are established. Track the dependency in [FSM_REST #23](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/issues/23), [FSM_API #29](https://github.com/TrentBest/FSM_API/issues/29), and [FSM_API #30](https://github.com/TrentBest/FSM_API/issues/30).

## Usage

```csharp
using var client = new HttpClient();
IRestTransport transport = new HttpClientRestTransport(client);

RestResponse response = await RestFsmExecutor.SendAsync(
    request,
    transport,
    cancellationToken);

if (!response.IsSuccessStatusCode)
{
    // HTTP status is a response-level result, not a transport exception.
}
```

The caller must supply an already constructed `RestRequest` and an `IRestTransport`.

## Verification evidence and limits

The current test source contains five focused cases: a non-success HTTP response (404), transport exception propagation, caller-requested cancellation, an unsolicited `OperationCanceledException`, and two overlapping invocations that must return their own responses.

These tests passed as part of the source-integration job for FSM_REST commit `59822807787f8cc58ac93c32ab2b829177200da9` in [Package FSM REST run #47465249241](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/47465249241). That job restored, built, and tested against FSM_API `development` and MicroBundleDomain `development`.

The separate package-mode build in the same workflow failed because the published FSM_API `1.0.13` package does not contain `TheSingularityWorkshop.FSM_API.FsmApi`, which the current source references. Upstream `master` still exposes the legacy `FSM_API` facade while upstream `development` exposes `FsmApi`; both currently declare `1.0.13`. This is a source/package API-parity gap, not evidence that source integration failed. No NuGet publication occurred.

Remaining verification includes explicit cleanup assertions after successful and exceptional paths, plus deterministic tests for terminal-state recording and destruction failures if the FSM_API surface permits those failures to be injected without adding test-only production seams. The existing concurrency test proves response independence for two overlapping calls; it does **not** prove thread-safety of FSM_API's shared registry and handle collections. Do not claim arbitrary concurrent FSM lifecycle safety until that upstream concern is resolved or bounded.

## Dependencies

In ordinary package mode, `TheSingularityWorkshop.FSM_Rest` currently references the published `TheSingularityWorkshop.FSM_API` package version `1.0.13`. With `WorkshopUseRepositorySources=true`, the project instead references the sibling FSM_API development project. FSM_API owns the state-machine definition and instance lifecycle primitives; FSM_REST owns the REST-specific state names and the decision about what transport outcomes mean. FSM_REST core does not depend on FSM_COS.
