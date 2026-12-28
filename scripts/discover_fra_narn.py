#!/usr/bin/env python3
"""Discover bounded FRA North American Rail Network (NARN) line geometry.

This retrieves rail-infrastructure metadata and polyline geometry only. It does
not infer a route, select an operator, or claim a specific train service.
"""
from __future__ import annotations

import argparse
from datetime import datetime, timezone
import json
from pathlib import Path
import sys
import time
from urllib.error import HTTPError, URLError
from urllib.parse import urlencode
from urllib.request import Request, urlopen

LAYER = (
    "https://services.arcgis.com/xOi1kZaI0eWDREZv/arcgis/rest/services/"
    "NTAD_North_American_Rail_Network_Lines/FeatureServer/0"
)
DEFAULT_BBOX = "-121.8,38.4,-119.5,39.9"
MAX_RESPONSE_BYTES = 10 * 1024 * 1024
MAX_RECORDS = 2000
FIELDS = ",".join((
    "OBJECTID", "FRAARCID", "FRFRANODE", "TOFRANODE", "STATEAB",
    "COUNTRY", "RROWNER1", "RROWNER2", "RROWNER3", "TRKRGHTS1",
    "TRKRGHTS2", "TRKRGHTS3", "TRKRGHTS4", "TRKRGHTS5", "TRKRGHTS6",
    "TRKRGHTS7", "TRKRGHTS8", "TRKRGHTS9", "DIVISION", "SUBDIV",
    "BRANCH", "YARDNAME", "PASSNGR", "STRACNET", "TRACKS", "NET",
    "MILES", "KM", "TIMEZONE", "Shape__Length",
))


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


def build_query(
    bbox: tuple[float, float, float, float],
    maximum: int,
    out_sr: int = 4326,
) -> str:
    if out_sr not in {4326, 26910, 26911, 26912}:
        raise ValueError("out_sr must be EPSG:4326 or a supported NAD83 UTM north zone.")
    if not 1 <= maximum <= MAX_RECORDS:
        raise ValueError(f"maximum must be between 1 and {MAX_RECORDS}")
    west, south, east, north = bbox
    params = {
        "where": "1=1",
        "geometry": f"{west:.8g},{south:.8g},{east:.8g},{north:.8g}",
        "geometryType": "esriGeometryEnvelope",
        "inSR": "4326",
        "spatialRel": "esriSpatialRelIntersects",
        "outFields": FIELDS,
        "returnGeometry": "true",
        "outSR": str(out_sr),
        "resultRecordCount": maximum,
        "f": "json",
    }
    return f"{LAYER}/query?{urlencode(params)}"


def extract_features(payload: object) -> list[dict]:
    if not isinstance(payload, dict):
        return []
    features = payload.get("features")
    if not isinstance(features, list):
        return []
    return [feature for feature in features if isinstance(feature, dict)]


