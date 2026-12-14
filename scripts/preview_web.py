"""Loopback-only preview of a published site using the existing HTTPS API.

No credentials are stored or logged. This is a local development tool, not a
production server. Run against the public `site` directory from Publish-Web.ps1.
"""

import argparse
import http.client
import json
import re
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from urllib.parse import urlsplit


class PreviewServer(ThreadingHTTPServer):
    daemon_threads = True

    def __init__(self, address, directory):
        if address[0] != "127.0.0.1":
            raise ValueError("A pré-visualização só pode escutar em 127.0.0.1.")
        self.directory = str(Path(directory).resolve(strict=True))
        super().__init__(address, PreviewHandler)


class PreviewHandler(SimpleHTTPRequestHandler):
    MAX_BODY = 32 * 1024 * 1024
    HOP_HEADERS = {"connection", "keep-alive", "proxy-authenticate",
                   "proxy-authorization", "te", "trailer", "transfer-encoding",
                   "upgrade", "host"}

    def __init__(self, *args, **kwargs):
        super().__init__(*args, directory=args[2].directory, **kwargs)

    def log_message(self, *_):
        # URLs can contain access tokens for SignalR; never log requests.
        pass

    def end_headers(self):
        self.send_header("Cache-Control", "no-store")
        super().end_headers()

    def dispatch(self):
        # A rebuilt package can retain paths/timestamps from the last preview.
        for header in ("If-Modified-Since", "If-None-Match"):
            if header in self.headers:
                del self.headers[header]
        origin = f"http://127.0.0.1:{self.server.server_port}"
        if self.headers.get("Host") != f"127.0.0.1:{self.server.server_port}":
            self.send_error(403)
            return
        if self.headers.get("Origin") not in (None, origin):
            self.send_error(403)
            return
        target = urlsplit(self.path)
        if target.scheme or target.netloc or not self.path.startswith("/") or self.path.startswith("//"):
            self.send_error(400)
            return
        if target.path.startswith("/api/v1/"):
            if self.command not in ("GET", "HEAD") and self.headers.get("Origin") != origin:
                self.send_error(403)
                return
            self.forward_api()
        elif self.command in ("GET", "HEAD"):
            if target.path in ("/app/appsettings.json", "/app/appsettings.Development.json"):
                settings = json.loads((Path(self.server.directory) / "app/appsettings.json").read_text(encoding="utf-8-sig"))
                settings["Api"]["BaseUrl"] = origin + "/"
                data = json.dumps(settings).encode()
                self.send_response(200)
                self.send_header("Content-Type", "application/json")
                self.send_header("Content-Length", str(len(data)))
                self.end_headers()
                if self.command != "HEAD":
                    self.wfile.write(data)
            elif target.path in ("/app/", "/app/index.html"):
                html = (Path(self.server.directory) / "app/index.html").read_text(encoding="utf-8-sig")
                html = re.sub(r'<script src="(_framework/blazor\.webassembly[^"/]*\.js)"></script>',
                              r'<script src="\1" autostart="false"></script><script>Blazor.start({environment:"Development"});</script>', html)
                data = html.encode()
                self.send_response(200)
                self.send_header("Content-Type", "text/html; charset=utf-8")
                self.send_header("Content-Length", str(len(data)))
                self.end_headers()
                if self.command != "HEAD":
                    self.wfile.write(data)
            elif self.command == "HEAD":
                super().do_HEAD()
            else:
                super().do_GET()
        else:
            self.send_error(405)

    def forward_api(self):
        if self.headers.get("Transfer-Encoding"):
            self.send_error(400)
            return
        try:
            length = int(self.headers.get("Content-Length", "0"))
        except ValueError:
            self.send_error(400)
            return
        if not 0 <= length <= self.MAX_BODY:
            self.send_error(413)
            return
        body = self.rfile.read(length) if length else None
        headers = {key: value for key, value in self.headers.items()
                   if key.lower() not in self.HOP_HEADERS}
        # Fixed upstream, standard TLS verification, no automatic redirects.
        connection = http.client.HTTPSConnection("schoolgether-api.runasp.net", timeout=110)
        started = False
        try:
            connection.request(self.command, self.path, body, headers)
            response = connection.getresponse()
            self.send_response(response.status)
            started = True
            for key, value in response.getheaders():
                if key.lower() not in self.HOP_HEADERS | {"access-control-allow-origin", "cache-control"}:
                    self.send_header(key, value)
            self.end_headers()
            if self.command != "HEAD":
                while chunk := response.read(64 * 1024):
                    self.wfile.write(chunk)
        except (OSError, http.client.HTTPException):
            if not started:
                self.send_error(502, "Não foi possível contactar a API SchoolGether.")
        finally:
            connection.close()

    do_GET = do_HEAD = do_POST = do_PUT = do_PATCH = do_DELETE = do_OPTIONS = dispatch


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--directory", required=True, type=Path)
    parser.add_argument("--port", type=int, default=57643)
    args = parser.parse_args()
    if not (args.directory / "app/appsettings.json").is_file():
        parser.error("Indica a pasta pública site, com app/appsettings.json.")
    server = PreviewServer(("127.0.0.1", args.port), args.directory)
    print(f"SchoolGether: http://127.0.0.1:{args.port}/", flush=True)
    try:
        server.serve_forever()
    except KeyboardInterrupt:
        pass
    finally:
        server.server_close()
