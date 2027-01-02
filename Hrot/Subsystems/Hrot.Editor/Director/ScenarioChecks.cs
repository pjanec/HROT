using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using Fdp.Core;
using Hrot.UI.Common.Map3D.Director;
using Hrot.Training.Station;

namespace Hrot.Editor.Director
{
    /// <summary>
    /// ⭐ <c>CE-4042</c> (docs/DESIGN_Scenario_Regression.md §3) — one cue of a scenario's checks: a take anchor (<see cref="Spec"/>, judged by
    /// <see cref="AnchorBook.HoldsFor"/> for the state cues) or one of the two the verifier adds — <c>field</c> (a component value by
    /// <see cref="Path"/>) and a <c>shot</c> / <c>blast</c> row filtered by <see cref="Where"/>.
    /// </summary>
    public sealed record CheckCue
    {
        public AnchorSpec Spec { get; init; } = new();
        /// <summary><c>shot</c> / <c>blast</c>: the row's fields that must match (<c>"penetration": [">", 400]</c> or <c>"field": value</c>).</summary>
        public IReadOnlyList<(string Field, string Op, JsonNode? Value)> Where { get; init; } = Array.Empty<(string, string, JsonNode?)>();
        /// <summary><c>shot</c>: the round STRUCK this unit.</summary>
        public string? Hit { get; init; }
        /// <summary><c>field</c>: <c>Component.Field[.Sub]</c> in the entity dump's <c>Components</c>.</summary>
        public string? Path { get; init; }
        public string Op { get; init; } = "==";
        /// <summary><c>field</c>: the value compared with; <c>"$now"</c> is the sim time of the sample.</summary>
        public JsonNode? Value { get; init; }
        /// <summary><c>field</c>: <c>any</c> (default) · <c>all</c> · <c>atLeast:n</c> of the units <see cref="AnchorSpec.Who"/> names.</summary>
        public string Quantifier { get; init; } = "any";
        /// <summary>⭐ <c>CE-13499</c> — a <c>radio</c> cue: this stands in the line's words; <see cref="Overlap"/>: it began while another was on air.</summary>
        public string? Says { get; init; }
        public bool Overlap { get; init; }
        /// <summary><c>field</c> (agg-behaviors, R-8320): the ELEMENT count of a path with a <c>*</c> part (<c>UnitSlotTable.Slots.*.Health</c>) — the cue holds for a unit when at least this many
        /// elements of the array satisfy the comparison (default 1). A path with no <c>*</c> ignores it.</summary>
        public int Elements { get; init; } = 1;
        /// <summary>⭐ <c>CE-4624</c> <c>knowledge</c>: the SIDE whose knowledge of the field <see cref="AnchorSpec.Who"/> names is read (a <c>ForceId</c> name).</summary>
        public string? Side { get; init; }
        /// <summary>⭐ CE-10002 (air combat RV-15, R-10012) <c>far</c> / <c>close</c>: the unit measured from (a name or <c>*part</c>; else <see cref="AnchorSpec.Point"/>)
        /// and the distance (m): <c>far</c> holds when some unit <see cref="AnchorSpec.Who"/> names is MORE than <see cref="M"/> from it, <c>close</c>
        /// when within it. From a unit: 3-D; from a point: horizontal.</summary>
        public string? From { get; init; }
        public float M { get; init; }
        /// <summary>⭐ <c>CE-13290</c> (§25) — <c>"point": "@Key"</c>: the point is the position, each sample, of the entity whose <c>RefKey</c> is this (without the <c>@</c>); <see cref="AnchorSpec.Point"/> is then null.</summary>
        public string? PointKey { get; init; }
        /// <summary>⭐ <c>CE-13290</c> <c>grows</c>: <c>"from": [x, y]</c> — the place the distance is measured from (else <see cref="From"/> or the point).</summary>
        public System.Numerics.Vector2? FromPoint { get; init; }
        /// <summary>⭐ <c>CE-13290</c> <c>grows</c>: <c>"by"</c> — the metres the distance must have grown since <see cref="Since"/>.</summary>
        public double GrowBy { get; init; }
        /// <summary>⭐ <c>CE-13290</c> <c>edge</c>: the SUMO edge id.</summary>
        public string? Edge { get; init; }
        /// <summary>⭐ <c>CE-13290</c> <c>door</c>: the door's <c>doorId</c> in the building <see cref="Building"/>.</summary>
        public string? Door { get; init; }
        /// <summary>⭐ <c>CE-9009</c> <c>between</c>: the corridor's far end (a name or <c>*part</c>); <see cref="From"/> is its near end, <see cref="M"/> its
        /// half-width (m), <see cref="Margin"/> the length at each end left to the two units' own bodies (m, default 3).</summary>
        public string? To { get; init; }
        public float Margin { get; init; } = 3f;
        /// <summary>⭐ <c>CE-5033</c> <c>window</c>: the building whose glazed windows are read (its terrain key <c>"&lt;terrain&gt;/&lt;label&gt;"</c> or its label).</summary>
        public string? Building { get; init; }
        /// <summary>⭐ <c>CE-4672</c> <c>field</c>: judge only the DEAD units the name matches (<c>Health.Current</c> ≤ 0) — "no behaviour on a dead man".</summary>
        public bool Dead { get; init; }
        /// <summary>⭐ <c>CE-8316</c> <c>cover</c>: a unit lying PRONE uses the ground — it counts as in cover, never as standing in the open ("never STANDS
        /// wholly in the open": a fire-and-movement half lies prone to suppress while the other half bounds).</summary>
        public bool Upright { get; init; }
        /// <summary>⭐ <c>CE-2443</c> (mf-clear-lane-and-cross) <c>field</c>: more conditions the SAME unit must meet too (<c>"also": [{"path", "op", "value"}, …]</c>) —
        /// e.g. "a man in the field's x-span AND outside the lane's band". All must hold, on the unit's own components.</summary>
        public IReadOnlyList<(string Path, string Op, JsonNode? Value)> Also { get; init; } = Array.Empty<(string, string, JsonNode?)>();
        /// <summary>⭐ <c>CE-2455</c> (the urban fight suite, R-4277) — a STATE cue holds only once it has held at every sample for this long (s; 0 = at once).
        /// On a cue over several units (<c>cover</c>, <c>still</c>, <c>field</c>) each unit counts only once IT has held it that long — "a man stood in the open
        /// 15 s", never "the squad was open at 15 s of samples, a different man each time". On any other state cue: the cue itself.</summary>
        public double For { get; init; }
        /// <summary>⭐ <c>CE-2455</c> — <c>cover</c> / <c>still</c> / <c>field</c> / <c>bunched</c>: judge only the units still IN THE FIGHT (alive and not incapacitated —
        /// <c>Injury.StateOf</c>'s rule). 📌 A downed man lies still in the open by definition: without it he reads as an idle man (`2026-11-20`, the stair "stand-off").</summary>
        public bool Fighting { get; init; }
        /// <summary>⭐ <c>CE-13468</c> (coordinator's answer 1) — a <c>creep</c> gait cue counts only a walker FREE to stand: nobody within body contact
        /// (<c>CarKinematicsSystem.ContactDistanceM</c>, 0.4 m). A person in a crush may shuffle, as a real crush at a gate does.</summary>
        public bool Free { get; init; }
        /// <summary>⭐ <c>CE-2466</c> — <c>bunched</c>: the fewest men that make a knot (default 2). 📐 U2: the last two Red holding one corner 2.8 m apart is a
        /// buddy pair sharing cover, not a squad collapsed into a knot.</summary>
        public int Men { get; init; } = 2;
        /// <summary>⭐ <c>CE-2476</c> <c>perceives</c> (Sensing §8.6e): the REAL enemies (a name or <c>*part</c>) a unit's beliefs are scored against.</summary>
        public string? Truth { get; init; }
        /// <summary>⭐ <c>CE-2476</c> <c>perceives</c>: which count is compared — <c>contacts</c> · <c>matched</c> · <c>missed</c> · <c>phantom</c> · <c>duplicate</c>
        /// (<see cref="PerceptionScore"/>).</summary>
        public string? Metric { get; init; }
        /// <summary>⭐ <c>CE-2476</c> <c>perceives</c>: <see cref="AnchorSpec.Who"/> names commanders, and their squad contact POOL is judged.</summary>
        public bool Squad { get; init; }
        /// <summary>⭐ <c>CE-2476</c> <c>perceives</c>: false skips a contact heard only through an opening (D-8 — "look there", not "he is there").</summary>
        public bool Through { get; init; } = true;
        /// <summary>⭐⭐ Simulated devices S1e-2 (DESIGN_Simulated_Devices §5a) — <c>field</c> with <c>memory</c>: the unit's <c>[UnitMemory]</c> struct of this
        /// NAME (<c>RangefinderState</c>) is read instead of its dumped components, <see cref="Path"/> naming its field (<c>"field": "LastRange"</c>); an entity
        /// field reads as the name of the unit it holds.</summary>
        public string? Memory { get; init; }
        /// <summary>⭐ S1e-2 <c>hud</c>: the source (a device, or a unit) whose HUD RUN a view bound to it draws.</summary>
        public string? Source { get; init; }
        /// <summary>⭐ <c>CE-4774</c> <c>heading</c> — <c>mount</c> (a device's <c>DevicePose.Orientation</c> yaw, relative to its carrier) or <c>world</c> (default).</summary>
        public string Frame { get; init; } = "world";
        /// <summary>⭐ <c>CE-4774</c> <c>heading</c> — the do-row / anchor / expectation whose time the turn is measured FROM.</summary>
        public string? Since { get; init; }
        /// <summary>⭐ CE-4751 <c>view</c> (SV-6) — the cabin position (scripted station number) whose display is judged.</summary>
        public int ViewStation { get; init; } = 1;
        /// <summary>⭐ CE-4751 <c>view</c> — <c>shared</c> (the cabin's picture, from the commander eyepoint) or <c>own</c> (the position's own monitor: the device its seat operates).</summary>
        public string? Display { get; init; }
        /// <summary>⭐ CE-4751 <c>view</c> — the unit whose heading the display's yaw is compared with (a name, <c>cabin:&lt;id&gt;</c> the vehicle, <c>trainee:&lt;row&gt;/device:n</c>); null = the label alone is judged.</summary>
        public string? YawOf { get; init; }
        /// <summary>⭐ CE-13446 (pl-open-lot ②) — a <c>heading</c> cue's ABSOLUTE compass heading (0 = north, 90 = east): the unit's heading is judged against it, not against a named time.</summary>
        public double? Yaw { get; init; }
        /// <summary>⭐ CE-13446 (pl-rush-hour ①) — an <c>exists</c> cue that counts every distinct entity the name has matched SINCE THE RUN BEGAN (alive then), not only the live ones now: trips whose cars are gone.</summary>
        public bool Ever { get; init; }
        /// <summary>⭐ CE-4751 <c>view</c> — how many degrees the display's yaw may differ from <see cref="YawOf"/>'s (default 1).</summary>
        public double Tol { get; init; } = 1d;
        /// <summary>⭐⭐ CE-4754 <c>hud</c>: <c>"element": "hud.own-evaluation"</c> — read the PLAYER HUD's element (the rows <c>PlayerHudLayer.Compose</c> builds for the man the
        /// source station drives — the same model the HUD draws) instead of a device's HUD run: <c>count</c> = its rows, <c>text</c> = a row's <c>"&lt;name&gt; &lt;value&gt;"</c>.</summary>
        public string? Element { get; init; }
        /// <summary>⭐ CE-4754 — the Player-HUD elements a <c>hud</c> cue may read.</summary>
        public static readonly IReadOnlyList<string> HudElements = new[] { Hrot.Common.Infrastructure.HudFeatures.OwnEvaluation };
        /// <summary>⭐ S1e-2 <c>hud</c>: <c>"text": [op, value]</c> — some text of the run compares (<c>contains</c> …).</summary>
        public (string Op, JsonNode? Value)? Text { get; init; }
        /// <summary>⭐ CE-2504 — <c>request</c>: the outcome's reason as <c>[op, text]</c> (e.g. <c>["contains", "not in this type"]</c>).</summary>
        public (string Op, JsonNode? Value)? Reason { get; init; }
        /// <summary>⭐ S1e-2 <c>hud</c>: <c>"count": [op, n]</c> — the run's primitive count compares (<c>[">", 0]</c>: the view shows the source's HUD).</summary>
        public (string Op, JsonNode? Value)? Count { get; init; }
        /// <summary>⭐ <c>CE-13495</c> <c>fire</c>: <c>"strength": [op, value]</c> — the STRONGEST burning spot's intensity near the point (0 when none burns) compares.
        /// <c>["&lt;=", 0.6]</c>: the fire there is down to six tenths or less.</summary>
        public (string Op, JsonNode? Value)? Strength { get; init; }
        /// <summary>⭐ U-3 <c>gizmo</c>: <c>"inReview": true | false</c> — the cue holds only while the cluster IS (or is NOT) showing a review (the same read the <c>training</c> cue's <c>flow(n).review</c> makes), so a count is tied to the review frames, whose <c>rel</c> no <c>after</c> row can name.</summary>
        public bool? InReview { get; init; }
        /// <summary>⭐ <c>CE-2539</c> (DESIGN_Combat_Realism_Pack §4) — <c>flicker</c>: what flickers, <c>stance</c> (the brain's <c>StanceIntent.TargetStance</c>) or
        /// <c>heading</c> (the body's yaw reversing); ⭐ <c>CE-13436</c> — or <c>field</c>: the value at <see cref="Path"/> (a beacon going on and off).</summary>
        public string? What { get; init; }
        /// <summary>⭐ <c>CE-13436</c> <c>flicker field</c>: only these bits of a whole-number value count (the beacon's bit, not the siren's); 0 = the whole value.</summary>
        public int Mask { get; init; }
        /// <summary>⭐ CE-2539 <c>flicker</c>: how many changes (stance) or reversals (heading) within <see cref="Over"/> make a flicker.</summary>
        public int Changes { get; init; }
        /// <summary>⭐ CE-2539 <c>flicker</c>: the window (s) the changes are counted over.</summary>
        public double Over { get; init; }
        /// <summary>⭐ CE-2539 <c>flicker heading</c>: the smallest swing (degrees) that counts as a turn.</summary>
        public double Deg { get; init; } = 45d;
        /// <summary>⭐ <c>CE-13436</c> <c>close</c>: at least this many of the units <c>who</c> names stand within <see cref="M"/> of the SAME live unit <see cref="From"/> names (0: not asked).</summary>
        public int Around { get; init; }
        /// <summary>⭐ <c>CE-13436</c> <c>close</c>: only the units making this gesture count (<c>Demeanour.Kind</c>, e.g. <c>Treating</c>).</summary>
        public string? Gesturing { get; init; }
        /// <summary>⭐ CE-2539 <c>slow</c>: the pace (m/s) under which a moving man is slow.</summary>
        public double Speed { get; init; }

        // ── ⭐⭐ CE-13146 — fighting aboard a moving vehicle (docs/DESIGN_Scenario_Regression.md §3) ──

        /// <summary><c>near</c>: <c>point</c> is in THIS vehicle's own frame (x forward, y left, z up; origin its <c>SimTransform</c>).</summary>
        public string? In { get; init; }
        /// <summary><c>aboard</c> / <c>throughwall</c> / <c>window</c>: the vehicle; <c>bearing</c>: the enemy (names or <c>*part</c>).</summary>
        public string? Of { get; init; }
        /// <summary><c>aboard</c>: <c>standing</c> (has <c>Aboard</c>) · <c>seated</c> (<c>IsEmbarkedTag</c>) · <c>any</c>.</summary>
        public string How { get; init; } = "any";
        /// <summary><c>bearing</c>: the absolute angle (0..180°) between the unit's heading and the direction to the nearest <see cref="Of"/> unit.</summary>
        public float Min { get; init; }
        /// <summary>⭐ <c>CE-13461</c> — also <c>flicker what: heading</c>: a swing larger than this is a turn (a street corner), not a swing; 180 = every one counts.</summary>
        public float Max { get; init; } = 180f;
        /// <summary><c>bearing</c>: the distance to that unit is at most this (m); null = any.</summary>
        public float? WithinM { get; init; }
        /// <summary>⭐ <c>CE-13049</c> (the trench realism steer row 3) — <c>blast</c>: the burst counts only when a live unit named <see cref="VictimsWho"/>
        /// stood within <see cref="VictimsWithinM"/> of its point when it burst (hurt or not) — <c>never</c> it says "no friend in its radius".</summary>
        public string? VictimsWho { get; init; }
        public float VictimsWithinM { get; init; }
        /// <summary><c>bearing</c>: the distance to that unit is at least this (m); null = any.</summary>
        public float? BeyondM { get; init; }
        /// <summary><c>share</c>: the state cue whose share of the window's time is judged.</summary>
        public CheckCue? Inner { get; init; }
        /// <summary>The cue counts only while THIS state cue holds (for an event cue: the event's time falls in a sample interval in which it held);
        /// on a <c>share</c> cue, the time that counts.</summary>
        public CheckCue? While { get; init; }
        /// <summary>⭐ <c>CE-13049</c> (the trench realism steer, row 2) — <c>field</c> <c>sinceEach</c>: each unit is judged only FROM the first sample at which this field cue held FOR
        /// HIM (and from then on, whatever it does) — "an attacker who has entered (FightingPositionOccupant.Depth &gt; 0.5) never stands on top again".</summary>
        public CheckCue? SinceEach { get; init; }
        /// <summary><c>share</c>: the least sim seconds of counted time the verdict needs (else false).</summary>
        public double AtLeastSeconds { get; init; } = 5d;
        /// <summary><c>shot</c>: a PASSED crossing of the round's row has this text in its kind or material.</summary>
        public string? ThroughText { get; init; }
        /// <summary><c>shot</c>: no PASSED crossing of the round's row has this text in its kind or material.</summary>
        public string? NotThrough { get; init; }

        public string On => Spec.On;

        /// <summary>True for a cue that is a moment, not a state (<c>shot</c> · <c>hit</c> · <c>blast</c> · <c>report</c>).</summary>
        public static bool IsEvent(string on) => on is "shot" or "hit" or "blast" or "report" or "radio";

        /// <summary>This cue and the cues inside it (<see cref="While"/>, <see cref="Inner"/>).</summary>
        /// <summary>⭐ <c>CE-5130</c> (docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §7a) <c>route</c> — the SHAPE of the path the unit's mover holds for its
        /// order: <see cref="Planned"/> (a whole one, ending at the order's point) · <see cref="RouteLength"/> (m) · <see cref="Ends"/> / <see cref="Passes"/> (within
        /// <see cref="AnchorSpec.Within"/> of the point) · <see cref="Avoids"/> (nowhere within it).</summary>
        public bool? Planned { get; init; }
        public (string Op, JsonNode? Value)? RouteLength { get; init; }
        public System.Numerics.Vector2? Ends { get; init; }
        public System.Numerics.Vector2? Passes { get; init; }
        public System.Numerics.Vector2? Avoids { get; init; }

        public IEnumerable<CheckCue> Tree()
        {
            yield return this;
            if (While != null) foreach (var c in While.Tree()) yield return c;
            if (Inner != null) foreach (var c in Inner.Tree()) yield return c;
        }

        /// <summary>The cues a check may use: the take's nine, <c>field</c> and ⭐ <c>knowledge</c> (CE-4624 — what a side knows of a minefield:
        /// <c>"is": "Marked"</c>, or a cell state — <c>Suspected</c> / <c>KnownClear</c> / <c>KnownMined</c> / <c>Unknown</c> — counted and compared by
        /// <c>op</c> / <c>value</c>, default <c>&gt;= 1</c>).</summary>
        /// <summary>⭐ CE-2504 — what a <c>request</c> cue's <c>is</c> may name: the edit outcome's status.</summary>
        public static readonly IReadOnlyList<string> RequestStates = new[] { "Applied", "Refused", "Pending" };
        /// <summary>⭐ <c>CE-13383</c> — the cues whose <see cref="Quantifier"/> COUNTS the units the name matches (any · all · atLeast:n · atLeast:P%);
        /// any other cue refuses the key at load. Measured from the verifier: each of these reads <c>Quantified</c>.</summary>
        public static readonly IReadOnlyList<string> Counts = new[] { "near", "task", "side", "health", "embark", "gesture", "field", "aboard", "crossing", "throughwall", "bearing", "route",
            "far", "close", "grows", "indoors", "cover", "exists", "land", "heading", "grade", "still", "exposed", "flicker", "slow", "perceives", "pops", "inhull" };
        public static readonly IReadOnlyList<string> Kinds = AnchorSpec.Kinds.Concat(new[] { "field", "knowledge", "far", "close", "between", "window", "solid", "cover", "bunched", "still", "exposed", "perceives", "report", "radio", "hud", "training", "heading", "face", "gizmo", "view", "figure", "flight", "request", "flicker", "slow", "audio", "grade", "exists", "land", "aboard", "throughwall", "bearing", "share", "route", "fire", "grows", "indoors", "edge", "door", "crossing", "touch", "pops", "inhull" }).ToArray();   // ⭐ CE-13366 — a crossing (LinkTraversal): board, climb, ladder, shore, lift
        /// <summary>⭐ <c>CE-4672</c> <c>cover</c>: <c>in</c> — a cover point (the terrain's cover database) within <see cref="M"/> of the unit; <c>open</c> — none.</summary>
        public static readonly IReadOnlyList<string> CoverStates = new[] { "in", "open" };
        /// <summary>⭐ <c>CE-13290</c> — what an <c>edge</c> cue's <c>is</c> may say: the SUMO edge is closed (a fallen bridge, a block) or open.</summary>
        public static readonly IReadOnlyList<string> EdgeStates = new[] { "closed", "open" };
        /// <summary>⭐ <c>CE-13290</c> — what a <c>door</c> cue's <c>is</c> may say.</summary>
        public static readonly IReadOnlyList<string> DoorStateNames = Enum.GetNames<Fdp.Toolkit.Terrain.TerrainDoorState>();
        /// <summary>⭐ <c>CE-13113</c> — a <c>land</c> cue's states: on DRY ground, or standing in WATER (the terrain's water, the one rule <c>BridgeLaying.InWater</c>).</summary>
        public static readonly IReadOnlyList<string> LandStates = new[] { "dry", "water" };

