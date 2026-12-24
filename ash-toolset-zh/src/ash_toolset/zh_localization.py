# -*- coding: utf-8 -*-
# SPDX-License-Identifier: AGPL-3.0-only
# Part of the modified ASH Toolset 4.2.3 used by Equalizer APO Studio.
# Added by Bao Zhengchen, 2026-12-25 (see the repository NOTICE.md).
"""Simplified Chinese display layer for ASH Toolset 4.2.3.

The upstream application hard-codes its English UI strings in DearPyGui calls.
This module keeps that source untouched and translates display-only arguments
at runtime using a JSON dictionary.  Internal values, item tags and callback
data are never changed.

Set ASH_ZH_TRACE_FILE to a file path to log display strings that have no
Chinese entry yet (used while building/validating the translation).
"""
from __future__ import annotations

import json
import os
import inspect
from pathlib import Path

import dearpygui.dearpygui as dpg

_DICT_PATH = Path(__file__).with_name("zh_CN.json")
_TRANSLATIONS = json.loads(_DICT_PATH.read_text(encoding="utf-8"))
_OPTIONS_PATH = Path(__file__).with_name("zh_options.json")
try:
    _OPTION_TRANSLATIONS = json.loads(_OPTIONS_PATH.read_text(encoding="utf-8"))
except FileNotFoundError:
    _OPTION_TRANSLATIONS = {}
_OPTION_REVERSE = {v: k for k, v in _OPTION_TRANSLATIONS.items()}
_TRACE_FILE = os.environ.get("ASH_ZH_TRACE_FILE")
_INSTALLED = False


def font_chars():
    """Codepoints used by the Chinese UI (plus source-string punctuation).

    Using an exact charset avoids both '?' boxes from the upstream Roboto font
    and the large atlas cost of loading every CJK glyph seven times.
    """
    chars = set()
    for text in list(_TRANSLATIONS.keys()) + list(_TRANSLATIONS.values()):
        chars.update(ord(ch) for ch in text if ord(ch) >= 0x20)
    for text in list(_OPTION_TRANSLATIONS.keys()) + list(_OPTION_TRANSLATIONS.values()):
        chars.update(ord(ch) for ch in text if ord(ch) >= 0x20)
    chars.update(ord(ch) for ch in "…“”‘’·°–—•→←↑↓≤≥×÷±µ")
    return sorted(chars)


def _trace(kind: str, text: str) -> None:
    if not _TRACE_FILE:
        return
    try:
        with open(_TRACE_FILE, "a", encoding="utf-8") as fh:
            fh.write(f"{kind}\t{text!r}\n")
    except Exception:
        pass


def tr(text):
    """Translate a display string while retaining its outer whitespace."""
    if not isinstance(text, str) or not text.strip():
        return text
    core = text.strip()
    translated = _TRANSLATIONS.get(core)
    if translated is None:
        if any("a" <= ch.lower() <= "z" for ch in core):
            _trace("MISS", text)
        return text
    start = len(text) - len(text.lstrip())
    end = len(text.rstrip())
    return text[:start] + translated + text[end:]


def _map_values(value, mapping):
    if isinstance(value, str):
        if not value.strip():
            return value
        start = len(value) - len(value.lstrip())
        end = len(value.rstrip())
        core = value.strip()
        mapped = mapping.get(core)
        if mapped is None:
            return value
        return value[:start] + mapped + value[end:]
    if isinstance(value, list):
        return [_map_values(v, mapping) for v in value]
    if isinstance(value, tuple):
        return tuple(_map_values(v, mapping) for v in value)
    return value


def option_to_zh(value):
    return _map_values(value, _OPTION_TRANSLATIONS)


def option_to_en(value):
    return _map_values(value, _OPTION_REVERSE)


def _is_option_type(item_type) -> bool:
    return isinstance(item_type, str) and any(
        k in item_type for k in ("mvCombo", "mvListbox", "mvRadioButton")
    )


def _wrap_text(func):
    original = getattr(dpg, func)

    def wrapper(*args, **kwargs):
        if args and isinstance(args[0], str):
            args = (tr(args[0]),) + args[1:]
        if isinstance(kwargs.get("default_value"), str):
            kwargs["default_value"] = tr(kwargs["default_value"])
        if isinstance(kwargs.get("text"), str):
            kwargs["text"] = tr(kwargs["text"])
        if isinstance(kwargs.get("label"), str):
            kwargs["label"] = tr(kwargs["label"])
        return original(*args, **kwargs)

    wrapper.__name__ = getattr(original, "__name__", func)
    wrapper.__doc__ = getattr(original, "__doc__", None)
    setattr(dpg, func, wrapper)


def _wrap_label(func):
    original = getattr(dpg, func)

    def wrapper(*args, **kwargs):
        if isinstance(kwargs.get("label"), str):
            kwargs["label"] = tr(kwargs["label"])
        if isinstance(kwargs.get("overlay"), str):
            kwargs["overlay"] = tr(kwargs["overlay"])
        return original(*args, **kwargs)

    wrapper.__name__ = getattr(original, "__name__", func)
    wrapper.__doc__ = getattr(original, "__doc__", None)
    setattr(dpg, func, wrapper)


_LABEL_FUNCS = (
    "tab", "add_button", "add_tab", "add_checkbox", "collapsing_header",
    "add_input_float", "add_input_int", "add_listbox", "add_selectable",
    "add_input_text", "add_progress_bar", "add_plot_axis", "add_line_series",
    "add_slider_float", "add_table_column", "add_combo", "plot",
    "add_radio_button", "add_menu_item", "add_menu", "add_tree_node",
    "add_window", "add_child_window", "add_group", "add_collapsing_header",
    "add_label_text", "add_color_picker",
)


