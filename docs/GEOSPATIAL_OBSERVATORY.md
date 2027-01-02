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

A real high-detail candidate now exists in the Puget Sound region: the USGS 3DEP King County, Washington 2021 lidar deliveries. The published technical reports identify classified LAS 1.4 point clouds and 1.5-foot GeoTIFF products, including hydroflattened bare-earth DEMs and maximum-surface-height DSMs. The reports specify Washington State Plane North, NAD83 (2011), NAVD88 (GEOID18), and U.S. survey feet. See the [Delivery 1 technical report](https://rockyweb.usgs.gov/vdelivery/Datasets/Staged/Elevation/metadata/WA_KingCounty_2021_B21/WA_KingCo_1_2021/reports/WA_KingCounty_2021_B21_Lidar_Delivery_1_Technical_Data_Report.pdf) and [Delivery 2 technical report](https://prd-tnm.s3.amazonaws.com/StagedProducts/Elevation/metadata/WA_KingCounty_2021_B21/WA_KingCo_3_2021/reports/WA_KingCounty_2021_B21_Lidar_Delivery_2_Technical_Data_Report.pdf).



### Reproducible TNM and 3DEP index discovery — verified metadata result

The bounded Seattle/Elliott Bay request was executed for AOI `-122.36,47.58,-122.34,47.60`:

```text
https://tnmaccess.nationalmap.gov/api/v1/products?bbox=-122.36,47.58,-122.34,47.60&datasets=Lidar%20Point%20Cloud%20%28LPC%29&prodFormats=LAS%2CLAZ&max=50&outputFormat=JSON
```

The successful metadata-only run is [TNM / 3DEP discovery run #9](https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/52056820957). It returned six LAZ records from project `WA_KingCounty_2021_B21`, work unit `WA_KingCo_1_2021`, published 2021-11-18. Each record's **reported bounding box** intersects the AOI. The six candidate records and TNM-reported file sizes are:

| Candidate | Bytes | Approx. MB |
|---|---:|---:|
| King_2136 | 100,256,156 | 100.3 |
| King_2137 | 79,055,264 | 79.1 |
| King_2208 | 42,332,991 | 42.3 |
| King_2209 | 61,478,006 | 61.5 |
| King_2281 | 28,230,245 | 28.2 |
| King_2282 | 32,196,969 | 32.2 |
| **Total** | **343,549,631** | **343.5** |

An independent query to the official USGS 3DEP Elevation Index MapServer's Lidar Point Cloud layer returned one matching **project/work-unit polygon** for the same project and work unit. It reports QL1, collection dates 2021-04-01 through 2021-04-24, horizontal EPSG:6597, vertical EPSG:6360, and GEOID18. This is project-level index geometry, not six individual tile polygons. The TNM result supplies tile bounding boxes; exact per-tile footprint intersection has not yet been proven.

The project report specifies Washington State Plane North, NAD83 (2011), NAVD88 (GEOID18), and U.S. survey feet. The delivery technical report gives project/work-unit averages of 9.81 first-return points/m² and 2.61 ground-classified points/m². These are **averages across the delivery**, not per-tile guarantees. The published 1.5-foot GeoTIFF cell size is DEM ground-sample distance, not point-cloud spacing. See the [USGS project report](https://prd-tnm.s3.amazonaws.com/StagedProducts/Elevation/metadata/WA_KingCounty_2021_B21/USGS_WA_KingCounty_2021_B21_Project_Report.pdf) and [Delivery 1 technical report](https://prd-tnm.s3.amazonaws.com/StagedProducts/Elevation/metadata/WA_KingCounty_2021_B21/WA_KingCo_1_2021/reports/WA_KingCounty_2021_B21_Lidar_Delivery_1_Technical_Data_Report.pdf).

The repository includes [scripts/discover_tnm_lidar.py](../scripts/discover_tnm_lidar.py), [scripts/discover_3dep_lidar_index.py](../scripts/discover_3dep_lidar_index.py), their offline tests, and the isolated [Discover USGS 3DEP lidar products workflow](../.github/workflows/tnm-lidar-discovery.yml). The workflow runs provider discovery independently so one provider failure does not suppress the other, caps responses at 10 MiB and 100 records, and uploads exact JSON plus readable reports as 14-day artifacts. It does not download LAZ/GeoTIFF payloads or alter Pages content.

**Selection gate remains open:** no LAZ or GeoTIFF tile has been downloaded. Before selecting a first tile, obtain exact per-tile geometry (the project report identifies a delivery tile-index shapefile), compare the six footprints against the AOI, then validate the chosen file's header/WKT, point count, classification inventory, per-tile density, checksum, and source metadata. Preserve the source CRS and vertical datum; do not mix these elevations with NOAA bathymetry without an explicit datum transformation. The [NOAA King County metadata record](https://www.fisheries.noaa.gov/inport/item/78465) provides additional project context.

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

This page combines provider/architecture research with bounded, metadata-only 3DEP discovery evidence. The Puget Sound 3DEP project/work-unit and six candidate LAZ records are verified at catalogue/index level, but no LAZ/GeoTIFF payload has been downloaded or validated. FSM_REST does not yet consume AIS/ADS-B feeds, transform coordinate systems, build terrain meshes, or present a live 3D world; those capabilities must be implemented and tested in their owning repositories. No NuGet package is published by this work.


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


### First Sacramento–Donner–Reno acquisition results

The FRA workflow now performs three verified steps in one run: offline provider/route tests, bounded NARN line discovery, and connected candidate-route compilation. Successful run: https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/52223476056 (source commit `7a2efc6e0045c7fcf8321d1cca4cced3a33e08b5`). The retained artifact contains the original bounded NARN response and `sacramento-donner-reno-route.json`.

The compiler returned a candidate path with:
- 104 connected nodes and 103 source rail-line edges;
- 242.316 km NARN network length and 242.175 km geometry length;
- 6,677 original source polyline vertices;
- Sacramento and Reno endpoint snaps of 0.447 km and 0.213 km;
- Donner Summit within 0.907 km of the candidate path.

The selected path uses connected NARN edges with `RROWNER1=UP`. That is an explicit network candidate filter, not proof of dispatch authority, trackage rights, timetable or current train service. The source edge/node identities are retained. The output is geographic network geometry, not a surveyed track centerline, grade profile or operational route authorization.

### First USGS 3DEP elevation acquisition

The new `.github/workflows/sierra-terrain-acquisition.yml` workflow exports a bounded Donner Summit bare-earth DEM from the USGS 3DEP dynamic ImageServer. Successful run: https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/52223784244. Artifact: `donner-summit-3dep-terrain-52223784244` (artifact ID `18021760888`, retained 30 days).

The downloaded GeoTIFF was inspected after acquisition:
- 512 columns × 550 rows, one Float32 band;
- output CRS EPSG:26910 (NAD83 / UTM zone 10N);
- square 10.4248 m × 10.4248 m output pixels;
- nodata `-9999`, with 281,600 valid samples;
- sampled elevation values range 1,814.69–2,519.92 in the service output units;
- file SHA-256: `c79611e80b293952a3667f0bab32fb19c82439cad029453462e940af533d07a6`.

The service export is a bounded dynamic-mosaic result, not the original source DEM tile or lidar point cloud. Requested output dimensions do not establish native source resolution. USGS 3DEP documentation says CONUS DEM elevations are in meters and typically referenced to NAVD88, but this exported TIFF does not embed a vertical CRS/datum tag or source-tile lineage. Treat meters/NAVD88 as the expected 3DEP convention pending confirmation from the underlying source-product metadata; Physics must not silently assume it. The output's horizontal coordinate frame is explicitly EPSG:26910.

- USGS projection/datum FAQ: https://www.usgs.gov/faqs/what-projection-horizontal-datum-vertical-datum-and-resolution-a-usgs-digital-elevation-model
- USGS 3DEP 1/3 arc-second DEM catalogue: https://data.usgs.gov/datacatalog/data/USGS%3A3a81321b-c153-416f-98b7-cc8e5f0e17c3
- USGS 3DEP dynamic service and products: https://www.usgs.gov/3d-elevation-program/about-3dep-products-services

### Handoff to Physics and Experiences

The corridor plan is committed in Experiences at `experiences/ModelRailway/geography/sacramento-ogden-corridor.v1.json`. It assigns the three existing physical installations geographically:
- `freight-yard`: Sacramento / Roseville terminal and yard approaches;
- `intermediate-scenic`: Donner Summit / Sierra Nevada;
- `home-compact`: Truckee / Reno approach and eastbound staging.

Those are geographic assignments only. The current physical tables have not yet been rebound to real corridor rail geometry or terrain. Reno → Winnemucca → Elko → Ogden remains unsourced.

Physics issue #57 owns the next terrain ingestion step: inspect existing elevation-field APIs, define the EPSG:26910-to-world transform and vertical convention explicitly, import a bounded raster/heightfield with nodata/provenance, and validate sample/elevation/slope queries. Do not create a parallel Experiences terrain authority. The original GeoTIFF remains available in the 30-day workflow artifact while the repeatable acquisition pipeline is being connected to durable source storage.

The next visual milestone is a real terrain surface under the candidate railroad geometry, followed by the true trackside FPS/cab scene. Neither the route line nor this terrain export is yet rendered as a geographic 3D scene.


### Full Sacramento–Ogden freight corridor candidate

The seven-AOI workflow now compiles the full Sacramento–Ogden UP-owned freight mainline candidate. Successful run: https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/52227052485. Artifact ID: `18022337602`, retained 30 days.

- Seven overlapping bounded NARN AOIs; all seven completed without transfer-limit truncation.
- 4,140 unique source rail-line features after FRAARCID deduplication.
- 341 connected route nodes and 340 UP-primary-owner edges.
- 1,100.196 km by NARN network weights; 1,098.986 km by source geometry.
- 14,551 original polyline vertices.
- Sacramento endpoint snaps 0.447 km from the NARN node; Ogden UP mainline terminal approach snaps exactly to node 333226.
- Route references: Donner Summit (0.907 km from path), Truckee (0.108 km), Reno (0.121 km), Winnemucca (0.477 km), Elko (0.525 km), Wells (0.156 km).

The freight route deliberately uses `RROWNER1=UP` only. A separate optional terminal extension adds three UTF-owned `FRONTRUNNER NORTH` edges for which UP appears in trackage-rights fields. That extension is not part of the UP freight mainline and must not be represented as a freight route or proof of scheduled UP operation over the commuter line.

The successful artifact contains:
- `compiled/sacramento-ogden-route.json` — UP-owned freight mainline candidate;
- `compiled/sacramento-ogden-rights-terminal-extension.json` — optional three-edge terminal extension;
- `compiled/network-diagnostics.json` — owner counts and connected-component diagnostics;
- all seven original bounded AOI responses.

Experiences now maps its three physical installations to Sacramento/Roseville, Donner Summit/Sierra, and the Ogden UP mainline/Lakeside terminal approach in `experiences/ModelRailway/geography/sacramento-ogden-corridor.v1.json`. Those are geographic assignments, not yet scene bindings.

The real Donner Summit 3DEP raster is also represented by a coarse Physics `TerrainHeightField2D` fixture. Physics tests passed after decompressing and verifying the source-derived heightfield. The vertical datum remains unverified. The next integration milestone is an explicit WGS84-to-EPSG:26910 local transform for the Donner route slice, then Visualize surface manifestation and Trackside FPS grounding. No survey-grade rail profile, live traffic, or geographic 3D ride is claimed yet.


## Durable Sacramento–Ogden rail and terrain source data

The development branch now retains source-derived data products for the Model Railway geographic proving corridor.

Rail geometry:
- `data/rail/sacramento-ogden-up-freight-candidate.v1.json` — 340-edge, 341-node, 14,551-vertex FRA NARN UP-primary-owner candidate, 1,098.986 km;
- `data/rail/sacramento-ogden-up-rights-terminal-extension.v1.json` — separate optional rights-based Ogden terminal extension;
- `data/rail/donner-summit-route-segment.v1.json` — projected Donner subset clipped to the terrain sample-centre domain.

Terrain:
- `data/terrain/donner-summit-3dep-dem.tif` — original bounded USGS 3DEP ImageServer GeoTIFF export;
- `data/terrain/donner-summit-terrain-evidence.json` — retrieval request, response and raster digest;
- `data/terrain/donner-summit-heightfield.v2.json` — compressed Float32 grid for Physics.

The route compiler and terrain acquisition workflows persist these outputs on `development` after validating topology, bounds, sample layout, source hashes and explicit uncertainty. The route source remains FRA infrastructure network linework, not surveyed railhead geometry. The terrain source is a dynamic 3DEP mosaic export, not an original lidar point cloud; its horizontal CRS is EPSG:26910, but its GeoTIFF does not declare vertical units or datum. The Physics v2 contract therefore keeps horizontal metres separate from vertical unit `unknown`, with unverified datum/direction flags.

FSM_REST owns discovery, source evidence, acquisition and durable source-data delivery. It does not own GIS parsing, terrain physics, rendering, or Model Railway operating behavior. Physics owns heightfield sampling; Experiences compiles route windows and scene presentation; Renderer/Visualize manifest the terrain and route geometry.

### Tile-index source validation — delivery identity matters

A further public tile-index lead was checked before using it for the six TNM candidates. The WIFIRE Commons resource `spatial_extents_WA_KingCo_3_2021.json` explicitly describes per-tile LAZ footprints and download links, but its dataset identity is **`WA_KingCo_3_2021`**. The six candidates above belong to **`WA_KingCo_1_2021`**. The WIFIRE resource is therefore not a valid footprint join for those six records and must not be substituted merely because both names share the King County 2021 project prefix.

- WIFIRE dataset and GeoJSON resource: https://wifire-data.sdsc.edu/dataset/wa_kingco_3_2021
- Delivery 1 technical report (verified document URL): https://rockyweb.usgs.gov/vdelivery/Datasets/Staged/Elevation/metadata/WA_KingCounty_2021_B21/WA_KingCo_1_2021/reports/WA_KingCounty_2021_B21_Lidar_Delivery_1_Technical_Data_Report.pdf
- NOAA InPort's 2021 King County record independently confirms LAS 1.4 tiles and 4,500 US-survey-foot tile dimensions, but does not by itself supply the required six Delivery 1 footprints: https://www.fisheries.noaa.gov/inport/item/78465
- USGS WESM spatial metadata GeoPackage and its schema guidance: https://rockyweb.usgs.gov/vdelivery/Datasets/Staged/Elevation/metadata/WESM.gpkg and https://rockyweb.usgs.gov/outgoing/TNM_Help/Documents/EPSG_Code_and_Projection.pdf (the documented `workunit`, `workunit_id`, `project`, and geometry attributes support work-unit identity/extent checks; this is not evidence of per-LAZ tile footprints).

The Delivery 1 report itself identifies Work Unit ID **218210**, acquisition in the western half of King County including Seattle/Puget Sound, and lists both Delivery 1 and Delivery 2 tile-index shapefiles. Its containing S3 directory is named `WA_KingCo_2_2021`, which conflicts with the report's own Delivery 1 identity and Work Unit ID; treat the document contents as the product identity and the directory label as an unresolved catalog/path anomaly. Do not infer that the report belongs to Work Unit 230043 / `WA_KingCo_2_2021` simply from the parent directory name. The project report maps `WA_KingCo_1_2021` to Work Unit ID 218210 and `WA_KingCo_2_2021` to 230043.

A separate official USGS OPR publication directory is now confirmed at `https://rockyweb.usgs.gov/vdelivery/Datasets/Staged/Elevation/OPR/Projects/WA_KingCounty_2021_B21/WA_KingCo_1_2021/`. Its `metadata/` subdirectory lists per-tile XML records (for example `USGS_OPR_WA_KingCounty_2021_B21_be_King_0111.xml`) for the OPR bare-earth elevation products. This is a useful tile-level metadata discovery path, but it is a DEM-product metadata catalogue, not the Delivery 1 classified-LAZ Tile Index and not proof of the six LAS/LAZ footprint geometries. Do not join those XML records to the six LAZ candidates by similar project naming or tile numbering without an explicit stable identity/source-URL match and verified spatial semantics. The project directory also exposes a VRT mosaic and a file-download link manifest; neither is being treated as the missing LAZ tile-index shapefile.

The report specifies Washington State Plane North, NAD83 (2011), NAVD88 (GEOID18), and U.S. survey feet. The next acceptable evidence is the actual **Delivery 1 Tile Index** artifact or a catalogued spatial index explicitly tied to Work Unit ID 218210 / `WA_KingCo_1_2021`. Join candidates by stable tile identity or exact source URL, then intersect their actual polygon geometry with the Elliott Bay AOI. A TNM bounding rectangle remains a coarse discovery bound, not a substitute for the tile polygon. Until that matching index is found, retain all six candidates as unselected metadata and do not download a LAZ payload.

### USGS LPC Delivery 1 point-cloud catalogue — exact candidate linkage found

The official USGS **LPC** project tree is distinct from the **OPR** bare-earth raster tree and is rooted at the same Delivery 1 work-unit path:

- LPC Delivery 1 project root: https://rockyweb.usgs.gov/vdelivery/Datasets/Staged/Elevation/LPC/Projects/WA_KingCounty_2021_B21/WA_KingCo_1_2021/
- LPC LAZ directory: https://rockyweb.usgs.gov/vdelivery/Datasets/Staged/Elevation/LPC/Projects/WA_KingCounty_2021_B21/WA_KingCo_1_2021/LAZ/
- LPC per-tile metadata directory: https://rockyweb.usgs.gov/vdelivery/Datasets/Staged/Elevation/LPC/Projects/WA_KingCounty_2021_B21/WA_KingCo_1_2021/metadata/
- LPC file-download manifest: https://rockyweb.usgs.gov/vdelivery/Datasets/Staged/Elevation/LPC/Projects/WA_KingCounty_2021_B21/WA_KingCo_1_2021/0_file_download_links.txt
- LPC browse directory: https://rockyweb.usgs.gov/vdelivery/Datasets/Staged/Elevation/LPC/Projects/WA_KingCounty_2021_B21/WA_KingCo_1_2021/browse/
- OPR bare-earth raster project tree (different product family): https://rockyweb.usgs.gov/vdelivery/Datasets/Staged/Elevation/OPR/Projects/WA_KingCounty_2021_B21/WA_KingCo_1_2021/

The LPC project root exposes LAZ/, metadata/, browse/, the 213,510-byte 0_file_download_links.txt manifest, and WA_KingCo_1_2021.vpc. The manifest contains exact USGS LAZ source URLs for all six TNM candidates previously discovered in the same work unit: King_2136, King_2137, King_2208, King_2209, King_2281, and King_2282. The LPC metadata directory independently lists per-tile XML records with those exact six matching basenames. This is materially stronger than the earlier browse-image-only lead: it establishes a stable basename/source-file linkage from the six TNM records into the official WA_KingCo_1_2021 LPC publication tree.

**Still not yet proved:** the six XML bodies have not yet been inspected for their spatial bounding elements/CRS, and the .vpc collection file has not yet been parsed. The report-listed Delivery 1 Tile Index shapefile is still not located as a named artifact. Therefore the exact source-file linkage is now established, but the six exact tile polygons and Elliott Bay intersection are not yet certified. Do not infer polygon geometry from filenames or browse images, and do not download LAZ payloads until the metadata/VPC spatial evidence is validated.


### Public AWS EPT representation — project-level streaming source confirmed

A second, cloud-streamable representation is now corroborated for the same Delivery 1 work unit:

- Exact EPT descriptor URL: https://s3-us-west-2.amazonaws.com/usgs-lidar-public/WA_KingCo_1_2021/ept.json
- AWS Open Data registry: https://registry.opendata.aws/usgs-lidar/
- AWS STAC catalogue entry point: https://usgs-lidar-stac.s3.us-west-2.amazonaws.com/ept/catalog.json

The AWS registry describes the public bucket as Entwine Point Tiles (EPT), a lossless, full-density, streamable octree representation, and distinguishes it from the more complete requester-pays raw-LAZ bucket. A PDAL issue includes an actual readers.ept pipeline referencing the exact `WA_KingCo_1_2021/ept.json` URL and uses an AOI polygon in Web Mercator coordinates. This independently corroborates the descriptor path and the EPSG:3857 query-coordinate convention previously found in downstream Seattle-area use.

A separate published analysis reports approximately 31.0 billion points and 8.3 points/m² for `WA_KingCo_1_2021`; treat those as secondary, project-level figures rather than authoritative per-tile measurements. The USGS/NOAA King County record separately documents 4,500 U.S. survey-foot LAS tile dimensions and the project CRS as Washington State Plane North (EPSG:6597) with NAVD88 height (ftUS), while the public EPT representation is reprojected to EPSG:3857 for its horizontal coordinates. These are different representations: preserve each representation's CRS and vertical convention explicitly and never pass native EPSG:6597 coordinates to the EPT reader.

**Important boundary:** the EPT descriptor and its hierarchy were not successfully retrieved and parsed during this investigation; the STAC catalogue root was reachable but its linked collection/item structure was not enumerated. Therefore this confirms a promising project-level streaming acquisition route, not the six candidate LAZ tile footprints, EPT hierarchy bounds, or Elliott Bay tile-level coverage. It does not replace the Delivery 1 Tile Index. The six TNM candidates remain unselected, and no LAZ/EPT payload has been downloaded. The next proof is to enumerate the STAC collection or retrieve `ept.json` plus hierarchy metadata, extract exact project and node bounds, and determine whether the six candidate source files can be joined to EPT nodes or whether the official Delivery 1 tile-index shapefile must still be obtained separately.

Evidence:
- AWS registry description, public EPT characteristics, region and STAC link: https://registry.opendata.aws/usgs-lidar/
- PDAL's exact EPT descriptor reference and EPSG:3857 AOI pipeline: https://github.com/PDAL/PDAL/issues/4700
- NOAA King County metadata: https://www.fisheries.noaa.gov/inport/item/78465
- Secondary project-level point-count/density analysis: https://gh.poscat.moe/bdgroves/project-kiva

### Official 3DEP Elevation Index service — queryable work-unit coverage

The USGS 3DEP Elevation Index is an additional official, queryable discovery surface:
- Service: https://index.nationalmap.gov/arcgis/rest/services/3DEPElevationIndex/MapServer
- Lidar Point Cloud feature layer (layer 8): https://index.nationalmap.gov/arcgis/rest/services/3DEPElevationIndex/MapServer/8
- USGS overview: https://apps.nationalmap.gov/lidar-explorer/

The service describes downloadable DEM and elevation-source availability and is refreshed weekly. Layer 8 is a polygon feature layer whose display field is `workunit`. Its published attributes include `workunit`, `workunit_id`, `project`, `project_id`, `collect_start`, `collect_end`, `ql`, `horiz_crs`, `vert_crs`, `lpc_pub_date`, `lpc_link`, and `metadata_link`. It supports JSON/GeoJSON/PBF queries and geometry return. A targeted ArcGIS REST query can filter `workunit = 'WA_KingCo_1_2021'`, request the identity/CRS/source-link fields, and return the work-unit polygon in a chosen output spatial reference.

**Scope limitation:** this layer represents work-unit coverage polygons, not the individual classified-LAZ tile footprints. It is useful for authoritative work-unit identity, broad coverage, CRS, collection dates and source discovery; it cannot by itself certify which of King_2136, King_2137, King_2208, King_2209, King_2281 or King_2282 intersects the Elliott Bay AOI. The six LAZ candidates therefore remain unselected. Do not mistake a work-unit polygon or its bounding box for a tile polygon.

The next exact-geometry gate remains the Delivery 1 Tile Index shapefile or validated per-tile spatial metadata. The ArcGIS layer is a durable provider-discovery fallback and cross-check, not a replacement for that gate.

Evidence:
- USGS 3DEP Elevation Index service description, product layers, refresh cadence and spatial reference: https://index.nationalmap.gov/arcgis/rest/services/3DEPElevationIndex/MapServer
- Lidar Point Cloud layer schema and polygon geometry: https://index.nationalmap.gov/arcgis/rest/services/3DEPElevationIndex/MapServer/8
- USGS LidarExplorer description of the service and AOI workflow: https://apps.nationalmap.gov/lidar-explorer/
- USGS WESM description (work-unit-level spatial metadata): https://www.usgs.gov/3d-elevation-program/3dep-spatial-metadata

### Washington DNR Lidar Portal — additional King County West 2021 catalogue lead

The Washington State Department of Natural Resources Lidar Portal publicly lists **King County West 2021** and **King County East 2021** projects, each with point-cloud, DTM, DSM and metadata product entries. The USGS Delivery 1 technical report describes Delivery 1 as the western half of the King County project, making the DNR **King County West 2021** entry a plausible additional catalogue path for the same general delivery area.

- Portal: https://lidarportal.dnr.wa.gov/
- Portal help and AOI tiled-download workflow: https://lidarportal.dnr.wa.gov/help.html
- Public project catalogue endpoint: https://lidarportal.dnr.wa.gov/project
- Delivery 1 technical report: https://prd-tnm.s3.amazonaws.com/StagedProducts/Elevation/metadata/WA_KingCounty_2021_B21/WA_KingCo_2_2021/reports/WA_KingCounty_2021_B21_Lidar_Delivery_1_Technical_Data_Report_REV20220913%20-%20signed.pdf

An independently maintained downloader documents the portal catalogue response as a list of project records containing project IDs and dataset IDs, and constructs AOI-specific download requests through the portal's `/download` endpoint. Its implementation explicitly labels catalogue extents as bounding boxes rather than exact survey footprints: https://fetchez.readthedocs.io/en/latest/_modules/fetchez/modules/wadnr.html

**Identity is not yet established.** The portal's project name is not proof that it is the same product as USGS `WA_KingCo_1_2021`, Work Unit ID 218210. Nor does the portal listing alone link individual point-cloud tiles to the six TNM LAZ candidates. The portal's documented AOI workflow is a new route to test for tiled selection, but its exact response geometry and source identifiers must be inspected before use.

Next proof: retrieve the portal's `/project` record for King County West 2021, record project/dataset IDs and product metadata, then inspect an AOI-only tiled-download response without downloading the data payload. Accept a tile only if its spatial geometry and stable identity/source URL can be matched to the official Delivery 1 LPC record.

This is a catalogue lead only. The six candidates remain unselected, no LAZ/EPT payload has been downloaded, and no replacement for the Delivery 1 Tile Index has yet been proven.

### Independently named Seattle DSM raster tiles — useful cross-check, not LAZ tile index

A 2026 ICLR paper, *Sat3DGen: Comprehensive Street-Level 3D Scene Generation from Single Satellite Image*, documents a Seattle ground-truth DSM preparation workflow based on Washington DNR's **King County West 2021** collection. Its appendix says the authors selected six GeoTIFF tiles covering their Seattle VIGOR-OOD test imagery, and describes indexing each raster's own metadata/bounds for spatial lookup. The paper reports positional error below 5.6 cm at 95% confidence for the source data.

The paper's released source code makes the six raster filenames explicit:
- `king_county_west_2021_dsm_87.tif`
- `king_county_west_2021_dsm_88.tif`
- `king_county_west_2021_dsm_89.tif`
- `king_county_west_2021_dsm_90.tif`
- `king_county_west_2021_dsm_111.tif`
- `king_county_west_2021_dsm_112.tif`

The script's default list is in `DSM_processing/processing_DSM_pair_from_txt.py` in the authors' public repository. It opens each GeoTIFF with Rasterio, reads the file CRS and raster bounds, transforms the bounds to WGS84, and uses those raster extents to find candidates for each satellite-image footprint. The code also documents that the portal's reprocessed DEM raster elevations are in feet and converts them to meters for its output.

**Critical product distinction:** these are six named **DSM GeoTIFF raster tiles**, not classified-LAS/LAZ point-cloud tiles. Their numeric suffixes (87, 88, 89, 90, 111, 112) are not proven to correspond to USGS LAZ names (King_2136, King_2137, King_2208, King_2209, King_2281, King_2282). The authors' script reads raster bounds only after the user has obtained the files; it does not publish those bounds or establish a join to the LAZ catalogue. This is nevertheless a reproducible independent Seattle-area raster product shortlist and a route to compare raster coverage against the point-cloud work unit once the raster files or their metadata are available.

Evidence:
- Sat3DGen paper appendix D.1–D.2: https://openreview.net/pdf/a21dba873ccdd7d78df8e08316ed2881616866af.pdf (Seattle DSM source, six tiles, spatial indexing and alignment workflow).
- Authors' tile-name list and raster-bound indexing implementation: https://github.com/qianmingduowan/Sat3DGen/blob/main/DSM_processing/processing_DSM_pair_from_txt.py
- Washington DNR portal project catalogue: https://lidarportal.dnr.wa.gov/

Next proof: retrieve metadata or lightweight headers for these six exact DSM rasters and record each file's CRS, transform, bounds, pixel size, vertical units/datum, NoData and source URL. Compare those raster footprints with the Elliott Bay AOI and Delivery 1 work-unit identity, but do not infer LAZ identity from the shared project name. Keep the six TNM LAZ candidates unselected until their own exact footprints are established.


### NOAA catalog cross-check — USGS hydroflattened DEM is a separate OPR raster product

NOAA's InPort record **2021 USGS Lidar DEM: King County, WA** (GUID `gov.noaa.nmfs.inport:78465`, short name `wa2021_kingco_dem_m13742`) independently identifies the USGS 2021 King County collection and links its Delivery 1 report to the same `WA_KingCo_1` identity used above. The record states that classified LAS 1.4 and hydroflattened raster DEMs were delineated in 4,500 U.S. survey-foot tiles; the DEM cell size is 1.5 feet, 32-bit float. It identifies horizontal CRS EPSG:6597 (NAD83(2011) / Washington North, ftUS) and vertical CRS EPSG:6360 (NAVD88 height, ftUS), and describes acquisition from 2021-04-01 through 2021-09-07.

The NOAA record exposes the official USGS AWS **OPR** GeoTIFF directory for Delivery 1:
`https://prd-tnm.s3.amazonaws.com/index.html?prefix=StagedProducts/Elevation/OPR/Projects/WA_KingCounty_2021_B21/WA_KingCo_1_2021/TIFF/`

This gives us an additional official raster product family and a stable work-unit cross-check. It does **not** identify the six DNR DSM filenames above: NOAA's linked source is the USGS OPR hydroflattened DEM directory, whereas Sat3DGen's named files are DNR DSM products. Nor does a shared 4,500-foot tiling description establish one-to-one tile identity; exact raster footprints and product metadata are still required before joining any DEM/DSM tile to a classified LAZ tile.

Evidence:
- NOAA InPort metadata record, including product description, cell size, CRS, access constraints, Delivery 1 report link and AWS source directory: https://www.fisheries.noaa.gov/inport/item/78465
- Official USGS AWS OPR project directory: https://prd-tnm.s3.amazonaws.com/index.html?prefix=StagedProducts/Elevation/OPR/Projects/WA_KingCounty_2021_B21/
- Delivery 1 TIFF subdirectory: https://prd-tnm.s3.amazonaws.com/index.html?prefix=StagedProducts/Elevation/OPR/Projects/WA_KingCounty_2021_B21/WA_KingCo_1_2021/TIFF/

Next proof: enumerate the OPR TIFF object names and inspect lightweight GeoTIFF metadata where available. Keep OPR DEM, DNR DSM and classified LAZ as separate product identities until exact geometry and provenance demonstrate a valid relationship.


### Live TNM Access result — all six catalogue records captured through FSM_REST

The updated `UsTnmApiPicker` sample now prints every returned product record and its available source metadata rather than truncating the list to five. The GitHub Actions live proof on 2026-12-31 returned HTTP 200 and six records (the source also reported total=6) for the bounded Seattle / Elliott Bay query `-122.36,47.58,-122.34,47.60` using the USGS TNM Access API through `RestOperationExecutor` and `HttpClientRestTransport`.

| LAZ product | Product ID | Bytes | Catalogue extent (WGS84) |
|---|---|---:|---|
| King_2136 | `619ce217d34eb622f69442a9` | 100,256,156 | -122.3748179894,-122.3562275969,47.5693748637,47.5819547059 |
| King_2137 | `619ce1a9d34eb622f6943ceb` | 79,055,264 | -122.3565883506,-122.3380021028,47.5696204394,47.5821974179 |
| King_2208 | `619ce1ced34eb622f6943e1f` | 42,332,991 | -122.3751832730,-122.3565883919,47.5817091000,47.5942889971 |
| King_2209 | `619ce186d34eb622f6943c03` | 61,478,006 | -122.3569493166,-122.3383585821,47.5819547338,47.5945317666 |
| King_2281 | `619ce16bd34eb622f6943b4f` | 28,230,245 | -122.3755487297,-122.3569493579,47.5940433331,47.6066232847 |
| King_2282 | `619ce206d34eb622f694418b` | 32,196,969 | -122.3573104537,-122.3387152304,47.5942890251,47.6068661117 |

All six catalogue rectangles intersect the requested AOI. The response also supplied each official Rockyweb LAZ download URL under the `WA_KingCo_1_2021/LAZ/` directory and publication date `2021-11-18`.

**Interpretation boundary:** these are TNM catalogue bounding extents, not the Delivery 1 Tile Index polygon geometries. They establish a complete, reproducible six-record catalogue shortlist for this AOI, but do not yet prove the exact footprint or edge coverage of each LAZ file. All six remain candidates; none is selected or downloaded. The separate Delivery 1 Tile Index / per-file spatial metadata gate remains open.

The live workflow and full per-record output are recorded here:
https://github.com/TrentBest/TheSingularityWorkshop.FSM_REST/actions/runs/52879496256

This live request is a real API proof, not a fixture. The deterministic offline fixture remains a separate test path.


### Per-file LAS header cross-check — King_2282

A reproducible third-party processing script provides a per-file header check for **King_2282**. Its README identifies the exact official USGS LAZ URL and ScienceBase item `619ce206d34eb622f694418b`. The script downloads that LAZ, verifies SHA-256 `cfceeda5525b335ba523613b9837c650d72d7cc40b8c32d22c18ff7344124ab3`, opens it with laspy, checks the expected 6,373,072-point count and parsed CRS, and writes the source bounds directly from `header.mins` / `header.maxs`.

Recorded native header bounds:

| Axis | Minimum | Maximum |
|---|---:|---:|
| Easting (EPSG:6597, US survey feet) | 1,264,500.00 | 1,268,999.99 |
| Northing (EPSG:6597, US survey feet) | 220,500.00 | 224,999.99 |
| Elevation (EPSG:6360, US survey feet) | -732.61 | 848.75 |

Transforming the four horizontal bounds corners from EPSG:6597 to WGS84 gives this envelope:

- West: -122.3573104536559
- South: 47.594289025088656
- East: -122.3387152304017
- North: 47.60686611167728

That matches the live TNM catalogue extent for product ID `619ce206d34eb622f694418b` to the published precision (catalogue W/S/E/N: -122.3573104537, 47.5942890251, -122.3387152304, 47.6068661117). This is a strong independent validation that the TNM extent for **this specific tile** reflects its LAS header bounds rather than an unrelated broad project rectangle. The Seattle AOI intersects that verified header envelope.

**Limit:** this is a rectangular LAS header envelope, not a recovered Delivery 1 Tile Index polygon, and it does not prove uniform point occupancy at every location inside the envelope. The source file was not downloaded by this repository; the evidence is the third-party script and its pinned checksum/metadata. Do not automatically promote the other five TNM extents to header-verified status until their own source headers or equivalent independently checkable metadata are obtained.

Evidence:
- Third-party processing README (describes source download, checksum, point count and CRS): https://github.com/BertCh/luma-contributors/blob/17d632e1b246b97a23ec0f2b48571105486cb786/examples/deck/spatial-analysis-showcase/scripts/data/lidar-ground/README.md
- Script reading the actual LAS header bounds and verifying the pinned source checksum: https://github.com/BertCh/luma-contributors/blob/17d632e1b246b97a23ec0f2b48571105486cb786/examples/deck/spatial-analysis-showcase/scripts/data/lidar-ground/process.py
- Published source metadata and exact header bounds: https://github.com/BertCh/luma-contributors/blob/17d632e1b246b97a23ec0f2b48571105486cb786/examples/deck/spatial-analysis-showcase/public/data/lidar-ground/metadata.json
- USGS ScienceBase item: https://www.sciencebase.gov/catalog/item/619ce206d34eb622f694418b
- Official USGS LAZ source: https://rockyweb.usgs.gov/vdelivery/Datasets/Staged/Elevation/LPC/Projects/WA_KingCounty_2021_B21/WA_KingCo_1_2021/LAZ/USGS_LPC_WA_KingCounty_2021_B21_King_2282.laz
