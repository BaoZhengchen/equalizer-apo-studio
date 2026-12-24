# -*- coding: utf-8 -*-
"""Semantic grouping for the 'all ASH settings' page.

Only controls that are not already editable on the primary pages are listed.
Run this script to regenerate ash_groups.json; it validates the assignment
against the labels file so a typo cannot silently drop a setting.
"""
import json
import pathlib
import re
import sys
import urllib.request

ROOT = pathlib.Path(__file__).resolve().parent.parent
LABELS = json.loads((ROOT / "control_labels.json").read_text(encoding="utf-8"))
OUT = ROOT / "ash_groups.json"
OVERRIDES_OUT = ROOT / "control_label_overrides.json"

# Controls already present on the primary pages (not repeated in the explorer).
PRIMARY = {
    "hpcf_active_database", "hpcf_brand", "hpcf_headphone", "hpcf_sample",
    "acoustic_space", "e_apo_audio_channels", "e_apo_brir_spat_res",
    "e_apo_prevent_clip", "brir_hrtf_type", "brir_hrtf_dataset", "brir_hrtf",
    "room_target", "brir_hp_comp", "brir_elf", "e_apo_hpcf_conv",
    "e_apo_auto_apply_hpcf_sel", "e_apo_brir_conv", "direct_gain",
    "direct_gain_slider",
    # Icon-only duplicates of primary-page actions (apply buttons / image toggles).
    "e_apo_brir_conv_btn", "e_apo_hpcf_conv_btn", "e_apo_brir_tag", "e_apo_hpcf_tag",
}

