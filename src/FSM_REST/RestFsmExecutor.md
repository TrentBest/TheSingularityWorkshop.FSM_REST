# RestFsmExecutor

**Owner:** @TrentBest  
**Purpose:** Execute a REST request while using FSM_API to track the request's transport lifecycle.  
**Source:** [RestFsmExecutor.cs](RestFsmExecutor.cs).

## Contract

`RestFsmExecutor.SendAsync` drives a registered FSM_API definition through `Ready → Sending → Completed`, or to `Failed` / `Cancelled` when transport execution throws. Every state-entry callback emits a best-effort `System.Diagnostics.Trace` information event containing the invocation correlation ID, state name, and context name. The five lifecycle entries are covered by a deterministic trace-listener test.

FSM_API runs a state's entry callback on the step after the transition commits. The executor therefore performs the additional explicit step needed to enter each target state before starting transport work or returning/propagating the transport result. The FSM instance is destroyed after execution.

Trace listener failures are swallowed inside the entry callback and cannot alter FSM transitions or replace transport outcomes. If recording a terminal state fails for another reason, that secondary lifecycle exception is attached to the original exception's `Data` under `FSM_REST.LifecycleRecordingException` when possible, and the original exception remains the one rethrown. If `DestroyInstance` throws while another exception is already propagating, the cleanup exception is separately attached under `FSM_REST.CleanupException`. Keeping distinct keys preserves both secondary exceptions if lifecycle recording and cleanup both fail. If destruction alone fails after an otherwise successful operation, that cleanup exception is allowed to surface.

A non-2xx HTTP response is still `Completed`: transport completion and HTTP/application success are different concepts. The returned `RestResponse` remains the source of status, headers, and body.

## Use cases

- Use this executor when the caller wants the REST request lifecycle explicitly represented by FSM_API.
- Supply an `IRestTransport` so tests can drive success, failure, and cancellation deterministically.
- Subscribe a `TraceListener` to capture lifecycle entries; each event includes an invocation ID to correlate concurrent requests.
- Inspect the returned `RestResponse` for HTTP status; do not treat the FSM's `Completed` state as an assertion that the remote operation succeeded.

## Boundaries

This is an opt-in execution path. Existing direct `IRestTransport.SendAsync` use remains available for callers that do not need lifecycle orchestration. Authentication, retries, and domain interpretation remain outside this executor. Trace output is diagnostic and best-effort, not a durable audit log.

## Verification note

The executor tests cover all five state-entry events, non-success HTTP completion, transport exception preservation, caller-requested cancellation, unrequested cancellation, and concurrent response independence. Lifecycle recording and cleanup failure injection remain separate coverage gaps. The FSM_API owner-thread registry/dispatch contract remains tracked independently in issue #23; this implementation does not claim to resolve that upstream lifecycle/thread-affinity question.
