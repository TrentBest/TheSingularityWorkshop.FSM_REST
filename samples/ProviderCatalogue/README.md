# FSM_REST provider catalogue picker

This executable sample demonstrates a data-driven provider selection path with local filtering.

## Run

From the repository root:

```powershell
dotnet run --project samples/ProviderCatalogue
```

The default mode lists providers loaded from `providers.json` and makes no network requests.

Filter the catalogue without connecting:

```powershell
dotnet run --project samples/ProviderCatalogue -- --category geospatial
dotnet run --project samples/ProviderCatalogue -- --tag elevation,lidar
dotnet run --project samples/ProviderCatalogue -- --search petstore
dotnet run --project samples/ProviderCatalogue -- --status Verified
```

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
- `RestApiProviderCatalog` validates identity, category, tags, provider kinds, verification status, authentication metadata, and HTTP(S) endpoint URIs.
- The catalogue supports case-insensitive text, category, all-tags, and status filtering in stable display-name order.
- Provider status distinguishes verified, community-contributed, experimental, unavailable, and legacy/unverified profiles.
- Authentication metadata describes host requirements without storing API keys, tokens, or other secrets.
- The selected OpenAPI provider is connected through `OpenApiRestApiConnection`.
- Imported operations are listed from neutral FSM_REST descriptors.
- Import warnings remain visible instead of silently claiming complete OpenAPI conformance.
- Discovery and filtering do not execute an operation or require credentials.

## Deliberate boundary

This is a local developer sample, not a production remote-provider hosting policy. A real host must enforce destination/egress allow-lists, DNS/IP protections against private or link-local targets, response-size limits, cancellation, authentication policy, and audit-safe logging before downloading a user-selected definition or invoking its server URL. The catalogue is metadata; it does not authorize network access.

The next picker increment is descriptor-driven parameter entry and execution through the host GUI adapter, with explicit response and streaming policies.
