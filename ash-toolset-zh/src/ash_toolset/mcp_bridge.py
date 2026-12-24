# -*- coding: utf-8 -*-
# SPDX-License-Identifier: AGPL-3.0-only
# Part of the modified ASH Toolset 4.2.3 used by Equalizer APO Studio.
# Added by Bao Zhengchen, 2026-12-25 (see the repository NOTICE.md).
"""Embedded MCP control surface for the localized ASH Toolset build.

DearPyGui must only be touched from the GUI thread.  MCP tool calls arrive on
an HTTP/anyio worker thread, so every GUI read/write is marshalled into a
queue that a per-frame callback drains on the UI thread.

The server is local-only (127.0.0.1) and uses the standard Streamable HTTP MCP
transport at http://127.0.0.1:8765/mcp.  Set ASH_MCP_DISABLE=1 to disable it,
or ASH_MCP_PORT to choose another port.
"""
from __future__ import annotations

import inspect
import json
import logging
import os
import queue
import threading
import time
import traceback
from pathlib import Path
from typing import Any

import dearpygui.dearpygui as dpg

from ash_toolset import constants as CN
from ash_toolset import zh_localization as zh

LOG = logging.getLogger("ash_toolset.mcp")
DEFAULT_PORT = 8765
MCP_PATH = "/mcp"

_QUEUE: "queue.Queue[_GuiRequest]" = queue.Queue()
_INSTALLED = False
_STOPPED = False
_CALLBACKS = None
_SERVER = None
_SERVER_THREAD = None
_SERVER_ERROR = None
_PORT = DEFAULT_PORT
_STARTED_AT = time.time()
_LOG_PATH = Path("log.log").resolve(strict=False)


class _GuiRequest:
    __slots__ = ("fn", "event", "result", "exc")

    def __init__(self, fn):
        self.fn = fn
        self.event = threading.Event()
        self.result = None
        self.exc = None


def _log(message: str) -> None:
    try:
        LOG.info(message)
    except Exception:
        pass


def install(callbacks_module=None) -> None:
    """Start the frame poller (GUI thread) and the MCP HTTP server (daemon thread)."""
    global _INSTALLED, _CALLBACKS, _LOG_PATH
    if _INSTALLED:
        return
    _INSTALLED = True
    _CALLBACKS = callbacks_module
    try:
        logging.getLogger("mcp").setLevel(logging.WARNING)
        logging.getLogger("uvicorn").setLevel(logging.WARNING)
        logging.getLogger("uvicorn.error").setLevel(logging.WARNING)
        logging.getLogger("uvicorn.access").setLevel(logging.WARNING)
    except Exception:
        pass

    # log.log is created relative to the working directory by __main__.py
    try:
        for h in logging.getLogger().handlers:
            if isinstance(h, logging.FileHandler) and h.baseFilename:
                _LOG_PATH = Path(h.baseFilename)
                break
    except Exception:
        pass

    # re-arm every frame; first poll runs on the next frame
    try:
        dpg.set_frame_callback(dpg.get_frame_count() + 1, _poll_gui)
    except Exception:
        LOG.exception("Could not register MCP GUI poll frame callback")

    if os.environ.get("ASH_MCP_DISABLE", "").strip() in ("1", "true", "True", "yes"):
        _log("MCP bridge disabled via ASH_MCP_DISABLE")
        return
    try:
        _PORT = int(os.environ.get("ASH_MCP_PORT", str(DEFAULT_PORT)))
    except ValueError:
        _PORT = DEFAULT_PORT
    global _SERVER_THREAD
    _SERVER_THREAD = threading.Thread(target=_server_main, name="ash-mcp-server", daemon=True)
    _SERVER_THREAD.start()

    # Companion JSON API for the C# WinUI control center (localhost only).
    try:
        from ash_toolset import local_api
        local_api.start(callbacks_module)
    except Exception:
        LOG.exception("Could not start the local JSON API for the WinUI front-end")


def _poll_gui(*_args) -> None:
    """Runs on the DearPyGui main thread once per frame."""
    if _STOPPED:
        return
    try:
        deadline = time.time() + 0.01
        # Drain the queue; stop after a small time slice to keep the UI responsive.
        while time.time() < deadline:
            try:
                req = _QUEUE.get_nowait()
            except queue.Empty:
                break
            try:
                req.result = req.fn()
            except BaseException as exc:  # deliver errors to the MCP caller
                req.exc = exc
            finally:
                req.event.set()
    finally:
        if not _STOPPED:
            try:
                dpg.set_frame_callback(dpg.get_frame_count() + 1, _poll_gui)
            except Exception:
                LOG.exception("Could not re-arm MCP GUI poll callback")


