#!/usr/bin/env python3
"""Compile a source-backed Sacramento–Donner–Reno candidate route from FRA NARN.

This is an infrastructure graph path, not a timetable, dispatch authority,
survey-grade track centerline, or live train observation.
"""
from __future__ import annotations

import argparse
from collections import defaultdict
import heapq
import json
import math
from pathlib import Path
import sys

START = {"name": "Sacramento", "longitude": -121.4944, "latitude": 38.5816}
END = {"name": "Reno", "longitude": -119.8138, "latitude": 39.5296}
VISTAS = [
    {"id": "donner-summit", "name": "Donner Summit", "longitude": -120.333, "latitude": 39.317},
]
MAX_SNAP_KM = 5.0
NODE_JOIN_TOLERANCE_KM = 0.02
SOURCE_LAYER = (
    "https://services.arcgis.com/xOi1kZaI0eWDREZv/arcgis/rest/services/"
    "NTAD_North_American_Rail_Network_Lines/FeatureServer/0"
)


def haversine_km(a: tuple[float, float], b: tuple[float, float]) -> float:
    lon1, lat1 = map(math.radians, a)
    lon2, lat2 = map(math.radians, b)
    dlon, dlat = lon2 - lon1, lat2 - lat1
    h = math.sin(dlat / 2) ** 2 + math.cos(lat1) * math.cos(lat2) * math.sin(dlon / 2) ** 2
    return 6371.0088 * 2 * math.asin(min(1.0, math.sqrt(h)))


def feature_records(discovery: dict) -> list[dict]:
    if discovery.get("schema") != "fsm-rest.fra-narn-rail-lines-discovery.v1":
        raise ValueError("Input is not a supported FRA NARN discovery artifact")
    if discovery.get("exceededTransferLimit") is True:
        raise ValueError("Cannot compile a route from a partial NARN feature response")
    response = discovery.get("response")
    features = response.get("features") if isinstance(response, dict) else None
    if not isinstance(features, list) or not features:
        raise ValueError("FRA NARN discovery contains no feature records")
    return [item for item in features if isinstance(item, dict)]


def _node_coordinate(nodes: dict, node_id: int, coordinate: list[float]) -> None:
    if not isinstance(coordinate, list) or len(coordinate) < 2:
        raise ValueError("NARN edge endpoint geometry is malformed")
    point = (float(coordinate[0]), float(coordinate[1]))
    if not all(math.isfinite(value) for value in point):
        raise ValueError("NARN edge endpoint coordinate is not finite")
    existing = nodes.get(node_id)
    if existing is not None and haversine_km(existing, point) > NODE_JOIN_TOLERANCE_KM:
        raise ValueError(f"NARN node {node_id} has inconsistent endpoint coordinates")
    nodes[node_id] = point


