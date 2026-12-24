using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ApoStudio;

public sealed class OptionItem
{
    [JsonPropertyName("value")] public string Value { get; set; } = "";
    [JsonPropertyName("label")] public string Label { get; set; } = "";
    public override string ToString() => Label;
}

public sealed class OptionsResponse
{
    [JsonPropertyName("ok")] public bool Ok { get; set; }
    [JsonPropertyName("error")] public string? Error { get; set; }
    [JsonPropertyName("tag")] public string? Tag { get; set; }
    [JsonPropertyName("current")] public string? Current { get; set; }
    [JsonPropertyName("options")] public List<OptionItem> Options { get; set; } = new();
}

public sealed class ControlResult
{
    [JsonPropertyName("ok")] public bool Ok { get; set; }
    [JsonPropertyName("error")] public string? Error { get; set; }
    [JsonPropertyName("tag")] public string? Tag { get; set; }
    [JsonPropertyName("old_value")] public JsonElement OldValue { get; set; }
    [JsonPropertyName("new_value")] public JsonElement NewValue { get; set; }
    [JsonPropertyName("callback_invoked")] public bool CallbackInvoked { get; set; }
}

public sealed class ActionResponse
{
    [JsonPropertyName("ok")] public bool Ok { get; set; }
    [JsonPropertyName("error")] public string? Error { get; set; }
    [JsonPropertyName("note")] public string? Note { get; set; }
}

public sealed class ControlInfo
{
    [JsonPropertyName("tag")] public string Tag { get; set; } = "";
    [JsonPropertyName("kind")] public string Kind { get; set; } = "";
    [JsonPropertyName("type")] public string Type { get; set; } = "";
    [JsonPropertyName("label")] public string Label { get; set; } = "";
    [JsonPropertyName("value")] public JsonElement Value { get; set; }
    [JsonPropertyName("display_value")] public JsonElement DisplayValue { get; set; }
    [JsonPropertyName("option_count")] public int? OptionCount { get; set; }
}

public sealed class ControlsResponse
{
    [JsonPropertyName("total")] public int Total { get; set; }
    [JsonPropertyName("returned")] public int Returned { get; set; }
    [JsonPropertyName("controls")] public List<ControlInfo> Controls { get; set; } = new();
}

public sealed class AshState
{
    [JsonPropertyName("app")] public AppSection App { get; set; } = new();
    [JsonPropertyName("headphone_correction")] public HeadphoneSection HeadphoneCorrection { get; set; } = new();
    [JsonPropertyName("binaural_simulation")] public BinauralSection BinauralSimulation { get; set; } = new();
    [JsonPropertyName("equalizer_apo_output")] public OutputSection EqualizerApoOutput { get; set; } = new();
    [JsonPropertyName("ui")] public UiSection Ui { get; set; } = new();
}

public sealed class AppSection
{
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("version")] public string Version { get; set; } = "";
    [JsonPropertyName("language")] public string Language { get; set; } = "";
    [JsonPropertyName("mcp_running")] public bool McpRunning { get; set; }
    [JsonPropertyName("mcp_endpoint")] public string McpEndpoint { get; set; } = "";
    [JsonPropertyName("mcp_error")] public string? McpError { get; set; }
    [JsonPropertyName("mcp_uptime_seconds")] public double McpUptimeSeconds { get; set; }
    [JsonPropertyName("winui_local_api")] public string? WinuiLocalApi { get; set; }
}

public sealed class HeadphoneSection
{
    [JsonPropertyName("database")] public string Database { get; set; } = "";
    [JsonPropertyName("brand")] public string Brand { get; set; } = "";
    [JsonPropertyName("headphone")] public string Headphone { get; set; } = "";
    [JsonPropertyName("sample")] public string Sample { get; set; } = "";
    [JsonPropertyName("enabled")] public bool Enabled { get; set; }
    [JsonPropertyName("auto_apply_selection")] public bool AutoApplySelection { get; set; }
    [JsonPropertyName("applied_set")] public string AppliedSet { get; set; } = "";
    [JsonPropertyName("current_filter")] public string CurrentFilter { get; set; } = "";
    [JsonPropertyName("target_curve")] public string TargetCurve { get; set; } = "";
    [JsonPropertyName("fir_length")] public int FirLength { get; set; }
    [JsonPropertyName("progress")] public double Progress { get; set; }
}

