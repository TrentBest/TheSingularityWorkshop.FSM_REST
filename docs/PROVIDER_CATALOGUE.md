# REST provider catalogue

The optional `FSM_REST.OpenApi` assembly includes a provider-neutral catalogue model for building a data-driven API picker. The catalogue describes discovery metadata; it does not own credentials, authentication, network permissions, or provider-specific business rules.

## Load and select

```csharp
using TheSingularityWorkshop.FSM_REST.OpenApi;

var catalog = RestApiProviderCatalog.Load(
    await File.ReadAllTextAsync("providers.json"));

foreach (var provider in catalog.Find(category: "geospatial", tags: ["elevation"]))
    Console.WriteLine($"{provider.Name} ({provider.Id})");
```

The catalogue supports optional category metadata, descriptive tags, a verification status, and non-secret authentication requirements. It supports case-insensitive filtering by provider ID/name/description, category, tags, and optional status. When multiple tags are requested, all must match. Results preserve stable display-name ordering. An empty filter returns the complete catalogue.

Provider status is one of `Unverified` (the backward-compatible default), `Verified`, `CommunityContributed`, `Experimental`, or `Unavailable`. `Verified` means the profile/source details have been reviewed; it is not a promise of current uptime or proof of the truth of returned records. Authentication metadata describes `Unknown`, `None`, `ApiKey`, `OAuth2`, or `HostManaged` requirements. It may contain explanatory notes, never secrets or tokens.

```csharp
var reviewedPublicSources = catalog.Find(
    category: "public-records",
    status: RestApiProviderStatus.Verified);
```

An OpenAPI provider can then be connected through the shared import boundary:

```csharp
if (!catalog.TryGet("petstore-v3", out var selected))
    throw new InvalidOperationException("Provider was not found.");

if (selected!.Kind == RestApiProviderKind.OpenApiJson)
{
    using var client = new HttpClient();
    var connection = await OpenApiRestApiConnection.ConnectAsync(
        selected.OpenApiDefinitionUri!, client);

    foreach (var operation in connection.Api.Operations)
        Console.WriteLine($"{operation.OperationId}: {operation.Method} {operation.Path}");

    foreach (var warning in connection.Warnings)
        Console.WriteLine($"Import warning: {warning}");
}
```

A `Descriptors` entry is a handoff to a host-owned adapter or descriptor bundle. For example, the USGS TNM provider is intentionally represented this way because its current proof uses an explicit, bounded operation descriptor rather than pretending the API has been imported from OpenAPI.

## Catalogue rules

- IDs are stable, case-insensitive keys and may contain ASCII letters, digits, dots, underscores, and hyphens.
- Names are display labels; providers are returned in display-name order.
- Category matching is case-insensitive and exact; text search checks ID, name, and description.
- Tag matching is case-insensitive; all requested tags must be present.
- Tags are copied into read-only snapshots when the catalogue loads.
- OpenAPI definition and optional base URLs must be absolute HTTP(S) URLs and may not embed user information.
- Duplicate IDs and invalid entries are rejected when the catalogue loads.
- Credentials and tokens never belong in this file.
- Loading a URL from a catalogue does not authorize the host to contact it. The consuming host must apply destination allow-lists, DNS/IP and redirect policy, authentication policy, timeouts, and response-size limits. OpenAPI server URLs are also untrusted input and require host policy.
- OpenAPI import fidelity warnings remain visible to the user; importing a document does not imply full OpenAPI conformance.

The example catalogue in `samples/ProviderCatalogue/providers.json` lists USGS TNM (descriptor adapter) and Swagger Petstore (OpenAPI JSON) as two independently selectable provider kinds. The Petstore endpoint is a public reference API, not a production data provider.
