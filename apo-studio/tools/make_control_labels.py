# -*- coding: utf-8 -*-
"""Build friendly Chinese labels for the generic 'all ASH controls' page.

ASH's DearPyGui code puts many captions in separate TextBlocks.  For those
controls we take the nearest literal caption and pass it through the Chinese
dictionary; known heuristics mistakes are overridden explicitly.
"""
import ast
import json
import pathlib
import re

ROOT = pathlib.Path(__file__).resolve().parent.parent
ASH_ROOT = ROOT.parent / "ash-toolset-zh" / "src" / "ash_toolset"
ASH_SRC = ASH_ROOT / "__main__.py"
ZH = json.loads((ASH_ROOT / "zh_CN.json").read_text(encoding="utf-8"))
OUT = ROOT / "control_labels.json"

src = ASH_SRC.read_text(encoding="utf-8")
lines = src.splitlines()
tree = ast.parse(src)

# tag -> (line number, nearest literal caption inside the call)
tag_calls = {}
for node in ast.walk(tree):
    if (isinstance(node, ast.Call) and isinstance(node.func, ast.Attribute)
            and isinstance(node.func.value, ast.Name) and node.func.value.id in ("dpg", "dpge")):
        func = node.func.attr
        for kw in node.keywords:
            if kw.arg in ("tag", "checkbox_tag") and isinstance(kw.value, ast.Constant) and isinstance(kw.value.value, str):
                tag = kw.value.value
                label = None
                for k2 in node.keywords:
                    if k2.arg == "label" and isinstance(k2.value, ast.Constant) and isinstance(k2.value.value, str) and k2.value.value.strip():
                        label = k2.value.value.strip()
                tag_calls.setdefault(tag, (node.lineno, label, func))
        # listbox etc use tag kw as above; buttons normally have label.

def normalize(s):
    if s is None:
        return None
    s = s.strip().strip("：:").strip()
    return s or None

def translated(s):
    if not s:
        return None
    key = s.strip().strip("：:").strip()
    return ZH.get(key) or ZH.get(s.strip())

labels = {}
for tag, (lineno, explicit, func) in tag_calls.items():
    lab = translated(explicit) if explicit else None
    if lab is None:
        # scan backwards for a nearby display text
        for j in range(lineno - 1, max(0, lineno - 22), -1):
            line = lines[j - 1] if j - 1 < len(lines) else ""
            if "add_text(" in line or "label=\"" in line or "collapsing_header" in line:
                m = re.search(r'(?:add_text\(|label=)\s*"((?:[^"\\]|\\.)*)"', line)
                if m and m.group(1).strip():
                    lab = translated(m.group(1).strip()) or m.group(1).strip()
                    break
    labels[tag] = normalize(lab) or tag

