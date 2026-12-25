# Equalizer APO 1.4.2 — official, unmodified

This directory contains the **unmodified official** Equalizer APO 1.4.2 x64
release files, used by the all-in-one installer. They are third-party software
by the Equalizer APO authors and are licensed under **GNU GPL v2.0**
(see `License.txt` in this directory and the `LICENSE` inside the source zip).

- Project: <https://sourceforge.net/projects/equalizerapo/>
- Release directory: <https://sourceforge.net/projects/equalizerapo/files/1.4.2/>
- Release date: 2025-03-21

| File | Size (bytes) | MD5 (SourceForge RSS) | SHA-256 |
|---|---:|---|---|
| `EqualizerAPO-x64-1.4.2.exe` | 11,980,366 | `410aab9749ae4673b950bc29a4eb226f` | `7403be7427bbe1936a40dded082829b6e217fc4f5990fee5cba501f0ae055afa` |
| `EqualizerAPO-src-1.4.2.zip` | 37,939,831 | `f846c9c6f36ab2d3b0f382d17339ccc9` | `bacd5c78be71f3aaab010684ab39f0e5c1bbb45fcd75cbb92c103a145a731dc4` |

The installer runs `EqualizerAPO-x64-1.4.2.exe /S` **only when**
`%ProgramFiles%\EqualizerAPO\EqualizerAPO.dll` is not present. Equalizer APO's
NSIS installer still launches its `DeviceSelector.exe` when run with `/S` so
the user can choose which playback devices should have APO effects enabled.
The source archive is copied to `{app}\licenses\equalizer-apo\` on install.

Nothing in this directory has been patched or rebuilt. For the GPL-2.0 source
offer, the complete corresponding source archive is included here and is
installed alongside the license text.
