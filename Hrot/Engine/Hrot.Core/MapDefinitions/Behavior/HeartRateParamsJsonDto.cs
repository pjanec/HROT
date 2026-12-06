using System.Text.Json.Serialization;
using Fdp.Core;
using Fdp.Toolkit.ScenarioRules;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>
    /// ⭐ CE-4810 G-4b (marksmanship §28 G4b-2) — the heart-rate belt's params. <c>source</c> <c>Real</c> (default: pass the adapter's axis through, 40…220 bpm) or <c>Fake</c>: <c>target = rest + exertion · min(speed / runSpeed, 1) + stressGain · Stress.Level</c>,
    /// then a first-order lag <c>tauSeconds</c> (sim time). The defaults — rest 70, exertion 80, runSpeed 5 m/s, stressGain 50, tau 15 s — are a TRAINING STAND-IN, not physiology. 0 / absent = the default. A replica row's own params override (E-43 layer ②).
    /// </summary>
    [ParamsDto]
    public struct HeartRateSensorParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.DeviceHeartRate;
        public const float DefaultRest = 70f, DefaultExertion = 80f, DefaultRunSpeed = 5f, DefaultStressGain = 50f, DefaultTauSeconds = 15f, MinBpm = 40f, MaxBpm = 220f;

        [JsonPropertyName("source")] public string? Source;
        [JsonPropertyName("rest")] public float Rest;
        [JsonPropertyName("exertion")] public float Exertion;
        [JsonPropertyName("runSpeed")] public float RunSpeed;
        [JsonPropertyName("stressGain")] public float StressGain;
        [JsonPropertyName("tauSeconds")] public float TauSeconds;
    }

    /// <summary>⭐ CE-4810 G-4b (§28 G4b-3): <c>HeartRate</c>: the trainee's belt output (bpm) over the run — <c>aspect</c> <c>mean</c> (default) · <c>max</c> · <c>secondsAbove</c> (with <c>zone</c> bpm). <c>target</c>: the value that scores 1 (lower is better).</summary>
    [ParamsDto]
    public struct HeartRateParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.HeartRate;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("aspect")] public string? Aspect;
        [JsonPropertyName("zone")] public float? Zone;
        [JsonPropertyName("target")] public float? Target;
    }

    /// <summary>⭐ CE-4810 G-4b (§28 G4b-4): <c>MuzzleSafety</c>: the seconds the trainee's bore line swept a friendly (<c>MuzzleSweep.Seconds</c>), lower is better, <c>target</c> 0 by default (usually required).</summary>
    [ParamsDto]
    public struct MuzzleSafetyParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.MuzzleSafety;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("target")] public float? Target;
    }
}
