# One-click installer

`EqualizerAPOStudio-Setup-0.2.0.exe` is a single Inno Setup executable that deploys:

- APO Studio 0.2.0 (self-contained WinUI 3 frontend: .NET 10 + Windows App SDK 1.8 runtime included)
- ASH Toolset 4.2.3 简体中文修改版 (hidden engine in `{app}\engine\ash_toolset_zh`)
- Official Equalizer APO 1.4.2 installer (run only if EAPO is not already installed) + its official source archive and GPL-2.0 text
- License/notice documents, optional desktop shortcut, Start Menu shortcut, uninstall entry

The installed application lives under `C:\Program Files\APO Studio` by default.

## Build

Prerequisites:

- .NET SDK 10 (x64)
- Inno Setup 7 (`ISCC.exe`, default path `C:\Program Files\Inno Setup 7\ISCC.exe`)
- ASH engine build (`..\ash-toolset-zh\dist\ash_toolset_zh`) or pass `-AshDist <path>`

```powershell
# from the repository root
powershell -ExecutionPolicy Bypass -File .\installer\build-installer.ps1
# or, if the ASH dist is elsewhere:
powershell -ExecutionPolicy Bypass -File .\installer\build-installer.ps1 -AshDist "D:\mybuild\ash_toolset_zh"
```

The script runs `dotnet publish` (self-contained, `WindowsAppSDKSelfContained=true`), mirrors the ASH engine into `installer\payload\ash_toolset_zh`, and calls `ISCC.exe` on `EqualizerAPOStudio.iss`. Output: `installer\output\EqualizerAPOStudio-Setup-0.2.0.exe` plus `SHA256SUMS.txt`.

`installer\payload\` and `installer\output\` are generated and should not be committed.

## Installer behavior

1. The wizard is Chinese on Chinese Windows (English fallback). It requires administrator rights because it writes `Program Files` and may register EAPO audio components.
2. Copies the frontend to `{app}`, the engine to `{app}\engine\ash_toolset_zh`, and all notices/sources to `{app}\licenses`.
3. If `%ProgramFiles%\EqualizerAPO\EqualizerAPO.dll` does not exist, runs the bundled **official, unmodified** `EqualizerAPO-x64-1.4.2.exe /S`. Equalizer APO's NSIS installer then opens its `DeviceSelector.exe`; choose the playback devices that should get APO effects and close it. If the DLL already exists, this step is skipped.
4. Creates a public desktop shortcut "Equalizer APO Studio" (an optional task, checked by default), a Start Menu shortcut and an uninstall entry. No separate "ASH Toolset" desktop shortcut is created for fresh installs; its full UI remains reachable from APO Studio.
5. The finish page can start APO Studio directly. APO Studio starts the ASH engine hidden; closing APO Studio closes the ASH instance it started.

## Third-party payloads

- `vendor\equalizer-apo\EqualizerAPO-x64-1.4.2.exe` — official x64 installer, 11,980,366 bytes, MD5 `410AAB9749AE4673B950BC29A4EB226F`, SHA-256 `7403be7427bbe1936a40dded082829b6e217fc4f5990fee5cba501f0ae055afa`. GPL-2.0.
- `vendor\equalizer-apo\EqualizerAPO-src-1.4.2.zip` — official source archive, 37,939,831 bytes, MD5 `F846C9C6F36AB2D3B0F382D17339CCC9`, SHA-256 `bacd5c78be71f3aaab010684ab39f0e5c1bbb45fcd75cbb92c103a145a731dc4`. GPL-2.0. Copied to `{app}\licenses\equalizer-apo` on install.
- `licenses-extra\` — Microsoft .NET Runtime 10.0.8, Windows App SDK 1.8 and WebView2 license/notice texts for the self-contained runtime payload.

See `..\LICENSING.md`, `..\NOTICE.md`, `..\THIRD_PARTY_NOTICES.md` for the full compliance notes.
