#!/usr/bin/env python3
"""Convert a bounded USGS 3DEP GeoTIFF into a Physics heightfield source sample.

Horizontal CRS/unit and raster geotransform are retained from GeoTIFF metadata.
Vertical unit/datum are never inferred when the service omits them.
"""
from __future__ import annotations

import argparse
import base64
from datetime import datetime, timezone
import hashlib
import json
from pathlib import Path
import sys
import zlib

import numpy as np
import rasterio


def convert_dem(raster_path: Path, evidence_path: Path) -> dict:
    evidence = json.loads(evidence_path.read_text(encoding="utf-8"))
    raster_bytes = raster_path.read_bytes()
    raster_sha = hashlib.sha256(raster_bytes).hexdigest()
    if evidence.get("imageSha256") != raster_sha:
        raise ValueError("GeoTIFF SHA-256 does not match the acquisition evidence.")

    with rasterio.open(raster_path) as dataset:
        if dataset.driver != "GTiff" or dataset.count != 1:
            raise ValueError("Expected a single-band GeoTIFF terrain raster.")
        if dataset.crs is None or dataset.crs.to_epsg() != 26910:
            raise ValueError("Donner raster must declare horizontal CRS EPSG:26910.")
        transform = dataset.transform
        if transform.a <= 0 or transform.e >= 0 or abs(transform.b) > 1e-12 or abs(transform.d) > 1e-12:
            raise ValueError("Only north-up, unrotated rasters with positive X and negative Y pixel scale are supported.")
        if dataset.dtypes[0] != "float32":
            raise ValueError("Expected Float32 elevation samples.")
        if dataset.nodata is None:
            raise ValueError("Raster must declare nodata so missing samples can be rejected.")
        masked = dataset.read(1, masked=True)
        if np.ma.getmaskarray(masked).any():
            raise ValueError("Raster contains nodata samples; Physics heightfields do not silently fill gaps.")
        values = np.asarray(masked, dtype="<f4")
        if not np.isfinite(values).all():
            raise ValueError("Raster contains non-finite elevation samples.")

        # Physics row zero is the southernmost row; GeoTIFF row zero is northernmost.
        south_to_north = np.ascontiguousarray(np.flipud(values), dtype="<f4")
        raw = south_to_north.tobytes(order="C")
        compressed = zlib.compress(raw, level=9)
        width = dataset.width
        height = dataset.height
        cell_width = float(transform.a)
        cell_height = float(-transform.e)
        origin_x = float(transform.c + (cell_width / 2.0))
        origin_y = float(dataset.bounds.bottom + (cell_height / 2.0))
        sample_bounds = {
            "minX": origin_x,
            "minY": origin_y,
            "maxX": origin_x + ((width - 1) * cell_width),
            "maxY": origin_y + ((height - 1) * cell_height),
        }
        minimum = float(south_to_north.min())
        maximum = float(south_to_north.max())
        mean = float(south_to_north.mean())
        standard_deviation = float(south_to_north.std())

    compressed_sha = hashlib.sha256(compressed).hexdigest()
    raw_sha = hashlib.sha256(raw).hexdigest()
    return {
        "schema": "physics.terrain-heightfield-source-sample.v2",
        "tileId": "donner-summit-3dep-dem",
        "source": {
            "provider": evidence.get("provider"),
            "service": evidence.get("service"),
            "requestUrl": evidence.get("requestUrl"),
            "imageUrl": evidence.get("imageUrl"),
            "retrievedUtc": evidence.get("retrievedUtc"),
            "rasterArtifact": raster_path.name,
            "rasterBytes": len(raster_bytes),
            "rasterSha256": raster_sha,
            "evidenceSchema": evidence.get("schema"),
            "corridorId": evidence.get("corridorId"),
            "routeId": evidence.get("routeId"),
            "routeMeasureWindowKm": evidence.get("routeMeasureWindowKm"),
            "evidenceClass": evidence.get("evidenceClass"),
        },
        "heightField": {
            "width": width,
            "height": height,
            "originX": origin_x,
            "originY": origin_y,
            "originIsCellCentre": True,
            "cellWidth": cell_width,
            "cellHeight": cell_height,
            "coordinateFrameId": "EPSG:26910",
            "verticalDatum": "UNVERIFIED:USGS-3DEP-IMAGE-SERVICE-vertical-datum-not-declared",
            "linearUnit": "metre",
            "verticalUnit": "unknown",
            "positiveVerticalDirection": "unverified-up",
            "rowOrder": "south-to-north",
            "columnOrder": "west-to-east",
            "encoding": "zlib-base64-f32le",
            "baseElevation": None,
            "quantization": None,
            "minimumElevation": minimum,
            "maximumElevation": maximum,
            "meanElevation": mean,
            "standardDeviation": standard_deviation,
            "nodataValue": None,
            "sampleBounds": sample_bounds,
            "dataSha256": compressed_sha,
            "uncompressedDataSha256": raw_sha,
            "dataBase64": base64.b64encode(compressed).decode("ascii"),
        },
        "usage": "Real bounded USGS 3DEP ImageServer Float32 export. Horizontal units are metres from EPSG:26910; vertical datum and units are not declared by the acquired GeoTIFF and remain unverified.",
        "limitations": [
            "This is a dynamic 3DEP ImageServer mosaic export, not an original source DEM tile or lidar point cloud.",
            "Requested output pixel spacing is not a claim of uniform native source resolution.",
            "Vertical unit and datum are not declared by this GeoTIFF; do not use for authoritative rail grades or surveyed elevations.",
            "The surface is bare-earth elevation data, not a DSM, building mesh, classified lidar cloud, or finished terrain mesh.",
        ],
    }


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--raster", type=Path, required=True)
    parser.add_argument("--evidence", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    try:
        result = convert_dem(args.raster, args.evidence)
        args.output.parent.mkdir(parents=True, exist_ok=True)
        args.output.write_text(json.dumps(result, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    except (OSError, ValueError, json.JSONDecodeError, rasterio.errors.RasterioError) as exc:
        print(f"Could not convert USGS 3DEP raster to Physics heightfield: {exc}", file=sys.stderr)
        return 2
    print(
        f"PHYSICS_HEIGHTFIELD={args.output} "
        f"GRID={result['heightField']['width']}x{result['heightField']['height']} "
        f"CRS=EPSG:26910 VERTICAL_UNIT=unknown "
        f"SHA256={result['heightField']['dataSha256']}"
    )
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
