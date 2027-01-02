# REST API provider catalogue

`RestApiProviderCatalog` loads and validates provider discovery metadata from JSON. It supports optional category and tag metadata, verification status, and non-secret authentication requirements. Results have stable display-name ordering and can be filtered case-insensitively by text, category, required tags, and status. Every requested tag must match. Tags are copied into read-only snapshots when the catalogue loads. Older records default to `Unverified` status and `Unknown` authentication.

Status distinguishes `Unverified`, `Verified`, `CommunityContributed`, `Experimental`, and `Unavailable`. Verification describes review of the provider profile and source details; it does not guarantee uptime or validate returned records. Authentication metadata describes `Unknown`, `None`, `ApiKey`, `OAuth2`, or `HostManaged` requirements and contains no credentials.

The catalogue supports descriptor-backed providers and OpenAPI JSON providers, rejects duplicate or malformed identifiers, and restricts configured definition/base URIs to absolute HTTP or HTTPS URLs without embedded user information.

The catalogue is metadata, not a trust grant. Loading a provider does not connect to it, authorize its destination, or supply credentials. Hosts must enforce destination/egress policy, authentication, cancellation, response-size limits, and safe logging before performing remote operations.

See [Provider Catalogue](../../docs/PROVIDER_CATALOGUE.md) for the data format and sample workflow.