        /// <summary>⭐ <c>CE-5033</c> (glass windows) — what a <c>window</c> cue's <c>is</c> may say: a pane never hit, cracked (1 or 2 hits; <c>n</c> = the count), broken.</summary>
        public static readonly IReadOnlyList<string> WindowStates = new[] { "intact", "cracked", "broken" };

        /// <summary>⭐ <c>CE-11116</c> (solid building collapse) — what a <c>solid</c> cue's <c>is</c> may say: the solid building (a garage, a shed) <c>standing</c> or <c>collapsed</c> (its record is in the world).</summary>
        public static readonly IReadOnlyList<string> SolidStates = new[] { "standing", "collapsed" };

        /// <summary>⭐ <c>CE-4624</c> — what a <c>knowledge</c> cue's <c>is</c> may say.</summary>
        public static readonly IReadOnlyList<string> KnowledgeStates = new[] { "Marked", "Suspected", "KnownClear", "KnownMined", "Unknown", "Lane" };   // ⭐ CE-2443 — Lane: the COUNT of cleared lanes the side holds on the field (MF-10)

        public static readonly IReadOnlyList<string> Ops = new[] { "==", "!=", "<", "<=", ">", ">=", "in", "contains" };

        public IEnumerable<string> Names() => Spec.Names().Concat(Hit != null ? new[] { Hit } : Array.Empty<string>())
            .Concat(From != null && !IsKey(From) ? new[] { From } : Array.Empty<string>())   // ⭐ CE-13290 — "@Key" is checked by Keys()
            .Concat(To != null && !IsKey(To) ? new[] { To } : Array.Empty<string>())
            .Concat(Source != null && On is not ("view" or "audio") && StationViewOf(Source) is null ? new[] { Source } : Array.Empty<string>())   // ⭐ CE-4751 — a view cue's source is a LABEL, not a unit
            .Concat(YawOf != null && !TraineeRef.Is(YawOf) && !CabinRef.Is(YawOf) ? new[] { YawOf } : Array.Empty<string>())
            .Concat(In != null ? new[] { In } : Array.Empty<string>())   // ⭐ CE-13146 — the vehicles and the inner cues' units
            .Concat(Of != null && !IsKey(Of) ? new[] { Of } : Array.Empty<string>())
            .Concat(While?.Names() ?? Array.Empty<string>())
            .Concat(Inner?.Names() ?? Array.Empty<string>());

        /// <summary>⭐ <c>CE-13290</c> — <c>"@Key"</c>: the entity whose <c>RefKey</c> is <c>Key</c>, where <c>point</c>, <c>from</c>, <c>to</c> or <c>of</c> is taken.</summary>
        public static bool IsKey(string? s) => s is { Length: > 1 } && s[0] == '@';

        /// <summary>⭐ <c>CE-13290</c> — every <c>@Key</c> this cue (and its <c>while</c> / inner cue) measures against, without the <c>@</c>.</summary>
        public IEnumerable<string> Keys()
        {
            foreach (var c in Tree())
            {
                if (c.PointKey != null) yield return c.PointKey;
                if (IsKey(c.From)) yield return c.From![1..];
                if (IsKey(c.To)) yield return c.To![1..];
                if (IsKey(c.Of)) yield return c.Of![1..];
            }
        }

        /// <summary>⭐ S1e-2 — a <c>hud</c> cue's source naming the station's VIEW (whatever it is bound to now), not a unit. Station 1's; see <see cref="StationViewOf"/>.</summary>
        public const string StationView = "station:1";

        /// <summary>⭐ CE-4724 (ST2-4) — the station a <c>station:&lt;n&gt;</c> source names (1…<see cref="ScenarioChecks.MaxScriptedStations"/>), or null when the source is a unit's name.</summary>
        public static int? StationViewOf(string? source)
        {
            const string prefix = "station:";
            if (source is null || !source.StartsWith(prefix, StringComparison.Ordinal)) return null;
            return int.TryParse(source.AsSpan(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out int n) && n is >= 1 and <= ScenarioChecks.MaxScriptedStations ? n : null;
        }
    }

    /// <summary>⭐ One expectation: the cue holds once in [<see cref="After"/>, <see cref="Before"/>], NEVER in it, or at the end.</summary>
    public sealed record Expectation
    {
        public string Name { get; init; } = "";
        public CheckCue Cue { get; init; } = new();
        public bool Never { get; init; }
        public bool AtEnd { get; init; }
        public AtExpr? After { get; init; }
        public AtExpr? Before { get; init; }
        /// <summary>⭐ Judged only when this anchor / action / expectation happened in the run; else the verdict is <c>skipped</c> (ok, no time) —
        /// for a line about an EVENT the run need not produce (📌 Bridgehead: "a civilian harmed fails the tree", once the fire-discipline fix
        /// CE-2379 stopped the accidental harm the row relied on).</summary>
        public string? If { get; init; }
        /// <summary>⭐ <c>CE-4693</c> — the mirror of <see cref="If"/>: judged only when this anchor / action / expectation did NOT happen; else <c>skipped</c>.
        /// For a scenario with two legitimate outcomes (📌 <c>bl-river-crossing</c>: the sapper silenced ⇒ the bridge held and is recovered; his charge
        /// fired ⇒ the fall), each outcome's rows keyed on the same event.</summary>
        public string? Unless { get; init; }
        /// <summary>⭐ S1e-2 (DESIGN_Simulated_Devices §5a) — judged ONLY at the n-th paused frame of a <c>do: pause</c> (1 = the first): the sim time stands
        /// still there, the run's frames go on — so "the menu changed while time did not" is a row.</summary>
        public int? AtPausedFrame { get; init; }
    }

    /// <summary>
    /// ⭐⭐ Simulated devices S1e-2 (docs/designs/devices/DESIGN_Simulated_Devices.md §5a) — what a scripted TRAINEE does at a station: <c>possess</c> a
    /// unit (as the HTTP possess does), <c>control</c> the device the view shows (press buttons by their TKB NAME, set axes, aim the look at a unit or a
    /// point — through the SAME sender a keyboard or a replica fills), bind the <c>view</c> to a device (or the plain eye), or <c>pause</c>: hold the sim
    /// time for n frames while the run keeps stepping frames (the verifier samples every paused frame).
    /// </summary>
    public sealed record StationAction
    {
        /// <summary>possess · control · view · pause · ⭐ SD-S5v click · ⭐ SD-S5e body</summary>
        public string Kind { get; init; } = "";
        /// <summary>The station (1 = this node's own — the only one in the editor tier).</summary>
        public int Station { get; init; } = 1;
        /// <summary><c>possess</c>: the unit; <c>view</c>: the device (null = the plain eye).</summary>
        public string? Who { get; init; }
        /// <summary><c>control</c>: elements pressed once each, by the device type's element NAME (<c>DeviceDefDto.Elements</c>, D-142 — a switch steps).</summary>
        public IReadOnlyList<string> Press { get; init; } = Array.Empty<string>();
        /// <summary><c>control</c>: axis index (0–3) ⇒ value (−1…1), held for <see cref="For"/> s (0 = until changed).</summary>
        public IReadOnlyList<(int Axis, float Value)> Axes { get; init; } = Array.Empty<(int, float)>();
        /// <summary><c>control</c>: the look aims at this unit (its centre) …</summary>
        public string? AimAt { get; init; }
        /// <summary>… or at this world point.</summary>
        public System.Numerics.Vector3? AimPoint { get; init; }
        public double For { get; init; }
        /// <summary><c>pause</c>: how many frames the sim time is held.</summary>
        public int Frames { get; init; }
        /// <summary>⭐ SD-S5v <c>click</c>: the HUD button to click, by the element's NAME (its chip's PanelButton on the bound view's HUD).</summary>
        public string? Button { get; init; }
        /// <summary>SD-S4c <c>control</c>: buttons held DOWN (a trigger), by element NAME, released after <see cref="For"/> s (0 = until a <see cref="Release"/> names them) - the level a pad's held button sends.</summary>
        public IReadOnlyList<string> Hold { get; init; } = Array.Empty<string>();
        /// <summary>SD-S4c <c>control</c>: held buttons let go, by element NAME.</summary>
        public IReadOnlyList<string> Release { get; init; } = Array.Empty<string>();
        /// <summary>⭐ SD-S5e <c>body</c> (DESIGN_Simulated_Devices §3.10b D-180): the possessed BODY walks to this unit (its name) …</summary>
        public string? WalkTo { get; init; }
        /// <summary>… or to this world point (it stops within <c>ScriptedStation.ArriveM</c>).</summary>
        public System.Numerics.Vector3? WalkPoint { get; init; }
        /// <summary>⭐ CE-4810 G-4b <c>body</c>: <c>gait: "run"</c> — the walk is RUN (the body's Gait 0: the type's top speed, <c>CarKinematicsSystem</c>) instead of walked (Gait 1, the default); it holds for this and later walks until a walk says <c>gait: "walk"</c>.</summary>
        public bool? Run { get; init; }
        /// <summary>⭐ SD-S5e <c>body</c>: presses the body's USE (F / E) once on this unit (its name) — the primary verb the one rule offers (Take, Board, Open …).</summary>
        public string? UseOn { get; init; }
        /// <summary>⭐ <c>CE-13466</c> <c>body</c>: once he sits at the wheel (a <c>use</c> on a vehicle boarded him as its driver) the STATION drives the vehicle to this unit …</summary>
        public string? DriveTo { get; init; }
        /// <summary>… or to this world point (it stops within <c>ScriptedStation.DriveArriveM</c>).</summary>
        public System.Numerics.Vector3? DrivePoint { get; init; }
        /// <summary>⭐ CE-13062 (V-trench VT-12) <c>body</c>: <c>climb: true</c> — the body's UP key (Space; the frame's <c>Vertical</c> 1) is HELD from now on, <c>false</c> lets it go: at the foot of a climb link,
        /// facing it, he climbs out (the walker's rule, <c>ClimbReach</c>).</summary>
        public bool? Climb { get; init; }
        /// <summary>⭐ CE-4777 (§19) <c>control</c>: <c>handles: {traverse, elevation}</c> (each −1…1) — the cabin gunner's handles, for <see cref="For"/> s (0 = until changed); the device's look is then the
        /// <see cref="Fdp.Toolkit.Behavior.Devices.HandlesLookAdapter"/>'s, relative to its mount. <see cref="HandlesSet"/> with a null <see cref="Handles"/> is <c>handles: null</c> — the look goes back to the station.</summary>
        public (float Traverse, float Elevation)? Handles { get; init; }
        public bool HandlesSet { get; init; }
        /// <summary>⭐ B-1 (CE-4801) <c>control.aim</c> object form <c>{at, offsetMm}</c>: the aim point is moved on the plane facing the shooter — x to his right, y up, in millimetres (null = none).</summary>
        public System.Numerics.Vector2? AimOffsetMm { get; init; }
        /// <summary>⭐ B-1 <c>control.sway</c> was in the row (an object, or null = stop): a row without it keeps the previous sway.</summary>
        public bool SwaySet { get; init; }
        /// <summary>⭐ B-1 the sway's amplitude in milliradians (0 = none) …</summary>
        public float SwayAmplitudeMil { get; init; }
        /// <summary>… its frequency in Hz …</summary>
        public float SwayHz { get; init; }
        /// <summary>… and its seed (the phases).</summary>
        public int SwaySeed { get; init; } = 1;
    }

    /// <summary>
    /// ⭐ CE-4723 part 1 (docs/DESIGN_Scenario_Regression.md §13 TG-1) — a <c>training</c> do-row: a check-in made through the editor's training service (the
    /// scripted check-in source, stations §10) or a check-out of one the scenario made earlier. The answer is kept under the row's <c>name</c>.
    /// </summary>
    public sealed record TrainingAction
    {
        /// <summary>checkIn · checkOut</summary>
        public string Kind { get; init; } = "";
        public string Station { get; init; } = "";
        public string MilitaryId { get; init; } = "";
        public string? Position { get; init; }
        public IReadOnlyList<string> Replicas { get; init; } = Array.Empty<string>();
        /// <summary>⭐ CE-4737 (stations §23 LK-1) — <c>checkIn.links</c>: pairs of this check-in's replica ids whose devices are linked from their first frame.</summary>
        public IReadOnlyList<string[]> Links { get; init; } = Array.Empty<string[]>();
        /// <summary>⭐ CE-2522 (stations §24 PK-1a) — <c>checkIn.controls</c>: replica id → the NAME of the scenario drone its station commands; the verifier resolves the name to the LIVE network id (an authored id is never written, S8).</summary>
        public IReadOnlyList<(string Replica, string Drone)> Controls { get; init; } = Array.Empty<(string, string)>();
        public JsonObject? Params { get; init; }
        public Hrot.Training.Contracts.CheckInMode Mode { get; init; } = Hrot.Training.Contracts.CheckInMode.SelfTraining;
        /// <summary><c>checkOut</c>: the NAME of the checkIn row to check out.</summary>
        public string? CheckOutOf { get; init; }
        public string? Reason { get; init; }
        /// <summary>⭐ CE-4726c (§34 FC-2) — the station flow's rows: login · logOut · choose · start · back · giveUp · closeDebrief · bind. The station (1-based) the row acts on.</summary>
        public int FlowStation { get; init; } = 1;
        /// <summary><c>login</c>: his PIN.</summary>
        public string? Pin { get; init; }
        /// <summary><c>choose</c>: the plan step id (<c>N-1</c>).</summary>
        public string? StepId { get; init; }
        /// <summary><c>bind</c>: the stations.json id station <see cref="FlowStation"/> is bound to.</summary>
        public string? BindId { get; init; }
        /// <summary>⭐ CE-4727 MR-1 — <c>history</c>: records written to the RUN's temp store before the run (a fixture, never production data).</summary>
        public HistoryAction? History { get; init; }
        /// <summary>⭐ CE-4727 MR-2 — <c>offline</c>: the run's service link is down (true) or back (false).</summary>
        public bool Offline { get; init; }
        /// <summary>⭐ FS-G6 FR-4 — <c>reportReplica</c>: the check-in ROW whose replica <see cref="ReplicaId"/> is reported lost / back (<see cref="Lost"/>) through <c>ReportReplicaAsync</c>.</summary>
        public string? ReportOf { get; init; }
        public string? ReplicaId { get; init; }
        public bool Lost { get; init; }
        /// <summary>⭐ backend (CE-4728 / CE-4729 / CE-4732 / CE-4733 scenarios) — <c>deploy</c>: a request through station <see cref="FlowStation"/>'s deploy client (the raw wire the flow itself uses).</summary>
        public DeployAction? Deploy { get; init; }
        /// <summary>⭐ CE-3567 (training §50) — <c>instructor</c>: a plan call made as a dev-seed instructor through the run host's service.</summary>
        public InstructorAction? Instructor { get; init; }
    }

    /// <summary>
    /// ⭐ CE-3567 (training §50, backend; cross-lane: the checks grammar) — the <c>instructor</c> row: <c>{as, call, plan, draft?, on?, trainee?, step?, reason?}</c>. It logs in as <see cref="As"/> with the dev seed's password and makes
    /// the ONE call through the run host's embedded service (the one the HTTP face forwards to); the answer (<c>ok</c> or the refusal code) is kept under the row's name (<c>instructor(&lt;row&gt;).result</c>).
    /// </summary>
    public sealed record InstructorAction(string As, string Call, string Plan, JsonObject? Draft, bool? On, string? Trainee, string? Step, string? Reason, string? Name = null);

    /// <summary>
    /// ⭐ backend — the <c>deploy</c> row: <c>{station, stationId?, role | implicit, point?, kit?, side?, trainee?, checkIn? | checkInId?, twice?}</c> or <c>{station, leave: true}</c>.
    /// A GAME request when no <c>trainee</c> (the seat joins as a player); a TRAINEE request carries his key and a check-in (a row's, or a literal id the service does not know).
    /// </summary>
    public sealed record DeployAction(int Station, string? StationId, string? Role, long Implicit, string? Point, byte Kit, string? Side, string? Trainee, string? CheckInRow, string? CheckInId, bool Twice, bool Leave);

    /// <summary>⭐ CE-4723 part 1 (TG-2) — a <c>clock</c> do-row: moves the training service's clock ONLY (the sim time is untouched).</summary>
    public sealed record ClockAction
    {
        /// <summary><c>advance</c>: an ISO-8601 duration (<c>P1D</c>, <c>PT36H</c>).</summary>
        public TimeSpan? Advance { get; init; }
        /// <summary><c>set</c>: an absolute UTC time.</summary>
        public DateTime? SetUtc { get; init; }
    }

    /// <summary>⭐ FS-G6 (DESIGN_Scenario_Regression §14 FR-1) — a <c>replica</c> do-row: feeds the device replica <see cref="Id"/> serves, as its physical replica would (source Replica).</summary>
    public sealed record ReplicaAction
    {
        public string Id { get; init; } = "";
        public IReadOnlyList<string> Press { get; init; } = Array.Empty<string>();
        /// <summary>Axis element NAME ⇒ value (−1…1), held for <see cref="For"/> s (0 = until changed).</summary>
        public IReadOnlyList<(string Axis, float Value)> Axes { get; init; } = Array.Empty<(string, float)>();
        public double For { get; init; }
        /// <summary>true: the feed goes silent (no frame at all); false: it resumes; null: unchanged.</summary>
        public bool? Drop { get; init; }
        /// <summary>⭐ CE-4730 (stations §23 RS-2) — <c>heartbeat: true</c>: the replica feeds BEFORE any device exists (the station hears it, so a check-in sees it); the feed then flushes every run frame, as a live replica's adapter would.</summary>
        public bool Heartbeat { get; init; }
    }

    /// <summary>⭐ A change the check makes to the world at <see cref="At"/> (the old live checks' hand edits — wound a man, set an attribute).</summary>
    public sealed record CheckAction
    {
        public string? Name { get; init; }
        public AtExpr At { get; init; }
        public string Who { get; init; } = "";
        public string Component { get; init; } = "";
        public JsonObject Patch { get; init; } = new();
        /// <summary>⭐ CE-3494 F3 — an OPERATOR ORDER instead of a component patch: a <c>POST /orders</c> item (<c>kind</c>, <c>behavior</c>, <c>params</c> …)
        /// given to every unit <see cref="Who"/> names, through the same service the route uses. The verifier applies actions between steps, so the
        /// order is given while the world is paused — it takes effect at the next step (DESIGN_Unit_Intent.md R1).</summary>
        public JsonObject? Order { get; init; }
        /// <summary>⭐ CE-2504 (DESIGN_Malfunctions.md §8b) — an INSTRUCTOR's malfunction request: the <c>POST /entities/{id}/malfunction</c> body (<c>op</c>, <c>kind</c>, <c>severity</c>,
        /// <c>for</c>, <c>within</c>, <c>expected</c>, <c>row</c>) for the unit <see cref="Who"/> names; its request id is kept for the <c>request</c> cue.</summary>
        public JsonObject? Malfunction { get; init; }
        /// <summary>⭐ CE-3494 F3 — resume the unit's held (or halted) mission plan — the <c>POST /missions/{id}/resume</c> service.</summary>
        public bool Resume { get; init; }
        /// <summary>⭐ CE-13143 — the unit REPORTS to its superior as its staff would (the <c>POST /entities/{id}/reports</c> body: kind, subtype, at …).</summary>
        public JsonObject? Report { get; init; }
        /// <summary>⭐ CE-13428 — an <c>incident</c> row: the instructor inserts an incident (the <c>POST /incidents/insert</c> body).</summary>
        public JsonObject? Incident { get; init; }
        /// <summary>⭐ CE-11061 — REVIVE the unit (the Unit form's Revive, <c>POST /entities/{id}/revive</c>): back in the fight, through the edit framework.</summary>
        public bool Revive { get; init; }
        /// <summary>⭐ Living City S1 — an operator's door command (<c>"door": {building, door, verb}</c>): one <c>DoorCommandEvent</c> with no actor, as an operator's.</summary>
        public (string Building, string Door, Fdp.Toolkit.Terrain.DoorVerb Verb)? DoorCommand { get; init; }
        /// <summary>⭐ Living City S1 — an operator switches the unit's emergency beacon (<c>"lights": {who, beacon: "On"|"Off"}</c>): <c>VehicleRequests.SwitchBeacon</c>.</summary>
        public bool? Beacon { get; init; }
        /// <summary>⭐ S1e-2 — a trainee's action at a station (possess · control · view · pause) instead of a world edit.</summary>
        public StationAction? Station { get; init; }
        /// <summary>⭐ S1e-2 — applied on the n-th paused frame of a <c>do: pause</c> instead of at <see cref="At"/> (the sim time stands still there).</summary>
        public int? AtPausedFrame { get; init; }
        /// <summary>⭐ <c>after</c> + <c>frames</c> — applied on the <see cref="AfterFrames"/>-th rendered frame after the do-row named <see cref="AfterAction"/> landed, instead of at a time (a product review freezes the sim time).</summary>
        public string? AfterAction { get; init; }
        public int AfterFrames { get; init; }
        /// <summary>⭐ CE-4723 part 1 (TG-1) — a check-in / check-out through the editor's training service.</summary>
        public TrainingAction? Training { get; init; }
        /// <summary>⭐ CE-4723 part 1 (TG-2) — the training service's clock moved.</summary>
        public ClockAction? Clock { get; init; }
        /// <summary>⭐ FS-G6 — a fake replica's input (or its drop).</summary>
        public ReplicaAction? Replica { get; init; }
        /// <summary>⭐ CE-4767 (§18 ED-2) — an episode start / stop through the cluster master.</summary>
        public EpisodeAction? Episode { get; init; }
        /// <summary>⭐ CE-1996 / TI-4 — a person's input on the REAL UI (DESIGN_Simulated_User_Input §11): through the <c>/ui</c> service, in a windowed run.</summary>
        public UiAction? Ui { get; init; }
        /// <summary>⭐ CE-13322 — a PROBE: one EQS question asked of the production solver, its ranked answers put on named marker entities (IR-37, what the scene
        /// planner will do); a tester's input, never the scenario's story.</summary>
        public AskAction? Ask { get; init; }
    }

