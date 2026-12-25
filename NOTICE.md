# NOTICE · 归属与修改声明

Equalizer APO Studio — Copyright (c) 2026 Bao Zhengchen and contributors.  
整体以 **GNU AGPL v3.0-only** 发布（见 [`LICENSE`](LICENSE) 与 [`LICENSING.md`](LICENSING.md)）。

## 1. 修改过的 ASH Toolset 4.2.3（AGPL-3.0）

本仓库的 `ash-toolset-zh/` 目录是下列上游作品的修改版：

- **Work:** ASH Toolset 4.2.3 — “Audio Spatialisation for Headphones Toolset”
- **Original author:** Shanon Pearce
- **Upstream:** https://github.com/ShanonPearce/ASH-Toolset （标签 `v4.2.3`，文件头显示的 upstream commit 为 `6c93d4df95`）
- **Upstream license:** GNU Affero General Public License v3.0（原许可证文本保留在 `ash-toolset-zh/src/LICENSE`，根目录 `LICENSE` 为同一许可证）
- **Modification date:** 2026-12-25
- **Modifier:** Bao Zhengchen（GitHub: [@BaoZhengchen](https://github.com/BaoZhengchen)）

### 做了哪些修改

1. **简体中文本地化层**：新增 `src/ash_toolset/zh_localization.py`、`zh_CN.json`、`zh_options.json`，通过运行时包装 DearPyGui 调用对界面文案与选项标签做中文显示；新增中文字体 Noto Sans SC（Regular / Bold，附带 `OFL-NotoSansSC.txt`）。
2. **高 DPI 支持**：新增 `src/ash_toolset/hi_dpi.py`，并在 Windows manifest 中启用 Per-Monitor V2；`__main__.py` 调整字体加载、尺寸与窗口初始大小。
3. **Agent 控制接口**：新增 `src/ash_toolset/mcp_bridge.py`（本机回环 MCP，端口 8765）与 `src/ash_toolset/local_api.py`（本机回环 JSON API，端口 8767），并在 `__main__.py` 的启动/退出流程挂接。
4. **打包**：新增 `launcher.py`、`ash_toolset_zh.spec`、`packaging/build.ps1` 及高 DPI 的 `packaging/app.manifest`；产物名 `ash_toolset_zh`。
5. 本目录中的数据文件来自 ASH Toolset 上游分发及程序运行时从上游 URL 更新的数据；未改变测量数据的来源与含义。`src/docs/user_guide/user_guide_v4.txt` 等文档沿用上游内容。

这些修改同样以 **AGPL-3.0-only** 许可提供。上游原作者并未参与、审阅或背书本修改版；本仓库不是 ASH Toolset 的官方仓库。如果你发现问题，请向本仓库的 issue 反馈，而不要打扰上游作者。

对应完整源码就是本仓库的 `ash-toolset-zh/` 目录；新的中文翻译、接口与打包代码也全部在该目录中提供。

## 2. 第三方组件：Equalizer APO 1.4.2（GPL-2.0）

- Equalizer APO 由独立作者维护，主页：https://sourceforge.net/projects/equalizerapo/ ；源码镜像：https://github.com/mirror/equalizerapo 。
- Equalizer APO 1.4.2 采用 **GNU GPL v2.0**。
- 本仓库的源码树没有复制或修改 Equalizer APO 的源代码；APO Studio 前端只读取/写入其文本配置，并调用系统里安装的 EAPO。
- GitHub Releases 提供的一键安装包会包含 **官方、未修改的** `EqualizerAPO-x64-1.4.2.exe` 与官方 `EqualizerAPO-src-1.4.2.zip`。安装包仅在系统未检测到 Equalizer APO 时调用该官方安装程序。对应 GPL-2.0 文本、来源与校验值见 `installer/vendor/equalizer-apo/`，并复制到安装目录的 `licenses/equalizer-apo/`。详见 [`LICENSING.md`](LICENSING.md)。
- “Equalizer APO” 名称与配置格式仅用于说明兼容性。

## 3. 界面截图与图标

- `docs/screenshots/` 为本项目运行时的截图；其中显示的系统路径/名称是程序运行所需，不含个人账户信息。
- 应用图标为 **V2 · Quad Faders**（午夜蓝底、四条推子），由本项目自行设计并生成：`apo-studio/Assets/AppIcon.png`、`AppIcon.ico`、`AppIcon-1024.png`。

## 4. 前端代码

- `apo-studio/` 中原创的 WinUI 3 前端代码、图标、界面文案与文档由 Bao Zhengchen 创建（2026）。
- 由于本仓库整体包含并配合 AGPL 的 ASH 修改版，仓库整体按 AGPL-3.0-only 发布。见 [`LICENSING.md`](LICENSING.md) 第 1 节关于为何没有采用 MIT 的说明。

## 5. 无担保

本软件按“现状”提供，不附带任何明示或暗示担保，包括适销性、特定用途适用性或不侵权担保。完整条款见 AGPL-3.0 第 15–17 条。
