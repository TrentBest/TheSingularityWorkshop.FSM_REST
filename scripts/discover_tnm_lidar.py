#!/usr/bin/env python3
"""Run a bounded, read-only USGS TNM lidar catalogue query.

This discovers product metadata only. It does not download elevation rasters or
LAS/LAZ point clouds and is intentionally separate from FSM_REST transport.
"""
from __future__ import annotations

import argparse
from datetime import datetime, timezone
import json
from pathlib import Path
import sys
import time
from urllib.error import HTTPError, URLError
from urllib.parse import urlencode
from urllib.request import Request, urlopen

ENDPOINT = "https://tnmaccess.nationalmap.gov/api/v1/products"
DEFAULT_BBOX = "-122.36,47.58,-122.34,47.60"
MAX_RESPONSE_BYTES = 10 * 1024 * 1024
MAX_ATTEMPTS = 3


def parse_bbox(value: str) -> tuple[float, float, float, float]:
    try:
        parts = tuple(float(part.strip()) for part in value.split(","))
    except ValueError as exc:
        raise argparse.ArgumentTypeError("bbox must be west,south,east,north decimal degrees") from exc
    if len(parts) != 4:
        raise argparse.ArgumentTypeError("bbox must contain exactly four comma-separated values")
    west, south, east, north = parts
    if not (-180 <= west < east <= 180 and -90 <= south < north <= 90):
        raise argparse.ArgumentTypeError("bbox bounds are invalid or reversed")
    return west, south, east, north


def find_products(payload: object) -> list[dict]:
    if isinstance(payload, list):
        return [item for item in payload if isinstance(item, dict)]
    if isinstance(payload, dict):
        for key in ("items", "products", "results", "data"):
            value = payload.get(key)
            if isinstance(value, list):
                return [item for item in value if isinstance(item, dict)]
    return []


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--bbox", default=DEFAULT_BBOX, type=parse_bbox,
                        help="west,south,east,north in decimal degrees (default: Elliott Bay)")
    parser.add_argument("--max-results", type=int, default=50)
    parser.add_argument("--output-dir", type=Path, default=Path("artifacts/tnm-lidar-discovery"))
    args = parser.parse_args()
    if not 1 <= args.max_results <= 100:
        parser.error("--max-results must be between 1 and 100")

    bbox = ",".join(format(value, ".8g") for value in args.bbox)
    query = urlencode({
        "bbox": bbox,
        "datasets": "Lidar Point Cloud (LPC)",
        "prodFormats": "LAS,LAZ",
        "max": args.max_results,
        "outputFormat": "JSON",
    })
    request_url = f"{ENDPOINT}?{query}"
    request = Request(request_url, headers={
        "Accept": "application/json",
        "User-Agent": "TheSingularityWorkshop-FSM_REST-TNM-Discovery/1.0",
    })

    response = None
    for attempt in range(MAX_ATTEMPTS):
        try:
            response = urlopen(request, timeout=35)
            break
        except HTTPError as exc:
            retryable = exc.code == 429 or 500 <= exc.code <= 599
            if not retryable or attempt == MAX_ATTEMPTS - 1:
                print(f"TNM catalogue returned HTTP {exc.code}: {exc.reason}", file=sys.stderr)
                return 2
            retry_after = exc.headers.get("Retry-After") if exc.headers else None
            try:
                delay = min(15.0, max(0.0, float(retry_after))) if retry_after else 2 ** attempt
            except ValueError:
                delay = 2 ** attempt
            print(f"TNM catalogue returned HTTP {exc.code}; retrying in {delay:g}s "
                  f"({attempt + 1}/{MAX_ATTEMPTS - 1})", file=sys.stderr)
            time.sleep(delay)
        except (URLError, TimeoutError) as exc:
            if attempt == MAX_ATTEMPTS - 1:
                print(f"TNM catalogue request failed after {MAX_ATTEMPTS} attempts: {exc}",
                      file=sys.stderr)
                return 2
            delay = 2 ** attempt
            print(f"TNM catalogue request failed; retrying in {delay}s "
                  f"({attempt + 1}/{MAX_ATTEMPTS - 1}): {exc}", file=sys.stderr)
            time.sleep(delay)

    try:
        with response:
            status = response.status
            body = response.read(MAX_RESPONSE_BYTES + 1)
            content_type = response.headers.get("Content-Type", "")
    except (URLError, TimeoutError) as exc:
        print(f"TNM catalogue response could not be read: {exc}", file=sys.stderr)
        return 2

    if len(body) > MAX_RESPONSE_BYTES:
        print(f"TNM response exceeded the {MAX_RESPONSE_BYTES}-byte safety limit", file=sys.stderr)
        return 2
    try:
        payload = json.loads(body)
    except (UnicodeDecodeError, json.JSONDecodeError) as exc:
        print(f"TNM response was not valid JSON: {exc}", file=sys.stderr)
        return 2

    products = find_products(payload)
    args.output_dir.mkdir(parents=True, exist_ok=True)
    retrieved = datetime.now(timezone.utc).isoformat()
    evidence = {
        "schema": "fsm-rest.tnm-lidar-discovery.v1",
        "retrievedUtc": retrieved,
        "httpStatus": status,
        "contentType": content_type,
        "requestUrl": request_url,
        "bboxWsen": bbox,
        "dataset": "Lidar Point Cloud (LPC)",
        "requestedFormats": ["LAS", "LAZ"],
        "requestedMaximum": args.max_results,
        "reportedProductCount": len(products),
        "response": payload,
    }
    json_path = args.output_dir / "catalog-response.json"
    json_path.write_text(json.dumps(evidence, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")

    lines = [
        "# USGS TNM lidar catalogue discovery",
        "",
        f"- Retrieved (UTC): {retrieved}",
        f"- HTTP status: {status}",
        f"- Bounded AOI (west,south,east,north): `{bbox}`",
        "- Dataset: Lidar Point Cloud (LPC)",
        "- Requested formats: LAS, LAZ",
        f"- Products parsed: {len(products)}",
        f"- Exact request: {request_url}",
        "",
        "## Returned product records",
        "",
    ]
    if not products:
        lines.extend([
            "No product records were recognized in the response. Inspect the preserved raw JSON; ",
            "the response may be an empty result or may use a changed catalogue schema.",
            "",
        ])
    else:
        for index, product in enumerate(products, start=1):
            lines.extend([f"### Product {index}", "", "```json",
                          json.dumps(product, indent=2, ensure_ascii=False),
                          "```", ""])
    lines.extend([
        "## Interpretation guardrails",
        "",
        "- This is a catalogue response, not a downloaded or validated elevation/point-cloud file.",
        "- Do not infer AOI coverage from a product title; inspect the returned footprint geometry.",
        "- Confirm acquisition date, quality level, CRS, horizontal/vertical units, vertical datum, ",
        "  classification, nodata semantics, exact download URL and byte size before selecting a tile.",
        "- Preserve the original response and retrieval time. No large product payload was downloaded.",
        "- An empty or unrecognized result is evidence too; do not silently widen the AOI.",
        "",
    ])
    report_path = args.output_dir / "report.md"
    report_path.write_text("\n".join(lines), encoding="utf-8")
    print(f"Saved catalogue evidence: {json_path}")
    print(f"Saved human-readable report: {report_path}")
    print(f"Parsed product records: {len(products)}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