def shutdown() -> None:
    global _STOPPED
    _STOPPED = True


def _call_on_gui(fn, timeout: float = 30.0):
    """Run fn on the DearPyGui thread and return its result."""
    if threading.current_thread() is threading.main_thread():
        return fn()
    if not _INSTALLED or _STOPPED:
        raise RuntimeError("ASH Toolset GUI bridge is not running")
    req = _GuiRequest(fn)
    _QUEUE.put(req)
    if not req.event.wait(timeout):
        raise TimeoutError(
            f"The ASH Toolset GUI did not answer within {timeout:g}s (is the window busy or blocked?)"
        )
    if req.exc is not None:
        raise req.exc
    return req.result


# ---------------------------------------------------------------------------
# GUI-thread helpers
# ---------------------------------------------------------------------------

def _jsonable(value):
    if isinstance(value, (str, int, float, bool)) or value is None:
        return value
    if isinstance(value, (list, tuple)):
        return [_jsonable(v) for v in value]
    if isinstance(value, dict):
        return {str(k): _jsonable(v) for k, v in value.items()}
    if hasattr(value, "tolist"):
        try:
            return _jsonable(value.tolist())
        except Exception:
            pass
    if hasattr(value, "item"):
        try:
            return value.item()
        except Exception:
            pass
    return str(value)


def _exists(tag) -> bool:
    try:
        return bool(dpg.does_item_exist(tag))
    except Exception:
        return False


def _safe_value(tag, default=None):
    try:
        return dpg.get_value(tag)
    except Exception:
        return default


def _safe_type(tag):
    try:
        return dpg.get_item_type(tag)
    except Exception:
        return None


def _display_value(value):
    try:
        return zh.option_to_zh(value)
    except Exception:
        return value


def _state_snapshot() -> dict:
    """Read the live, user-visible state from DearPyGui (must run on GUI thread)."""

    def val(tag, default=None):
        return _safe_value(tag, default)

    def bval(tag):
        try:
            return bool(dpg.get_value(tag))
        except Exception:
            return None

    def progress(tag):
        try:
            v = dpg.get_value(tag)
            return round(float(v), 3) if isinstance(v, (int, float)) else v
        except Exception:
            return None

    state = {
        "app": {
            "name": "ASH Toolset 简体中文版",
            "version": getattr(CN, "__version__", "4.2.3"),
            "language": "zh-CN",
            "mcp_running": _SERVER_ERROR is None and _SERVER_THREAD is not None and _SERVER_THREAD.is_alive(),
            "mcp_endpoint": f"http://127.0.0.1:{_PORT}{MCP_PATH}",
            "mcp_error": _SERVER_ERROR,
            "mcp_uptime_seconds": round(time.time() - _STARTED_AT, 1),
            "winui_local_api": "http://127.0.0.1:8767/api",
        },
        "headphone_correction": {
            "database": val("hpcf_active_database"),
            "brand": val("hpcf_brand"),
            "headphone": val("hpcf_headphone"),
            "sample": val("hpcf_sample"),
            "enabled": bval("e_apo_hpcf_conv"),
            "auto_apply_selection": bval("e_apo_auto_apply_hpcf_sel"),
            "applied_set": val("e_apo_sel_hpcf"),
            "current_filter": val("e_apo_curr_hpcf"),
            "target_curve": val("hpcf_target_curve"),
            "fir_length": val("hpcf_fir_length"),
            "progress": progress("e_apo_progress_bar_hpcf"),
        },
        "binaural_simulation": {
            "acoustic_space": val("acoustic_space"),
            "direct_sound_gain_db": val("direct_gain"),
            "spatial_resolution": val("e_apo_brir_spat_res"),
            "hrtf_type": val("brir_hrtf_type"),
            "hrtf_dataset": val("brir_hrtf_dataset"),
            "hrtf": val("brir_hrtf"),
            "room_target": val("room_target"),
            "headphone_compensation": val("brir_hp_comp"),
            "equal_loudness": val("brir_elf"),
            "crossover_mode": val("crossover_f_mode"),
            "crossover_frequency_hz": val("crossover_f"),
            "enabled": bval("e_apo_brir_conv"),
            "applied_set": val("e_apo_sel_brir_set"),
            "current_set": val("e_apo_curr_brir_set"),
            "progress": progress("e_apo_progress_bar_brir"),
            "busy": bool(dpg.get_item_user_data("e_apo_brir_tag")) if _exists("e_apo_brir_tag") else None,
        },
        "equalizer_apo_output": {
            "input_channels": val("e_apo_audio_channels"),
            "upmixing_method": val("e_apo_upmix_method"),
            "spatial_resolution": val("e_apo_brir_spat_res"),
            "auto_gain": val("e_apo_prevent_clip"),
            "overall_gain_db": val("e_apo_gain_oa"),
            "output_wav_sample_rate": val("wav_sample_rate"),
            "output_wav_bit_depth": val("wav_bit_depth"),
            "config_folder": val("e_apo_config_folder"),
            "main_export_folder": val("selected_folder_base"),
        },
        "ui": {
            "ui_scale": None,  # filled by the async get_state tool with hi_dpi import
            "active_tab": None,
        },
    }
    try:
        tv = val("tab_bar")
        state["ui"]["active_tab"] = dpg.get_item_alias(tv) or tv
    except Exception:
        state["ui"]["active_tab"] = val("tab_bar")
    try:
        from ash_toolset import hi_dpi
        state["ui"]["ui_scale"] = round(hi_dpi.scale(), 3)
    except Exception:
        pass
    return state


