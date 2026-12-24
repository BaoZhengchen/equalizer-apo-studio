# Build ASH Toolset 简体中文版 (onedir, windowed) with PyInstaller.
# Run from the project root with the .venv prepared (see requirements + mcp + pyinstaller).
$ErrorActionPreference = 'Stop'
$proj = Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $proj
& "$proj\.venv\Scripts\pyinstaller.exe" `
  --noconfirm --clean --onedir --windowed `
  --name ash_toolset_zh `
  --contents-directory _internal `
  --icon "$proj\src\data\raw\ash_icon_1.ico" `
  --manifest "$proj\packaging\app.manifest" `
  --paths "$proj\src" `
  --add-data "$proj\src\data;data" `
  --add-data "$proj\src\docs;docs" `
  --add-data "$proj\src\metadata.json;." `
  --add-data "$proj\src\ash_toolset\zh_CN.json;ash_toolset" `
  --add-data "$proj\src\ash_toolset\zh_options.json;ash_toolset" `
  --collect-all mcp `
  --collect-submodules uvicorn `
  --collect-submodules httpx2 `
  --collect-submodules sse_starlette `
  --hidden-import ash_toolset.zh_localization `
  --hidden-import ash_toolset.hi_dpi `
  --hidden-import ash_toolset.mcp_bridge `
  --hidden-import ash_toolset.local_api `
  launcher.py *> "$proj\packaging\pyinstaller-build.log"
if ($LASTEXITCODE -ne 0) {
  Get-Content "$proj\packaging\pyinstaller-build.log" -Tail 60
  exit $LASTEXITCODE
}
if (-not (Test-Path "$proj\dist\ash_toolset_zh\ash_toolset_zh.exe")) {
  Write-Error "Build finished without expected executable"
  exit 1
}
Get-Item "$proj\dist\ash_toolset_zh\ash_toolset_zh.exe" | Select-Object FullName,Length,LastWriteTime | Format-List
$s = Get-ChildItem "$proj\dist\ash_toolset_zh" -Recurse | Measure-Object Length -Sum
Write-Output ("dist size = {0:N1} MB" -f ($s.Sum / 1MB))
Write-Output 'BUILD_OK'
