# RestApiDescriptor

**Workshop moniker:** @TrentBest  
**Purpose:** Describe a REST API as a protocol-neutral collection of operation descriptors.

## Responsibilities
- Store API title, version, operation list, and optional description.
- Expose a derived operation count.
- Enforce API-level identity: operation IDs must be unique, and an exact HTTP method/path pair may appear only once.
- Revalidate operation identity when callers replace the operations collection through a record `with` expression.

## Boundaries
The descriptor is metadata only. It does not discover, execute, authenticate, render, or host the API. Description-format importers translate their source format into this model. Method and path comparisons preserve their supplied case; the descriptor does not normalize route metadata. Equivalent templated-path collision policy and response-key validation remain separate follow-up work.

## Source and verification
- Source: [RestApiDescriptor.cs](RestApiDescriptor.cs)
- Target-centered UML and use cases: [RestApiDescriptorUML.md](../../docs/UML/RestApiDescriptorUML.md)
- Related operation model: [RestOperationDescriptor](RestOperationDescriptor.md)
- Tests: [FSM_REST tests](../../tests/FSM_REST.Tests/)
- Provenance: manually authored companion.
