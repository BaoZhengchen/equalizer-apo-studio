# ASH Toolset 4.2.3 — 简体中文修改版

本目录是 **Shanon Pearce** 的 [ASH Toolset](https://github.com/ShanonPearce/ASH-Toolset) **v4.2.3** 的修改版，为 Equalizer APO Studio 提供简体中文界面、高 DPI 支持、MCP 接口与本地 JSON 控制接口。

- **上游作者 / 版权：** Shanon Pearce
- **上游仓库：** <https://github.com/ShanonPearce/ASH-Toolset>（tag `v4.2.3`）
- **许可：** GNU Affero General Public License v3.0-only（见 [`src/LICENSE`](src/LICENSE)；根仓库的 [`LICENSE`](../LICENSE) 为同一许可证全文）
- **修改日期：** 2026-12-25
- **修改者：** Bao Zhengchen（GitHub: [@BaoZhengchen](https://github.com/BaoZhengchen)）

> 这是非官方修改版，原作者未参与或背书本目录中的改动。修改内容与新增文件详见仓库的 [`NOTICE.md`](../NOTICE.md)。

## 本修改版新增/修改的主要文件

| 文件 | 说明 |
|---|---|
| `src/ash_toolset/zh_localization.py` | 运行时简体中文本地化包装（显示层，不改 tag / 回调数据） |
| `src/ash_toolset/zh_CN.json` | 界面中文词条 |
| `src/ash_toolset/zh_options.json` | 下拉/选项的中文显示名 |
| `src/ash_toolset/hi_dpi.py` | Per-Monitor V2 DPI 感知与按 DPI 缩放几何尺寸 |
| `src/ash_toolset/mcp_bridge.py` | 内嵌 localhost MCP 服务（`http://127.0.0.1:8765/mcp`） |
| `src/ash_toolset/local_api.py` | 内嵌 localhost JSON API（`http://127.0.0.1:8767/api`） |
| `src/ash_toolset/__main__.py` | 挂接中文本地化、DPI、MCP/本地 API；调整字体与初始窗口尺寸 |
| `launcher.py`, `ash_toolset_zh.spec`, `packaging/` | PyInstaller 打包脚本、高 DPI manifest |

`src/ash_toolset/` 中未列出的上游源码文件、`src/docs/`、`src/data/` 大部分内容来自 ASH Toolset v4.2.3；部分数据文件由程序从上游数据 URL 更新，字体 `NotoSansSC-*.otf`（SIL OFL 1.1）为本修改版新增加，许可证文本为 `src/data/external/font/OFL-NotoSansSC.txt`。

## 构建

在 Windows 上：

```powershell
# 在 ash-toolset-zh 目录内执行；需要 Python 3.11 x64
py -3.11 -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r .\src\requirements.txt mcp pyinstaller
powershell -ExecutionPolicy Bypass -File .\packaging\build.ps1
```

输出：`dist\ash_toolset_zh\ash_toolset_zh.exe`（以及 `_internal`）。

也可以使用 spec：`.\.venv\Scripts\pyinstaller.exe --noconfirm --clean .\ash_toolset_zh.spec`。

## 运行时环境变量

| 变量 | 作用 |
|---|---|
| `ASH_MCP_DISABLE=1` | 关闭内嵌 MCP 服务 |
| `ASH_MCP_PORT` | 更改 MCP 端口（默认 8765） |
| `ASH_HTTP_PORT` | 更改本地 JSON API 端口（默认 8767） |
| `ASH_UI_SCALE` | 覆盖测试用 UI 缩放 |
| `ASH_ZH_TRACE_FILE` | 将未翻译界面字符串写入文件（调试本地化用） |

上游原始 README 保留在 [`src/README.md`](src/README.md)。

## 许可证

本目录整体按 **AGPL-3.0-only** 提供；它基于 AGPL-3.0 的 ASH Toolset。再分发时请遵守 AGPL（保留版权与许可声明、提供对应源码、标注修改）。详见仓库根目录 [`LICENSING.md`](../LICENSING.md)。