_ALLOWED_KINDS = {
    "mvcombo": "combo",
    "mvlistbox": "listbox",
    "mvradiobutton": "radio",
    "mvcheckbox": "checkbox",
    "mvsliderfloat": "slider",
    "mvsliderint": "slider",
    "mvinputfloat": "number",
    "mvinputint": "number",
    "mvinputtext": "text",
    "mvdragfloat": "number",
    "mvdragint": "number",
    "mvselectable": "checkbox",
    "mvbutton": "button",
    "mvimagebutton": "button",
}


def _kind_of(type_string):
    if not isinstance(type_string, str):
        return None
    tail = type_string.rsplit("::", 1)[-1].lower()
    return _ALLOWED_KINDS.get(tail)


def _label_of(tag):
    try:
        cfg = dpg.get_item_configuration(tag)
        return cfg.get("label", "") or ""
    except Exception:
        return ""


def _control_descriptor(tag) -> dict | None:
    typ = _safe_type(tag)
    kind = _kind_of(typ)
    if not kind:
        return None
    value = _safe_value(tag)
    desc = {
        "tag": tag,
        "kind": kind,
        "type": typ.rsplit("::", 1)[-1],
        "label": _label_of(tag),
        "value": _jsonable(value),
        "display_value": _jsonable(_display_value(value)),
    }
    if kind in ("combo", "listbox", "radio"):
        try:
            items = dpg.get_item_configuration(tag).get("items", []) or []
            desc["option_count"] = len(items)
        except Exception:
            desc["option_count"] = None
    return desc


def _list_controls(query: str = "", kinds: str | None = None, limit: int = 100) -> dict:
    query_l = (query or "").strip().lower()
    wanted = None
    if kinds:
        wanted = {k.strip().lower() for k in kinds.split(",") if k.strip()}
    rows = []
    total = 0
    # get_all_items() only returns numeric IDs; aliases/tags are exposed by get_aliases().
    try:
        tags = dpg.get_aliases()
    except Exception:
        tags = []
    for tag in tags:
        if not isinstance(tag, str):
            continue
        desc = _control_descriptor(tag)
        if desc is None:
            continue
        if wanted and desc["kind"] not in wanted:
            continue
        label_text = str(desc.get("label") or "")
        display_text = str(desc.get("display_value") or "")
        if query_l and query_l not in tag.lower() and query_l not in label_text.lower() and query_l not in display_text.lower():
            continue
        total += 1
        if len(rows) < max(1, min(int(limit or 100), 500)):
            rows.append(desc)
    return {"total": total, "returned": len(rows), "controls": rows}