def install() -> None:
    """Patch DearPyGui display entry points exactly once."""
    global _INSTALLED
    if _INSTALLED:
        return
    _INSTALLED = True

    _wrap_text("add_text")

    for name in _LABEL_FUNCS:
        if hasattr(dpg, name):
            _wrap_label(name)

    # file browser label from dearpygui_extend
    try:
        import dearpygui_extend as dpge
        orig_browser = dpge.add_file_browser

        def browser_wrapper(*args, **kwargs):
            if isinstance(kwargs.get("label"), str):
                kwargs["label"] = tr(kwargs["label"])
            return orig_browser(*args, **kwargs)

        browser_wrapper.__name__ = getattr(orig_browser, "__name__", "add_file_browser")
        browser_wrapper.__doc__ = getattr(orig_browser, "__doc__", None)
        dpge.add_file_browser = browser_wrapper
    except Exception:
        pass

    original_set_item_label = dpg.set_item_label

    def set_item_label(item, label, *args, **kwargs):
        if isinstance(label, str):
            label = tr(label)
        return original_set_item_label(item, label, *args, **kwargs)

    dpg.set_item_label = set_item_label

    original_configure_item = dpg.configure_item

    def configure_item(item, **kwargs):
        if isinstance(kwargs.get("label"), str):
            kwargs["label"] = tr(kwargs["label"])
        if isinstance(kwargs.get("overlay"), str):
            kwargs["overlay"] = tr(kwargs["overlay"])
        return original_configure_item(item, **kwargs)

    dpg.configure_item = configure_item

    original_set_value = dpg.set_value

    def set_value(item, value, *args, **kwargs):
        # Translate dynamically written status text, but never control values.
        if isinstance(value, str):
            try:
                item_type = dpg.get_item_type(item)
            except Exception:
                item_type = None
            if item_type in ("mvAppItemType::mvText", "mvAppItemType::mvLabelText"):
                value = tr(value)
        return original_set_value(item, value, *args, **kwargs)

    dpg.set_value = set_value

    # ---- Option values (combo / listbox / radio button) --------------------
    # Display the Chinese labels while every callback and get_value() still
    # receives the original English value that the application compares.
    def text_to_en_if_option(value, item) -> object:
        return option_to_en(value)

    def wrap_option_callback(callback):
        try:
            sig = inspect.signature(callback)
            positional = [p for p in sig.parameters.values()
                          if p.kind in (p.POSITIONAL_ONLY, p.POSITIONAL_OR_KEYWORD)]
            accepts_varargs = any(p.kind == p.VAR_POSITIONAL for p in sig.parameters.values())
            max_pos = len(positional)
        except (TypeError, ValueError):
            max_pos = None
            accepts_varargs = True

        def callback_wrapper(*args):
            args = list(args)
            if len(args) >= 2:
                args[1] = option_to_en(args[1])
            if not accepts_varargs and max_pos is not None and len(args) > max_pos:
                args = args[:max_pos]
            return callback(*args)

        callback_wrapper.__name__ = getattr(callback, "__name__", "option_callback")
        return callback_wrapper

    def _wrap_option_widget(func):
        original = getattr(dpg, func)

        def wrapper(*args, **kwargs):
            if args:
                a = list(args)
                if isinstance(a[0], (list, tuple)):
                    a[0] = option_to_zh(a[0])
                args = tuple(a)
            if "items" in kwargs:
                kwargs["items"] = option_to_zh(kwargs["items"])
            if "default_value" in kwargs and isinstance(kwargs["default_value"], (str, list, tuple)):
                kwargs["default_value"] = option_to_zh(kwargs["default_value"])
            cb = kwargs.get("callback")
            if callable(cb):
                kwargs["callback"] = wrap_option_callback(cb)
            return original(*args, **kwargs)

        wrapper.__name__ = getattr(original, "__name__", func)
        wrapper.__doc__ = getattr(original, "__doc__", None)
        return wrapper

    for name in ("add_combo", "add_listbox", "add_radio_button"):
        if hasattr(dpg, name):
            setattr(dpg, name, _wrap_option_widget(name))

    # configure_item(items=...) and dynamic default values on option widgets
    old_configure_after_options = dpg.configure_item

    def configure_item_with_options(item, **kwargs):
        if "items" in kwargs:
            kwargs["items"] = option_to_zh(kwargs["items"])
        if "default_value" in kwargs and isinstance(kwargs["default_value"], (str, list, tuple)):
            try:
                if _is_option_type(dpg.get_item_type(item)):
                    kwargs["default_value"] = option_to_zh(kwargs["default_value"])
            except Exception:
                pass
        return old_configure_after_options(item, **kwargs)

    dpg.configure_item = configure_item_with_options

    # set_value / get_value need the same Chinese <-> English mapping
    old_set_value_after_options = dpg.set_value
    old_get_value = dpg.get_value

    def set_value_with_options(item, value, *args, **kwargs):
        try:
            item_type = dpg.get_item_type(item)
        except Exception:
            item_type = None
        if isinstance(value, (str, list, tuple)):
            if _is_option_type(item_type):
                value = option_to_zh(value)
            elif item_type in ("mvAppItemType::mvText", "mvAppItemType::mvLabelText"):
                value = tr(value)
        return old_set_value_after_options(item, value, *args, **kwargs)

    def get_value_with_options(item, *args, **kwargs):
        value = old_get_value(item, *args, **kwargs)
        try:
            item_type = dpg.get_item_type(item)
        except Exception:
            item_type = None
        if _is_option_type(item_type):
            return option_to_en(value)
        return value

    dpg.set_value = set_value_with_options
    dpg.get_value = get_value_with_options
