"""Offline tests for the USGS 3DEP to Physics heightfield converter."""
from __future__ import annotations

import base64
import hashlib
import json
from pathlib import Path
import tempfile
import unittest
import zlib

import numpy as np
import rasterio
from rasterio.transform import from_origin

from convert_3dep_dem_to_physics_heightfield import convert_dem


class TerrainHeightfieldConversionTests(unittest.TestCase):
    def make_source(self, directory: Path, *, crs: str = "EPSG:26910", nodata: float = -9999.0):
        raster_path = directory / "source.tif"
        values = np.array([[10, 20, 30], [40, 50, 60]], dtype=np.float32)
        with rasterio.open(
            raster_path,
            "w",
            driver="GTiff",
            width=3,
            height=2,
            count=1,
            dtype="float32",
            crs=crs,
            transform=from_origin(100, 200, 10, 10),
            nodata=nodata,
        ) as dataset:
            dataset.write(values, 1)
        raw = raster_path.read_bytes()
        evidence = {
            "schema": "fsm-rest.usgs-3dep-terrain-export.v1",
            "provider": "USGS 3D Elevation Program",
            "service": "https://example.invalid/ImageServer",
            "requestUrl": "https://example.invalid/exportImage",
            "imageUrl": "https://example.invalid/source.tif",
            "retrievedUtc": "2026-12-28T00:00:00+00:00",
            "imageSha256": hashlib.sha256(raw).hexdigest(),
            "corridorId": "sacramento-ogden-central-corridor",
            "routeId": "sacramento-ogden-up-freight-candidate",
            "routeMeasureWindowKm": [160.0, 170.0],
            "evidenceClass": "test-fixture",
        }
        evidence_path = directory / "evidence.json"
        evidence_path.write_text(json.dumps(evidence), encoding="utf-8")
        return raster_path, evidence_path

    def test_converts_real_raster_metadata_and_south_to_north_float_samples(self):
        with tempfile.TemporaryDirectory() as temporary:
            raster_path, evidence_path = self.make_source(Path(temporary))
            result = convert_dem(raster_path, evidence_path)

        grid = result["heightField"]
        self.assertEqual("physics.terrain-heightfield-source-sample.v2", result["schema"])
        self.assertEqual("EPSG:26910", grid["coordinateFrameId"])
        self.assertEqual("metre", grid["linearUnit"])
        self.assertEqual("unknown", grid["verticalUnit"])
        self.assertTrue(grid["verticalDatum"].startswith("UNVERIFIED:"))
        self.assertEqual("unverified-up", grid["positiveVerticalDirection"])
        self.assertEqual("south-to-north", grid["rowOrder"])
        self.assertEqual(3, grid["width"])
        self.assertEqual(2, grid["height"])
        self.assertEqual(105.0, grid["originX"])
        self.assertEqual(185.0, grid["originY"])
        self.assertEqual(
            {"minX": 105.0, "minY": 185.0, "maxX": 125.0, "maxY": 195.0},
            grid["sampleBounds"],
        )
        raw = zlib.decompress(base64.b64decode(grid["dataBase64"]))
        samples = np.frombuffer(raw, dtype="<f4").tolist()
        self.assertEqual([40.0, 50.0, 60.0, 10.0, 20.0, 30.0], samples)
        self.assertEqual(hashlib.sha256(raw).hexdigest(), grid["uncompressedDataSha256"])
        self.assertEqual("sacramento-ogden-up-freight-candidate", result["source"]["routeId"])

    def test_rejects_raster_when_source_digest_does_not_match(self):
        with tempfile.TemporaryDirectory() as temporary:
            raster_path, evidence_path = self.make_source(Path(temporary))
            evidence = json.loads(evidence_path.read_text(encoding="utf-8"))
            evidence["imageSha256"] = "0" * 64
            evidence_path.write_text(json.dumps(evidence), encoding="utf-8")
            with self.assertRaisesRegex(ValueError, "SHA-256"):
                convert_dem(raster_path, evidence_path)

    def test_rejects_wrong_horizontal_crs(self):
        with tempfile.TemporaryDirectory() as temporary:
            raster_path, evidence_path = self.make_source(Path(temporary), crs="EPSG:4326")
            with self.assertRaisesRegex(ValueError, "EPSG:26910"):
                convert_dem(raster_path, evidence_path)

    def test_rejects_nodata_instead_of_filling_missing_terrain(self):
        with tempfile.TemporaryDirectory() as temporary:
            raster_path, evidence_path = self.make_source(Path(temporary))
            with rasterio.open(raster_path, "r+") as dataset:
                values = dataset.read(1)
                values[0, 0] = dataset.nodata
                dataset.write(values, 1)
            evidence = json.loads(evidence_path.read_text(encoding="utf-8"))
            evidence["imageSha256"] = hashlib.sha256(raster_path.read_bytes()).hexdigest()
            evidence_path.write_text(json.dumps(evidence), encoding="utf-8")
            with self.assertRaisesRegex(ValueError, "nodata"):
                convert_dem(raster_path, evidence_path)


if __name__ == "__main__":
    unittest.main()