public sealed class BinauralSection
{
    [JsonPropertyName("acoustic_space")] public string AcousticSpace { get; set; } = "";
    [JsonPropertyName("direct_sound_gain_db")] public double DirectSoundGainDb { get; set; }
    [JsonPropertyName("spatial_resolution")] public string SpatialResolution { get; set; } = "";
    [JsonPropertyName("hrtf_type")] public string HrtfType { get; set; } = "";
    [JsonPropertyName("hrtf_dataset")] public string HrtfDataset { get; set; } = "";
    [JsonPropertyName("hrtf")] public string Hrtf { get; set; } = "";
    [JsonPropertyName("room_target")] public string RoomTarget { get; set; } = "";
    [JsonPropertyName("headphone_compensation")] public string HeadphoneCompensation { get; set; } = "";
    [JsonPropertyName("equal_loudness")] public string EqualLoudness { get; set; } = "";
    [JsonPropertyName("crossover_mode")] public string CrossoverMode { get; set; } = "";
    [JsonPropertyName("crossover_frequency_hz")] public double CrossoverFrequencyHz { get; set; }
    [JsonPropertyName("enabled")] public bool Enabled { get; set; }
    [JsonPropertyName("applied_set")] public string AppliedSet { get; set; } = "";
    [JsonPropertyName("current_set")] public string CurrentSet { get; set; } = "";
    [JsonPropertyName("progress")] public double Progress { get; set; }
    [JsonPropertyName("busy")] public bool? Busy { get; set; }
}

public sealed class OutputSection
{
    [JsonPropertyName("input_channels")] public string InputChannels { get; set; } = "";
    [JsonPropertyName("upmixing_method")] public string UpmixingMethod { get; set; } = "";
    [JsonPropertyName("spatial_resolution")] public string SpatialResolution { get; set; } = "";
    [JsonPropertyName("auto_gain")] public string AutoGain { get; set; } = "";
    [JsonPropertyName("overall_gain_db")] public double OverallGainDb { get; set; }
    [JsonPropertyName("output_wav_sample_rate")] public string OutputWavSampleRate { get; set; } = "";
    [JsonPropertyName("output_wav_bit_depth")] public string OutputWavBitDepth { get; set; } = "";
    [JsonPropertyName("config_folder")] public string ConfigFolder { get; set; } = "";
    [JsonPropertyName("main_export_folder")] public string MainExportFolder { get; set; } = "";
}

public sealed class UiSection
{
    [JsonPropertyName("ui_scale")] public double UiScale { get; set; }
    [JsonPropertyName("active_tab")] public string? ActiveTab { get; set; }
}

/// <summary>HTTP client for the localhost JSON API exposed by ASH Toolset.</summary>
public static class AshApi
{
    public const string BaseUrl = "http://127.0.0.1:8767";
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(6) };
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public static async Task<bool> PingAsync(int timeoutMs = 1500)
    {
        try
        {
            using var cts = new CancellationTokenSource(timeoutMs);
            using var response = await Http.GetAsync(BaseUrl + "/api/ping", cts.Token).ConfigureAwait(false);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public static async Task<AshState> GetStateAsync()
    {
        using var response = await Http.GetAsync(BaseUrl + "/api/state").ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
        return JsonSerializer.Deserialize<AshState>(json, JsonOptions) ?? new AshState();
    }

    public static async Task<OptionsResponse> GetOptionsAsync(string tag, string query = "", int limit = 2000)
    {
        var url = $"{BaseUrl}/api/options?tag={Uri.EscapeDataString(tag)}&query={Uri.EscapeDataString(query)}&limit={limit}";
        using var response = await Http.GetAsync(url).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
        return JsonSerializer.Deserialize<OptionsResponse>(json, JsonOptions) ?? new OptionsResponse();
    }

    public static async Task<ControlResult> SetControlAsync(string tag, object? value)
    {
        var body = JsonSerializer.Serialize(new Dictionary<string, object?> { ["tag"] = tag, ["value"] = value });
        using var content = new StringContent(body, Encoding.UTF8, "application/json");
        using var response = await Http.PostAsync(BaseUrl + "/api/set", content).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
        return JsonSerializer.Deserialize<ControlResult>(json, JsonOptions) ?? new ControlResult();
    }

    public static async Task<ActionResponse> PostActionAsync(string path)
    {
        using var content = new StringContent("{}", Encoding.UTF8, "application/json");
        using var response = await Http.PostAsync(BaseUrl + path, content).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
        return JsonSerializer.Deserialize<ActionResponse>(json, JsonOptions) ?? new ActionResponse();
    }

    public static async Task<ControlsResponse> GetControlsAsync(int limit = 600)
    {
        using var response = await Http.GetAsync($"{BaseUrl}/api/controls?limit={limit}").ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
        return JsonSerializer.Deserialize<ControlsResponse>(json, JsonOptions) ?? new ControlsResponse();
    }

    public static async Task<ActionResponse> ClickButtonAsync(string tag)
    {
        var body = JsonSerializer.Serialize(new Dictionary<string, object?> { ["tag"] = tag });
        using var content = new StringContent(body, Encoding.UTF8, "application/json");
        using var response = await Http.PostAsync(BaseUrl + "/api/click", content).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
        return JsonSerializer.Deserialize<ActionResponse>(json, JsonOptions) ?? new ActionResponse();
    }
}
