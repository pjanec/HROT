using System;
using System.Runtime.InteropServices;

namespace Fdp.Toolkit.Utility
{
    // ── Attribute ──────────────────────────────────────────────────────────────────

    /// <summary>
    /// Marks a class as a Utility AI decision definition and supplies its catalog metadata.
    /// Apply to a class that also implements <see cref="IUtilityDecisionDefinition"/> and
    /// exposes a <c>public static void Build(IUtilityDecisionBuilder)</c> method.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
    public sealed class UtilityDecisionAttribute : Attribute
    {
        /// <summary>A stable GUID-style string used to derive the decision's integer ID via FNV-1a-32.</summary>
        public string AssetId     { get; }
        /// <summary>Human-readable name shown in tooling.</summary>
        public string DisplayName { get; }
        /// <summary>Category used to drive the correct evaluation path in the scorer.</summary>
        public DecisionKind Kind  { get; }
        /// <summary>Optional design-time category tag for the editor.</summary>
        public string Category    { get; }
        /// <summary>Score bonus applied to the currently-active posture before re-ranking (PostureSelect only).</summary>
        public float HysteresisBonus { get; }
        /// <summary>⭐ <c>CE-3069</c> G2 — optional: an enum whose member values are this decision's option ids, so tooling
        /// (the debug API's <c>/entities/{id}/utility</c>) can name an option (<c>typeof(Posture)</c>) instead of printing its
        /// number. A named property: the source generator reads constructor arguments only.</summary>
        public Type? OptionNames { get; set; }
        /// <summary>⭐ <c>CE-4395</c> (docs/DESIGN_Evaluation_Cost_And_Cadence.md §11g-2, approved 2026-11-10) — optional: re-score this
        /// decision for a unit at most every this many SIM seconds, staggered by entity index, and at once when the unit's senses change
        /// (<c>SensorChangedEvent</c>); between, the last result is returned (<see cref="DecisionCadence"/>). 0 = every call (the default).
        /// ⚠ A named property: the generated catalog (ctor arguments only) does not carry it — there the decision scores every call.</summary>
        public double CadenceSeconds { get; set; }
        /// <summary>⭐ <c>CE-2540</c> (R-2158; user `2026-12-12`: "adding some time gate to avoid repeating the undesired changes … let's try it") — optional, option
        /// decisions only: once the winner SWITCHES, the new winner is kept for at least this many SIM seconds while it still scores above 0 (a commitment
        /// gate — the standard cure for a utility decision that flips each time its inputs wobble). 0 = no gate (the default). Needs a caller that keeps the
        /// switch time (<c>UtilityChoice.Since</c>).</summary>
        public double HoldSeconds { get; set; }

        public UtilityDecisionAttribute(string assetId, string displayName,
            DecisionKind kind, string category = "", float hysteresisBonus = 0f)
        {
            AssetId          = assetId;
            DisplayName      = displayName;
            Kind             = kind;
            Category         = category;
            HysteresisBonus  = hysteresisBonus;
        }
    }

    // ── Marker interface ───────────────────────────────────────────────────────────

    /// <summary>
    /// Marker interface; implementations must also carry <see cref="UtilityDecisionAttribute"/>
    /// and expose <c>public static void Build(IUtilityDecisionBuilder)</c>.
    /// </summary>
    public interface IUtilityDecisionDefinition { }

    // ── InputRef ───────────────────────────────────────────────────────────────────

    /// <summary>
    /// Lightweight descriptor for one Utility AI input: which reader to invoke, which
    /// entity role to bind, and any per-consideration parameters.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public readonly struct InputRef
    {
        /// <summary>Registered reader ID (FNV-1a-16 of the input name).</summary>
        public readonly ushort       InputId;
        /// <summary>Which entity role this input reads from.</summary>
        public readonly InputContext Context;
        /// <summary>Per-consideration parameters (sensor blueprint ID, max range, mount index, etc.).</summary>
        public readonly InputParams  Params;

        public InputRef(ushort inputId, InputContext context = default, InputParams @params = default)
        {
            InputId = inputId;
            Context = context;
            Params  = @params;
        }
    }

    // ── In factory class ───────────────────────────────────────────────────────────

    /// <summary>
    /// Factory methods for all 17 standard Utility AI inputs.
    /// Each method returns an <see cref="InputRef"/> that encodes which reader to invoke
    /// and which entity role provides the data.
    /// </summary>
    public static partial class In
    {
        // ── Group C: EQS ──────────────────────────────────────────────────────────

        /// <summary>
        /// Top EQS result score for the sensor running the template whose AssetId is
        /// <paramref name="templateAssetId"/> (e.g. <c>FindCoverFromTarget.AssetId</c>).
        /// </summary>
        /// <exception cref="ArgumentException"><paramref name="templateAssetId"/> is not a GUID.</exception>
        public static InputRef EqsTopScore(string templateAssetId, InputContext ctx = InputContext.Self)
            => new InputRef(StandardInputIds.EqsTopScore, ctx,
                new InputParams { BlueprintId = EqsTemplateId(templateAssetId) });

