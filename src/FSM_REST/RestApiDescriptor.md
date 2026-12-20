# RestApiDescriptor

**Workshop moniker:** @TrentBest  
**Purpose:** Describe a REST API as a protocol-neutral collection of operation descriptors.

## Responsibilities
- Store API title, version, operation list, and optional description.
- Expose a derived operation count.
- Enforce API-level identity: operation IDs must be unique, exact HTTP method/path pairs may appear only once, and equivalent route templates cannot be duplicated. Route-template comparison substitutes each non-empty `{parameter}` placeholder with `{}` while preserving literal path text and method casing; for example, `GET /users/{id}` and `GET /users/{userId}` collide.
- Reject malformed route-template braces (empty, unmatched, or nested placeholders) when the API descriptor is constructed.
- Revalidate operation identity and route syntax when callers replace the operations collection through a record `with` expression.

## Boundaries
The descriptor is metadata only. It does not discover, execute, authenticate, render, or host the API. Description-format importers translate their source format into this model. Method and path comparisons preserve their supplied case; the descriptor does not normalize route metadata. The neutral collision rule does not interpret router-specific constraints or guarantee server routing equivalence beyond placeholder-name substitution. Response-key grammar remains a separate concern.

## Source and verification
- Source: [RestApiDescriptor.cs](RestApiDescriptor.cs)
- Target-centered UML and use cases: [RestApiDescriptorUML.md](../../docs/UML/RestApiDescriptorUML.md)
- Related operation model: [RestOperationDescriptor](RestOperationDescriptor.md)
- Tests: [FSM_REST tests](../../tests/FSM_REST.Tests/)
- Provenance: manually authored companion.
