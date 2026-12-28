"""Offline tests for source-backed Sacramento–Reno route compilation."""
from __future__ import annotations

import unittest

import compile_sacramento_reno_route as compiler


SAC = [compiler.START["longitude"], compiler.START["latitude"]]
DONNER = [compiler.VISTAS[0]["longitude"], compiler.VISTAS[0]["latitude"]]
RENO = [compiler.END["longitude"], compiler.END["latitude"]]


def feature(arc, fr, to, owner, path, km):
    return {
        "attributes": {
            "FRAARCID": arc, "FRFRANODE": fr, "TOFRANODE": to,
            "RROWNER1": owner, "TRKRGHTS1": None, "KM": km,
            "MILES": km / 1.609344, "SUBDIV": "ROSEVILLE",
            "BRANCH": None, "TRACKS": 1, "PASSNGR": "A",
        },
        "geometry": {"paths": [path]},
    }


def discovery(features, *, partial=False):
    return {
        "schema": "fsm-rest.fra-narn-rail-lines-discovery.v1",
        "requestUrl": "https://example.test/narn/query",
        "retrievedUtc": "2026-12-27T00:00:00Z",
        "exceededTransferLimit": partial,
        "response": {"features": features},
    }


class RouteCompilationTests(unittest.TestCase):
    def test_compiles_connected_up_path_and_orients_source_edges(self):
        payload = discovery([
            # Source geometry runs Donner -> Sacramento; route must reverse it.
            feature(10, 2, 1, "UP", [DONNER, SAC], 100),
            feature(11, 2, 3, "UP", [DONNER, RENO], 120),
            # A shorter competing line is not in the selected UP responsibility set.
            feature(12, 1, 3, "BNSF", [SAC, RENO], 1),
        ])
        route = compiler.compile_route(payload)
        self.assertEqual("sacramento-donner-reno-up-narn-candidate", route["routeId"])
        self.assertEqual(2, route["route"]["edgeCount"])
        self.assertEqual([10, 11], [step["fraArcId"] for step in route["route"]["steps"]])
        coordinates = route["route"]["geometry"]["coordinates"]
        self.assertEqual(SAC, coordinates[0])
        self.assertEqual(RENO, coordinates[-1])
        self.assertEqual(1, route["route"]["via"][0]["routeVertexIndex"])
        self.assertLess(route["route"]["via"][0]["distanceToRouteKm"], 0.001)
        self.assertAlmostEqual(220, route["route"]["networkLengthKm"])

    def test_refuses_partial_feature_service_response(self):
        payload = discovery([
            feature(10, 2, 1, "UP", [DONNER, SAC], 100),
            feature(11, 2, 3, "UP", [DONNER, RENO], 120),
        ], partial=True)
        with self.assertRaisesRegex(ValueError, "partial"):
            compiler.compile_route(payload)

    def test_refuses_disconnected_candidate_network(self):
        payload = discovery([
            feature(10, 2, 1, "UP", [DONNER, SAC], 100),
            feature(11, 3, 4, "UP", [RENO, [RENO[0] + 0.001, RENO[1]]], 10),
        ])
        with self.assertRaisesRegex(ValueError, "No connected UP candidate path"):
            compiler.compile_route(payload)

    def test_refuses_inconsistent_coordinates_for_shared_node(self):
        displaced_donner = [DONNER[0] + 0.01, DONNER[1]]
        payload = discovery([
            feature(10, 2, 1, "UP", [DONNER, SAC], 100),
            feature(11, 2, 3, "UP", [displaced_donner, RENO], 120),
        ])
        with self.assertRaisesRegex(ValueError, "inconsistent endpoint coordinates"):
            compiler.compile_route(payload)


    def test_up_trackage_rights_policy_includes_secondary_owner_and_rights_edges(self):
        first = feature(20, 1, 2, "BNSF", [SAC, DONNER], 100)
        first["attributes"]["RROWNER1"] = "BNSF"
        first["attributes"]["RROWNER2"] = "UP"
        second = feature(21, 2, 3, "BNSF", [DONNER, RENO], 120)
        second["attributes"]["RROWNER1"] = "BNSF"
        second["attributes"]["TRKRGHTS1"] = "UP"
        payload = discovery([first, second])

        with self.assertRaisesRegex(ValueError, "No NARN edges matched"):
            compiler.compile_route(payload)

        route = compiler.compile_route(
            payload,
            candidate_policy="up-owner-or-trackage-rights",
        )
        self.assertEqual(2, route["route"]["edgeCount"])
        self.assertEqual(
            ["secondary-owner-up", "trackage-rights-up"],
            [step["candidateEligibility"] for step in route["route"]["steps"]],
        )
        self.assertEqual(
            "up-owner-or-trackage-rights",
            route["source"]["networkSelection"],
        )

    def test_refuses_wrong_discovery_schema(self):
        with self.assertRaisesRegex(ValueError, "not a supported"):
            compiler.compile_route({"response": {"features": []}})


if __name__ == "__main__":
    unittest.main()
