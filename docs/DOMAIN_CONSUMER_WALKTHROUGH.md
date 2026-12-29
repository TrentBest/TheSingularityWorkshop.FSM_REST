# Two real-world consumers of FSM_REST: terrain and rail

This walkthrough records two concrete Workshop use cases so another developer can understand the pattern and choose a different domain without copying provider-specific behavior into FSM_REST.

- **Historical terrain:** the Kyiv–Irpin–Bucha Ukraine archive case study, coordinated with [StoryBuilder issue #72](https://github.com/TrentBest/StoryBuilder/issues/72).
- **Rail infrastructure:** the Sacramento/Roseville–Ogden corridor consumed by [Experiences Model Railway](https://github.com/TrentBest/TheSingularityWorkshop.Experiences/tree/development/experiences/ModelRailway), tracked in [Experiences #104](https://github.com/TrentBest/TheSingularityWorkshop.Experiences/issues/104) and [#105](https://github.com/TrentBest/TheSingularityWorkshop.Experiences/issues/105).

The shared lesson: FSM_REST describes and transports remote capabilities. It does not become a GIS engine, railway domain model, terrain renderer, train simulator, or archive of historical evidence.

## Ownership map

| Concern | Owner |
|---|---|
| API operation metadata, parameter binding, request construction, HTTP transport, response metadata | FSM_REST |
| Provider-specific endpoint semantics, data normalization, provenance and domain validation | Domain consumer / MicroBundle |
| Large raster, point-cloud, imagery and other binary acquisition/storage | Host-owned bounded streaming/artifact pipeline; see [issue #13](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/issues/13) |
| Terrain coordinate conventions, elevation sampling and physical geometry | Physics |
| Mesh/resource realization and scene manifestation | Renderer → Visualize |
| Railway topology, route semantics, replay, named vistas and player experience | Experiences |
| Historical source assertions, rights, uncertainty, corrections and reviewed snapshots | Proposed Ukraine archive domain; StoryBuilder consumes reviewed projections |
| Visitor narrative and destination continuity | StoryBuilder |

## Use case A — Ukraine historical terrain

### Geographic starting point

The preservation-first archive proposal selects **Kyiv–Irpin–Bucha** as its first bounded case study. This is a historical/reconstruction geography use case, not a live operational map. Do not add current force dispositions, vulnerabilities, targeting information, or actionable military routing.

The archive contract is defined in [StoryBuilder #72](https://github.com/TrentBest/StoryBuilder/issues/72). It calls for source catalogues, immutable source artifacts where legally permitted, checksums, licensing/attribution, geographic and temporal coverage, provenance, confidence, corrections and source-to-derived lineage.

### Acquisition pattern

1. Choose a documented elevation source that actually covers the selected AOI and whose terms permit the intended preservation and display. Record provider, dataset/version, source URL, retrieval time, coverage, resolution, horizontal CRS, vertical datum/unit, acquisition date and license.
2. Use FSM_REST for ordinary REST discovery/metadata operations and bounded JSON responses. Keep provider-specific query construction and result interpretation in the Ukraine/geospatial consumer.
3. Do **not** push GeoTIFF, LAZ/LAS, point clouds or imagery through the current string-bodied `RestResponse.Body` contract. Acquire bytes through a host-owned bounded transfer path, verify content length and checksum, and store the original artifact immutably where terms permit. Issue #13 is the reusable binary/streaming design gate.
4. Convert a selected elevation product into a versioned Physics heightfield with explicit row/column order, cell spacing, coordinate frame, horizontal units, vertical units, vertical datum and source hash. Unknown metadata stays explicitly unknown; never relabel it by assumption.
5. Let Physics validate and sample the heightfield. Let Renderer/Visualize realize the surface. The Experience owns camera, interaction and source/provenance display.
6. Publish a reviewed, versioned historical snapshot. Keep source assertions distinct from derived terrain and from illustrative scene dressing.

### Current status — do not overstate

- The Kyiv–Irpin–Bucha archive scope is recorded in StoryBuilder #72.
- This FSM_REST repository currently contains the proven USGS 3DEP/TNM acquisition pattern and a real Donner Summit raster/heightfield example.
- **A Ukraine elevation tile, Ukraine terrain mesh, and Ukraine scene are not yet present in this repository's development tree.** The elevation provider/product, licensing, AOI bounds, CRS and vertical datum must be selected and verified before claiming the Ukraine terrain is acquired or rendered.

## Use case B — Roseville/Sacramento to Ogden rail corridor

### Source and route identity

The current route candidate is compiled from the **Federal Railroad Administration / BTS NTAD North American Rail Network Lines** FeatureServer:

- Source layer: https://services.arcgis.com/xOi1kZaI0eWDREZv/arcgis/rest/services/NTAD_North_American_Rail_Network_Lines/FeatureServer/0
- Committed route: [`data/rail/sacramento-ogden-up-freight-candidate.v1.json`](../data/rail/sacramento-ogden-up-freight-candidate.v1.json)
- Geographic manifest consumed by Experiences: [`sacramento-ogden-corridor.v1.json`](https://github.com/TrentBest/TheSingularityWorkshop.Experiences/blob/development/experiences/ModelRailway/geography/sacramento-ogden-corridor.v1.json)
- Source acquisition workflow: [seven-AOI corridor run](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/52227052485)

The selected UP candidate contains 341 connected nodes, 340 edges and 1,098.986 km of route geometry. Its landmark sequence is Sacramento/Roseville terminal approaches → Donner Summit → Truckee → Reno → Winnemucca → Elko → Wells → Ogden.

The selection uses the FRA network's UP ownership/responsibility field. That is **not** proof of dispatch authority, a passenger timetable, current train service, trackage rights on every selected edge, or live train position. Route infrastructure and time-varying train observations are separate products; Experiences #105 owns the observation/replay integration. Do not label this route as a scheduled passenger service.

### What the current terrain/rail vertical slice proves

- FSM_REST acquired and retained the Donner Summit 512 × 550 Float32 GeoTIFF and a Physics-ready compressed heightfield.
- The raster is EPSG:26910 with approximately 10.4248 m horizontal pixels.
- The raster does not declare its vertical unit or vertical datum. The derived Physics source therefore preserves vertical unit as unknown and datum as unverified.
- The Donner route overlay has 78 clipped projected vertices in EPSG:26910, with a route measure from approximately 160.684 km to 170.334 km.
- Experiences assigns table windows for Sacramento/Roseville (0–35 km), Donner/Sierra Nevada (140–190 km), and Ogden approach (1,050–1,098.986 km).
- Experiences already has a browser railway scene with Orbit, Trackside FPS and Locomotive Cab camera modes, plus a visible Donner elevation profile. The geographic rail overlay is not yet realized as a continuous 3D terrain-and-track ride.

### Next engineering sequence

1. Keep route geometry, terrain raster and time-varying train observations as separate versioned data products.
2. Complete the coordinate-transform and terrain-surface handoff through Physics → Renderer/Visualize.
3. Bind the route centreline to the surface and validate grade, curvature, clearance and continuity before treating it as operating track.
4. Acquire train observations only from a documented provider with verified coverage, licensing, cadence and terms. Record source time, receive time, coordinate frame, units, freshness and confidence.
5. Normalize observations in Experiences and feed the deterministic Physics train controller. Recorded playback must work without a live provider; stale or missing observations must remain visible rather than causing train teleportation.
6. Expose read-only route, station/landmark, terrain and observation queries through FSM_REST. Keep validated switch/dispatch commands in the Experiences domain and safety model.

## Developer recipe

For a new domain, follow this sequence:

1. **Name the domain owner.** Decide which repository owns meaning, validation, provenance and durable domain records.
2. **Find the provider contract.** Record endpoint, method, parameters, auth, rate limits, terms, coverage, units, CRS and failure behavior.
3. **Describe the operation.** Use `RestOperationDescriptor` and `RestApiDescriptor`; do not place provider-specific business rules in the core transport.
4. **Bind invocation inputs.** Use `RestOperationBinding` / `RestRequestFactory`, or `RestOperationExecutor.ExecuteAsync` for the common one-call path.
5. **Choose the payload path.** Use the ordinary REST string response only for bounded textual responses. Binary/large/streaming payloads need a separately owned bounded transfer path.
6. **Normalize and validate.** The domain consumer validates source metadata and maps provider records into its own versioned model.
7. **Preserve provenance.** Keep provider identity, source URL, source timestamp, retrieval timestamp, revision, hash, terms and uncertainty attached to derived data.
8. **Hand off downstream.** Give Physics/Renderer/Visualize/Experiences only the representations they own; do not make FSM_REST depend upward on those projects.
9. **Prove both fixture and live boundaries.** Deterministic fixtures test the domain contract; opt-in live reads prove the provider connection. Label each clearly.
10. **Document limitations.** A successful HTTP response is not proof of correct domain interpretation, complete coverage, legal redistribution, or a rendered experience.

For the API call shape and GUI mapping details, continue with [Consuming FSM_REST](CONSUMING.md), [Provider Catalogue](PROVIDER_CATALOGUE.md), and [HTTP ownership](HTTP_OWNERSHIP.md).
