# RestOperationDescriptor

**Workshop moniker:** @TrentBest  
**Purpose:** Describe one reusable REST operation capability, including its route and declared inputs/outputs.

## Responsibilities
- Store method, relative path, stable operation ID, summary/description, parameter definitions, optional request-body metadata, and optional response descriptors.
- Produce a palette label from the summary, falling back to method and path.
- Expose an empty response collection when response metadata was not supplied.
- Snapshot parameter and response collections so caller mutation cannot alter the descriptor.
- Reject duplicate response status-code keys within one operation, using ordinal case-insensitive comparison. The same invariant is applied when a record `with` expression replaces the response collection.

## Boundaries
This descriptor is not a runtime invocation, request, transport, or guarantee that the remote operation exists or is authorized. It preserves response status-code keys as supplied; it does not impose a format-specific grammar or validate runtime response bodies against declared schemas.

## Source and verification
- Source: [RestOperationDescriptor.cs](RestOperationDescriptor.cs)
- API collection: [RestApiDescriptor](RestApiDescriptor.md)
- Parameters/body/responses: [RestParameterDescriptor](RestParameterDescriptor.md), [RestRequestBodyDescriptor](RestRequestBodyDescriptor.md), [RestResponseDescriptor](RestResponseDescriptor.md)
- UML: [RestOperationDescriptor UML](../../docs/UML/RestOperationDescriptor.UML.md), [core architecture](../../docs/UML/FSM_REST.Core.UML.md)
- Tests: [response descriptor validation tests](../../tests/FSM_REST.Tests/RestOperationResponseValidationTests.cs), [FSM_REST tests](../../tests/FSM_REST.Tests/)
- Provenance: manually authored companion.
