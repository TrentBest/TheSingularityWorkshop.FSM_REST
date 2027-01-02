# IRestEndpointAccessPolicy

`IRestEndpointAccessPolicy` is the host-owned authorization seam used by `RestEndpointInspector`.

## Responsibility

The host decides whether a specific absolute HTTP(S) endpoint may be inspected. Implementations should enforce the host's destination allow-list, tenant/user permissions, DNS and resolved-IP checks, and any applicable outbound-network policy.

The interface deliberately provides no permissive default implementation. A host must supply a policy explicitly.

## Important boundaries

- The policy is consulted before the inspector sends its initial request.
- Implementations should reject loopback, private, link-local, reserved, and cloud-metadata destinations unless an explicitly controlled environment has a narrowly scoped reason to allow them.
- DNS resolution and IP validation must be resistant to rebinding; validate the address actually used by the transport.
- Redirect targets require equivalent validation. The transport must not silently follow a redirect to an unapproved origin.
- The policy does not authenticate the remote service and must not infer that a public URL grants permission to crawl linked resources.
- Credentials and secrets belong to the host's credential provider, never to a recipe or diagnostic.

## Contract

`IsAllowedAsync(Uri endpoint, CancellationToken cancellationToken)` returns true only when the host authorizes that endpoint. Returning false causes inspection to fail before transport invocation. Cancellation is propagated.

See [URL-first endpoint discovery](../../docs/URL_FIRST_ENDPOINT_DISCOVERY.md) for the complete threat model.
