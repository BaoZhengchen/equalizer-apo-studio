using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;

namespace ApoStudio;

public sealed class EqBand
{
    public bool Enabled { get; set; } = true;
    public string Type { get; set; } = "PK";
    public double Freq { get; set; } = 1000;
    public double Gain { get; set; }
    public double Q { get; set; } = 1.4;

    public EqBand Clone() => (EqBand)MemberwiseClone();
}

public sealed class EqParseResult
{
    public double Preamp { get; set; }
    public List<EqBand> Bands { get; set; } = new();
    public List<string> Unsupported { get; set; } = new();
}

/// <summary>
/// Equalizer APO parametric-EQ grammar helpers and biquad frequency-response math.
/// Filter syntax follows Equalizer APO's configuration language:
///   Preamp: -6.3 dB
///   Filter: ON PK Fc 1050 Hz Gain 4.5 dB Q 1.400
/// </summary>
public static class EqEngine
{
    public const double SampleRate = 48000.0;
    public const double MinFreq = 20.0;
    public const double MaxFreq = 20000.0;
    public const double MinGain = -24.0;
    public const double MaxGain = 24.0;
    public const double MinQ = 0.1;
    public const double MaxQ = 30.0;
    public const double MinPreamp = -24.0;
    public const double MaxPreamp = 24.0;

    public const double ButterworthQ = 0.7071067811865476;
    public static readonly string[] SupportedTypes = { "PK", "LS", "HS", "LP", "HP", "LPQ", "HPQ", "BP", "NO", "AP" };

    public static bool SupportsGain(string type) => type is "PK" or "LS" or "HS";
    public static bool SupportsQ(string type) => type is not ("LP" or "HP");

