"""Tests for merging overlapping bounded NARN AOIs into a full corridor graph."""
from __future__ import annotations

import json
from pathlib import Path
import tempfile
import unittest

from compile_sacramento_ogden_route import END, START, VISTAS, merge_discoveries
from compile_sacramento_reno_route import compile_route


def feature(arc_id, from_node, to_node, path):
    return {
        "attributes": {
            "FRAARCID": arc_id,
            "FRFRANODE": from_node,
            "TOFRANODE": to_node,
            "RROWNER1": "UP",
            "TRKRGHTS1": None,
            "KM": 10.0,
            "MILES": 6.21371,
            "SUBDIV": "CENTRAL",
            "BRANCH": None,
            "TRACKS": 1,
            "PASSNGR": "A",
        },
        "geometry": {"paths": [path]},
    }


def payload(features, *, partial=False, request="https://example.test/narn"):
    return {
        "schema": "fsm-rest.fra-narn-rail-lines-discovery.v1",
        "requestUrl": request,
        "bboxWsen": "-120,39,-115,42",
        "retrievedUtc": "2026-12-28T00:00:00Z",
        "exceededTransferLimit": partial,
        "response": {"features": features},
    }


class SacramentoOgdenMergeTests(unittest.TestCase):
    def write_payload(self, folder: Path, name: str, value: dict) -> Path:
        path = folder / name
        path.write_text(json.dumps(value), encoding="utf-8")
        return path

    def test_merges_overlapping_aois_and_deduplicates_identical_fra_arc_ids(self):
        with tempfile.TemporaryDirectory() as temp:
            folder = Path(temp)
            shared = feature(100, 1, 2, [[-120.0, 40.0], [-119.9, 40.1]])
            west = self.write_payload(folder, "west.json", payload([
                shared,
                feature(101, 2, 3, [[-119.9, 40.1], [-119.8, 40.2]]),
            ]))
            east = self.write_payload(folder, "east.json", payload([
                shared,
                feature(102, 3, 4, [[-119.8, 40.2], [-119.7, 40.3]]),
            ], request="https://example.test/narn/east"))

            merged = merge_discoveries([west, east])

            self.assertEqual(2, merged["sourceAoiCount"])
            self.assertEqual(3, merged["returnedFeatureCount"])
            self.assertEqual(3, len(merged["response"]["features"]))
            self.assertEqual(2, len(merged["requestUrl"]))
            self.assertFalse(merged["exceededTransferLimit"])

    def test_rejects_conflicting_geometry_for_duplicate_fra_arc_id(self):
        with tempfile.TemporaryDirectory() as temp:
            folder = Path(temp)
            west = self.write_payload(folder, "west.json", payload([
                feature(100, 1, 2, [[-120.0, 40.0], [-119.9, 40.1]]),
            ]))
            east = self.write_payload(folder, "east.json", payload([
                feature(100, 1, 2, [[-120.0, 40.0], [-119.8, 40.1]]),
            ]))
            with self.assertRaisesRegex(ValueError, "conflicting source geometry"):
                merge_discoveries([west, east])


    def test_rejects_conflicting_source_attributes_for_duplicate_fra_arc_id(self):
        with tempfile.TemporaryDirectory() as temp:
            folder = Path(temp)
            first = feature(100, 1, 2, [[-120.0, 40.0], [-119.9, 40.1]])
            second = feature(100, 1, 2, [[-120.0, 40.0], [-119.9, 40.1]])
            second["attributes"]["RROWNER1"] = "BNSF"
            west = self.write_payload(folder, "west.json", payload([first]))
            east = self.write_payload(folder, "east.json", payload([second]))
            with self.assertRaisesRegex(ValueError, "conflicting source attributes"):
                merge_discoveries([west, east])

    def test_rejects_partial_aoi_before_graph_compilation(self):
        with tempfile.TemporaryDirectory() as temp:
            folder = Path(temp)
            west = self.write_payload(folder, "west.json", payload([
                feature(100, 1, 2, [[-120.0, 40.0], [-119.9, 40.1]]),
            ]))
            east = self.write_payload(folder, "east.json", payload([
                feature(101, 2, 3, [[-119.9, 40.1], [-119.8, 40.2]]),
            ], partial=True))
            with self.assertRaisesRegex(ValueError, "partial"):
                merge_discoveries([west, east])


    def test_compiles_custom_sacramento_to_ogden_path_with_corridor_vistas(self):
        with tempfile.TemporaryDirectory() as temp:
            folder = Path(temp)
            sac = [START["longitude"], START["latitude"]]
            donner = [-120.333, 39.317]
            reno = [-119.8138, 39.5296]
            winnemucca = [-117.7357, 40.9729]
            elko = [-115.7631, 40.8324]
            wells = [-114.9647, 41.1116]
            ogden = [END["longitude"], END["latitude"]]
            west = self.write_payload(folder, "west.json", payload([
                feature(201, 1, 2, [sac, donner]),
                feature(202, 2, 3, [donner, reno]),
                feature(203, 3, 4, [reno, winnemucca]),
            ]))
            east = self.write_payload(folder, "east.json", payload([
                feature(203, 3, 4, [reno, winnemucca]),
                feature(204, 4, 5, [winnemucca, elko]),
                feature(205, 5, 6, [elko, wells]),
                feature(206, 6, 7, [wells, ogden]),
            ], request="https://example.test/narn/east"))

            merged = merge_discoveries([west, east])
            route = compile_route(
                merged,
                start=START,
                end=END,
                vistas=VISTAS,
                route_id="sacramento-ogden-up-narn-candidate",
                display_name="Sacramento - Donner Summit - Reno - Winnemucca - Elko - Ogden",
            )

            self.assertEqual("sacramento-ogden-up-narn-candidate", route["routeId"])
            self.assertEqual(6, route["route"]["edgeCount"])
            self.assertEqual(7, route["route"]["nodeCount"])
            self.assertEqual("Sacramento", route["route"]["start"]["name"])
            self.assertEqual("Ogden", route["route"]["end"]["name"])
            self.assertEqual(
                ["Donner Summit", "Truckee", "Reno", "Winnemucca", "Elko", "Wells", "Wendover", "Salt Lake City", "Ogden"],
                [item["name"] for item in route["route"]["via"]],
            )

    def test_requires_multiple_aois_for_the_cross_state_corridor(self):
        with tempfile.TemporaryDirectory() as temp:
            path = self.write_payload(Path(temp), "one.json", payload([
                feature(100, 1, 2, [[-120.0, 40.0], [-119.9, 40.1]]),
            ]))
            with self.assertRaisesRegex(ValueError, "At least two"):
                merge_discoveries([path])


if __name__ == "__main__":
    unittest.main()