    /// <summary>
    /// ⭐ CE-13322 — <c>{"ask": {"template", "asker"?, "scene": [x, y, z?], "radius", "keepOut"?, "toward"?, "lane"?: [units], "mark": [units]}}</c>: the EQS template by class
    /// name, the sensor's context (asker = slot 0, scene = slot-1 point, toward = slot 2, lane = the sensor's context points). The i-th answer moves the i-th marker.
    /// </summary>
    public sealed record AskAction(string Template, string? Asker, System.Numerics.Vector3 Scene, float Radius, float KeepOut, string? Toward,
                                   IReadOnlyList<string> Lane, IReadOnlyList<string> Mark);

    /// <summary>
    /// ⭐ CE-1996 / TI-4 (DESIGN_Simulated_User_Input §8 / §11) — a <c>ui</c> do-row: exactly one of <c>{"command":"scenario.close"}</c> (⭐ CE-4814: a registered SHELL command by id — what a menu click runs; the <c>POST /editor/commands/{id}/invoke</c> code) ·
    /// <c>{"hud":"POWER"}</c> (click the bound device's HUD button by name) · <c>{"hudKey":"POWER"}</c> (its hotkey) · <c>{"key":"B"}</c> (a key press on the window) ·
    /// <c>{"click":{"x":…,"y":…}}</c> (a click on the map, window pixels) · ⭐ U-1c <c>{"mapClick":{"at":[x,y(,z)],"button":"left"|"right"}}</c> (a click at a WORLD point: the map camera's own
    /// <c>WorldToScreen</c> gives the pixel; refused when the point is off screen or a panel covers it) · ⭐ U-1c <c>{"mapView":"3d"|"2d"}</c> (View ▸ 2-D / 3-D Map) · <c>{"menu":{"who":"Observer","item":"Possess (FPS)"}}</c> (the unit's own map menu) ·
    /// <c>{"imgui":"Window/Label"}</c> (an ImGui widget by its ID path; ⭐ with <c>"type":"text"</c> and optionally <c>"enter":true</c> the text is TYPED into that field — the <c>/ui/imgui/type</c> route's code) · ⭐ SD-S7 R-1: <c>{"button":"left"}</c> (a click of that mouse button where the pointer IS — a
    /// person's LMB without guessing window pixels; the weapon device's trigger in the station's WEAPON mode).
    /// </summary>
    public sealed record UiAction
    {
        /// <summary><c>hud</c> · <c>hudKey</c> · <c>key</c> · <c>click</c> · <c>mapClick</c> · <c>button</c> · <c>menu</c> · <c>imgui</c>.</summary>
        public string Kind { get; init; } = "";
        /// <summary>The element, key, ImGui path or menu item.</summary>
        public string Value { get; init; } = "";
        /// <summary><c>menu</c>: the unit by name.</summary>
        public string? Who { get; init; }
        /// <summary>⭐ <c>imgui</c> only: the text TYPED into the field the path names (it is activated first) — null = a plain activation (a click).</summary>
        public string? Type { get; init; }
        /// <summary>⭐ <c>imgui</c> with <see cref="Type"/>: press Enter after the text.</summary>
        public bool Enter { get; init; }
        /// <summary><c>click</c>: window pixels.</summary>
        public float X { get; init; }
        public float Y { get; init; }
        /// <summary>⭐ U-1c <c>mapView</c> object form: the 3-D camera pose to show (look-at point, distance in metres, pitch and yaw in degrees — null ⇒ 35° down, north up). Null ⇒ the row is the <c>"3d"</c> / <c>"2d"</c> switch (<see cref="Value"/>).</summary>
        public MapViewPose? Pose { get; init; }
        /// <summary>⭐ U-1c <c>mapClick</c>: the WORLD point (x, y) and, optionally, its height; the mouse button (<c>left</c> / <c>right</c>).</summary>
        public float WorldX { get; init; }
        public float WorldY { get; init; }
        public float? WorldZ { get; init; }
        public string MapButton { get; init; } = "left";
    }

    /// <summary>⭐ U-1c — the 3-D map camera a <c>mapView</c> row shows: <see cref="LookAt"/> (x, y, z — the ground height by default 0), <see cref="Distance"/> m from it, <see cref="PitchDeg"/> (negative = looking down) and <see cref="YawDeg"/> (null ⇒ north up).</summary>
    public sealed record MapViewPose(float X, float Y, float Z, float Distance, float PitchDeg, float? YawDeg);

    /// <summary>⭐ CE-4767 (DESIGN_Scenario_Regression §18 ED-2) — an <c>episode</c> do-row: <c>start</c> (a <c>course</c> macro at the <c>RefKey</c> place <c>at</c>, or a <c>scenario</c>) or <c>stop</c>
    /// (<c>keep</c>: close and judge, remove nothing). The scenario NAMES the episode; its <see cref="EpisodeIdOf"/> is derived, so a re-run gets the same id.</summary>
    public sealed record EpisodeAction
    {
        /// <summary><c>start</c> | <c>stop</c>.</summary>
        public string Kind { get; init; } = "start";
        /// <summary>The episode's name in this scenario (what the <c>episode(&lt;name&gt;)</c> cue and a later stop name).</summary>
        public string EpisodeName { get; init; } = "";
        public string? Course { get; init; }
        public string? ScenarioId { get; init; }
        public string? At { get; init; }
        /// <summary>The macro's args as JSON (<c>{}</c> when none).</summary>
        public string ArgsJson { get; init; } = "{}";
        public bool Keep { get; init; }

        /// <summary>⭐ ED-2 — the episode's id: <c>uuidv5(uuidv5(nil, "episode-run:" + scenario), name)</c> (<see cref="Fdp.Toolkit.Scenario.EntityGuidDerivation"/>, the ONE rule): the same scenario and name give the same id in every run.</summary>
        public static Guid EpisodeIdOf(string scenario, string name)
            => Fdp.Toolkit.Scenario.EntityGuidDerivation.Derive(Fdp.Toolkit.Scenario.EntityGuidDerivation.Derive(Guid.Empty, "episode-run:" + scenario), name);
    }

    /// <summary>⭐ <c>CE-4042</c> — <c>scenarios/&lt;s&gt;/checks.json</c>: what a scenario must do, as data (§3).</summary>
    public sealed record ScenarioChecks
    {
        /// <summary>⭐ CE-4724 (ST2-1) — how many scripted stations a scenario may drive in the editor tier: station 1 is the node's own, 2…8 are further seats of it.</summary>
        public const int MaxScriptedStations = 8;

        public string Scenario { get; init; } = "";
        public double RunFor { get; init; } = 60d;
        /// <summary>Seconds between golden snapshots; null = no golden (a demo, §5).</summary>
        public double? GoldenEvery { get; init; }
        /// <summary>⭐ CE-4759 (DESIGN_Scenario_Regression §15 LV-1) — the scenario asks to be loaded LIVE in a verify run (<c>"live": true</c>), as a replay / review item is: a scripted check-in
        /// spawns its man only on an <c>OperatingLive</c> world. ⛔ A live run records no golden (LV-2): <c>live</c> with <c>golden</c> is refused when the checks load.</summary>
        public bool Live { get; init; }
        /// <summary>⭐ CE-2511 (DESIGN_Scenario_Macros §17.2) — <c>"variant": N</c> with <c>"live": true</c>: the live run loads THAT run variant (the <c>$variant</c> arg) instead of 0 (as
        /// authored, AQ108 D24) — a scenario that proves a variant's draw names the variant it proves, so the run stays the same every time.</summary>
        public int Variant { get; init; }
        /// <summary>⭐ CE-4746 B-6 (DESIGN_Training_Data_And_Rules.md §46; Scenario Regression §10-3 H5, §15 LV-1) — <c>"review": {"at": s}</c>: the scenario opts into the REVIEW check as <c>live</c> opts into a live load: the runner reviews the live run from
        /// 0 to <c>at</c> through the master, returns to live, runs on, and judges the review, the return (every component) and the run after it against a straight run. Needs <c>"live": true</c> (a review is of a live run). Null = none.</summary>
        public double? Review { get; init; }
        /// <summary>⭐ CE-1996 / TI-4 — the run needs a window (<c>"windowed": true</c>): its <c>ui</c> rows drive the real UI. A headless run refuses those rows, never skips them.</summary>
        public bool Windowed { get; init; }
        /// <summary>⭐ R-4277 — where an <c>audio</c> cue listens from (the checks' <c>"listener"</c>).</summary>
        public System.Numerics.Vector3? Listener { get; init; }
        /// <summary>The golden keeps every component IN FULL instead of its hash — to run a difference down (large; not for git).</summary>
        public bool GoldenFull { get; init; }
        /// <summary>How often the world is read for the cues (sim seconds; actions still land on their exact step).</summary>
        public double SampleEvery { get; init; } = 0.25d;
        public IReadOnlyDictionary<string, CheckCue> Anchors { get; init; } = new Dictionary<string, CheckCue>(StringComparer.Ordinal);
        public IReadOnlyList<CheckAction> Do { get; init; } = Array.Empty<CheckAction>();
        public IReadOnlyList<Expectation> Expect { get; init; } = Array.Empty<Expectation>();
        /// <summary>⭐ The units that appear DURING the run (a trigger's <c>InsertMacro</c>, the showcase QRF) — named here so the start-of-run cast
        /// check does not refuse them; a cue resolves them when they appear (<c>WorldUnits</c> re-indexes on a miss). ⛔ Every other name must be there at the start.</summary>
        public IReadOnlyList<string> Later { get; init; } = Array.Empty<string>();
        /// <summary>⭐ <c>CE-3880</c> (R-5079) — <c>"load": {"maxSeconds": s, "maxMb": mb}</c>: the bounds of the scenario's load (null = not judged).</summary>
        public LoadLimit? Load { get; init; }

        /// <summary>Every unit a cue or an action names (to validate against the scenario's cast).</summary>
        /// <summary>⭐ RT-3 — the component paths the expectations read (a golden keeps them as visible state).</summary>
        public IEnumerable<string> Paths() => Expect.Where(e => e.Cue.Memory == null).Select(e => e.Cue.Path).Where(p => !string.IsNullOrEmpty(p)).Select(p => p!).Distinct(StringComparer.Ordinal);

        /// <summary>⭐ <c>CE-13290</c> — every <c>@Key</c> the cues measure against (to validate against the scenario's <c>RefKey</c>s at the start).</summary>
        public IEnumerable<string> Keys() => Anchors.Values.Concat(Expect.Select(e => e.Cue)).SelectMany(c => c.Keys()).Distinct(StringComparer.Ordinal);

        public IEnumerable<string> Names() =>
            Anchors.Values.SelectMany(a => a.Names())
                .Concat(Expect.SelectMany(e => e.Cue.Names()))
                .Concat(Do.Where(a => a.Station == null && a.Training == null && a.Clock == null && a.Replica == null && a.Episode == null && a.Ui == null && a.DoorCommand == null && a.Ask == null && a.Incident == null).Select(a => a.Who))   // ⭐ CE-13428 — an incident row names no unit
                .Concat(Do.Where(a => a.Ask != null).SelectMany(a => a.Ask!.Mark.Concat(a.Ask.Lane).Append(a.Ask.Asker ?? "").Append(a.Ask.Toward ?? "").Where(n => n.Length > 0)))   // ⭐ CE-13322 — a probe names its units; a door row (above) names a door, not a unit
                .Concat(Do.Where(a => a.Ui?.Who != null).Select(a => a.Ui!.Who!))   // ⭐ CE-1996 — a ui menu row names its unit; the other ui rows name none   // ⭐ backend (FS-G6) — a replica row names a replica id, no unit
                .Concat(Do.Where(a => a.Station != null).SelectMany(a => new[] { a.Station!.Who, a.Station.AimAt }).Where(n => n != null).Select(n => n!))   // ⭐ S1e-2
                .Select(n => SideRef.Is(n) ? SideRef.NamePart(n) : n)   // ⭐ CE-2524 — "side:<Force>[:<name>]" validates only the name it narrows by
                .Where(n => n != null && !TraineeRef.Is(n) && !CabinRef.Is(n) && !TypeRef.Is(n))   // ⭐ CE-4723 (TG-4) — "trainee:<check-in>" is a man the trainee brings, resolved at run time, not a unit of the scenario
                .Select(n => n!)
                .Distinct(StringComparer.Ordinal);
    }

    /// <summary>⭐ <c>CE-4042</c> — reads and writes <see cref="ScenarioChecks"/>; every mistake is named, never guessed.</summary>
    public static class ChecksJson
    {
        public const string FileName = "checks.json";

        /// <summary>⭐ <c>CE-2618</c> — checks.json's opt-out: <c>"$doOrdersAreOperatorInputs": "&lt;why&gt;"</c> says this scenario's timed
        /// orders ARE what it tests (an operator's order — its refusal, its pause, its hold on a plan), not its story.</summary>
        public const string OperatorOrdersKey = "$doOrdersAreOperatorInputs";

        /// <summary>⭐ <c>CE-2618</c> — the timed <c>do</c> rows that carry a scenario's STORY: an <c>order</c> (<c>kind</c> behavior / move)
        /// at a fixed second with no <c>after</c> anchor. ⛔ A <c>do</c> row plays only under <c>--verify</c>; a live run (editor, cluster,
        /// Unreal) reads only scenario.json, so such a story does nothing there — the order belongs in a scenario Trigger
        /// (<c>scripts/do-orders-to-triggers.py</c>, which applies this same test). Empty when <see cref="OperatorOrdersKey"/> is set.</summary>
        public static List<string> StoryOrderRows(JsonObject json)
        {
            var rows = new List<string>();
            if (json.ContainsKey(OperatorOrdersKey) || json["do"] is not JsonArray doRows) return rows;
            for (int i = 0; i < doRows.Count; i++)
            {
                if (doRows[i] is not JsonObject r || r["order"] is not JsonObject o || r.ContainsKey("after")) continue;
                if (r["at"] is not JsonValue at || !at.TryGetValue(out double _)) continue;
                string kind = (string?)o["kind"] ?? "";
                if (kind is "behavior" or "move") rows.Add($"do[{i}] {(string?)r["name"] ?? (string?)o["who"] ?? "?"}");
            }
            return rows;
        }

