#!/usr/bin/env python3
"""Merge bounded FRA NARN AOIs and compile the Sacramento–Ogden candidate path."""
from __future__ import annotations

import argparse
from collections import Counter, defaultdict
from datetime import datetime, timezone
import json
from pathlib import Path
import sys

from compile_sacramento_reno_route import (
    _candidate_edges,
    _nearest_node,
    compile_route,
    feature_records,
)

START = {"name": "Sacramento", "longitude": -121.4944, "latitude": 38.5816}
END = {"name": "Ogden", "longitude": -111.9738, "latitude": 41.2230}
FREIGHT_END = {"name": "Ogden UP mainline terminal approach", "longitude": -111.986365247129, "latitude": 41.2305540163128}
VISTAS = [
    {"id": "donner-summit", "name": "Donner Summit", "longitude": -120.333, "latitude": 39.317},
    {"id": "truckee", "name": "Truckee", "longitude": -120.183, "latitude": 39.327},
    {"id": "reno", "name": "Reno", "longitude": -119.8138, "latitude": 39.5296},
    {"id": "winnemucca", "name": "Winnemucca", "longitude": -117.7357, "latitude": 40.9729},
    {"id": "elko", "name": "Elko", "longitude": -115.7631, "latitude": 40.8324},
    {"id": "wells", "name": "Wells", "longitude": -114.9647, "latitude": 41.1116},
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


def summarize_network(discovery: dict) -> dict:
    features = feature_records(discovery)
    primary_counts = Counter()
    secondary_counts = Counter()
    tertiary_counts = Counter()
    rights_counts = Counter()
    for feature in features:
        attributes = feature.get("attributes") or {}
        for field, counter in (
            ("RROWNER1", primary_counts),
            ("RROWNER2", secondary_counts),
            ("RROWNER3", tertiary_counts),
        ):
            counter[str(attributes.get(field) or "<blank>")] += 1
        for slot in range(1, 10):
            value = attributes.get(f"TRKRGHTS{slot}")
            if value:
                rights_counts[str(value)] += 1

    nodes, edges = _candidate_edges(features, "up-owner-or-trackage-rights")
    adjacency = defaultdict(set)
    for edge in edges:
        adjacency[edge["fromNode"]].add(edge["toNode"])
        adjacency[edge["toNode"]].add(edge["fromNode"])
    component_for_node = {}
    component_sizes = []
    for node in nodes:
        if node in component_for_node:
            continue
        component_id = len(component_sizes)
        stack = [node]
        component_for_node[node] = component_id
        size = 0
        while stack:
            current = stack.pop()
            size += 1
            for neighbour in adjacency[current]:
                if neighbour not in component_for_node:
                    component_for_node[neighbour] = component_id
                    stack.append(neighbour)
        component_sizes.append(size)

    start_node, start_snap = _nearest_node(nodes, START)
    end_node, end_snap = _nearest_node(nodes, END)
    start_component = component_for_node[start_node]
    end_component = component_for_node[end_node]
    return {
        "schema": "fsm-rest.fra-narn-network-diagnostics.v1",
        "sourceAoiCount": discovery.get("sourceAoiCount"),
        "returnedFeatureCount": len(features),
        "primaryOwnerCounts": dict(primary_counts.most_common()),
        "secondaryOwnerCounts": dict(secondary_counts.most_common()),
        "tertiaryOwnerCounts": dict(tertiary_counts.most_common()),
        "trackageRightsCounts": dict(rights_counts.most_common()),
        "upEligibleEdgeCount": len(edges),
        "upEligibleNodeCount": len(nodes),
        "connectedComponentCount": len(component_sizes),
        "largestComponentNodeCount": max(component_sizes, default=0),
        "start": {
            "nodeId": start_node,
            "snapDistanceKm": start_snap,
            "componentId": start_component,
            "componentNodeCount": component_sizes[start_component],
        },
        "end": {
            "nodeId": end_node,
            "snapDistanceKm": end_snap,
            "componentId": end_component,
            "componentNodeCount": component_sizes[end_component],
        },
        "endpointsConnected": start_component == end_component,
    }


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--discovery", type=Path, action="append", required=True,
                        help="Bounded FRA NARN rail-lines-response.json; repeat for each AOI.")
    parser.add_argument("--output-dir", type=Path, default=Path("artifacts/sacramento-ogden"))
    args = parser.parse_args()
    try:
        discovery = merge_discoveries(args.discovery)
        args.output_dir.mkdir(parents=True, exist_ok=True)
        diagnostics = summarize_network(discovery)
        (args.output_dir / "network-diagnostics.json").write_text(
            json.dumps(diagnostics, indent=2) + "\n", encoding="utf-8"
        )
        route = compile_route(
            discovery,
            candidate_policy="primary-owner-up",
            start=START,
            end=FREIGHT_END,
            vistas=VISTAS,
            route_id="sacramento-ogden-up-freight-candidate",
            display_name="Sacramento - Donner Summit - Reno - Winnemucca - Elko - Wells - Ogden UP Mainline",
        )
        rights_extension = compile_route(
            discovery,
            candidate_policy="up-owner-or-trackage-rights",
            start=START,
            end=END,
            vistas=VISTAS + [END],
            route_id="sacramento-ogden-up-rights-terminal-extension-candidate",
            display_name="Sacramento - Ogden via UP trackage-rights terminal extension",
        )
    except (OSError, json.JSONDecodeError, TypeError, ValueError) as exc:
        print(f"Could not compile Sacramento–Ogden NARN route: {exc}", file=sys.stderr)
        return 2

    output = args.output_dir / "sacramento-ogden-route.json"
    output.write_text(json.dumps(route, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    rights_output = args.output_dir / "sacramento-ogden-rights-terminal-extension.json"
    rights_output.write_text(json.dumps(rights_extension, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    rights_steps = [step for step in rights_extension["route"]["steps"] if step["candidateEligibility"] == "trackage-rights-up"]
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
        f"Ogden UP mainline approach {route['route']['end']['snapDistanceKm']:.3f} km", "",
        "## Corridor landmarks", "",
    ]
    for vista in route["route"]["via"]:
        report.append(
            f"- {vista['name']}: route measure {vista['routeMeasureKm']:.2f} km; "
            f"nearest route vertex {vista['distanceToRouteKm']:.3f} km away"
        )
    report.extend([
        "", "## Optional Ogden terminal extension", "",
        f"- Extended route geometry: {rights_extension['route']['geometryLengthKm']:.3f} km.",
        f"- Additional UP trackage-rights edges: {len(rights_steps)}.",
        "- The final extension uses UTF-owned FRONTRUNNER NORTH edges; it is separate from the UP-owned freight mainline candidate.",
        "", "## Interpretation guardrails", "",
        "- Freight candidate uses RROWNER1=UP only; optional terminal extension additionally permits UP trackage rights.",
        "- RROWNER1 is not proof of dispatch authority, trackage rights or a train timetable.",
        "- NARN linework is not survey-grade rail centreline, grade, curve, bridge or tunnel geometry.",
        "- This output does not contain live train positions.",
        "- Terrain remains a separate Physics-owned heightfield/surface product.",
        "",
    ])
    (args.output_dir / "sacramento-ogden-route.md").write_text("\n".join(report), encoding="utf-8")
    print(f"Compiled UP-owned Sacramento–Ogden freight candidate: {route['route']['edgeCount']} edges, "
          f"{len(route['route']['geometry']['coordinates'])} source vertices; "
          f"optional terminal extension: {len(rights_steps)} UP-rights edges.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
