#!/usr/bin/env python3
"""Project and clip the Donner Summit route slice to the Physics heightfield sample domain."""
from __future__ import annotations

import argparse
import json
import math
from pathlib import Path
import sys


def parse_bounds(value: str) -> tuple[float, float, float, float]:
    try:
        bounds = tuple(float(part.strip()) for part in value.split(","))
    except ValueError as exc:
        raise argparse.ArgumentTypeError("bounds must be minX,minY,maxX,maxY metres") from exc
    if len(bounds) != 4:
        raise argparse.ArgumentTypeError("bounds must contain four values")
    min_x, min_y, max_x, max_y = bounds
    if not all(math.isfinite(item) for item in bounds) or not min_x < max_x or not min_y < max_y:
        raise argparse.ArgumentTypeError("projected bounds are invalid")
    return min_x, min_y, max_x, max_y


def clip_segment(start: list[float], end: list[float], bounds: tuple[float, float, float, float]):
    min_x, min_y, max_x, max_y = bounds
    x0, y0 = start[:2]
    x1, y1 = end[:2]
    dx, dy = x1 - x0, y1 - y0
    t0, t1 = 0.0, 1.0
    for p, q in (
        (-dx, x0 - min_x),
        (dx, max_x - x0),
        (-dy, y0 - min_y),
        (dy, max_y - y0),
    ):
        if abs(p) < 1e-12:
            if q < 0:
                return None
            continue
        ratio = q / p
        if p < 0:
            if ratio > t1:
                return None
            t0 = max(t0, ratio)
        else:
            if ratio < t0:
                return None
            t1 = min(t1, ratio)
    if t1 < t0:
        return None
    return (
        [x0 + t0 * dx, y0 + t0 * dy],
        [x0 + t1 * dx, y0 + t1 * dy],
    )


def clip_path(path: list[list[float]], bounds: tuple[float, float, float, float]) -> list[list[list[float]]]:
    lines: list[list[list[float]]] = []
    current: list[list[float]] = []
    for start, end in zip(path, path[1:]):
        clipped = clip_segment(start, end, bounds)
        if clipped is None:
            if len(current) >= 2:
                lines.append(current)
            current = []
            continue
        first, last = clipped
        if current and math.dist(current[-1], first) <= 0.05:
            if math.dist(current[-1], last) > 1e-6:
                current.append(last)
        else:
            if len(current) >= 2:
                lines.append(current)
            current = [first, last]
    if len(current) >= 2:
        lines.append(current)
    return lines