# --- explicit corrections / readable names for heuristics failures ---
EXPLICIT = {
    "hpcf_sample": "测量样本 / 来源",
    "acoustic_space": "声学空间",
    "direct_gain_slider": "直达声增益（滑杆）",
    "brir_hrtf_type": "HRTF 类型",
    "brir_hrtf_dataset": "HRTF 数据集",
    "crossover_f_mode": "分频模式",
    "e_apo_prevent_clip": "自动增益 / 防削波",
    "e_apo_upmix_method": "上混方式",
    "preset_list": "预设列表",
    "as_space_name": "声学空间名称",
    "as_space_description": "声学空间描述",
    "wav_sample_rate": "WAV 采样率",
    "wav_bit_depth": "WAV 位深度",
    "ir_folder_list": "IR 文件夹",
    "room_target_listbox": "已生成的房间目标",
    "e_apo_audio_channels": "输出声道配置",
    "e_apo_brir_spat_res": "空间分辨率",
    "as_collection": "声学空间集合",
    "hpcf_active_database": "耳机数据库",
    "hpcf_target_curve": "耳机目标曲线",
    "sofa_exp_convention": "SOFA 导出约定",
    "mapping_16ch_wav": "16 声道导出顺序",
    "as_listener": "声学空间听者",
    "sub_response": "低频扩展响应",
    "target_name": "房间目标名称",
    "rename_selected_preset_text": "新预设名称",
    "plot_type": "图表类型",
    "as_alignment_freq": "对齐频率 (Hz)",
    "as_alignment_method": "对齐方法",
    "as_reflection_spread": "反射扩散",
    "as_room_corner_angle": "房间转角 (°)",
    "as_random_seed": "随机种子",
    "as_speaker_count": "虚拟扬声器数量",
    "as_grid_points": "球形网格密度",
    "as_ir_dist_mode": "IR 分配模式",
    "as_spatial_exp_method": "空间扩展方法",
    "as_pitch_shift_comp": "变调校正",
    "as_pitch_range_high": "最大变调范围（半音）",
    "as_peak_search_offset": "搜索偏移（采样点）",
    "as_time_shift_min": "最小时移限制",
    "as_time_shift_max": "最大时移限制",
    "as_rise_time": "上升时间 (ms)",
    "as_drr_corr_strength": "衰减校正强度",
    "as_rm_cor_factor": "房间修正系数",
    "as_reverb_tail_mode": "混响尾音模式",
    "gen_fir_length": "FIR 长度（采样点）",
    "hpcf_fir_length": "FIR 长度（采样点）",
    "brir_max_length": "最大输出长度（采样点）",
    "brir_df_cal_factor": "校准系数",
    "brir_df_cal_high_f": "校准高频截止频率 (Hz)",
    "brir_df_cal_low_f": "校准低频截止频率 (Hz)",
    "brir_df_cal_mode": "校准方法",
    "hrtf_df_cal_mode": "漫射场校准",
    "hrtf_suppression_fc": "抑制截止频率 (Hz)",
    "hrtf_polarity_rev": "直达声极性",
    "hrtf_direction_misalign_comp": "方向偏差校正",
    "force_hrtf_symmetry": "强制左/右对称",
    "octave_smoothing_n": "倍频程平滑 (1/N)",
    "filter_prev_elev": "预览滤波器仰角",
    "filter_prev_azim": "预览滤波器方位角",
    "filter_prev_channel": "预览滤波器声道",
    "ia_plot_channel": "整合分析声道",
    "ia_plot_elev": "整合分析仰角",
    "ia_plot_azim": "整合分析方位角",
    "ia_plot_type": "整合分析图表类型",
    "custom_az_angle": "自定义方位角 (°)",
    "custom_az_channel": "自定义方位角声道",
    "hpcf_brand_search": "搜索耳机品牌",
    "hpcf_headphone_search": "搜索耳机型号",
    "as_space_name": "声学空间名称",
    "as_space_description": "声学空间描述",
    "low_shelf_freq": "低架频率 (Hz)",
    "low_shelf_gain": "低架增益 (dB)",
    "low_shelf_q": "低架 Q 值",
    "high_shelf_freq": "高架频率 (Hz)",
    "high_shelf_gain": "高架增益 (dB)",
    "high_shelf_q": "高架 Q 值",
    "room_target_name": "房间目标名称",
    "room_target_shelf_gain": "房间目标搁架增益",
    "target_gen_progress": "房间目标生成进度",
    "custom_az_status": "自定义方位角状态",
    "status_message": "状态消息",
    "as_listener_type": "听者类型",
}

POS = {"fl": "前置左", "fr": "前置右", "c": "中置", "sl": "左侧环绕", "sr": "右侧环绕", "rl": "左后环绕", "rr": "右后环绕"}
for prefix in ("e_apo", "fde"):
    for ch, zhpos in POS.items():
        labels[f"{prefix}_elev_angle_{ch}"] = f"{zhpos} · 仰角"
        labels[f"{prefix}_az_angle_{ch}"] = f"{zhpos} · 方位角"
        labels[f"{prefix}_gain_{ch}"] = f"{zhpos} · 增益 (dB)"
        labels[f"{prefix}_mute_{ch}"] = f"{zhpos} · 静音"
labels.update({
    "e_apo_gain_oa": "总增益 (dB)",
    "e_apo_gain_peak_2_0": "2.0 峰值增益 (dB)",
    "e_apo_gain_peak_5_1": "5.1 峰值增益 (dB)",
    "e_apo_gain_peak_7_1": "7.1 峰值增益 (dB)",
    "e_apo_side_delay": "侧环绕延迟（采样点）",
    "e_apo_rear_delay": "后环绕延迟（采样点）",
    "e_apo_mute_c": "中置 · 静音",
})

labels.update(EXPLICIT)

# Don't show controller tags that belong to the file-browser library internals.
labels = {k: v for k, v in labels.items() if not k.startswith("dpge_")}
OUT.write_text(json.dumps(labels, ensure_ascii=False, indent=2), encoding="utf-8")
print("wrote", OUT, "labels:", len(labels))
print("samples:", {k: labels.get(k) for k in ["e_apo_elev_angle_fl", "wav_sample_rate", "room_target_listbox", "ash_toolset"]})