        public static ScenarioChecks Parse(JsonObject json, string scenario, List<string> problems)
        {
            json = RealismPack.Merge(json, problems);   // ⭐ CE-2539 — "realism": "combat" adds the shared pack's rows (every tier passes through here)
            foreach (var (k, _) in json)
                if (k is not ("$doc" or "runFor" or "live" or "variant" or "review" or "windowed" or "golden" or "sampleEvery" or "anchors" or "do" or "expect" or "later" or "listener" or "load" or OperatorOrdersKey))
                    problems.Add($"unknown key '{k}'");

            double? every = null;
            bool full = false;
            switch (json["golden"])
            {
                case null: break;
                case JsonValue v when v.TryGetValue<bool>(out var b): if (b) every = 10d; break;
                case JsonObject g:
                    every = TakeJson.Double(g["every"]) ?? 10d;
                    full = g["full"] is JsonValue fv && fv.TryGetValue<bool>(out var f) && f;
                    foreach (var (k, _) in g) if (k is not ("every" or "full")) problems.Add($"golden: unknown key '{k}'");
                    if (!(every > 0)) problems.Add("golden.every must be > 0");
                    break;
                default: problems.Add("golden is {\"every\": seconds} or false"); break;
            }

            bool live = false;
            // ⭐ CE-1996 / TI-4 (DESIGN_Simulated_User_Input §8 / §11) — the run needs a WINDOW: its ui rows drive the real UI (xvfb, hidden window); headless they refuse
            bool windowed = false;
            if (json["windowed"] is { } wn)
            {
                if (wn is JsonValue wnv && wnv.TryGetValue<bool>(out var wb)) windowed = wb; else problems.Add("windowed is true or false");
            }
            if (json["live"] is { } lv)
            {
                if (lv is JsonValue lvv && lvv.TryGetValue<bool>(out var lb)) live = lb; else problems.Add("live is true or false");
            }
            if (live && every is not null) problems.Add("a live run records no golden (§15 LV-2) — drop `golden`");
            int variant = 0;   // ⭐ CE-2511 — "variant": N (≥ 0), a live run's $variant
            if (json["variant"] is { } vn)
            {
                if (vn is JsonValue vnv && vnv.TryGetValue<int>(out var vi) && vi >= 0) variant = vi; else problems.Add("variant is a whole number ≥ 0 (the run's $variant)");
                if (!live) problems.Add("a variant belongs to a live run (\"live\": true) — a preview is as authored");
            }
            double? review = null;   // ⭐ CE-4746 B-6 — "review": {"at": seconds}
            if (json["review"] is { } reviewNode)
            {
                if (reviewNode is JsonObject ro && ro["at"] is { } rat && TakeJson.Double(rat) is { } rsec && rsec > 0) review = rsec;
                else problems.Add("review is {\"at\": seconds}, seconds > 0");
                if (reviewNode is JsonObject ro2) foreach (var (k, _) in ro2) if (k != "at") problems.Add($"review: unknown key '{k}'");
                if (!live) problems.Add("a review is of a LIVE run (§10-3) — add \"live\": true beside `review`");
            }

            var anchors = new Dictionary<string, CheckCue>(StringComparer.Ordinal);
            if (json["anchors"] is JsonObject ao)
                foreach (var (k, v) in ao)
                    if (v is JsonObject o)
                    {
                        anchors[k] = ParseCue(o, $"anchor '{k}'", problems, extra: Array.Empty<string>());
                        if (anchors[k].On == "share") problems.Add($"anchor '{k}': a share cue is judged by an atEnd expect row, not as an anchor");
                    }
                    else problems.Add($"anchor '{k}' is not an object");

            var actions = new List<CheckAction>();
            var seenNames = new HashSet<string>(StringComparer.Ordinal); (string After, int Frames)? pendingRel = null;
            void Add(CheckAction x) => actions.Add(pendingRel is { } r ? x with { AfterAction = r.After, AfterFrames = r.Frames } : x);
            if (json["do"] is JsonArray da)
                for (int i = 0; i < da.Count; i++)
                {
                    var where = $"do[{i}]";
                    if (da[i] is not JsonObject a) { problems.Add($"{where} is not an object"); continue; }
                    foreach (var (k, _) in a)
                        if (k is not ("name" or "at" or "atPausedFrame" or "after" or "frames" or "set" or "order" or "resume" or "revive" or "possess" or "control" or "view" or "pause" or "click" or "body" or "training" or "clock" or "replica" or "episode" or "ui" or "malfunction" or "report" or "door" or "lights" or "ask" or "incident")) problems.Add($"{where}: unknown key '{k}'");
                    int kinds = (a["set"] is null ? 0 : 1) + (a["order"] is null ? 0 : 1) + (a["resume"] is null ? 0 : 1) + (a["revive"] is null ? 0 : 1)
                              + (a["possess"] is null ? 0 : 1) + (a["control"] is null ? 0 : 1) + (a["view"] is null ? 0 : 1) + (a["pause"] is null ? 0 : 1)
                              + (a["click"] is null ? 0 : 1) + (a["body"] is null ? 0 : 1) + (a["training"] is null ? 0 : 1) + (a["clock"] is null ? 0 : 1) + (a["replica"] is null ? 0 : 1) + (a["episode"] is null ? 0 : 1) + (a["ui"] is null ? 0 : 1) + (a["malfunction"] is null ? 0 : 1) + (a["report"] is null ? 0 : 1)
                              + (a["door"] is null ? 0 : 1) + (a["lights"] is null ? 0 : 1) + (a["ask"] is null ? 0 : 1) + (a["incident"] is null ? 0 : 1);
                    if (kinds != 1) { problems.Add($"{where}: exactly one of set, order, resume, revive, possess, control, view, pause, click, body, training, clock, replica, episode, ui, malfunction, report, door, lights, ask, incident"); continue; }
                    // ⭐ S1e-2 — on the n-th paused frame of a pause, instead of at a time (a pause itself starts at a time)
                    int? atPaused = null;
                    if (a["atPausedFrame"] is { } apf)
                    {
                        if (apf is JsonValue pv && pv.TryGetValue<int>(out int pn) && pn >= 1) atPaused = pn;
                        else { problems.Add($"{where}: atPausedFrame is a whole frame number >= 1"); continue; }
                        if (a["pause"] is not null) { problems.Add($"{where}: a pause starts at a time, not at a paused frame"); continue; }
                        if (a["at"] is not null) { problems.Add($"{where}: at and atPausedFrame together"); continue; }
                    }
                    // ⭐ `after` + `frames` — on the N-th rendered frame after an earlier do-row landed (any action kind)
                    pendingRel = null;
                    if (a["after"] is not null || a["frames"] is not null)
                    {
                        if (a["after"] is null) { problems.Add($"{where}: frames without after (the do-row it counts from)"); continue; }
                        if (a["frames"] is null) { problems.Add($"{where}: after without frames (how many rendered frames later)"); continue; }
                        if (a["at"] is not null || a["atPausedFrame"] is not null) { problems.Add($"{where}: after + frames instead of at or atPausedFrame, not together"); continue; }
                        string? afterName = a["after"] is JsonValue av && av.TryGetValue<string>(out var an) ? an : null;
                        if (a["frames"] is not JsonValue fv || !fv.TryGetValue<int>(out int fn) || fn < 1) { problems.Add($"{where}: frames is a whole number of frames >= 1"); continue; }
                        if (afterName is null || !seenNames.Contains(afterName)) { problems.Add($"{where}: after names '{afterName}', which is no earlier do-row"); continue; }
                        pendingRel = (afterName, fn);
                        atPaused = null;
                    }
                    if (a["name"]?.ToString() is { Length: > 0 } thisName) seenNames.Add(thisName);
                    var at = pendingRel is not null ? new AtExpr(0d) : atPaused is null ? Time(a["at"], where + " at", problems) : new AtExpr(0d);
                    if (at is null) { problems.Add($"{where}: at is required"); continue; }
                    if (a["ui"] is not null)   // ⭐ CE-1996 / TI-4 — the REAL UI, through the /ui service (a windowed run only)
                    {
                        if (atPaused != null) { problems.Add($"{where}: atPausedFrame belongs to a station action"); continue; }
                        if (UiActionOf(a["ui"]!, where, problems) is { } ui)
                            Add(new CheckAction { Name = a["name"]?.ToString(), At = at.Value, Ui = ui });
                        continue;
                    }
                    if (a["episode"] is not null)   // ⭐ CE-4767 (§18 ED-2) — an episode started / stopped through the master
                    {
                        if (atPaused != null) { problems.Add($"{where}: atPausedFrame belongs to a station action"); continue; }
                        if (EpisodeActionOf(a["episode"]!, where, problems) is { } episode)
                            Add(new CheckAction { Name = a["name"]?.ToString(), At = at.Value, Episode = episode });
                        continue;
                    }
                    if (a["replica"] is not null)
                    {
                        if (atPaused != null) { problems.Add($"{where}: atPausedFrame belongs to a station action"); continue; }
                        if (ReplicaActionOf(a["replica"]!, where, problems) is { } replica)
                            Add(new CheckAction { Name = a["name"]?.ToString(), At = at.Value, Replica = replica });
                        continue;
                    }
                    if (a["training"] is not null || a["clock"] is not null)
                    {
                        if (atPaused != null) { problems.Add($"{where}: atPausedFrame belongs to a station action"); continue; }
                        var training = a["training"] is not null ? TrainingActionOf(a, where, problems) : null;
                        var clock = a["clock"] is not null ? ClockActionOf(a["clock"]!, where, problems) : null;
                        if (training is not null || clock is not null)
                            Add(new CheckAction { Name = a["name"]?.ToString(), At = at.Value, Training = training, Clock = clock });
                        continue;
                    }
                    if (a["possess"] is not null || a["control"] is not null || a["view"] is not null || a["pause"] is not null || a["click"] is not null || a["body"] is not null)
                    {
                        if (StationActionOf(a, where, problems) is { } station)
                            Add(new CheckAction { Name = a["name"]?.ToString(), At = at.Value, AtPausedFrame = atPaused, Who = station.Who ?? "", Station = station });
                        continue;
                    }
                    if (atPaused != null) { problems.Add($"{where}: atPausedFrame belongs to a station action (possess, control, view)"); continue; }
                    if (a["door"] is not null)   // ⭐ Living City S1 — the operator's door command
                    {
                        if (a["door"] is not JsonObject dc || dc["building"]?.ToString() is not { Length: > 0 } db || dc["door"]?.ToString() is not { Length: > 0 } dd
                            || !Enum.TryParse<Fdp.Toolkit.Terrain.DoorVerb>(dc["verb"]?.ToString(), out var dv) || !Enum.IsDefined(dv) || dc.Count != 3)
                        { problems.Add($"{where}: door is {{building, door, verb: {string.Join(" | ", Enum.GetNames<Fdp.Toolkit.Terrain.DoorVerb>())}}}"); continue; }
                        Add(new CheckAction { Name = a["name"]?.ToString(), At = at.Value, DoorCommand = (db, dd, dv) });
                        continue;
                    }
                    if (a["lights"] is not null)   // ⭐ Living City S1 — the operator's beacon switch
                    {
                        if (a["lights"] is not JsonObject lc || lc["who"]?.ToString() is not { Length: > 0 } lw || lc["beacon"]?.ToString() is not ("On" or "Off") || lc.Count != 2)
                        { problems.Add($"{where}: lights is {{who, beacon: \"On\" | \"Off\"}}"); continue; }
                        Add(new CheckAction { Name = a["name"]?.ToString(), At = at.Value, Who = lw, Beacon = lc["beacon"]!.ToString() == "On" });
                        continue;
                    }
                    if (a["ask"] is not null)   // ⭐ CE-13322
                    {
                        if (AskActionOf(a["ask"]!, where, problems) is { } ask) Add(new CheckAction { Name = a["name"]?.ToString(), At = at.Value, Ask = ask });
                        continue;
                    }
                    if (a["order"] is not null)
                    {
                        if (a["order"] is not JsonObject ord || ord["who"] is null || ord["kind"] is null)
                        { problems.Add($"{where}: order is {{who, kind, …}} — a POST /orders item"); continue; }
                        var item = (JsonObject)ord.DeepClone();
                        item.Remove("who");
                        Add(new CheckAction { Name = a["name"]?.ToString(), At = at.Value, Who = ord["who"]!.ToString(), Order = item });
                        continue;
                    }
                    if (a["malfunction"] is not null)   // ⭐ CE-2504 — {"malfunction": {who, op: start | end, kind, severity?, for?, within?, expected?, row?}}
                    {
                        if (MalfunctionActionOf(a["malfunction"]!, where, problems) is not { } mal) continue;
                        Add(new CheckAction { Name = a["name"]?.ToString(), At = at.Value, Who = mal.Who, Malfunction = mal.Body });
                        continue;
                    }
                    if (a["incident"] is not null)   // ⭐ CE-13428 — {"incident": {macro, at, heading?}}: the INSTRUCTOR inserts an incident (the POST /incidents/insert body)
                    {
                        if (a["incident"] is not JsonObject inc || inc["macro"] is null || inc["at"] is not JsonArray)
                        { problems.Add($"{where}: incident is {{macro, at: [x, y(, z)], heading?}} — a POST /incidents/insert body"); continue; }
                        Add(new CheckAction { Name = a["name"]?.ToString(), At = at.Value, Incident = (JsonObject)inc.DeepClone() });
                        continue;
                    }
                    if (a["report"] is not null)   // ⭐ CE-13143 — {"report": {who, kind, subtype?, at?, …}}: the unit's staff reports to its superior (the POST /entities/{id}/reports body)
                    {
                        if (a["report"] is not JsonObject rep || rep["who"] is null || rep["kind"] is null)
                        { problems.Add($"{where}: report is {{who, kind, …}} — a POST /entities/{{id}}/reports body"); continue; }
                        var said = (JsonObject)rep.DeepClone();
                        said.Remove("who");
                        Add(new CheckAction { Name = a["name"]?.ToString(), At = at.Value, Who = rep["who"]!.ToString(), Report = said });
                        continue;
                    }
                    if (a["resume"] is not null)
                    {
                        if (a["resume"] is not JsonValue rv || !rv.TryGetValue<string>(out var rwho) || rwho.Length == 0)
                        { problems.Add($"{where}: resume is the unit's name"); continue; }
                        Add(new CheckAction { Name = a["name"]?.ToString(), At = at.Value, Who = rwho, Resume = true });
                        continue;
                    }
                    if (a["revive"] is not null)   // ⭐ CE-11061 — "revive": "<unit name>"
                    {
                        if (a["revive"] is not JsonValue vv || !vv.TryGetValue<string>(out var vwho) || vwho.Length == 0)
                        { problems.Add($"{where}: revive is the unit's name"); continue; }
                        Add(new CheckAction { Name = a["name"]?.ToString(), At = at.Value, Who = vwho, Revive = true });
                        continue;
                    }
                    if (a["set"] is not JsonObject set || set["who"] is null || set["component"] is null || set["patch"] is not JsonObject patch)
                    { problems.Add($"{where}: set is {{who, component, patch}}"); continue; }
                    Add(new CheckAction
                    {
                        Name = a["name"]?.ToString(), At = at.Value, Who = set["who"]!.ToString(), Component = set["component"]!.ToString(),
                        Patch = (JsonObject)patch.DeepClone(),
                    });
                }

            var expect = new List<Expectation>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            if (json["expect"] is JsonArray ea)
                for (int i = 0; i < ea.Count; i++)
                {
                    if (ea[i] is not JsonObject e) { problems.Add($"expect[{i}] is not an object"); continue; }
                    var name = e["name"]?.ToString();
                    if (string.IsNullOrWhiteSpace(name)) { problems.Add($"expect[{i}]: name is required"); continue; }
                    if (!seen.Add(name)) problems.Add($"expect '{name}': the name is used twice");
                    var where = $"expect '{name}'";
                    bool never = e["never"] is JsonObject;
                    bool atEnd = e["atEnd"] is JsonValue ev && ev.TryGetValue<bool>(out var ae) && ae;
                    CheckCue cue = never
                        ? ParseCue((JsonObject)e["never"]!, where + " never", problems, Array.Empty<string>())
                        : ParseCue(e, where, problems, new[] { "name", "after", "before", "atEnd", "never", "if", "unless", "atPausedFrame" });
                    if (never)
                    {
                        foreach (var (k, _) in e)
                            if (k is not ("name" or "never" or "after" or "before" or "if" or "unless" or "while")) problems.Add($"{where}: unknown key '{k}' beside never");
                        if (e["while"] is { } gate)   // ⭐ CE-13146 — a never row's while sits beside never (or inside it, not both)
                        {
                            if (cue.While != null) problems.Add($"{where}: while is beside never or inside it, not both");
                            else cue = cue with { While = InnerCue(gate, where + " while", problems) };
                        }
                    }
                    if (cue.On == "share" && (!atEnd || never)) problems.Add($"{where}: a share cue is judged with atEnd: true only (never a never row)");
                    int? atPausedFrame = null;   // ⭐ S1e-2
                    if (e["atPausedFrame"] is { } epf)
                    {
                        if (epf is JsonValue epv && epv.TryGetValue<int>(out int epn) && epn >= 1) atPausedFrame = epn;
                        else problems.Add($"{where}: atPausedFrame is a whole frame number >= 1");
                        if (atEnd) problems.Add($"{where}: atPausedFrame and atEnd together");
                    }
                    if (never && atEnd) problems.Add($"{where}: never and atEnd together");
                    expect.Add(new Expectation
                    {
                        Name = name!, Cue = cue, Never = never, AtEnd = atEnd,
                        After = Time(e["after"], where + " after", problems), Before = Time(e["before"], where + " before", problems),
                        If = e["if"]?.ToString(),
                        Unless = e["unless"]?.ToString(),
                        AtPausedFrame = atPausedFrame,
                    });
                    if (e["if"] != null && e["unless"] != null) problems.Add($"{where}: if and unless together");
                }

            if (expect.Count == 0) problems.Add("expect is empty — a check with nothing to judge");
            double runFor = TakeJson.Double(json["runFor"]) ?? 60d;
            if (!(runFor > 0)) problems.Add("runFor must be > 0");
            double sample = TakeJson.Double(json["sampleEvery"]) ?? 0.25d;
            if (!(sample > 0)) problems.Add("sampleEvery must be > 0");

            // ⭐ every name a time refers to must be an anchor, an action or another expectation
            var known = new HashSet<string>(anchors.Keys.Concat(actions.Where(a => a.Name != null).Select(a => a.Name!)).Concat(seen), StringComparer.Ordinal);
            foreach (var t in actions.Select(a => (AtExpr?)a.At).Concat(expect.SelectMany(e => new[] { e.After, e.Before })))
                if (t is { Anchor: { } n } && !known.Contains(n)) problems.Add($"a time names '{n}', which is no anchor, action or expectation");
            foreach (var e in expect.Where(x => x.Cue.Since != null && !known.Contains(x.Cue.Since)))
                problems.Add($"expect '{e.Name}': since names '{e.Cue.Since}', which is no anchor, action or expectation");
            foreach (var e in expect.Where(x => x.If != null && !known.Contains(x.If)))
                problems.Add($"expect '{e.Name}': if names '{e.If}', which is no anchor, action or expectation");
            foreach (var e in expect.Where(x => x.Unless != null && !known.Contains(x.Unless)))
                problems.Add($"expect '{e.Name}': unless names '{e.Unless}', which is no anchor, action or expectation");

            var later = new List<string>();
            if (json["later"] is { } ln)
            {
                if (ln is JsonArray la && la.All(x => x is JsonValue v && v.TryGetValue<string>(out var t) && !string.IsNullOrWhiteSpace(t)))
                    later.AddRange(la.Select(x => x!.GetValue<string>()));
                else problems.Add("later must be a list of unit names (the units a trigger inserts during the run)");
            }

            if (!windowed && actions.Any(x => x.Ui != null)) problems.Add("a ui row drives the real UI — the checks must say \"windowed\": true (the run then needs a window: xvfb, HROT_HIDDEN_WINDOW=1)");
            // ⭐ R-4277 — an audio cue reads the map's AudioLayer: it needs a window, and a place to listen from
            System.Numerics.Vector3? listener = null;
            if (json["listener"] is JsonArray lsn && lsn.Count == 3 && lsn.All(x => x is JsonValue xv && xv.TryGetValue<double>(out _)))
                listener = new System.Numerics.Vector3((float)lsn[0]!.GetValue<double>(), (float)lsn[1]!.GetValue<double>(), (float)lsn[2]!.GetValue<double>());
            else if (json["listener"] != null) problems.Add("listener is [x, y, z] (where an audio cue listens from)");
            if (expect.SelectMany(e => e.Cue.Tree()).Any(c => c.On == "audio"))
            {
                if (!windowed) problems.Add("an audio cue reads the map's AudioLayer — the checks must say \"windowed\": true");
                if (listener == null) problems.Add("an audio cue needs the checks' \"listener\": [x, y, z]");
            }
            return new ScenarioChecks
            {
                Listener = listener,
                Windowed = windowed,
                Scenario = scenario, RunFor = runFor, Live = live, Variant = variant, Review = review, GoldenEvery = every, GoldenFull = full, SampleEvery = sample,
                Anchors = anchors, Do = actions, Expect = expect, Later = later,
                Load = RunLoad.Parse(json["load"], problems),   // ⭐ CE-3880 (R-5079)
            };
        }

        /// <summary>A scenario's <c>ui</c> do-row parsed; ⭐ CE-6585 — also the parser of <c>POST /ui/input</c>'s <c>mapClick</c> / <c>mapView</c> body (one grammar for both).</summary>
        internal static UiAction? UiActionOf(JsonNode n, string where, List<string> problems)
        {
            if (n is not JsonObject o) { problems.Add($"{where}: ui is an object"); return null; }
            foreach (var (k, _) in o) if (k is not ("hud" or "hudKey" or "key" or "click" or "mapClick" or "mapView" or "button" or "menu" or "imgui" or "command" or "type" or "enter")) problems.Add($"{where}: ui: unknown key '{k}'");
            // ⭐ type / enter are not a kind: they go WITH an imgui row (text into the widget it names)
            var kinds = o.Where(kv => kv.Key is not ("type" or "enter")).ToList();
            if (kinds.Count != 1) { problems.Add($"{where}: ui: exactly one of hud, hudKey, key, click, mapClick, mapView, button, menu, imgui, command"); return null; }
            var (kind, v) = kinds[0];
            if ((o.ContainsKey("type") || o.ContainsKey("enter")) && kind != "imgui") { problems.Add($"{where}: ui: type and enter go with imgui only"); return null; }
            if (kind == "imgui" && (o.ContainsKey("type") || o.ContainsKey("enter")))
            {
                if (o["type"] is not JsonValue tv || !tv.TryGetValue<string>(out var typed) || typed.Length == 0) { problems.Add($"{where}: ui: imgui type is the text to type (enter needs a type)"); return null; }
                bool enter = false;
                if (o["enter"] is { } en && !(en is JsonValue ev && ev.TryGetValue<bool>(out enter))) { problems.Add($"{where}: ui: enter is true or false"); return null; }
                if (v is JsonValue pv && pv.TryGetValue<string>(out var path) && !string.IsNullOrWhiteSpace(path)) return new UiAction { Kind = kind, Value = path, Type = typed, Enter = enter };
                problems.Add($"{where}: ui: imgui is a name"); return null;
            }
            string? Text(JsonNode? x) => x is JsonValue jv && jv.TryGetValue<string>(out var t) && !string.IsNullOrWhiteSpace(t) ? t : null;
            switch (kind)
            {
                case "hud" or "hudKey" or "key" or "imgui" or "command":   // ⭐ CE-4814 — command: a shell command id, run through the /editor/commands/{id}/invoke code (a disabled or unknown id is the row's problem)
                    if (Text(v) is { } t) return new UiAction { Kind = kind, Value = t };
                    problems.Add($"{where}: ui: {kind} is a name"); return null;
                case "button":
                    if (Text(v) is "left" or "right" or "middle") return new UiAction { Kind = kind, Value = Text(v)! };
                    problems.Add($"{where}: ui: button is left, right or middle"); return null;
                case "click":
                    if (v is JsonObject c && c["x"] is JsonValue xv && xv.TryGetValue<float>(out var x) && c["y"] is JsonValue yv && yv.TryGetValue<float>(out var y))
                        return new UiAction { Kind = kind, X = x, Y = y };
                    problems.Add($"{where}: ui: click is {{x, y}} (window pixels)"); return null;
                case "mapView":   // ⭐ U-1c — "3d" | "2d": View ▸ 2-D / 3-D Map; or {lookAt: [x, y(, z)], distance, pitchDeg?, yawDeg?}: the 3-D camera pose
                    if (Text(v) is "3d" or "2d") return new UiAction { Kind = kind, Value = Text(v)! };
                    if (v is JsonObject pv)
                    {
                        foreach (var (pk, _) in pv) if (pk is not ("lookAt" or "distance" or "pitchDeg" or "yawDeg")) problems.Add($"{where}: ui: mapView: unknown key '{pk}'");
                        float? Num(string key) => pv[key] is JsonValue nv && nv.TryGetValue<float>(out var f) && float.IsFinite(f) ? f : null;
                        if (pv["lookAt"] is JsonArray la && la.Count is 2 or 3 && la.All(c => c is JsonValue cv && cv.TryGetValue<float>(out var f) && float.IsFinite(f)) && Num("distance") is > 0f and var dist)
                            return new UiAction { Kind = kind, Value = "pose", Pose = new MapViewPose(la[0]!.GetValue<float>(), la[1]!.GetValue<float>(), la.Count == 3 ? la[2]!.GetValue<float>() : 0f, dist, Num("pitchDeg") ?? -35f, Num("yawDeg")) };
                    }
                    problems.Add($"{where}: ui: mapView is 3d, 2d, or {{lookAt: [x, y], distance: m > 0, pitchDeg?, yawDeg?}}"); return null;
                case "mapClick":   // ⭐ U-1c — {"at": [x, y] | [x, y, z], "button"?: "left" | "right"}
                    if (v is JsonObject mc)
                    {
                        foreach (var (mk, _) in mc) if (mk is not ("at" or "button")) problems.Add($"{where}: ui: mapClick: unknown key '{mk}'");
                        string button = "left";
                        if (mc["button"] is { } bn)
                        {
                            if (Text(bn) is "left" or "right") button = Text(bn)!;
                            else { problems.Add($"{where}: ui: mapClick button is left or right"); return null; }
                        }
                        if (mc["at"] is JsonArray at && at.Count is 2 or 3 && at.All(c => c is JsonValue cv && cv.TryGetValue<float>(out var f) && float.IsFinite(f)))
                            return new UiAction { Kind = kind, WorldX = at[0]!.GetValue<float>(), WorldY = at[1]!.GetValue<float>(), WorldZ = at.Count == 3 ? at[2]!.GetValue<float>() : null, MapButton = button };
                    }
                    problems.Add($"{where}: ui: mapClick is {{at: [x, y] (world metres; a third number is the height), button?: left | right}}"); return null;
                default:   // menu
                    if (v is JsonObject m && Text(m["who"]) is { } who && Text(m["item"]) is { } item)
                    {
                        foreach (var (mk, _) in m) if (mk is not ("who" or "item")) problems.Add($"{where}: ui: menu: unknown key '{mk}'");
                        return new UiAction { Kind = kind, Who = who, Value = item };
                    }
                    problems.Add($"{where}: ui: menu is {{who, item}}"); return null;
            }
        }

        private static AtExpr? Time(JsonNode? n, string where, List<string> problems)
        {
            if (n is null) return null;
            try { return AtExpr.Parse(n); }
            catch (FormatException ex) { problems.Add($"{where}: {ex.Message}"); return null; }
        }

        /// <summary>⭐ FS-G6 FR-1 — <c>replica: {id, press?, axis?: {"Throttle": 0.6}, for?, drop?, heartbeat?}</c> (⭐ CE-4730: <c>heartbeat: true</c> feeds before a device exists).</summary>
        private static ReplicaAction? ReplicaActionOf(JsonNode node, string where, List<string> problems)
        {
            if (node is not JsonObject ro) { problems.Add($"{where}: replica is {{id, press | axis | drop | heartbeat, for}}"); return null; }
            foreach (var (k, _) in ro) if (k is not ("id" or "press" or "axis" or "for" or "drop" or "heartbeat")) problems.Add($"{where}: replica: unknown key '{k}'");
            string? id = ro["id"] is JsonValue iv && iv.TryGetValue<string>(out var ids) && ids.Length > 0 ? ids : null;
            if (id is null) problems.Add($"{where}: replica.id is the replica's id (R-0417)");
            var press = new List<string>();
            switch (ro["press"])
            {
                case null: break;
                case JsonValue one when one.TryGetValue<string>(out var b) && b.Length > 0: press.Add(b); break;
                case JsonArray many when many.All(x => x is JsonValue v && v.TryGetValue<string>(out var t) && t.Length > 0): press.AddRange(many.Select(x => x!.GetValue<string>())); break;
                default: problems.Add($"{where}: replica.press is an element name or a list of them"); break;
            }
            var axes = new List<(string, float)>();
            if (ro["axis"] is { } an)
            {
                if (an is not JsonObject ao) problems.Add($"{where}: replica.axis is {{\"Throttle\": v, …}} (an axis element name, v in -1…1)");
                else
                    foreach (var (k, v) in ao)
                        if (v is JsonValue av && av.TryGetValue<double>(out double val) && val is >= -1d and <= 1d) axes.Add((k, (float)val));
                        else problems.Add($"{where}: replica.axis '{k}': the value is -1…1");
            }
            double forS = ro["for"] is JsonValue fv && fv.TryGetValue<double>(out double fs) ? fs : 0d;
            if (ro["for"] is not null && (!(forS > 0d) || axes.Count == 0)) problems.Add($"{where}: replica.for is seconds (> 0) and goes with axis");
            bool? drop = null;
            if (ro["drop"] is { } dn)
            {
                if (dn is JsonValue dv && dv.TryGetValue<bool>(out var d)) drop = d; else problems.Add($"{where}: replica.drop is true or false");
            }
            bool heartbeat = false;
            if (ro["heartbeat"] is { } hn)
            {
                if (hn is JsonValue hv && hv.TryGetValue<bool>(out var h) && h) heartbeat = true; else problems.Add($"{where}: replica.heartbeat is true (the feed starts before any device exists)");
                if (press.Count > 0 || axes.Count > 0) problems.Add($"{where}: replica.heartbeat goes alone (a press or an axis needs the device a check-in makes)");
            }
            if (press.Count == 0 && axes.Count == 0 && drop is null && !heartbeat) problems.Add($"{where}: replica needs press, axis, drop or heartbeat");
            if (id is null) return null;
            return new ReplicaAction { Id = id, Press = press, Axes = axes, For = forS, Drop = drop, Heartbeat = heartbeat };
        }

