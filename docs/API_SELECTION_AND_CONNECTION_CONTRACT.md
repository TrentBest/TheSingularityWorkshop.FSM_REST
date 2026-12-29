# API Selection and Connection Contract

## Purpose

FSM_REST should make a user's path from "I need this API" to "I can invoke this operation" short, inspectable, and reusable:

1. Find or select an API provider.
2. Connect using a known description source or a provider adapter.
3. Inspect the imported operation catalogue and fidelity warnings.
4. Choose an operation and supply its required inputs.
5. Execute through the FSM_REST request and transport boundary.
6. Hand the response and execution metadata to the consuming GUI, FSM, or experience.

The provider catalogue is a discovery and configuration layer. It is not the REST execution engine, credential vault, response database, or owner of provider-specific business meaning.

## Separation of responsibilities

| Concern | Owner |
|---|---|
| Provider identity, display name, category, description, tags | API catalogue |
| OpenAPI definition URL and declared server metadata | Provider connection profile |
| Import and normalization of supported OpenAPI JSON | FSM_Rest.OpenApi |
| Neutral method/path/parameter/response descriptors | FSM_REST |
| Authentication, secrets, token refresh, tenant selection | Host-owned auth adapter / credential service |
| Request construction and transport abstraction | FSM_REST |
| Operation-specific business rules and response interpretation | Provider adapter / consuming application |
| GUI controls, application state, loading/error presentation | GUI host / RestGui adapter |
| Large binary acquisition and durable artifact storage | Host-side streaming/artifact subsystem |

## Provider catalogue record

A catalogue entry should be data, not a hard-coded branch in a picker. The initial schema is deliberately small:

```json
{
  "id": "usgs-tnm",
  "name": "USGS The National Map",
  "category": "geospatial",
  "description": "Search public elevation and lidar product metadata.",
  "connection": {
    "kind": "openapi-json",
    "definitionUri": "https://example.invalid/openapi.json"
  },
  "tags": ["elevation", "lidar", "catalogue"],
  "authentication": {
    "kind": "none",
    "notes": "This profile describes a public read-only catalogue endpoint."
  },
  "status": "verified"
}
```

The example URL is intentionally illustrative and must not be treated as a live endpoint. The actual USGS TNM sample currently uses a hand-authored operation descriptor because the demonstrated endpoint does not yet have a verified OpenAPI document wired into this sample.

Required identity fields are stable and language-neutral. Display names, descriptions, category labels, and help text should support locale-specific presentation without changing provider identity. Provider records must distinguish verified, community-contributed, experimental, and unavailable profiles; catalogue presence is not proof of current service availability.

## Connection workflow

### OpenAPI-described provider

- Validate that the definition URI is absolute HTTP or HTTPS.
- Fetch the document using a host-supplied HttpClient and explicit timeout/cancellation policy.
- Import OpenAPI 3.x JSON through OpenApiJsonImporter.
- Display API title/version, server URL, operation count, and all importer warnings.
- Let the user select an operation by operationId, with method and path shown as unambiguous secondary identity.
- Collect required path/query/header inputs and optional inputs according to the imported descriptors.
- Invoke OpenApiRestApiConnection.ExecuteAsync; do not build a parallel HTTP execution path in the GUI.
- Surface status, response headers/body metadata, and transport errors distinctly.

The current importer is intentionally partial. It reports unsupported schema and parameter serialization features rather than claiming full OpenAPI conformance. External references, YAML, server-variable substitution, full schema validation, and authentication execution are not silently inferred.

### Provider without OpenAPI

Use a provider adapter that produces the same RestApiDescriptor / RestOperationDescriptor vocabulary. The adapter can be generated, hand-authored, or supplied by a MicroBundle. The user's experience should still be the same after connection: inspect operations, bind inputs, execute, and observe the response.

## Security and reliability requirements

- Never persist API secrets in the provider catalogue, MicroBundle metadata, source control, logs, or UI snapshots.
- Treat imported descriptions and remote server URLs as untrusted input. Hosts must apply an explicit destination/egress policy, especially when a definition is user-supplied, to prevent requests to loopback, link-local, private, or otherwise prohibited destinations.
- Do not automatically follow a server URL to a different trust boundary without host policy.
- Show the exact destination host and operation method/path before execution where practical.
- Keep auth separate from descriptors; pass per-request credentials through host-owned policy.
- Bound definition size, response size, timeouts, and cancellation. Large rasters, point clouds, archives, and other binary content require a streaming/artifact path rather than unbounded string-body buffering.
- Distinguish transport completion from HTTP/application success. A received 404 is an HTTP response, not a transport exception.
- Keep deterministic fixture tests separate from opt-in live-provider checks.

## Acceptance path

1. Catalogue loads from a versioned, validated data source and supports search/filter by category and tags.
2. Selecting a provider shows its connection method and authentication requirements.
3. OpenAPI JSON import produces a visible operation list and fidelity warnings.
4. Selecting an operation generates inputs from the imported descriptors.
5. A deterministic fixture proves the complete selection-to-response path without network access.
6. At least two independently described providers execute through FSM_REST, demonstrating the catalogue is not a USGS-specific switch statement.
7. A separate opt-in live test proves one read-only public provider call.
8. GUI integration uses host callbacks and the FSM_REST connection/executor; no browser-only fetch bypass.
9. Secret handling, destination policy, cancellation, response limits, and binary streaming boundaries have explicit tests.

## Current proof boundary

The USGS TNM sample is the first live provider proof. It demonstrates a manually described operation through RestOperationExecutor and HttpClientRestTransport. It is not yet a general API catalogue, OpenAPI discovery UI, generated form, or multi-provider picker. The existing OpenAPI package provides a connection/import primitive; this contract defines the next composition layer without claiming those user-facing features already exist.
