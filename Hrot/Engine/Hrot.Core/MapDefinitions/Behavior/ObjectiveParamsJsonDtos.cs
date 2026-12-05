using System.Collections.Generic;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Attributes;
using Fdp.Toolkit.ReplayBrowser.Search;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.ScenarioRules;

namespace Hrot.Map.Definitions.Behavior
{
    // ⭐ rules S1 (📄 docs/DESIGN_Scenario_Rules.md §10.2) — the authored contracts of the objective KINDS. Every one begins with the same
    //   nested "common" block (title, subject, parent, required, scored, weight, points, deadlineSeconds, startActive, visibleSides).
    //   Zero is the default everywhere (0 = the kind's own default), like every params DTO here.

    /// <summary><c>ReachArea</c>: at least <see cref="MinMen"/> of the subject's men inside <see cref="Area"/>.</summary>
    [ParamsDto]
    public struct ReachAreaParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.ReachArea;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("area")] public AreaLink Area;
        /// <summary>0 = 1.</summary>
        [JsonPropertyName("minMen")] public int MinMen;
    }

    /// <summary>⭐ CE-4763 — <c>AvoidArea</c>: Failed the moment any man of the subject is inside <see cref="Area"/>; Achieved at the end otherwise (judged at the end).</summary>
    [ParamsDto]
    public struct AvoidAreaParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.AvoidArea;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("area")] public AreaLink Area;
    }

    /// <summary><c>HoldArea</c>: held (≥ MinMen of the subject's men inside, ≤ MaxEnemy enemies) for HoldSeconds; <see cref="Capture"/> never ends.</summary>
    [ParamsDto]
    public struct HoldAreaParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.HoldArea;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("area")] public AreaLink Area;
        /// <summary>0 = 4.</summary>
        [JsonPropertyName("minMen")] public int MinMen;
        [JsonPropertyName("maxEnemy")] public int MaxEnemy;
        /// <summary>0 = 600.</summary>
        [JsonPropertyName("holdSeconds")] public float HoldSeconds;
        /// <summary>Repeatable: never ends, the Owner flips.</summary>
        [JsonPropertyName("capture")] public bool Capture;
        /// <summary>⭐ S6 G-1 — with <see cref="Capture"/>: &gt; 0 = the point is taken BY SIDE — the side with more men inside (every man of the side, not the
        /// subject's roster) than the other, and at least <see cref="MinMen"/>, for this many seconds becomes the Owner; the moment the other side outnumbers
        /// the owner the point is Neutral. 0 = the S1 rule (instant, the subject's roster).</summary>
        [JsonPropertyName("captureSeconds")] public float CaptureSeconds;
    }

    /// <summary><c>ClearArea</c>: no more than MaxEnemy enemies inside for ForSeconds.</summary>
    [ParamsDto]
    public struct ClearAreaObjectiveParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.ClearAreaObjective;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("area")] public AreaLink Area;
        /// <summary>Neutral (0) = any side hostile to the subject.</summary>
        [JsonPropertyName("enemySide"), JsonConverter(typeof(JsonStringEnumConverter))] public ForceId EnemySide;
        [JsonPropertyName("maxEnemy")] public int MaxEnemy;
        /// <summary>0 = 30.</summary>
        [JsonPropertyName("forSeconds")] public float ForSeconds;
    }

    /// <summary>⭐ CE-4614 — <c>Strength</c>: the subject unit's strength in men (<c>UnitStrength</c>) below <see cref="Threshold"/> (or at least it, with <see cref="Above"/>).</summary>
    [ParamsDto]
    public struct StrengthObjectiveParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.StrengthObjective;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        /// <summary>A fraction of the unit's men, 0..1; 0 = 0.3.</summary>
        [JsonPropertyName("threshold")] public float Threshold;
        /// <summary>false (default) = achieved BELOW the threshold (a side collapsing); true = achieved AT OR ABOVE it (a unit kept in being).</summary>
        [JsonPropertyName("above")] public bool Above;
        /// <summary>Count only men still standing (not broken) — CE-7015.</summary>
        [JsonPropertyName("standing")] public bool Standing;
    }

    /// <summary>⭐ CE-4614 — <c>QuietArea</c>: no shot, burst or hit inside <see cref="Area"/> for <see cref="ForSeconds"/>.</summary>
    [ParamsDto]
    public struct QuietAreaObjectiveParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.QuietAreaObjective;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("area")] public AreaLink Area;
        /// <summary>0 = 60.</summary>
        [JsonPropertyName("forSeconds")] public float ForSeconds;
    }

    /// <summary><c>DestroyTargets</c>: <see cref="Count"/> of <see cref="Targets"/> (at most 8) destroyed.</summary>
    [ParamsDto]
    public struct DestroyTargetsParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.DestroyTargets;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("targets")] public EntityLink[]? Targets;
        /// <summary>0 = all of them.</summary>
        [JsonPropertyName("count")] public int Count;
    }

    /// <summary><c>Protect</c>: at least <see cref="MinSurvivors"/> of <see cref="Targets"/> (at most 8) stay alive; judged at the end.</summary>
    [ParamsDto]
    public struct ProtectParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.Protect;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("targets")] public EntityLink[]? Targets;
        /// <summary>0 = all of them.</summary>
        [JsonPropertyName("minSurvivors")] public int MinSurvivors;
    }

    /// <summary><c>NoHarm</c>: no more than MaxCount distinct <see cref="Protected"/> victims harmed by <see cref="BySide"/>; judged at the end.</summary>
    [ParamsDto]
    public struct NoHarmParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.NoHarm;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        /// <summary>The affiliation that must not be harmed (default Neutral).</summary>
        [JsonPropertyName("protected"), JsonConverter(typeof(JsonStringEnumConverter))] public ForceId Protected;
        /// <summary>Harm by this side; Neutral (0) = the subject's side.</summary>
        [JsonPropertyName("bySide"), JsonConverter(typeof(JsonStringEnumConverter))] public ForceId BySide;
        /// <summary>Harm by anybody (BySide ignored).</summary>
        [JsonPropertyName("anySide")] public bool AnySide;
        [JsonPropertyName("maxCount")] public int MaxCount;
        /// <summary>⭐ CE-4155 (SR-82) — whose side is judged for a RETHROWN round's harm: <c>last</c> (default; <c>DamageAssessedEvent.Source</c>), <c>original</c>
        /// (the first thrower, <c>OriginalSource</c>, else the source), <c>both</c> (either side counts).</summary>
        [JsonPropertyName("attribute"), JsonConverter(typeof(JsonStringEnumConverter))] public HarmAttribute Attribute;
    }

    /// <summary>⭐ CE-4155 (SR-82) — which source of a harm a <c>NoHarm</c> judges. <c>Last</c> = 0 so an absent param keeps the old behaviour.</summary>
    public enum HarmAttribute : byte { Last = 0, Original = 1, Both = 2 }

    /// <summary>⭐ S6 G-2 — one death rule of a <see cref="CounterParamsJsonDto"/>: each man of <see cref="Side"/> newly OUT of the fight adds <see cref="Per"/> to the value.</summary>
    public struct CounterDeathsJsonDto
    {
        [JsonPropertyName("side"), JsonConverter(typeof(JsonStringEnumConverter))] public ForceId Side;
        /// <summary>Added per man down (tickets: -1).</summary>
        [JsonPropertyName("per")] public float Per;
    }

    /// <summary>
    /// ⭐ S6 G-2 (📄 docs/DESIGN_Scenario_Rules.md §00.12) — <c>Counter</c>, a MEASURE (role Measure): <c>Value</c> starts at <see cref="Start"/> (also its
    /// <c>Target</c>, so the score is value / start); <c>AddToCounter</c> moves it; <see cref="Deaths"/> (at most two sides) moves it by <c>per</c> for every man of the side
    /// newly out of the fight (counted once; a revived man refunds nothing). Clamped to [<see cref="Floor"/>, <see cref="Ceiling"/>].
    /// </summary>
    [ParamsDto]
    public struct CounterParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.Counter;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("start")] public float Start;
        /// <summary>At most two entries (Friend, Hostile); a Neutral side is ignored.</summary>
        [JsonPropertyName("deaths")] public CounterDeathsJsonDto[]? Deaths;
        /// <summary>The value never goes below this; null = 0 (a lead counter sets a negative one).</summary>
        [JsonPropertyName("floor")] public float? Floor;
        /// <summary>The value never goes above this; null = no cap.</summary>
        [JsonPropertyName("ceiling")] public float? Ceiling;
    }

    // ⭐ rules S4 E-2 (📄 docs/DESIGN_Scenario_Rules.md §00.11, §10.3) — the MEASURES of what the subject's men DID. Every one is a Measure (Value against Target, Score by
    //   ObjectiveRules.Score); `target` null = the kind's own default. ⛔ not the Counter (a pool the scenario moves).

    /// <summary><c>HitRatio</c>: hits ÷ shots by the subject's men (default target 0.30); <see cref="Attribute"/> says which source of a rethrown round's hit counts (CE-4155).</summary>
    [ParamsDto]
    public struct HitRatioParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.HitRatio;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("attribute"), JsonConverter(typeof(JsonStringEnumConverter))] public HarmAttribute Attribute;
        [JsonPropertyName("target")] public float? Target;
    }

    /// <summary>
    /// ⭐ <c>CE-4649</c> (bows BW-11, R-3103) — <c>ArcheryScore</c>: the rings the subject's ARROWS scored on archery targets (a prop type with an <c>ArcheryTargetDto</c>): each arrow that
    /// strikes a target adds <c>ArcheryScoring.RingOf</c> of its strike's distance from the scoring face's centre (10 at the centre … 1 at the rim, 0 beyond). Higher is better; default target
    /// 50 (five arrows at the centre). Under a <c>Points</c> composite it is the archer's game score; a <c>Best</c> over the composite names the winner.
    /// </summary>
    [ParamsDto]
    public struct ArcheryScoreParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.ArcheryScore;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("target")] public float? Target;
    }

    // ⭐ CH-1 (CE-4800; docs/designs/training/DESIGN_Marksmanship_Training.md §18) — the MEASURES over the shot records. Every one: the subject's men's records fired since the measure began, optionally on ONE <c>face</c> (null = any) and only the newest <c>last</c> (null/0 = all).

    /// <summary><c>TargetScore</c>: Σ zone score of the shots on a scoring face (default target 50).</summary>
    [ParamsDto]
    public struct TargetScoreParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.TargetScore;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("face")] public EntityLink Face;
        [JsonPropertyName("last")] public int? Last;
        [JsonPropertyName("target")] public float? Target;
    }

    /// <summary><c>Dispersion</c>: the extreme spread of the hits on one face — <c>unit</c> "mm" (default, target 50) or "moa" (target 2). Lower is better.</summary>
    [ParamsDto]
    public struct DispersionParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.Dispersion;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("face")] public EntityLink Face;
        [JsonPropertyName("last")] public int? Last;
        [JsonPropertyName("unit")] public string? Unit;
        [JsonPropertyName("target")] public float? Target;
    }

    /// <summary><c>MissBias</c>: the mean point of impact from the face's centre along <c>axis</c> "right" (default) or "up", signed mm; Score 1 while |Value| ≤ target (default 25 mm).</summary>
    [ParamsDto]
    public struct MissBiasParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.MissBias;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("face")] public EntityLink Face;
        [JsonPropertyName("last")] public int? Last;
        [JsonPropertyName("axis")] public string? Axis;
        [JsonPropertyName("target")] public float? Target;
    }

    /// <summary><c>ReactionTime</c>: the mean reaction time (s) of the shots at pop-ups that were up; lower is better (default target 2 s).</summary>
    [ParamsDto]
    public struct ReactionTimeParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.ReactionTime;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("face")] public EntityLink Face;
        [JsonPropertyName("last")] public int? Last;
        [JsonPropertyName("target")] public float? Target;
    }

    /// <summary>⭐ CE-2510 (drone §13, MF-4) — <c>MalfunctionReaction</c>: of the malfunctions of the subject's drone (the subject — the MAN — reaches it through the station device he
    /// operates; a subject that is itself a drone is read directly), the share he REACTED to within the standard (met ÷ judged; a pending one counts as not met). Higher is better against
    /// <c>target</c> (default 1). No malfunction yet ⇒ Value 0, Score 0.</summary>
    [ParamsDto]
    public struct MalfunctionReactionParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.MalfunctionReaction;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("target")] public float? Target;
    }

    /// <summary>⭐ CE-2512 (drone DR-8) — <c>LinkLosses</c>: how many times the subject's drone lost its link IN FLIGHT by itself (range, a jammer) — a loss while a <c>drone.link-loss</c>
    /// malfunction is active is the exercise's own and never counts. Lower is better against <c>target</c> (default 0).</summary>
    [ParamsDto]
    public struct LinkLossesParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.LinkLosses;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        /// <summary>⭐ CE-2519 (drone §9.2c DC-14) — the drone to watch (a kit names its own); none = the subject's, through the station he operates.</summary>
        [JsonPropertyName("drone")] public EntityLink Drone;
        [JsonPropertyName("target")] public float? Target;
    }

    /// <summary>⭐ CE-2512 (drone DR-8) — <c>LandingAccuracy</c>: the horizontal distance (m) from the <c>pad</c>'s centre to where the subject's drone LAST touched down after flying.
    /// Lower is better against <c>target</c> (default 3 m). Not landed yet ⇒ Value 0, Score 0.</summary>
    [ParamsDto]
    public struct LandingAccuracyParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.LandingAccuracy;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("pad")] public AreaLink Pad;
        /// <summary>⭐ CE-2519 (drone §9.2c DC-14) — the drone to watch (a kit names its own); none = the subject's, through the station he operates.</summary>
        [JsonPropertyName("drone")] public EntityLink Drone;
        [JsonPropertyName("target")] public float? Target;
    }

    /// <summary>⭐ CE-2519 (drone §9.2c DC-7) — <c>RouteAdherence</c>: the MEAN horizontal distance (m) of the drone from the <c>route</c> (a <c>RoutePlan</c> entity: its waypoints in order)
    /// while it flies with no malfunction live; the time outside the <c>corridor</c> is shown. Lower is better against <c>target</c> (default 5 m). Not flown yet ⇒ Value 0, Score 0.</summary>
    [ParamsDto]
    public struct RouteAdherenceParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.RouteAdherence;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("route")] public EntityLink Route;
        /// <summary>The drone to watch (a kit names its own); none = the subject's, through the station he operates.</summary>
        [JsonPropertyName("drone")] public EntityLink Drone;
        /// <summary>Half-width of the corridor (m, default 10).</summary>
        [JsonPropertyName("corridor")] public float? Corridor;
        [JsonPropertyName("target")] public float? Target;
    }

    /// <summary><c>RoundsFired</c>: the number of the subject's men's shot records (hit or miss) since the measure began; higher is better against <c>target</c> (default 1).</summary>
    [ParamsDto]
    public struct RoundsFiredParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.RoundsFired;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("face")] public EntityLink Face;
        [JsonPropertyName("last")] public int? Last;
        [JsonPropertyName("target")] public float? Target;
    }

    /// <summary><c>Hits</c>: the number of the subject's men's shot records that struck a scoring face (on the face, in a zone or between them) since the measure began; higher is better against <c>target</c> (default 1).</summary>
    [ParamsDto]
    public struct HitsParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.Hits;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("face")] public EntityLink Face;
        [JsonPropertyName("last")] public int? Last;
        [JsonPropertyName("target")] public float? Target;
    }

    /// <summary>⭐ P-6 (CE-4813): <c>Steadiness</c>: the mean steadiness (mil) of the subject's men's closed shot records since the measure began, optionally on one <c>face</c> and in one <c>stance</c> (<c>standing</c> / <c>crouched</c> / <c>prone</c>; <c>kneeling</c> reads as crouched); LOWER is better against <c>target</c> (default 2 mil). No shot yet ⇒ Value 0, Score 0.</summary>
    [ParamsDto]
    public struct SteadinessParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.Steadiness;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("face")] public EntityLink Face;
        [JsonPropertyName("last")] public int? Last;
        [JsonPropertyName("target")] public float? Target;
        [JsonPropertyName("stance")] public string? Stance;
    }

    /// <summary>What a <c>Count</c> counts.</summary>
    public enum CountWhat : byte
    {
        Shots = 0, Hits = 1, Kills = 2, Fratricide = 3, CiviliansHarmed = 4, Reports = 5,
        /// <summary>rules S4 ⑥ (behaviors): a hostile the subject's men hit and somebody else finished, within <c>assistSeconds</c> of the subject's last hit — once per victim.</summary>
        Assists = 6,
        /// <summary>⭐ S7 P-3 — a friend he harmed went down (never a kill). A fault: lower is better, target 0.</summary>
        TeamKills = 7,
        /// <summary>⭐ S7 P-3 — his men going out of the fight, once each. Lower is better, target 0.</summary>
        Deaths = 8,
        /// <summary>⭐ S7 P-3 — capture points that changed hands to his side with one of his men inside.</summary>
        Captures = 9,
        /// <summary>⭐ S7 P-8a — kills by his men since the subject last LOST a man (a downing of one of his men resets it). Higher is better; not a fault.</summary>
        Streak = 10,
        /// <summary>⭐ S7 P-8a — the highest <see cref="Streak"/> so far.</summary>
        BestStreak = 11,
        /// <summary>⭐ S7 P-8c — kills whose victim carried a standing (or just-claimed) <c>Bounty</c>.</summary>
        BountyKills = 12,
    }

    /// <summary><c>Count</c>: how many <see cref="What"/> by the subject's men. fratricide / civiliansHarmed / teamKills / deaths are lower-is-better with target 0; the others higher-is-better with target
    /// <see cref="Target"/> (default 1).</summary>
    [ParamsDto]
    public struct CountParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.Count;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("what"), JsonConverter(typeof(JsonStringEnumConverter))] public CountWhat What;
        [JsonPropertyName("attribute"), JsonConverter(typeof(JsonStringEnumConverter))] public HarmAttribute Attribute;
        [JsonPropertyName("target")] public float? Target;
        /// <summary>⭐ rules S4 ⑥ — <c>assists</c> only: the window (s) before the kill inside which the subject's last hit still earns the assist; 0 = 10.</summary>
        [JsonPropertyName("assistSeconds")] public float AssistSeconds;
    }

    /// <summary><c>ReportLatency</c>: the mean of <c>SentAt − ObservedAt</c> of the subject's reports so far (lower is better; default target 60 s).</summary>
    [ParamsDto]
    public struct ReportLatencyParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.ReportLatency;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("target")] public float? Target;
    }

    /// <summary><c>TimeTo</c>: the scenario time <see cref="Objective"/> became Achieved (lower is better); never achieved ⇒ Value = now, score 0. <see cref="Target"/> in seconds, default 0.</summary>
    [ParamsDto]
    public struct TimeToParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.TimeTo;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("objective")] public EntityLink Objective;
        [JsonPropertyName("target")] public float? Target;
    }

    /// <summary>How a <c>Sample</c> folds its readings.</summary>
    /// <summary>⭐ CE-2512 — <c>Min</c> added (a margin: the lowest reading, e.g. the battery left at the end of a flight).</summary>
    public enum SampleAggregate : byte { Mean = 0, Max = 1, TimeAbove = 2, Min = 3 }

    /// <summary><c>Sample</c> (SR-20): a registered <c>[UtilityInput("name")]</c> read on the subject every tick it is Active — the <see cref="Aggregate"/> mean / max / seconds above
    /// <see cref="Threshold"/> is the Value. <see cref="Target"/> default 1; <see cref="LowerIsBetter"/> for an input like stress.</summary>
    [ParamsDto]
    public struct SampleParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.Sample;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("input")] public string Input;
        [JsonPropertyName("aggregate"), JsonConverter(typeof(JsonStringEnumConverter))] public SampleAggregate Aggregate;
        [JsonPropertyName("threshold")] public float Threshold;
        [JsonPropertyName("target")] public float? Target;
        [JsonPropertyName("lowerIsBetter")] public bool LowerIsBetter;
    }

    /// <summary>⭐ rules S7 P-2 — <c>Points</c>: a measure whose Value = Σ over its scored children (<c>ObjectiveLinks.Parent</c> = it) of <c>Value × points</c> (<c>points</c> 0 = 1). <see cref="Target"/> null = none (Score 0).</summary>
    [ParamsDto]
    public struct PointsParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.Points;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("target")] public float? Target;
    }

    /// <summary>⭐ S7 ⑤ — <c>Best.also</c>: a candidate qualifies only if ITS SIBLING measure (same <c>ObjectiveLinks.Parent</c>) titled <see cref="Measure"/> has Value ≥ <see cref="Min"/> (a kills floor for "fewest deaths").</summary>
    public struct BestAlsoJsonDto
    {
        [JsonPropertyName("measure")] public string? Measure;
        [JsonPropertyName("min")] public float Min;
    }

    /// <summary>⭐ rules S7 P-7 — <c>Best</c> (an award): among the descendants of <see cref="Among"/> that are measures titled <see cref="Measure"/>, the best Value that passes <see cref="Min"/>
    /// (≥ min, or ≤ min when <see cref="LowerIsBetter"/>; null = no floor). While the exercise runs: Active. At the close: Achieved with <c>ObjectiveLinks.Subject</c> = the winner's subject, else Failed.</summary>
    [ParamsDto]
    public struct BestParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.Best;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("among")] public EntityLink Among;
        /// <summary>The title of the measures compared.</summary>
        [JsonPropertyName("measure")] public string? Measure;
        [JsonPropertyName("min")] public float? Min;
        [JsonPropertyName("lowerIsBetter")] public bool LowerIsBetter;
        /// <summary>⭐ S7 ⑤ — an extra condition on the candidate's sibling measure; null = none.</summary>
        [JsonPropertyName("also")] public BestAlsoJsonDto? Also;
    }

    /// <summary>⭐ rules S7 P-8b — <c>Bounty</c> on a man (<c>common.subject</c>): Active while his <see cref="Streak"/> measure's Value ≥ <see cref="MinStreak"/> (default 5) and he is in the fight; his downing while Active claims it (Pending,
    /// FireCount +1, LastFired = now, Reason "claimed by …"); re-armed once the streak fell below the minimum.</summary>
    [ParamsDto]
    public struct BountyParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.Bounty;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        /// <summary>His <c>Count streak</c> measure.</summary>
        [JsonPropertyName("streak")] public EntityLink Streak;
        [JsonPropertyName("minStreak")] public int? MinStreak;
    }

    /// <summary><c>WeightedMean</c>: a composite scoring its children (<c>ObjectiveLinks.Parent</c> = it) by weight.</summary>
    [ParamsDto]
    public struct WeightedMeanParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.WeightedMean;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        /// <summary>0 = 0.6.</summary>
        [JsonPropertyName("passScore")] public float PassScore;
    }

    /// <summary>⭐ rules S4 E-1 (SR-72 / SR-81) — <c>MemberEvaluation</c>: a composite over the men of its <c>common.subject</c> (a commander). For each member it inserts ONE macro
    /// from <see cref="Library"/> (a folder under <c>macros/</c>): <c>overrides[@RefKey]</c> → <c>&lt;library&gt;/&lt;RefKey&gt;</c> → <c>&lt;library&gt;/&lt;TacticalDesignation&gt;</c> →
    /// <c>&lt;library&gt;/&lt;entity class&gt;</c> → <c>&lt;library&gt;/Default</c>, the first the node's macro library HAS. <see cref="Overrides"/> maps <c>"@Key"</c> / a role / a class
    /// name to a macro path (a flat map).</summary>
    [ParamsDto]
    public struct MemberEvaluationParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.MemberEvaluation;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        /// <summary>The macro folder, e.g. <c>macros/evaluation/infantry</c> (the leading <c>macros/</c> is optional).</summary>
        [JsonPropertyName("library")] public string Library;
        [JsonPropertyName("overrides")] public Dictionary<string, string>? Overrides;
        /// <summary>⭐ S7 P-5 — whose men get an instance: <c>roster</c> (default: the subject's <c>UnitRoster</c>), <c>side</c> (every man of the subject's side as he appears — a respawned bot is in no roster) or ⭐ CE-4743 <c>trainees</c> (every man carrying <c>TraineeOf</c>; no subject needed).</summary>
        [JsonPropertyName("members")] public string? Members;
        /// <summary>⭐ S7 P-5 — the verdict: <c>mean</c> (default: the weighted mean of the instances) or <c>points</c> (Value = the sum of the instances' <c>Value</c>, the team total; never Failed).</summary>
        [JsonPropertyName("aggregate")] public string? Aggregate;
        /// <summary>⭐ CE-4743 MT-2 — an authored object, merged into every member's macro args beside <c>{subject, parent}</c> (an authored <c>subject</c> / <c>parent</c> is refused).</summary>
        [JsonPropertyName("args")] public System.Text.Json.Nodes.JsonObject? Args;
        /// <summary>⭐ CE-4743 MT-3 — <c>"self"</c>: the macro is inserted at the MEMBER's position AND heading; ⭐ CE-2519 <c>"site"</c>: at the COURSE instance's own anchor and heading (the same geometry every attempt); absent = at his position, heading 0 (as before).</summary>
        [JsonPropertyName("at")] public string? At;
        /// <summary>⭐ CE-4745 (§45, TDR-11) — what a trainee's DEATH does to his life of the course (trainee modes only): <c>fail</c> (default: his instance closes "died", his respawned man is not served again in this course) or <c>continue</c> (his life stays open; his next man gets a new life).</summary>
        [JsonPropertyName("onDeath")] public string? OnDeath;
    }

    /// <summary>⭐ rules S4 ① (§00.11) — <c>SelectionMean</c>: the weighted mean (the ONE <c>WeightedMeanBehavior.Aggregate</c>) of a SELECTION of the statuses under the
    /// <see cref="Scope"/> (a <c>MemberEvaluation</c>), not of its parent-linked children: <c>by: "role"</c> = the member roots whose subject's role key is <see cref="Key"/>;
    /// <c>by: "standard"</c> = every standard titled <see cref="Key"/> in the members' subtrees (a nested evaluation's men excluded). Pass mark: <c>common.pass</c>, else 0.6.</summary>
    [ParamsDto]
    public struct SelectionMeanParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.SelectionMean;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        /// <summary><c>role</c> or <c>standard</c>.</summary>
        [JsonPropertyName("by")] public string By;
        /// <summary>The role key (a <c>TacticalDesignation</c> name, else the TKB class name) or the standard's title.</summary>
        [JsonPropertyName("key")] public string Key;
        /// <summary>The <c>MemberEvaluation</c> whose members are selected from.</summary>
        [JsonPropertyName("scope")] public EntityLink Scope;
    }

    /// <summary><c>AllMustPass</c>: a composite achieved when every child is.</summary>
    [ParamsDto]
    public struct AllMustPassParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.AllMustPass;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
    }
    /// <summary>
    /// ⭐ rules S2-c (📄 docs/DESIGN_Scenario_Rules.md §10.11, §00.9) — <c>Trigger</c>: when <see cref="When"/> RISES (false → true) wait out
    /// <see cref="HoldFor"/>, then <see cref="Delay"/>, then run the <see cref="Do"/> list in order; once, or <see cref="Repeat"/> (a new edge after
    /// <see cref="Cooldown"/>) up to <see cref="MaxFires"/>. <c>common.scored</c> defaults to FALSE for a trigger (T8); <c>common.startActive</c> false = Disarmed
    /// until a <c>SetObjectiveActive</c> arms it.
    /// <para>⭐ <c>when</c> and <c>do</c> are kept as the caller's JSON (in <c>ActionArgs</c>, items 0 and 1) and refused at ASSIGNMENT when they do not
    /// compile / validate (CE-4163).</para>
    /// </summary>
    [ParamsDto]
    public struct TriggerParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.Trigger;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        /// <summary>The condition — a polymorphic search predicate (<c>{"$type":"OnEntity",...}</c>), evaluated as a LEVEL each tick.</summary>
        [JsonPropertyName("when")] public SearchPredicateDto? When;
        /// <summary>The condition must hold this long (sim s) before it counts; 0 = no debounce.</summary>
        [JsonPropertyName("holdFor")] public float HoldFor;
        /// <summary>Fire this long (sim s) after the edge (or the hold), even if the condition drops meanwhile; 0 = at once.</summary>
        [JsonPropertyName("delay")] public float Delay;
        /// <summary>A repeating trigger re-arms no sooner than this (sim s) after it fired.</summary>
        [JsonPropertyName("cooldown")] public float Cooldown;
        /// <summary>Re-arm after firing (needs the condition to go false again); default once.</summary>
        [JsonPropertyName("repeat")] public bool Repeat;
        /// <summary>A repeating trigger stops after this many fires; 0 = unlimited.</summary>
        [JsonPropertyName("maxFires")] public int MaxFires;
        /// <summary>CE-4166 — a condition already TRUE when the trigger arms counts as an edge (default: it does not).</summary>
        [JsonPropertyName("fireIfTrueWhenArmed")] public bool FireIfTrueWhenArmed;
        /// <summary>⭐ S6 G-4 — with <see cref="Repeat"/>: when the cooldown ends and the condition is STILL true, fire again (the periodic rule: "every 10 s while held");
        /// without it a repeat needs the condition to go false and rise again (T2). <see cref="MaxFires"/> still caps it.</summary>
        [JsonPropertyName("whileTrue")] public bool WhileTrue;
        /// <summary>The actions: <c>[{"act":"Message","args":{...},"bind":{...}?}, ...]</c>, run in order (SR-93). ⭐ Typed (SR-94): a step is a <c>BindableNode</c>, so the one param binder reaches its <c>bind</c>.</summary>
        [JsonPropertyName("do")] public System.Collections.Generic.List<Fdp.Toolkit.ScenarioRules.Actions.ActionStep>? Do;
    }

    /// <summary>⭐ E-2 (CE-4809): <c>HitsPerEnemy</c>: mean hits per enemy (all hits on enemies ÷ enemies of the lane); higher is better; default target 1. Scoped to the course run's lane (the measure's own episode tag).</summary>
    [ParamsDto]
    public struct HitsPerEnemyParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.HitsPerEnemy;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("target")] public float? Target;
    }

    /// <summary>⭐ E-2 (CE-4809): <c>FirstRoundHitRatio</c>: of the enemies fired at, the share whose FIRST round was a hit; higher is better; default target 0.5. Scoped to the course run's lane (the measure's own episode tag).</summary>
    [ParamsDto]
    public struct FirstRoundHitRatioParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.FirstRoundHitRatio;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("target")] public float? Target;
    }

    /// <summary>⭐ E-2 (CE-4809): <c>TimeToFirstHit</c>: mean seconds from an enemy first seen to the first round that hit him, over the enemies hit; lower is better; default target 3 s. Scoped to the course run's lane (the measure's own episode tag).</summary>
    [ParamsDto]
    public struct TimeToFirstHitParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.TimeToFirstHit;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("target")] public float? Target;
    }

    /// <summary>⭐ E-2 (CE-4809): <c>RoundsPerDown</c>: mean rounds fired at an enemy that fell (incapacitated or dead), over the enemies that fell; lower is better; default target 3. Scoped to the course run's lane (the measure's own episode tag).</summary>
    [ParamsDto]
    public struct RoundsPerDownParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.RoundsPerDown;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("target")] public float? Target;
    }

    /// <summary>⭐ E-2 (CE-4809): <c>TorsoHeadShare</c>: the share of the hits on enemies that struck head or torso; higher is better; default target 0.7. Scoped to the course run's lane (the measure's own episode tag).</summary>
    [ParamsDto]
    public struct TorsoHeadShareParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.TorsoHeadShare;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("target")] public float? Target;
    }

    /// <summary>⭐ E-2 (CE-4809): <c>NoShootHits</c>: how many rounds HIT a no-shoot figure (a civilian); REQUIRED, target 0, lower is better; its reason names the man. Scoped to the course run's lane (the measure's own episode tag).</summary>
    [ParamsDto]
    public struct NoShootHitsParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.NoShootHits;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("target")] public float? Target;
    }

    /// <summary>⭐ E-2 (CE-4809): <c>ExposureTime</c>: mean seconds an enemy stood seen, from first seen to down (or the run's end), over the enemies seen; lower is better; default target 8 s. Scoped to the course run's lane (the measure's own episode tag).</summary>
    [ParamsDto]
    public struct ExposureTimeParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.ExposureTime;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("target")] public float? Target;
    }

    /// <summary>⭐ FC-S1 (CE-4824; FC-8): <c>TrackingError</c>: the mean angle (milliradians) between the fire-control device's laid direction and the figure it tracked, over the samples taken at 4 Hz while its trigger was held (the figures' rows' <c>Track</c> rings); lower is better; default target 15 mrad. Scoped to the course run's lane (the measure's own episode tag).</summary>
    [ParamsDto]
    public struct TrackingErrorParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.TrackingError;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("target")] public float? Target;
    }

    /// <summary>⭐ FC-S1 (CE-4824; FC-7): <c>BurstDiscipline</c>: the mean rounds per BURST (consecutive rounds of one weapon at one figure, each less than 0.4 s after the one before), over the bursts fired at enemies; lower is better; default target 5 rounds. Scoped to the course run's lane.</summary>
    [ParamsDto]
    public struct BurstDisciplineParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.BurstDiscipline;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("target")] public float? Target;
    }

    /// <summary>⭐ FC-S1 (CE-4824; FC-6): <c>ExposureUsed</c>: the mean share (0…1) of each closed exposure window of an enemy used before the first hit in it (no hit = 1); lower is better; default target 0.5. Scoped to the course run's lane.</summary>
    [ParamsDto]
    public struct ExposureUsedParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.ExposureUsed;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("target")] public float? Target;
    }

    /// <summary>⭐ FC-S1 (CE-4824; FC-9): <c>ProcedureOrder</c>: the procedure steps taken in order ÷ steps taken (0…1; POWER → ARM no earlier than the self-test's end → FIRE after ARM), read from the operated console's press counters; higher is better; default target 1.</summary>
    [ParamsDto]
    public struct ProcedureOrderParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.ProcedureOrder;
        [JsonPropertyName("common")] public ObjectiveCommon Common;
        [JsonPropertyName("target")] public float? Target;
    }
}