        /// <summary>
        /// Fraction of EQS result slots filled for the sensor running the template whose AssetId is
        /// <paramref name="templateAssetId"/>.
        /// </summary>
        /// <exception cref="ArgumentException"><paramref name="templateAssetId"/> is not a GUID.</exception>
        public static InputRef EqsResultCount(string templateAssetId, InputContext ctx = InputContext.Self)
            => new InputRef(StandardInputIds.EqsResultCount, ctx,
                new InputParams { BlueprintId = EqsTemplateId(templateAssetId) });

        /// <summary>
        /// ⭐ <c>CE-2046</c> — the id an EQS sensor running this template carries:
        /// <see cref="global::Fdp.Toolkit.Spatial.Eqs.EqsTemplateRegistry.BlueprintIdOf"/> of the AssetId (EQS §6.2).
        /// ⛔ It hashed the template's NAME, which no sensor carries, so <c>EqsTopScore</c> read 0 for every real sensor.
        /// 📄 <c>DESIGN_Unified_Behaviour_Run.md</c> "S8i".
        /// </summary>
        /// <exception cref="ArgumentException"><paramref name="templateAssetId"/> is not a GUID.</exception>
        public static uint EqsTemplateId(string templateAssetId)
        {
            if (!Guid.TryParse(templateAssetId, out var assetId))
                throw new ArgumentException(
                    $"An EQS input names its template by the template's AssetId GUID (e.g. FindCoverFromTarget.AssetId); " +
                    $"'{templateAssetId}' is not a GUID.", nameof(templateAssetId));
            return global::Fdp.Toolkit.Spatial.Eqs.EqsTemplateRegistry.BlueprintIdOf(assetId);
        }

        // ── Group D: misc ─────────────────────────────────────────────────────────

        /// <summary>Injects a design-time constant via Params.MaxRange.</summary>
        public static InputRef Constant(float value, InputContext ctx = InputContext.Self)
            => new InputRef(StandardInputIds.Constant, ctx, new InputParams { MaxRange = value });

        // ── Hashing helper ────────────────────────────────────────────────────────

        /// <summary>
        /// FNV-1a-32 hash of <paramref name="name"/>.
        /// Used to derive blueprint IDs and decision asset IDs.
        /// </summary>
        public static uint Fnv1a32(string name)
            => global::Fdp.Toolkit.Behavior.Shared.UtilityIdHash.Fnv1a32(name);   // ⭐ CE-2035 — was the low byte only
    }

    // ── Curve presets ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Named <see cref="ResponseCurve"/> presets for use in decision builder expressions.
    /// </summary>
    public static class Curve
    {
        /// <summary>y = x</summary>
        public static readonly ResponseCurve Linear          = new ResponseCurve(CurveKind.Linear);
        /// <summary>y = 1 - x</summary>
        public static readonly ResponseCurve InverseLinear   = new ResponseCurve(CurveKind.InverseLinear);
        /// <summary>y = x >= XShift ? 1 : 0 (XShift = 0.5)</summary>
        public static readonly ResponseCurve Threshold       = new ResponseCurve(CurveKind.Threshold, xShift: 0.5f);
        /// <summary>Bell curve peaking at input = 1.0; exp(-8*(x-1)^2)</summary>
        public static readonly ResponseCurve Bell            = new ResponseCurve(CurveKind.Bell, slope: 1f, exponent: 8f, xShift: 1.0f);
        /// <summary>y = x >= XShift ? Slope : 0 (XShift = 0.5, Slope = 1)</summary>
        public static readonly ResponseCurve Step            = new ResponseCurve(CurveKind.Step, slope: 1f, xShift: 0.5f);
        /// <summary>Standard S-curve logistic function.</summary>
        public static readonly ResponseCurve Logistic        = new ResponseCurve(CurveKind.Logistic);
        /// <summary>y = x^2</summary>
        public static readonly ResponseCurve Quadratic       = new ResponseCurve(CurveKind.Quadratic);
        /// <summary>y = 1 - x^2</summary>
        public static readonly ResponseCurve InverseQuadratic = new ResponseCurve(CurveKind.InverseQuadratic);

        /// <summary>Returns a linear curve scaled by <paramref name="slope"/>.</summary>
        public static ResponseCurve WithSlope(CurveKind kind, float slope)
            => new ResponseCurve(kind, slope: slope);
    }

    // ── Context aliases ────────────────────────────────────────────────────────────

    /// <summary>
    /// Compile-time aliases for <see cref="InputContext"/> enum values.
    /// </summary>
    public static class Ctx
    {
        public const InputContext Self      = InputContext.Self;
        public const InputContext Target    = InputContext.Target;
        public const InputContext Leader    = InputContext.Leader;
        public const InputContext Candidate = InputContext.Candidate;
    }

    // ── Builder interfaces ─────────────────────────────────────────────────────────