def _candidate_edges(
    features: list[dict],
    candidate_policy: str = "primary-owner-up",
) -> tuple[dict, list[dict]]:
    if candidate_policy not in {"primary-owner-up", "up-owner-or-trackage-rights"}:
        raise ValueError(f"Unsupported NARN candidate policy: {candidate_policy}")
    nodes: dict[int, tuple[float, float]] = {}
    edges: list[dict] = []
    for feature in features:
        attributes = feature.get("attributes") or {}
        eligibility_reason = None
        if attributes.get("RROWNER1") == "UP":
            eligibility_reason = "primary-owner-up"
        elif candidate_policy == "up-owner-or-trackage-rights":
            if any(attributes.get(f"RROWNER{slot}") == "UP" for slot in (2, 3)):
                eligibility_reason = "secondary-owner-up"
            elif any(attributes.get(f"TRKRGHTS{slot}") == "UP" for slot in range(1, 10)):
                eligibility_reason = "trackage-rights-up"
        if eligibility_reason is None:
            continue
        from_node = attributes.get("FRFRANODE")
        to_node = attributes.get("TOFRANODE")
        paths = (feature.get("geometry") or {}).get("paths")
        if not isinstance(from_node, int) or not isinstance(to_node, int) or from_node == to_node:
            continue
        if not isinstance(paths, list) or len(paths) != 1 or len(paths[0]) < 2:
            continue
        path = paths[0]
        _node_coordinate(nodes, from_node, path[0])
        _node_coordinate(nodes, to_node, path[-1])
        source_km = attributes.get("KM")
        if not isinstance(source_km, (int, float)) or not math.isfinite(source_km) or source_km <= 0:
            source_km = sum(
                haversine_km(tuple(path[index]), tuple(path[index + 1]))
                for index in range(len(path) - 1)
            )
            weight_source = "derived-from-source-polyline"
        else:
            weight_source = "NARN-KM-attribute"
        edges.append({
            "fromNode": from_node,
            "toNode": to_node,
            "weightKm": float(source_km),
            "weightSource": weight_source,
            "eligibilityReason": eligibility_reason,
            "attributes": attributes,
            "path": path,
        })
    if not edges:
        raise ValueError("No NARN edges matched the explicit RROWNER1=UP candidate filter")
    return nodes, edges


def _nearest_node(nodes: dict, place: dict) -> tuple[int, float]:
    target = (place["longitude"], place["latitude"])
    node_id, distance = min(
        ((node, haversine_km(target, coordinate)) for node, coordinate in nodes.items()),
        key=lambda item: item[1],
    )
    if distance > MAX_SNAP_KM:
        raise ValueError(
            f"{place['name']} is {distance:.2f} km from the nearest UP candidate node; "
            f"maximum snap is {MAX_SNAP_KM:.1f} km"
        )
    return node_id, distance


def _shortest_path(edges: list[dict], start_node: int, end_node: int) -> tuple[list[int], list[dict], float]:
    adjacency: dict[int, list[dict]] = defaultdict(list)
    for edge in edges:
        adjacency[edge["fromNode"]].append(edge)
        adjacency[edge["toNode"]].append(edge)
    queue = [(0.0, start_node)]
    distances = {start_node: 0.0}
    previous: dict[int, tuple[int, dict]] = {}
    while queue:
        distance, node = heapq.heappop(queue)
        if distance != distances.get(node):
            continue
        if node == end_node:
            break
        for edge in adjacency[node]:
            next_node = edge["toNode"] if edge["fromNode"] == node else edge["fromNode"]
            candidate = distance + edge["weightKm"]
            if candidate < distances.get(next_node, math.inf):
                distances[next_node] = candidate
                previous[next_node] = (node, edge)
                heapq.heappush(queue, (candidate, next_node))
    if end_node not in distances:
        raise ValueError("No connected UP candidate path links the selected corridor endpoints")
    nodes = [end_node]
    route_edges = []
    node = end_node
    while node != start_node:
        prior, edge = previous[node]
        route_edges.append(edge)
        nodes.append(prior)
        node = prior
    return nodes[::-1], route_edges[::-1], distances[end_node]


def _orient_edge(edge: dict, from_node: int, to_node: int, nodes: dict) -> list[list[float]]:
    attributes = edge["attributes"]
    path = edge["path"]
    if attributes["FRFRANODE"] == from_node and attributes["TOFRANODE"] == to_node:
        oriented = path
    elif attributes["FRFRANODE"] == to_node and attributes["TOFRANODE"] == from_node:
        oriented = list(reversed(path))
    else:
        raise ValueError("Compiled graph step does not match source edge node identities")
    if haversine_km(tuple(oriented[0]), nodes[from_node]) > NODE_JOIN_TOLERANCE_KM:
        raise ValueError("Source polyline start does not match its from-node coordinate")
    if haversine_km(tuple(oriented[-1]), nodes[to_node]) > NODE_JOIN_TOLERANCE_KM:
        raise ValueError("Source polyline end does not match its to-node coordinate")
    return oriented


