#!/usr/bin/env python3
"""Acquire one strictly bounded USGS 3DEP elevation GeoTIFF for the Sierra corridor.

The ImageServer chooses from its published multi-resolution DEM mosaic. The
result is a service export, not a claim of uniform native resolution or a raw
source lidar tile. Metadata and the exact output bytes are retained together.
"""
from __future__ import annotations

import argparse
from datetime import datetime, timezone
import hashlib
import json
import math
from pathlib import Path
import sys
import time
from urllib.error import HTTPError, URLError
from urllib.parse import urlencode, urljoin
from urllib.request import Request, urlopen

IMAGE_SERVER = (
    "https://elevation.nationalmap.gov/arcgis/rest/services/"
    "3DEPElevation/ImageServer"
)
DEFAULT_BBOX = "-120.36,39.29,-120.30,39.34"
MAX_IMAGE_BYTES = 10 * 1024 * 1024
MAX_DIMENSION = 2048
TIFF_SIGNATURES = (b"II*\x00", b"MM\x00*", b"II+\x00", b"MM\x00+")


def parse_bbox(value: str) -> tuple[float, float, float, float]:
    try:
        parts = tuple(float(part.strip()) for part in value.split(","))
    except ValueError as exc:
        raise argparse.ArgumentTypeError(
            "bbox must be west,south,east,north decimal degrees"
        ) from exc
    if len(parts) != 4:
        raise argparse.ArgumentTypeError("bbox must contain exactly four values")
    west, south, east, north = parts
    if not (-180 <= west < east <= 180 and -90 <= south < north <= 90):
        raise argparse.ArgumentTypeError("bbox bounds are invalid or reversed")
    if east - west > 0.5 or north - south > 0.5:
        raise argparse.ArgumentTypeError("terrain AOI must not exceed 0.5 degrees per side")
    return west, south, east, north


def build_export_url(bbox: tuple[float, float, float, float], width: int, height: int) -> str:
    if not (1 <= width <= MAX_DIMENSION and 1 <= height <= MAX_DIMENSION):
        raise ValueError(f"image dimensions must be between 1 and {MAX_DIMENSION}")
    params = {
        "bbox": ",".join(format(value, ".8g") for value in bbox),
        "bboxSR": "4326",
        "imageSR": "26910",
        "size": f"{width},{height}",
        "format": "tiff",
        "pixelType": "F32",
        "noData": "-9999",
        "noDataInterpretation": "esriNoDataMatchAny",
        "interpolation": "RSP_BilinearInterpolation",
        "f": "json",
    }
    return f"{IMAGE_SERVER}/exportImage?{urlencode(params)}"


def read_json(url: str, *, maximum_bytes: int = 1024 * 1024) -> tuple[int, str, dict]:
    request = Request(url, headers={
        "Accept": "application/json",
        "User-Agent": "TheSingularityWorkshop-FSM_REST-3DEP-Terrain/1.0",
    })
    for attempt in range(5):
        try:
            with urlopen(request, timeout=60) as response:
                status = response.status
                content_type = response.headers.get("Content-Type", "")
                body = response.read(maximum_bytes + 1)
                if len(body) > maximum_bytes:
                    raise ValueError("3DEP metadata response exceeded the 1 MiB safety limit")
            payload = json.loads(body)
            if not isinstance(payload, dict):
                raise ValueError("3DEP ImageServer metadata response must be a JSON object")
            if payload.get("error"):
                raise ValueError("3DEP ImageServer error: " + json.dumps(payload["error"]))
            return status, content_type, payload
        except HTTPError as exc:
            if exc.code != 429 and not 500 <= exc.code <= 599 or attempt == 4:
                raise
            time.sleep(min(30, 2 ** attempt))
        except (URLError, TimeoutError):
            if attempt == 2:
                raise
            time.sleep(2 ** attempt)
    raise RuntimeError("3DEP metadata request exhausted retries")


