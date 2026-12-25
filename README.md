<img src="apo-studio/Assets/AppIcon.png" width="112" align="right" alt="Equalizer APO Studio icon — V2 Quad Faders">

# Equalizer APO Studio

**面向 Windows 11 的原生 WinUI 3 音频控制中心**：把 Equalizer APO 的参数均衡器编辑，以及 ASH Toolset 的耳机校正与双耳空间模拟，放进同一个窗口。

[![许可证: AGPL-3.0-only](https://img.shields.io/badge/license-AGPL--3.0--only-2b6cb0)](LICENSE)
[![平台: Windows 11 x64](https://img.shields.io/badge/platform-Windows%2011%20x64-2b6cb0)](#环境要求)
[![UI: WinUI 3 · .NET 10](https://img.shields.io/badge/UI-WinUI%203%20%C2%B7%20.NET%2010-2b6cb0)](#构建)

当前版本：**0.2.0**（源码快照）。应用图标为 **V2 · Quad Faders** 扁平深色方案。

![Equalizer APO Studio 概览](docs/screenshots/01-overview.png)

---

## 它是什么

Equalizer APO Studio 是一个独立的开源桌面应用，不重写音频 DSP。实际的声音处理仍由两个成熟组件完成：

- **Equalizer APO 1.4.2** — Windows 系统级 APO 音频处理引擎（**GPL-2.0**；一键安装包携带其官方安装程序，源码树不包含）。
- **ASH Toolset 4.2.3** — 耳机校正、双耳房间模拟、空间音频处理引擎；本仓库包含它的简体中文修改版源码（**AGPL-3.0**）。

Equalizer APO Studio 负责界面、状态展示、配置读写和流程编排：编辑参数均衡器、直接拖动频响曲线、调用 ASH 的全部设置、以备份方式写回 `config.txt`，并提供一个供 Agent 使用的本地 MCP 入口。

> 本项目与 Equalizer APO、ASH Toolset 的原作者无从属关系，也未获得其背书。名称仅用于说明兼容性与来源。

---

## 下载与一键安装（推荐）

到 [GitHub Releases](https://github.com/BaoZhengchen/equalizer-apo-studio/releases) 下载单个
`EqualizerAPOStudio-Setup-0.2.0.exe`，双击并按向导完成安装（Windows 会请求管理员权限）。

一个 Setup.exe 会部署全部组件：

- **Equalizer APO Studio**：自包含的 WinUI 3 前端（内含 .NET 10 与 Windows App SDK 运行库，目标机器不需要另装 .NET SDK）。
- **ASH Toolset 简体中文引擎**：放在 `C:\Program Files\APO Studio\engine\ash_toolset_zh\`，由前端自动隐藏启动和关闭。
- **官方 Equalizer APO 1.4.2 安装程序**：如果系统里还没有 Equalizer APO，会调用随包携带的官方安装程序（静默）；随后按 EAPO 自己的 Device Selector 选择要启用 APO 的播放设备。已安装 EAPO 的电脑不会重装。
- **许可证、归属声明与 EAPO 对应源码包**：安装到 `licenses\`；`.NET`、Windows App SDK、WebView2 与 Noto 字体的许可证文本也在那里。
- **桌面捷径**（“Equalizer APO Studio”，默认勾选）、开始菜单入口、卸载信息（设置 → 应用）。

安装器没有商业代码签名证书，Windows SmartScreen 可能显示“未知发布者”；请从本项目 Releases 下载，并在 Release 说明中核对 SHA-256。若首次安装 EAPO 后系统要求重启音频服务，按 EAPO 的提示完成即可。

---

## 功能

### 1. 均衡器：可拖动频响曲线的参数 EQ 编辑器

- 对数频率轴 20 Hz–20 kHz、−24…+24 dB 纵轴；曲线由双二阶滤波器系数实时计算。
- **在曲线空白处点击**添加峰值频段；**拖动圆点**调整频率与增益；可拖动的节点与频段表双向同步。
- 支持 10 种 Equalizer APO 参数滤波器类型：`PK`、`LS`、`HS`、`LP`、`HP`、`LPQ`、`HPQ`、`NO`、`BP`、`AP`。
  - `LP/HP` 为固定 Butterworth Q≈0.707；需要调 Q 时使用 `LPQ/HPQ`。
  - 只有 `PK/LS/HS` 拥有 Gain；Q、Gain 控件按类型自动启用/禁用。
- 前级 Preamp 滑杆（±24 dB），频段启用/停用、移除、添加、清空、逐项文本编辑。
- 读取 `config\Filters` 中已有的参数均衡预设（当前测试环境为 10 个参数 EQ；纯 GraphicEQ 会被跳过并说明）。
- **安全写回**：只有点击“应用并启用”才会写入 `config\APO-Studio\eq.txt`，并向 `config.txt` 追加 `Include: APO-Studio\eq.txt`；写入前自动备份 `config.txt`。提供“停用本页 EQ”，只移除自己的 Include。
- 响应预览使用 48 kHz RBJ 模型；实际声音由 Equalizer APO 按其设备和配置处理。

| 均衡器：载入预设后的频响曲线 | 均衡器：频段编辑 |
|---|---|
| ![均衡器频率响应](docs/screenshots/03-equalizer-response.png) | ![均衡器频段编辑](docs/screenshots/04-equalizer-bands.png) |

### 2. 全部 ASH 设置：185 个控件的双列设置页

- 实时从 ASH 读取全部可操作控件（215 个），隐藏与主页面重复的 19 个入口、4 个纯图标重复按钮与 7 个内部文件浏览器项，最终呈现 **185 个控件**：
  - 41 个按钮、28 个开关、63 个选项控件、53 个数值/文本控件。
- 按语义分为 **12 个功能组**：耳机校正、空间导入（合成与对齐 / 预览与处理）、声道的角度 / 电平延迟静音、HRTF 校准、房间目标与低频扩展、预设管理、导出（耳机校正滤波器 / 双耳 BRIR 与 WAV / 方向与声道增益）、维护与系统文件夹。
- 默认折叠；组标题带矢量图标、说明与数量。展开为双列紧凑卡片。
- 支持按名称 / 原始 tag / 说明搜索，按控件类型筛选；筛选时自动展开命中组。
- 危险或耗时动作会先弹出 WinUI 确认对话框，并显示该操作的说明。
- 每个标签、输入框、下拉框、开关和按钮都带原生 ToolTip；鼠标移开自动消失。

![全部 ASH 设置](docs/screenshots/07-all-ash-settings.png)
![全部 ASH 设置展开与术语提示](docs/screenshots/09-tooltip-all-ash.png)

### 3. 空间音频与耳机校正

- 耳机数据库、品牌、型号、测量样本、声学空间、输入声道布局、空间分辨率、直达声增益、自动增益/防削波、HRTF 类型/数据集/听者、房间目标、耳机单元与耳廓补偿、等响度补偿。
- 调用“应用耳机校正”“应用双耳模拟”，显示已应用状态和处理中状态。
- 为所有字段标题、下拉框、开关、滑杆和按钮提供中文悬停说明（例如“房间目标”“分频模式”“方向偏差校正”等）。

### 4. 原生 Windows 观感

- WinUI 3 / Windows App SDK 1.8、.NET 10、Mica 深色背景。
- **Segoe Fluent Icons** 矢量图标；不使用 Emoji、渐变 Banner 或装饰性发光。
- 150% DPI 下按物理像素布局（1890×1320），文字清晰。
- 选择的新图标：**V2 Quad Faders** —— 午夜蓝底、四根细推子、冰蓝强调色，纯色无渐变。

### 5. Agent / 自动化接口

ASH 引擎内嵌两个仅本机回环的接口：

- **MCP（Streamable HTTP）**：`http://127.0.0.1:8765/mcp`，共 9 个工具：`ash_get_state`、`ash_list_controls`、`ash_get_control_options`、`ash_set_control`、`ash_click_button`、`ash_apply_headphone_correction`、`ash_apply_binaural_simulation`、`ash_save_settings`、`ash_get_log_tail`。
- **本地 JSON API**：`http://127.0.0.1:8767/api`（`ping` / `state` / `controls` / `options` / `set` / `click` / `apply/...` / `save` / `log`）。

---

## 截图

| 概览 | 空间音频 |
|---|---|
| ![概览](docs/screenshots/01-overview.png) | ![空间音频](docs/screenshots/02-spatial-audio.png) |

| 全部 ASH 设置（折叠） | 全部 ASH 设置（展开） |
|---|---|
| ![全部 ASH 设置](docs/screenshots/07-all-ash-settings.png) | ![全部 ASH 设置展开](docs/screenshots/08-all-ash-settings-expanded.png) |

| 插件与配置 | 关于与设计 |
|---|---|
| ![插件与配置](docs/screenshots/06-plugins-config.png) | ![关于与设计](docs/screenshots/11-about.png) |

更多截图见 [`docs/screenshots/`](docs/screenshots/)。

---

## 仓库结构

```text
apo-studio/                 WinUI 3 前端（C# / XAML）
  Assets/                   选定图标 AppIcon.png / AppIcon.ico / 1024px 主图
  MainWindow.xaml(.cs)      全部页面与交互逻辑
  AshModels.cs              本地 API 模型 / HTTP 客户端
  EqEngine.cs               EAPO 参数 EQ 语法、写入与双二阶响应计算
  control_help.json         243 条中文悬停帮助
  ash_groups.json           185 个控件的 12 组语义分组
  tools/                    标签 / 帮助 / 分组生成脚本
ash-toolset-zh/            ASH Toolset 4.2.3 的简体中文修改版（AGPL-3.0）
  src/ash_toolset/          上游源码 + 中文本地化 / DPI / MCP / 本地 API 修改
  src/data/                 程序所需数据资源（含 Noto Sans SC 字体与 OFL 文本）
  src/docs/                 上游用户指南
  launcher.py, ash_toolset_zh.spec, packaging/   PyInstaller 构建文件
installer/                 一键安装器（Inno Setup）
  EqualizerAPOStudio.iss     单文件 Setup.exe 的脚本
  build-installer.ps1        构建脚本（发布前端、拷贝引擎、编译 Setup）
  vendor/equalizer-apo/      官方 EAPO 1.4.2 安装程序 + 官方源码包（GPL-2.0）
docs/screenshots/          应用截图
LICENSE                    GNU AGPL v3.0 全文
LICENSING.md               许可证说明（为什么整个仓库是 AGPL）
NOTICE.md                  上游归属与修改声明
THIRD_PARTY_NOTICES.md     第三方组件与许可证清单
```

---

## 构建

### 环境要求

- Windows 11 x64；已在 150% DPI（3840×2160）环境测试。
- [.NET SDK 10](https://dotnet.microsoft.com/download)。
- **Windows App Runtime 1.8**（开发时运行 `dotnet build` 输出所需；构建时由 NuGet 还原 `Microsoft.WindowsAppSDK 1.8.260317003`）。**使用 Release 安装包或做自包含 publish 时，用户机器不需要预装。**
- 已安装 **Equalizer APO 1.4.2**（默认目录 `C:\Program Files\EqualizerAPO`）。它不在源码树内；一键安装包会自动处理首次安装，或从 [Equalizer APO 项目](https://sourceforge.net/projects/equalizerapo/) 获取。
- 仅重新构建 ASH 引擎时才需要：Python 3.11（x64）。本仓库包含 `ash-toolset-zh/src/requirements.txt` 列出的 Python 依赖。

### 构建 WinUI 前端

```powershell
dotnet build .\apo-studio\ApoStudio.csproj -c Release -p:Platform=x64
```

输出位于 `apo-studio\bin\x64\Release\net10.0-windows10.0.26100.0\win-x64\`。

### （可选）重新构建 ASH 简体中文引擎

`ash-toolset-zh/` 是修改过的 ASH Toolset 4.2.3。安装依赖后可用 PyInstaller 生成。

```powershell
cd .\ash-toolset-zh
py -3.11 -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r .\src\requirements.txt mcp pyinstaller
powershell -ExecutionPolicy Bypass -File .\packaging\build.ps1
```

产物位于 `ash-toolset-zh\dist\ash_toolset_zh\`。发行用的运行目录需包含 `ash_toolset_zh.exe` 及其 `_internal`。

### 构建一键安装器

`installer\build-installer.ps1` 会执行自包含发布（含 .NET 10 / Windows App SDK 1.8 运行库）、拷贝 ASH 引擎与许可证、收集运行时许可证文本，并调用 [Inno Setup 7](https://jrsoftware.org/isinfo.php) 的 `ISCC.exe` 生成单文件 Setup.exe。需要本机已安装 Inno Setup 7。

```powershell
powershell -ExecutionPolicy Bypass -File .\installer\build-installer.ps1
```

输出：`installer\output\EqualizerAPOStudio-Setup-0.2.0.exe`。  
官方 EAPO 1.4.2 的安装程序与源码包（来自 SourceForge，SHA-256/MD5 记录在 `installer/vendor/equalizer-apo/README.md`）已随仓库保存，构建无需联网下载。

### 运行

前端默认在自身目录下查找 `engine\ash_toolset_zh\ash_toolset_zh.exe`，找不到时回退到 `C:\Program Files\ASH Toolset ZH\ash_toolset_zh.exe`。

把引擎放到一起：

```powershell
$out = '.\apo-studio\bin\x64\Release\net10.0-windows10.0.26100.0\win-x64'
New-Item -ItemType Directory -Force "$out\engine" | Out-Null
Copy-Item .\ash-toolset-zh\dist\ash_toolset_zh "$out\engine\ash_toolset_zh" -Recurse -Force
& "$out\ApoStudio.exe"
```

应用启动 ASH 后会把它的窗口隐藏；关闭 APO Studio 时会关闭由它启动的 ASH 进程。若 Equalizer APO 位于受保护的 `Program Files` 且当前用户无权写入其 `config` 目录，请在“应用并启用”前以管理员身份启动应用。

---

## 测试与边界

- 构建：Release x64，0 warning / 0 error。
- 交互实测（UIA + 真实鼠标事件）：点击曲线添加频段、拖动节点改频率/增益、切换滤波器类型、载入 10 段预设、写入并停用 EQ、备份 config、185 个控件搜索/筛选/修改同步、Tooltip 出现和消失。
- Equalizer APO 配置往返测试后已恢复原始 `config.txt`；验证时留下的 `APO-Studio` 临时目录已清理。
- 安装器：从最终 `Setup.exe` 做真实安装，验证文件/快捷方式/卸载项与启动；详情与哈希见 Release 说明。

**未实现 / 限制**

- 未实现 EAPO `GraphicEQ:` 曲线编辑；这些预设会被跳过。
- 未在 APO Studio 内重新实现 EAPO VST 参数编辑、Convolver 图形化配置、安装器或设备选择器；首次一键安装会调用 EAPO 官方安装器与 Device Selector，每设备配置仍需在 EAPO 的 Configurator 中完成。
- “插件与配置”页为只读展示。
- 频率响应预览是 48 kHz RBJ 双二阶模型，在极高频或默认架式斜率上可能与实际 EAPO 存在细微差异。
- 部分 ASH 流程仍会弹出 ASH 自己的进度条/对话框；“全部 ASH 设置”不会复制这些弹窗。
- 本项目是社区/个人开源工具，不是 Equalizer APO 的官方替代品。

---

## 许可证与合规（请先读）

**整个仓库以 GNU AGPL v3.0-only 发布**，详见 [`LICENSE`](LICENSE)。

- **为什么不是 MIT？** 本仓库包含基于 **ASH Toolset 4.2.3（AGPL-3.0）** 修改的简体中文引擎。AGPL 要求衍生作品同样以 AGPL 提供源码；MIT 不能用于这些文件。为了让仓库完整可运行并避免混用许可证，整个组合仓库按 AGPL-3.0-only 发布。  
- **Equalizer APO**：前端没有复制或修改 EAPO 源码，只读写其文本配置；**源码树**不含 EAPO 二进制。**一键安装包**包含未经修改的官方 Equalizer APO 1.4.2 安装程序及其官方源码压缩包、GPL-2.0 文本，安装时仅在系统缺少 EAPO 时调用官方安装器。再分发该 Setup.exe 需要遵守 GPL-2.0；文件位于 `installer/vendor/equalizer-apo/` 并复制到安装目录的 `licenses/equalizer-apo/`。  
- **字体**：Noto Sans SC 以 SIL Open Font License 1.1 提供，许可证文本在 [`ash-toolset-zh/src/data/external/font/OFL-NotoSansSC.txt`](ash-toolset-zh/src/data/external/font/OFL-NotoSansSC.txt)。
- **归属与修改声明**：[`NOTICE.md`](NOTICE.md)；完整的第三方依赖和许可证说明：[`THIRD_PARTY_NOTICES.md`](THIRD_PARTY_NOTICES.md)、[`LICENSING.md`](LICENSING.md)。

如果你仅想复用自己的原创 WinUI 前端代码，并希望采用 MIT 之类的宽松许可，需要把与 ASH 强相关的内容（生成的帮助文本、API 适配、ASH 源码等）拆成独立仓库/依赖后再发布；请不要直接从包含 ASH 修改版的仓库中提取代码并声称只有 MIT 义务。

*以上为工程层面的合规整理，不构成法律意见。*

---

## 致谢

- **Shanon Pearce** — [ASH Toolset](https://github.com/ShanonPearce/ASH-Toolset)（AGPL-3.0）。本仓库的 `ash-toolset-zh/` 是基于其 v4.2.3 的修改版，主要修改见 `NOTICE.md`。
- **Equalizer APO** 的作者与贡献者（GPL-2.0）— 系统级 APO 与配置格式。
- **Google / Adobe** — Noto Sans SC 字体（SIL OFL 1.1）。
- 微软 Windows App SDK / WinUI 3 与 .NET 团队。
- 以及 DearPyGui、NumPy、SciPy 等开源依赖的作者（详见 `THIRD_PARTY_NOTICES.md` 与各自的 `requirements.txt`）。
