# Third-party notices

This is a summary of third-party components that are included in or required by
Equalizer APO Studio. It supplements [`NOTICE.md`](NOTICE.md) and
[`LICENSING.md`](LICENSING.md); the actual license texts govern.

## Included in this repository

| Component | Author / Copyright | License | How it is used |
|---|---|---|---|
| **ASH Toolset 4.2.3** (modified) | Shanon Pearce — https://github.com/ShanonPearce/ASH-Toolset (tag `v4.2.3`) | **AGPL-3.0-only** — full text at [`ash-toolset-zh/src/LICENSE`](ash-toolset-zh/src/LICENSE) and [`LICENSE`](LICENSE) | `ash-toolset-zh/` — modified source, data and packaging. Changes are listed in [`NOTICE.md`](NOTICE.md). |
| **Noto Sans SC** fonts (`NotoSansSC-Regular.otf`, `NotoSansSC-Bold.otf`) | Google / Adobe (Noto project) | **SIL Open Font License 1.1** — text at [`ash-toolset-zh/src/data/external/font/OFL-NotoSansSC.txt`](ash-toolset-zh/src/data/external/font/OFL-NotoSansSC.txt) | Chinese UI font in the modified ASH engine. Fonts are unmodified. |
| **Roboto** fonts | Google | Apache License 2.0 | Present in the ASH data tree for upstream UI use. See upstream ASH Toolset. |
| ASH sample-data files (`src/data/`) | ASH Toolset upstream / its public dataset sources | Distributed with the AGPL-3.0 ASH Toolset source snapshot | Used by the engine. Dataset provenance is documented in the upstream ASH Toolset `README`/docs. |

## External, not bundled in this repository

| Component | Author | License | Notes |
|---|---|---|---|
| **Equalizer APO 1.4.2** | Equalizer APO authors — https://sourceforge.net/projects/equalizerapo/ | **GPL-2.0** | Not included here. Must be installed separately. The app only reads/writes its config files. See [`LICENSING.md`](LICENSING.md). |
| **.NET 10 / Windows App SDK 1.8 / WinUI 3 / WebView2 SDK** | Microsoft and contributors | Their respective open-source licenses (e.g. MIT) | Referenced as NuGet packages in `apo-studio/ApoStudio.csproj`; binaries are not committed here. |
| **Python packages** listed in [`ash-toolset-zh/src/requirements.txt`](ash-toolset-zh/src/requirements.txt) (`DearPyGui`, `numpy`, `scipy`, `pandas`, `h5py`, `librosa`, `matplotlib`-related stack, `requests`, `mcp`, `uvicorn`, etc.) | Various authors | MIT / BSD / Apache-2.0 / ISC etc., per package | Installed from PyPI by the user; not committed here. See each project's metadata for exact terms. |

## Trademarks

Equalizer APO, ASH Toolset, Windows, Microsoft, and all other product names
are the property of their respective owners. Their use here is for
identification and compatibility only and does not imply endorsement.

## No warranty

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. See the AGPL-3.0 text for
the full disclaimer.
