""""Offline tests for the bounded FRA NARN discovery helper."""
from __future__ import annotations

import unittest
from urllib.parse import parse_qs, urlparse

import discover_fra_narn as narn


class QueryTests(unittest.TestCase):
    def test_sierra_corridor_bbox_is_valid(self):
        self.assertEqual(
            (-121.8, 38.4, -119.5, 39.9),
            narn.parse_bbox("-121.8,38.4,-119.5,39.9"),
        )

    def test_bbox_rejects_reversed_or_out_of_range_coordinates(self):
        with self.assertRaises(Exception):
            narn.parse_bbox("-119.5,39.9,-121.8,38.4")
        with self.assertRaises(Exception):
            narn.parse_bbox("-181,38,-119,40")

    def test_query_requests_source_geometry_and_network_identity(self):
        url = narn.build_query((-121.8, 38.4, -119.5, 39.9), 250)
        parsed = urlparse(url)
        params = parse_qs(parsed.query)
        self.assertTrue(parsed.path.endswith("/FeatureServer/0/query"))
        self.assertEqual(["1=1"], params["where"])
        self.assertEqual(["esriGeometryEnvelope"], params["geometryType"])
        self.assertEqual(["4326"], params["inSR"])
        self.assertEqual(["4326"], params["outSR"])
        self.assertEqual(["true"], params["returnGeometry"])
        self.assertEqual(["250"], params["resultRecordCount"])
        for field in ("FRAARCID", "FRFRANODE", "TOFRANODE", "RROWNER1",
                      "TRKRGHTS1", "SUBDIV", "MILES", "KM"):
            self.assertIn(field, params["outFields"][0])

    def test_query_rejects_service_limit_overflow(self):
        with self.assertRaises(ValueError):
            narn.build_query((-121.8, 38.4, -119.5, 39.9), 2001)

    def test_extracts_only_arcgis_feature_records(self):
        payload = {
            "features": [
                {
                    "attributes": {"FRAARCID": 123},
                    "geometry": {"paths": [[[0, 0], [1, 1]]]},
                },
                "invalid",
            ]
        }
        features = narn.extract_features(payload)
        self.assertEqual(1, len(features))
        self.assertEqual(123, features[0]["attributes"]["FRAARCID"])
        self.assertIn("geometry", features[0])

    def test_unexpected_response_shape_is_not_treated_as_features(self):
        self.assertEqual([], narn.extract_features({"items": [{"id": 1}]}))


if __name__ == "__main__":
    unittest.main()