def fetch_payload(request_url: str) -> tuple[int, str, bytes]:
    request = Request(request_url, headers={
        "Accept": "application/json",
        "User-Agent": "TheSingularityWorkshop-FSM_REST-FRA-NARN/1.0",
    })
    for attempt in range(3):
        try:
            with urlopen(request, timeout=35) as response:
                status = response.status
                content_type = response.headers.get("Content-Type", "")
                body = response.read(MAX_RESPONSE_BYTES + 1)
                if len(body) > MAX_RESPONSE_BYTES:
                    raise ValueError(
                        f"FRA response exceeded {MAX_RESPONSE_BYTES}-byte safety limit"
                    )
                return status, content_type, body
        except HTTPError as exc:
            retryable = exc.code == 429 or 500 <= exc.code <= 599
            if not retryable or attempt == 2:
                raise
            retry_after = exc.headers.get("Retry-After") if exc.headers else None
            try:
                delay = min(15.0, max(0.0, float(retry_after))) if retry_after else 2 ** attempt
            except ValueError:
                delay = 2 ** attempt
            time.sleep(delay)
        except (URLError, TimeoutError):
            if attempt == 2:
                raise
            time.sleep(2 ** attempt)
    raise RuntimeError("FRA request exhausted retries")


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--bbox", default=DEFAULT_BBOX, type=parse_bbox,
                        help="west,south,east,north decimal degrees")
    parser.add_argument("--max-results", type=int, default=2000)
    parser.add_argument("--out-sr", type=int, choices=(4326, 26910, 26911, 26912), default=4326,
                        help="Output spatial reference; bbox remains EPSG:4326.")
    parser.add_argument("--output-dir", type=Path,
                        default=Path("artifacts/fra-narn-discovery"))
    args = parser.parse_args()
    if not 1 <= args.max_results <= MAX_RECORDS:
        parser.error(f"--max-results must be between 1 and {MAX_RECORDS}")

    request_url = build_query(args.bbox, args.max_results, args.out_sr)
    try:
        status, content_type, body = fetch_payload(request_url)
    except (HTTPError, URLError, TimeoutError, ValueError) as exc:
        print(f"FRA NARN query failed: {exc}", file=sys.stderr)
        return 2
    try:
        payload = json.loads(body)
    except (UnicodeDecodeError, json.JSONDecodeError) as exc:
        print(f"FRA NARN response was not valid JSON: {exc}", file=sys.stderr)
        return 2
    if isinstance(payload, dict) and payload.get("error"):
        print("FRA NARN returned an ArcGIS error: "
              + json.dumps(payload["error"], ensure_ascii=False), file=sys.stderr)
        return 2

    features = extract_features(payload)
    exceeded = (
        payload.get("exceededTransferLimit")
        if isinstance(payload, dict) else None
    )
    retrieved = datetime.now(timezone.utc).isoformat()
    bbox_text = ",".join(format(value, ".8g") for value in args.bbox)
    args.output_dir.mkdir(parents=True, exist_ok=True)
    evidence = {
        "schema": "fsm-rest.fra-narn-rail-lines-discovery.v1",
        "provider": "Federal Railroad Administration / BTS NTAD",
        "dataset": "North American Rail Network Lines",
        "layer": LAYER,
        "retrievedUtc": retrieved,
        "httpStatus": status,
        "contentType": content_type,
        "requestUrl": request_url,
        "bboxWsen": bbox_text,
        "coordinateReferenceSystem": f"EPSG:{args.out_sr}",
        "requestedMaximum": args.max_results,
        "returnedFeatureCount": len(features),
        "exceededTransferLimit": exceeded,
        "response": payload,
    }
    (args.output_dir / "rail-lines-response.json").write_text(
        json.dumps(evidence, indent=2, ensure_ascii=False) + "\n",
        encoding="utf-8",
    )

    lines = [
        "# FRA North American Rail Network — bounded line discovery", "",
        f"- Retrieved (UTC): {retrieved}",
        f"- AOI (west,south,east,north): `{bbox_text}`",
        f"- Returned line features: {len(features)}",
        f"- Transfer limit exceeded: {exceeded}",
        f"- Geometry output: source polylines in EPSG:{args.out_sr}",
        f"- Exact request: {request_url}", "",
        "## Returned rail segments", "",
    ]
    for index, feature in enumerate(features, 1):
        attributes = feature.get("attributes", {})
        geometry = feature.get("geometry", {})
        paths = geometry.get("paths", []) if isinstance(geometry, dict) else []
        lines.extend([
            f"### Segment {index}",
            f"- FRA arc ID: {attributes.get('FRAARCID')}",
            f"- From / to node: {attributes.get('FRFRANODE')} / {attributes.get('TOFRANODE')}",
            f"- State: {attributes.get('STATEAB')}",
            f"- Right-of-way owner fields: {attributes.get('RROWNER1')}, "
            f"{attributes.get('RROWNER2')}, {attributes.get('RROWNER3')}",
            f"- Subdivision / branch: {attributes.get('SUBDIV')} / {attributes.get('BRANCH')}",
            f"- Dispatcher/operator context is retained in the source fields; do not infer it "
            f"from ownership alone.",
            f"- Published segment length: {attributes.get('MILES')} miles / "
            f"{attributes.get('KM')} km",
            f"- Polyline path count: {len(paths)}",
            "",
        ])
    if not features:
        lines.extend(["No rail-line features intersected this exact AOI.", ""])
    lines.extend([
        "## Interpretation guardrails", "",
        "- This is a bounded infrastructure query, not a selected route or train schedule.",
        "- FRAARCID and FRFRANODE/TOFRANODE are source identities; retain them unchanged.",
        "- RROWNER fields describe ownership/maintenance/operating responsibility; do not "
        "collapse them into a single assumed operator.",
        "- Use the node/edge identities and geometry to validate connectivity before building "
        "a corridor. Do not connect nearby but topologically disconnected lines.",
        "- NARN geometry is not a live train-position feed and is not survey-grade track centerline.",
        "- A partial response is not accepted as a complete corridor: if "
        "exceededTransferLimit is true, increase the bounded query strategy or split the AOI.",
        "- Preserve the original response and retrieval time. No route was inferred or invented.",
        "",
    ])
    (args.output_dir / "report.md").write_text("\n".join(lines), encoding="utf-8")
    print(f"Saved FRA NARN evidence: {args.output_dir / 'rail-lines-response.json'}")
    print(f"Saved report: {args.output_dir / 'report.md'}")
    print(f"Returned rail-line features: {len(features)}")
    if exceeded:
        print("FRA response exceeded its transfer limit; evidence is partial.", file=sys.stderr)
        return 2
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