        private static readonly string[] FlowVerbs = { "start", "back", "giveUp", "closeDebrief", "repeatSame", "logOut" };   // ⭐ CE-2515 B: repeatSame = the debrief's "Repeat — same"

        /// <summary>⭐ CE-4723 part 1 (TG-1) — <c>training: {checkIn: {...}}</c> · <c>{checkOut: "&lt;row name&gt;", reason?}</c>; the station-flow rows are a named problem.</summary>
        private static TrainingAction? TrainingActionOf(JsonObject a, string where, List<string> problems)
        {
            if (a["training"] is not JsonObject t) { problems.Add($"{where}: training is {{checkIn: {{…}}}} or {{checkOut: \"<row name>\"}}"); return null; }
            if (t["history"] is not null) return HistoryActionOf(t, where, problems);
            if (t["instructor"] is not null) return InstructorActionOf(a, t, where, problems);
            if (t["deploy"] is not null) return DeployActionOf(t, where, problems);
            if (t["stationLost"] is not null)
            {
                foreach (var (k, _) in t) if (k != "stationLost") problems.Add($"{where}: training: unknown key '{k}' beside stationLost");
                if (t["stationLost"] is JsonValue sl && sl.TryGetValue<int>(out int lostN) && lostN is >= 1 and <= ScenarioChecks.MaxScriptedStations) return new TrainingAction { Kind = "stationLost", FlowStation = lostN };
                problems.Add($"{where}: stationLost is the station number 1…{ScenarioChecks.MaxScriptedStations} whose node departs");
                return null;
            }
            if (t["reportReplica"] is not null)
            {
                foreach (var (k, _) in t) if (k != "reportReplica") problems.Add($"{where}: training: unknown key '{k}' beside reportReplica");
                if (t["reportReplica"] is not JsonObject rr) { problems.Add($"{where}: reportReplica is {{checkIn: \"<row name>\", replica, lost}}"); return null; }
                foreach (var (k, _) in rr) if (k is not ("checkIn" or "replica" or "lost")) problems.Add($"{where}: reportReplica: unknown key '{k}'");
                string? rci = rr["checkIn"] is JsonValue cv && cv.TryGetValue<string>(out var cs) && cs.Length > 0 ? cs : null;
                string? rid = rr["replica"] is JsonValue rv && rv.TryGetValue<string>(out var rs) && rs.Length > 0 ? rs : null;
                bool? lost = rr["lost"] is JsonValue lv && lv.TryGetValue<bool>(out var lb) ? lb : null;
                if (rci is null) problems.Add($"{where}: reportReplica.checkIn is the name of a checkIn row");
                if (rid is null) problems.Add($"{where}: reportReplica.replica is a replica id");
                if (lost is null) problems.Add($"{where}: reportReplica.lost is true or false");
                return rci is null || rid is null || lost is null ? null : new TrainingAction { Kind = "reportReplica", ReportOf = rci, ReplicaId = rid, Lost = lost.Value };
            }
            if (t["offline"] is not null)
            {
                foreach (var (k, _) in t) if (k != "offline") problems.Add($"{where}: training: unknown key '{k}' beside offline");
                if (t["offline"] is JsonValue ov && ov.TryGetValue<bool>(out var off)) return new TrainingAction { Kind = "offline", Offline = off };
                problems.Add($"{where}: offline is true or false");
                return null;
            }
            if (t["login"] is not null || t["choose"] is not null || t["station"] is not null || FlowVerbs.Any(v => t[v] is not null)) return FlowActionOf(t, where, problems);
            if (t["checkIn"] is { } ci)
            {
                foreach (var (k, _) in t) if (k != "checkIn") problems.Add($"{where}: training: unknown key '{k}' beside checkIn");
                if (a["name"]?.ToString() is not { Length: > 0 }) problems.Add($"{where}: a checkIn row needs a name (its answer is kept under it; checkOut and the training cue name it)");
                if (ci is not JsonObject co) { problems.Add($"{where}: checkIn is {{station, trainee: {{militaryId}}, position?, replicas?, params?, mode?}}"); return null; }
                foreach (var (k, _) in co)
                    if (k is not ("station" or "trainee" or "position" or "replicas" or "links" or "controls" or "params" or "mode")) problems.Add($"{where}: checkIn: unknown key '{k}'");
                string? station = co["station"] is JsonValue sv && sv.TryGetValue<string>(out var ss) && ss.Length > 0 ? ss : null;
                if (station is null) problems.Add($"{where}: checkIn.station is the station's id (a string)");
                string? mid = co["trainee"] is JsonObject to && to["militaryId"] is JsonValue mv && mv.TryGetValue<string>(out var ms) && ms.Length > 0 ? ms : null;
                if (mid is null) problems.Add($"{where}: checkIn.trainee is {{\"militaryId\": \"…\"}}");
                string? position = null;
                if (co["position"] is { } pn) { if (pn is JsonValue pv && pv.TryGetValue<string>(out var ps) && ps.Length > 0) position = ps; else problems.Add($"{where}: checkIn.position is a position name"); }
                var replicas = new List<string>();
                // ⭐ CE-4735 (E-43 layer ③, backend, cross-lane) — a replica entry is its id, or {"id", "params"} (the design's check-in form): the params are
                //   THIS replica's (per concrete device), gathered into the request's Params keyed by replica id; "params" itself is that keyed object too
                JsonObject? keyed = co["params"] is JsonObject pk ? (JsonObject)pk.DeepClone() : null;
                if (co["params"] is { } prn && prn is not JsonObject) problems.Add($"{where}: checkIn.params is an object keyed by replica id: {{\"<replica>\": {{…}}}}");
                if (keyed is not null)
                    foreach (var (k, v) in keyed) if (v is not JsonObject) problems.Add($"{where}: checkIn.params.{k} is an object of that device's params");
                if (co["replicas"] is { } rn)
                {
                    if (rn is JsonArray ra)
                        foreach (var x in ra)
                        {
                            if (x is JsonValue v && v.TryGetValue<string>(out var rs) && rs.Length > 0) { replicas.Add(rs); continue; }
                            if (x is JsonObject ro && ro["id"] is JsonValue iv && iv.TryGetValue<string>(out var rid) && rid.Length > 0)
                            {
                                foreach (var (k, _) in ro) if (k is not ("id" or "params")) problems.Add($"{where}: checkIn.replicas: unknown key '{k}' (an entry is {{id, params?}})");
                                replicas.Add(rid);
                                if (ro["params"] is { } rp)
                                {
                                    if (rp is not JsonObject) problems.Add($"{where}: checkIn.replicas '{rid}': params is an object");
                                    else (keyed ??= new JsonObject())[rid] = rp.DeepClone();
                                }
                                continue;
                            }
                            problems.Add($"{where}: checkIn.replicas is a list of replica ids or {{id, params}} entries");
                        }
                    else problems.Add($"{where}: checkIn.replicas is a list of replica ids or {{id, params}} entries");
                }
                // ⭐ CE-4737 (stations §23 LK-1) — `links`: [[a, b], …], each a PAIR of ids from this check-in's `replicas` (the service checks the rest and names the pair)
                var links = new List<string[]>();
                if (co["links"] is { } ln)
                {
                    if (ln is JsonArray la)
                        foreach (var x in la)
                        {
                            if (x is JsonArray pa && pa.Count == 2 && pa.All(y => y is JsonValue v && v.TryGetValue<string>(out var t) && t.Length > 0)) links.Add(new[] { pa[0]!.GetValue<string>(), pa[1]!.GetValue<string>() });
                            else problems.Add($"{where}: checkIn.links is a list of PAIRS of replica ids: [[\"RF-V01\", \"B-V01\"]]");
                        }
                    else problems.Add($"{where}: checkIn.links is a list of PAIRS of replica ids: [[\"RF-V01\", \"B-V01\"]]");
                }
                // ⭐ CE-2522 (stations §24 PK-1a) — `controls`: {"<replica id>": "<the drone's unit name>"}
                var controls = new List<(string, string)>();
                if (co["controls"] is { } cl)
                {
                    if (cl is JsonObject cobj)
                        foreach (var (rk, rv) in cobj)
                        {
                            if (rv is JsonValue dv && dv.TryGetValue<string>(out var dn) && dn.Length > 0) controls.Add((rk, dn));
                            else problems.Add($"{where}: checkIn.controls maps a replica id to the NAME of a scenario drone: {{\"DS-V01\": \"Drone 2\"}}");
                        }
                    else problems.Add($"{where}: checkIn.controls maps a replica id to the NAME of a scenario drone: {{\"DS-V01\": \"Drone 2\"}}");
                }
                var mode = Hrot.Training.Contracts.CheckInMode.SelfTraining;
                if (co["mode"] is { } mn)
                {
                    if (mn is JsonValue mov && mov.TryGetValue<string>(out var mos) && Enum.TryParse(mos, ignoreCase: true, out Hrot.Training.Contracts.CheckInMode parsed)) mode = parsed;
                    else problems.Add($"{where}: checkIn.mode is selfTraining or instructorLed");
                }
                if (station is null || mid is null) return null;
                return new TrainingAction { Kind = "checkIn", Station = station, MilitaryId = mid, Position = position, Replicas = replicas, Links = links, Controls = controls, Params = keyed, Mode = mode };
            }
            if (t["checkOut"] is { } cn)
            {
                foreach (var (k, _) in t) if (k is not ("checkOut" or "reason")) problems.Add($"{where}: training: unknown key '{k}' beside checkOut");
                if (cn is not JsonValue cv || !cv.TryGetValue<string>(out var cname) || cname.Length == 0) { problems.Add($"{where}: checkOut is the name of the checkIn row"); return null; }
                if (t["reason"] is { } rsn && !(rsn is JsonValue rv && rv.TryGetValue<string>(out _))) problems.Add($"{where}: checkOut reason is a string");
                return new TrainingAction { Kind = "checkOut", CheckOutOf = cname, Reason = t["reason"]?.ToString() };
            }
            problems.Add($"{where}: training is {{checkIn}}, {{checkOut}}, {{history}}, {{instructor}}, {{offline}}, {{deploy}}, {{stationLost}} or a station-flow row (login, logOut, choose, start, back, giveUp, closeDebrief, station)");
            return null;
        }

        public static readonly string[] InstructorCalls = { "create", "saveDraft", "publish", "discard", "retire", "releaseStep", "assign" };   // ⭐ CE-6654 — create / assign: the web app's New plan and a trainee's Plans card

        /// <summary>⭐ CE-3567 — <c>training: {instructor: {as, call, plan, draft?, on?, trainee?, step?, reason?, name?}}</c> (a named row). ⭐ CE-6654: <c>create</c> takes <c>name</c>; <c>assign</c> takes <c>trainee</c> and <c>on</c> (default true).</summary>
        private static TrainingAction? InstructorActionOf(JsonObject a, JsonObject t, string where, List<string> problems)
        {
            foreach (var (k, _) in t) if (k != "instructor") problems.Add($"{where}: training: unknown key '{k}' beside instructor");
            if (a["name"]?.ToString() is not { Length: > 0 }) problems.Add($"{where}: an instructor row needs a name (its answer is kept under it: instructor(<row>).result)");
            if (t["instructor"] is not JsonObject io) { problems.Add($"{where}: instructor is {{as, call, plan, draft?, on?, trainee?, step?, reason?, name?}}"); return null; }
            foreach (var (k, _) in io) if (k is not ("as" or "call" or "plan" or "draft" or "on" or "trainee" or "step" or "reason" or "name")) problems.Add($"{where}: instructor: unknown key '{k}'");
            string? S(string key) => io[key] is JsonValue v && v.TryGetValue<string>(out var s) && s.Length > 0 ? s : null;
            string? who = S("as"), call = S("call"), plan = S("plan");
            if (who is null) problems.Add($"{where}: instructor.as is a dev-seed instructor login (dev-admin, dev-instructor)");
            if (plan is null) problems.Add($"{where}: instructor.plan is a plan id");
            if (call is null || !InstructorCalls.Contains(call)) { problems.Add($"{where}: instructor.call is one of {string.Join(" · ", InstructorCalls)} (got '{call}')"); call = null; }
            JsonObject? draft = io["draft"] as JsonObject;
            if (call == "saveDraft" && draft is null) problems.Add($"{where}: instructor.draft is the plan record (JSON) a saveDraft saves");
            if (call != "saveDraft" && io["draft"] is not null) problems.Add($"{where}: instructor.draft goes with saveDraft only");
            bool? on = io["on"] is JsonValue ov && ov.TryGetValue<bool>(out var ob) ? ob : null;
            if (call == "retire" && on is null) problems.Add($"{where}: instructor.on is true (retire) or false (restore)");
            string? trainee = S("trainee"), step = S("step"), reason = S("reason");
            if (call == "releaseStep" && (trainee is null || step is null || reason is null)) problems.Add($"{where}: releaseStep needs trainee, step and reason");
            string? name = S("name");
            if (call == "create" && name is null) problems.Add($"{where}: create needs name (the plan's shown name)");
            if (call == "assign" && trainee is null) problems.Add($"{where}: assign needs trainee");
            if (who is null || call is null || plan is null) return null;
            return new TrainingAction { Kind = "instructor", Instructor = new InstructorAction(who, call, plan, draft, on, trainee, step, reason, name) };
        }

        /// <summary>⭐ backend — <c>training: {deploy: {station, stationId?, role | implicit, point?, kit?, side?, trainee?, checkIn? | checkInId?, twice?}}</c> or <c>{deploy: {station, leave: true}}</c>.</summary>
        private static TrainingAction? DeployActionOf(JsonObject t, string where, List<string> problems)
        {
            foreach (var (k, _) in t) if (k != "deploy") problems.Add($"{where}: training: unknown key '{k}' beside deploy");
            if (t["deploy"] is not JsonObject d) { problems.Add($"{where}: deploy is {{station, role | implicit, trainee?, checkIn?, …}} or {{station, leave: true}}"); return null; }
            foreach (var (k, _) in d)
                if (k is not ("station" or "stationId" or "role" or "implicit" or "point" or "kit" or "side" or "trainee" or "checkIn" or "checkInId" or "twice" or "leave")) problems.Add($"{where}: deploy: unknown key '{k}'");
            string? Str(string key) => d[key] is JsonValue v && v.TryGetValue<string>(out var s) && s.Length > 0 ? s : null;
            bool Flag(string key) => d[key] is JsonValue v && v.TryGetValue<bool>(out var b) && b;
            int station = 1;
            if (d["station"] is { } sn)
            {
                if (sn is JsonValue sv && sv.TryGetValue<int>(out int n) && n is >= 1 and <= ScenarioChecks.MaxScriptedStations) station = n;
                else problems.Add($"{where}: deploy.station is 1…{ScenarioChecks.MaxScriptedStations}");
            }
            bool leave = Flag("leave");
            long implicitType = 0;
            if (d["implicit"] is { } im)
            {
                if (im is JsonValue iv && iv.TryGetValue<long>(out long it) && it > 0) implicitType = it; else problems.Add($"{where}: deploy.implicit is the person's TKB type id");
            }
            byte kit = 0;
            if (d["kit"] is { } kn)
            {
                if (kn is JsonValue kv && kv.TryGetValue<int>(out int ki) && ki is >= 0 and <= 255) kit = (byte)ki; else problems.Add($"{where}: deploy.kit is 0…255");
            }
            string? role = Str("role"), trainee = Str("trainee"), checkInRow = Str("checkIn"), checkInId = Str("checkInId");
            if (leave)
            {
                foreach (var (k, _) in d) if (k is not ("station" or "leave")) problems.Add($"{where}: deploy.leave stands with station only (not '{k}')");
            }
            else if (role is null && implicitType == 0 && d.All(kv => kv.Key is "station" or "stationId")) { }   // OPEN: only creates the station's seat (and binds its id) — a seat takes a request one frame after it exists
            else
            {
                if ((role is null) == (implicitType == 0)) problems.Add($"{where}: deploy needs exactly one of role (a Deploy Role's name) and implicit (a person TKB type)");
                if (trainee is not null && checkInRow is null && checkInId is null) problems.Add($"{where}: a trainee request carries a check-in: checkIn (a checkIn row's name) or checkInId (a literal id)");
                if (trainee is null && (checkInRow is not null || checkInId is not null)) problems.Add($"{where}: a check-in goes with a trainee");
                if (checkInRow is not null && checkInId is not null) problems.Add($"{where}: deploy.checkIn and deploy.checkInId together");
            }
            return new TrainingAction { Kind = "deploy", FlowStation = station, Deploy = new DeployAction(station, Str("stationId"), role, implicitType, Str("point"), kit, Str("side"), trainee, checkInRow, checkInId, Flag("twice"), leave) };
        }

        /// <summary>⭐ CE-4727 MR-1 — <c>training: {history: …}</c>: the row's one key, then the ONE history parser (<see cref="TrainingHistory.Parse"/>, shared with the demo seed — CE-3566).</summary>
        private static TrainingAction? HistoryActionOf(JsonObject t, string where, List<string> problems)
        {
            foreach (var (k, _) in t) if (k != "history") problems.Add($"{where}: training: unknown key '{k}' beside history");
            var history = TrainingHistory.Parse(t["history"], where, problems);
            return history is null ? null : new TrainingAction { Kind = "history", History = history };
        }

        /// <summary>
        /// ⭐ CE-4726c (§34 FC-2) — the station-flow rows: <c>{login: {militaryId, pin}, station?}</c> · <c>{choose: "N-1", station?}</c> · <c>{start|back|giveUp|closeDebrief|logOut: true, station?}</c> · <c>{station: {n, id}}</c> (Bind).
        /// Each runs the flow EXACTLY as a screen button does; <c>station</c> (default 1) is the training station the row acts on.
        /// </summary>
        private static TrainingAction? FlowActionOf(JsonObject t, string where, List<string> problems)
        {
            int station = 1;
            string? bindId = null; bool bind = false;
            if (t["station"] is { } sn)
            {
                if (sn is JsonObject so)
                {
                    foreach (var (k, _) in so) if (k is not ("n" or "id")) problems.Add($"{where}: training.station: unknown key '{k}'");
                    if (t.Count != 1) problems.Add($"{where}: a station bind row ({{station: {{n, id}}}}) stands alone");
                    if (so["n"] is JsonValue nv && nv.TryGetValue<int>(out int n) && n is >= 1 and <= ScenarioChecks.MaxScriptedStations) station = n;
                    else problems.Add($"{where}: training.station.n is 1…{ScenarioChecks.MaxScriptedStations}");
                    if (so["id"] is JsonValue iv && iv.TryGetValue<string>(out var id) && id.Length > 0) bindId = id; else problems.Add($"{where}: training.station.id is a stations.json id");
                    bind = true;
                }
                else if (sn is JsonValue sv && sv.TryGetValue<int>(out int sNum) && sNum is >= 1 and <= ScenarioChecks.MaxScriptedStations) station = sNum;
                else problems.Add($"{where}: training.station is a number 1…{ScenarioChecks.MaxScriptedStations} (or {{n, id}} to bind)");
            }
            if (bind) return bindId is null ? null : new TrainingAction { Kind = "bind", FlowStation = station, BindId = bindId };

            string? kind = null; string? mid = null, pin = null, step = null;
            int verbs = (t["login"] is null ? 0 : 1) + (t["choose"] is null ? 0 : 1) + FlowVerbs.Count(v => t[v] is not null);
            if (verbs != 1) { problems.Add($"{where}: a station-flow row has exactly one of login, choose, start, back, giveUp, closeDebrief, repeatSame, logOut"); return null; }
            foreach (var (k, _) in t) if (!(k is "login" or "choose" or "station" || FlowVerbs.Contains(k))) problems.Add($"{where}: training: unknown key '{k}'");
            if (t["login"] is { } ln)
            {
                kind = "login";
                if (ln is JsonObject lo)
                {
                    foreach (var (k, _) in lo) if (k is not ("militaryId" or "pin")) problems.Add($"{where}: login: unknown key '{k}'");
                    mid = lo["militaryId"] is JsonValue mv && mv.TryGetValue<string>(out var ms) && ms.Length > 0 ? ms : null;
                    pin = lo["pin"] is JsonValue pv ? pv.ToString() : null;
                }
                if (mid is null || pin is null) { problems.Add($"{where}: login is {{\"militaryId\": \"…\", \"pin\": \"…\"}}"); return null; }
            }
            else if (t["choose"] is { } cn)
            {
                kind = "choose";
                step = cn is JsonValue cv && cv.TryGetValue<string>(out var cs) && cs.Length > 0 ? cs : null;
                if (step is null) { problems.Add($"{where}: choose is a plan step id such as \"N-1\""); return null; }
            }
            else
            {
                kind = FlowVerbs.First(v => t[v] is not null);
                if (t[kind] is not JsonValue bv || !bv.TryGetValue<bool>(out var on) || !on) { problems.Add($"{where}: {kind} is true"); return null; }
            }
            return new TrainingAction { Kind = kind, FlowStation = station, MilitaryId = mid ?? "", Pin = pin, StepId = step };
        }

