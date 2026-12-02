import http.client
import json
import tempfile
import threading
import unittest
from pathlib import Path
from unittest.mock import patch

from preview_web import PreviewHandler, PreviewServer


class PreviewTests(unittest.TestCase):
    def setUp(self):
        self.folder = tempfile.TemporaryDirectory()
        root = Path(self.folder.name)
        (root / "app").mkdir()
        (root / "app/appsettings.json").write_text('{"Api":{"BaseUrl":"https://old.invalid/"}}')
        (root / "index.html").write_text("SchoolGether")
        (root / "app/index.html").write_text('<script src="_framework/blazor.webassembly.abc.js"></script>')
        self.server = PreviewServer(("127.0.0.1", 0), root)
        threading.Thread(target=self.server.serve_forever, daemon=True).start()
        self.port = self.server.server_port

    def tearDown(self):
        self.server.shutdown()
        self.server.server_close()
        self.folder.cleanup()

    def request(self, method, path, body=None, headers=None):
        conn = http.client.HTTPConnection("127.0.0.1", self.port)
        conn.request(method, path, body, headers or {})
        response = conn.getresponse()
        data = response.read()
        conn.close()
        return response.status, data

    def test_browser_configuration_uses_same_origin(self):
        status, data = self.request("GET", "/app/appsettings.json")
        self.assertEqual(200, status)
        self.assertEqual(f"http://127.0.0.1:{self.port}/", json.loads(data)["Api"]["BaseUrl"])

    def test_cross_origin_write_is_rejected_before_upstream(self):
        with patch.object(PreviewHandler, "forward_api") as forward:
            status, _ = self.request("POST", "/api/v1/identity/login", "{}", {"Origin": "https://unrelated.invalid"})
        self.assertEqual(403, status)
        forward.assert_not_called()

    def test_local_boot_uses_development_without_weakening_production_client(self):
        status, data = self.request("GET", "/app/")
        self.assertEqual(200, status)
        self.assertIn(b'autostart="false"', data)
        self.assertIn(b'Blazor.start({environment:"Development"})', data)
        status, data = self.request("GET", "/app/appsettings.Development.json")
        self.assertEqual(200, status)
        self.assertEqual(f"http://127.0.0.1:{self.port}/", json.loads(data)["Api"]["BaseUrl"])

    def test_foreign_host_is_rejected(self):
        status, _ = self.request("GET", "/", headers={"Host": "unrelated.invalid"})
        self.assertEqual(403, status)

    def test_only_api_prefix_is_forwarded(self):
        with patch.object(PreviewHandler, "forward_api") as forward:
            status, data = self.request("GET", "/")
        self.assertEqual((200, b"SchoolGether"), (status, data))
        forward.assert_not_called()

    def test_preview_static_resources_are_not_cached(self):
        conn = http.client.HTTPConnection("127.0.0.1", self.port)
        conn.request("GET", "/", headers={"If-Modified-Since": "Wed, 01 Jan 2099 00:00:00 GMT"})
        response = conn.getresponse()
        self.assertEqual(200, response.status)
        self.assertEqual("no-store", response.getheader("Cache-Control"))
        response.read()
        conn.close()

    def test_api_response_and_authorization_are_preserved(self):
        with patch("preview_web.http.client.HTTPSConnection") as connection:
            upstream = connection.return_value
            response = upstream.getresponse.return_value
            response.status = 401
            response.getheaders.return_value = [("Content-Type", "application/problem+json")]
            response.read.side_effect = [b'{"status":401}', b""]
            status, data = self.request("POST", "/api/v1/identity/login", "{}", {
                "Origin": f"http://127.0.0.1:{self.port}", "Content-Type": "application/json", "Authorization": "Bearer test-only"})
        self.assertEqual((401, b'{"status":401}'), (status, data))
        self.assertEqual("schoolgether-api.runasp.net", connection.call_args.args[0])
        self.assertEqual("Bearer test-only", upstream.request.call_args.args[3]["Authorization"])


if __name__ == "__main__":
    unittest.main()
