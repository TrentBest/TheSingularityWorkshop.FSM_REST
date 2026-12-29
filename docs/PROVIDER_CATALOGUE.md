# REST provider catalogue

The optional `FSM_REST.OpenApi` assembly includes a small, provider-neutral catalogue model for
building a data-driven API picker. The catalogue describes discovery metadata; it does not own
credentials, authentication, network permissions, or provider-specific business rules.

## Load and select

```csharp
using TheSingularityWorkshop.FSM_REST.OpenApi;

var catalog = RestApiProviderCatalog.Load(
    await File.ReadAllTextAsync("providers.json"));

foreach (var provider in catalog.Providers)
    Console.WriteLine($"{provider.Name} ({provider.Id})");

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

A `Descriptors` entry is a handoff to a host-owned adapter or descriptor bundle. For example,
the USGS TNM provider is intentionally represented this way because its current proof uses an
explicit, bounded operation descriptor rather than pretending the API has been imported from
OpenAPI.

## Catalogue rules

- IDs are stable, case-insensitive keys and may contain ASCII letters, digits, dots, underscores,
  and hyphens.
- Names are display labels; providers are returned in display-name order.
- OpenAPI definition and optional base URLs must be absolute HTTP(S) URLs and may not embed user
  information.
- Duplicate IDs and invalid entries are rejected when the catalogue loads.
- Credentials and tokens never belong in this file.
- Loading a URL from a catalogue does not authorize the host to contact it. The consuming host
  must apply destination allow-lists, DNS/IP and redirect policy, authentication policy, timeouts,
  and response-size limits. OpenAPI server URLs are also untrusted input and require host policy.
- OpenAPI import fidelity warnings remain visible to the user; importing a document does not imply
  full OpenAPI conformance.

The example catalogue in this directory lists USGS TNM (descriptor adapter) and Swagger Petstore
(OpenAPI JSON) as two independently selectable provider kinds. The Petstore endpoint is a public
reference API, not a production data provider.
