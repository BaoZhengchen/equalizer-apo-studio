# 许可证说明

## 结论

**本仓库整体按 GNU Affero General Public License v3.0-only（AGPL-3.0-only）发布。** 全文见仓库根目录的 [`LICENSE`](LICENSE)。

这不是随手选一个“最宽松”许可证的结果：本仓库包含一个基于 **ASH Toolset 4.2.3（AGPL-3.0）** 的修改版，必须保留 AGPL 的源码提供与相同许可义务。MIT 无法适用于这些部分。为避免把不同许可证混在一个完整可运行发行物中造成误解，本仓库统一采用 AGPL-3.0-only。

Windows 一键安装包（GitHub Releases 中的 `EqualizerAPOStudio-Setup-*.exe`）还会包含官方 **Equalizer APO 1.4.2 安装程序**（GPL-2.0）及其对应源码压缩包。详见第 2 节。

（这不是法律意见；如果你计划商业再分发，请根据你的使用场景确认义务，必要时咨询专业律师。）

---

## 1. 为什么不是 MIT？

- GitHub 常见许可证里，MIT 是最宽松、最简短的选择，通常适合纯原创代码。
- 但是 `ash-toolset-zh/` 是 **Shanon Pearce 的 ASH Toolset 4.2.3** 的修改版：我们加入了简体中文本地化层、HiDPI 处理、MCP 桥和本地 JSON API，并重新打包。
- ASH Toolset 的许可证是 **AGPL-3.0**（上游仓库在 [ShanonPearce/ASH-Toolset](https://github.com/ShanonPearce/ASH-Toolset)，标签 `v4.2.3`，附带 `LICENSE` 文本）。AGPL 要求：分发修改版时，要以 AGPL 提供完整对应源码并保留声明；通过网络提供修改后的程序时，也有向用户提供源码的义务。
- 因此 **不能把修改过的 ASH 代码或其衍生文本改标成 MIT**。WinUI 前端中的控件标签/中文帮助有相当一部分是从 ASH 的界面文案与翻译字典生成的，且前端与改过的 ASH 引擎作为一套程序协同发布，所以本仓库采取保守做法：整体按 AGPL-3.0-only 发布。
- 如果确实需要 MIT/BSD 这类宽松许可，只能拆分：另建只含原创前端、不包含 ASH 衍生文本/代码/二进制的仓库，并把 ASH 作为用户自行安装的独立程序。这是一个后续可做的独立项目，不是本仓库当前的状态。

## 2. Equalizer APO（GPL-2.0）与一键安装器

- Equalizer APO 1.4.2 的许可证是 **GPL-2.0**（上游源码镜像：[mirror/equalizerapo](https://github.com/mirror/equalizerapo)，官方项目：[sourceforge.net/projects/equalizerapo](https://sourceforge.net/projects/equalizerapo/)）。
- 本仓库 **没有复制、链接或修改 Equalizer APO 的源代码**。APO Studio 前端只是：
  1. 读取/写入 Equalizer APO 的纯文本配置文件；
  2. 使用其公开的配置语法（`Preamp:`、`Filter:`、`Include:` 等）；
  3. 在文字、截图和说明中指明兼容性与名称。
- **Windows 一键安装包**会包含官方未修改的 `EqualizerAPO-x64-1.4.2.exe` 安装程序。当系统未检测到 Equalizer APO 时，安装器会调用它；已经安装 EAPO 的机器不会重装。对该安装包的再分发需要同时遵守 EAPO 的 **GPL-2.0**。
- EAPO 的官方安装程序、官方 1.4.2 源码压缩包、GPL-2.0 文本与来源说明一并保存在 `installer/vendor/equalizer-apo/`（也会复制到安装后的 `licenses/equalizer-apo/`）。官方安装程序未作修改；源码包 MD5 与 SourceForge 发布记录一致（见该目录的 `README.md`）。
- EAPO 与 ASH 是分别安装、分别运行的独立组件，不把两者的代码链接成单一程序。EAPO 部分遵守 GPL-2.0，ASH 修改版遵守 AGPL-3.0；本仓库的原创前端、打包脚本和文档在整体上按 AGPL-3.0-only 发布。
- 如果你只使用本仓库源码自行构建（不运行一键安装器），仍需自行从 EAPO 官方获取并安装 Equalizer APO；本仓库不代替 GPL-2.0 合规。

## 3. 字体与其它依赖

- **Noto Sans SC**：SIL Open Font License 1.1。原样包含于 `ash-toolset-zh/src/data/external/font/`，许可证全文在 `OFL-NotoSansSC.txt`。OFL 允许随软件再分发，要求保留许可证/版权声明，且不得单独出售字体。
- **Roboto** 字体（ASH 上游自带）：Apache-2.0；见上游仓库。
- Windows App SDK / .NET / NuGet 依赖、Python 依赖：源码中通过 NuGet / requirements 引用；一键安装包出于开箱即用的目的包含自包含的 Windows App Runtime / .NET 运行时文件。它们各自遵循其自身许可证，详见 [`THIRD_PARTY_NOTICES.md`](THIRD_PARTY_NOTICES.md)。

## 4. 再分发时你需要做什么（AGPL）

如果你复制、修改或部署本仓库：

- 保留 [`LICENSE`](LICENSE)、[`NOTICE.md`](NOTICE.md) 与 `ash-toolset-zh/src/LICENSE` 中的版权与许可声明；
- 明确标注你对代码的修改（尤其是 ASH 部分），不能移除“修改过”的说明；
- 若分发编译后的程序，向接收者提供相应的完整源码（本仓库就是对应源码；请给出可访问的仓库地址/源码副本）；
- 如你通过计算机网络向用户提供修改版程序，按 AGPL 第 13 条向这些用户提供相应源码；
- 不得使用上游作者、Equalizer APO、Microsoft 等名义为你的修改版背书；
- 若再分发一键安装包（其内含官方 Equalizer APO 安装程序与源码包），还须保留 EAPO 的 GPL-2.0 文本、源码与声明；本项目已将这些文件放入安装目录的 `licenses/equalizer-apo/`，请不要移除。

## 5. 商标与名称

“Equalizer APO”“ASH Toolset”“Windows”“Microsoft”等名称仅用于描述、兼容性说明和署名；本项目与这些项目的作者/公司没有从属、合作或背书关系。本仓库不包含 Equalizer APO 的官方图标或 Microsoft 的商标资产；应用图标（V2 Quad Faders）为本项目自行设计。