def compile_route(
    discovery: dict,
    *,
    candidate_policy: str = "primary-owner-up",
    start: dict = START,
    end: dict = END,
    vistas: list[dict] = VISTAS,
    route_id: str = "sacramento-donner-reno-up-narn-candidate",
    display_name: str = "Sacramento - Donner Summit - Reno",
) -> dict:
    features = feature_records(discovery)
    nodes, edges = _candidate_edges(features, candidate_policy)
    start_node, start_snap = _nearest_node(nodes, start)
    end_node, end_snap = _nearest_node(nodes, end)
    route_nodes, route_edges, network_length_km = _shortest_path(edges, start_node, end_node)

    coordinates: list[list[float]] = []
    route_measures: list[float] = []
    route_steps = []
    geometry_length_km = 0.0
    for index, edge in enumerate(route_edges):
        oriented = _orient_edge(edge, route_nodes[index], route_nodes[index + 1], nodes)
        if coordinates and haversine_km(tuple(coordinates[-1]), tuple(oriented[0])) > NODE_JOIN_TOLERANCE_KM:
            raise ValueError("Compiled NARN route contains a discontinuous geometry join")
        for point in (oriented if not coordinates else oriented[1:]):
            normalized = [float(point[0]), float(point[1])]
            if coordinates:
                geometry_length_km += haversine_km(tuple(coordinates[-1]), tuple(normalized))
            coordinates.append(normalized)
            route_measures.append(geometry_length_km)
        attributes = edge["attributes"]
        route_steps.append({
            "fraArcId": attributes.get("FRAARCID"),
            "fromNode": route_nodes[index],
            "toNode": route_nodes[index + 1],
            "sourceKm": attributes.get("KM"),
            "sourceMiles": attributes.get("MILES"),
            "weightKm": edge["weightKm"],
            "weightSource": edge["weightSource"],
            "rightOfWayOwner1": attributes.get("RROWNER1"),
            "rightOfWayOwner2": attributes.get("RROWNER2"),
            "rightOfWayOwner3": attributes.get("RROWNER3"),
            "candidateEligibility": edge["eligibilityReason"],
            "trackageRights": [
                attributes.get(f"TRKRGHTS{slot}") for slot in range(1, 10)
                if attributes.get(f"TRKRGHTS{slot}")
            ],
            "division": attributes.get("DIVISION"),
            "subdivision": attributes.get("SUBDIV"),
            "branch": attributes.get("BRANCH"),
            "trackCount": attributes.get("TRACKS"),
            "passengerFlag": attributes.get("PASSNGR"),
        })

    if len(coordinates) < 2:
        raise ValueError("Compiled route geometry is empty")
    snapped_vistas = []
    for vista in vistas:
        target = (vista["longitude"], vista["latitude"])
        nearest_index, nearest_coordinate = min(
            enumerate(coordinates),
            key=lambda item: haversine_km(target, tuple(item[1])),
        )
        nearest_distance = haversine_km(target, tuple(nearest_coordinate))
        snapped_vistas.append({
            **vista,
            "routeVertexIndex": nearest_index,
            "routeMeasureKm": route_measures[nearest_index],
            "distanceToRouteKm": nearest_distance,
            "evidenceClass": "named-geographic-reference-snapped-to-source-route",
        })

    return {
        "schema": "fsm-rest.rail-corridor-route.v1",
        "routeId": route_id,
        "displayName": display_name,
        "status": "source-backed-network-path-candidate",
        "source": {
            "provider": "Federal Railroad Administration / BTS NTAD",
            "dataset": "North American Rail Network Lines",
            "layerUrl": SOURCE_LAYER,
            "discoveryRequestUrl": discovery.get("requestUrl"),
            "sourceAoiCount": discovery.get("sourceAoiCount", 1),
            "sourceBoundingBoxes": discovery.get("bboxWsen"),
            "retrievedUtc": discovery.get("retrievedUtc"),
            "coordinateReferenceSystem": "EPSG:4326",
            "coordinateAxisOrder": ["longitude", "latitude"],
            "sourceArtifactSchema": discovery.get("schema"),
            "networkSelection": candidate_policy,
            "networkSelectionCaveat": "RROWNER1 is a responsibility/ownership field; it is not by itself proof of dispatcher, trackage rights, timetable or current operating authority.",
            "inputFeatureCount": len(features),
            "candidateEdgeCount": len(edges),
        },
        "route": {
            "start": {**start, "snappedNodeId": start_node, "snapDistanceKm": start_snap},
            "end": {**end, "snappedNodeId": end_node, "snapDistanceKm": end_snap},
            "via": snapped_vistas,
            "nodeCount": len(route_nodes),
            "edgeCount": len(route_edges),
            "networkLengthKm": network_length_km,
            "geometryLengthKm": geometry_length_km,
            "geometry": {"type": "LineString", "coordinates": coordinates},
            "routeMeasureKmByVertex": route_measures,
            "steps": route_steps,
        },
        "limitations": [
            "This is a shortest connected path through the selected FRA NARN responsibility-field candidate network, not a timetable or proof of a specific scheduled train service.",
            "NARN lines are geographic infrastructure reference, not survey-grade track centerlines or rail-profile geometry.",
            "The route must be reviewed against current Union Pacific route maps and relevant subdivision/dispatcher data before being treated as an operating route.",
            "Elevation, vertical datum, track grade, curve radius, clearance and bridge/tunnel engineering have not yet been validated.",
            "Live train observations are a separate data product and are not present in this route.",
        ],
    }


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("discovery_json", type=Path)
    parser.add_argument("--output-dir", type=Path, default=Path("artifacts/fra-narn-discovery"))
    args = parser.parse_args()
    try:
        discovery = json.loads(args.discovery_json.read_text(encoding="utf-8"))
        route = compile_route(discovery)
    except (OSError, json.JSONDecodeError, TypeError, ValueError) as exc:
        print(f"Could not compile Sacramento–Reno NARN route: {exc}", file=sys.stderr)
        return 2
    args.output_dir.mkdir(parents=True, exist_ok=True)
    output = args.output_dir / "sacramento-donner-reno-route.json"
    output.write_text(json.dumps(route, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    report = [
        "# Sacramento — Donner Summit — Reno source-backed rail path", "",
        f"- Status: {route['status']}",
        f"- Start node: {route['route']['start']['snappedNodeId']} "
        f"({route['route']['start']['snapDistanceKm']:.3f} km snap)",
        f"- End node: {route['route']['end']['snappedNodeId']} "
        f"({route['route']['end']['snapDistanceKm']:.3f} km snap)",
        f"- Connected nodes / source edges: {route['route']['nodeCount']} / {route['route']['edgeCount']}",
        f"- NARN network length: {route['route']['networkLengthKm']:.3f} km",
        f"- Geometry length: {route['route']['geometryLengthKm']:.3f} km",
        f"- Source polyline vertices: {len(route['route']['geometry']['coordinates'])}",
        f"- Donner Summit snap: {route['route']['via'][0]['distanceToRouteKm']:.3f} km from route",
        f"- Output: `{output.name}`", "",
        "## Source and limitations", "",
        "- Candidate route uses only connected NARN edges selected by RROWNER1=UP.",
        "- Ownership/responsibility is not the same as proof of dispatch authority or a live train service.",
        "- NARN is geographic network reference, not survey-grade track centerline geometry.",
        "- Terrain/elevation, track grades, curves, bridges, tunnels and live train movement remain separate proofs.",
        "",
    ]
    (args.output_dir / "sacramento-donner-reno-route.md").write_text(
        "\n".join(report), encoding="utf-8"
    )
    print(f"Compiled {route['route']['edgeCount']} edges and "
          f"{len(route['route']['geometry']['coordinates'])} vertices.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
