"""Tests for the independent USGS 3DEP Elevation Index discovery helper."""
from __future__ import annotations

import unittest
from urllib.parse import parse_qs, urlparse

import discover_3dep_lidar_index as index


class QueryTests(unittest.TestCase):
    def test_bbox_validation(self):
        self.assertEqual((-122.36, 47.58, -122.34, 47.60),
                         index.parse_bbox("-122.36,47.58,-122.34,47.60"))
        with self.assertRaises(Exception):
            index.parse_bbox("-122.34,47.60,-122.36,47.58")

    def test_query_uses_explicit_envelope_and_preserves_geometry(self):
        url = index.build_query((-122.36, 47.58, -122.34, 47.60), 25)
        parsed = urlparse(url)
        params = parse_qs(parsed.query)
        self.assertTrue(parsed.path.endswith("/MapServer/8/query"))
        self.assertEqual(["1=1"], params["where"])
        self.assertEqual(["esriGeometryEnvelope"], params["geometryType"])
        self.assertEqual(["4326"], params["inSR"])
        self.assertEqual(["true"], params["returnGeometry"])
        self.assertEqual(["25"], params["resultRecordCount"])
        self.assertIn("lpc_link", params["outFields"][0])
        self.assertIn("metadata_link", params["outFields"][0])

    def test_extracts_feature_records_only(self):
        payload = {"features": [{"attributes": {"project": "King County"},
                                 "geometry": {"rings": []}}, "invalid"]}
        features = index.extract_features(payload)
        self.assertEqual(1, len(features))
        self.assertIn("geometry", features[0])

    def test_rejects_unexpected_response_shape(self):
        self.assertEqual([], index.extract_features({"items": [{"id": 1}]}))


if __name__ == "__main__":
    unittest.main()
