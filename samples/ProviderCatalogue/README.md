# FSM_REST provider catalogue picker

This executable sample demonstrates the first data-driven provider selection path.

## Run

From the repository root:

```powershell
dotnet run --project samples/ProviderCatalogue
```

The default mode lists the providers loaded from `providers.json` and makes no network requests.

Inspect a provider's OpenAPI document and list its imported operations:

```powershell
dotnet run --project samples/ProviderCatalogue -- --provider petstore-v3 --connect
```

Select the descriptor-backed USGS entry:

```powershell
dotnet run --project samples/ProviderCatalogue -- --provider usgs-tnm
```

The USGS entry identifies the existing host-owned TNM descriptor adapter demonstrated by [UsTnmApiPicker](../UsTnmApiPicker/README.md). It is not falsely represented as an OpenAPI provider.

## What this proves

- Provider definitions are data, not hard-coded branches in the picker.
- `RestApiProviderCatalog` validates IDs, names, provider kinds, and HTTP(S) endpoint URIs.
- The selected OpenAPI provider is connected through `OpenApiRestApiConnection`.
- Imported operations are listed from neutral FSM_REST descriptors.
- Import warnings remain visible instead of silently claiming complete OpenAPI conformance.
- Discovery does not execute an operation or require credentials.

## Deliberate boundary

This is a local developer sample, not a production remote-provider hosting policy. A real host must enforce destination/egress allow-lists, DNS/IP protections against private or link-local targets, response-size limits, cancellation, authentication policy, and audit-safe logging before downloading a user-selected definition or invoking its server URL. The catalogue is metadata; it does not authorize network access.

The next picker increment is descriptor-driven parameter entry and execution through the host GUI adapter, with explicit response and streaming policies.
