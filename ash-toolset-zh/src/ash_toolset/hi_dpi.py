# -*- coding: utf-8 -*-
# SPDX-License-Identifier: AGPL-3.0-only
# Part of the modified ASH Toolset 4.2.3 used by Equalizer APO Studio.
# Added by Bao Zhengchen, 2026-12-25 (see the repository NOTICE.md).
"""High-DPI support for the localized ASH Toolset build.

Upstream creates a DearPyGui window with no DPI awareness.  On a 150 % display
Windows therefore renders a 1722x717 bitmap and stretches it, which is why all
text looks soft.  This module:

1. opts the process (and UI thread) into Per-Monitor V2 DPI awareness before
   any window exists;
2. computes the primary-display scale (DPI / 96; an ASH_UI_SCALE environment
   variable can override it when testing);
3. wraps DearPyGui's pixel geometry keywords (width / height / pos / spacing)
   so the 96-DPI layout is enlarged by the same factor as the fonts.

All scaling is applied at call time.  Default values, ranges and callback data
are never modified.
"""
from __future__ import annotations

import ctypes
import os
from ctypes import wintypes

_ORIGINAL_SCALE = 1.0
_SCALE = 1.0
_INSTALLED = False

# Pixel-valued keyword arguments used by DearPyGui item constructors.
_GEOM_KEYS = {
    "width", "height", "pos", "x_pos", "y_pos", "indent",
    "min_width", "min_height", "max_width", "max_height",
}
# Functions whose width/height are data (texture dimensions), not layout pixels.
_SKIP_PREFIXES = ("add_static_texture", "add_dynamic_texture", "add_raw_texture",
                  "add_texture", "update_texture", "load_image")
_SKIP_NAMES = {"create_viewport"}


def _enable():
    """Enable Per-Monitor V2 DPI awareness and return the current DPI."""
    dpi = 96
    try:
        user32 = ctypes.windll.user32
        try:
            # DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 == -4
            user32.SetProcessDpiAwarenessContext.restype = wintypes.BOOL
            user32.SetProcessDpiAwarenessContext.argtypes = [wintypes.HANDLE]
            user32.SetProcessDpiAwarenessContext(ctypes.c_void_p(-4))
        except Exception:
            pass
        try:
            user32.SetThreadDpiAwarenessContext.restype = wintypes.HANDLE
            user32.SetThreadDpiAwarenessContext.argtypes = [wintypes.HANDLE]
            user32.SetThreadDpiAwarenessContext(ctypes.c_void_p(-4))
        except Exception:
            pass
        try:
            user32.GetDpiForSystem.restype = wintypes.UINT
            dpi = int(user32.GetDpiForSystem())
        except Exception:
            hdc = user32.GetDC(0)
            dpi = int(ctypes.windll.gdi32.GetDeviceCaps(hdc, 88))  # LOGPIXELSX
            user32.ReleaseDC(0, hdc)
    except Exception:
        pass
    return dpi if dpi and dpi > 0 else 96


def scale() -> float:
    """The UI scale factor determined at install() time."""
    return _SCALE


def _scaled(value):
    if isinstance(value, bool) or value is None:
        return value
    if isinstance(value, (int, float)):
        out = value * _SCALE
        return int(round(out)) if isinstance(value, int) else out
    if isinstance(value, (list, tuple)):
        # pos=(x, y); scale only numeric members
        return type(value)(_scaled(v) for v in value)
    return value


def _scale_geometry(kwargs):
    for key in list(kwargs):
        if key in _GEOM_KEYS and kwargs[key] is not None:
            kwargs[key] = _scaled(kwargs[key])
    return kwargs


def _wrap(name, original):
    def wrapper(*args, **kwargs):
        return original(*args, **_scale_geometry(kwargs))
    wrapper.__name__ = getattr(original, "__name__", name)
    wrapper.__doc__ = getattr(original, "__doc__", None)
    return wrapper


def install():
    """Enable DPI awareness and install the geometry scaling wrappers once."""
    global _SCALE, _ORIGINAL_SCALE, _INSTALLED
    if _INSTALLED:
        return
    _INSTALLED = True

    dpi = _enable()
    env_scale = os.environ.get("ASH_UI_SCALE")
    if env_scale:
        try:
            _SCALE = float(env_scale)
        except ValueError:
            _SCALE = dpi / 96.0
    else:
        _SCALE = dpi / 96.0
    _ORIGINAL_SCALE = _SCALE
    if not (0.5 <= _SCALE <= 4.0):
        _SCALE = 1.0

    import dearpygui.dearpygui as dpg
    # Wrap every public DearPyGui callable that may accept layout geometry.
    # This must include the context-manager functions (child_window, group,
    # tab, table, collapsing_header, window, plot, ...), not just add_*.
    # Only the known pixel-valued keyword names are touched.
    for name in list(dir(dpg)):
        if name.startswith("_") or name in _SKIP_NAMES or name.startswith(_SKIP_PREFIXES):
            continue
        original = getattr(dpg, name)
        if callable(original):
            setattr(dpg, name, _wrap(name, original))

    # DearPyGui theme style values (padding, spacing, rounding) are also pixels.
    original_theme_style = dpg.add_theme_style

    def add_theme_style_scaled(*args, **kwargs):
        args = list(args)
        for i in range(1, len(args)):
            if isinstance(args[i], (int, float)) and not isinstance(args[i], bool):
                args[i] = _scaled(args[i])
        return original_theme_style(*args, **kwargs)

    add_theme_style_scaled.__name__ = "add_theme_style"
    add_theme_style_scaled.__doc__ = getattr(original_theme_style, "__doc__", None)
    dpg.add_theme_style = add_theme_style_scaled

    # dearpygui_extend's file browser uses pixel width/height too
    try:
        import dearpygui_extend as dpge
        orig_browser = dpge.add_file_browser

        def browser_scaled(*args, **kwargs):
            return orig_browser(*args, **_scale_geometry(kwargs))

        browser_scaled.__name__ = getattr(orig_browser, "__name__", "add_file_browser")
        browser_scaled.__doc__ = getattr(orig_browser, "__doc__", None)
        dpge.add_file_browser = browser_scaled
    except Exception:
        pass
