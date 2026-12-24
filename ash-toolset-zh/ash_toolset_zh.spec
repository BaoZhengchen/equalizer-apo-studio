# -*- mode: python ; coding: utf-8 -*-
# PyInstaller spec for the modified ASH Toolset 简体中文版.
# Relative paths only: run from the ash-toolset-zh directory.
import pathlib

from PyInstaller.utils.hooks import collect_all, collect_submodules

ROOT = pathlib.Path(SPECPATH).resolve()
SRC = ROOT / "src"

datas = [
    (str(SRC / "data"), "data"),
    (str(SRC / "docs"), "docs"),
    (str(SRC / "metadata.json"), "."),
    (str(SRC / "ash_toolset" / "zh_CN.json"), "ash_toolset"),
    (str(SRC / "ash_toolset" / "zh_options.json"), "ash_toolset"),
]
binaries = []
hiddenimports = [
    "ash_toolset.zh_localization",
    "ash_toolset.hi_dpi",
    "ash_toolset.mcp_bridge",
    "ash_toolset.local_api",
]
hiddenimports += collect_submodules("uvicorn")
hiddenimports += collect_submodules("httpx2")
hiddenimports += collect_submodules("sse_starlette")
tmp_ret = collect_all("mcp")
datas += tmp_ret[0]
binaries += tmp_ret[1]
hiddenimports += tmp_ret[2]

a = Analysis(
    [str(ROOT / "launcher.py")],
    pathex=[str(SRC)],
    binaries=binaries,
    datas=datas,
    hiddenimports=hiddenimports,
    hookspath=[],
    hooksconfig={},
    runtime_hooks=[],
    excludes=[],
    noarchive=False,
    optimize=0,
)
pyz = PYZ(a.pure)

exe = EXE(
    pyz,
    a.scripts,
    [],
    exclude_binaries=True,
    name="ash_toolset_zh",
    debug=False,
    bootloader_ignore_signals=False,
    strip=False,
    upx=True,
    console=False,
    disable_windowed_traceback=False,
    argv_emulation=False,
    target_arch=None,
    codesign_identity=None,
    entitlements_file=None,
    icon=[str(SRC / "data" / "raw" / "ash_icon_1.ico")],
    contents_directory="_internal",
    manifest=str(ROOT / "packaging" / "app.manifest"),
)
coll = COLLECT(
    exe,
    a.binaries,
    a.datas,
    strip=False,
    upx=True,
    upx_exclude=[],
    name="ash_toolset_zh",
)