def compile_segment(route: dict, projected_discovery: dict, bounds: tuple[float, float, float, float]) -> dict:
    if projected_discovery.get("schema") != "fsm-rest.fra-narn-rail-lines-discovery.v1":
        raise ValueError("Projected discovery has an unsupported schema.")
    if projected_discovery.get("coordinateReferenceSystem") != "EPSG:26910":
        raise ValueError("Projected discovery must be EPSG:26910.")
    if projected_discovery.get("exceededTransferLimit") is True:
        raise ValueError("Projected Donner AOI is partial; refusing to compile incomplete route geometry.")
    features = projected_discovery.get("response", {}).get("features")
    if not isinstance(features, list):
        raise ValueError("Projected discovery is missing its feature array.")

    route_data = route.get("route", {})
    route_geometry = route_data.get("geometry", {})
    source_coordinates = route_geometry.get("coordinates")
    measures = route_data.get("routeMeasureKmByVertex")
    steps = route_data.get("steps")
    if not isinstance(source_coordinates, list) or not isinstance(measures, list) or len(source_coordinates) != len(measures):
        raise ValueError("Source route geometry and route measures are missing or inconsistent.")
    if not isinstance(steps, list):
        raise ValueError("Source route steps are missing.")

    bbox_text = projected_discovery.get("bboxWsen")
    if not isinstance(bbox_text, str):
        raise ValueError("Projected discovery is missing its geographic AOI.")
    west, south, east, north = (float(part) for part in bbox_text.split(","))
    inside_indices = [
        index for index, point in enumerate(source_coordinates)
        if west <= point[0] <= east and south <= point[1] <= north
    ]
    if not inside_indices:
        raise ValueError("The source route does not intersect the projected Donner AOI.")

    feature_map = {}
    for feature in features:
        attributes = feature.get("attributes") or {}
        arc_id = attributes.get("FRAARCID")
        if isinstance(arc_id, int):
            if arc_id in feature_map:
                raise ValueError(f"Projected AOI returned duplicate FRAARCID {arc_id}.")
            feature_map[arc_id] = feature

    track_edges = []
    all_lines = []
    source_vertex_count = 0
    clipped_vertex_count = 0
    clipped_length = 0.0
    for step_index, step in enumerate(steps):
        arc_id = step.get("fraArcId")
        feature = feature_map.get(arc_id)
        if feature is None:
            continue
        attributes = feature.get("attributes") or {}
        geometry = feature.get("geometry") or {}
        paths = geometry.get("paths")
        if not isinstance(paths, list) or not paths:
            raise ValueError(f"Projected FRAARCID {arc_id} has no source polyline paths.")
        from_node = step.get("fromNode")
        to_node = step.get("toNode")
        source_from = attributes.get("FRFRANODE")
        source_to = attributes.get("TOFRANODE")
        if (from_node, to_node) == (source_from, source_to):
            oriented_paths = paths
        elif (from_node, to_node) == (source_to, source_from):
            oriented_paths = [list(reversed(path)) for path in paths]
        else:
            raise ValueError(f"Projected FRAARCID {arc_id} does not match the source route node direction.")

        edge_lines = []
        edge_source_vertices = 0
        for path in oriented_paths:
            if not isinstance(path, list) or len(path) < 2:
                continue
            edge_source_vertices += len(path)
            for line in clip_path(path, bounds):
                edge_lines.append(line)
        source_vertex_count += edge_source_vertices
        if not edge_lines:
            continue
        edge_length = sum(
            math.dist(first, second)
            for line in edge_lines
            for first, second in zip(line, line[1:])
        )
        clipped_length += edge_length
        clipped_vertex_count += sum(len(line) for line in edge_lines)
        all_lines.extend(edge_lines)
        track_edges.append({
            "routeStepIndex": step_index,
            "fraArcId": arc_id,
            "fromNode": from_node,
            "toNode": to_node,
            "rightOfWayOwner1": attributes.get("RROWNER1"),
            "subdivision": attributes.get("SUBDIV"),
            "candidateEligibility": step.get("candidateEligibility"),
            "clippedGeometry": edge_lines,
            "clippedLengthMetres": edge_length,
        })

    if not track_edges:
        raise ValueError("No Sacramento–Ogden route edges intersect the Donner terrain tile.")
    if not all(math.isfinite(value) for line in all_lines for point in line for value in point):
        raise ValueError("Projected route segment contains non-finite coordinates.")

    return {
        "schema": "fsm-rest.model-railway-projected-route-segment.v1",
        "segmentId": "donner-summit",
        "routeId": route.get("routeId"),
        "displayName": "Donner Summit route segment",
        "source": {
            "provider": projected_discovery.get("provider"),
            "dataset": projected_discovery.get("dataset"),
            "layer": projected_discovery.get("layer"),
            "requestUrl": projected_discovery.get("requestUrl"),
            "retrievedUtc": projected_discovery.get("retrievedUtc"),
            "sourceRouteId": route.get("routeId"),
            "sourceRouteCoordinateReferenceSystem": "EPSG:4326",
            "projectionRequest": "ArcGIS FeatureServer query with inSR=4326 and outSR=26910",
        },
        "coordinateReferenceSystem": "EPSG:26910",
        "coordinateOrder": ["eastingMetres", "northingMetres"],
        "terrainTileId": "donner-summit-3dep-dem",
        "terrainBoundsKind": "heightfield-sample-centre-domain",
        "terrainBounds": {
            "minX": bounds[0], "minY": bounds[1], "maxX": bounds[2], "maxY": bounds[3],
        },
        "routeMeasureStartKm": min(measures[index] for index in inside_indices),
        "routeMeasureEndKm": max(measures[index] for index in inside_indices),
        "sourceRouteVertexRange": [min(inside_indices), max(inside_indices)],
        "sourceRouteVerticesInsideAoi": len(inside_indices),
        "trackEdgeCount": len(track_edges),
        "sourceProjectedVertexCount": source_vertex_count,
        "clippedVertexCount": clipped_vertex_count,
        "clippedGeometryLengthMetres": clipped_length,
        "geometry": {"type": "MultiLineString", "coordinates": all_lines},
        "trackEdges": track_edges,
        "limitations": [
            "NARN linework is an infrastructure reference, not a surveyed track centreline.",
            "The projected geometry is horizontal only; no vertical rail profile, grade, superelevation, clearance or rail-head geometry is present.",
            "The output CRS matches the Donner DEM horizontal CRS; the DEM vertical datum remains separately unverified.",
            "This is a clipped route overlay input, not a Renderer mesh or a complete playable scene.",
        ],
    }


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--route", type=Path, required=True)
    parser.add_argument("--projected-discovery", type=Path, required=True)
    parser.add_argument("--bounds", type=parse_bounds,
                        default=parse_bounds("727526.4651368331,4352271.245942787,732853.5337017684,4357994.456592786"))
    parser.add_argument("--output-dir", type=Path, default=Path("artifacts/donner-route-segment"))
    args = parser.parse_args()
    try:
        route = json.loads(args.route.read_text(encoding="utf-8"))
        discovery = json.loads(args.projected_discovery.read_text(encoding="utf-8"))
        segment = compile_segment(route, discovery, args.bounds)
    except (OSError, json.JSONDecodeError, TypeError, ValueError) as exc:
        print(f"Could not compile Donner Summit projected route segment: {exc}", file=sys.stderr)
        return 2

    args.output_dir.mkdir(parents=True, exist_ok=True)
    output = args.output_dir / "donner-summit-route-segment.v1.json"
    output.write_text(json.dumps(segment, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    print(
        f"Compiled Donner route overlay: {segment['trackEdgeCount']} edges, "
        f"{segment['clippedVertexCount']} clipped vertices, "
        f"{segment['clippedGeometryLengthMetres']:.1f} m."
    )
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