def _get_control_options(tag: str, query: str = "", limit: int = 200) -> dict:
    if not _exists(tag):
        return {"ok": False, "error": f"Unknown control tag: {tag}"}
    kind = _kind_of(_safe_type(tag))
    if kind not in ("combo", "listbox", "radio"):
        return {"ok": False, "error": f"Control {tag} is not an option widget (kind={kind})"}
    items = dpg.get_item_configuration(tag).get("items", []) or []
    query_l = (query or "").strip().lower()
    options = []
    for label in items:
        canonical = zh.option_to_en(label)
        if query_l and query_l not in str(canonical).lower() and query_l not in str(label).lower():
            continue
        options.append({"value": canonical, "label": label})
    max_n = max(1, min(int(limit or 200), 2000))
    return {
        "ok": True,
        "tag": tag,
        "kind": kind,
        "label": _label_of(tag),
        "current": _jsonable(_safe_value(tag)),
        "total": len(options),
        "returned": min(len(options), max_n),
        "options": options[:max_n],
    }


def _coerce_numeric(value, is_int: bool):
    if isinstance(value, bool) or value is None:
        raise ValueError("expected a number")
    if isinstance(value, str):
        value = value.strip()
        try:
            value = int(value) if is_int else float(value)
        except ValueError:
            raise ValueError("expected a number")
    if isinstance(value, (int, float)):
        if is_int:
            if isinstance(value, float) and not value.is_integer():
                raise ValueError("expected an integer")
            return int(value)
        return float(value)
    raise ValueError("expected a number")


def _invoke_callback(callback, args):
    """Call a DearPyGui callback respecting how many positional args it accepts."""
    try:
        sig = inspect.signature(callback)
    except (TypeError, ValueError):
        return callback(*args)
    params = list(sig.parameters.values())
    if any(p.kind == inspect.Parameter.VAR_POSITIONAL for p in params):
        return callback(*args)
    n = sum(1 for p in params if p.kind in (inspect.Parameter.POSITIONAL_ONLY,
                                            inspect.Parameter.POSITIONAL_OR_KEYWORD))
    return callback(*args[:n])


def _set_control(tag: str, value: Any) -> dict:
    if not _exists(tag):
        return {"ok": False, "error": f"Unknown control tag: {tag}"}
    typ = _safe_type(tag)
    kind = _kind_of(typ)
    if kind is None:
        return {"ok": False, "error": f"Control {tag} has unsupported type {typ}"}

    old_value = _safe_value(tag)
    old_display = _display_value(old_value)

    try:
        if kind in ("combo", "listbox", "radio"):
            items = dpg.get_item_configuration(tag).get("items", []) or []
            raw_values = value if isinstance(value, list) else [value]
            if not raw_values:
                raise ValueError("no value supplied")
            for rv in raw_values:
                rv_zh = zh.option_to_zh(rv)
                if rv_zh not in items and rv not in items:
                    preview = ", ".join(str(x) for x in items[:12])
                    raise ValueError(f"value {rv!r} is not one of the current options: [{preview}{', ...' if len(items) > 12 else ''}]")
            dpg.set_value(tag, value)
        elif kind == "checkbox":
            if isinstance(value, str):
                lv = value.strip().lower()
                if lv in ("true", "1", "yes", "on"):
                    value = True
                elif lv in ("false", "0", "no", "off"):
                    value = False
                else:
                    raise ValueError("checkbox value must be true or false")
            elif isinstance(value, (int, float)) and not isinstance(value, bool) and value in (0, 1):
                value = bool(value)
            if not isinstance(value, bool):
                raise ValueError("checkbox value must be true or false")
            dpg.set_value(tag, value)
        elif kind == "number":
            tail = (typ.rsplit("::", 1)[-1] or "").lower()
            is_int = tail.endswith("int")
            value = _coerce_numeric(value, is_int)
            dpg.set_value(tag, value)
        elif kind == "slider":
            tail = (typ.rsplit("::", 1)[-1] or "").lower()
            is_int = tail.endswith("int")
            value = _coerce_numeric(value, is_int)
            dpg.set_value(tag, value)
        elif kind == "text":
            if not isinstance(value, str):
                value = str(value)
            dpg.set_value(tag, value)
        else:
            return {"ok": False, "error": f"Unsupported control kind: {kind}"}
    except Exception as exc:
        return {"ok": False, "tag": tag, "kind": kind, "error": str(exc)}

    # Let the application's normal callback update derived state / persist settings.
    new_value = _safe_value(tag)
    callback_invoked = False
    callback_error = None
    try:
        callback = dpg.get_item_callback(tag)
    except Exception:
        callback = None
    if callable(callback):
        try:
            user_data = None
            try:
                user_data = dpg.get_item_user_data(tag)
            except Exception:
                pass
            callback_invoked = True
            _invoke_callback(callback, (tag, new_value, user_data))
        except Exception as exc:
            callback_error = f"{type(exc).__name__}: {exc}"
            LOG.exception("callback for %s failed", tag)
    final_value = _safe_value(tag)
    result = {
        "ok": callback_error is None,
        "tag": tag,
        "kind": kind,
        "old_value": _jsonable(old_value),
        "old_display_value": _jsonable(old_display),
        "new_value": _jsonable(final_value),
        "new_display_value": _jsonable(_display_value(final_value)),
        "callback_invoked": callback_invoked,
    }
    if callback_error:
        result["error"] = callback_error
    return result


