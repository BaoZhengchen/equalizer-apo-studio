# -*- coding: utf-8 -*-
"""Build Chinese hover-help texts for ASH controls.

The upstream ASH source carries English hover text for most controls.  The
project's zh_CN.json already contains the Chinese wording shown in the ASH
UI, so we can reuse those sentences for the WinUI tooltips.  Curated entries
(hand written for the primary pages and technical terms) always win.
"""
import json
import pathlib
import re

ROOT = pathlib.Path(__file__).resolve().parent.parent
ASH_ROOT = ROOT.parent / "ash-toolset-zh" / "src" / "ash_toolset"
SRC = (ASH_ROOT / "__main__.py").read_text(encoding="utf-8")
ZH = json.loads((ASH_ROOT / "zh_CN.json").read_text(encoding="utf-8"))
CURATED = json.loads((ROOT / "tools" / "control_help_curated.json").read_text(encoding="utf-8"))
CATALOG = json.loads((ROOT / "ash_groups.json").read_text(encoding="utf-8"))
OUT = ROOT / "control_help.json"


def extract_source_tooltips():
    """Collect dpg.add_text literals inside dpg.tooltip("tag", ...) blocks."""
    lines = SRC.splitlines()
    tips = {}
    i = 0
    while i < len(lines):
        m = re.match(r'^(\s*)with dpg\.tooltip\(\s*"([^"]+)"', lines[i])
        if not m:
            i += 1
            continue
        indent = len(m.group(1))
        tag = m.group(2)
        i += 1
        texts = []
        while i < len(lines):
            line = lines[i]
            if line.strip() and len(line) - len(line.lstrip()) <= indent:
                break
            for lit in re.finditer(r'dpg\.add_text\(("(?:[^"\\]|\\.)*")', line):
                try:
                    value = json.loads(lit.group(1)).strip()
                    if value:
                        texts.append(value)
                except Exception:
                    pass
            i += 1
        if texts:
            tips.setdefault(tag, []).extend(texts)
    return tips


CH = {
    "fl": "前置左声道", "fr": "前置右声道", "c": "中置声道",
    "sl": "左侧环绕声道", "sr": "右侧环绕声道",
    "rl": "左后环绕声道", "rr": "右后环绕声道", "oa": "整体输出",
}