        /// <summary>⭐ CE-4767 (§18 ED-2) — <c>episode: {start: {name, course | scenario, at, args}}</c> or <c>{stop: {name, keep}}</c>; null (with the problems named) when malformed.</summary>
        private static EpisodeAction? EpisodeActionOf(JsonNode node, string where, List<string> problems)
        {
            if (node is not JsonObject e || e.Count != 1 || (e["start"] is null) == (e["stop"] is null))
            { problems.Add($"{where}: episode is {{start: {{name, course | scenario, at, args}}}} or {{stop: {{name, keep}}}}"); return null; }
            bool start = e["start"] is not null;
            if ((start ? e["start"] : e["stop"]) is not JsonObject o) { problems.Add($"{where}: episode.{(start ? "start" : "stop")} is an object"); return null; }
            foreach (var (k, _) in o)
                if (start ? k is not ("name" or "course" or "scenario" or "at" or "args") : k is not ("name" or "keep")) problems.Add($"{where}: episode.{(start ? "start" : "stop")}: unknown key '{k}'");
            string? name = o["name"] is JsonValue nv && nv.TryGetValue<string>(out var ns) && ns.Length > 0 ? ns : null;
            if (name is null) { problems.Add($"{where}: an episode row needs a name"); return null; }
            if (!start)
            {
                if (o["keep"] is { } kn && !(kn is JsonValue kv && kv.TryGetValue<bool>(out _))) { problems.Add($"{where}: episode.stop: keep is true or false"); return null; }
                return new EpisodeAction { Kind = "stop", EpisodeName = name, Keep = o["keep"]?.GetValue<bool>() ?? false };
            }
            string? course = o["course"]?.ToString(), scenario = o["scenario"]?.ToString(), at = o["at"]?.ToString();
            if (string.IsNullOrWhiteSpace(course) == string.IsNullOrWhiteSpace(scenario)) { problems.Add($"{where}: an episode start is a course OR a scenario"); return null; }
            if (course is { Length: > 0 } && string.IsNullOrWhiteSpace(at)) { problems.Add($"{where}: a course episode needs at (the RefKey of the place)"); return null; }
            if (scenario is { Length: > 0 } && (at != null || o["args"] != null)) { problems.Add($"{where}: at and args belong to a course episode"); return null; }
            if (o["args"] is { } args && args is not JsonObject) { problems.Add($"{where}: episode.start: args is an object"); return null; }
            return new EpisodeAction { Kind = "start", EpisodeName = name, Course = course, ScenarioId = scenario, At = at, ArgsJson = o["args"]?.ToJsonString() ?? "{}" };
        }

        /// <summary>⭐ CE-4723 part 1 (TG-2) — <c>clock: {advance: "P1D"}</c> (an ISO-8601 duration) or <c>{set: "…Z"}</c>.</summary>
        private static ClockAction? ClockActionOf(JsonNode node, string where, List<string> problems)
        {
            if (node is not JsonObject c) { problems.Add($"{where}: clock is {{advance: \"P1D\"}} or {{set: \"2026-01-02T00:00:00Z\"}}"); return null; }
            foreach (var (k, _) in c) if (k is not ("advance" or "set")) problems.Add($"{where}: clock: unknown key '{k}'");
            if ((c["advance"] is null) == (c["set"] is null)) { problems.Add($"{where}: clock takes exactly one of advance and set"); return null; }
            if (c["advance"] is { } adv)
            {
                string? text = adv is JsonValue av && av.TryGetValue<string>(out var at) ? at : null;
                try { if (text is not null) return new ClockAction { Advance = System.Xml.XmlConvert.ToTimeSpan(text) }; }
                catch (Exception e) when (e is FormatException or OverflowException) { }
                problems.Add($"{where}: clock.advance '{adv}' is not an ISO-8601 duration (P1D, PT36H, P1DT2H)");
                return null;
            }
            string? set = c["set"] is JsonValue sv && sv.TryGetValue<string>(out var st) ? st : null;
            if (set is null || !DateTime.TryParse(set, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var utc))
            { problems.Add($"{where}: clock.set '{c["set"]}' is not an ISO-8601 UTC time such as 2026-01-02T00:00:00Z"); return null; }
            return new ClockAction { SetUtc = DateTime.SpecifyKind(utc, DateTimeKind.Utc) };
        }

        /// <summary>⭐ S1e-2 (DESIGN_Simulated_Devices §5a) — <c>possess</c> · <c>control</c> · <c>view</c> · <c>pause</c>; null (with the problems named) when malformed.</summary>
        private static StationAction? StationActionOf(JsonObject a, string where, List<string> problems)
        {
            static int StationOf(JsonObject o, string where, List<string> problems)
            {
                if (o["station"] is null) return 1;
                if (o["station"] is JsonValue sv && sv.TryGetValue<int>(out int n) && n is >= 1 and <= ScenarioChecks.MaxScriptedStations) return n;
                // ⭐ CE-4724 (DESIGN_Scenario_Regression §12 ST2-1) — 1 is this node's own station, 2…8 further scripted stations of the SAME node (the cluster tier's one-per-node is unchanged)
                problems.Add($"{where}: station is 1…{ScenarioChecks.MaxScriptedStations} — 1 is this node's own station, 2…{ScenarioChecks.MaxScriptedStations} further scripted stations of the editor tier");
                return 1;
            }
            if (a["pause"] is { } pn)
            {
                if (pn is not JsonObject po || po["frames"] is not JsonValue fv || !fv.TryGetValue<int>(out int frames) || frames < 1)
                { problems.Add($"{where}: pause is {{\"frames\": n}} (n >= 1)"); return null; }
                foreach (var (k, _) in po) if (k != "frames") problems.Add($"{where}: pause: unknown key '{k}'");
                return new StationAction { Kind = "pause", Frames = frames };
            }
            if (a["possess"] is { } psn)
            {
                if (psn is not JsonObject po || po["who"]?.ToString() is not { Length: > 0 } who) { problems.Add($"{where}: possess is {{who, station}}"); return null; }
                foreach (var (k, _) in po) if (k is not ("who" or "station")) problems.Add($"{where}: possess: unknown key '{k}'");
                return new StationAction { Kind = "possess", Station = StationOf(po, where, problems), Who = who };
            }
            if (a["click"] is { } cn)
            {
                // ⭐ SD-S5v (DESIGN_Simulated_Devices §3.13e) — click the bound device's HUD button by its element NAME, through the station's panel (the HUD is the path)
                if (cn is not JsonObject clo || clo["button"]?.ToString() is not { Length: > 0 } button) { problems.Add($"{where}: click is {{station, button}} (a HUD button's element name)"); return null; }
                foreach (var (k, _) in clo) if (k is not ("button" or "station")) problems.Add($"{where}: click: unknown key '{k}'");
                return new StationAction { Kind = "click", Station = StationOf(clo, where, problems), Button = button };
            }
            if (a["body"] is { } bn)
            {
                // ⭐ SD-S5e (DESIGN_Simulated_Devices §3.10b D-180) — the possessed BODY, through the body's control frames (the station's own): walk to a unit or a
                //   point, and / or press USE once on a unit — the one use rule (OperatorUseActions) decides what it does (Take a lying device, Board a vehicle …)
                if (bn is not JsonObject bo) { problems.Add($"{where}: body is {{station, walk, use, drive}} (walk, drive: a unit's name or [x, y]; use: a unit's name)"); return null; }
                foreach (var (k, _) in bo) if (k is not ("walk" or "use" or "station" or "gait" or "climb" or "drive")) problems.Add($"{where}: body: unknown key '{k}'");
                (string? Unit, System.Numerics.Vector3? Point) Target(string key)
                {
                    switch (bo[key])
                    {
                        case null: return default;
                        case JsonValue wv when wv.TryGetValue<string>(out var unit) && unit.Length > 0: return (unit, null);
                        case JsonArray p when p.Count is 2 or 3 && p.All(x => x is JsonValue xv && xv.TryGetValue<double>(out _)):
                            return (null, new System.Numerics.Vector3((float)p[0]!.GetValue<double>(), (float)p[1]!.GetValue<double>(), p.Count > 2 ? (float)p[2]!.GetValue<double>() : 0f));
                        default: problems.Add($"{where}: body.{key} is a unit's name or a point [x, y]"); return default;
                    }
                }
                var (walkTo, walkPoint) = Target("walk");
                var (driveTo, drivePoint) = Target("drive");   // ⭐ CE-13466
                string? useOn = bo["use"] is JsonValue uv && uv.TryGetValue<string>(out var u) && u.Length > 0 ? u : null;
                if (bo["use"] is not null && useOn is null) problems.Add($"{where}: body.use is a unit's name");
                bool? climb = null;   // ⭐ CE-13062 — hold / let go of the UP key (Space)
                if (bo["climb"] is { } cv) { if (cv is JsonValue cj && cj.TryGetValue<bool>(out var cb)) climb = cb; else problems.Add($"{where}: body.climb is true or false"); }
                if (walkTo is null && walkPoint is null && useOn is null && climb is null && driveTo is null && drivePoint is null) problems.Add($"{where}: body needs walk, use, drive or climb");
                bool? run = null;
                if (bo["gait"] is { } gv)
                {
                    string? g = gv is JsonValue gj && gj.TryGetValue<string>(out var gs) ? gs : null;
                    if (g is "run") run = true; else if (g is "walk") run = false; else problems.Add($"{where}: body.gait is \"run\" or \"walk\"");
                }
                return new StationAction { Kind = "body", Station = StationOf(bo, where, problems), WalkTo = walkTo, WalkPoint = walkPoint, UseOn = useOn, Run = run, Climb = climb, DriveTo = driveTo, DrivePoint = drivePoint };
            }
            if (a["view"] is { } vn)
            {
                if (vn is not JsonObject vo || vo["source"]?.ToString() is not { Length: > 0 } source) { problems.Add($"{where}: view is {{station, source}} (a device's name, or \"none\")"); return null; }
                foreach (var (k, _) in vo) if (k is not ("source" or "station")) problems.Add($"{where}: view: unknown key '{k}'");
                return new StationAction { Kind = "view", Station = StationOf(vo, where, problems), Who = source == "none" ? null : source };
            }
            if (a["control"] is not JsonObject co) { problems.Add($"{where}: control is {{station, press | axis | aim, for}}"); return null; }
            foreach (var (k, _) in co) if (k is not ("station" or "press" or "axis" or "aim" or "for" or "hold" or "release" or "handles" or "sway")) problems.Add($"{where}: control: unknown key '{k}'");
            var hold = Names(co["hold"], $"{where}: control.hold", problems);
            var release = Names(co["release"], $"{where}: control.release", problems);
            var press = new List<string>();
            switch (co["press"])
            {
                case null: break;
                case JsonValue one when one.TryGetValue<string>(out var b) && b.Length > 0: press.Add(b); break;
                case JsonArray many when many.All(x => x is JsonValue v && v.TryGetValue<string>(out var t) && t.Length > 0): press.AddRange(many.Select(x => x!.GetValue<string>())); break;
                default: problems.Add($"{where}: control.press is a button name (the device type's channel) or a list of them"); break;
            }
            var axes = new List<(int, float)>();
            if (co["axis"] is { } an)
            {
                if (an is not JsonObject ao) problems.Add($"{where}: control.axis is {{\"0\": v, …}} (axis 0–3, v in -1…1)");
                else
                    foreach (var (k, v) in ao)
                        if (int.TryParse(k, NumberStyles.None, CultureInfo.InvariantCulture, out int ax) && ax is >= 0 and < 4
                            && v is JsonValue av && av.TryGetValue<double>(out double val) && val is >= -1d and <= 1d) axes.Add((ax, (float)val));
                        else problems.Add($"{where}: control.axis '{k}': an axis is 0–3 and its value -1…1");
            }
            string? aimAt = null; System.Numerics.Vector3? aimPoint = null; System.Numerics.Vector2? aimOffset = null;
            var aimNode = co["aim"];
            if (aimNode is JsonObject aimObj)   // ⭐ B-1 (CE-4801) — {at: <name or point>, offsetMm: [x, y]}
            {
                foreach (var (k, _) in aimObj) if (k is not ("at" or "offsetMm")) problems.Add($"{where}: control.aim: unknown key '{k}' (at, offsetMm)");
                if (aimObj["at"] is null) problems.Add($"{where}: control.aim needs at (a unit's name or a point [x, y, z])");
                aimNode = aimObj["at"];
                if (aimObj["offsetMm"] is { } offNode)
                {
                    if (offNode is JsonArray oa && oa.Count == 2 && oa.All(x => x is JsonValue xv && xv.TryGetValue<double>(out _)))
                        aimOffset = new System.Numerics.Vector2((float)oa[0]!.GetValue<double>(), (float)oa[1]!.GetValue<double>());
                    else problems.Add($"{where}: control.aim.offsetMm is [x, y] in millimetres (x to the shooter's right, y up)");
                }
            }
            switch (aimNode)
            {
                case null: break;
                case JsonValue av when av.TryGetValue<string>(out var unit) && unit.Length > 0: aimAt = unit; break;
                case JsonArray p when p.Count is 2 or 3 && p.All(x => x is JsonValue xv && xv.TryGetValue<double>(out _)):
                    aimPoint = new System.Numerics.Vector3((float)p[0]!.GetValue<double>(), (float)p[1]!.GetValue<double>(), p.Count > 2 ? (float)p[2]!.GetValue<double>() : 0f); break;
                default: problems.Add($"{where}: control.aim is a unit's name, a point [x, y, z] or {{at, offsetMm}}"); break;
            }
            bool swaySet = co.ContainsKey("sway"); float swayMil = 0f, swayHz = 0f; int swaySeed = 1;   // ⭐ B-1 — {amplitudeMil, hz, seed} or null (stop)
            if (co["sway"] is { } swayNode)
            {
                if (swayNode is not JsonObject so) problems.Add($"{where}: control.sway is {{amplitudeMil, hz, seed}} or null");
                else
                {
                    foreach (var (k, _) in so) if (k is not ("amplitudeMil" or "hz" or "seed")) problems.Add($"{where}: control.sway: unknown key '{k}' (amplitudeMil, hz, seed)");
                    if (so["amplitudeMil"] is JsonValue amv && amv.TryGetValue<double>(out double am) && am >= 0d) swayMil = (float)am;
                    else problems.Add($"{where}: control.sway.amplitudeMil is milliradians (>= 0)");
                    if (so["hz"] is JsonValue hzv && hzv.TryGetValue<double>(out double hzd) && hzd > 0d) swayHz = (float)hzd;
                    else if (swayMil > 0f || so["hz"] is not null) problems.Add($"{where}: control.sway.hz is a frequency (> 0)");
                    if (so["seed"] is { } seedNode)
                    {
                        if (seedNode is JsonValue sv && sv.TryGetValue<int>(out int sd)) swaySeed = sd;
                        else problems.Add($"{where}: control.sway.seed is a whole number");
                    }
                }
            }
            (float, float)? handles = null; bool handlesSet = co.ContainsKey("handles");
            if (co["handles"] is { } hn)
            {
                if (hn is JsonObject ho && ho.All(kv => kv.Key is "traverse" or "elevation")
                    && (ho["traverse"] is null || (ho["traverse"] is JsonValue tv && tv.TryGetValue<double>(out double tr) && tr is >= -1d and <= 1d))
                    && (ho["elevation"] is null || (ho["elevation"] is JsonValue ev && ev.TryGetValue<double>(out double el) && el is >= -1d and <= 1d)))
                    handles = ((float)(ho["traverse"]?.GetValue<double>() ?? 0d), (float)(ho["elevation"]?.GetValue<double>() ?? 0d));
                else problems.Add($"{where}: control.handles is {{traverse, elevation}} (each -1…1) or null");
            }
            double forS = co["for"] is JsonValue fv2 && fv2.TryGetValue<double>(out double fs) ? fs : 0d;
            if (co["for"] is not null && !(forS > 0d)) problems.Add($"{where}: control.for is seconds (> 0)");
            if (press.Count == 0 && axes.Count == 0 && hold.Count == 0 && release.Count == 0 && aimAt == null && aimPoint == null && !handlesSet && !swaySet) problems.Add($"{where}: control needs press, axis or aim (or hold, release, handles, sway)");
            return new StationAction { Kind = "control", Station = StationOf(co, where, problems), Press = press, Axes = axes, AimAt = aimAt, AimPoint = aimPoint, For = forS, Hold = hold, Release = release, Handles = handles, HandlesSet = handlesSet, AimOffsetMm = aimOffset, SwaySet = swaySet, SwayAmplitudeMil = swayMil, SwayHz = swayHz, SwaySeed = swaySeed };
        }

        /// <summary>SD-S4c - a button name or a list of them (<c>control.hold</c> / <c>release</c>).</summary>
        private static List<string> Names(JsonNode? node, string where, List<string> problems)
        {
            var names = new List<string>();
            switch (node)
            {
                case null: break;
                case JsonValue one when one.TryGetValue<string>(out var b) && b.Length > 0: names.Add(b); break;
                case JsonArray many when many.All(x => x is JsonValue v && v.TryGetValue<string>(out var t) && t.Length > 0): names.AddRange(many.Select(x => x!.GetValue<string>())); break;
                default: problems.Add($"{where} is a button name or a list of them"); break;
            }
            return names;
        }

        /// <summary>⭐ CE-13322 — an <c>ask</c> do-row (see <see cref="AskAction"/>); ⛔ a missing template, scene, radius or marker list is a named problem.</summary>
        private static AskAction? AskActionOf(JsonNode node, string where, List<string> problems)
        {
            string shape = $"{where}: ask is {{template, asker?, scene: [x, y, z?], radius, keepOut?, toward?, lane?: [units], mark: [units]}}";
            if (node is not JsonObject q) { problems.Add(shape); return null; }
            foreach (var (k, _) in q)
                if (k is not ("template" or "asker" or "scene" or "radius" or "keepOut" or "toward" or "lane" or "mark")) { problems.Add($"{where}: ask: unknown key '{k}'"); return null; }
            string? template = q["template"]?.ToString();
            var scene = q["scene"] is JsonArray s && s.Count is 2 or 3 ? s.Select(v => v!.GetValue<float>()).ToArray() : null;
            float radius = q["radius"]?.GetValue<float>() ?? 0f;
            var mark = q["mark"] is JsonArray m ? m.Select(v => v!.ToString()).ToArray() : Array.Empty<string>();
            if (string.IsNullOrEmpty(template) || scene is null || radius <= 0f || mark.Length == 0) { problems.Add(shape); return null; }
            return new AskAction(template!, q["asker"]?.ToString(), new System.Numerics.Vector3(scene[0], scene[1], scene.Length > 2 ? scene[2] : 0f), radius,
                q["keepOut"]?.GetValue<float>() ?? 0f, q["toward"]?.ToString(),
                q["lane"] is JsonArray l ? l.Select(v => v!.ToString()).ToArray() : Array.Empty<string>(), mark);
        }

        /// <summary>⭐ CE-2504 — a <c>malfunction</c> do-row: who + the request body; ⛔ an op other than start / end, a start with no kind, an end with neither kind nor row.</summary>
        private static (string Who, JsonObject Body)? MalfunctionActionOf(JsonNode node, string where, List<string> problems)
        {
            if (node is not JsonObject m || m["who"]?.ToString() is not { Length: > 0 } who)
            { problems.Add($"{where}: malfunction is {{who, op: start | end, kind, severity?, for?, within?, expected?, row?}}"); return null; }
            foreach (var (k, _) in m)
                if (k is not ("who" or "op" or "kind" or "severity" or "for" or "within" or "expected" or "row")) { problems.Add($"{where}: malfunction: unknown key '{k}'"); return null; }
            string op = m["op"]?.ToString() ?? "start";
            if (op is not ("start" or "end")) { problems.Add($"{where}: malfunction op is start or end"); return null; }
            bool hasKind = m["kind"]?.ToString() is { Length: > 0 };
            if (op == "start" && !hasKind) { problems.Add($"{where}: a malfunction start names its kind"); return null; }
            if (op == "end" && !hasKind && m["row"] is null) { problems.Add($"{where}: a malfunction end names its kind or its row"); return null; }
            var body = (JsonObject)m.DeepClone();
            body.Remove("who");
            body["op"] = op;
            return (who, body);
        }

        /// <summary>⭐ CE-13146 — the cue inside <c>while</c> / <c>cue</c>: a STATE cue through the same parser.</summary>
        /// <summary>The ONE quantifier parse (every cue that takes one): <c>any</c> · <c>all</c> · <c>atLeast:n</c> · ⭐ CE-13290 <c>atLeast:P%</c> (1..100).</summary>
        private static bool IsQuantifier(string q)
        {
            if (q is "any" or "all") return true;
            if (!q.StartsWith("atLeast:", StringComparison.Ordinal)) return false;
            bool percent = q.EndsWith('%');
            return int.TryParse(q.AsSpan(8, q.Length - 8 - (percent ? 1 : 0)), NumberStyles.Integer, CultureInfo.InvariantCulture, out int n)
                && (!percent || n is >= 1 and <= 100);
        }

        private static CheckCue InnerCue(JsonNode v, string where, List<string> problems)
        {
            if (v is not JsonObject io) { problems.Add($"{where}: is a cue object"); return new CheckCue(); }
            var inner = ParseCue(io, where, problems, Array.Empty<string>());
            if (CheckCue.IsEvent(inner.On) || inner.On == "share") problems.Add($"{where}: takes a state cue, not a {inner.On}");
            if (inner.While != null) problems.Add($"{where}: a cue inside while / cue has no while of its own");
            return inner;
        }

