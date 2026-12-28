"""Tests for projecting the Donner route slice into the USGS DEM coordinate frame."""
from __future__ import annotations

import unittest

from compile_donner_route_segment import compile_segment


BOUNDS = (0.0, 0.0, 10.0, 10.0)


def route_fixture():
    return {
        "routeId": "sacramento-ogden-up-freight-candidate",
        "route": {
            "geometry": {
                "coordinates": [
                    [-120.34, 39.31],
                    [-120.33, 39.32],
                    [-120.32, 39.33],
                ],
            },
            "routeMeasureKmByVertex": [161.0, 162.0, 163.0],
            "steps": [
                {"fraArcId": 10, "fromNode": 1, "toNode": 2, "candidateEligibility": "primary-owner-up"},
                {"fraArcId": 11, "fromNode": 2, "toNode": 3, "candidateEligibility": "primary-owner-up"},
            ],
        },
    }


def projected_feature(arc_id, from_node, to_node, coordinates):
    return {
        "attributes": {
            "FRAARCID": arc_id,
            "FRFRANODE": from_node,
            "TOFRANODE": to_node,
            "RROWNER1": "UP",
            "SUBDIV": "SIERRA",
        },
        "geometry": {"paths": [coordinates]},
    }


def discovery_fixture(features):
    return {
        "schema": "fsm-rest.fra-narn-rail-lines-discovery.v1",
        "coordinateReferenceSystem": "EPSG:26910",
        "bboxWsen": "-120.35,39.30,-120.31,39.34",
        "exceededTransferLimit": False,
        "response": {"features": features},
    }


class DonnerRouteSegmentTests(unittest.TestCase):
    def test_projects_and_clips_route_edges_in_route_direction(self):
        route = route_fixture()
        discovery = discovery_fixture([
            projected_feature(10, 1, 2, [[-5.0, 5.0], [5.0, 5.0]]),
            # Source feature is reversed; compiler must reverse it to match the route step.
            projected_feature(11, 3, 2, [[15.0, 5.0], [5.0, 5.0]]),
        ])

        segment = compile_segment(route, discovery, BOUNDS)

        self.assertEqual("EPSG:26910", segment["coordinateReferenceSystem"])
        self.assertEqual("donner-summit-3dep-dem", segment["terrainTileId"])
        self.assertEqual("heightfield-sample-centre-domain", segment["terrainBoundsKind"])
        self.assertEqual(2, segment["trackEdgeCount"])
        self.assertEqual(161.0, segment["routeMeasureStartKm"])
        self.assertEqual(163.0, segment["routeMeasureEndKm"])
        self.assertEqual(10.0, segment["clippedGeometryLengthMetres"])
        self.assertEqual(
            [[[0.0, 5.0], [5.0, 5.0]], [[5.0, 5.0], [10.0, 5.0]]],
            segment["geometry"]["coordinates"],
        )
        self.assertEqual([10, 11], [edge["fraArcId"] for edge in segment["trackEdges"]])

    def test_rejects_projected_discovery_with_wrong_coordinate_frame(self):
        discovery = discovery_fixture([
            projected_feature(10, 1, 2, [[-5.0, 5.0], [5.0, 5.0]]),
        ])
        discovery["coordinateReferenceSystem"] = "EPSG:4326"
        with self.assertRaisesRegex(ValueError, "must be EPSG:26910"):
            compile_segment(route_fixture(), discovery, BOUNDS)

    def test_rejects_transfer_limited_projected_aoi(self):
        discovery = discovery_fixture([
            projected_feature(10, 1, 2, [[-5.0, 5.0], [5.0, 5.0]]),
        ])
        discovery["exceededTransferLimit"] = True
        with self.assertRaisesRegex(ValueError, "partial"):
            compile_segment(route_fixture(), discovery, BOUNDS)

    def test_rejects_projected_edge_with_wrong_node_direction(self):
        discovery = discovery_fixture([
            projected_feature(10, 99, 100, [[-5.0, 5.0], [5.0, 5.0]]),
        ])
        with self.assertRaisesRegex(ValueError, "does not match"):
            compile_segment(route_fixture(), discovery, BOUNDS)

    def test_rejects_route_that_does_not_intersect_the_donner_aoi(self):
        route = route_fixture()
        route["route"]["geometry"]["coordinates"] = [
            [-121.0, 39.0], [-121.1, 39.1], [-121.2, 39.2],
        ]
        discovery = discovery_fixture([
            projected_feature(10, 1, 2, [[-5.0, 5.0], [5.0, 5.0]]),
        ])
        with self.assertRaisesRegex(ValueError, "does not intersect"):
            compile_segment(route, discovery, BOUNDS)


if __name__ == "__main__":
    unittest.main()
