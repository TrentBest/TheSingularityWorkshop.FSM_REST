#!/usr/bin/env python3
"""Discover USGS 3DEP Lidar Point Cloud project footprints from the Elevation Index.

This is an independent metadata/footprint source, not a TNM product download.
It preserves the returned ArcGIS response and never downloads LAS/LAZ data.
"""
from __future__ import annotations

import argparse
from datetime import datetime, timezone
import json
from pathlib import Path
import sys
from urllib.error import HTTPError, URLError
from urllib.parse import urlencode
from urllib.request import Request, urlopen

LAYER = "https://index.nationalmap.gov/arcgis/rest/services/3DEPElevationIndex/MapServer/8"
DEFAULT_BBOX = "-122.36,47.58,-122.34,47.60"
FIELDS = ",".join((
    "workunit", "workunit_id", "project", "project_id",
    "collect_start", "collect_end", "ql", "spec", "horiz_crs",
    "vert_crs", "geoid", "lpc_pub_date", "lpc_link", "metadata_link",
))
MAX_RESPONSE_BYTES = 10 * 1024 * 1024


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
    return west, south, east, north


def extract_features(payload: object) -> list[dict]:
    if not isinstance(payload, dict):
        return []
    features = payload.get("features")
    if not isinstance(features, list):
        return []
    return [feature for feature in features if isinstance(feature, dict)]


def build_query(bbox: tuple[float, float, float, float], maximum: int) -> str:
    west, south, east, north = bbox
    params = {
        "where": "1=1",
        "geometry": f"{west:.8g},{south:.8g},{east:.8g},{north:.8g}",
        "geometryType": "esriGeometryEnvelope",
        "inSR": "4326",
        "spatialRel": "esriSpatialRelIntersects",
        "outFields": FIELDS,
        "returnGeometry": "true",
        "outSR": "4326",
        "resultRecordCount": maximum,
        "f": "json",
    }
    return f"{LAYER}/query?{urlencode(params)}"


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--bbox", default=DEFAULT_BBOX, type=parse_bbox)
    parser.add_argument("--max-results", type=int, default=50)
    parser.add_argument("--output-dir", type=Path,
                        default=Path("artifacts/3dep-index-discovery"))
    args = parser.parse_args()
    if not 1 <= args.max_results <= 100:
        parser.error("--max-results must be between 1 and 100")

    request_url = build_query(args.bbox, args.max_results)
    request = Request(request_url, headers={
        "Accept": "application/json",
        "User-Agent": "TheSingularityWorkshop-FSM_REST-3DEP-Index/1.0",
    })
    try:
        with urlopen(request, timeout=35) as response:
            status = response.status
            body = response.read(MAX_RESPONSE_BYTES + 1)
            content_type = response.headers.get("Content-Type", "")
    except HTTPError as exc:
        print(f"3DEP Elevation Index returned HTTP {exc.code}: {exc.reason}",
              file=sys.stderr)
        return 2
    except (URLError, TimeoutError) as exc:
        print(f"3DEP Elevation Index request failed: {exc}", file=sys.stderr)
        return 2

    if len(body) > MAX_RESPONSE_BYTES:
        print(f"3DEP response exceeded {MAX_RESPONSE_BYTES}-byte safety limit",
              file=sys.stderr)
        return 2
    try:
        payload = json.loads(body)
    except (UnicodeDecodeError, json.JSONDecodeError) as exc:
        print(f"3DEP response was not valid JSON: {exc}", file=sys.stderr)
        return 2
    if isinstance(payload, dict) and payload.get("error"):
        print("3DEP Elevation Index returned an ArcGIS error: "
              + json.dumps(payload["error"], ensure_ascii=False), file=sys.stderr)
        return 2

    features = extract_features(payload)
    retrieved = datetime.now(timezone.utc).isoformat()
    args.output_dir.mkdir(parents=True, exist_ok=True)
    evidence = {
        "schema": "fsm-rest.3dep-elevation-index-discovery.v1",
        "provider": "USGS 3DEP Elevation Index",
        "layer": LAYER,
        "retrievedUtc": retrieved,
        "httpStatus": status,
        "contentType": content_type,
        "requestUrl": request_url,
        "bboxWsen": ",".join(format(value, ".8g") for value in args.bbox),
        "requestedMaximum": args.max_results,
        "returnedFeatureCount": len(features),
        "exceededTransferLimit": (
            payload.get("exceededTransferLimit")
            if isinstance(payload, dict) else None
        ),
        "response": payload,
    }
    json_path = args.output_dir / "catalog-response.json"
    json_path.write_text(json.dumps(evidence, indent=2, ensure_ascii=False) + "\n",
                         encoding="utf-8")

    lines = [
        "# USGS 3DEP Elevation Index — lidar footprint discovery", "",
        f"- Retrieved (UTC): {retrieved}",
        "- Provider: USGS 3DEP Elevation Index, MapServer layer 8 (Lidar Point Cloud)",
        f"- AOI (west,south,east,north): `{evidence['bboxWsen']}`",
        f"- Returned footprint features: {len(features)}",
        f"- Transfer limit exceeded: {evidence['exceededTransferLimit']}",
        f"- Exact request: {request_url}", "",
        "## Returned footprint records", "",
    ]
    if features:
        for index, feature in enumerate(features, 1):
            attributes = feature.get("attributes", {})
            lines.extend([
                f"### Footprint {index}",
                "",
                f"- Project: {attributes.get('project')}",
                f"- Work unit: {attributes.get('workunit')}",
                f"- Collection: {attributes.get('collect_start')} to {attributes.get('collect_end')}",
                f"- Quality level: {attributes.get('ql')}",
                f"- Horizontal CRS: {attributes.get('horiz_crs')}",
                f"- Vertical CRS: {attributes.get('vert_crs')}",
                f"- Geoid: {attributes.get('geoid')}",
                f"- Point-cloud link: {attributes.get('lpc_link')}",
                f"- Metadata link: {attributes.get('metadata_link')}",
                "",
            ])
    else:
        lines.extend(["No footprint features were returned for this exact AOI.", ""])
    lines.extend([
        "## Interpretation guardrails", "",
        "- A returned polygon is catalogue footprint evidence, not a downloaded LAS/LAZ file.",
        "- Intersect the returned geometry with the AOI; do not infer coverage from project names.",
        "- Follow the metadata link and verify acquisition dates, quality, point classification,",
        "  horizontal/vertical CRS, units, geoid, exact file URL and byte size before selection.",
        "- Preserve the raw response, source identity, geometry and retrieval timestamp.",
        "- A zero-feature response applies only to this exact AOI/query and is not proof of",
        "  no 3DEP lidar elsewhere. Do not silently widen the AOI.",
        "- This response is not a terrain mesh and does not validate coordinate transforms.",
        "",
    ])
    report_path = args.output_dir / "report.md"
    report_path.write_text("\n".join(lines), encoding="utf-8")
    print(f"Saved 3DEP index evidence: {json_path}")
    print(f"Saved human-readable report: {report_path}")
    print(f"Returned footprint features: {len(features)}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