def generated_help():
    """Explanations for repeated per-channel rows and simple folder helpers."""
    out = {}
    for t in ("fl", "fr", "c", "sl", "sr", "rl", "rr"):
        out[f"e_apo_az_angle_{t}"] = (
            f"双耳混音中{CH[t]}的方位角（度）。0° 为正前方，负值向左、正值向右；它决定该声道在水平面上的声像位置。")
        out[f"e_apo_elev_angle_{t}"] = (
            f"双耳混音中{CH[t]}的仰角（度）。0° 与耳部同高，数值越大越靠上，负值则从下方到达；它与方位角共同决定声源方向。")
        out[f"e_apo_gain_{t}"] = (
            f"写入 Equalizer APO 的{CH[t]}增益（dB）。正值提高、负值降低该声道的电平；整体增益可在“整体输出”项设置。")
        out[f"e_apo_mute_{t}"] = (
            f"勾选后静音{CH[t]}。静音只影响输出，不会改变已保存的该声道增益值。")
        out[f"fde_az_angle_{t}"] = (
            f"导出双耳 BRIR 时{CH[t]}所用的水平方位角（度）。")
        out[f"fde_elev_angle_{t}"] = (
            f"导出双耳 BRIR 时{CH[t]}所用的垂直仰角（度）。")
        out[f"fde_gain_{t}"] = (
            f"导出双耳 BRIR 时{CH[t]}的增益（dB）。用于单独调整各声道在该方向表中的输出电平。")

    out.update({
        "hpcf_brand_search": "筛选下方耳机品牌列表。只影响显示，不会改变当前品牌选择。",
        "hpcf_headphone_search": "筛选下方耳机型号列表。输入品牌、型号或关键字即可缩小范围。",
        "as_collection": "选择声学空间导入所用的测量集合（Collection）。ASH 会从该集合及所选听者获取原始测量。",
        "custom_az_channel": "选择自定义方位角试听使用的声道。",
        "custom_az_angle": "自定义试听的方位角（度）：临时把所选声道放到这个方向，用于快速确认空间定位。",
        "filter_prev_channel": "滤波器预览使用的声道。",
        "filter_prev_azim": "滤波器预览的方位角（水平方向）。",
        "filter_prev_elev": "滤波器预览的仰角（垂直方向）。",
        "sort_by_as": "设置声学空间表格的排序方式。",
        "as_add_favourite": "把当前选中的声学空间加入收藏，方便以后快速定位。",
        "as_remove_favourite": "从收藏中移除当前声学空间；不会删除原始测量或已处理的数据。",
        "cancel_processing_button": "请求停止正在运行的声学空间合成/导入处理；已经生成的部分文件可能保留。",
        "open_user_sofa_folder": "打开用于存放自定义 SOFA / HRTF 文件的文件夹，便于加入个人测量数据。",
        "hrtf_add_favourite": "把当前 HRTF 听者加入收藏，方便在大型数据集中快速选择。",
        "hrtf_remove_favourite": "从收藏中移除当前 HRTF 听者；不会删除原始数据集。",
        "sub_response": "选择用于低频扩展的响应（脉冲响应数据集）。它与分频模式配合，决定分频点以下由哪组低频测量补足。",
        "room_target_listbox": "已生成或导入的房间目标列表。选中后可用于双耳模拟；删除所选目标等操作会作用于这里的选择。",
        "ia_plot_type": "设置整合双耳响应图（Integrated Binaural Response）要显示的曲线/数据类型。",
        "ia_plot_channel": "选择整合双耳响应图对应的声道。",
        "ia_plot_azim": "选择整合双耳响应图对应的方位角（水平方向）。",
        "ia_plot_elev": "选择整合双耳响应图对应的仰角（垂直方向）。",
        "rename_selected_preset_text": "输入所选预设的新名称，然后点击“重命名预设”提交。",
        "check_updates_start_toggle": "开启后，ASH 每次启动时会自动检查是否有新版本。",
        "reset_settings_tag": "将 ASH 的全部设置恢复为默认值。先保存自定义预设；点击后还会再次确认。",
        "open_log_folder_button": "打开 ASH 的日志所在位置，便于排查运行问题。",
        "open_eapo_wav_folder_button": "打开供 Equalizer APO 使用的 WAV 输出文件夹（ASH 生成的校正/卷积 WAV 文件所在位置）。",
        "open_output_folder_button": "打开 ASH 的导出输出文件夹；生成的滤波器、BRIR 等文件会保存在这里。",
    })
    return out


def main():
    source_tips = extract_source_tooltips()
    merged = {}
    translated_count = 0
    for tag, texts in source_tips.items():
        zh_lines = []
        for text in texts:
            if text in ZH:
                line = str(ZH[text]).strip()
                if line and line not in zh_lines:
                    zh_lines.append(line)
                    translated_count += 1
            # Untranslated sentences are skipped; curated/generated text covers them.
        if zh_lines:
            merged[tag] = "\n".join(zh_lines)

    merged.update({k: v for k, v in generated_help().items() if v})
    merged.update({k: str(v).strip() for k, v in CURATED.items() if str(v).strip()})

    required = [tag for g in CATALOG["groups"] for tag in g["items"]]
    # Main page controls are not in the catalog but still need tooltip text.
    required += ["hpcf_active_database", "hpcf_brand", "hpcf_headphone", "hpcf_sample",
                 "acoustic_space", "e_apo_audio_channels", "e_apo_brir_spat_res",
                 "e_apo_prevent_clip", "brir_hrtf_type", "brir_hrtf_dataset", "brir_hrtf",
                 "room_target", "brir_hp_comp", "brir_elf", "e_apo_hpcf_conv",
                 "e_apo_auto_apply_hpcf_sel", "e_apo_brir_conv", "direct_gain",
                 "e_apo_hpcf_tag", "e_apo_brir_tag"]
    missing = [t for t in required if t not in merged or not merged[t].strip()]
    if missing:
        print("MISSING", len(missing), missing)
    OUT.write_text(json.dumps(merged, ensure_ascii=False, indent=2), encoding="utf-8")
    print("wrote", OUT, "entries", len(merged), "auto translated sentences", translated_count,
          "missing", len(missing))


if __name__ == "__main__":
    main()