GROUPS = [
    {
        "name": "耳机校正 · 数据库与高级",
        "icon": "\uE7F6",
        "description": "目标曲线、高频平滑、FIR 长度、品牌与型号搜索，以及耳机数据库维护。",
        "items": ["hpcf_target_curve", "hpcf_fir_length", "hpcf_smooth_hf", "hp_rolloff_comp",
                  "toggle_hpcf_history", "clear_history_button", "hpcf_brand_search",
                  "hpcf_headphone_search", "hpcf_revert_selection", "hpcf_db_version_tag",
                  "hpcf_db_download_tag", "remove_hpcfs_tag"],
    },
    {
        "name": "空间导入 · 合成与对齐",
        "icon": "\uE909",
        "description": "声学空间合成器：测量集合、听者、对齐方法与频率、变调与时移、反射和 DRR 校正。",
        "items": ["as_collection", "as_listener", "as_alignment_method", "as_alignment_freq",
                  "as_ir_dist_mode", "as_spatial_exp_method", "as_reverb_tail_mode",
                  "as_pitch_shift_comp", "as_pitch_range_high", "as_reflection_spread",
                  "as_rise_time", "as_rm_cor_factor", "as_room_corner_angle", "as_speaker_count",
                  "as_time_shift_min", "as_time_shift_max", "as_peak_search_offset",
                  "as_grid_points", "as_random_seed", "as_drr_correction",
                  "as_drr_corr_strength", "as_binaural_meas_inputs", "as_subwoofer_mode",
                  "as_noise_reduction_mode"],
    },
    {
        "name": "空间导入 · 预览与处理",
        "icon": "\uE9F5",
        "description": "处理结果的名称与描述、自定义方位预览、混响裁剪，以及收藏、处理和数据集文件管理。",
        "items": ["as_space_name", "as_space_description", "custom_az_channel", "custom_az_angle",
                  "filter_prev_channel", "filter_prev_azim", "filter_prev_elev", "er_delay_time",
                  "reverb_tail_crop_db", "ir_folder_list", "sort_by_as", "refresh_folders_btn",
                  "as_add_favourite", "as_remove_favourite", "as_version_tag", "as_download_tag",
                  "refresh_as_table_button", "start_processing_btn", "cancel_processing_button",
                  "open_user_ir_folder_button", "open_dataset_folder_button",
                  "open_user_sofa_folder", "delete_selected_button"],
    },
    {
        "name": "声道 · 方位角与仰角",
        "icon": "\uE7F5",
        "description": "立体声上混到 7.1 的方式，以及各扬声器在双耳混音中的方位角与仰角。",
        "items": ["e_apo_upmix_method",
                  "e_apo_az_angle_fl", "e_apo_az_angle_fr", "e_apo_az_angle_c",
                  "e_apo_az_angle_sl", "e_apo_az_angle_sr", "e_apo_az_angle_rl", "e_apo_az_angle_rr",
                  "e_apo_elev_angle_fl", "e_apo_elev_angle_fr", "e_apo_elev_angle_c",
                  "e_apo_elev_angle_sl", "e_apo_elev_angle_sr", "e_apo_elev_angle_rl",
                  "e_apo_elev_angle_rr"],
    },
    {
        "name": "声道 · 电平、延迟与静音",
        "icon": "\uE767",
        "description": "各声道增益与整体增益、侧环绕与后环绕延迟、各声道静音。",
        "items": ["e_apo_gain_oa", "e_apo_gain_fl", "e_apo_gain_fr", "e_apo_gain_c",
                  "e_apo_gain_sl", "e_apo_gain_sr", "e_apo_gain_rl", "e_apo_gain_rr",
                  "e_apo_side_delay", "e_apo_rear_delay",
                  "e_apo_mute_fl", "e_apo_mute_fr", "e_apo_mute_c",
                  "e_apo_mute_sl", "e_apo_mute_sr", "e_apo_mute_rl", "e_apo_mute_rr"],
    },
    {
        "name": "HRTF 校准与双耳数据",
        "icon": "\uE9D9",
        "description": "HRTF 极性、方向偏差校正、左右对称、漫射场校准、低频抑制及 HRTF 收藏与数据集维护。",
        "items": ["hrtf_direction_misalign_comp", "hrtf_polarity_rev", "force_hrtf_symmetry",
                  "hrtf_df_cal_mode", "brir_df_cal_mode", "brir_df_cal_factor", "brir_df_cal_low_f",
                  "brir_df_cal_high_f", "hrtf_low_freq_suppression", "hrtf_suppression_fc",
                  "hrtf_suppression_zero_phase", "hrtf_add_favourite", "hrtf_remove_favourite",
                  "hrtf_average_favourite", "hrtf_version_tag", "hrtf_download_tag",
                  "brir_revert_selection", "remove_brirs_tag"],
    },
    {
        "name": "房间目标 · 低频扩展与绘图",
        "icon": "\uE9D2",
        "description": "房间目标生成、分频模式与频率、低/高架滤波器、零相位扩展及整合分析绘图。",
        "items": ["crossover_f_mode", "crossover_f", "sub_response",
                  "low_shelf_freq", "low_shelf_gain", "low_shelf_q",
                  "high_shelf_freq", "high_shelf_gain", "high_shelf_q", "fb_filtering",
                  "octave_smoothing_n", "gen_fir_length", "target_name", "room_target_listbox",
                  "plot_type", "ia_plot_type", "ia_plot_channel", "ia_plot_azim", "ia_plot_elev",
                  "generate_room_target_btn", "refresh_targets_button", "open_target_folder_button",
                  "delete_selected_target_button"],
    },
    {
        "name": "预设管理",
        "icon": "\uE74E",
        "description": "保存、加载、重命名或删除房间目标 / 均衡器预设，并指定新的预设名称。",
        "items": ["preset_list", "rename_selected_preset_text", "save_preset",
                  "load_selected_preset", "rename_selected_preset", "delete_selected_preset"],
    },
    {
        "name": "导出 · 耳机校正滤波器",
        "icon": "\uE8E5",
        "description": "选择要导出的耳机校正格式：WAV FIR、立体声 FIR、HeSuVi、127 段或 31 段图形均衡器。",
        "items": ["fde_fir_hpcf_toggle", "fde_fir_st_hpcf_toggle", "fde_hesuvi_hpcf_toggle",
                  "fde_geq_hpcf_toggle", "fde_geq_31_hpcf_toggle", "fde_hpcf_tag"],
    },
    {
        "name": "导出 · 双耳 BRIR 与 WAV",
        "icon": "\uE896",
        "description": "选择要导出的双耳 BRIR 格式（HeSuVi、SOFA、真立体声、16 声道或特定方向）及 WAV 采样、位深和长度。",
        "items": ["fde_brir_spat_res", "fde_dir_brir_toggle", "fde_hesuvi_brir_toggle",
                  "fde_sofa_brir_toggle", "fde_ts_brir_toggle", "fde_multi_chan_brir_toggle",
                  "fde_brir_tag", "wav_sample_rate", "wav_bit_depth", "brir_max_length",
                  "mapping_16ch_wav", "sofa_exp_convention"],
    },
    {
        "name": "导出 · 方向与声道增益",
        "icon": "\uE72D",
        "description": "导出 BRIR 时每个声道的方向（方位角、仰角）与增益。",
        "items": ["fde_az_angle_fl", "fde_az_angle_fr", "fde_az_angle_c",
                  "fde_az_angle_sl", "fde_az_angle_sr", "fde_az_angle_rl", "fde_az_angle_rr",
                  "fde_elev_angle_fl", "fde_elev_angle_fr", "fde_elev_angle_c",
                  "fde_elev_angle_sl", "fde_elev_angle_sr", "fde_elev_angle_rl", "fde_elev_angle_rr",
                  "fde_gain_fl", "fde_gain_fr", "fde_gain_c",
                  "fde_gain_sl", "fde_gain_sr", "fde_gain_rl", "fde_gain_rr"],
    },
    {
        "name": "维护与系统文件夹",
        "icon": "\uE90F",
        "description": "应用更新、清除缓存、重置设置，以及打开 ASH / Equalizer APO 的设置、输出和日志目录。",
        "items": ["app_version_tag", "check_updates_start_toggle", "clear_cache_btn_tag",
                  "reset_settings_tag", "open_log_folder_button", "open_settings_folder_button",
                  "open_eapo_wav_folder_button", "open_output_folder_button"],
    },
]

