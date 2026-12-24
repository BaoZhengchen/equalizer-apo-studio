using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.Win32;
using Windows.Foundation;
using Windows.Graphics;
using Windows.UI;

namespace ApoStudio;

public sealed partial class MainWindow : Window
{
    private static readonly string AshExePath = ResolveAshExe();
    private const string EqualizerApoFallback = @"C:\Program Files\EqualizerAPO";

    private readonly Dictionary<string, ComboBox> _combos = new();
    private readonly string _ashWorkingDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ASH-Toolset", "ASH-Toolset");

    private AshState? _state;
    private bool _loading = true;
    private bool _busy;
    private bool _loadedOnce;
    private bool _startedAsh;
    private CancellationTokenSource? _gainCts;

    private Dictionary<string, string>? _controlLabels;
    private static Dictionary<string, string>? _controlLabelOverrides;
    private static AshGroupCatalog? _ashCatalog;
    private List<ControlInfo> _allControls = new();
    private Dictionary<string, List<OptionItem>> _allOptions = new();
    private bool _allControlsLoaded;
    private bool _buildingAllControls;
    private CancellationTokenSource? _allSearchCts;
    private static Dictionary<string, string>? _controlHelp;
    private static Dictionary<string, string> _controlHelpMap()
    {
        if (_controlHelp != null) return _controlHelp;
        try
        {
            var path = Path.Combine(AppContext.BaseDirectory, "control_help.json");
            if (File.Exists(path))
                _controlHelp = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path)) ?? new();
        }
        catch { }
        _controlHelp ??= new();
        return _controlHelp;
    }

    private string? _configDir;
    private string? _configPath;
    private int _activeCount;
    private int _commentCount;
    private int _vstCount;
    private int _filterCount;

    private readonly SolidColorBrush _dimBrush = new(Color.FromArgb(255, 128, 138, 154));
    private readonly SolidColorBrush _bodyBrush = new(Color.FromArgb(255, 224, 232, 244));
    private readonly SolidColorBrush _goodBrush = new(Color.FromArgb(255, 96, 214, 214));
    private readonly SolidColorBrush _warnBrush = new(Color.FromArgb(255, 240, 174, 86));
    private readonly SolidColorBrush _cardBrush = new(Color.FromArgb(255, 34, 39, 51));
    private readonly SolidColorBrush _ashRowBrush = new(Color.FromArgb(18, 255, 255, 255));
    private readonly SolidColorBrush _ashRowStroke = new(Color.FromArgb(30, 255, 255, 255));
    private readonly SolidColorBrush _eqGridBrush = new(Color.FromArgb(48, 160, 180, 210));
    private readonly SolidColorBrush _eqZeroBrush = new(Color.FromArgb(108, 170, 190, 215));
    private readonly SolidColorBrush _eqCurveBrush = new(Color.FromArgb(255, 92, 190, 255));
    private readonly SolidColorBrush _eqNodeFill = new(Color.FromArgb(255, 92, 190, 255));
    private readonly SolidColorBrush _eqNodeStroke = new(Color.FromArgb(255, 240, 247, 255));

    private const double EqDbMin = -24.0;
    private const double EqDbMax = 24.0;
    private const double EqPlotLeft = 52.0;
    private const double EqPlotTop = 16.0;
    private const double EqPlotRight = 14.0;
    private const double EqPlotBottom = 26.0;

    private readonly List<EqBand> _eqBands = new();
    private readonly List<EqBandRowRefs> _eqRows = new();
    private readonly List<EqTypeOption> _eqTypes = new()
    {
        new EqTypeOption("PK", "峰值 (PK)"),
        new EqTypeOption("LS", "低架 (LS)"),
        new EqTypeOption("HS", "高架 (HS)"),
        new EqTypeOption("LP", "低通 (LP)"),
        new EqTypeOption("LPQ", "谐振低通 (LPQ)"),
        new EqTypeOption("HP", "高通 (HP)"),
        new EqTypeOption("HPQ", "谐振高通 (HPQ)"),
        new EqTypeOption("NO", "陷波 (NO)"),
        new EqTypeOption("BP", "带通 (BP)"),
        new EqTypeOption("AP", "全通 (AP)"),
    };
    private List<EqPresetOption> _eqPresets = new();
    private double _eqPreamp;
    private bool _eqLoaded;
    private bool _eqUpdating;
    private int _eqDragIndex = -1;
    private bool _eqDragging;
    private readonly List<(int Index, double X, double Y)> _eqNodes = new();

    private sealed class EqTypeOption
    {
        public string Value { get; }
        public string Label { get; }
        public EqTypeOption(string value, string label) { Value = value; Label = label; }
        public override string ToString() => Label;
    }

    private sealed class EqPresetOption
    {
        public string Name { get; set; } = "";
        public string FilePath { get; set; } = "";
        public override string ToString() => Name;
    }

    private sealed class EqBandRowRefs
    {
        public TextBox Freq = null!;
        public TextBox Gain = null!;
        public TextBox Q = null!;
        public ComboBox Type = null!;
        public CheckBox Enabled = null!;
    }

    public MainWindow()
    {
        InitializeComponent();

        _combos["hpcf_active_database"] = ComboDatabase;
        _combos["hpcf_brand"] = ComboBrand;
        _combos["hpcf_headphone"] = ComboHeadphone;
        _combos["hpcf_sample"] = ComboSample;
        _combos["acoustic_space"] = ComboAcoustic;
        _combos["e_apo_audio_channels"] = ComboChannels;
        _combos["e_apo_brir_spat_res"] = ComboSpatialRes;
        _combos["e_apo_prevent_clip"] = ComboAutoGain;
        _combos["brir_hrtf_type"] = ComboHrtfType;
        _combos["brir_hrtf_dataset"] = ComboHrtfDataset;
        _combos["brir_hrtf"] = ComboHrtf;
        _combos["room_target"] = ComboRoomTarget;
        _combos["brir_hp_comp"] = ComboHpComp;
        _combos["brir_elf"] = ComboElf;

        SetupHelpTooltips();
        ConfigureWindow();
        NavView.SelectedItem = NavHome;
        RootGrid.Loaded += RootGrid_Loaded;
        Closed += MainWindow_Closed;
    }

    private static string ResolveAshExe()
    {
        // Preferred: ASH lives inside APO Studio's own folder (one package, one app).
        var embedded = Path.Combine(AppContext.BaseDirectory, "engine", "ash_toolset_zh", "ash_toolset_zh.exe");
        if (File.Exists(embedded)) return embedded;
        // Development fallback.
        return @"C:\Program Files\ASH Toolset ZH\ash_toolset_zh.exe";
    }

    private string HelpFor(string tag, string? fallbackLabel = null)
    {
        if (_controlHelpMap().TryGetValue(tag, out var help) && !string.IsNullOrWhiteSpace(help)) return help;
        if (!string.IsNullOrWhiteSpace(fallbackLabel)) return $"ASH 设置：{fallbackLabel.TrimEnd('：', ':')}。修改后会通过 ASH 的对应回调立即生效。";
        return $"ASH 设置项（{tag}）。修改后会通过 ASH 的对应回调立即生效。";
    }

    private static ToolTip MakeHelpTip(string help)
    {
        return new ToolTip
        {
            Content = new TextBlock { Text = help, TextWrapping = TextWrapping.Wrap, MaxWidth = 380 },
        };
    }

    private void AttachHelp(FrameworkElement element, string tag, string? fallbackLabel = null)
    {
        try
        {
            var help = HelpFor(tag, fallbackLabel);
            ToolTipService.SetToolTip(element, MakeHelpTip(help));
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetHelpText(element, help);
        }
        catch { }
    }

    private void SetupHelpTooltips()
    {
        foreach (var kv in _combos) AttachHelp(kv.Value, kv.Key);
        AttachHelp(LabelHpDatabase, "hpcf_active_database");
        AttachHelp(LabelHpBrand, "hpcf_brand");
        AttachHelp(LabelHpHeadphone, "hpcf_headphone");
        AttachHelp(LabelHpSample, "hpcf_sample");
        AttachHelp(LabelAcoustic, "acoustic_space");
        AttachHelp(LabelChannels, "e_apo_audio_channels");
        AttachHelp(LabelSpatialRes, "e_apo_brir_spat_res");
        AttachHelp(LabelDirectGain, "direct_gain");
        AttachHelp(LabelAutoGain, "e_apo_prevent_clip");
        AttachHelp(LabelHrtfType, "brir_hrtf_type");
        AttachHelp(LabelHrtfDataset, "brir_hrtf_dataset");
        AttachHelp(LabelHrtfListener, "brir_hrtf");
        AttachHelp(LabelRoomTarget, "room_target");
        AttachHelp(LabelHpComp, "brir_hp_comp");
        AttachHelp(LabelElf, "brir_elf");
        AttachHelp(ToggleHpEnabled, "e_apo_hpcf_conv");
        AttachHelp(ToggleHpAuto, "e_apo_auto_apply_hpcf_sel");
        AttachHelp(ToggleBinaural, "e_apo_brir_conv");
        AttachHelp(SliderGain, "direct_gain");
        AttachHelp(BtnApplyHp, "e_apo_hpcf_tag");
        AttachHelp(BtnApplyBinaural, "e_apo_brir_tag");
    }

    private void ConfigureWindow()
    {
        try
        {
            ExtendsContentIntoTitleBar = true;
            SetTitleBar(AppTitleBar);
            // AppWindow.Resize takes physical pixels; design sizes below are in
            // device-independent pixels (DIPs).  Account for the 150 % display.
            double scale = GetDpiForSystem() / 96.0;
            if (scale < 1.0) scale = 1.0;
            AppWindow.Resize(new SizeInt32((int)Math.Round(1260 * scale), (int)Math.Round(880 * scale)));
            var bar = AppWindow.TitleBar;
            bar.ButtonBackgroundColor = Colors.Transparent;
            bar.ButtonInactiveBackgroundColor = Colors.Transparent;
            bar.ButtonForegroundColor = Colors.White;
            bar.ButtonInactiveForegroundColor = Color.FromArgb(255, 118, 128, 142);
            bar.ButtonHoverBackgroundColor = Color.FromArgb(40, 255, 255, 255);
            bar.ButtonHoverForegroundColor = Colors.White;
            bar.ButtonPressedBackgroundColor = Color.FromArgb(60, 255, 255, 255);
            bar.ButtonPressedForegroundColor = Colors.White;
        }
        catch
        {
            // Custom chrome is cosmetic; the app is fully usable with the system title bar.
        }
    }

    // ---------------------------------------------------------------------
    // Startup / connection
    // ---------------------------------------------------------------------

    private async void RootGrid_Loaded(object sender, RoutedEventArgs e)
    {
        if (_loadedOnce) return;
        _loadedOnce = true;
        NavView.SelectedItem = NavHome;
        await InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        _busy = true;
        SetBusyVisual(true);
        _loading = true;
        try
        {
            bool ok = await EnsureAshReadyAsync();
            UpdateConnectionIndicator(ok);
            if (ok)
            {
                _state = await AshApi.GetStateAsync();
                await LoadAllOptionsAsync();
                ApplyStateToUi(_state);
            }
            await ScanApoAsync();
        }
        catch (Exception ex)
        {
            ShowNotice("初始化失败", ex.Message, InfoBarSeverity.Error);
        }
        finally
        {
            _loading = false;
            _busy = false;
            SetBusyVisual(false);
        }
    }

    private async Task<bool> EnsureAshReadyAsync()
    {
        if (await AshApi.PingAsync())
        {
            var existing = FindAshWindow();
            if (existing != IntPtr.Zero && !IsWindowVisible(existing))
            {
                // Leftover hidden engine from a previous session: this app owns it.
                _startedAsh = true;
            }
            return true;
        }
        if (!File.Exists(AshExePath))
        {
            ShowNotice("找不到 ASH Toolset", $"未找到 {AshExePath}。\n请先运行 C:\\Users\\Public\\Desktop\\ASH Toolset.lnk。", InfoBarSeverity.Error);
            return false;
        }

        try
        {
            Directory.CreateDirectory(_ashWorkingDirectory);
            Process.Start(new ProcessStartInfo
            {
                FileName = AshExePath,
                WorkingDirectory = _ashWorkingDirectory,
                UseShellExecute = true,
            });
        }
        catch (Exception ex)
        {
            ShowNotice("无法启动 ASH Toolset", ex.Message, InfoBarSeverity.Error);
            return false;
        }
        _startedAsh = true;

        // Hide the engine window as soon as it appears and wait for its API.
        for (int i = 0; i < 90; i++)
        {
            var h = FindAshWindow();
            if (h != IntPtr.Zero) ShowWindow(h, 0); // SW_HIDE
            if (await AshApi.PingAsync(500))
            {
                h = FindAshWindow();
                if (h != IntPtr.Zero) ShowWindow(h, 0);
                return true;
            }
            await Task.Delay(500);
        }
        return false;
    }

    private void UpdateConnectionIndicator(bool connected)
    {
        AshStatusDot.Fill = new SolidColorBrush(connected
            ? Color.FromArgb(255, 76, 215, 130)
            : Color.FromArgb(255, 224, 160, 48));
        AshStatusText.Text = connected ? "ASH 已连接" : "ASH 未连接";
        HashStatus(connected);
        if (!connected && _state == null)
        {
            HomeMcpStatus.Text = "离线";
            HomeMcpDetail.Text = "未检测到 ASH Toolset 本地接口。";
        }
    }

    private void HashStatus(bool connected)
    {
        try
        {
            HomeStateDot.Fill = new SolidColorBrush(connected
                ? Color.FromArgb(255, 76, 215, 130)
                : Color.FromArgb(255, 224, 160, 48));
            HomeStateText.Text = connected
                ? "Equalizer APO 1.4.2 运行正常 · ASH 引擎已连接"
                : "ASH 引擎未连接";
        }
        catch { }
    }

    private async Task RefreshFromBackendAsync(bool showSuccessNotice = false)
    {
        _loading = true;
        try
        {
            bool ok = await AshApi.PingAsync(1500);
            UpdateConnectionIndicator(ok);
            if (ok)
            {
                _state = await AshApi.GetStateAsync();
                await LoadAllOptionsAsync();
                ApplyStateToUi(_state);
                await ScanApoAsync();
                if (showSuccessNotice) ShowNotice("已刷新", "状态、配置与插件信息已更新。", InfoBarSeverity.Success);
            }
            else
            {
                await ScanApoAsync();
                ShowNotice("ASH Toolset 未连接", "请运行桌面上的 ASH Toolset 快捷方式，然后点击“刷新状态”。", InfoBarSeverity.Warning);
            }
        }
        catch (Exception ex)
        {
            ShowNotice("刷新失败", ex.Message, InfoBarSeverity.Error);
        }
        finally
        {
            _loading = false;
        }
    }

    // ---------------------------------------------------------------------
    // Options and state application
    // ---------------------------------------------------------------------

    private async Task LoadAllOptionsAsync()
    {
        // Load sequentially: the ASH GUI queue is not designed for a burst of
        // 14 simultaneous option reads (one occasionally timed out on first paint).
        foreach (var kv in _combos)
        {
            await LoadOneOptionsAsync(kv.Key, kv.Value);
        }
    }

    private async Task LoadOneOptionsAsync(string tag, ComboBox combo)
    {
        for (int attempt = 0; attempt < 2; attempt++)
        {
            try
            {
                var response = await AshApi.GetOptionsAsync(tag);
                if (response.Ok && response.Options.Count > 0)
                {
                    var previous = combo.SelectedItem as OptionItem;
                    combo.ItemsSource = response.Options;
                    if (previous != null)
                    {
                        var again = response.Options.FirstOrDefault(o => o.Value == previous.Value);
                        if (again != null) combo.SelectedItem = again;
                    }
                    return;
                }
            }
            catch
            {
                // retry once below
            }
            await Task.Delay(150);
        }
        combo.ItemsSource = new List<OptionItem>();
    }

    private static string? StateValue(AshState? s, string tag)
    {
        if (s == null) return null;
        return tag switch
        {
            "hpcf_active_database" => s.HeadphoneCorrection.Database,
            "hpcf_brand" => s.HeadphoneCorrection.Brand,
            "hpcf_headphone" => s.HeadphoneCorrection.Headphone,
            "hpcf_sample" => s.HeadphoneCorrection.Sample,
            "acoustic_space" => s.BinauralSimulation.AcousticSpace,
            "e_apo_audio_channels" => s.EqualizerApoOutput.InputChannels,
            "e_apo_brir_spat_res" => s.BinauralSimulation.SpatialResolution,
            "e_apo_prevent_clip" => s.EqualizerApoOutput.AutoGain,
            "brir_hrtf_type" => s.BinauralSimulation.HrtfType,
            "brir_hrtf_dataset" => s.BinauralSimulation.HrtfDataset,
            "brir_hrtf" => s.BinauralSimulation.Hrtf,
            "room_target" => s.BinauralSimulation.RoomTarget,
            "brir_hp_comp" => s.BinauralSimulation.HeadphoneCompensation,
            "brir_elf" => s.BinauralSimulation.EqualLoudness,
            _ => null,
        };
    }

    private static void SelectOption(ComboBox box, string? value)
    {
        if (value == null)
        {
            return;
        }
        if (box.ItemsSource is IEnumerable<OptionItem> items)
        {
            var match = items.FirstOrDefault(o => string.Equals(o.Value, value, StringComparison.Ordinal));
            box.SelectedItem = match;
        }
    }

    private static void SetToggle(ToggleSwitch toggle, bool value)
    {
        if (toggle.IsOn != value) toggle.IsOn = value;
    }

    private void ApplyStateToUi(AshState st)
    {
        foreach (var kv in _combos)
        {
            SelectOption(kv.Value, StateValue(st, kv.Key));
        }

        SetToggle(ToggleHpEnabled, st.HeadphoneCorrection.Enabled);
        SetToggle(ToggleHpAuto, st.HeadphoneCorrection.AutoApplySelection);
        SetToggle(ToggleBinaural, st.BinauralSimulation.Enabled);

        var gain = Math.Clamp(st.BinauralSimulation.DirectSoundGainDb, -10, 10);
        if (Math.Abs(SliderGain.Value - gain) > 0.01) SliderGain.Value = gain;
        TxtGainValue.Text = $"{st.BinauralSimulation.DirectSoundGainDb:0.0} dB";

        var hp = st.HeadphoneCorrection;
        var br = st.BinauralSimulation;

        TxtHpApplied.Text = (hp.Enabled ? "已启用" : "已停用") + " · " +
            (string.IsNullOrWhiteSpace(hp.AppliedSet) ? "尚未应用" : hp.AppliedSet);
        TxtBinauralApplied.Text = (br.Enabled ? "已启用" : "已停用") + " · " +
            (string.IsNullOrWhiteSpace(br.CurrentSet) ? "尚未应用" : br.CurrentSet) +
            (br.Busy == true ? " · 处理中…" : "");

        HomeHpStatus.Text = hp.Enabled ? "已启用" : "未启用";
        HomeHpDetail.Text = $"{hp.Headphone} · {hp.Sample}";
        HomeSpatialStatus.Text = br.Enabled ? "已启用" : "未启用";
        HomeSpatialDetail.Text = $"{br.AcousticSpace} · 直达声 {br.DirectSoundGainDb:0.0} dB";

        HomeMcpStatus.Text = st.App.McpRunning ? "在线" : "离线";
        HomeMcpDetail.Text = $"{st.App.McpEndpoint} · 9 个 Agent 工具";
        HashStatus(true);
        HomeRunInfo.Text =
            $"输入声道：{st.EqualizerApoOutput.InputChannels}\n" +
            $"空间分辨率：{st.EqualizerApoOutput.SpatialResolution}\n" +
            $"自动增益：{st.EqualizerApoOutput.AutoGain}\n" +
            $"当前耳机：{st.HeadphoneCorrection.Headphone}";
        AshVersionText.Text = $"ASH Toolset {st.App.Version} 中文版";
        TxtEndpoints.Text = $"MCP：{st.App.McpEndpoint}\n本地 UI API：{st.App.WinuiLocalApi ?? "http://127.0.0.1:8767/api"}\n界面语言：{st.App.Language} · UI 缩放：{st.Ui.UiScale:0.0}×";
        TxtBuildInfo.Text = $"Equalizer APO Studio 0.2.0 · ASH {st.App.Version} · 读取时间 {DateTime.Now:yyyy-MM-dd HH:mm:ss}";
        UpdateApoAshState(st);
        UpdateHomeApoCard();
    }

    private void UpdateApoAshState(AshState? st)
    {
        if (st == null)
        {
            TxtApoAshState.Text = "未连接到 ASH Toolset。";
            return;
        }
        var hp = st.HeadphoneCorrection;
        var br = st.BinauralSimulation;
        TxtApoAshState.Text =
            $"耳机校正：{(hp.Enabled ? "已启用" : "已停用")} · 已应用：{(string.IsNullOrWhiteSpace(hp.AppliedSet) ? "无" : hp.AppliedSet)}\n" +
            $"双耳模拟：{(br.Enabled ? "已启用" : "已停用")} · 已应用：{(string.IsNullOrWhiteSpace(br.CurrentSet) ? "无" : br.CurrentSet)}\n" +
            $"输入声道：{st.EqualizerApoOutput.InputChannels} · 空间分辨率：{st.EqualizerApoOutput.SpatialResolution} · 自动增益：{st.EqualizerApoOutput.AutoGain}";
    }

    private void UpdateHomeApoCard()
    {
        HomeApoStatus.Text = $"{_activeCount} 行配置生效";
        HomeApoDetail.Text = _configDir == null
            ? "未找到 Equalizer APO 配置目录"
            : $"{_vstCount} 个 VST 插件 · {_filterCount} 个滤波器 / 预设";
    }

    // ---------------------------------------------------------------------
    // Handlers: controls in the audio page
    // ---------------------------------------------------------------------

    private async void Selector_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || _busy) return;
        if (sender is not ComboBox combo || combo.Tag is not string tag) return;
        if (combo.SelectedItem is not OptionItem item) return;
        await ExecuteControlSetAsync(tag, item.Value);
    }

    private async void HpEnabled_Toggled(object sender, RoutedEventArgs e)
    {
        if (_loading || _busy) return;
        await ExecuteControlSetAsync("e_apo_hpcf_conv", ToggleHpEnabled.IsOn);
    }

    private async void HpAuto_Toggled(object sender, RoutedEventArgs e)
    {
        if (_loading || _busy) return;
        await ExecuteControlSetAsync("e_apo_auto_apply_hpcf_sel", ToggleHpAuto.IsOn);
    }

    private async void Binaural_Toggled(object sender, RoutedEventArgs e)
    {
        if (_loading || _busy) return;
        await ExecuteControlSetAsync("e_apo_brir_conv", ToggleBinaural.IsOn);
    }

    private async void Gain_ValueChanged(object sender, Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
    {
        TxtGainValue.Text = $"{SliderGain.Value:0.0} dB";
        if (_loading || _busy) return;
        _gainCts?.Cancel();
        var cts = new CancellationTokenSource();
        _gainCts = cts;
        try
        {
            await Task.Delay(450, cts.Token);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        if (_loading || _busy) return;
        var v = Math.Round(SliderGain.Value, 1);
        await ExecuteControlSetAsync("direct_gain", v);
    }

    private async Task<bool> ExecuteControlSetAsync(string tag, object? value)
    {
        if (_busy) return false;
        _busy = true;
        SetBusyVisual(true);
        bool ok = false;
        try
        {
            var result = await AshApi.SetControlAsync(tag, value);
            ok = result.Ok;
            if (!ok)
            {
                ShowNotice("操作未完成", result.Error ?? "ASH Toolset 返回了错误。", InfoBarSeverity.Error);
            }
        }
        catch (Exception ex)
        {
            ShowNotice("无法更新设置", ex.Message, InfoBarSeverity.Error);
        }
        finally
        {
            try
            {
                await RefreshFromBackendAsync();
            }
            catch { }
            _busy = false;
            SetBusyVisual(false);
        }
        return ok;
    }

    private async void ApplyHp_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        _busy = true;
        SetBusyVisual(true);
        ShowNotice("正在应用耳机校正", "ASH Toolset 正在生成并写入卷积配置，这可能需要一点时间…", InfoBarSeverity.Informational);
        try
        {
            var result = await AshApi.PostActionAsync("/api/apply/headphone");
            if (result.Ok)
                ShowNotice("耳机校正已应用", "新的校正已写入 Equalizer APO 配置。", InfoBarSeverity.Success);
            else
                ShowNotice("应用失败", result.Error ?? "ASH Toolset 返回了错误。", InfoBarSeverity.Error);
        }
        catch (Exception ex)
        {
            ShowNotice("应用失败", ex.Message, InfoBarSeverity.Error);
        }
        finally
        {
            try { await RefreshFromBackendAsync(); } catch { }
            _busy = false;
            SetBusyVisual(false);
        }
    }

    private async void ApplyBinaural_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        _busy = true;
        SetBusyVisual(true);
        ShowNotice("正在生成双耳模拟", "ASH Toolset 已在后台开始处理；完成后会写入 Equalizer APO。", InfoBarSeverity.Informational);
        try
        {
            var result = await AshApi.PostActionAsync("/api/apply/binaural");
            if (result.Ok)
                ShowNotice("已开始生成双耳模拟", "处理在后台运行，稍后点击“刷新状态”查看进度。", InfoBarSeverity.Success);
            else
                ShowNotice("启动失败", result.Error ?? "ASH Toolset 返回了错误。", InfoBarSeverity.Error);
        }
        catch (Exception ex)
        {
            ShowNotice("启动失败", ex.Message, InfoBarSeverity.Error);
        }
        finally
        {
            try { await RefreshFromBackendAsync(); } catch { }
            _busy = false;
            SetBusyVisual(false);
        }
    }

    private void SetBusyVisual(bool busy)
    {
        RingHp.IsActive = busy;
        RingBinaural.IsActive = busy;
        BtnApplyHp.IsEnabled = !busy;
        BtnApplyBinaural.IsEnabled = !busy;
    }

    // ---------------------------------------------------------------------
    // Equalizer APO configuration / existing plugins (read-only preview)
    // ---------------------------------------------------------------------

    private async void ReloadApo_Click(object sender, RoutedEventArgs e)
    {
        await ScanApoAsync();
        ShowNotice("已重新读取", "Equalizer APO 的配置和插件列表已更新。", InfoBarSeverity.Success);
    }

    private static string ResolveEqualizerApoInstallDir()
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\EqualizerAPO");
            if (key?.GetValue("InstallPath") is string path && Directory.Exists(path)) return path;
        }
        catch { }
        return EqualizerApoFallback;
    }

    private async Task ScanApoAsync()
    {
        try
        {
            var installDir = ResolveEqualizerApoInstallDir();
            _configDir = Path.Combine(installDir, "config");
            _configPath = Path.Combine(_configDir, "config.txt");
            if (!Directory.Exists(_configDir) || !File.Exists(_configPath))
            {
                TxtConfigPath.Text = $"未找到 {_configPath}";
                TxtConfigMeta.Text = "请确认 Equalizer APO 已安装。";
                TxtActiveCount.Text = "启用 0 行";
                TxtDisabledCount.Text = "已注释 0 行";
                _activeCount = 0;
                _commentCount = 0;
                UpdateHomeApoCard();
                return;
            }

            string[] lines;
            try
            {
                lines = await File.ReadAllLinesAsync(_configPath);
            }
            catch (Exception ex)
            {
                TxtConfigMeta.Text = $"无法读取：{ex.Message}";
                return;
            }

            _activeCount = lines.Count(l => !string.IsNullOrWhiteSpace(l) && !l.TrimStart().StartsWith("#"));
            _commentCount = lines.Count(l => l.TrimStart().StartsWith("#") && l.Trim().Length > 1);

            TxtConfigPath.Text = _configPath;
            var info = new FileInfo(_configPath);
            TxtConfigMeta.Text = $"最后修改 {info.LastWriteTime:yyyy-MM-dd HH:mm:ss} · {info.Length:N0} 字节 · 共 {lines.Length} 行";
            TxtActiveCount.Text = $"启用 {_activeCount} 行";
            TxtDisabledCount.Text = $"已注释 {_commentCount} 行";

            ConfigLinesPanel.Children.Clear();
            int shown = 0;
            for (int i = 0; i < lines.Length && shown < 120; i++)
            {
                var raw = lines[i];
                if (string.IsNullOrWhiteSpace(raw)) continue;
                var trimmed = raw.TrimStart();
                bool comment = trimmed.StartsWith("#");
                var grid = new Grid { ColumnSpacing = 10 };
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(32) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                var index = new TextBlock
                {
                    Text = (i + 1).ToString(CultureInfo.InvariantCulture),
                    FontSize = 11,
                    Foreground = _dimBrush,
                    HorizontalAlignment = HorizontalAlignment.Right,
                };
                var text = new TextBlock
                {
                    Text = raw,
                    FontFamily = new FontFamily("Cascadia Mono, Consolas"),
                    FontSize = 12,
                    TextWrapping = TextWrapping.Wrap,
                    Foreground = comment ? _dimBrush : (trimmed.StartsWith("Include") || trimmed.StartsWith("VSTPlugin") ? _goodBrush : _bodyBrush),
                    Opacity = comment ? 0.72 : 1.0,
                };
                Grid.SetColumn(text, 1);
                grid.Children.Add(index);
                grid.Children.Add(text);
                ConfigLinesPanel.Children.Add(grid);
                shown++;
            }
            if (shown == 0)
            {
                ConfigLinesPanel.Children.Add(new TextBlock { Text = "config.txt 目前没有内容。", Foreground = _dimBrush, FontSize = 12 });
            }
            if (shown >= 120 && lines.Length > shown)
            {
                ConfigLinesPanel.Children.Add(new TextBlock { Text = $"… 仅显示前 {shown} 行（共 {lines.Length} 行）", Foreground = _dimBrush, FontSize = 12 });
            }

            // --- Existing VST plugins (config/VST) ---
            VstListPanel.Children.Clear();
            var vstDir = Path.Combine(_configDir, "VST");
            var activeLines = lines.Where(l => !l.TrimStart().StartsWith("#")).ToList();
            var allLines = lines.ToList();
            if (Directory.Exists(vstDir))
            {
                var dlls = Directory.EnumerateFiles(vstDir, "*.dll", SearchOption.AllDirectories)
                    .OrderBy(p => p, StringComparer.OrdinalIgnoreCase).ToList();
                _vstCount = dlls.Count;
                TxtVstSummary.Text = $"{dlls.Count} 个 DLL 文件 · 位于 config\\VST";
                if (dlls.Count == 0)
                {
                    VstListPanel.Children.Add(new TextBlock { Text = "没有发现 VST DLL。", Foreground = _dimBrush, FontSize = 12 });
                }
                foreach (var dll in dlls.Take(14))
                {
                    var rel = Path.GetRelativePath(_configDir!, dll);
                    var name = Path.GetFileName(dll);
                    bool enabled = activeLines.Any(l => l.Contains("VSTPlugin", StringComparison.OrdinalIgnoreCase) && l.Contains(name, StringComparison.OrdinalIgnoreCase));
                    bool referenced = allLines.Any(l => l.Contains(name, StringComparison.OrdinalIgnoreCase));
                    var border = new Border
                    {
                        Background = _cardBrush,
                        CornerRadius = new CornerRadius(8),
                        Padding = new Thickness(10, 8, 10, 8),
                    };
                    var stack = new StackPanel { Spacing = 1 };
                    stack.Children.Add(new TextBlock { Text = name, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, FontSize = 13, TextTrimming = TextTrimming.CharacterEllipsis });
                    stack.Children.Add(new TextBlock { Text = rel, Foreground = _dimBrush, FontSize = 11, TextTrimming = TextTrimming.CharacterEllipsis });
                    stack.Children.Add(new TextBlock
                    {
                        Text = enabled ? "配置中已启用" : (referenced ? "配置中已注释（当前未启用）" : "已安装 · 配置中未引用"),
                        Foreground = enabled ? _goodBrush : _warnBrush,
                        FontSize = 11,
                    });
                    border.Child = stack;
                    VstListPanel.Children.Add(border);
                }
                if (dlls.Count > 14)
                {
                    VstListPanel.Children.Add(new TextBlock { Text = $"… 另有 {dlls.Count - 14} 个 DLL", Foreground = _dimBrush, FontSize = 11 });
                }
            }
            else
            {
                _vstCount = 0;
                TxtVstSummary.Text = "未找到 config\\VST 文件夹。";
            }

            // --- Existing filter / preset files ---
            FiltersListPanel.Children.Clear();
            var filtersDir = Path.Combine(_configDir, "Filters");
            if (Directory.Exists(filtersDir))
            {
                var files = Directory.EnumerateFiles(filtersDir, "*.txt", SearchOption.AllDirectories)
                    .OrderBy(p => p, StringComparer.OrdinalIgnoreCase).ToList();
                _filterCount = files.Count;
                TxtFiltersSummary.Text = $"{files.Count} 个滤波器 / 预设文件 · 位于 config\\Filters";
                foreach (var file in files.Take(30))
                {
                    var name = Path.GetFileNameWithoutExtension(file);
                    FiltersListPanel.Children.Add(new TextBlock
                    {
                        Text = "• " + name,
                        FontSize = 12,
                        Foreground = _bodyBrush,
                        TextTrimming = TextTrimming.CharacterEllipsis,
                    });
                }
                if (files.Count > 30)
                {
                    FiltersListPanel.Children.Add(new TextBlock
                    {
                        Text = $"… 另有 {files.Count - 30} 个文件",
                        FontSize = 11,
                        Foreground = _dimBrush,
                    });
                }
                if (files.Count == 0)
                {
                    FiltersListPanel.Children.Add(new TextBlock { Text = "没有发现滤波器预设文件。", Foreground = _dimBrush, FontSize = 12 });
                }
            }
            else
            {
                _filterCount = 0;
                TxtFiltersSummary.Text = "未找到 config\\Filters 文件夹。";
            }

            UpdateApoAshState(_state);
            UpdateHomeApoCard();
        }
        catch (Exception ex)
        {
            TxtConfigMeta.Text = $"扫描配置失败：{ex.Message}";
        }
    }

    // ---------------------------------------------------------------------
    // Navigation and external actions
    // ---------------------------------------------------------------------

    private void NavView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        string tag = (args.SelectedItem as NavigationViewItem)?.Tag as string ?? "home";
        if (Notice != null) Notice.IsOpen = false;
        PageHome.Visibility = tag == "home" ? Visibility.Visible : Visibility.Collapsed;
        PageAudio.Visibility = tag == "audio" ? Visibility.Visible : Visibility.Collapsed;
        PageEq.Visibility = tag == "eq" ? Visibility.Visible : Visibility.Collapsed;
        PageApo.Visibility = tag == "apo" ? Visibility.Visible : Visibility.Collapsed;
        PageAllAsh.Visibility = tag == "all" ? Visibility.Visible : Visibility.Collapsed;
        PageAbout.Visibility = tag == "about" ? Visibility.Visible : Visibility.Collapsed;
        if (tag == "eq" && !_loading && !_busy)
        {
            _ = EqInitializeAsync();
        }
        else if (tag == "apo" && !_loading && !_busy)
        {
            _ = ScanApoAsync();
        }
        else if (tag == "all" && !_loading && !_busy)
        {
            _ = LoadAllAshControlsAsync();
        }
        else if ((tag == "audio" || tag == "home") && !_loading && !_busy && _state != null)
        {
            _ = RefreshFromBackendAsync();
        }
    }

    private void GoAudio_Click(object sender, RoutedEventArgs e) => NavView.SelectedItem = NavAudio;
    private void GoEq_Click(object sender, RoutedEventArgs e) => NavView.SelectedItem = NavEq;

    private async void Refresh_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        _busy = true;
        SetBusyVisual(true);
        try
        {
            bool ok = await EnsureAshReadyAsync();
            UpdateConnectionIndicator(ok);
            await RefreshFromBackendAsync(showSuccessNotice: ok);
        }
        finally
        {
            _busy = false;
            SetBusyVisual(false);
        }
    }

    private void OpenConfigFolder_Click(object sender, RoutedEventArgs e)
    {
        var dir = _configDir ?? Path.Combine(ResolveEqualizerApoInstallDir(), "config");
        if (Directory.Exists(dir))
            Process.Start(new ProcessStartInfo { FileName = "explorer.exe", Arguments = $"\"{dir}\"", UseShellExecute = true });
        else
            ShowNotice("文件夹不存在", dir, InfoBarSeverity.Warning);
    }

    private void OpenFiltersFolder_Click(object sender, RoutedEventArgs e)
    {
        var dir = Path.Combine(_configDir ?? Path.Combine(ResolveEqualizerApoInstallDir(), "config"), "Filters");
        if (Directory.Exists(dir))
            Process.Start(new ProcessStartInfo { FileName = "explorer.exe", Arguments = $"\"{dir}\"", UseShellExecute = true });
        else
            ShowNotice("Filters 文件夹不存在", dir, InfoBarSeverity.Warning);
    }

    private void OpenConfig_Click(object sender, RoutedEventArgs e)
    {
        var path = _configPath ?? Path.Combine(ResolveEqualizerApoInstallDir(), "config", "config.txt");
        if (File.Exists(path))
            Process.Start(new ProcessStartInfo { FileName = "notepad.exe", Arguments = $"\"{path}\"", UseShellExecute = true });
        else
            ShowNotice("配置文件不存在", path, InfoBarSeverity.Warning);
    }

    private void OpenApoEditor_Click(object sender, RoutedEventArgs e)
    {
        var editor = Path.Combine(ResolveEqualizerApoInstallDir(), "Editor.exe");
        if (File.Exists(editor))
            Process.Start(new ProcessStartInfo { FileName = editor, UseShellExecute = true });
        else
            ShowNotice("未找到原始配置编辑器", editor, InfoBarSeverity.Warning);
    }

    private void OpenAsh_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var existing = FindAshWindow();
            if (existing != IntPtr.Zero)
            {
                ShowWindow(existing, 9); // SW_RESTORE
                SetForegroundWindow(existing);
                return;
            }
            if (File.Exists(AshExePath))
                Process.Start(new ProcessStartInfo { FileName = AshExePath, WorkingDirectory = _ashWorkingDirectory, UseShellExecute = true });
            else
                ShowNotice("未找到 ASH Toolset", AshExePath, InfoBarSeverity.Error);
        }
        catch (Exception ex)
        {
            ShowNotice("无法打开 ASH Toolset", ex.Message, InfoBarSeverity.Error);
        }
    }

    private void ShowNotice(string title, string message, InfoBarSeverity severity)
    {
        Notice.Title = title;
        Notice.Message = message;
        Notice.Severity = severity;
        Notice.IsOpen = true;
    }

    // ---------------------------------------------------------------------
    // Parametric Equalizer APO editor (interactive response curve)
    // ---------------------------------------------------------------------

    private string GetConfDir() => _configDir ??= Path.Combine(ResolveEqualizerApoInstallDir(), "config");
    private string EqDirectory => Path.Combine(GetConfDir(), "APO-Studio");
    private string EqFilePath => Path.Combine(EqDirectory, "eq.txt");
    private const string EqIncludeRelative = @"APO-Studio\eq.txt";
    private static readonly System.Text.RegularExpressions.Regex EqFilterLineRegex = new(@"(?mi)^\s*Filter(?:\s+\d+)?\s*:");

    private async Task EqInitializeAsync()
    {
        if (_eqLoaded) { UpdateEqConfigHint(); return; }
        _eqUpdating = true;
        try
        {
            ReloadEqPresetList();
            if (File.Exists(EqFilePath))
            {
                var parsed = EqEngine.Parse(await File.ReadAllTextAsync(EqFilePath));
                _eqBands.Clear();
                _eqBands.AddRange(parsed.Bands);
                _eqPreamp = Math.Clamp(parsed.Preamp, EqEngine.MinPreamp, EqEngine.MaxPreamp);
                EqPresetInfo.Text = $"已读取 {EqFilePath} · {_eqBands.Count} 个频段 · 前级 {_eqPreamp:0.0} dB" +
                                    (parsed.Unsupported.Count > 0 ? $" · 忽略了 {parsed.Unsupported.Count} 个暂不支持的滤波类型" : "");
            }
            else
            {
                _eqBands.Clear();
                _eqPreamp = 0;
                EqPresetInfo.Text = "尚未创建 APO Studio EQ。载入一个参数均衡预设，或直接在曲线上点击添加频段。";
            }
            _eqLoaded = true;
            EqPreampSlider.Value = Math.Clamp(_eqPreamp, EqEngine.MinPreamp, EqEngine.MaxPreamp);
            EqPreampText.Text = $"{_eqPreamp:0.0} dB";
            RebuildEqRows();
            RedrawEqGraph();
            UpdateEqConfigHint();
        }
        catch (Exception ex)
        {
            EqPresetInfo.Text = $"读取 EQ 设置失败：{ex.Message}";
        }
        finally
        {
            _eqUpdating = false;
        }
    }

    private void ReloadEqPresetList()
    {
        var dir = Path.Combine(GetConfDir(), "Filters");
        var presets = new List<EqPresetOption>();
        if (Directory.Exists(dir))
        {
            foreach (var file in Directory.EnumerateFiles(dir, "*.txt").OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
            {
                try
                {
                    string text = File.ReadAllText(file);
                    if (!text.Contains("Filter", StringComparison.OrdinalIgnoreCase)) continue; // skip pure GraphicEQ files
                    if (text.Contains("GraphicEQ:", StringComparison.OrdinalIgnoreCase) &&
                        !EqFilterLineRegex.IsMatch(text)) continue;
                    presets.Add(new EqPresetOption { Name = Path.GetFileNameWithoutExtension(file), FilePath = file });
                }
                catch { }
            }
        }
        _eqPresets = presets;
        EqPresetCombo.ItemsSource = presets;
        EqPresetCombo.SelectedIndex = -1;
        if (presets.Count == 0)
            EqPresetInfo.Text = "config\\Filters 中没有找到可编辑的参数均衡预设。";
    }

    private void EqRefreshPresets_Click(object sender, RoutedEventArgs e)
    {
        ReloadEqPresetList();
        if (_eqPresets.Count > 0)
            EqPresetInfo.Text = $"已刷新参数均衡预设：{_eqPresets.Count} 个（来自 config\\Filters）。";
    }

    private void EqPresetCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (EqPresetInfo == null) return;
        if (EqPresetCombo.SelectedItem is EqPresetOption opt)
            EqPresetInfo.Text = $"已选择预设：{opt.Name}。点击“载入预设”将其载入编辑器；载入不会立即改变系统音频。";
    }

    private void EqLoadPreset_Click(object sender, RoutedEventArgs e)
    {
        if (EqPresetCombo.SelectedItem is not EqPresetOption opt)
        {
            EqPresetInfo.Text = "请先在上方选择一个参数均衡预设。";
            return;
        }
        try
        {
            var parsed = EqEngine.Parse(File.ReadAllText(opt.FilePath));
            if (parsed.Bands.Count == 0)
            {
                EqPresetInfo.Text = "该预设不包含可编辑的 Filter 行（可能是 GraphicEQ 格式）。";
                return;
            }
            _eqBands.Clear();
            _eqBands.AddRange(parsed.Bands);
            _eqPreamp = Math.Clamp(parsed.Preamp, EqEngine.MinPreamp, EqEngine.MaxPreamp);
            _eqUpdating = true;
            EqPreampSlider.Value = _eqPreamp;
            EqPreampText.Text = $"{_eqPreamp:0.0} dB";
            _eqUpdating = false;
            RebuildEqRows();
            RedrawEqGraph();
            UpdateEqConfigHint();
            EqPresetInfo.Text = $"已载入：{opt.Name} · {_eqBands.Count} 个频段 · 前级 {_eqPreamp:0.0} dB" +
                                (parsed.Unsupported.Count > 0 ? $" · 忽略了 {parsed.Unsupported.Count} 个不支持的滤波类型" : "");
        }
        catch (Exception ex)
        {
            EqPresetInfo.Text = $"载入预设失败：{ex.Message}";
        }
    }

    private void EqNew_Click(object sender, RoutedEventArgs e)
    {
        _eqBands.Clear();
        _eqPreamp = 0;
        _eqUpdating = true;
        EqPreampSlider.Value = 0;
        EqPreampText.Text = "0.0 dB";
        _eqUpdating = false;
        EqPresetCombo.SelectedIndex = -1;
        RebuildEqRows();
        RedrawEqGraph();
        EqPresetInfo.Text = "新建空白参数均衡器。点击曲线空白处或“添加频段”开始。";
    }

    private void EqAddBand_Click(object sender, RoutedEventArgs e)
    {
        _eqBands.Add(new EqBand { Enabled = true, Type = "PK", Freq = 1000, Gain = 0, Q = 1.4 });
        RebuildEqRows();
        RedrawEqGraph();
    }

    private void EqClearBands_Click(object sender, RoutedEventArgs e)
    {
        _eqBands.Clear();
        RebuildEqRows();
        RedrawEqGraph();
    }

    private void EqPreampSlider_ValueChanged(object sender, Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
    {
        if (EqPreampText == null) return;
        if (!_eqUpdating)
        {
            _eqPreamp = Math.Round(EqPreampSlider.Value, 2);
        }
        EqPreampText.Text = $"{EqPreampSlider.Value:0.0} dB";
        if (!_eqUpdating) RedrawEqGraph();
    }

    private void RebuildEqRows()
    {
        if (EqBandPanel == null) return;
        _eqRows.Clear();
        EqBandPanel.Children.Clear();
        for (int i = 0; i < _eqBands.Count; i++)
        {
            var band = _eqBands[i];
            var row = new Grid { ColumnSpacing = 8 };
            foreach (double w in new[] { 44.0, 158.0, 118.0, 118.0, 112.0 })
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(w) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var on = new CheckBox
            {
                IsChecked = band.Enabled,
                MinWidth = 0,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
            };
            var typeBox = new ComboBox
            {
                ItemsSource = _eqTypes,
                DisplayMemberPath = "Label",
                SelectedItem = _eqTypes.FirstOrDefault(t => t.Value == band.Type),
                HorizontalAlignment = HorizontalAlignment.Stretch,
            };
            var freqBox = new TextBox { Text = band.Freq.ToString("0.###", CultureInfo.InvariantCulture), HorizontalAlignment = HorizontalAlignment.Stretch };
            var gainBox = new TextBox { Text = band.Gain.ToString("0.###", CultureInfo.InvariantCulture), HorizontalAlignment = HorizontalAlignment.Stretch };
            var qBox = new TextBox { Text = band.Q.ToString("0.###", CultureInfo.InvariantCulture), HorizontalAlignment = HorizontalAlignment.Stretch };
            var del = new Button { Content = "移除", HorizontalAlignment = HorizontalAlignment.Left };
            del.Click += (s, e) =>
            {
                _eqBands.Remove(band);
                RebuildEqRows();
                RedrawEqGraph();
            };
            on.Click += (s, e) =>
            {
                band.Enabled = on.IsChecked == true;
                RedrawEqGraph();
            };
            typeBox.SelectionChanged += (s, e) =>
            {
                if (_eqUpdating) return;
                if (typeBox.SelectedItem is EqTypeOption t)
                {
                    band.Type = t.Value;
                    if (!EqEngine.SupportsQ(t.Value))
                    {
                        band.Q = EqEngine.ButterworthQ;
                        qBox.Text = band.Q.ToString("0.###", CultureInfo.InvariantCulture);
                    }
                    gainBox.IsEnabled = EqEngine.SupportsGain(t.Value);
                    qBox.IsEnabled = EqEngine.SupportsQ(t.Value);
                    RedrawEqGraph();
                }
            };
            freqBox.LostFocus += (s, e) => ApplyEqBandText(band, freqBox, gainBox, qBox, false);
            gainBox.LostFocus += (s, e) => ApplyEqBandText(band, freqBox, gainBox, qBox, true);
            qBox.LostFocus += (s, e) => ApplyEqBandText(band, freqBox, gainBox, qBox, true);
            gainBox.IsEnabled = EqEngine.SupportsGain(band.Type);
            qBox.IsEnabled = EqEngine.SupportsQ(band.Type);
            ToolTipService.SetToolTip(on, "启用 / 禁用这个频段（写入配置时为 ON / OFF）。");
            ToolTipService.SetToolTip(freqBox, "中心/转折频率，范围 20–20000 Hz。拖动画布上的圆点也可以调整。");
            ToolTipService.SetToolTip(gainBox, "该频段的增益（dB），范围 −24 到 +24；只对 PK、LS、HS 有效。");
            ToolTipService.SetToolTip(qBox, "Q 值（品质因数 / 斜率）。越大影响带宽越窄。LP / HP 为固定 Butterworth Q≈0.707，不可调；LPQ / HPQ 才可调 Q。");
            ToolTipService.SetToolTip(typeBox, "PK 峰值；LS / HS 低架 / 高架；LP / HP 固定 12 dB/oct 低通 / 高通；LPQ / HPQ 可调 Q 的谐振低通 / 高通；NO 陷波；BP 带通；AP 全通。");
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(on, $"频段 {i + 1} 启用");
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(typeBox, $"频段 {i + 1} 类型");
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(freqBox, $"频段 {i + 1} 频率");
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(gainBox, $"频段 {i + 1} 增益");
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(qBox, $"频段 {i + 1} Q 值");
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(del, $"移除频段 {i + 1}");
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetHelpText(freqBox, "中心频率，20–20000 Hz。也可直接拖动曲线上的圆点。");
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetHelpText(gainBox, "增益，−24 到 +24 dB；只对 PK、LS、HS 有效。");
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetHelpText(qBox, "Q 值 / 品质因数：越大带宽越窄。LP / HP 固定为 0.707，不可调。");

            Grid.SetColumn(on, 0); row.Children.Add(on);
            Grid.SetColumn(typeBox, 1); row.Children.Add(typeBox);
            Grid.SetColumn(freqBox, 2); row.Children.Add(freqBox);
            Grid.SetColumn(gainBox, 3); row.Children.Add(gainBox);
            Grid.SetColumn(qBox, 4); row.Children.Add(qBox);
            Grid.SetColumn(del, 5); row.Children.Add(del);

            var border = new Border
            {
                Background = _cardBrush,
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(8, 6, 8, 6),
                Child = row,
            };
            EqBandPanel.Children.Add(border);
            _eqRows.Add(new EqBandRowRefs { Enabled = on, Type = typeBox, Freq = freqBox, Gain = gainBox, Q = qBox });
        }
        if (EqBandEmptyHint != null)
            EqBandEmptyHint.Visibility = _eqBands.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ApplyEqBandText(EqBand band, TextBox freqBox, TextBox gainBox, TextBox qBox, bool gainOrQ)
    {
        if (_eqUpdating) return;
        bool changed = false;
        if (double.TryParse(freqBox.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var f))
        {
            f = Math.Clamp(f, EqEngine.MinFreq, EqEngine.MaxFreq);
            if (Math.Abs(f - band.Freq) > 1e-9) changed = true;
            band.Freq = f;
            freqBox.Text = f.ToString("0.###", CultureInfo.InvariantCulture);
        }
        else freqBox.Text = band.Freq.ToString("0.###", CultureInfo.InvariantCulture);

        if (EqEngine.SupportsGain(band.Type))
        {
            if (double.TryParse(gainBox.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var g))
            {
                g = Math.Clamp(g, EqEngine.MinGain, EqEngine.MaxGain);
                if (Math.Abs(g - band.Gain) > 1e-9) changed = true;
                band.Gain = g;
                gainBox.Text = g.ToString("0.###", CultureInfo.InvariantCulture);
            }
            else gainBox.Text = band.Gain.ToString("0.###", CultureInfo.InvariantCulture);
        }

        if (!EqEngine.SupportsQ(band.Type))
        {
            band.Q = EqEngine.ButterworthQ;
            qBox.Text = band.Q.ToString("0.###", CultureInfo.InvariantCulture);
        }
        else if (double.TryParse(qBox.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var q))
        {
            q = Math.Clamp(q, EqEngine.MinQ, EqEngine.MaxQ);
            if (Math.Abs(q - band.Q) > 1e-9) changed = true;
            band.Q = q;
            qBox.Text = q.ToString("0.###", CultureInfo.InvariantCulture);
        }
        else qBox.Text = band.Q.ToString("0.###", CultureInfo.InvariantCulture);
        if (changed) RedrawEqGraph();
    }

    private double EqPlotWidth => Math.Max(1.0, EqCanvas.ActualWidth - EqPlotLeft - EqPlotRight);
    private double EqPlotHeight => Math.Max(1.0, EqCanvas.ActualHeight - EqPlotTop - EqPlotBottom);
    private double EqXOf(double freq) => EqPlotLeft + (Math.Log10(Math.Clamp(freq, EqEngine.MinFreq, EqEngine.MaxFreq)) - Math.Log10(EqEngine.MinFreq)) /
        (Math.Log10(EqEngine.MaxFreq) - Math.Log10(EqEngine.MinFreq)) * EqPlotWidth;
    private double EqYOf(double db) => EqPlotTop + (EqDbMax - Math.Clamp(db, EqDbMin, EqDbMax)) / (EqDbMax - EqDbMin) * EqPlotHeight;
    private double EqFreqAt(double x) => Math.Pow(10, Math.Log10(EqEngine.MinFreq) + Math.Clamp((x - EqPlotLeft) / EqPlotWidth, 0, 1) *
        (Math.Log10(EqEngine.MaxFreq) - Math.Log10(EqEngine.MinFreq)));
    private double EqDbAt(double y) => EqDbMax - Math.Clamp((y - EqPlotTop) / EqPlotHeight, 0, 1) * (EqDbMax - EqDbMin);

    private void EqCanvas_SizeChanged(object sender, SizeChangedEventArgs e) => RedrawEqGraph();

    private void RedrawEqGraph()
    {
        if (EqCanvas == null) return;
        EqCanvas.Children.Clear();
        _eqNodes.Clear();
        double W = EqCanvas.ActualWidth, H = EqCanvas.ActualHeight;
        if (W < 80 || H < 80) return;
        double pw = EqPlotWidth, ph = EqPlotHeight;

        // horizontal dB grid
        for (double db = EqDbMin; db <= EqDbMax + 0.01; db += 6)
        {
            double y = EqYOf(db);
            EqCanvas.Children.Add(new Microsoft.UI.Xaml.Shapes.Line
            {
                X1 = EqPlotLeft, X2 = EqPlotLeft + pw, Y1 = y, Y2 = y,
                Stroke = Math.Abs(db) < 0.01 ? _eqZeroBrush : _eqGridBrush,
                StrokeThickness = Math.Abs(db) < 0.01 ? 1.4 : 1.0,
            });
            if (Math.Abs(db % 12) < 0.01)
            {
                var lbl = new TextBlock
                {
                    Text = db == 0 ? "0" : db.ToString("+0;-0", CultureInfo.InvariantCulture),
                    FontSize = 10.5, Foreground = _dimBrush, Width = 38, TextAlignment = TextAlignment.Right,
                };
                Canvas.SetLeft(lbl, EqPlotLeft - 48);
                Canvas.SetTop(lbl, y - 9);
                EqCanvas.Children.Add(lbl);
            }
        }

        // log frequency grid
        var freqTicks = new (double Freq, string Text)[]
        {
            (20, "20"), (30, "30"), (50, "50"), (100, "100"), (200, "200"), (300, "300"),
            (500, "500"), (1000, "1k"), (2000, "2k"), (3000, "3k"), (5000, "5k"),
            (10000, "10k"), (20000, "20k"),
        };
        foreach (var (f, txt) in freqTicks)
        {
            double x = EqXOf(f);
            EqCanvas.Children.Add(new Microsoft.UI.Xaml.Shapes.Line
            {
                X1 = x, X2 = x, Y1 = EqPlotTop, Y2 = EqPlotTop + ph, Stroke = _eqGridBrush, StrokeThickness = 1.0,
            });
            var lbl = new TextBlock { Text = txt, FontSize = 10.5, Foreground = _dimBrush, Width = 36, TextAlignment = TextAlignment.Center };
            Canvas.SetLeft(lbl, x - 18);
            Canvas.SetTop(lbl, EqPlotTop + ph + 4);
            EqCanvas.Children.Add(lbl);
        }

        // response curve
        const int steps = 480;
        var seg = new PolyLineSegment();
        for (int i = 0; i <= steps; i++)
        {
            double f = EqEngine.MinFreq * Math.Pow(EqEngine.MaxFreq / EqEngine.MinFreq, (double)i / steps);
            double db = EqEngine.ResponseDb(_eqBands, _eqPreamp, f);
            seg.Points.Add(new Point(EqXOf(f), EqYOf(db)));
        }
        var geo = new PathGeometry();
        var fig = new PathFigure { StartPoint = seg.Points[0], IsClosed = false };
        fig.Segments.Add(seg);
        geo.Figures.Add(fig);
        EqCanvas.Children.Add(new Microsoft.UI.Xaml.Shapes.Path
        {
            Data = geo, Stroke = _eqCurveBrush, StrokeThickness = 2.2, StrokeLineJoin = PenLineJoin.Round,
            Clip = new RectangleGeometry { Rect = new Rect(EqPlotLeft, EqPlotTop, pw, ph) },
        });

        // draggable band nodes
        for (int i = 0; i < _eqBands.Count; i++)
        {
            var b = _eqBands[i];
            if (!b.Enabled) continue;
            double x = EqXOf(b.Freq);
            double y = EqYOf(EqEngine.SupportsGain(b.Type) ? b.Gain : 0);
            var dot = new Microsoft.UI.Xaml.Shapes.Ellipse
            {
                Width = 14, Height = 14, Fill = _eqNodeFill, Stroke = _eqNodeStroke, StrokeThickness = 2,
            };
            Canvas.SetLeft(dot, x - 7);
            Canvas.SetTop(dot, y - 7);
            var tip = $"{b.Type} · {b.Freq:0} Hz" +
                      (EqEngine.SupportsGain(b.Type) ? $" · {b.Gain:+0.0;-0.0} dB" : "") + $" · Q {b.Q:0.00}";
            ToolTipService.SetToolTip(dot, tip + (EqEngine.SupportsGain(b.Type)
                ? "\n拖动此圆点：左右改频率，上下改增益。"
                : "\n拖动此圆点：左右改频率（该类型没有增益）。"));
            EqCanvas.Children.Add(dot);
            _eqNodes.Add((i, x, y));
        }
    }

    private int FindNearestEqNode(Point p)
    {
        int best = -1;
        double bestD = 20 * 20;
        foreach (var (index, x, y) in _eqNodes)
        {
            double d = (p.X - x) * (p.X - x) + (p.Y - y) * (p.Y - y);
            if (d < bestD) { bestD = d; best = index; }
        }
        return best;
    }

    private void EqCanvas_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        var point = e.GetCurrentPoint(EqCanvas);
        if (!point.Properties.IsLeftButtonPressed) return;
        Point p = point.Position;
        int hit = FindNearestEqNode(p);
        if (hit < 0)
        {
            if (p.X < EqPlotLeft || p.X > EqPlotLeft + EqPlotWidth || p.Y < EqPlotTop || p.Y > EqPlotTop + EqPlotHeight) return;
            double freq = Math.Round(EqFreqAt(p.X), 1);
            double gain = Math.Round(Math.Clamp(EqDbAt(p.Y), EqEngine.MinGain, EqEngine.MaxGain), 1);
            _eqBands.Add(new EqBand { Enabled = true, Type = "PK", Freq = freq, Gain = gain, Q = 1.4 });
            hit = _eqBands.Count - 1;
            RebuildEqRows();
            RedrawEqGraph();
            EqPresetInfo.Text = $"已在 {freq:0} Hz / {gain:+0.0;-0.0} dB 添加一个峰值频段，继续拖动即可调整。";
        }
        _eqDragging = true;
        _eqDragIndex = hit;
        EqCanvas.CapturePointer(e.Pointer);
        e.Handled = true;
    }

    private void EqCanvas_PointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (!_eqDragging || _eqDragIndex < 0 || _eqDragIndex >= _eqBands.Count) return;
        var p = e.GetCurrentPoint(EqCanvas).Position;
        var b = _eqBands[_eqDragIndex];
        b.Freq = Math.Clamp(Math.Round(EqFreqAt(p.X), 1), EqEngine.MinFreq, EqEngine.MaxFreq);
        if (EqEngine.SupportsGain(b.Type))
            b.Gain = Math.Clamp(Math.Round(EqDbAt(p.Y), 1), EqEngine.MinGain, EqEngine.MaxGain);
        if (_eqDragIndex < _eqRows.Count)
        {
            var r = _eqRows[_eqDragIndex];
            r.Freq.Text = b.Freq.ToString("0.###", CultureInfo.InvariantCulture);
            r.Gain.Text = b.Gain.ToString("0.###", CultureInfo.InvariantCulture);
        }
        EqPresetInfo.Text = $"正在调整频段 {_eqDragIndex + 1}：{b.Freq:0.#} Hz" +
            (EqEngine.SupportsGain(b.Type) ? $" · {b.Gain:+0.0;-0.0} dB" : "") + $" · Q {b.Q:0.00}";
        _eqUpdating = true;
        RedrawEqGraph();
        _eqUpdating = false;
        e.Handled = true;
    }

    private void EqCanvas_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (_eqDragging)
        {
            _eqDragging = false;
            _eqDragIndex = -1;
            EqCanvas.ReleasePointerCapture(e.Pointer);
        }
    }

    private void EqCanvas_PointerCanceled(object sender, PointerRoutedEventArgs e)
    {
        _eqDragging = false;
        _eqDragIndex = -1;
    }

    private void EqCanvas_PointerCaptureLost(object sender, PointerRoutedEventArgs e)
    {
        _eqDragging = false;
        _eqDragIndex = -1;
    }

    private void UpdateEqConfigHint()
    {
        try
        {
            var cfg = Path.Combine(GetConfDir(), "config.txt");
            bool include = false;
            if (File.Exists(cfg))
            {
                foreach (var line in File.ReadAllLines(cfg))
                {
                    string t = line.Trim();
                    if (t.StartsWith("Include:", StringComparison.OrdinalIgnoreCase) &&
                        (t.Contains("APO-Studio\\eq.txt", StringComparison.OrdinalIgnoreCase) ||
                         t.Contains("APO-Studio/eq.txt", StringComparison.OrdinalIgnoreCase)))
                        include = true;
                }
            }
            EqConfigHint.Text = include
                ? "config.txt 当前已包含 Include: APO-Studio\\eq.txt。修改频段后点击“应用并启用”即可更新。"
                : "config.txt 当前不包含 APO Studio EQ 的 Include。点击“应用并启用”写入并启用。";
        }
        catch (Exception ex)
        {
            EqConfigHint.Text = $"读取 config.txt 失败：{ex.Message}";
        }
    }

    private async Task BackupEqConfigAsync()
    {
        Directory.CreateDirectory(EqDirectory);
        var backupDir = Path.Combine(EqDirectory, "backup");
        Directory.CreateDirectory(backupDir);
        var cfg = Path.Combine(GetConfDir(), "config.txt");
        if (File.Exists(cfg))
        {
            var backup = Path.Combine(backupDir, "config." + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".txt");
            File.Copy(cfg, backup, overwrite: true);
        }
        await Task.CompletedTask;
    }

    private async Task WriteEqFileAndIncludeAsync(bool removeInclude)
    {
        Directory.CreateDirectory(EqDirectory);
        await BackupEqConfigAsync();
        var cfg = Path.Combine(GetConfDir(), "config.txt");
        var lines = File.Exists(cfg) ? File.ReadAllText(cfg).Replace("\r\n", "\n").Split('\n').ToList() : new List<string>();
        string includeLine = "Include: " + EqIncludeRelative;
        var kept = new List<string>();
        foreach (var line in lines)
        {
            var t = line.Trim();
            bool isOurs = t.StartsWith("Include:", StringComparison.OrdinalIgnoreCase) &&
                          (t.Contains("APO-Studio\\eq.txt", StringComparison.OrdinalIgnoreCase) ||
                           t.Contains("APO-Studio/eq.txt", StringComparison.OrdinalIgnoreCase));
            if (isOurs) continue;
            kept.Add(line);
        }
        if (!removeInclude)
        {
            await File.WriteAllTextAsync(EqFilePath, EqEngine.Format(_eqPreamp, _eqBands), new UTF8Encoding(false));
            kept.Add(includeLine);
        }
        while (kept.Count > 0 && string.IsNullOrWhiteSpace(kept[^1])) kept.RemoveAt(kept.Count - 1);
        await File.WriteAllTextAsync(cfg, string.Join("\r\n", kept) + "\r\n", new UTF8Encoding(false));
        UpdateEqConfigHint();
    }

    private async void EqApply_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        _busy = true;
        EqApplyButton.IsEnabled = false;
        try
        {
            await WriteEqFileAndIncludeAsync(removeInclude: false);
            EqApplyStatus.Text = $"已写入并启用：{EqFilePath}（{_eqBands.Count} 个频段，前级 {_eqPreamp:0.0} dB）· {DateTime.Now:HH:mm:ss}。config.txt 已备份。";
            ShowNotice("均衡器已写入", "APO Studio EQ 已写入并包含在 Equalizer APO 的 config.txt 中。", InfoBarSeverity.Success);
            await ScanApoAsync();
        }
        catch (Exception ex)
        {
            EqApplyStatus.Text = $"写入失败：{ex.Message}";
            ShowNotice("均衡器写入失败", ex.Message, InfoBarSeverity.Error);
        }
        finally
        {
            EqApplyButton.IsEnabled = true;
            _busy = false;
        }
    }

    private async void EqDisable_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        _busy = true;
        EqApplyButton.IsEnabled = false;
        try
        {
            await WriteEqFileAndIncludeAsync(removeInclude: true);
            EqApplyStatus.Text = $"已从 config.txt 移除 APO Studio EQ 的 Include（eq 文件仍保留）。{DateTime.Now:HH:mm:ss}";
            ShowNotice("已停用 APO Studio EQ", "已从 config.txt 中移除 APO-Studio\\eq.txt 的 Include。", InfoBarSeverity.Informational);
            await ScanApoAsync();
        }
        catch (Exception ex)
        {
            EqApplyStatus.Text = $"停用失败：{ex.Message}";
        }
        finally
        {
            EqApplyButton.IsEnabled = true;
            _busy = false;
        }
    }

    private void EqOpenFile_Click(object sender, RoutedEventArgs e)
    {
        if (File.Exists(EqFilePath))
            Process.Start(new ProcessStartInfo { FileName = "notepad.exe", Arguments = $"\"{EqFilePath}\"", UseShellExecute = true });
        else
            ShowNotice("eq 文件尚未生成", EqFilePath, InfoBarSeverity.Warning);
    }

    // ---------------------------------------------------------------------
    // Generic "all ASH controls" page
    // ---------------------------------------------------------------------

    private static bool IsOptionKind(string kind) => kind is "combo" or "listbox" or "radio";

    private static string ValueText(JsonElement v)
    {
        return v.ValueKind switch
        {
            JsonValueKind.String => v.GetString() ?? "",
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            JsonValueKind.Number => v.GetRawText(),
            JsonValueKind.Null or JsonValueKind.Undefined => "",
            _ => v.ToString(),
        };
    }

    private Dictionary<string, string> GetControlLabels()
    {
        if (_controlLabels != null) return _controlLabels;
        try
        {
            var path = Path.Combine(AppContext.BaseDirectory, "control_labels.json");
            if (File.Exists(path))
                _controlLabels = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path)) ?? new();
        }
        catch { }
        _controlLabels ??= new();
        return _controlLabels;
    }

    private static Dictionary<string, string> GetLabelOverrides()
    {
        if (_controlLabelOverrides != null) return _controlLabelOverrides;
        try
        {
            var path = Path.Combine(AppContext.BaseDirectory, "control_label_overrides.json");
            if (File.Exists(path))
                _controlLabelOverrides = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path)) ?? new();
        }
        catch { }
        _controlLabelOverrides ??= new();
        return _controlLabelOverrides;
    }

    private string FriendlyLabel(ControlInfo c)
    {
        if (GetLabelOverrides().TryGetValue(c.Tag, out var over) && !string.IsNullOrWhiteSpace(over))
            return over.Trim().TrimEnd('：', ':');
        string? label = string.IsNullOrWhiteSpace(c.Label) ? null : c.Label.Trim();
        // These captions are generic in ASH ("Enable" / "M"); the curated map
        // below is descriptive ("前置左 · 静音" etc.).
        if (label is "启用" or "M" or "开启") label = null;
        if (label == null && GetControlLabels().TryGetValue(c.Tag, out var friendly) && !string.IsNullOrWhiteSpace(friendly))
            label = friendly.Trim();
        if (string.IsNullOrWhiteSpace(label)) label = c.Tag;
        return label.TrimEnd('：', ':');
    }

    private static AshGroupCatalog GetAshCatalog()
    {
        if (_ashCatalog != null) return _ashCatalog;
        try
        {
            var path = Path.Combine(AppContext.BaseDirectory, "ash_groups.json");
            if (File.Exists(path))
                _ashCatalog = JsonSerializer.Deserialize<AshGroupCatalog>(File.ReadAllText(path)) ?? new AshGroupCatalog();
        }
        catch { }
        _ashCatalog ??= new AshGroupCatalog();
        return _ashCatalog;
    }

    private string GroupFor(ControlInfo c)
    {
        foreach (var group in GetAshCatalog().Groups)
            if (group.Items.Contains(c.Tag)) return group.Name;
        return "其他控制";
    }

    private static string KindGroupOf(ControlInfo c) => c.Kind switch
    {
        "checkbox" => "checkbox",
        "combo" or "listbox" or "radio" => "choice",
        "number" or "slider" or "text" => "value",
        "button" => "button",
        _ => "other",
    };

    private static bool MatchesKind(string group, string filter) => filter == "all" || group == filter;

    private static HashSet<string> HiddenAshTags()
    {
        var hidden = new HashSet<string>(StringComparer.Ordinal);
        foreach (var t in GetAshCatalog().Hidden) hidden.Add(t);
        return hidden;
    }

    private sealed class AshGroupDef
    {
        [JsonPropertyName("name")] public string Name { get; set; } = "";
        [JsonPropertyName("icon")] public string Icon { get; set; } = "";
        [JsonPropertyName("description")] public string Description { get; set; } = "";
        [JsonPropertyName("items")] public List<string> Items { get; set; } = new();
    }

    private sealed class AshGroupCatalog
    {
        [JsonPropertyName("hidden")] public List<string> Hidden { get; set; } = new();
        [JsonPropertyName("groups")] public List<AshGroupDef> Groups { get; set; } = new();
    }

    private async void ReloadAllControls_Click(object sender, RoutedEventArgs e)
    {
        await LoadAllAshControlsAsync(showNotice: true);
    }

    private async void AllSearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_allControlsLoaded || _buildingAllControls) return;
        _allSearchCts?.Cancel();
        var cts = new CancellationTokenSource();
        _allSearchCts = cts;
        try { await Task.Delay(180, cts.Token); }
        catch (OperationCanceledException) { return; }
        if (_allControlsLoaded) RenderAllAshControls();
    }

    private async Task LoadAllAshControlsAsync(bool showNotice = false)
    {
        if (_buildingAllControls) return;
        _buildingAllControls = true;
        AllRing.IsActive = true;
        try
        {
            TxtAllCount.Text = "正在读取 ASH 控件列表…";
            var response = await AshApi.GetControlsAsync(800);
            var hidden = HiddenAshTags();
            var controls = response.Controls
                .Where(c => !string.IsNullOrWhiteSpace(c.Tag)
                            && !c.Tag.StartsWith("dpge_", StringComparison.Ordinal)
                            && !hidden.Contains(c.Tag))
                .ToList();
            var tags = controls.Where(c => IsOptionKind(c.Kind)).Select(c => c.Tag).Distinct().ToList();
            var options = new Dictionary<string, List<OptionItem>>();
            for (int i = 0; i < tags.Count; i++)
            {
                try
                {
                    var o = await AshApi.GetOptionsAsync(tags[i], limit: 3000);
                    if (o.Ok) options[tags[i]] = o.Options;
                }
                catch { }
                if (i % 8 == 0 || i == tags.Count - 1)
                    TxtAllCount.Text = $"正在读取下拉选项 {i + 1}/{tags.Count}…";
            }
            _allControls = controls;
            _allOptions = options;
            _allControlsLoaded = true;
            _buildingAllControls = false;
            RenderAllAshControls();
            if (showNotice) ShowNotice("已刷新", $"ASH 的 {controls.Count} 个控件已重新读取。", InfoBarSeverity.Success);
        }
        catch (Exception ex)
        {
            ShowNotice("读取全部控件失败", ex.Message, InfoBarSeverity.Error);
            TxtAllCount.Text = "读取失败。";
        }
        finally
        {
            _buildingAllControls = false;
            AllRing.IsActive = false;
        }
    }

    private void AllKindFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_allControlsLoaded || _buildingAllControls || AllAshPanel == null) return;
        RenderAllAshControls();
    }

    private void RenderAllAshControls()
    {
        bool previous = _buildingAllControls;
        _buildingAllControls = true;
        try
        {
            AllAshPanel.Children.Clear();
            string term = (AllSearchBox.Text ?? "").Trim();
            string kindFilter = (AllKindFilter.SelectedItem as ComboBoxItem)?.Tag as string ?? "all";
            bool filtering = term.Length > 0 || kindFilter != "all";
            IEnumerable<ControlInfo> query = _allControls.Where(c => MatchesKind(KindGroupOf(c), kindFilter));
            if (term.Length > 0)
            {
                query = query.Where(c => FriendlyLabel(c).Contains(term, StringComparison.OrdinalIgnoreCase)
                    || c.Tag.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || HelpFor(c.Tag, FriendlyLabel(c)).Contains(term, StringComparison.OrdinalIgnoreCase));
            }
            var filtered = query.ToList();
            var defs = GetAshCatalog().Groups;
            var groupIndex = defs.Select((d, i) => (d.Name, i)).ToDictionary(p => p.Name, p => p.i);
            var groups = filtered.GroupBy(GroupFor)
                .OrderBy(g => groupIndex.GetValueOrDefault(g.Key, 999)).ToList();
            TxtAllCount.Text = $"{_allControls.Count} 个可用控件 · {defs.Count} 个功能组" +
                (filtering ? $" · 当前显示 {filtered.Count} 项" : " · 点击分组展开") + " · 修改即时生效";

            foreach (var group in groups)
            {
                var def = defs.FirstOrDefault(d => d.Name == group.Key);
                var order = def?.Items.Select((tag, i) => (tag, i)).ToDictionary(p => p.tag, p => p.i)
                            ?? new Dictionary<string, int>();
                var items = group.OrderBy(c => order.GetValueOrDefault(c.Tag, int.MaxValue))
                    .ThenBy(c => c.Tag).ToList();
                AllAshPanel.Children.Add(BuildAshGroupExpander(def, group.Key, items, filtering));
            }
            if (groups.Count == 0)
            {
                AllAshPanel.Children.Add(new TextBlock
                {
                    Text = "没有符合筛选条件的控件。可尝试其他关键词或切换类型。",
                    Foreground = _dimBrush,
                    Margin = new Thickness(4, 10, 4, 10),
                });
            }
        }
        finally
        {
            _buildingAllControls = previous;
        }
    }

    private FrameworkElement BuildAshGroupExpander(AshGroupDef? def, string name, List<ControlInfo> items, bool expand)
    {
        var header = new Grid { ColumnSpacing = 12, Margin = new Thickness(0, 2, 0, 2) };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var iconBox = new Border
        {
            Width = 34, Height = 34, CornerRadius = new CornerRadius(8),
            Background = new SolidColorBrush(Color.FromArgb(24, 255, 255, 255)),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new FontIcon
            {
                Glyph = string.IsNullOrWhiteSpace(def?.Icon) ? "\uE9F5" : def!.Icon,
                FontSize = 15,
                Foreground = _eqCurveBrush,
            },
        };
        header.Children.Add(iconBox);

        var titles = new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
        titles.Children.Add(new TextBlock
        {
            Text = name, FontSize = 15, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            TextWrapping = TextWrapping.Wrap,
        });
        titles.Children.Add(new TextBlock
        {
            Text = string.IsNullOrWhiteSpace(def?.Description) ? "ASH 新增或尚未归类的控件。" : def!.Description,
            FontSize = 12, Foreground = _dimBrush, TextWrapping = TextWrapping.Wrap,
        });
        Grid.SetColumn(titles, 1);
        header.Children.Add(titles);

        var count = new Border
        {
            Background = _ashRowBrush,
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(9, 3, 9, 3),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock { Text = $"{items.Count} 项", FontSize = 12, Foreground = _dimBrush },
        };
        Grid.SetColumn(count, 2);
        header.Children.Add(count);

        var grid = new Grid { ColumnSpacing = 8, RowSpacing = 8, Margin = new Thickness(0, 4, 0, 4) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        for (int r = 0; r < (items.Count + 1) / 2; r++)
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        for (int i = 0; i < items.Count; i++)
        {
            var cell = BuildGenericControlRow(items[i]);
            Grid.SetRow(cell, i / 2);
            Grid.SetColumn(cell, i % 2);
            grid.Children.Add(cell);
        }
        var expander = new Expander
        {
            Header = header,
            Content = grid,
            IsExpanded = expand,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
        };
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(expander, $"{name}，{items.Count} 项");
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(header, name);
        return expander;
    }

    private FrameworkElement BuildGenericControlRow(ControlInfo c)
    {
        string tag = c.Tag;
        string labelText = FriendlyLabel(c);
        string help = HelpFor(tag, labelText);
        if (c.Kind == "button")
        {
            var button = new Button
            {
                Content = labelText,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                MinHeight = 38,
                Padding = new Thickness(10, 5, 10, 5),
            };
            button.Click += async (s, e) => await GenericButtonClickAsync(c);
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(button, labelText);
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetHelpText(button, help);
            ToolTipService.SetToolTip(button, MakeHelpTip(help));
            return new Border
            {
                Background = _ashRowBrush, BorderBrush = _ashRowStroke, BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6), Padding = new Thickness(5), Child = button,
            };
        }

        var row = new Grid { ColumnSpacing = 10 };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var label = new TextBlock
        {
            Text = labelText, FontSize = 13, TextWrapping = TextWrapping.Wrap, MaxLines = 2,
            TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        ToolTipService.SetToolTip(label, MakeHelpTip(help));
        row.Children.Add(label);

        FrameworkElement editor;
        string kind = c.Kind;
        switch (kind)
        {
            case "checkbox":
            {
                var cb = new CheckBox
                {
                    IsChecked = c.Value.ValueKind == JsonValueKind.True,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Center,
                    MinWidth = 0,
                };
                cb.Click += async (s, e) =>
                {
                    if (_buildingAllControls || _busy) return;
                    bool desired = ((CheckBox)s).IsChecked == true;
                    bool ok = await GenericSetControlAsync(tag, desired);
                    if (!ok)
                    {
                        bool was = _buildingAllControls;
                        _buildingAllControls = true;
                        try { cb.IsChecked = !desired; }
                        finally { _buildingAllControls = was; }
                    }
                };
                editor = cb;
                break;
            }
            case "combo":
            case "listbox":
            case "radio":
            {
                var opts = _allOptions.TryGetValue(tag, out var lst) ? lst : new List<OptionItem>();
                string current = ValueText(c.Value);
                OptionItem? match = opts.FirstOrDefault(o => o.Value == current)
                    ?? opts.FirstOrDefault(o => o.Label == ValueText(c.DisplayValue));
                OptionItem? lastGood = match;
                var box = new ComboBox
                {
                    ItemsSource = opts,
                    DisplayMemberPath = "Label",
                    SelectedItem = match,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Width = 205,
                    MaxDropDownHeight = 320,
                };
                box.SelectionChanged += async (s, e) =>
                {
                    if (_buildingAllControls || _busy) return;
                    if (box.SelectedItem is not OptionItem it || ReferenceEquals(it, lastGood)) return;
                    bool ok = await GenericSetControlAsync(tag, it.Value);
                    if (ok) lastGood = it;
                    else
                    {
                        bool was = _buildingAllControls;
                        _buildingAllControls = true;
                        try { box.SelectedItem = lastGood; }
                        finally { _buildingAllControls = was; }
                    }
                };
                editor = box;
                break;
            }
            case "number":
            case "slider":
            case "text":
            {
                bool isText = kind == "text";
                var tb = new TextBox
                {
                    Text = ValueText(c.Value),
                    Width = isText ? 205 : 150,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    TextAlignment = isText ? TextAlignment.Left : TextAlignment.Right,
                };
                tb.LostFocus += async (s, e) =>
                {
                    if (_buildingAllControls || _busy) return;
                    string text = tb.Text;
                    if (isText)
                    {
                        if (text != ValueText(c.Value))
                        {
                            bool ok = await GenericSetControlAsync(tag, text);
                            if (!ok) tb.Text = ValueText(c.Value);
                        }
                    }
                    else if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var num))
                    {
                        double old = c.Value.ValueKind == JsonValueKind.Number && c.Value.TryGetDouble(out var oldValue) ? oldValue : double.NaN;
                        if (Math.Abs(num - old) > 1e-9)
                        {
                            bool ok = await GenericSetControlAsync(tag, num);
                            if (!ok) tb.Text = ValueText(c.Value);
                        }
                        else tb.Text = old.ToString("0.######", CultureInfo.InvariantCulture);
                    }
                    else
                    {
                        ShowNotice("无效数值", $"{labelText} 需要一个数字。", InfoBarSeverity.Warning);
                        tb.Text = ValueText(c.Value);
                    }
                };
                editor = tb;
                break;
            }
            default:
                editor = new TextBlock { Text = ValueText(c.Value), Foreground = _bodyBrush, VerticalAlignment = VerticalAlignment.Center };
                break;
        }

        Grid.SetColumn(editor, 1);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(editor, labelText);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetHelpText(editor, help);
        ToolTipService.SetToolTip(editor, MakeHelpTip(help));
        row.Children.Add(editor);
        return new Border
        {
            Background = _ashRowBrush, BorderBrush = _ashRowStroke, BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6), Padding = new Thickness(12, 8, 12, 8), Child = row,
        };
    }

    private async Task<bool> GenericSetControlAsync(string tag, object? value)
    {
        if (_busy) return false;
        _busy = true;
        SetBusyVisual(true);
        AllRing.IsActive = true;
        bool ok = false;
        try
        {
            var result = await AshApi.SetControlAsync(tag, value);
            if (result.Ok)
            {
                ok = true;
                var item = _allControls.FirstOrDefault(c => c.Tag == tag);
                if (item != null && result.NewValue.ValueKind != JsonValueKind.Undefined)
                    item.Value = result.NewValue.Clone();
                ShowNotice("已更新", $"{FriendlyLabel(item ?? new ControlInfo { Tag = tag })} 已更新。", InfoBarSeverity.Success);
            }
            else
                ShowNotice("操作未完成", result.Error ?? "ASH Toolset 返回了错误。", InfoBarSeverity.Error);
        }
        catch (Exception ex)
        {
            ShowNotice("无法更新设置", ex.Message, InfoBarSeverity.Error);
        }
        finally
        {
            _busy = false;
            SetBusyVisual(false);
            AllRing.IsActive = false;
        }
        return ok;
    }

    private bool IsRiskyButton(ControlInfo c)
    {
        string text = (c.Tag + " " + FriendlyLabel(c)).ToLowerInvariant();
        foreach (var word in new[] { "delete", "remove", "reset", "clear", "download", "update", "install", "uninstall",
                                     "stop", "cancel", "exit", "close", "restart", "reboot", "shutdown", "wipe",
                                     "export", "generate", "process", "average",
                                     "删除", "移除", "重置", "清除", "清空", "下载", "更新", "导出", "生成", "处理",
                                     "取消", "停止", "安装", "关闭", "退出", "重启" })
            if (text.Contains(word)) return true;
        return false;
    }

    private async Task GenericButtonClickAsync(ControlInfo c)
    {
        if (_busy) return;
        string label = FriendlyLabel(c);
        if (IsRiskyButton(c))
        {
            try
            {
                var dialog = new ContentDialog
                {
                    XamlRoot = RootGrid.XamlRoot,
                    Title = "调用 ASH 按钮",
                    Content = $"将执行：{label}\n\n{HelpFor(c.Tag, label)}\n\n继续吗？",
                    PrimaryButtonText = "执行",
                    CloseButtonText = "取消",
                    DefaultButton = ContentDialogButton.Close,
                };
                if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
            }
            catch { }
        }
        _busy = true;
        SetBusyVisual(true);
        AllRing.IsActive = true;
        try
        {
            var result = await AshApi.ClickButtonAsync(c.Tag);
            if (result.Ok)
                ShowNotice("已调用按钮", label, InfoBarSeverity.Success);
            else
                ShowNotice("按钮调用失败", result.Error ?? "ASH Toolset 返回了错误。", InfoBarSeverity.Error);
        }
        catch (Exception ex)
        {
            ShowNotice("按钮调用失败", ex.Message, InfoBarSeverity.Error);
        }
        finally
        {
            _busy = false;
            SetBusyVisual(false);
            AllRing.IsActive = false;
        }
    }

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForSystem();

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int maxCount);

    /// <summary>Find the (possibly hidden or minimized) top-level ASH Toolset window.</summary>
    private static IntPtr FindAshWindow()
    {
        var pids = new HashSet<uint>();
        try
        {
            foreach (var p in Process.GetProcessesByName("ash_toolset_zh")) pids.Add((uint)p.Id);
        }
        catch { return IntPtr.Zero; }
        if (pids.Count == 0) return IntPtr.Zero;

        IntPtr found = IntPtr.Zero;
        EnumWindows((hWnd, lParam) =>
        {
            GetWindowThreadProcessId(hWnd, out uint pid);
            if (pids.Contains(pid))
            {
                var sb = new StringBuilder(256);
                GetWindowText(hWnd, sb, sb.Capacity);
                if (sb.ToString() == "ASH Toolset")
                {
                    found = hWnd;
                    return false;
                }
            }
            return true;
        }, IntPtr.Zero);
        return found;
    }

    private void MainWindow_Closed(object sender, WindowEventArgs args)
    {
        // The engine was started hidden by this app -> shut it down with the app.
        if (_startedAsh)
        {
            try
            {
                var h = FindAshWindow();
                if (h != IntPtr.Zero) PostMessage(h, 0x0010, IntPtr.Zero, IntPtr.Zero); // WM_CLOSE
            }
            catch { }
        }
    }
}
