"""Offline contract tests for the bounded USGS 3DEP terrain export."""
from __future__ import annotations

import unittest
from urllib.parse import parse_qs, urlparse

import acquire_sierra_3dep_dem as dem


class TerrainExportTests(unittest.TestCase):
    def test_default_donner_summit_aoi_is_bounded(self):
        self.assertEqual(
            (-120.40, 39.25, -120.25, 39.37),
            dem.parse_bbox("-120.40,39.25,-120.25,39.37"),
        )

    def test_default_aoi_and_export_are_bound_to_donner_route_slice(self):
        self.assertEqual(
            (-120.36, 39.29, -120.30, 39.34),
            dem.parse_bbox(dem.DEFAULT_BBOX),
        )
        url = dem.build_export_url(dem.parse_bbox(dem.DEFAULT_BBOX), 512, 550)
        params = parse_qs(urlparse(url).query)
        self.assertEqual(["26910"], params["imageSR"])
        self.assertEqual(["512,550"], params["size"])

    def test_bbox_rejects_invalid_or_unbounded_regions(self):
        with self.assertRaises(Exception):
            dem.parse_bbox("-120.25,39.37,-120.40,39.25")
        with self.assertRaises(Exception):
            dem.parse_bbox("-121,39,-120,40")

    def test_export_requests_float32_geotiff_and_explicit_crs(self):
        url = dem.build_export_url((-120.40, 39.25, -120.25, 39.37), 1024, 1024)
        parsed = urlparse(url)
        params = parse_qs(parsed.query)
        self.assertTrue(parsed.path.endswith("/ImageServer/exportImage"))
        self.assertEqual(["4326"], params["bboxSR"])
        self.assertEqual(["26910"], params["imageSR"])
        self.assertEqual(["1024,1024"], params["size"])
        self.assertEqual(["tiff"], params["format"])
        self.assertEqual(["F32"], params["pixelType"])
        self.assertEqual(["-9999"], params["noData"])
        self.assertEqual(["json"], params["f"])

    def test_export_rejects_unbounded_image_dimensions(self):
        with self.assertRaises(ValueError):
            dem.build_export_url((-120.4, 39.25, -120.25, 39.37), 2049, 1024)

    def test_tiff_signature_accepts_classic_and_bigtiff_byte_orders(self):
        for signature in dem.TIFF_SIGNATURES:
            self.assertTrue(signature.startswith((b"II", b"MM")))
        self.assertEqual(4, len(dem.TIFF_SIGNATURES))


if __name__ == "__main__":
    unittest.main()