    /// <summary>Fluent builder for one option's consideration list.</summary>
    public interface IUtilityOptionBuilder
    {
        /// <summary>
        /// Appends a consideration (input reader + weight + response curve) to this option.
        /// </summary>
        IUtilityOptionBuilder Consider(InputRef input, float weight, ResponseCurve curve);

        /// <summary>
        /// ⭐ <c>CE-2271</c> (R-2075) — appends a MODIFIER: <c>curve(input) ^ weight</c> multiplies the option's score after its aggregate,
        /// outside the product's compensation (<see cref="ConsiderationFlags.Modifier"/>) — 1.0 leaves the score exactly as it was.
        /// </summary>
        IUtilityOptionBuilder Modify(InputRef input, float weight, ResponseCurve curve);
    }

    /// <summary>Fluent builder for a <see cref="UtilityDecisionDef"/>.</summary>
    public interface IUtilityDecisionBuilder
    {
        /// <summary>
        /// Adds a named option (e.g. a posture or weapon variant).
        /// <paramref name="optionId"/> must fit in a byte (D-05).
        /// </summary>
        IUtilityDecisionBuilder Option(ushort optionId, ScoringMode mode,
            Action<IUtilityOptionBuilder> configure);

        /// <summary>
        /// Adds the single candidate option used by ThreatRanking and WeaponSelection decisions
        /// (OptionId = 0; called once per candidate during evaluation).
        /// </summary>
        IUtilityDecisionBuilder CandidateOption(ScoringMode mode,
            Action<IUtilityOptionBuilder> configure);
    }

    // ── Concrete builder ───────────────────────────────────────────────────────────

    /// <summary>
    /// Concrete implementation of the fluent decision builder.
    /// Accumulates options/considerations and emits a <see cref="UtilityDecisionDef"/> on
    /// request. Not thread-safe; intended for single-threaded startup registration only.
    /// </summary>
    public sealed class UtilityDecisionBuilder : IUtilityDecisionBuilder, IUtilityOptionBuilder
    {
        private readonly System.Collections.Generic.List<UtilityOption> _options = new();
        private System.Collections.Generic.List<UtilityConsideration>? _current;

        /// <inheritdoc/>
        public IUtilityDecisionBuilder Option(ushort optionId, ScoringMode mode,
            Action<IUtilityOptionBuilder> configure)
        {
            System.Diagnostics.Debug.Assert(optionId <= byte.MaxValue,
                $"OptionId {optionId} exceeds byte.MaxValue; trace records use a byte field.");
            _current = new System.Collections.Generic.List<UtilityConsideration>();
            configure(this);
            _options.Add(new UtilityOption
            {
                OptionId       = optionId,
                Mode           = mode,
                Considerations = _current.ToArray()
            });
            _current = null;
            return this;
        }

        /// <inheritdoc/>
        public IUtilityDecisionBuilder CandidateOption(ScoringMode mode,
            Action<IUtilityOptionBuilder> configure)
            => Option(0, mode, configure);

        /// <inheritdoc/>
        public IUtilityOptionBuilder Consider(InputRef input, float weight, ResponseCurve curve)
        {
            _current!.Add(new UtilityConsideration(
                inputId:  input.InputId,
                context:  input.Context,
                weight:   weight,
                curve:    curve,
                @params:  input.Params));
            return this;
        }

        /// <inheritdoc/>
        public IUtilityOptionBuilder Modify(InputRef input, float weight, ResponseCurve curve)
        {
            _current!.Add(new UtilityConsideration(
                inputId:  input.InputId,
                context:  input.Context,
                weight:   weight,
                curve:    curve,
                @params:  input.Params,
                flags:    ConsiderationFlags.Modifier));
            return this;
        }

        /// <summary>
        /// Produces a <see cref="UtilityDecisionDef"/> from the accumulated options and the
        /// supplied <paramref name="attr"/> metadata.
        /// </summary>
        public UtilityDecisionDef Build(UtilityDecisionAttribute attr)
        {
            return new UtilityDecisionDef
            {
                BlueprintId = ComputeId(attr.AssetId),
                Kind        = attr.Kind,
                Options     = _options.ToArray(),
                DebugName   = attr.DisplayName,
                AssetId     = attr.AssetId,     // ⭐ CE-2068 — what a UtilityDecisionRef saves as
                OptionNames = attr.OptionNames, // ⭐ CE-3069 G2 — names the options in the debug API
                CadenceSeconds = attr.CadenceSeconds, // ⭐ CE-4395 — re-scored at a cadence (DecisionCadence)
                HoldSeconds = attr.HoldSeconds,       // ⭐ CE-2540 (R-2158) — a new winner is kept this long
            };
        }

        /// <summary>
        /// Derives the integer decision ID from <paramref name="assetId"/> via FNV-1a-32,
        /// matching <see cref="UtilityDecisionCatalog.ComputeId"/>.
        /// </summary>
        public static int ComputeId(string assetId) => (int)In.Fnv1a32(assetId);
    }
}