def _click_button(tag: str) -> dict:
    """Invoke a normal push/image button's callback as if it was clicked."""
    if not _exists(tag):
        return {"ok": False, "error": f"Unknown button tag: {tag}"}
    typ = _safe_type(tag)
    tail = (typ or "").rsplit("::", 1)[-1]
    if tail not in ("mvButton", "mvImageButton"):
        return {"ok": False, "error": f"{tag} is not a button (type={typ})"}
    try:
        callback = dpg.get_item_callback(tag)
    except Exception:
        callback = None
    if not callable(callback):
        return {"ok": False, "error": f"Button {tag} has no callback"}
    user_data = None
    try:
        user_data = dpg.get_item_user_data(tag)
    except Exception:
        pass
    try:
        _invoke_callback(callback, (tag, None, user_data))
        return {"ok": True, "tag": tag, "clicked": True}
    except Exception as exc:
        LOG.exception("button callback for %s failed", tag)
        return {"ok": False, "tag": tag, "error": f"{type(exc).__name__}: {exc}"}


def _apply_headphone_correction() -> dict:
    """Trigger the same action as the 'Apply Headphone Correction' button."""
    if _CALLBACKS is None:
        return {"ok": False, "error": "callbacks module not registered"}
    try:
        _CALLBACKS.e_apo_apply_hpcf_params()
        state = _state_snapshot()["headphone_correction"]
        return {"ok": True, "action": "apply_headphone_correction", "state": state}
    except Exception as exc:
        LOG.exception("apply headphone correction failed")
        return {"ok": False, "error": f"{type(exc).__name__}: {exc}"}


def _apply_binaural_simulation() -> dict:
    if _CALLBACKS is None:
        return {"ok": False, "error": "callbacks module not registered"}
    try:
        _CALLBACKS.e_apo_apply_brir_params()
        state = _state_snapshot()["binaural_simulation"]
        return {"ok": True, "action": "apply_binaural_simulation", "state": state,
                "note": "Processing runs in the background; poll ash_get_state or ash_get_log_tail."}
    except Exception as exc:
        LOG.exception("apply binaural simulation failed")
        return {"ok": False, "error": f"{type(exc).__name__}: {exc}"}


def _save_settings() -> dict:
    if _CALLBACKS is None:
        return {"ok": False, "error": "callbacks module not registered"}
    try:
        _CALLBACKS.save_settings()
        return {"ok": True, "action": "save_settings"}
    except Exception as exc:
        return {"ok": False, "error": f"{type(exc).__name__}: {exc}"}


def _log_tail(lines: int = 40) -> dict:
    lines = max(1, min(int(lines or 40), 500))
    try:
        text = _LOG_PATH.read_text(encoding="utf-8", errors="replace").splitlines()
        return {"ok": True, "path": str(_LOG_PATH), "total_lines": len(text), "lines": text[-lines:]}
    except Exception as exc:
        return {"ok": False, "path": str(_LOG_PATH), "error": str(exc)}


# ---------------------------------------------------------------------------
# MCP server
# ---------------------------------------------------------------------------

def _dumps(obj) -> str:
    return json.dumps(obj, ensure_ascii=False, indent=2)


def _offline_info() -> dict:
    return {
        "ok": False,
        "error": "The ASH Toolset GUI is not responding through its per-frame bridge.",
        "server_time": time.strftime("%Y-%m-%d %H:%M:%S"),
    }


