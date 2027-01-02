# RestEndpointRecipe

A `RestEndpointRecipe` is a user-authored, portable request description for one endpoint, including endpoints that have no OpenAPI document or published SDK.

It records the base URI, relative route template, HTTP method, stable operation identity, parameter descriptors, and optional request-body metadata. It does not store runtime values, credentials, cookies, or authorization headers.

## Compile and execute boundaries

- `Compile()` produces the existing `RestOperationDescriptor`; it does not introduce a parallel operation model.
- `CreateRequest()` delegates parameter binding and URI/header/body validation to `RestRequestFactory`.
- Creating a request does not send it. The host remains responsible for access policy, credentials, quotas, auditing, and execution approval.
- GET, HEAD, and OPTIONS are classified as not requiring explicit mutating-operation approval. Other methods require explicit user approval before a host executes the request.
- Runtime secrets must be injected by a host-managed credential facility and must never be persisted in recipe metadata.

The recipe validates that its base URI is absolute HTTP(S), has no embedded credentials/query/fragment, and that its route is relative and contains no dot segments. The shared request factory performs final route and parameter checks.
