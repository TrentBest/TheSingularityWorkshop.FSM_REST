# REST API provider catalogue

`RestApiProviderCatalog` loads and validates provider discovery metadata from JSON. It supports optional category and tag metadata, stable display-name ordering, and case-insensitive filtering by text, category, and required tags. Every requested tag must match. Tags are copied into read-only snapshots when the catalogue loads.

The catalogue supports descriptor-backed providers and OpenAPI JSON providers, rejects duplicate or malformed identifiers, and restricts configured definition/base URIs to absolute HTTP or HTTPS URLs without embedded user information.

The catalogue is metadata, not a trust grant. Loading a provider does not connect to it, authorize its destination, or supply credentials. Hosts must enforce destination/egress policy, authentication, cancellation, response-size limits, and safe logging before performing remote operations.

See [Provider Catalogue](../../docs/PROVIDER_CATALOGUE.md) for the data format and sample workflow.
