"""Focused tests for the bounded TNM catalogue discovery helper."""
from __future__ import annotations

import io
import unittest
from email.message import Message
from unittest.mock import patch
from urllib.error import HTTPError

import discover_tnm_lidar as lidar


class FakeResponse:
    status = 200
    headers = Message()

    def __enter__(self):
        return self

    def __exit__(self, *_):
        return False

    def read(self, _limit):
        return b'{"items": [{"id": "tile-1"}]}'


class RetryTests(unittest.TestCase):
    def test_transient_gateway_timeout_is_retried(self):
        timeout = HTTPError("https://example.test", 504, "Gateway Timeout", Message(), io.BytesIO())
        with patch.object(lidar, "urlopen", side_effect=[timeout, FakeResponse()]) as open_url, \
             patch.object(lidar.time, "sleep") as sleep:
            # Exercise the bounded retry policy through main's CLI path.
            with patch("sys.argv", ["discover_tnm_lidar.py", "--output-dir", "/tmp/tnm-test"]):
                result = lidar.main()
        self.assertEqual(0, result)
        self.assertEqual(2, open_url.call_count)
        sleep.assert_called_once_with(1)

    def test_client_error_is_not_retried(self):
        bad_request = HTTPError("https://example.test", 400, "Bad Request", Message(), io.BytesIO())
        with patch.object(lidar, "urlopen", side_effect=bad_request) as open_url, \
             patch.object(lidar.time, "sleep") as sleep, \
             patch("sys.argv", ["discover_tnm_lidar.py", "--output-dir", "/tmp/tnm-test"]):
            result = lidar.main()
        self.assertEqual(2, result)
        open_url.assert_called_once()
        sleep.assert_not_called()


if __name__ == "__main__":
    unittest.main()
