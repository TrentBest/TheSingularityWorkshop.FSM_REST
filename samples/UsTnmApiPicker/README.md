# USGS TNM API Picker proof

This sample proves the intended FSM_REST user journey with one real, useful public API:

1. Select the **USGS The National Map (TNM) Access** provider.
2. Describe its product-search operation once.
3. Bind a bounded area and catalogue filters.
4. Let FSM_REST construct the encoded request.
5. Execute through `IRestTransport`.
6. inspect the HTTP response and JSON records.

The sample searches the USGS TNM catalogue for LAS/LAZ lidar point-cloud products around a small Seattle / Elliott Bay bounding box. It is a metadata discovery query only: it does not download point clouds, assert that a tile covers the box, or claim survey-grade accuracy.

## Run the deterministic proof

```bash
dotnet run --project samples/UsTnmApiPicker/UsTnmApiPicker.csproj
```

The default mode uses a controlled in-memory HTTP handler. It proves descriptor, binding, request construction, transport and response handling without network access or credentials. Its one returned record is explicitly illustrative fixture data.

## Run the live API proof

```bash
dotnet run --project samples/UsTnmApiPicker/UsTnmApiPicker.csproj -- --live
```

Live mode sends one read-only request to:

`https://tnmaccess.nationalmap.gov/api/v1/products`

No API key is required for this public catalogue endpoint. The service owns the live response shape and availability. The sample reports the raw HTTP outcome and recognizes common collection keys; an empty collection is a valid catalogue result, not a fabricated success.

## What this proves—and does not prove

- **Proves:** an actual public API can be selected and invoked through FSM_REST's operation descriptor, binding, request factory and HTTP transport.
- **Does not prove:** authentication, pagination, retries, caching, schema validation, LAS/LAZ download, geospatial reprojection, terrain generation, or rendering.
- **Data ownership:** USGS owns its catalogue response. This sample does not mirror or claim ownership of the remote dataset.
- **Large payload boundary:** point-cloud and raster downloads remain outside the string-body REST response path until the repository's bounded binary/streaming contract is implemented.

The next step is to make provider selection data-driven (API catalogue + imported OpenAPI where available) and expose operation selection to GUI/AnyApp without moving provider-specific semantics into FSM_REST core.

## Verified live run

The live GitHub Actions proof completed its actual API execution successfully on 2026-12-28 UTC:

- Workflow: [USGS TNM API picker live proof](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/52233731614)
- HTTP result: `200 OK`
- JSON catalogue records returned: `6`
- Returned records were USGS King County 2021 lidar point-cloud products in `LAZ` format.

This proves that the selected live provider was reached through `RestOperationExecutor` and `HttpClientRestTransport`, not through a separate Python HTTP client. The result is a catalogue discovery response only. The sample has not downloaded those LAZ files or validated their exact tile footprints against the requested bounding box.
