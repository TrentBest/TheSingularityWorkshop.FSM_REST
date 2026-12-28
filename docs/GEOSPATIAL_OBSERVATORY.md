# Real-world Geospatial Observatory — provider and data contract

**Status:** architecture and provider research; no live provider is connected by this document.  
**Consumer issue:** [FSM_REST #24](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/issues/24)  
**Related contracts:** [FSM_REST #13 — streaming/binary boundary](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/issues/13), [Renderer #40](https://github.com/TrentBest/TheSingularityWorkshop.Renderer/issues/40), [Physics #57](https://github.com/TrentBest/TheSingularityWorkshop.Physics/issues/57), [Visualize #42](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/42), [Visualize #62](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/62).

## Experience

Build a source-backed, observer-explorable Earth scene: detailed terrain and coast, with independently timestamped vessel and aircraft observations moving above it. The first practical proving area is Puget Sound. The region is a bounded test fixture, not a permanent product limit.

The experience must distinguish measured or published source data from derived geometry, estimated values, replay, and illustrative scene dressing. A beautiful surface is not evidence of a correct surface.

## Provider shortlist

| Layer | First candidate | What it provides | Important constraints |
|---|---|---|---|
| Terrain | [USGS 3DEP](https://www.usgs.gov/3d-elevation-program) and [TNM Access](https://tnmaccess.nationalmap.gov/api/v1/) | Bare-earth DEMs, source lidar point clouds, elevation products and service discovery | Product coverage and resolution vary by tile. Preserve quality level, source date, CRS, units and vertical datum. |
| Terrain service | [3DEP ImageServer](https://elevation.nationalmap.gov/arcgis/rest/services/3DEPElevation/ImageServer) | Dynamic elevation service, including WMS/WCS and derived hillshade/slope/aspect products | A rendered hillshade is not raw geometry. Retrieve suitable source raster or lidar where actual mesh construction is required. |
| Vessels — replay | [NOAA MarineCadastre AccessAIS](https://coast.noaa.gov/accessais/) | U.S. coastal Coast Guard AIS positions at one-minute intervals; CSV and GeoParquet | Historical/quarterly data, not a live stream. Good for deterministic replay and validation. |
| Vessels — possible fresh feed | [AISHub API](https://www.aishub.net/api) | Latest network positions and voyage data, JSON/XML/CSV | Requires contributing a real receiver feed and meeting station quality requirements; at most one API request/minute; not for navigation. |
| Aircraft — live/replay | [adsb.lol API](https://www.adsb.lol/docs/open-data/api) | Live ADS-B-derived positions and daily archives | Public no-key tier is limited; data is ODbL 1.0; coverage depends on volunteer receivers and reported position source. Preserve ADS-B/MLAT/TIS-B provenance. |
| Aircraft — research alternative | [OpenSky REST API](https://openskynetwork.github.io/opensky-api/rest.html) | State vectors, flight records and experimental tracks | Ordinary free use is personal/non-profit; commercial use requires consent. Rate/credit limits apply. |
| Hydrography / bathymetry | NOAA and USGS source catalogues | Shoreline, hydrography, nautical and bathymetric products | Select an authoritative product for the region; do not invent seabed elevations or blend vertical datums implicitly. |

### Provider exclusions and cautions

- **AISStream is not a new integration target.** Its official documentation announces that the service will shut down on 2026-12-31 and that new API key creation is disabled.
- Publicly reachable does not mean unrestricted. Record provider terms, license, attribution, commercial-use restrictions, quotas and credential requirements before enabling a source.
- No ship or aircraft observation is navigation-grade. Feeds can be delayed, incomplete, misreported or absent.
- OpenStreetMap can be a useful vector context source, but public Overpass servers are shared community infrastructure and have usage policies. Do not build a high-frequency production dependency on a public community endpoint.


### First concrete regional candidate: King County 2021 3DEP lidar

A real high-detail candidate now exists in the Puget Sound region: the USGS 3DEP King County, Washington 2021 lidar deliveries. The published technical reports identify classified LAS 1.4 point clouds and 1.5-foot GeoTIFF products, including hydroflattened bare-earth DEMs and maximum-surface-height DSMs. The reports specify Washington State Plane North, NAD83 (2011), NAVD88 (GEOID18), and U.S. survey feet. See the [Delivery 1 technical report](https://prd-tnm.s3.amazonaws.com/StagedProducts/Elevation/metadata/WA_KingCounty_2021_B21/WA_KingCo_2_2021/reports/WA_KingCounty_2021_B21_Lidar_Delivery_1_Technical_Data_Report_REV20220913%20-%20signed.pdf) and [Delivery 2 technical report](https://prd-tnm.s3.amazonaws.com/StagedProducts/Elevation/metadata/WA_KingCounty_2021_B21/WA_KingCo_3_2021/reports/WA_KingCounty_2021_B21_Lidar_Delivery_2_Technical_Data_Report.pdf).



### Reproducible TNM discovery request (catalog query, not a verified result)

The TNM Access dataset catalogue identifies the source collection as **Lidar Point Cloud (LPC)** and lists LAS/LAZ as its downloadable formats. A small Seattle/Elliott Bay search window can be tested with this bounded request:

```text
https://tnmaccess.nationalmap.gov/api/v1/products?bbox=-122.36,47.58,-122.34,47.60&datasets=Lidar%20Point%20Cloud%20%28LPC%29&prodFormats=LAS%2CLAZ&max=50&outputFormat=JSON
```

The bounding box is a deliberately small discovery window, not a claim that a tile intersects it. The request still needs to be executed and its returned product footprints, dates, quality level, CRS, download URL and byte size inspected before choosing a tile.

The repository now includes [scripts/discover_tnm_lidar.py](../scripts/discover_tnm_lidar.py) and the isolated [Discover USGS 3DEP lidar products workflow](../.github/workflows/tnm-lidar-discovery.yml). The workflow runs on a push that changes either discovery file and can also be manually dispatched where GitHub exposes that event. It performs a metadata-only request, limits the response to 10 MiB and 100 records, and uploads the exact JSON response plus a readable report as a 14-day Actions artifact. It does not download LAS/LAZ or alter Pages. The first successful run—not the existence of this script—will establish whether the selected AOI returns any products. If it returns no matching LAS/LAZ products, widen or move the AOI only after checking the 3DEP index footprints; do not silently substitute a different dataset. The live catalogue entry point is [TNM Access API](https://tnmaccess.nationalmap.gov/api/v1/docs), and the USGS [LidarExplorer/download guidance](https://www.usgs.gov/the-national-map-data-delivery/gis-data-download) explains footprint, quality-level and download-size discovery.

This is a **candidate, not yet a selected tile**. Before downloading or claiming coverage, intersect the actual delivery/tile footprints with the chosen Puget Sound AOI, confirm downloadable product URLs and file sizes through TNM Access/LidarExplorer, and preserve each tile's own metadata. Its vertical datum and feet units must not be silently mixed with another county's products or with NOAA bathymetry. A separate NOAA metadata record also describes the King County DEM and its source classification/limitations: https://www.fisheries.noaa.gov/inport/item/78465.

## Data contract: preserve the observation, not just its coordinates

Every acquired item should retain:

- stable provider and dataset identity;
- source observation timestamp and local retrieval timestamp;
- original coordinate tuple and axis order;
- coordinate reference system and any named transform applied;
- horizontal units, vertical units, altitude reference or vertical datum;
- resolution, quality level, uncertainty/accuracy fields where published;
- source URL, license/attribution and source revision or file digest;
- coverage/bounds, nodata semantics and partial-result state;
- freshness classification: live, delayed, historical, replay, fixture or simulated.

Keep distinct physical concepts distinct:

- bare-earth DEM ≠ digital surface model ≠ classified lidar point cloud ≠ derived triangle mesh;
- terrain elevation ≠ bathymetry;
- aircraft barometric altitude ≠ geometric/GNSS altitude;
- reported vessel position ≠ verified physical truth.

Do not fill missing observations with plausible-looking geometry. Expose gaps, stale records, unsupported CRS/datum, and source outages explicitly.

## Workshop ownership

~~~text
Provider APIs / downloadable products
              |
              v
FSM_REST capability recipe + transport
              |
              v
Host/provider adapter: credentials, cache, stream, provenance
              |
       validated domain data
              |
       +------+------+
       |             |
       v             v
Physics             Renderer
terrain truth       observer-relative detail
coordinate/datum    visibility / Event Horizons
geometry validity   frame selection
       |             |
       +------+------+
              |
              v
          Visualize
   mesh/raster realization and presentation
              |
              v
       AnyApp / WebApp / MyVR
       ServerApp / ConsoleApp
~~~

- **FSM_REST** describes REST operations, binds invocation values, constructs requests, and preserves transport response metadata. It does not become a GIS engine.
- **Physics** owns coordinate/vertical conventions, terrain/bathymetry models, spatial queries, geometry validity, and derived physical surfaces.
- **Renderer** owns observer-relative representation, visibility/detail selection, computational policy and renderer-neutral frame semantics.
- **Visualize** owns mesh/raster/point-cloud resource realization and presentation.
- **Host / experience** owns region selection, cache/storage, refresh scheduling, credentials, provider policy, interaction and user-facing provenance.
- **FSM_Execution** owns workflow sequencing. REST transport is not a workflow scheduler.
- **StoryBuilder** owns shared visitor journey and continuity.

## Transport boundary

The current FSM_REST RestRequest.Body and RestResponse.Body are strings. Do not send GeoTIFF, LAZ, large point clouds, long-running downloads, or WebSocket streams through that API as if it were a bounded-memory binary contract.

[FSM_REST issue #13](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/issues/13) owns the design of a separate streaming/binary capability with explicit direction, stream ownership, cancellation, byte limits, metadata, and transport safety. Until that is proved, large payloads and persistent feeds stay behind a host-owned adapter. Ordinary JSON REST metadata/queries can use the existing transport.

## First proof sequence

1. Discover actual USGS 3DEP products intersecting the chosen bounded area. Compare available lidar/DEM products and record metadata before selecting the best available tile.
2. Retrieve a small source tile or bounded elevation sample and preserve the original artifact plus metadata. Do not infer the highest resolution from a service-wide headline.
3. Load a small NOAA AccessAIS historical vessel sample and an adsb.lol daily aircraft sample. Keep source timestamps and position-source metadata intact.
4. Validate coordinates, timestamps, source identities, duplicate/out-of-order records, nodata, partial coverage and CRS/datum declarations using deterministic tests.
5. Map terrain into existing Physics elevation/voxel/surface capabilities; do not create a second terrain model.
6. Hand source-revision-bound scene facts to Renderer; preserve stable identities and revision fences.
7. Present the derived surface and motion observations through existing Visualize contracts. The first CPU/reference proof can be a bounded fixture; browser-hosted 3D and GPU output remain separate acceptance gates.
8. Add live provider connections only after terms, credentials, rate limits, and host-side secret handling are verified.

## Current truth

This page is a researched provider/architecture plan. It does not claim that FSM_REST currently downloads 3DEP tiles, consumes AIS/ADS-B feeds, transforms coordinate systems, builds terrain meshes, or presents a live 3D world. Those capabilities must be implemented and tested in their owning repositories. No NuGet package is published by this work.


## Sacramento–Ogden railroad corridor consumer

**Consumer:** [Experiences #105 — live railroad digital twin, multi-scale navigation, and named vistas](https://github.com/TrentBest/TheSingularityWorkshop.Experiences/issues/105).  
**Player-facing priority:** [Experiences #98 — true FPS, cab views and living terrain](https://github.com/TrentBest/TheSingularityWorkshop.Experiences/issues/98).

The Puget Sound AOI above remains a useful independent geospatial proving region. It is not the railroad destination. The railroad's first bounded terrain/route slice is Sacramento → Donner Summit → Reno, then the corridor expands eastward through Nevada and Utah toward Ogden.

### Rail infrastructure source

The Federal Railroad Administration identifies itself as the authoritative federal source for U.S. passenger and freight rail network geospatial data and publishes the North American Rail Network (NARN) lines and nodes through BTS/NTAD. The NARN line layer is polyline geometry in EPSG:4326, was updated on 2026-10-19, and exposes stable FRA arc IDs, from/to node IDs, right-of-way responsibility fields, trackage rights, subdivision/branch names, passenger/STRACNET flags, track counts, and segment lengths. FRA describes the U.S. data as 1:24,000 or better and states that the dataset is public-domain/unrestricted.

- FRA GIS source guide: https://railroads.fra.dot.gov/rail-network-development/maps-and-data/maps-geographic-information-system/maps-geographic
- NARN Lines FeatureServer: https://services.arcgis.com/xOi1kZaI0eWDREZv/arcgis/rest/services/NTAD_North_American_Rail_Network_Lines/FeatureServer/0
- NARN Nodes FeatureServer: https://services.arcgis.com/xOi1kZaI0eWDREZv/arcgis/rest/services/NTAD_North_American_Rail_Network_Nodes/FeatureServer/0
- Dataset catalogue: https://catalog.data.gov/dataset/north-american-rail-network-lines
- UP public maps include current system/common-line references and a historical Sacramento-to-Ogden Central Pacific route map: https://www.up.com/aboutup/reference/maps/

The NARN geometry is a source-backed rail-network representation, not a survey-grade track centerline, timetable, dispatch authority, or live train feed. Ownership, maintenance responsibility, trackage rights and dispatcher/operating responsibility are distinct attributes. Preserve them separately. A route must be assembled from connected FRFRANODE/TOFRANODE edges and corroborated against the selected prototype corridor; do not join merely nearby lines or infer one operator from one ownership field.

### New bounded FRA discovery tool

The repository now includes:

- `scripts/discover_fra_narn.py` — bounded, read-only query against the official NARN line FeatureServer. It requests source polylines and the stable network/ownership/operating-context attributes, retains the original ArcGIS response and retrieval timestamp, enforces a 10 MiB response cap, and fails rather than accepting a response marked `exceededTransferLimit`.
- `scripts/tests/test_discover_fra_narn.py` — offline tests for the Sierra AOI, coordinate validation, query parameters, service record limits, and response-shape handling.
- `.github/workflows/fra-narn-discovery.yml` — separate manually dispatchable and development-triggered metadata/geometry discovery workflow. The default bounded AOI is `-121.8,38.4,-119.5,39.9`, covering the Sacramento–Donner–Reno proving region. The exact result is retained as a 14-day Actions artifact.

This is the first real corridor data acquisition step, not a selected route yet. The first successful run must be inspected for feature count, transfer-limit state, source attributes, connected node graph and corridor continuity before route geometry is accepted. The query deliberately preserves all returned lines in the bounded AOI rather than silently selecting a railroad from an unverified code.

### Terrain resolution strategy

USGS 3DEP has a continuous 1/3 arc-second DEM baseline across the conterminous states (approximately 10 m north/south), while 1 m seamless tiles are being added as available and project-based source lidar coverage varies. For a long corridor, use the continuous DEM as the initial geographic surface, then substitute higher-resolution 1 m DEM or classified lidar only where actual tile footprints and metadata prove coverage. Do not advertise uniform 1 m coverage along Sacramento–Ogden.

Keep bare-earth DEM, digital surface model, classified lidar point cloud and derived triangle mesh as separate products. Every tile retains its own horizontal/vertical CRS, units, source dates, quality, nodata and source artifact identity. Physics owns reprojection/datum handling and terrain validation; FSM_REST does not triangulate or author terrain.

### First player-visible proof

The target is a real first-person trackside and locomotive-cab experience over the Sacramento–Donner Summit–Reno segment. The player must be able to walk to the locomotive, board it, look around from the cab while the train moves, and return to a table/route overview without losing simulation state. A deterministic train operating session/replay is sufficient for this proof; live train tracking is a separate provider/data product and is not a prerequisite.

The initial scene may use the continuous 10 m terrain baseline while higher-resolution tiles are discovered. The rail geometry, terrain, train motion, and illustrative scenic dressing must remain separately identified. The visual proof is accepted only when the first-person/cab scene is actually deployed and inspectable; a route map, architecture page, or fixed overhead canvas is not that proof.

No large raster or LAZ payload is routed through FSM_REST's string-body contract. The bounded FRA query returns ordinary JSON metadata and polyline geometry. Large terrain acquisition remains a host-owned bounded artifact/download path until the separate binary/streaming contract in issue #13 is proved.