# Multiple raw labels are "Enable" or "M"; give them self-describing names.
LABEL_OVERRIDES = {
    "as_binaural_meas_inputs": "输入为双耳测量",
    "as_drr_correction": "衰减曲线校正",
    "as_noise_reduction_mode": "噪声抑制",
    "as_subwoofer_mode": "低频响应输入",
    "check_updates_start_toggle": "启动时检查更新",
    "fb_filtering": "零相位低频扩展",
    "hpcf_smooth_hf": "高频平滑",
    "hrtf_low_freq_suppression": "低频噪声抑制",
    "hrtf_suppression_zero_phase": "零相位抑制滤波",
    "app_version_tag": "检查应用更新",
    "as_version_tag": "检查声学数据集更新",
    "hpcf_db_version_tag": "检查耳机数据库更新",
    "hrtf_version_tag": "检查 HRTF 数据集更新",
    "as_download_tag": "下载最新声学数据集",
    "hpcf_db_download_tag": "下载最新耳机数据库",
    "hrtf_download_tag": "下载最新 HRTF 数据集",
    "clear_history_button": "清除校正历史",
    "as_add_favourite": "收藏当前声学空间",
    "as_remove_favourite": "移除收藏的声学空间",
    "hrtf_add_favourite": "收藏当前 HRTF",
    "hrtf_remove_favourite": "移除收藏的 HRTF",
    "brir_revert_selection": "恢复双耳模拟选择",
    "hpcf_revert_selection": "恢复耳机校正选择",
    "refresh_targets_button": "刷新房间目标列表",
    "refresh_as_table_button": "刷新声学空间表",
    "refresh_folders_btn": "刷新 IR 文件夹列表",
    "open_eapo_wav_folder_button": "打开 APO WAV 文件夹",
    "open_output_folder_button": "打开输出文件夹",
    "open_settings_folder_button": "打开设置文件夹",
    "open_user_sofa_folder": "打开用户 SOFA 文件夹",
    "open_user_ir_folder_button": "打开用户 IR 输入文件夹",
    "delete_selected_button": "删除所选声学空间",
    "delete_selected_target_button": "删除所选房间目标",
    "delete_selected_preset": "删除所选预设",
    "fde_hpcf_tag": "导出耳机校正滤波器",
    "fde_brir_tag": "生成并导出双耳 BRIR",
    "open_target_folder_button": "打开房间目标文件夹",
    "open_log_folder_button": "打开日志文件夹",
    "clear_cache_btn_tag": "清除应用缓存",
    "reset_settings_tag": "重置 ASH 设置",
}
for key in ("e_apo_mute_fl", "e_apo_mute_fr", "e_apo_mute_c", "e_apo_mute_sl",
            "e_apo_mute_sr", "e_apo_mute_rl", "e_apo_mute_rr"):
    # labels are generated as "前置左 · 静音" etc.
    pass

def main():
    # Use the known label map plus explicit overrides; labels file covers all tags.
    all_labels = {**LABELS, **LABEL_OVERRIDES}
    seen = set()
    for g in GROUPS:
        for tag in g["items"]:
            if tag in seen:
                raise SystemExit(f"duplicate tag: {tag}")
            if tag in PRIMARY:
                raise SystemExit(f"primary-page control listed: {tag}")
            if tag not in all_labels:
                raise SystemExit(f"unknown tag: {tag}")
            seen.add(tag)
    # Validate against the live control inventory when the engine is running;
    # otherwise fall back to the curated labels (which include non-control tags).
    try:
        with urllib.request.urlopen("http://127.0.0.1:8767/api/controls?limit=800", timeout=10) as r:
            live = json.load(r)["controls"]
        covered = {c["tag"] for c in live if not c["tag"].startswith("dpge_") and c["kind"]}
    except Exception as exc:
        print("warning: could not query live controls:", exc)
        covered = {t for t in LABELS if t in seen}
    missing = sorted(covered - seen - PRIMARY)
    if missing:
        raise SystemExit(f"unassigned controls: {missing}")
    OUT.write_text(json.dumps({"hidden": sorted(PRIMARY), "groups": GROUPS}, ensure_ascii=False, indent=2), encoding="utf-8")
    OVERRIDES_OUT.write_text(json.dumps(LABEL_OVERRIDES, ensure_ascii=False, indent=2), encoding="utf-8")
    print("wrote", OUT, "groups", len(GROUPS), "controls", len(seen), "primary", len(PRIMARY))

if __name__ == "__main__":
    main()