        private static CheckCue ParseCue(JsonObject o, string where, List<string> problems, IReadOnlyCollection<string> extra)
        {
            var on = o["on"]?.ToString() ?? "";
            if (!CheckCue.Kinds.Contains(on)) problems.Add($"{where}: cue '{on}' is not one of {string.Join(", ", CheckCue.Kinds)}");
            var spec = new JsonObject();
            var where_ = new List<(string, string, JsonNode?)>();
            bool overlap = false; string? says = null;   // ⭐ CE-13499
            string? hit = null, path = null, op = "==", quantifier = "any", side = null, from = null, to = null, building = null;
            bool quantifierGiven = false;   // ⭐ CE-13383
            bool dead = false, upright = false, fighting = false, free = false; int men = 2;
            string? truth = null, metric = null; bool squad = false, through = true;   // ⭐ CE-2476
            string? frame = null, since = null;   // ⭐ CE-4774 — heading
            int viewStation = 1; string? display = null, yawOf = null; double tol = 1d; bool stationGiven = false, tolGiven = false;   // ⭐ CE-4751 — view
            double? headingYaw = null;   // ⭐ CE-13446 — heading: an absolute compass heading
            bool everGiven = false;      // ⭐ CE-13446 — exists: every one since the start
            string? memory = null, source = null, element = null; (string, JsonNode?)? text = null, count = null, reason = null, strength = null;   // ⭐ S1e-2 · CE-4754 element · CE-2504 reason
            bool? inReview = null;   // ⭐ U-3 — gizmo
            bool? planned = null; (string, JsonNode?)? routeLength = null; System.Numerics.Vector2? ends = null, passes = null, avoids = null;   // ⭐ CE-5130 — route
            int mask = 0; int around = 0; string? gesturing = null;   // ⭐ CE-13436 — close
            string? what = null; int changes = 0; double over = 0d, deg = 45d, speed = 0d;   // ⭐ CE-2539 — flicker / slow
            double forSeconds = 0d;
            var also = new List<(string, string, JsonNode?)>();
            int elements = 1;
            float m = 0f, margin = 3f;
            bool opGiven = false;
            JsonNode? value = null;
            string? inVehicle = null, of = null, how = null, throughText = null, notThrough = null;   // ⭐ CE-13146
            float min = 0f, max = 180f; bool minGiven = false, maxGiven = false, atLeastGiven = false;
            CheckCue? sinceCue = null; string? victimsWho = null; float victimsWithin = 0f; float? withinM = null, beyondM = null; double atLeast = 5d;
            CheckCue? inner = null, gateCue = null;
            string? pointKey = null, edge = null, door = null; System.Numerics.Vector2? fromPoint = null; double growBy = 0d;   // ⭐ CE-13290 (§25)
            foreach (var (k, v) in o)
            {
                if (extra.Contains(k)) continue;
                switch (k)
                {
                    case "in": inVehicle = v?.ToString(); break;                  // ⭐ CE-13146
                    case "of": of = v?.ToString(); break;
                    case "point" when v is JsonValue kv && kv.ToString().StartsWith('@'):   // ⭐ CE-13290 — "@Key": the keyed entity's position
                        if (CheckCue.IsKey(kv.ToString())) pointKey = kv.ToString()[1..]; else problems.Add($"{where}: point '@' names no key");
                        break;
                    case "from" when v is JsonArray fa:
                        if (on != "grows") problems.Add($"{where}: from is a unit or \"@Key\" (a pair belongs to a grows cue)");
                        else if (fa.Count == 2 && fa[0] is JsonValue fx && fx.TryGetValue<double>(out var fxd) && fa[1] is JsonValue fy && fy.TryGetValue<double>(out var fyd)) fromPoint = new((float)fxd, (float)fyd);
                        else problems.Add($"{where}: from is [x, y], a unit or \"@Key\"");
                        break;
                    case "by" when on == "grows":
                        if (v is JsonValue growV && growV.TryGetValue<double>(out var growD) && growD > 0d) growBy = growD;
                        else problems.Add($"{where}: by is metres (> 0)");
                        break;
                    case "edge": edge = v?.ToString(); break;
                    case "door": door = v?.ToString(); break;
                    case "how": how = v?.ToString(); break;
                    case "min" or "max":
                        if (v is JsonValue mm && mm.TryGetValue<double>(out var mmd) && mmd >= 0d && mmd <= 180d)
                        { if (k == "min") { min = (float)mmd; minGiven = true; } else { max = (float)mmd; maxGiven = true; } }
                        else problems.Add($"{where}: {k} is degrees, 0..180");
                        break;
                    case "within" or "beyond" when on == "bearing":
                        if (v is JsonValue wd && wd.TryGetValue<double>(out var wdd) && wdd > 0d) { if (k == "within") withinM = (float)wdd; else beyondM = (float)wdd; }
                        else problems.Add($"{where}: {k} is metres (> 0)");
                        break;
                    case "atLeast":
                        atLeastGiven = true;
                        if (v is JsonValue al && al.TryGetValue<double>(out var ald) && ald >= 0d) atLeast = ald; else problems.Add($"{where}: atLeast is seconds (>= 0)");
                        break;
                    case "cue": if (v != null) inner = InnerCue(v, where + " cue", problems); break;
                    case "while": if (v != null) gateCue = InnerCue(v, where + " while", problems); break;
                    case "sinceEach": if (v != null) sinceCue = InnerCue(v, where + " sinceEach", problems); break;   // ⭐ CE-13049 — per unit, from when it held for him (⛔ not "since": that names a time, CE-4774)
                    case "notThrough": notThrough = v is JsonValue ntv && ntv.TryGetValue<string>(out var nts) ? nts : ""; break;
                    case "through" when on == "shot":
                        throughText = v is JsonValue thv && thv.TryGetValue<string>(out var ths) ? ths : "";
                        break;
                    case "on" or "who" or "by" or "target" or "is" or "n" or "point" or "within" or "below" or "dz":   // ⭐ CE-3712 — dz: a 3-D near's vertical tolerance
                        spec[k] = v?.DeepClone(); break;
                    case "at": spec["target"] = v?.DeepClone(); break;          // a shot's target: "at" reads as the sentence says
                    case "hit": hit = v?.ToString(); break;
                    case "path": path = v?.ToString(); break;
                    case "memory": memory = v?.ToString(); break;                 // ⭐ S1e-2 — a [UnitMemory] struct by name
                    case "field": path = v?.ToString(); break;                    // ⭐ S1e-2 — its field (the memory row's wording)
                    case "source": source = v?.ToString(); break;                 // ⭐ S1e-2 — hud
                    case "element":                                                // ⭐ CE-4754 — hud: a Player-HUD element by its feature id
                        element = v?.ToString();
                        if (element is not { } el || !CheckCue.HudElements.Contains(el)) problems.Add($"{where}: element is one of {string.Join(" ", CheckCue.HudElements)}");
                        break;
                    case "inReview":                                               // ⭐ U-3 — gizmo: only while a review is (not) shown
                        if (v is JsonValue irv && irv.TryGetValue<bool>(out var irb)) inReview = irb; else problems.Add($"{where}: inReview is true or false");
                        break;
                    case "station":                                               // ⭐ CE-4751 — view: the scripted station number
                        stationGiven = true;
                        if (v is JsonValue svv && svv.TryGetValue<int>(out var sn) && sn is >= 1 and <= ScenarioChecks.MaxScriptedStations) viewStation = sn; else problems.Add($"{where}: station is 1…{ScenarioChecks.MaxScriptedStations}");
                        break;
                    case "display": display = v?.ToString(); break;               // ⭐ CE-4751 — view: shared | own
                    case "yawOf": yawOf = v?.ToString(); break;
                    case "ever": everGiven = v is JsonValue evv && evv.TryGetValue<bool>(out var evb) && evb; break;   // ⭐ CE-13446 — exists: since the start
                    case "yaw":                                                   // ⭐ CE-13446 — heading: an absolute compass heading
                        if (v is JsonValue ywv && ywv.TryGetValue<double>(out var ywd) && ywd >= 0d && ywd < 360d) headingYaw = ywd; else problems.Add($"{where}: yaw is a compass heading, 0..360");
                        break;                   // ⭐ CE-4751 — view: the unit whose heading the yaw follows
                    case "tol":                                                   // ⭐ CE-4751 — view: degrees
                        tolGiven = true;
                        if (v is JsonValue tolv && tolv.TryGetValue<double>(out var td) && td >= 0d && td <= 180d) tol = td; else problems.Add($"{where}: tol is degrees, 0..180");
                        break;
                    case "mask": mask = v is JsonValue mkv && mkv.TryGetValue<int>(out var mkn) && mkn > 0 ? mkn : -1; break;
                    case "around": around = v is JsonValue arv && arv.TryGetValue<int>(out var arn) ? arn : -1; break;   // ⭐ CE-13436
                    case "gesturing": gesturing = v?.ToString() ?? ""; break;
                    case "what": what = v?.ToString(); break;                     // ⭐ CE-2539 — flicker: stance | heading
                    case "changes": changes = v is JsonValue chv && chv.TryGetValue<int>(out var chn) ? chn : -1; break;
                    case "over": over = v is JsonValue ovv2 && ovv2.TryGetValue<double>(out var ovd) ? ovd : -1d; break;
                    case "deg": deg = v is JsonValue dgv && dgv.TryGetValue<double>(out var dgd) ? dgd : -1d; break;
                    case "speed": speed = v is JsonValue spv && spv.TryGetValue<double>(out var spd) ? spd : -1d; break;
                    case "frame": frame = v?.ToString(); break;                   // ⭐ CE-4774 — heading: mount | world
                    case "since": since = v?.ToString(); break;                   // ⭐ CE-4774 — heading: the named time the turn counts from
                    case "text" or "count":                                       // ⭐ S1e-2 — hud: [op, value]
                        if (v is JsonArray hp && hp.Count == 2 && hp[0] is JsonValue hop && CheckCue.Ops.Contains(hop.ToString()))
                        { if (k == "text") text = (hop.ToString(), hp[1]?.DeepClone()); else count = (hop.ToString(), hp[1]?.DeepClone()); }
                        else problems.Add($"{where}: {k} is [op, value] (op one of {string.Join(" ", CheckCue.Ops)})");
                        break;
                    case "strength":                                               // ⭐ CE-13495 — fire: the strongest spot's intensity, [op, value]
                        if (v is JsonArray sp && sp.Count == 2 && sp[0] is JsonValue sop && CheckCue.Ops.Contains(sop.ToString())) strength = (sop.ToString(), sp[1]?.DeepClone());
                        else problems.Add($"{where}: strength is [op, value] (op one of {string.Join(" ", CheckCue.Ops)})");
                        break;
                    case "reason":                                                 // ⭐ CE-2504 — request: the outcome's reason, [op, text]
                        if (v is JsonArray rp && rp.Count == 2 && rp[0] is JsonValue rop && CheckCue.Ops.Contains(rop.ToString())) reason = (rop.ToString(), rp[1]?.DeepClone());
                        else problems.Add($"{where}: reason is [op, text] (op one of {string.Join(" ", CheckCue.Ops)})");
                        break;
                    case "op": op = v?.ToString() ?? "=="; opGiven = true; break;
                    case "side": side = v?.ToString(); break;
                    case "from": from = v?.ToString(); break;
                    case "to": to = v?.ToString(); break;
                    case "building": building = v?.ToString(); break;
                    case "truth": truth = v?.ToString(); break;     // ⭐ CE-2476
                    case "metric": metric = v?.ToString(); break;
                    case "squad": squad = v is JsonValue qv && qv.TryGetValue<bool>(out var qb) && qb; break;
                    case "through":
                        if (v is JsonValue tv && tv.TryGetValue<bool>(out var tb)) through = tb;
                        else problems.Add($"{where}: through is true or false (perceives); a material or kind text belongs to a shot");
                        break;
                    case "planned" when on == "route":   // ⭐ CE-5130
                        if (v is JsonValue plv && plv.TryGetValue<bool>(out var plb)) planned = plb; else problems.Add($"{where}: planned is true or false");
                        break;
                    case "length" when on == "route":
                        if (v is JsonArray lp && lp.Count == 2 && lp[0] is JsonValue lop && CheckCue.Ops.Contains(lop.ToString())) routeLength = (lop.ToString(), lp[1]?.DeepClone());
                        else problems.Add($"{where}: length is [op, metres] (op one of {string.Join(" ", CheckCue.Ops)})");
                        break;
                    case "ends" or "passes" or "avoids" when on == "route":
                        if (v is JsonArray xy && xy.Count == 2 && xy[0] is JsonValue xv && xy[1] is JsonValue yv && xv.TryGetValue<double>(out var xd) && yv.TryGetValue<double>(out var yd))
                        {
                            var at = new System.Numerics.Vector2((float)xd, (float)yd);
                            if (k == "ends") ends = at; else if (k == "passes") passes = at; else avoids = at;
                        }
                        else problems.Add($"{where}: {k} is [x, y]");
                        break;
                    case "dead": dead = v is JsonValue dv && dv.TryGetValue<bool>(out var db) && db; break;
                    case "upright": upright = v is JsonValue uv && uv.TryGetValue<bool>(out var ub) && ub; break;   // ⭐ CE-8316
                    case "fighting": fighting = v is JsonValue fv && fv.TryGetValue<bool>(out var fb) && fb; break;   // ⭐ CE-2455
                    case "free": free = v is JsonValue frv && frv.TryGetValue<bool>(out var frb) && frb; break;   // ⭐ CE-13468
                    case "men":   // ⭐ CE-2466 — bunched: the smallest group that is a knot (a buddy pair sharing a corner is not one)
                        if (v is JsonValue nv && nv.TryGetValue<int>(out var nm) && nm >= 2) men = nm; else problems.Add($"{where}: men is an integer >= 2");
                        break;
                    case "for": forSeconds = v is JsonValue sv2 && sv2.TryGetValue<double>(out var sd) ? sd : -1d; break;   // ⭐ CE-2455
                    case "also":
                        if (v is not JsonArray conds) { problems.Add($"{where}: also is a list of {{path, op, value}}"); break; }
                        foreach (var c in conds)
                            if (c is JsonObject co && co["path"]?.ToString() is { Length: > 0 } ap && (co["op"]?.ToString() ?? "==") is var aop && CheckCue.Ops.Contains(aop))
                                also.Add((ap, aop, co["value"]?.DeepClone()));
                            else problems.Add($"{where}: an also condition is {{path, op (one of {string.Join(" ", CheckCue.Ops)}), value}}");
                        break;
                    case "margin": margin = v is JsonValue gv && gv.TryGetValue<double>(out var gd) ? (float)gd : -1f; break;
                    case "m": m = v is JsonValue mv && mv.TryGetValue<double>(out var md) ? (float)md : 0f; break;
                    case "value": value = v?.DeepClone(); break;
                    case "says": says = v?.ToString(); break;   // ⭐ CE-13499
                    case "overlap": overlap = v is JsonValue ov && ov.TryGetValue<bool>(out var ob) && ob; break;
                    case "quantifier": quantifier = v?.ToString() ?? "any"; quantifierGiven = true; break;
                    case "elements":
                        if (v is JsonValue ev && ev.TryGetValue<int>(out var en) && en >= 1) elements = en; else problems.Add($"{where}: elements is an integer >= 1");
                        break;
                    case "victims":   // ⭐ CE-13049 — {"who": names, "within": m}: only the bursts with such a unit that near
                        if (v is not JsonObject vo || vo["who"]?.ToString() is not { Length: > 0 } vw
                            || vo["within"] is not JsonValue vwv || !vwv.TryGetValue<double>(out var vwd) || vwd <= 0d || vwd > ConditionBook.VictimsReachMetres
                            || vo.Count != 2)
                        { problems.Add($"{where}: victims is {{\"who\": names, \"within\": m (0..{ConditionBook.VictimsReachMetres})}}"); break; }
                        victimsWho = vw; victimsWithin = (float)vwd;
                        break;
                    case "where":
                        if (v is not JsonObject w) { problems.Add($"{where}: where is an object"); break; }
                        foreach (var (f, c) in w)
                            if (c is JsonArray pair && pair.Count == 2 && pair[0] is JsonValue pv && CheckCue.Ops.Contains(pv.ToString()))
                                where_.Add((f, pv.ToString(), pair[1]?.DeepClone()));
                            else where_.Add((f, "==", c?.DeepClone()));
                        break;
                    default: problems.Add($"{where}: unknown key '{k}'"); break;
                }
            }
            // a take anchor's parser checks the take keys; "field" is the verifier's own, so it is checked here
            var anchorProblems = new List<string>();
            var parsed = TakeJson.ParseAnchor(spec, where, anchorProblems);
            problems.AddRange(anchorProblems.Where(p => on is not ("field" or "knowledge" or "far" or "close" or "between" or "window" or "solid" or "cover" or "bunched" or "still" or "exposed" or "perceives" or "report" or "radio" or "hud" or "training" or "heading" or "face" or "gizmo" or "view" or "audio" or "figure" or "flight" or "request" or "flicker" or "slow" or "grade" or "exists" or "land" or "aboard" or "throughwall" or "bearing" or "share" or "route" or "fire" or "grows" or "indoors" or "edge" or "door" or "crossing" or "pops" or "touch" or "inhull") || !p.Contains("is not one of", StringComparison.Ordinal)));
            if (on == "training")   // ⭐ CE-4723 part 1 (TG-3) — a value read through the training service; the path grammar is checked at load
            {
                if (string.IsNullOrWhiteSpace(path) || !TrainingPath.Parse(path).Ok)
                    problems.Add($"{where}: a training cue's path is one of {string.Join(" · ", TrainingPath.Forms)} (got '{path}')");
            }
            if (on == "face")   // ⭐ U-1c — a target face's picture is uploaded to the GPU: the path is loaded(<TKB type id>), read from the map's TargetFacePictures
            {
                if (string.IsNullOrWhiteSpace(path) || !FaceCue.TryParse(path, out _)) problems.Add($"{where}: a face cue's path is loaded(<TKB type id>) (got '{path}')");
            }
            if (on == "audio")   // ⭐ R-4277 — how many times a sound started (the mixer's log): path = the sound, source = model | synth, count = [op, n]
            {
                if (!AudioCue.TryParse(path ?? "", out _)) problems.Add($"{where}: an audio cue's path is {AudioCue.Form} (got '{path}')");
                if (count is null) problems.Add($"{where}: an audio cue needs count ([op, n])");
                if (source is not (null or "model" or "synth")) problems.Add($"{where}: an audio cue's source is model or synth (or none: either)");
            }
            if (on == "gizmo")   // ⭐ U-3 — how many primitives a layer (and optionally one shape) has in the PUBLISHED gizmo frame: path "<layer>[.<shape>]", count [op, n]
            {
                if (string.IsNullOrWhiteSpace(path) || !GizmoCue.TryParse(path, out _, out _)) problems.Add($"{where}: a gizmo cue's path is {GizmoCue.Form} (got '{path}')");
                if (count is null) problems.Add($"{where}: a gizmo cue needs count ([op, n])");
            }
            else if (inReview != null) problems.Add($"{where}: inReview belongs to a gizmo cue");
            if (on == "hud")   // ⭐ S1e-2 (DESIGN_Simulated_Devices §5a) — the published HUD run a view bound to the source draws
            {
                if (string.IsNullOrWhiteSpace(source)) problems.Add($"{where}: a hud cue needs source (the device or unit a view is bound to)");
                if (text is null && count is null) problems.Add($"{where}: a hud cue needs text or count ([op, value])");
            }
            else if (on == "view")   // ⭐ CE-4751 (SV-6) — what a cabin position's display shows: its source label, and (with yawOf) which way it looks
            {
                if (display is not ("shared" or "own")) problems.Add($"{where}: a view cue's display is shared or own");
                if (string.IsNullOrWhiteSpace(source)) problems.Add($"{where}: a view cue needs source (the label the display shows, e.g. vehicleSeat:Commander/hatch or LASER DESIGNATOR)");
                if (text != null || count != null) problems.Add($"{where}: text and count belong to a hud cue");
            }
            else if ((source != null && on != "audio") || text != null || (count != null && on is not ("gizmo" or "audio"))) problems.Add($"{where}: source, text and count belong to a hud cue (count also to a gizmo and an audio cue); source also to a view and an audio cue");
            if (on == "view" && !opGiven) op = "<=";   // the yaw's difference from yawOf is compared with tol: within it by default, `op: ">"` for a view that must have LEFT the unit's heading
            if (on != "view" && (stationGiven || display != null || yawOf != null || tolGiven)) problems.Add($"{where}: station, display, yawOf and tol belong to a view cue");
            if (on == "heading")   // ⭐ CE-4774 (HC-1) — how far a unit / device turned since a named time, 0..180 degrees the short way round
            {
                if (parsed.Who == null) problems.Add($"{where}: a heading cue needs who");
                if (string.IsNullOrWhiteSpace(since) && headingYaw == null) problems.Add($"{where}: a heading cue needs since (an action, anchor or expectation name) or yaw (a compass heading)");
                if (!string.IsNullOrWhiteSpace(since) && headingYaw != null) problems.Add($"{where}: a heading cue takes since OR yaw, not both");
                if (frame != null && frame is not ("mount" or "world")) problems.Add($"{where}: a heading cue's frame is mount or world");
                if (value is not JsonValue hv || !hv.TryGetValue<double>(out var hd) || hd < 0d || hd > 180d) problems.Add($"{where}: a heading cue's value is a number of degrees, 0..180");
            }
            else if (headingYaw != null) problems.Add($"{where}: yaw belongs to a heading cue");
            else if (frame != null || (since != null && on != "grows")) problems.Add($"{where}: frame and since belong to a heading cue (since also to a grows cue)");
            if (everGiven && on != "exists") problems.Add($"{where}: ever belongs to an exists cue");   // ⭐ CE-13446
            if (on == "route")   // ⭐ CE-5130 — the path the unit's mover holds
            {
                if (parsed.Who == null) problems.Add($"{where}: a route cue needs who");
                if (planned is null && routeLength is null && ends is null && passes is null && avoids is null) problems.Add($"{where}: a route cue needs planned, length, ends, passes or avoids");
                if ((ends ?? passes ?? avoids) != null && !o.ContainsKey("within")) problems.Add($"{where}: ends, passes and avoids need within (m)");
            }
            if (memory != null && on != "field") problems.Add($"{where}: memory belongs to a field cue");
            if (on == "request")   // ⭐ CE-2504 (DESIGN_Malfunctions.md §8b) — the latest outcome of the malfunction requests this run's do-rows sent to who
            {
                if (parsed.Who == null) problems.Add($"{where}: a request cue needs who (the unit a malfunction do-row asked)");
                bool isOk = parsed.Is is JsonValue iv && CheckCue.RequestStates.Contains(iv.ToString())
                            || parsed.Is is JsonArray ia && ia.Count > 0 && ia.All(x => x is JsonValue xv && CheckCue.RequestStates.Contains(xv.ToString()));
                if (!isOk) problems.Add($"{where}: a request cue's is is one of {string.Join(", ", CheckCue.RequestStates)} (or a list of them)");
            }
            else if (reason != null) problems.Add($"{where}: reason belongs to a request cue");
            if (on == "window")
            {
                if (string.IsNullOrWhiteSpace(building) == string.IsNullOrWhiteSpace(of)) problems.Add($"{where}: a window cue needs building (its terrain key or label) or of (a vehicle), exactly one");
                var state = parsed.Is is JsonValue wv ? wv.ToString() : null;
                if (state == null || !CheckCue.WindowStates.Contains(state)) problems.Add($"{where}: a window cue's is is one of {string.Join(", ", CheckCue.WindowStates)}");
            }
            else if (on == "solid")   // ⭐ CE-11116 — a solid building's state: its label in `building`
            {
                if (string.IsNullOrWhiteSpace(building)) problems.Add($"{where}: a solid cue needs building (the solid's terrain label)");
                var state = parsed.Is is JsonValue sv ? sv.ToString() : null;
                if (state == null || !CheckCue.SolidStates.Contains(state)) problems.Add($"{where}: a solid cue's is is one of {string.Join(", ", CheckCue.SolidStates)}");
            }
            else if (building != null && on is not ("indoors" or "door")) problems.Add($"{where}: building belongs to a window, solid, indoors or door cue");
            // ⭐ CE-13290 (§25) — the Living City cues
            bool hasPoint = parsed.Point != null || pointKey != null;
            if (on == "grows")
            {
                if (parsed.Who == null) problems.Add($"{where}: a grows cue needs who");
                if (from == null && fromPoint == null && !hasPoint) problems.Add($"{where}: a grows cue needs from ([x, y], a unit or \"@Key\") or point");
                if (string.IsNullOrWhiteSpace(since)) problems.Add($"{where}: a grows cue needs since (an action, anchor or expectation name)");
                if (growBy <= 0d) problems.Add($"{where}: a grows cue needs by (metres, > 0)");
            }
            if (on == "indoors" && parsed.Who == null) problems.Add($"{where}: an indoors cue needs who");
            if (on == "edge")
            {
                if (string.IsNullOrWhiteSpace(edge)) problems.Add($"{where}: an edge cue needs edge (the SUMO edge id)");
                var state = parsed.Is is JsonValue ev ? ev.ToString() : null;
                if (state == null || !CheckCue.EdgeStates.Contains(state)) problems.Add($"{where}: an edge cue's is is one of {string.Join(", ", CheckCue.EdgeStates)}");
            }
            else if (edge != null) problems.Add($"{where}: edge belongs to an edge cue");
            if (on == "door")
            {
                if (string.IsNullOrWhiteSpace(building) || string.IsNullOrWhiteSpace(door)) problems.Add($"{where}: a door cue needs building (its terrain label) and door (its doorId)");
                var state = parsed.Is is JsonValue dv ? dv.ToString() : null;
                if (state == null || !CheckCue.DoorStateNames.Contains(state)) problems.Add($"{where}: a door cue's is is one of {string.Join(", ", CheckCue.DoorStateNames)}");
            }
            else if (door != null) problems.Add($"{where}: door belongs to a door cue");
            // ⭐ CE-13447 — who got in or out of a vehicle at once, though it has a door or a ramp for him
            if (on == "pops")
            {
                if (parsed.Who == null) problems.Add($"{where}: a pops cue needs who (the units judged)");
                if (parsed.Is != null && parsed.Is.ToString() is not ("in" or "out" or "moving")) problems.Add($"{where}: a pops cue's is is in, out (absent: either) or moving");
            }
            // ⭐⭐ CE-13146 — fighting aboard
            if (on is "aboard" or "throughwall" or "bearing")
            {
                if (parsed.Who == null) problems.Add($"{where}: {(on == "aboard" ? "an" : "a")} {on} cue needs who (the units judged)");
                if (on == "bearing" && string.IsNullOrWhiteSpace(of) == !hasPoint) problems.Add($"{where}: a bearing cue needs of (the enemy) or point, exactly one");
                else if (on == "aboard" && string.IsNullOrWhiteSpace(of)) problems.Add($"{where}: an aboard cue needs of (the vehicle)");   // ⭐ CE-13469 — throughwall without of: the terrain's buildings
            }
            else if (of != null && on != "window") problems.Add($"{where}: of belongs to an aboard, throughwall, window or bearing cue");
            if (inVehicle != null)
            {
                if (on != "near") problems.Add($"{where}: in belongs to a near cue");
                if (parsed.Who == null || parsed.Point == null) problems.Add($"{where}: a near cue with in needs who and point (a pair in the vehicle's frame, not a key)");
            }
            if (how != null && (on != "aboard" || how is not ("standing" or "seated" or "any"))) problems.Add($"{where}: how is standing, seated or any, on an aboard cue");
            if (on == "bearing")
            {
                if (!minGiven || !maxGiven || min > max) problems.Add($"{where}: a bearing cue needs min and max (degrees, 0..180, min <= max)");
            }
            else if (on == "flicker" && what == "heading" && maxGiven && !minGiven) { if (!(max > deg)) problems.Add($"{where}: max (degrees) is more than deg"); }   // ⭐ CE-13461 — a larger swing is a corner
            else if (minGiven || maxGiven) problems.Add($"{where}: min and max belong to a bearing cue");
            if (on != "bearing" && o.ContainsKey("beyond")) problems.Add($"{where}: beyond belongs to a bearing cue");
            if (on == "share")
            {
                if (inner == null) problems.Add($"{where}: a share cue needs cue (the state cue whose share of the time is judged)");
                if (value is not JsonValue shv || !shv.TryGetValue<double>(out var shd) || shd < 0d || shd > 1d) problems.Add($"{where}: a share cue's value is a share, 0..1");
                if (!opGiven) op = ">=";
                if (forSeconds > 0d) problems.Add($"{where}: for belongs inside the share cue's cue");
            }
            else if (inner != null || atLeastGiven) problems.Add($"{where}: cue and atLeast belong to a share cue");
            if (throughText != null && (on != "shot" || throughText.Length == 0)) problems.Add($"{where}: through on a shot is a material or kind text");
            if (notThrough != null && (on != "shot" || notThrough.Length == 0)) problems.Add($"{where}: notThrough is a material or kind text, on a shot cue");
            // ⭐ CE-4672 (the street fight) — in cover / in the open, and a group bunched together
            if (on == "cover")
            {
                if (parsed.Who == null) problems.Add($"{where}: a cover cue needs who");
                var state = parsed.Is is JsonValue cv ? cv.ToString() : null;
                if (state == null || !CheckCue.CoverStates.Contains(state)) problems.Add($"{where}: a cover cue's is is one of {string.Join(", ", CheckCue.CoverStates)}");
                if (m <= 0f) problems.Add($"{where}: a cover cue needs m (metres from the nearest cover point, > 0)");
            }
            if (on == "fire" && !hasPoint) problems.Add($"{where}: a fire cue needs point (where a fire burns, within `within` m)");   // ⭐ CE-3904
            if (strength != null && on != "fire") problems.Add($"{where}: strength is a fire cue's (the strongest burning spot near its point)");   // ⭐ CE-13495
            if (on == "exists")   // ⭐ CE-13113 (Water & Boats §10.6a rows 1 / 7) — live entities the name matches; the quantifier counts them, never ⇒ gone
            {
                if (parsed.Who == null) problems.Add($"{where}: an exists cue needs who");
            }
            if (on == "land")     // ⭐ CE-13113 (§10.6a row 5) — per unit: on dry ground, or in water
            {
                if (parsed.Who == null) problems.Add($"{where}: a land cue needs who");
                var state = parsed.Is is JsonValue lv ? lv.ToString() : null;
                if (state == null || !CheckCue.LandStates.Contains(state)) problems.Add($"{where}: a land cue's is is one of {string.Join(", ", CheckCue.LandStates)}");
            }
            if (on == "bunched")
            {
                if (parsed.Who == null) problems.Add($"{where}: a bunched cue needs who (the group, e.g. \"*Red Squad 1 \")");
                if (m <= 0f) problems.Add($"{where}: a bunched cue needs m (metres from the group's centre, > 0)");
            }
            // ⭐ CE-13490 — a man on foot standing inside a vehicle
            if (on == "inhull")
            {
                if (parsed.Who == null) problems.Add($"{where}: an inhull cue needs who (the people judged)");
                if (m <= 0f) problems.Add($"{where}: an inhull cue needs m (metres he stands inside the hull, > 0)");
            }
            // ⭐ CE-18128 — two hulls run into each other: m = how deep (m), so a mirror's width is no crash
            if (on == "touch")
            {
                if (parsed.Who == null) problems.Add($"{where}: a touch cue needs who (the vehicles, e.g. \"* strike \")");
                if (m <= 0f) problems.Add($"{where}: a touch cue needs m (metres one hull stands inside the other, > 0)");
            }
            // ⭐ CE-2455 (the urban fight suite) — "still" (a man who has not moved), "for" (held that long), "fighting" (only the men still in the fight)
            if (on == "still")
            {
                if (parsed.Who == null) problems.Add($"{where}: a still cue needs who");
                if (m <= 0f) problems.Add($"{where}: a still cue needs m (metres he may move and still be still, > 0)");
                if (forSeconds <= 0d) problems.Add($"{where}: a still cue needs for (seconds he has not moved, > 0)");
            }
            if (on == "exposed")
            {
                if (parsed.Who == null) problems.Add($"{where}: an exposed cue needs who (the men judged)");
                if (parsed.By == null) problems.Add($"{where}: an exposed cue needs by (the enemies whose eyes count)");
            }
            if (on == "flicker")   // ⭐ CE-2539 (DESIGN_Combat_Realism_Pack §4)
            {
                if (parsed.Who == null) problems.Add($"{where}: a flicker cue needs who");
                bool gait = what is "backward" or "creep" or "snap" or "spin";   // ⭐ CE-13468 — the walking rows (DESIGN_Combat_Realism_Pack §4a)
                if (what is not ("stance" or "heading" or "field" or "turn") && !gait) problems.Add($"{where}: a flicker cue's what is stance or heading or field or turn (or a gait: backward, creep, snap, spin)");
                if (what == "turn" && !(m > 0f)) problems.Add($"{where}: a flicker cue with what turn needs m (the place it turns round in, metres > 0)");   // ⭐ CE-13461
                if ((what == "field") != (path != null)) problems.Add($"{where}: a flicker cue needs path with what field, and only then");
                if (what != "turn" && !gait && changes < 2) problems.Add($"{where}: a flicker cue needs changes (a whole count >= 2)");
                if (gait && changes != 0) problems.Add($"{where}: a gait flicker cue ({what}) counts no changes");
                if (what != "turn" && what != "backward" && what != "creep" && what != "spin" && !(over > 0d)) problems.Add($"{where}: a flicker cue needs over (seconds > 0)");
                if (what == "creep" ? deg != 45d : !(deg > 0d && deg <= (what == "turn" ? 720d : what == "spin" ? 3600d : 180d))) problems.Add(what == "creep" ? $"{where}: a creep cue takes no deg" : $"{where}: deg is degrees, 0..180 (spin: degrees per second)");
                if (gait && !(speed > 0d)) problems.Add($"{where}: a gait flicker cue needs speed (m/s > 0: walking from it; creep: below it)");
            }
            else if (what != null || changes != 0 || over != 0d) problems.Add($"{where}: what, changes and over belong to a flicker cue");
            if (on == "slow")   // ⭐ CE-2539 — moving slower than speed while an enemy sees him upright
            {
                if (parsed.Who == null) problems.Add($"{where}: a slow cue needs who (the men judged)");
                if (parsed.By == null) problems.Add($"{where}: a slow cue needs by (the enemies whose eyes count)");
                if (!(speed > 0d)) problems.Add($"{where}: a slow cue needs speed (m/s > 0)");
            }
            else if (on == "grade")   // ⭐ CE-13004 (MF-1 B-2; DESIGN_Terrain_Height §10.1) — the ground's grade under a unit, its hull's pitch against it
            {
                if (parsed.Who == null) problems.Add($"{where}: a grade cue needs who (the units judged)");
                if (metric is not ("ground" or "pitch" or "tilt" or "excess")) problems.Add($"{where}: a grade cue's metric is ground, pitch, tilt or excess (degrees)");
                if (value is not JsonValue gv || !gv.TryGetValue<double>(out _)) problems.Add($"{where}: a grade cue's value is degrees");
                if (speed < 0d) problems.Add($"{where}: a grade cue's speed is m/s (>= 0): only units moving faster count");
            }
            else if (speed != 0d && !(on == "flicker" && what is "backward" or "creep" or "snap" or "spin")) problems.Add($"{where}: speed belongs to a slow, grade or gait flicker cue");
            if (on == "perceives")   // ⭐ CE-2476 (Sensing §8.6e) — a unit's beliefs against the real enemies
            {
                if (parsed.Who == null) problems.Add($"{where}: a perceives cue needs who (the men, or with squad: true the commanders, whose beliefs are judged)");
                if (string.IsNullOrWhiteSpace(truth)) problems.Add($"{where}: a perceives cue needs truth (the real enemies, a name or *part)");
                if (metric == null || !PerceptionScore.Metrics.Contains(metric)) problems.Add($"{where}: a perceives cue's metric is one of {string.Join(", ", PerceptionScore.Metrics)}");
                if (value is not JsonValue pv2 || !pv2.TryGetValue<int>(out _)) problems.Add($"{where}: a perceives cue's value is a whole count");
                if (m < 0f) problems.Add($"{where}: m is metres (>= 0)");
            }
            else if (truth != null || (metric != null && on != "grade") || squad || !through) problems.Add($"{where}: truth, metric, squad and through belong to a perceives cue (metric to a grade cue too)");
            if (forSeconds < 0d) problems.Add($"{where}: for is seconds (>= 0)");
            if (forSeconds > 0d && on is "shot" or "blast" or "hit" or "report" or "radio") problems.Add($"{where}: for belongs to a state cue (a {on} is an event)");
            if ((says != null || overlap) && on != "radio") problems.Add($"{where}: says and overlap belong to a radio cue");   // ⭐ CE-13499
            if (on is "report" or "radio")   // ⭐ CE-4676 — a report the inbox saw: by (the sender), target (the addressee), is (its kind or kinds)
            {
                foreach (var k in parsed.Is is JsonArray ks ? ks.Select(x => x?.ToString()) : parsed.Is is JsonValue kv ? new[] { kv.ToString() } : Array.Empty<string?>())
                    if (!Enum.TryParse<Fdp.Toolkit.Squad.Command.ReportKind>(k, ignoreCase: true, out var rk) || rk == Fdp.Toolkit.Squad.Command.ReportKind.NoReport || on == "radio" && !Fdp.Toolkit.Squad.Command.DispatchRadio.IsRadio(rk))
                        problems.Add(on == "radio" ? $"{where}: a radio cue's is is a radio line (CallReceived, UnitDispatched, DispatchAck, UnitOnScene, HelpRequested, UnitClear), not '{k}'"
                                                    : $"{where}: a report cue's is is a report kind (Contact, Spot, Sitrep, Lace, Progress, Request), not '{k}'");
            }
            if (free && !(on == "flicker" && what == "creep")) problems.Add($"{where}: free belongs to a creep flicker cue (a walker free of body contact)");
            if (fighting && inVehicle == null && on is not ("cover" or "still" or "field" or "bunched" or "exposed" or "close" or "far" or "flicker" or "slow" or "aboard" or "throughwall" or "bearing" or "grows" or "indoors")) problems.Add($"{where}: fighting belongs to a cover, still, field, bunched, exposed, close, far, flicker or slow cue (or an aboard, throughwall, bearing or near-in cue)");
            if (men != 2 && on != "bunched") problems.Add($"{where}: men belongs to a bunched cue");
            if (dead && on != "field") problems.Add($"{where}: dead belongs to a field cue");
            if (upright && on is not ("cover" or "exposed")) problems.Add($"{where}: upright belongs to a cover or exposed cue");
            if (also.Count > 0 && on != "field") problems.Add($"{where}: also belongs to a field cue");
            parsed = parsed with { On = on };
            if (on == "field")
            {
                if (string.IsNullOrWhiteSpace(path)) problems.Add($"{where}: a field cue needs path (Component.Field)");
                if (parsed.Who == null) problems.Add($"{where}: a field cue needs who");
            }
            if (on == "figure")   // ⭐ §24 EO-3 (CE-4809) — an engagement ROW: who = the figure's name, path = name · site · noShoot · seenAt · downAt · alive · count
            {
                if (string.IsNullOrWhiteSpace(path)) problems.Add($"{where}: a figure cue needs path (name · site · noShoot · seenAt · downAt · alive · count)");
                if (parsed.Who == null) problems.Add($"{where}: a figure cue needs who (the figure's name, or *part)");
            }
            if (on == "flight")   // ⭐ CE-2515 (drone §9.6) — the drone's sealed flight segments: who = the drone's name, path = segments · contiguous · points · lastIndex · firstPointTakeOff · <event>At
            {
                if (string.IsNullOrWhiteSpace(path)) problems.Add($"{where}: a flight cue needs path (segments · contiguous · points · lastIndex · firstPointTakeOff · takeOffAt · touchdownAt · linkLostAt · linkBackAt · malfunctionStartAt · malfunctionEndAt · gpsLostAt · gpsBackAt · linkLossStartedAt · linkLostLagMs)");
                if (parsed.Who == null) problems.Add($"{where}: a flight cue needs who (the drone's name)");
            }
            if (on == "knowledge")
            {
                if (parsed.Who == null) problems.Add($"{where}: a knowledge cue needs who (the minefield's name)");
                if (side == null || !Enum.TryParse<ForceId>(side, ignoreCase: true, out _)) problems.Add($"{where}: a knowledge cue needs side (a ForceId: Friend, Hostile, …)");
                var state = parsed.Is is JsonValue sv ? sv.ToString() : null;
                if (state == null || !CheckCue.KnowledgeStates.Contains(state))
                    problems.Add($"{where}: a knowledge cue's is is one of {string.Join(", ", CheckCue.KnowledgeStates)}");
                if (!opGiven) op = ">=";
                value ??= JsonValue.Create(1);
            }
            else if (side != null) problems.Add($"{where}: side belongs to a knowledge cue");
            if (on is "cover" or "bunched" or "still" or "exposed" or "touch" or "inhull")
            {
                if (from != null) problems.Add($"{where}: from belongs to a far / close / between cue");
            }
            else if (on is "far" or "close")
            {
                if (parsed.Who == null) problems.Add($"{where}: a {on} cue needs who");
                if (from == null && !hasPoint) problems.Add($"{where}: a {on} cue needs from (a unit or \"@Key\") or point");
                if (m <= 0f) problems.Add($"{where}: a {on} cue needs m (metres, > 0)");
            }
            if (mask != 0 && (mask < 0 || on != "flicker" || what != "field")) problems.Add($"{where}: mask is a whole number > 0 and belongs to a flicker cue with what field");
            if ((around != 0 || gesturing != null) && on != "close") problems.Add($"{where}: around and gesturing belong to a close cue");
            else if (around != 0 && (around < 2 || from == null)) problems.Add($"{where}: around is a whole count >= 2 of the units round the same from unit");
            if (gesturing != null && !Enum.TryParse<Fdp.Toolkit.Combat.GestureKind>(gesturing, true, out _)) problems.Add($"{where}: '{gesturing}' is no gesture ({string.Join(", ", Enum.GetNames<Fdp.Toolkit.Combat.GestureKind>())})");
            if (on is "cover" or "bunched" or "still" or "exposed" or "touch" or "inhull" or "far" or "close") { }
            else if (on == "between")
            {
                if (parsed.Who == null) problems.Add($"{where}: a between cue needs who (the units that must or must not be in the corridor)");
                if (from == null || to == null) problems.Add($"{where}: a between cue needs from and to (the two units the corridor joins)");
                if (m <= 0f) problems.Add($"{where}: a between cue needs m (the corridor's half-width, metres, > 0)");
                if (margin < 0f) problems.Add($"{where}: a between cue's margin is metres (>= 0)");
            }
            else if (from != null && on != "grows") problems.Add($"{where}: from belongs to a far / close / between / grows cue");
            if (on != "between" && (to != null || margin != 3f)) problems.Add($"{where}: to and margin belong to a between cue");
            if (!CheckCue.Ops.Contains(op)) problems.Add($"{where}: op '{op}' is not one of {string.Join(" ", CheckCue.Ops)}");
            if (!IsQuantifier(quantifier)) problems.Add($"{where}: quantifier is any, all, atLeast:n or atLeast:P% (1..100)");
            // ⭐⭐ CE-13383 — a quantifier on a cue that cannot COUNT units is refused at load, never silently read as "any"
            //   (📌 S6's gate probe: "atLeast:250 near" held with one man there — the near cue then ignored it; it counts now)
            else if (quantifierGiven && !CheckCue.Counts.Contains(on)) problems.Add($"{where}: quantifier belongs to a cue that counts units ({string.Join(", ", CheckCue.Counts)}); a {on} cue cannot count");
            if (where_.Count > 0 && on is not ("shot" or "blast" or "field")) problems.Add($"{where}: where filters a shot or a blast row (or, on a field cue, the elements of a * path)");
            if (where_.Count > 0 && on == "field" && !(path ?? "").Contains(".*.", StringComparison.Ordinal)) problems.Add($"{where}: where on a field cue filters the elements of a path with a * part");
            if (hit != null && on != "shot") problems.Add($"{where}: hit belongs to a shot cue");
            if (victimsWho != null && on != "blast") problems.Add($"{where}: victims belongs to a blast cue");
            if (sinceCue != null && (on != "field" || sinceCue.On != "field")) problems.Add($"{where}: sinceEach belongs to a field cue and holds a field cue (the same units, per unit)");
            return new CheckCue { Says = says, Overlap = overlap, Mask = mask, Around = around, Gesturing = gesturing, Spec = parsed, Where = where_, Hit = hit, Path = path, Op = op, Value = value, Quantifier = quantifier, Elements = elements, Side = side, From = from, To = to, Margin = margin, M = m, Building = building, Dead = dead, Upright = upright, Also = also, For = forSeconds, Fighting = fighting, Free = free, Men = men,
                                 Truth = truth, Metric = metric, Squad = squad, Through = through, Memory = memory, Source = source, Element = element, Text = text, Count = count, Strength = strength, Reason = reason, InReview = inReview, Frame = frame ?? "world", Since = since, ViewStation = viewStation, Display = display, PointKey = pointKey, FromPoint = fromPoint, GrowBy = growBy, Edge = edge, Door = door, Ever = everGiven, Yaw = headingYaw, YawOf = yawOf, Tol = tol, What = what, Changes = changes, Over = over, Deg = deg, Speed = speed,
                                 In = inVehicle, Of = of, How = how ?? "any", Min = min, Max = max, WithinM = withinM, BeyondM = beyondM, VictimsWho = victimsWho, VictimsWithinM = victimsWithin, SinceEach = sinceCue, Inner = inner, While = gateCue, AtLeastSeconds = atLeast, Planned = planned, RouteLength = routeLength, Ends = ends, Passes = passes, Avoids = avoids, ThroughText = throughText, NotThrough = notThrough };
        }
    }
}
