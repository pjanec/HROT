using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Hrot.UI.Common.Audio
{
    /// <summary>The slow level swings of a model (render_model's <c>texture</c>): one common swing every band follows by its loading, plus an independent swing per band.</summary>
    public sealed class ModelTextureDto
    {
        [JsonPropertyName("tau_ms")] public double TauMs { get; set; }
        [JsonPropertyName("load_db")] public double[] LoadDb { get; set; } = Array.Empty<double>();
        [JsonPropertyName("ind_db")] public double[] IndDb { get; set; } = Array.Empty<double>();
        [JsonPropertyName("ind_tau_ms")] public double IndTauMs { get; set; }
    }

    /// <summary>
    /// ⭐ docs/designs/audio/DESIGN_Procedural_Sound_Models.md §1 (PM-A) — one MODEL (<c>assets/audio/models/*.json</c>): numbers measured from a recording, never audio.
    /// This build reads the <c>single</c> kind (a shot, a blast, a footstep: a level per 1/3-octave band over time from knots + echo bumps, a roughness per band,
    /// an optional texture, a drive); the other kinds (<c>auto</c>, <c>engine</c>, <c>voice</c>, <c>burst</c>) keep their raw numbers out of it until their slice.
    /// Parsed with the invariant culture (System.Text.Json never reads a decimal comma).
    /// </summary>
    public sealed class SoundModelDto
    {
        [JsonPropertyName("kind")] public string Kind { get; set; } = "";
        [JsonPropertyName("src")] public string Src { get; set; } = "";
        [JsonPropertyName("pre_ms")] public int PreMs { get; set; }
        [JsonPropertyName("step_ms")] public int StepMs { get; set; }
        [JsonPropertyName("att_ms")] public int AttMs { get; set; }
        [JsonPropertyName("n_env")] public int NEnv { get; set; }
        [JsonPropertyName("knots_ms")] public double[] KnotsMs { get; set; } = Array.Empty<double>();
        [JsonPropertyName("bands")] public double[][] Bands { get; set; } = Array.Empty<double[]>();
        [JsonPropertyName("rough")] public double[] Rough { get; set; } = Array.Empty<double>();
        [JsonPropertyName("f")] public double[] F { get; set; } = Array.Empty<double>();
        [JsonPropertyName("crest_db")] public double CrestDb { get; set; }
        [JsonPropertyName("texture")] public ModelTextureDto? Texture { get; set; }
        /// <summary>Present on the modal models (glass, metal footsteps) — PM-F; this build does not render them.</summary>
        [JsonPropertyName("rings")] public JsonElement? Rings { get; set; }

        private static readonly JsonSerializerOptions Options = new() { NumberHandling = JsonNumberHandling.AllowReadingFromString };

        public static SoundModelDto Parse(string json)
        {
            using (var doc = JsonDocument.Parse(json))
            {
                string kind = doc.RootElement.TryGetProperty("kind", out var k) && k.ValueKind == JsonValueKind.String ? k.GetString() ?? "" : "";
                // a kind this build does not render keeps only its name: its tables have other shapes (auto: rounds and a tail; voice: calls; engine: swings)
                if (kind != "single") return new SoundModelDto { Kind = kind, Src = doc.RootElement.TryGetProperty("src", out var sr) && sr.ValueKind == JsonValueKind.String ? sr.GetString() ?? "" : "" };
            }
            return JsonSerializer.Deserialize<SoundModelDto>(json, Options) ?? throw new InvalidDataException("empty model");
        }

        public static SoundModelDto Load(string path) => Parse(File.ReadAllText(path));

        /// <summary>Why this build cannot render the model (null = it can).</summary>
        public string? Unsupported =>
            Kind != "single" ? $"kind '{Kind}' is not built yet" :
            Rings is { ValueKind: not JsonValueKind.Null } ? "rings (PM-F) are not built yet" :
            Bands.Length == 0 || Bands.Length != F.Length || Rough.Length != F.Length ? "the band tables do not match" : null;

        public string Describe() => string.Create(CultureInfo.InvariantCulture, $"{Kind} {Src} {Bands.Length} bands");
    }
}