def read_tiff(url: str) -> tuple[int, str, bytes]:
    request = Request(url, headers={
        "Accept": "image/tiff,application/octet-stream",
        "User-Agent": "TheSingularityWorkshop-FSM_REST-3DEP-Terrain/1.0",
    })
    for attempt in range(3):
        try:
            with urlopen(request, timeout=90) as response:
                status = response.status
                content_type = response.headers.get("Content-Type", "")
                body = response.read(MAX_IMAGE_BYTES + 1)
                if len(body) > MAX_IMAGE_BYTES:
                    raise ValueError("3DEP GeoTIFF exceeded the 10 MiB safety limit")
                if not body.startswith(TIFF_SIGNATURES):
                    raise ValueError("3DEP export did not return a recognized TIFF signature")
                if "tiff" not in content_type.lower() and "octet-stream" not in content_type.lower():
                    raise ValueError("3DEP export returned unexpected content type: " + content_type)
                return status, content_type, body
        except HTTPError as exc:
            if exc.code != 429 and not 500 <= exc.code <= 599 or attempt == 2:
                raise
            time.sleep(min(15, 2 ** attempt))
        except (URLError, TimeoutError):
            if attempt == 2:
                raise
            time.sleep(2 ** attempt)
    raise RuntimeError("3DEP image request exhausted retries")


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--bbox", default=DEFAULT_BBOX, type=parse_bbox)
    parser.add_argument("--width", type=int, default=512)
    parser.add_argument("--height", type=int, default=550)
    parser.add_argument("--output-dir", type=Path,
                        default=Path("artifacts/sierra-3dep-terrain"))
    args = parser.parse_args()
    if not (1 <= args.width <= MAX_DIMENSION and 1 <= args.height <= MAX_DIMENSION):
        parser.error(f"--width and --height must be between 1 and {MAX_DIMENSION}")

    request_url = build_export_url(args.bbox, args.width, args.height)
    try:
        print("Requesting bounded 3DEP export metadata: " + request_url)
        metadata_status, metadata_type, metadata = read_json(request_url)
        image_href = metadata.get("href")
        if not isinstance(image_href, str) or not image_href.strip():
            raise ValueError("3DEP export metadata did not include an image href")
        image_url = urljoin(request_url, image_href)
        print("Downloading bounded 3DEP GeoTIFF: " + image_url)
        image_status, image_type, image_bytes = read_tiff(image_url)
    except (HTTPError, URLError, TimeoutError, ValueError, json.JSONDecodeError) as exc:
        print(f"3DEP terrain acquisition failed: {exc}", file=sys.stderr)
        return 2

    retrieved = datetime.now(timezone.utc).isoformat()
    bbox_text = ",".join(format(value, ".8g") for value in args.bbox)
    west, south, east, north = args.bbox
    latitude_mid = math.radians((south + north) / 2)
    approximate_width_m = (east - west) * 111320 * math.cos(latitude_mid)
    approximate_height_m = (north - south) * 111320
    output_dir = args.output_dir
    output_dir.mkdir(parents=True, exist_ok=True)
    dem_path = output_dir / "donner-summit-3dep-dem.tif"
    dem_path.write_bytes(image_bytes)
    digest = hashlib.sha256(image_bytes).hexdigest()

    evidence = {
        "schema": "fsm-rest.usgs-3dep-terrain-export.v1",
        "provider": "USGS 3D Elevation Program",
        "corridorId": "sacramento-ogden-central-corridor",
        "routeId": "sacramento-ogden-up-freight-candidate",
        "routeMeasureWindowKm": [160.68371587392565, 170.33427968251422],
        "routeReference": "FRA North American Rail Network UP-primary-owner candidate; infrastructure reference only",
        "routeOverlayArtifact": "donner-summit-route-segment.v1.json",
        "service": IMAGE_SERVER,
        "retrievedUtc": retrieved,
        "requestUrl": request_url,
        "imageUrl": image_url,
        "bboxWsen": bbox_text,
        "bboxSpatialReference": "EPSG:4326",
        "imageSpatialReferenceRequested": "EPSG:26910",
        "requestedWidth": args.width,
        "requestedHeight": args.height,
        "approximateGroundWidthMetres": round(approximate_width_m, 3),
        "approximateGroundHeightMetres": round(approximate_height_m, 3),
        "metadataHttpStatus": metadata_status,
        "metadataContentType": metadata_type,
        "imageHttpStatus": image_status,
        "imageContentType": image_type,
        "imageBytes": len(image_bytes),
        "imageSha256": digest,
        "imageMetadata": metadata,
        "artifact": dem_path.name,
        "evidenceClass": "bounded-usgs-3dep-multiresolution-dem-service-export",
        "nativeSourceResolution": "not inferred from requested output dimensions; inspect returned GeoTIFF/source metadata",
        "verticalDatumAndUnits": "must be read from returned GeoTIFF/service source metadata before Physics ingestion",
        "terrainUseStatus": "acquired-raster-requires-geotiff-metadata-validation-before-Physics-ingestion",
        "limitations": [
            "This is a dynamic service export, not the original source DEM or lidar point cloud.",
            "Requested pixel dimensions do not prove native source resolution.",
            "The service may mosaic source products of different dates/resolutions.",
            "Do not use the raster as a validated Physics terrain until CRS, vertical datum, units, nodata and geotransform are inspected.",
        ],
    }
    (output_dir / "terrain-evidence.json").write_text(
        json.dumps(evidence, indent=2, ensure_ascii=False) + "\n", encoding="utf-8"
    )
    report = [
        "# Donner Summit — USGS 3DEP bounded terrain export", "",
        f"- Retrieved (UTC): {retrieved}",
        f"- AOI (west,south,east,north): `{bbox_text}`",
        f"- Requested raster: {args.width} × {args.height}, Float32 GeoTIFF in EPSG:26910 (NAD83 / UTM zone 10N)",
        f"- Approximate ground extent: {approximate_width_m:.1f} m × {approximate_height_m:.1f} m",
        f"- Downloaded bytes: {len(image_bytes)}",
        f"- SHA-256: `{digest}`",
        f"- Artifact: `{dem_path.name}`",
        f"- Exact export request: {request_url}", "",
        "## Before Physics ingestion", "",
        "- Inspect the GeoTIFF geotransform, CRS, pixel size, band count, nodata and vertical units/datum.",
        "- Resolve the source mosaic metadata and actual source resolution; output width/height are not native resolution.",
        "- Preserve this exact raster and evidence JSON as one immutable source artifact.",
        "- Transform horizontal and vertical references explicitly; never assume metres or NAVD88 from EPSG:4326.",
        "- The image is bare-earth DEM data, not a DSM, building mesh, classified lidar cloud or finished terrain mesh.",
        "",
    ]
    (output_dir / "report.md").write_text("\n".join(report), encoding="utf-8")
    print(f"Saved bounded 3DEP GeoTIFF: {dem_path} ({len(image_bytes)} bytes)")
    print(f"SHA-256: {digest}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
