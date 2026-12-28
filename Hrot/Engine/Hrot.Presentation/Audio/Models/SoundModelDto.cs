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

    /// <summary>An engine's rhythm (a rotor's blade slap, a piston engine's firing): its frequency, wander and the pulse shape per band (32 points per cycle).</summary>
    /// <summary>One 10 ms analysis frame of an animal call (PM-D): level (dB), pitch (Hz), voicing 0…1 and the vocal tract as 18 line spectral frequencies.</summary>
    public sealed class ModelVoiceFrameDto
    {
        [JsonPropertyName("L")] public double L { get; set; }
        [JsonPropertyName("f0")] public double F0 { get; set; }
        [JsonPropertyName("v")] public double V { get; set; }
        [JsonPropertyName("lsf")] public double[] Lsf { get; set; } = Array.Empty<double>();
    }

    /// <summary>The voice model's <c>rough</c> is ONE number (the chance of a period doubling); the other kinds' is a table per band — this reads both.</summary>
    public sealed class RoughConverter : JsonConverter<double[]>
    {
        public override double[] Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o)
        {
            if (r.TokenType == JsonTokenType.Number) return new[] { r.GetDouble() };
            var l = new System.Collections.Generic.List<double>();
            if (r.TokenType != JsonTokenType.StartArray) throw new JsonException("rough must be a number or an array");
            while (r.Read() && r.TokenType != JsonTokenType.EndArray) l.Add(r.GetDouble());
            return l.ToArray();
        }
        public override void Write(Utf8JsonWriter w, double[] v, JsonSerializerOptions o) { w.WriteStartArray(); foreach (var d in v) w.WriteNumberValue(d); w.WriteEndArray(); }
    }

    /// <summary>One ring of a modal part (rings.py): a decaying sine at <c>f</c> Hz, amplitude, start (ms from the noise model's zero) and decay time constant.</summary>
    public sealed class ModelRingDto
    {
        [JsonPropertyName("f")] public double F { get; set; }
        [JsonPropertyName("amp")] public double Amp { get; set; }
        [JsonPropertyName("t0_ms")] public double T0Ms { get; set; }
        [JsonPropertyName("tau_ms")] public double TauMs { get; set; }
    }

    public sealed class ModelPeriodicDto
    {
        [JsonPropertyName("f")] public double F { get; set; }
        [JsonPropertyName("prom_db")] public double PromDb { get; set; }
        [JsonPropertyName("wander")] public double Wander { get; set; }
        [JsonPropertyName("shape")] public double[][] Shape { get; set; } = Array.Empty<double[]>();
    }

    /// <summary>Sparse clicks over a texture (a wood fire's crackle), as <c>pops.measure</c> wrote them.</summary>
    public sealed class ModelPopsDto
    {
        [JsonPropertyName("rate_hz")] public double RateHz { get; set; }
        [JsonPropertyName("excess_db")] public double[] ExcessDb { get; set; } = Array.Empty<double>();
        [JsonPropertyName("excess_max_db")] public double ExcessMaxDb { get; set; }
        [JsonPropertyName("decay_ms")] public double[] DecayMs { get; set; } = Array.Empty<double>();
        [JsonPropertyName("spec_db")] public double[] SpecDb { get; set; } = Array.Empty<double>();
        [JsonPropertyName("band_gain_db")] public double[]? BandGainDb { get; set; }
        [JsonPropertyName("gain_db")] public double? GainDb { get; set; }
    }

    /// <summary>A jet engine's parameters (scripts/audio/jet.py's <c>P</c>): two mixing-noise humps, crackle, fan, buzz-saw, whine, each with its level.</summary>
    public sealed class ModelJetDto
    {
        [JsonPropertyName("lss_hz")] public double LssHz { get; set; }
        [JsonPropertyName("fss_hz")] public double FssHz { get; set; }
        [JsonPropertyName("roar_swing_db")] public double RoarSwingDb { get; set; }
        [JsonPropertyName("crackle_rate")] public double CrackleRate { get; set; }
        [JsonPropertyName("n1_hz")] public double N1Hz { get; set; }
        [JsonPropertyName("fan_blades")] public double FanBlades { get; set; }
        [JsonPropertyName("buzzsaw")] public double Buzzsaw { get; set; }
        [JsonPropertyName("hpc_hz")] public double HpcHz { get; set; }
        [JsonPropertyName("levels")] public System.Collections.Generic.Dictionary<string, double> Levels { get; set; } = new();
    }

    /// <summary>
    /// ⭐ docs/designs/audio/DESIGN_Procedural_Sound_Models.md §1 (PM-A) — one MODEL (<c>assets/audio/models/*.json</c>): numbers measured from a recording, never audio.
    /// This build reads the <c>single</c>, <c>auto</c>, <c>engine</c> and <c>jet</c> kinds (a shot, a blast, a footstep: a level per 1/3-octave band over time from knots + echo bumps, a roughness per band,
    /// an optional texture, a drive); the other kinds (<c>voice</c>, <c>burst</c>) keep their raw numbers out of it until their slice.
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
        [JsonPropertyName("rough"), JsonConverter(typeof(RoughConverter))] public double[] Rough { get; set; } = Array.Empty<double>();
        [JsonPropertyName("f")] public double[] F { get; set; } = Array.Empty<double>();
        // the automatic-fire kind: a round (parameters per band) of W ms, the tail after the last round, the round spacing
        [JsonPropertyName("spacing")] public double Spacing { get; set; }
        [JsonPropertyName("jitter")] public double Jitter { get; set; }
        [JsonPropertyName("W")] public int W { get; set; }
        [JsonPropertyName("round")] public double[][] Round { get; set; } = Array.Empty<double[]>();
        [JsonPropertyName("tail")] public double[][] Tail { get; set; } = Array.Empty<double[]>();
        [JsonPropertyName("n_tail")] public int NTail { get; set; }
        [JsonPropertyName("tail_step_ms")] public int TailStepMs { get; set; } = 10;
        // the engine kind (texture): power per band, the tones, the rhythm, the modulation spectra, optional pops; the jet kind: its aeroacoustic parameters
        [JsonPropertyName("L")] public double[] Levels { get; set; } = Array.Empty<double>();
        [JsonPropertyName("tones")] public double[][] Tones { get; set; } = Array.Empty<double[]>();
        [JsonPropertyName("periodic")] public ModelPeriodicDto? Periodic { get; set; }
        [JsonPropertyName("load")] public double[] Load_ { get; set; } = Array.Empty<double>();
        [JsonPropertyName("common_spec")] public double[] CommonSpec { get; set; } = Array.Empty<double>();
        [JsonPropertyName("own_spec")] public double[][] OwnSpec { get; set; } = Array.Empty<double[]>();
        [JsonPropertyName("mb_lo")] public double MbLo { get; set; } = 0.25;
        [JsonPropertyName("pops")] public ModelPopsDto? Pops { get; set; }
        [JsonPropertyName("jet")] public ModelJetDto? Jet { get; set; }
        // the voice kind (animal calls): the calls' frames and the species' EQ (22 third-octave gains from 50 Hz)
        [JsonPropertyName("calls")] public ModelVoiceFrameDto[][] Calls { get; set; } = Array.Empty<ModelVoiceFrameDto[]>();
        [JsonPropertyName("eq_db")] public double[] EqDb { get; set; } = Array.Empty<double>();
        /// <summary>The voice model's single roughness.</summary>
        public double RoughScalar => Rough.Length > 0 ? Rough[0] : 0;
        [JsonPropertyName("crest_db")] public double CrestDb { get; set; }
        [JsonPropertyName("texture")] public ModelTextureDto? Texture { get; set; }
        /// <summary>Present on the modal models (glass, metal footsteps) — PM-F: the decaying sines laid over the band noise (<c>rings.py</c>).</summary>
        [JsonPropertyName("rings")] public ModelRingDto[]? Rings { get; set; }
        /// <summary>The band noise's peak when rings are added (the rings are laid over it, then the drive sets the whole).</summary>
        [JsonPropertyName("noise_peak")] public double NoisePeak { get; set; } = 1.0;
        // the burst kind (a flamethrower): the ignition (a single model), the held texture (an engine model), their join and the cut-off
        [JsonPropertyName("ignition")] public SoundModelDto? Ignition { get; set; }
        [JsonPropertyName("hold")] public SoundModelDto? Hold { get; set; }
        [JsonPropertyName("hold_db")] public double HoldDb { get; set; }
        [JsonPropertyName("ign_s")] public double IgnS { get; set; }
        [JsonPropertyName("xfade_s")] public double XfadeS { get; set; }
        [JsonPropertyName("cutoff_db_per_s")] public double CutoffDbPerS { get; set; }

        private static readonly JsonSerializerOptions Options = Fdp.Core.Serialization.FdpJsonOptionsRegistry.Derive(static o => o.NumberHandling = JsonNumberHandling.AllowReadingFromString);

        public static SoundModelDto Parse(string json)
        {
            using (var doc = JsonDocument.Parse(json))
            {
                string kind = doc.RootElement.TryGetProperty("kind", out var k) && k.ValueKind == JsonValueKind.String ? k.GetString() ?? "" : "";
                // a kind this build does not render keeps only its name: its tables have other shapes (auto: rounds and a tail; voice: calls; engine: swings)
                if (kind is not ("single" or "auto" or "engine" or "jet" or "voice" or "burst")) return new SoundModelDto { Kind = kind, Src = doc.RootElement.TryGetProperty("src", out var sr) && sr.ValueKind == JsonValueKind.String ? sr.GetString() ?? "" : "" };
            }
            return JsonSerializer.Deserialize<SoundModelDto>(json, Options) ?? throw new InvalidDataException("empty model");
        }

        public static SoundModelDto Load(string path) => Parse(File.ReadAllText(path));

        /// <summary>Why this build cannot render the model (null = it can).</summary>
        public string? Unsupported =>
            Kind is not ("single" or "auto" or "engine" or "jet" or "voice" or "burst") ? $"kind '{Kind}' is not built yet" :
            Kind == "burst" ? (Ignition == null || Hold == null ? "the burst needs an ignition and a hold" : Ignition.Unsupported ?? Hold.Unsupported) :
            Kind == "voice" ? (Calls.Length == 0 || Array.Exists(Calls, c => c.Length < 3 || Array.Exists(c, f => f.Lsf.Length != 18)) ? "the voice calls do not match" : null) :
            Kind == "jet" ? (Jet == null || !Jet.Levels.ContainsKey("roar") ? "the jet parameters are missing" : null) :
            Kind == "engine" ? (Levels.Length != 30 || Load_.Length != 30 || OwnSpec.Length != 30 || CommonSpec.Length != 16 ? "the engine texture tables do not match" : null) :
            Kind == "auto" ? (Round.Length == 0 || Round.Length != F.Length || Tail.Length != F.Length || Rough.Length != F.Length || W <= 0 || NTail <= 0 ? "the automatic-fire tables do not match" : null) :
            Bands.Length == 0 || Bands.Length != F.Length || Rough.Length != F.Length ? "the band tables do not match" : null;

        public string Describe() => string.Create(CultureInfo.InvariantCulture, $"{Kind} {Src} {Bands.Length} bands");
    }
}
