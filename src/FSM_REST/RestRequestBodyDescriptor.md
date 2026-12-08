# RestRequestBodyDescriptor

**Workshop moniker:** @TrentBest  
**Purpose:** Describe body metadata associated with a REST operation.

## Responsibilities
Store whether a request body is required, accepted media types, and optional logical schema type/format hints.

## Boundaries
The descriptor does not validate or serialize a body against a schema. The consumer or provider supplies the actual runtime body. `RestRequestFactory` enforces `Required` (`null` means absent; an empty string is present) and checks the effective request content type against declared media types, including `type/*` and `*/*` wildcards. When no content type is supplied for a body, the factory checks the transport's `application/json` default. A descriptor with no media types leaves the content type unconstrained.

## Source and verification
- Source: [RestRequestBodyDescriptor.cs](RestRequestBodyDescriptor.cs)
- Parent model: [RestOperationDescriptor](RestOperationDescriptor.md)
- UML: [core architecture](../../docs/UML/FSM_REST.Core.UML.md)
- Tests: [FSM_REST tests](../../tests/FSM_REST.Tests/), [request body contract tests](../../tests/FSM_REST.Tests/RestRequestBodyContractTests.cs)
- Provenance: manually authored companion.
