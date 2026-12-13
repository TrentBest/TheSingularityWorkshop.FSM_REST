# RestResponseDescriptor

**Workshop moniker:** @TrentBest  
**Purpose:** Describe one documented response variant of a REST operation.

## Responsibilities
Store status-code identity, optional description, media types, and optional schema type/format hints. The status-code identity is a non-empty key; this descriptor does not claim to validate every description format's status-key grammar.

## Boundaries
This is descriptive metadata only; it does not validate runtime response bodies or guarantee that a remote service returns the documented response. An operation may declare at most one response for a given status-code key. The owning operation enforces key uniqueness using ordinal, case-insensitive comparison, including when its response collection is replaced through a record `with` expression.

## Source and verification
- Source: [RestResponseDescriptor.cs](RestResponseDescriptor.cs)
- Parent model and response-key invariant: [RestOperationDescriptor](RestOperationDescriptor.md)
- Runtime result: [RestResponse](RestResponse.md)
- UML: [core architecture](../../docs/UML/FSM_REST.Core.UML.md)
- Tests: [response descriptor validation tests](../../tests/FSM_REST.Tests/RestOperationResponseValidationTests.cs)
- Provenance: manually authored companion.