    private static readonly Regex PreampRegex = new(
        @"^\s*Preamp\s*:\s*([-+]?(?:\d+(?:\.\d*)?|\.\d+))\s*dB",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex FilterRegex = new(
        @"^\s*Filter(?:\s+\d+)?\s*:\s*(ON|OFF)\s+(\w+)\s+Fc\s+([-+]?(?:\d+(?:\.\d*)?|\.\d+))\s+Hz" +
        @"(?:\s+Gain\s+([-+]?(?:\d+(?:\.\d*)?|\.\d+))\s+dB)?" +
        @"(?:\s+Q\s+([-+]?(?:\d+(?:\.\d*)?|\.\d+)))?",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static EqParseResult Parse(string text)
    {
        var result = new EqParseResult();
        foreach (var raw in text.Replace("\r\n", "\n").Split('\n'))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue;

            var pm = PreampRegex.Match(line);
            if (pm.Success)
            {
                if (double.TryParse(pm.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var p))
                    result.Preamp = Math.Clamp(p, MinPreamp, MaxPreamp);
                continue;
            }

            if (!line.StartsWith("Filter", StringComparison.OrdinalIgnoreCase)) continue;

            var fm = FilterRegex.Match(line);
            if (!fm.Success)
            {
                result.Unsupported.Add(line);
                continue;
            }
            string rawType = fm.Groups[2].Value.ToUpperInvariant();
            string type = rawType == "PEQ" ? "PK" : rawType;
            if (!SupportedTypes.Contains(type))
            {
                result.Unsupported.Add(line);
                continue;
            }
            double.TryParse(fm.Groups[3].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var freq);
            double gain = 0.0;
            if (fm.Groups[4].Success)
                double.TryParse(fm.Groups[4].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out gain);
            double q = type == "PK" ? 1.4 : ButterworthQ;
            if (fm.Groups[5].Success && SupportsQ(type)
                && double.TryParse(fm.Groups[5].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsedQ))
                q = parsedQ;
            result.Bands.Add(new EqBand
            {
                Enabled = fm.Groups[1].Value.Equals("ON", StringComparison.OrdinalIgnoreCase),
                Type = type,
                Freq = Math.Clamp(freq, MinFreq, MaxFreq),
                Gain = Math.Clamp(gain, MinGain, MaxGain),
                Q = Math.Clamp(q, MinQ, MaxQ),
            });
        }
        return result;
    }

    public static string Format(double preamp, IEnumerable<EqBand> bands)
    {
        var inv = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        sb.AppendLine("# APO Studio EQ - managed by Equalizer APO Studio");
        sb.AppendLine("# Equalizer APO parametric filter settings. Edit in APO Studio or reload manually.");
        sb.AppendLine("Preamp: " + preamp.ToString("0.0##", inv) + " dB");
        foreach (var b in bands)
        {
            string line = $"Filter: {(b.Enabled ? "ON" : "OFF")} {b.Type} Fc {b.Freq.ToString("0.###", inv)} Hz";
            if (SupportsGain(b.Type)) line += $" Gain {b.Gain.ToString("0.###", inv)} dB";
            if (SupportsQ(b.Type)) line += $" Q {b.Q.ToString("0.###", inv)}";
            sb.AppendLine(line);
        }
        return sb.ToString();
    }

    /// <summary>Frequency response in dB at one frequency, including preamp.</summary>
    public static double ResponseDb(IReadOnlyList<EqBand> bands, double preamp, double freq)
    {
        Complex h = Complex.One;
        foreach (var b in bands)
        {
            if (!b.Enabled) continue;
            if (!SupportedTypes.Contains(b.Type)) continue;
            h *= BiquadResponse(b, freq);
        }
        double db = 20.0 * Math.Log10(Math.Max(h.Magnitude, 1e-9));
        return db + preamp;
    }

    private static Complex BiquadResponse(EqBand b, double freq)
    {
        double f0 = Math.Clamp(b.Freq, 10.0, SampleRate * 0.499);
        double q = b.Type is "LP" or "HP" ? ButterworthQ : Math.Clamp(b.Q, 0.05, 100.0);
        double gain = Math.Clamp(b.Gain, -60, 60);
        double A = Math.Pow(10.0, gain / 40.0);
        double w0 = 2.0 * Math.PI * f0 / SampleRate;
        double cos = Math.Cos(w0);
        double sin = Math.Sin(w0);
        double alpha = sin / (2.0 * q);

        double b0, b1, b2, a0, a1, a2;
        switch (b.Type)
        {
            case "PK":
                b0 = 1 + alpha * A;
                b1 = -2 * cos;
                b2 = 1 - alpha * A;
                a0 = 1 + alpha / A;
                a1 = -2 * cos;
                a2 = 1 - alpha / A;
                break;
            case "LS":
            {
                double sqrtA2alpha = 2 * Math.Sqrt(A) * alpha;
                b0 = A * ((A + 1) - (A - 1) * cos + sqrtA2alpha);
                b1 = 2 * A * ((A - 1) - (A + 1) * cos);
                b2 = A * ((A + 1) - (A - 1) * cos - sqrtA2alpha);
                a0 = (A + 1) + (A - 1) * cos + sqrtA2alpha;
                a1 = -2 * ((A - 1) + (A + 1) * cos);
                a2 = (A + 1) + (A - 1) * cos - sqrtA2alpha;
                break;
            }
            case "HS":
            {
                double sqrtA2alpha = 2 * Math.Sqrt(A) * alpha;
                b0 = A * ((A + 1) + (A - 1) * cos + sqrtA2alpha);
                b1 = -2 * A * ((A - 1) + (A + 1) * cos);
                b2 = A * ((A + 1) + (A - 1) * cos - sqrtA2alpha);
                a0 = (A + 1) - (A - 1) * cos + sqrtA2alpha;
                a1 = 2 * ((A - 1) - (A + 1) * cos);
                a2 = (A + 1) - (A - 1) * cos - sqrtA2alpha;
                break;
            }
            case "LP":
            case "LPQ":
                b0 = (1 - cos) / 2;
                b1 = 1 - cos;
                b2 = (1 - cos) / 2;
                a0 = 1 + alpha;
                a1 = -2 * cos;
                a2 = 1 - alpha;
                break;
            case "HP":
            case "HPQ":
                b0 = (1 + cos) / 2;
                b1 = -(1 + cos);
                b2 = (1 + cos) / 2;
                a0 = 1 + alpha;
                a1 = -2 * cos;
                a2 = 1 - alpha;
                break;
            case "BP":
                b0 = alpha;
                b1 = 0;
                b2 = -alpha;
                a0 = 1 + alpha;
                a1 = -2 * cos;
                a2 = 1 - alpha;
                break;
            case "NO":
                b0 = 1;
                b1 = -2 * cos;
                b2 = 1;
                a0 = 1 + alpha;
                a1 = -2 * cos;
                a2 = 1 - alpha;
                break;
            case "AP":
                b0 = 1 - alpha;
                b1 = -2 * cos;
                b2 = 1 + alpha;
                a0 = 1 + alpha;
                a1 = -2 * cos;
                a2 = 1 - alpha;
                break;
            default:
                return Complex.One;
        }

        double w = 2.0 * Math.PI * freq / SampleRate;
        Complex z1 = Complex.FromPolarCoordinates(1.0, -w);
        Complex z2 = z1 * z1;
        Complex num = b0 + b1 * z1 + b2 * z2;
        Complex den = a0 + a1 * z1 + a2 * z2;
        if (den.Magnitude < 1e-15) return Complex.One;
        return num / den;
    }
}