def _build_server():
    from mcp.server.mcpserver import MCPServer

    server = MCPServer(
        name="ash_toolset",
        instructions=(
            "Controls the running ASH Toolset 4.2.3 简体中文版 desktop audio tool. "
            "Call ash_get_state first. Use ash_list_controls / ash_get_control_options "
            "to discover tags and valid values; ash_set_control behaves like changing "
            "the control in the UI and fires the app's normal callback. "
            "ash_apply_headphone_correction and ash_apply_binaural_simulation perform "
            "the real Equalizer APO apply actions and may change system audio."
        ),
    )

    @server.tool()
    def ash_get_state() -> str:
        """Read the live ASH Toolset state (selected headphone/acoustic space, settings, MCP status)."""
        try:
            return _dumps(_call_on_gui(_state_snapshot, 15))
        except Exception as exc:
            return _dumps({"ok": False, "error": str(exc)})

    @server.tool()
    def ash_list_controls(query: str = "", kinds: str = "", limit: int = 100) -> str:
        """List live UI controls. Optional query matches tag/label/value; kinds is comma-separated (combo,listbox,radio,checkbox,slider,number,text)."""
        try:
            return _dumps(_call_on_gui(lambda: _list_controls(query, kinds or None, limit), 20))
        except Exception as exc:
            return _dumps({"ok": False, "error": str(exc)})

    @server.tool()
    def ash_get_control_options(tag: str, query: str = "", limit: int = 200) -> str:
        """List current options for a combo/listbox/radio control, with canonical value and Chinese display label."""
        try:
            return _dumps(_call_on_gui(lambda: _get_control_options(tag, query, limit), 20))
        except Exception as exc:
            return _dumps({"ok": False, "error": str(exc)})

    @server.tool()
    def ash_set_control(tag: str, value: Any) -> str:
        """Change one UI control like a user would (validates options/type, fires its callback). Returns old/new state."""
        try:
            return _dumps(_call_on_gui(lambda: _set_control(tag, value), 120))
        except Exception as exc:
            return _dumps({"ok": False, "error": str(exc)})

    @server.tool()
    def ash_apply_headphone_correction() -> str:
        """Apply the currently selected headphone correction in Equalizer APO (equivalent to the Apply button)."""
        try:
            return _dumps(_call_on_gui(_apply_headphone_correction, 300))
        except Exception as exc:
            return _dumps({"ok": False, "error": str(exc)})

    @server.tool()
    def ash_apply_binaural_simulation() -> str:
        """Generate/apply the current binaural simulation in Equalizer APO (starts background processing)."""
        try:
            return _dumps(_call_on_gui(_apply_binaural_simulation, 30))
        except Exception as exc:
            return _dumps({"ok": False, "error": str(exc)})

    @server.tool()
    def ash_click_button(tag: str) -> str:
        """Invoke a normal ASH Toolset button by its tag (same callback as clicking it in the UI)."""
        try:
            return _dumps(_call_on_gui(lambda: _click_button(tag), 180))
        except Exception as exc:
            return _dumps({"ok": False, "error": str(exc)})

    @server.tool()
    def ash_save_settings() -> str:
        """Persist the current ASH Toolset settings to settings.ini."""
        try:
            return _dumps(_call_on_gui(_save_settings, 20))
        except Exception as exc:
            return _dumps({"ok": False, "error": str(exc)})

    @server.tool()
    def ash_get_log_tail(lines: int = 40) -> str:
        """Return the last lines of the ASH Toolset log (useful after apply operations)."""
        try:
            return _dumps(_log_tail(lines))
        except Exception as exc:
            return _dumps({"ok": False, "error": str(exc)})

    return server


def _server_main():
    global _SERVER, _SERVER_ERROR
    try:
        import uvicorn  # noqa: F401 (make sure it is available to MCPServer)
        server = _build_server()
        _SERVER = server
        _STARTED_AT = time.time()
        _log(f"Starting MCP server at http://127.0.0.1:{_PORT}{MCP_PATH}")
        server.run(
            transport="streamable-http",
            host="127.0.0.1",
            port=_PORT,
            streamable_http_path=MCP_PATH,
        )
    except BaseException as exc:  # port in use, missing dependency, etc.
        _SERVER_ERROR = f"{type(exc).__name__}: {exc}"
        LOG.error("MCP server failed: %s\n%s", _SERVER_ERROR, traceback.format_exc())
