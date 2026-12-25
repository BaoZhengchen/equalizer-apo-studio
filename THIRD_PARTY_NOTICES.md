# Third-party notices

This is a summary of third-party components included in or required by
Equalizer APO Studio. It supplements [`NOTICE.md`](NOTICE.md) and
[`LICENSING.md`](LICENSING.md); the actual license texts govern.

## Included in this repository

| Component | Author / Copyright | License | How it is used |
|---|---|---|---|
| **ASH Toolset 4.2.3** (modified) | Shanon Pearce — https://github.com/ShanonPearce/ASH-Toolset (tag `v4.2.3`) | **AGPL-3.0-only** — full text at [`ash-toolset-zh/src/LICENSE`](ash-toolset-zh/src/LICENSE) and [`LICENSE`](LICENSE) | `ash-toolset-zh/` — modified source, data and packaging. Changes are listed in [`NOTICE.md`](NOTICE.md). |
| **Noto Sans SC** fonts (`NotoSansSC-Regular.otf`, `NotoSansSC-Bold.otf`) | Google / Adobe (Noto project) | **SIL Open Font License 1.1** — text at [`ash-toolset-zh/src/data/external/font/OFL-NotoSansSC.txt`](ash-toolset-zh/src/data/external/font/OFL-NotoSansSC.txt) | Chinese UI font in the modified ASH engine. Fonts are unmodified. |
| **Roboto** fonts | Google | Apache License 2.0 | Present in the ASH data tree for upstream UI use. See upstream ASH Toolset. |
| ASH sample-data files (`src/data/`) | ASH Toolset upstream / its public dataset sources | Distributed with the AGPL-3.0 ASH Toolset source snapshot | Used by the engine. Dataset provenance is documented in the upstream ASH Toolset `README`/docs. |
| **Equalizer APO 1.4.2** official installer + source archive | Equalizer APO authors — https://sourceforge.net/projects/equalizerapo/ | **GPL-2.0** | Stored unmodified in [`installer/vendor/equalizer-apo/`](installer/vendor/equalizer-apo/) and included in the Windows installer. The installer only runs the official EAPO setup when EAPO is not already installed. See [`LICENSING.md`](LICENSING.md). |

## Bundled inside the Windows installer (GitHub Releases)

The one-click Setup executable is a self-contained distribution. Besides the
components above it carries:

| Component | Author | License | Notes |
|---|---|---|---|
| **.NET Runtime 10.0.8** (`Microsoft.NETCore.App` runtime) | .NET Foundation / Microsoft | **MIT** — `LICENSE.txt` and `THIRD-PARTY-NOTICES.txt` are included under `licenses/third-party/dotnet-runtime/` after installation. | Bundled so the app does not require a separate .NET install. |
| **Windows App SDK 1.8 runtime components** (`Microsoft.WindowsAppSDK`, `Base`, `Foundation`, `WinUI`, `DWrite`, `InteractiveExperiences`, `ML`, `Widgets`, `Runtime`) | Microsoft | Microsoft Windows App SDK license terms — `license.txt` and notices are included under `licenses/third-party/windows-app-sdk/` after installation. | Bundled because the publish is `WindowsAppSDKSelfContained=true`. Includes ONNX Runtime / DirectML components covered by the bundled notices. |
| **Microsoft WebView2 loader / SDK components** | Microsoft | Microsoft license terms — included under `licenses/third-party/webview2/` after installation. | Files already included by Windows App SDK runtime payload. |
| **Equalizer APO 1.4.2 official installer** (`EqualizerAPO-x64-1.4.2.exe`, 11,980,366 bytes, MD5 `410aab9749ae4673b950bc29a4eb226f`) and **official source archive** (`EqualizerAPO-src-1.4.2.zip`, 37,939,831 bytes, MD5 `f846c9c6f36ab2d3b0f382d17339ccc9`) | Equalizer APO authors | **GPL-2.0** | Unmodified, from SourceForge release 1.4.2 (2025-03-21). Source archive + GPL text are copied to `licenses/equalizer-apo/` after installation. |

## Referenced externally by the source build / Python engine

| Component | Author | License | Notes |
|---|---|---|---|
| **.NET SDK 10 / Windows App SDK 1.8 NuGet packages / WebView2 SDK** | Microsoft and contributors | Their respective licenses | Restored by NuGet during build; not committed here. |
| **Python packages** listed in [`ash-toolset-zh/src/requirements.txt`](ash-toolset-zh/src/requirements.txt) (`DearPyGui`, `numpy`, `scipy`, `pandas`, `h5py`, `librosa`, `matplotlib`-related stack, `requests`, `mcp`, `uvicorn`, etc.) and `mcp` / `pyinstaller` used for packaging | Various authors | MIT / BSD / Apache-2.0 / ISC etc., per package | Installed from PyPI by the user; not committed here. The distributed `ash_toolset_zh` engine is a PyInstaller bundle that includes Python and those packages; see the PyInstaller-generated notices or package metadata for exact terms. |
| **Inno Setup 7** (build tool only, not included in the product) | Jordan Russell / Martijn Laan | Inno Setup license | Used to compile the Windows installer. |

## Trademarks

Equalizer APO, ASH Toolset, Windows, Microsoft, and all other product names
are the property of their respective owners. Their use here is for
identification and compatibility only and does not imply endorsement.

## No warranty

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. See the AGPL-3.0 text for
the full disclaimer.
