#!/usr/bin/env python3
"""Merge bounded FRA NARN AOIs and compile the Sacramento–Ogden candidate path."""
from __future__ import annotations

import argparse
from datetime import datetime, timezone
import json
from pathlib import Path
import sys

from compile_sacramento_reno_route import compile_route, feature_records

START = {"name": "Sacramento", "longitude": -121.4944, "latitude": 38.5816}
END = {"name": "Ogden", "longitude": -111.9738, "latitude": 41.2230}
VISTAS = [
    {"id": "donner-summit", "name": "Donner Summit", "longitude": -120.333, "latitude": 39.317},
    {"id": "truckee", "name": "Truckee", "longitude": -120.183, "latitude": 39.327},
    {"id": "reno", "name": "Reno", "longitude": -119.8138, "latitude": 39.5296},
    {"id": "winnemucca", "name": "Winnemucca", "longitude": -117.7357, "latitude": 40.9729},
    {"id": "elko", "name": "Elko", "longitude": -115.7631, "latitude": 40.8324},
    {"id": "wells", "name": "Wells", "longitude": -114.9647, "latitude": 41.1116},
    {"id": "wendover", "name": "Wendover", "longitude": -114.037, "latitude": 40.737},
    {"id": "salt-lake-city", "name": "Salt Lake City", "longitude": -111.891, "latitude": 40.7608},
    {"id": "ogden", "name": "Ogden", "longitude": -111.9738, "latitude": 41.2230},
]


def merge_discoveries(paths: list[Path]) -> dict:
    if len(paths) < 2:
        raise ValueError("At least two bounded NARN AOI files are required for the full corridor.")
    merged: dict[int, dict] = {}
    request_urls = []
    bboxes = []
    retrieved_times = []
    for path in paths:
        payload = json.loads(path.read_text(encoding="utf-8"))
        features = feature_records(payload)
        request_url = payload.get("requestUrl")
        bbox = payload.get("bboxWsen")
        if not isinstance(request_url, str) or not request_url.strip():
            raise ValueError(f"{path} is missing its source request URL.")
        if not isinstance(bbox, str) or not bbox.strip():
            raise ValueError(f"{path} is missing its bounded AOI extent.")
        request_urls.append(request_url)
        bboxes.append(bbox)
        retrieved = payload.get("retrievedUtc")
        if isinstance(retrieved, str):
            retrieved_times.append(retrieved)
        for feature in features:
            attributes = feature.get("attributes") or {}
            arc_id = attributes.get("FRAARCID")
            if not isinstance(arc_id, int):
                raise ValueError("Every NARN source line must retain its integer FRAARCID.")
            previous = merged.get(arc_id)
            if previous is not None:
                if previous.get("geometry") != feature.get("geometry"):
                    raise ValueError(f"Duplicate FRAARCID {arc_id} has conflicting source geometry.")
                if previous.get("attributes") != feature.get("attributes"):
                    raise ValueError(f"Duplicate FRAARCID {arc_id} has conflicting source attributes.")
                continue
            merged[arc_id] = feature
    if not merged:
        raise ValueError("The merged bounded NARN discoveries contain no line features.")
    return {
        "schema": "fsm-rest.fra-narn-rail-lines-discovery.v1",
        "provider": "Federal Railroad Administration / BTS NTAD",
        "dataset": "North American Rail Network Lines",
        "retrievedUtc": max(retrieved_times) if retrieved_times else datetime.now(timezone.utc).isoformat(),
        "requestUrl": request_urls,
        "bboxWsen": bboxes,
        "coordinateReferenceSystem": "EPSG:4326",
        "sourceAoiCount": len(paths),
        "returnedFeatureCount": len(merged),
        "exceededTransferLimit": False,
        "response": {"features": list(merged.values())},
    }


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--discovery", type=Path, action="append", required=True,
                        help="Bounded FRA NARN rail-lines-response.json; repeat for each AOI.")
    parser.add_argument("--output-dir", type=Path, default=Path("artifacts/sacramento-ogden"))
    args = parser.parse_args()
    try:
        discovery = merge_discoveries(args.discovery)
        route = compile_route(
            discovery,
            candidate_policy="up-owner-or-trackage-rights",
            start=START,
            end=END,
            vistas=VISTAS,
            route_id="sacramento-ogden-up-narn-candidate",
            display_name="Sacramento - Donner Summit - Reno - Winnemucca - Elko - Ogden",
        )
    except (OSError, json.JSONDecodeError, TypeError, ValueError) as exc:
        print(f"Could not compile Sacramento–Ogden NARN route: {exc}", file=sys.stderr)
        return 2

    args.output_dir.mkdir(parents=True, exist_ok=True)
    output = args.output_dir / "sacramento-ogden-route.json"
    output.write_text(json.dumps(route, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    report = [
        "# Sacramento to Ogden — FRA NARN candidate corridor", "",
        f"- Status: {route['status']}",
        f"- Source AOIs: {discovery['sourceAoiCount']}",
        f"- Unique NARN features: {discovery['returnedFeatureCount']}",
        f"- Connected nodes / edges: {route['route']['nodeCount']} / {route['route']['edgeCount']}",
        f"- NARN network length: {route['route']['networkLengthKm']:.3f} km",
        f"- Geometry length: {route['route']['geometryLengthKm']:.3f} km",
        f"- Source polyline vertices: {len(route['route']['geometry']['coordinates'])}",
        f"- Endpoint snaps: Sacramento {route['route']['start']['snapDistanceKm']:.3f} km; "
        f"Ogden {route['route']['end']['snapDistanceKm']:.3f} km", "",
        "## Corridor landmarks", "",
    ]
    for vista in route["route"]["via"]:
        report.append(
            f"- {vista['name']}: route measure {vista['routeMeasureKm']:.2f} km; "
            f"nearest route vertex {vista['distanceToRouteKm']:.3f} km away"
        )
    report.extend([
        "", "## Interpretation guardrails", "",
        "- The selected network is the connected UP ownership/trackage-rights candidate graph (RROWNER1/2/3 or TRKRGHTS1-9).",
        "- RROWNER1 is not proof of dispatch authority, trackage rights or a train timetable.",
        "- NARN linework is not survey-grade rail centreline, grade, curve, bridge or tunnel geometry.",
        "- This output does not contain live train positions.",
        "- Terrain remains a separate Physics-owned heightfield/surface product.",
        "",
    ])
    (args.output_dir / "sacramento-ogden-route.md").write_text("\n".join(report), encoding="utf-8")
    print(f"Compiled Sacramento–Ogden candidate: {route['route']['edgeCount']} edges, "
          f"{len(route['route']['geometry']['coordinates'])} source vertices.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
