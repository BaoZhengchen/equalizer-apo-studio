# Bundled runtime license texts

These static notices/license texts are copied to `{app}\licenses\third-party\`
by the installer. They correspond to the self-contained Windows runtime payload
built from the pinned dependency versions in `apo-studio/ApoStudio.csproj`:

| Folder | Component / version | Source file(s) |
|---|---|---|
| `windows-app-sdk/` | Microsoft Windows App SDK 1.8 (`Microsoft.WindowsAppSDK 1.8.260317003`, WinUI / Base / Foundation / DWrite / InteractiveExperiences / Widgets / Runtime components; ONNX Runtime / DirectML notices from `Microsoft.WindowsAppSDK.ML 1.8.2141`) | NuGet package `license.txt`, `NOTICE.txt`, `ThirdPartyNotices.txt` |
| `webview2/` | Microsoft.Web.WebView2 1.0.3179.45 | NuGet package `LICENSE.txt`, `NOTICE.txt` |
| `dotnet-runtime/` | Microsoft.NETCore.App runtime 10.0.8 (win-x64) | Runtime pack `LICENSE.TXT`, `THIRD-PARTY-NOTICES.TXT` |

These texts are unmodified copies. If you update the Windows App SDK or .NET
runtime versions, refresh this folder from the corresponding NuGet/runtime
packages before publishing an installer.
