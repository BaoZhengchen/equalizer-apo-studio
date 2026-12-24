# -*- coding: utf-8 -*-
# SPDX-License-Identifier: AGPL-3.0-only
# Part of the modified ASH Toolset 4.2.3 used by Equalizer APO Studio.
# Added by Bao Zhengchen, 2026-12-25 (see the repository NOTICE.md).
"""Small localhost JSON API for the WinUI control center.

The MCP server remains the Agent-facing standard interface.  This companion
REST endpoint gives the C# WinUI front-end simple JSON requests without needing
an MCP/C# protocol implementation.  Bind is localhost-only.
"""
from __future__ import annotations

import json
import logging
import os
import threading
import time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.parse import parse_qs, urlsplit

from ash_toolset import mcp_bridge as mb

LOG = logging.getLogger("ash_toolset.local_api")
DEFAULT_PORT = 8767
_STARTED_AT = time.time()
_SERVER = None
_THREAD = None
_ERROR = None


def _json(obj) -> bytes:
    return json.dumps(mb._jsonable(obj), ensure_ascii=False).encode("utf-8")


class _Handler(BaseHTTPRequestHandler):
    server_version = "ASH-Studio-Local/1.0"

    def log_message(self, fmt, *args):  # silence default stderr logging
        pass

    def _send(self, code: int, payload):
        body = _json(payload)
        self.send_response(code)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Content-Length", str(len(body)))
        self.send_header("Cache-Control", "no-store")
        self.end_headers()
        try:
            self.wfile.write(body)
        except Exception:
            pass

    def _qs(self):
        return parse_qs(urlsplit(self.path).query)

    def do_GET(self):
        path = urlsplit(self.path).path
        q = self._qs()
        try:
            if path in ("/api/ping", "/api/health"):
                self._send(200, {
                    "ok": True, "app": "ash_toolset_zh", "version": "4.2.3",
                    "api": "local-json", "port": _PORT, "uptime_seconds": round(time.time() - _STARTED_AT, 1),
                })
            elif path == "/api/state":
                self._send(200, mb._call_on_gui(mb._state_snapshot, 15))
            elif path == "/api/controls":
                query = q.get("query", [""])[0]
                kinds = q.get("kinds", [None])[0]
                limit = int(q.get("limit", ["100"])[0] or 100)
                self._send(200, mb._call_on_gui(lambda: mb._list_controls(query, kinds, limit), 20))
            elif path == "/api/options":
                tag = q.get("tag", [""])[0]
                query = q.get("query", [""])[0]
                limit = int(q.get("limit", ["200"])[0] or 200)
                self._send(200, mb._call_on_gui(lambda: mb._get_control_options(tag, query, limit), 20))
            elif path == "/api/log":
                lines = int(q.get("lines", ["80"])[0] or 80)
                self._send(200, mb._log_tail(lines))
            elif path == "/api/status":
                self._send(200, {
                    "ok": True, "mcp_port": mb._PORT, "http_port": _PORT,
                    "mcp_running": mb._SERVER_ERROR is None and mb._SERVER_THREAD is not None and mb._SERVER_THREAD.is_alive(),
                })
            else:
                self._send(404, {"ok": False, "error": "not found", "path": path})
        except Exception as exc:
            LOG.exception("local API GET %s failed", path)
            self._send(500, {"ok": False, "error": f"{type(exc).__name__}: {exc}"})

    def do_POST(self):
        path = urlsplit(self.path).path
        try:
            length = int(self.headers.get("Content-Length", "0") or 0)
            raw = self.rfile.read(length) if length else b"{}"
            body = json.loads(raw.decode("utf-8") or "{}")
            if path == "/api/set":
                tag = body.get("tag", "")
                value = body.get("value")
                self._send(200, mb._call_on_gui(lambda: mb._set_control(tag, value), 120))
            elif path == "/api/apply/headphone":
                self._send(200, mb._call_on_gui(mb._apply_headphone_correction, 300))
            elif path == "/api/apply/binaural":
                self._send(200, mb._call_on_gui(mb._apply_binaural_simulation, 30))
            elif path == "/api/save":
                self._send(200, mb._call_on_gui(mb._save_settings, 20))
            elif path == "/api/click":
                tag = body.get("tag", "")
                self._send(200, mb._call_on_gui(lambda: mb._click_button(tag), 180))
            else:
                self._send(404, {"ok": False, "error": "not found", "path": path})
        except Exception as exc:
            LOG.exception("local API POST %s failed", path)
            self._send(500, {"ok": False, "error": f"{type(exc).__name__}: {exc}"})

    def do_OPTIONS(self):
        self.send_response(204)
        self.send_header("Access-Control-Allow-Origin", "*")
        self.send_header("Access-Control-Allow-Methods", "GET, POST, OPTIONS")
        self.send_header("Access-Control-Allow-Headers", "Content-Type")
        self.end_headers()


_PORT = DEFAULT_PORT


def start(callbacks_module=None) -> None:
    """Start the local HTTP server in a daemon thread (idempotent)."""
    global _PORT, _SERVER, _THREAD, _ERROR
    if _THREAD is not None:  # already started
        return
    try:
        _PORT = int(os.environ.get("ASH_HTTP_PORT", str(DEFAULT_PORT)))
    except ValueError:
        _PORT = DEFAULT_PORT

    def _run():
        global _SERVER, _ERROR
        try:
            _SERVER = ThreadingHTTPServer(("127.0.0.1", _PORT), _Handler)
            _SERVER.daemon_threads = True
            LOG.info("Starting local JSON API at http://127.0.0.1:%s/api", _PORT)
            _SERVER.serve_forever()
        except BaseException as exc:
            _ERROR = f"{type(exc).__name__}: {exc}"
            LOG.error("Local JSON API failed: %s", _ERROR)

    _THREAD = threading.Thread(target=_run, name="ash-local-api", daemon=True)
    _THREAD.start()
