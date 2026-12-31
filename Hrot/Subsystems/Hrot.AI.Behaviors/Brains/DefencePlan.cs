using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.Toolkit.Aggregate;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Perception.Survey;
using Fdp.Toolkit.Spatial.Eqs;
using FDP.Eqs;
using Fdp.Toolkit.Squad;
using Fdp.Toolkit.Squad.Command;
using Fdp.Toolkit.Squad.Maneuvers;
using Fdp.Toolkit.Squad.Primitives;
using Fdp.Toolkit.Squad.Systems;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-8303</c> (D-P3 DP3-A, R-4286; 📄 docs/designs/aggregate-units/DESIGN_DP3_Planned_Posts.md §3) — WHO the defence plan posts:
    /// the crew <see cref="DefencePlan.Step{TCrew}"/> reads instead of a roster. Two implementations, both structs (a constrained generic, no
    /// boxing — R-2084): <see cref="RosterCrew"/> (the physical squad, its live men) and <see cref="SlotCrew"/> (a stochastic squad's slot table,
    /// every virtual man on his fallback point). Index <c>i</c> is the crew's own index (a roster slot / a unit slot) — the plan's
    /// <see cref="DefencePosts.PostOf"/> is per that index.
    /// </summary>
    public interface IDefenceCrew
    {
        EntityRepository World { get; }
        /// <summary>The entity that owns the asks' child sensors (EQS / survey) and whose engagement area aims them.</summary>
        Entity Carrier { get; }
        double Now { get; }
        /// <summary>Crew indices 0 … Count−1 (the plan reads at most <see cref="DefencePosts.Capacity"/>).</summary>
        int Count { get; }
        /// <summary>Is member <paramref name="i"/> in the fight?</summary>
        bool Live(int i);
        /// <summary>As <see cref="Live(int)"/>, and where he stands.</summary>
        bool Live(int i, out Vector3 at);
        /// <summary>Does member <paramref name="i"/> carry the automatic weapon (D-2h)?</summary>
        bool Support(int i);
        /// <summary>Slot 0 of the asks (the origin they are measured from); null ⇒ nothing to plan this frame.</summary>
        Entity Origin();
        /// <summary>⭐ <c>CE-13015</c> — the entity of live member <paramref name="i"/> (an ask may be made from him); <see cref="Origin"/> for a
        /// crew without bodies; null when he is not live.</summary>
        Entity Member(int i);
        /// <summary>The tier the window way is chosen by (D-2b, D-2j, D-2l).</summary>
        ProficiencyTier MedianTier();
        /// <summary>⭐ D-11 B — the point the posts FACE (a sector plan: the window / roof / cover asks and the gun fan aim at it); false ⇒ an
        /// all-round plan. A defence's is its engagement area (<see cref="EngagementAreas.TryAllowPoint"/>); a base of fire's, its reported posts.</summary>
        bool Facing(out Vector3 at);
        /// <summary>⭐ <c>CE-2555</c> (DA-104) — the sector's two edge points (an arc's bearings at <see cref="Facing"/>'s range); false ⇒ the
        /// window ask has only the one point (an area, a base of fire's reported posts, all-round).</summary>
        bool FacingEdges(out Vector3 left, out Vector3 right);
        /// <summary>⭐ <c>CE-2555</c> (DA-105) — a DEFENCE crew holds the building its position stands in (the house filter, the wider ring, the spares);
        /// ⛔ a base of fire does not: it needs firing positions on its targets, never a room corner (📐 village-street-fight: its rounds stopped landing).</summary>
        bool HoldsBuilding { get; }
        /// <summary>⭐ D-13 — does a man left WITHOUT a post get a dispersal spot (<see cref="DefencePlan.DispersalMetres"/> apart)? True for real men;
        /// ⛔ false for a stochastic squad's slots: their "no post" IS a designed place, the D-P5 fallback line the manager materialises (DP3).</summary>
        bool DispersesUnposted { get; }
    }

    /// <summary>⭐ <c>CE-8303</c> (DP3-A) — the PHYSICAL squad's crew: its roster, exactly what <see cref="SquadDefendPlay"/> read before the
    /// extract (live = in the fight with a body, the first live man the origin, the commander the carrier, the median live man's tier).</summary>
    public readonly struct RosterCrew : IDefenceCrew
    {
        private readonly SquadPlayContext _ctx;
        public RosterCrew(in SquadPlayContext ctx) { _ctx = ctx; }

        public EntityRepository World => _ctx.World;
        public Entity Carrier => _ctx.Commander;
        public double Now => _ctx.Now;
        public int Count => _ctx.Roster.Count;
        public bool Live(int i) => _ctx.Live(i, out _);
        public bool Live(int i, out Vector3 at)
        {
            bool live = _ctx.Live(i, out var m);
            at = live ? _ctx.At(m) : default;
            return live;
        }
        public bool Support(int i) => SquadRoles.CarriesSupportWeapon(SquadRoles.Of(_ctx.World, in _ctx.Roster, i));
        public Entity Origin() => SquadManeuverRunner.FirstLive(in _ctx);
        public Entity Member(int i) => _ctx.Live(i, out var m) ? m : Entity.Null;
        public bool Facing(out Vector3 at) => EngagementAreas.TryAllowPoint(_ctx.World, _ctx.Commander, out at);
        public bool FacingEdges(out Vector3 left, out Vector3 right) => EngagementAreas.TryAllowEdges(_ctx.World, _ctx.Commander, out left, out right);
        public bool HoldsBuilding => true;
        public bool DispersesUnposted => true;

        /// <summary>⭐ D-2b (DA-6, DA-16, DA-42) — the squad's median live man's tier.</summary>
        public ProficiencyTier MedianTier()
        {
            Span<Entity> men = stackalloc Entity[DefencePosts.Capacity];
            int n = 0;
            for (int i = 0; i < _ctx.Roster.Count && n < men.Length; i++)
                if (_ctx.Live(i, out var m)) men[n++] = m;
            return ProficiencyOf.MedianTier(_ctx.World, men[..n]);
        }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-8303</c> (DP3-A / DP3-B, R-4286) — a STOCHASTIC squad's crew: the unit entity is the carrier AND the origin (EQS §19.5: slot 0 may
    /// be any placed entity), its slot table the men — slot <c>i</c> live while <see cref="UnitSlotTable.IsUp"/>, standing on the
    /// <see cref="UnitSplits.FallbackPosts"/> point of its live rank (the order <c>Materialise</c> walks), the automatic weapon its
    /// <see cref="Fdp.Toolkit.Aggregate.SlotRole.MachineGunner"/>, the tier the unit's own proficiency (else Regular). ⚠ Squad echelon only (≤ 13 slots): the caller
    /// fills <paramref name="fallback"/> from the same table.
    /// </summary>
    public readonly struct SlotCrew : IDefenceCrew
    {
        /// <summary>The slots a squad's table may use (<see cref="UnitSlotTable.CapacityFor"/> of echelon 0).</summary>
        public const int MaxSlots = 13;

        private readonly EntityRepository _world;
        private readonly Entity _unit;
        private readonly double _now;
        private readonly UnitSlotTable _slots;   // a copy (≤ 968 B, on the stack) — the table may move while the plan runs
        private readonly Vector3[] _fallback;

        public SlotCrew(EntityRepository world, Entity unit, double now, in UnitSlotTable slots, Vector3[] fallback)
        {
            _world = world; _unit = unit; _now = now; _slots = slots; _fallback = fallback ?? Array.Empty<Vector3>();
        }

        public EntityRepository World => _world;
        public Entity Carrier => _unit;
        public double Now => _now;
        public int Count => Math.Min((int)_slots.Count, MaxSlots);
        public bool Live(int i) => i < Count && _slots.IsUp(i);
        public bool Live(int i, out Vector3 at)
        {
            at = default;
            if (!Live(i)) return false;
            int rank = 0;
            for (int j = 0; j < i; j++) if (_slots.IsUp(j)) rank++;
            if (rank < _fallback.Length) at = _fallback[rank];
            return true;
        }
        public bool Support(int i) => _slots.Slots[i].Role == Fdp.Toolkit.Aggregate.SlotRole.MachineGunner;
        public Entity Origin() => _unit;
        public Entity Member(int i) => Live(i) ? _unit : Entity.Null;   // no bodies: every ask is the unit's
        public ProficiencyTier MedianTier() => ProficiencyOf.Tier(_world, _unit);
        public bool Facing(out Vector3 at) => EngagementAreas.TryAllowPoint(_world, _unit, out at);
        public bool FacingEdges(out Vector3 left, out Vector3 right) => EngagementAreas.TryAllowEdges(_world, _unit, out left, out right);
        public bool HoldsBuilding => true;
        public bool DispersesUnposted => false;   // ⭐ D-13 — the slots' no-post is the D-P5 fallback line (DP3)

    }

    /// <summary>⭐ <c>CE-8303</c> — the one outstanding EQS ask of a plan (what <see cref="SquadPlayState.Sensor"/> /
    /// <see cref="SquadPlayState.LastAnswerTick"/> hold for the physical play).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct DefenceAsk
    {
        public EqsSensorHandle Sensor;
        public uint LastAnswerTick;
    }

    /// <summary>
    /// ⭐⭐⭐ <c>CE-8303</c> (D-P3 DP3-A, R-4286; 📄 docs/designs/aggregate-units/DESIGN_DP3_Planned_Posts.md §3 / §4) — THE squad defence's post
    /// plan, ONE implementation over an <see cref="IDefenceCrew"/>: the authored posts, the window ask (+ the frame survey), the roof ask and the
    /// cover ask for the men still without a post, the coverage fan (all-round) or the gun fan (sector). ⭐ The body of <c>SquadDefendPlay.Plan</c>
    /// and its helpers MOVED here unchanged (D-2a … D-2m, 📄 DESIGN_Defend_And_Attack_Position.md §8c) — only the roster became the crew and the
    /// commander the crew's carrier. Called every frame until it returns <c>true</c> (the posts are Ready).
    /// </summary>
    /// <summary>
    /// ⭐ <c>CE-2555</c> (DA-105, R-2166; 📄 DESIGN_Defend_And_Attack_Position.md §8c D-2o) — a HOUSE defence read from the squad's building survey
    /// (R-2037: the brain reads no world geometry): which building the position stands in, and whether a point lies inside its footprint.
    /// </summary>
    public static class HouseSurvey
    {
        /// <summary>A building centre this close to the position counts as the house even when no room holds the position (m).</summary>
        public const float CentreMetres = 3f;

        /// <summary>The non-solid building whose room holds <paramref name="position"/> (any level), else one whose centre is within
        /// <see cref="CentreMetres"/>; −1 = none (the open, or no survey).</summary>
        public static int HomeOf(WorldSurveyPayload? answer, Vector3 position)
        {
            if (answer == null) return -1;
            for (int r = 0; r < answer.Rooms.Count; r++)
            {
                var room = answer.Rooms[r];
                if (room.Corners.Length >= 8 && AttackObjectives.InQuad(room.Corners, position.X, position.Y) && !Solid(answer, room.Building))
                    return room.Building;
            }
            int best = -1; float bestD = CentreMetres;
            for (int b = 0; b < answer.Buildings.Count; b++)
            {
                var bc = answer.Buildings[b];
                if (bc.Solid) continue;
                float d = Vector2.Distance(new Vector2(bc.CentreX, bc.CentreY), new Vector2(position.X, position.Y));
                if (d <= bestD) { bestD = d; best = bc.Building; }
            }
            return best;
        }

        /// <summary>Does <paramref name="p"/> lie inside <paramref name="building"/>'s footprint — inside its outside faces (the lowest level's),
        /// else inside one of its rooms? A building the survey has neither for holds nothing.</summary>
        public static bool Holds(WorldSurveyPayload answer, int building, Vector3 p)
        {
            int level = int.MaxValue;
            for (int f = 0; f < answer.Faces.Count; f++)
                if (answer.Faces[f].Building == building && answer.Faces[f].Level < level) level = answer.Faces[f].Level;
            if (level != int.MaxValue)
            {
                bool inside = false;   // crossing count over the faces (their order does not matter)
                for (int f = 0; f < answer.Faces.Count; f++)
                {
                    var face = answer.Faces[f];
                    if (face.Building != building || face.Level != level) continue;
                    if ((face.AY > p.Y) != (face.BY > p.Y) && p.X < (face.BX - face.AX) * (p.Y - face.AY) / (face.BY - face.AY) + face.AX) inside = !inside;
                }
                return inside;
            }
            for (int r = 0; r < answer.Rooms.Count; r++)
            {
                var room = answer.Rooms[r];
                if (room.Building == building && room.Corners.Length >= 8 && AttackObjectives.InQuad(room.Corners, p.X, p.Y)) return true;
            }
            return false;
        }

        private static bool Solid(WorldSurveyPayload answer, int building)
        {
            for (int b = 0; b < answer.Buildings.Count; b++) if (answer.Buildings[b].Building == building) return answer.Buildings[b].Solid;
            return false;
        }
    }

    public static class DefencePlan
    {
        /// <summary>One step of the plan. True once the posts are given (<see cref="DefencePosts.Ready"/> = 1 this call).</summary>
        public static bool Step<TCrew>(ref DefencePosts posts, ref DefenceAsk ask, in TCrew crew, in AuthoredPosts authored, Vector3 position, float radius)
            where TCrew : struct, IDefenceCrew
        {
            bool hasEa = crew.Facing(out var ea);   // ⭐ D-11 B — the crew says where its posts face
            var from = crew.Origin();
            if (from.IsNull) return false;
            if (posts.AuthoredPlaced == 0)
            {
                // ⭐ D-2f (DA-5, DA-46) — the authored fighting positions first: the picker hands them out before any terrain point, and
                //   when every live man holds one the terrain is not asked at all
                posts.AuthoredPlaced = 1;
                for (int k = 0; k < authored.Count; k++)
                    unsafe { posts.AddAuthored(authored.Point(k), authored.Window[k] != 0, authored.Watch(k)); }
                if (posts.Count > 0) PickAll(ref posts, in crew);   // both asks below run only for the men still without a post
            }
            // ⭐⭐ CE-13015 (DA-107, R-4406; 📄 Defend & Attack §8c D-2p, Fighting Position FP-5) — the dug FIGHTING POSITIONS round the position next
            //   (a trench's bays, a foxhole): earthworks made to fight from, before any window, roof or plain cover. The brain never reads the terrain
            //   (R-4405): the SimHost answers FindFightingPosition (free points only), the same ask a lone man uses. A bay's point is on its floor; the
            //   man standing in it takes the lip nearest the way he faces (FightingPositions.TryStandingIn), so a defender facing the sector holds
            //   the sector's lip. Both lips of a bay are one point ⇒ dedupe. 📐 front-trench-occupy: the squad stood round the trench, one man in a bay by chance.
            //   ⭐ It runs BESIDE the window ask (both asked on the same frame, no extra round trip): the holes are taken in first, and the window
            //   answer is read only once they are in (HolesFirst).
            if (posts.HoleStage == 1 || (posts.HoleStage == 0 && AnyWithoutPost(ref posts, in crew)))
            {
                if (posts.HoleStage == 0) { posts.HoleStage = 1; posts.StageSince = (SimInstant)crew.Now; posts.HoleAsker = 0; }
                var child = EqsChildSensor.Find(crew.World, crew.Carrier, SquadDefendPlay.HoleSite);
                var holeAsk = new DefenceAsk { Sensor = child.IsNull ? default : new EqsSensorHandle(child) };
                // ⭐ CE-13015 — the search is centred on its SELF (the first man; the cover generator's rule), but the bays belong to the DEFENDED
                //   POSITION: the circle is widened by his distance from it so it holds the whole area, and only the bays inside the area are kept.
                //   📐 front-trench-occupy: fired on 20 m short of the trench, a 30 m circle round the first man held 4 of its ~24 bays ⇒ five men
                //   were posted in the open beside it.
                //   ⭐ An answer holds at most 16 points nearest the asker, and a bay comes back once per lip ⇒ ~8 bays within ~20 m of him
                //   (📐 front-trench-occupy: 5 of 9 men got one). So the men still without a post ask again, one round each from such a man
                //   (HoleAsker = his index + 1), while a round still finds new bays — at most HoleRounds rounds.
                var asker = posts.HoleAsker == 0 ? from : crew.Member(posts.HoleAsker - 1);
                if (asker.IsNull) asker = from;
                Vector3 fromAt = crew.World.HasComponent<SimTransform>(asker) ? (Vector3)crew.World.GetComponentRO<SimTransform>(asker).Position : position;
                // ⭐ CE-2604 — a later round asks at an END of the bays already given out (alternately each end), nearest that end first: asked round a man
                //   standing behind the taken stretch it returned the same bays and the rounds stopped. 📐 tut-m1-ground: 6 of a 60 m trench's ~24 bays
                //   posted, two men left holding in the open 35 m behind it
                Vector3 end = default;
                bool atEnd = posts.HoleRound > 0 && EndOfBays(ref posts, in crew, posts.HoleRound, out end);
                float reach = atEnd ? radius : radius + new Vector2(fromAt.X - position.X, fromAt.Y - position.Y).Length();
                bool answered = SquadManeuverRunner.AskTerrainAll(crew.World, crew.Carrier, ref holeAsk.Sensor, ref holeAsk.LastAnswerTick,
                    atEnd ? FindFightingPositionNearPoint.BlueprintId : FindFightingPosition.BlueprintId, SquadDefendPlay.HoleSite, reach, asker,
                    atEnd ? end : hasEa ? ea : position, out var holes);
                int before = posts.Count;
                if (Settle(ref posts, ref holeAsk, in crew, answered, in holes, window: false, dedupe: true, within: position, withinRadius: radius, spacing: DefencePostPicker.SpacingMetres))
                {
                    for (int k = before; k < posts.Count; k++) unsafe { posts.Hole[k] = 1; }   // ⭐ CE-13040 — his move there may climb in
                    posts.HoleStage = 2;
                    if (posts.Count > 0) PickAll(ref posts, in crew);
                    // ⭐ CE-13206 — an end round that found nothing new still lets the OTHER end be asked (rounds 1, 3, … are the first end of a pair):
                    //   📐 the first end lay at the defended area's edge, the far end had free bays, and the rounds stopped before asking it
                    bool grew = posts.Count > before;
                    bool otherEnd = !grew && atEnd && posts.HoleRound % 2 == 1;
                    int next = (grew || otherEnd) && ++posts.HoleRound < HoleRounds ? FirstWithoutPost(ref posts, in crew) : -1;
                    if (next >= 0 && !crew.Member(next).IsNull)   // ⭐ CE-2604 — the same man may ask again: the round is aimed at the other end
                    {
                        posts.HoleAsker = (byte)(next + 1);
                        posts.HoleStage = 1;   // another round, from him
                        posts.StageSince = (SimInstant)crew.Now;
                        return false;
                    }
                }
            }
            if (posts.WindowStage < 2 && AnyWithoutPost(ref posts, in crew))
            {
                if (posts.WindowStage == 0)
                {
                    posts.WindowStage = 1; posts.StageSince = (SimInstant)crew.Now;
                    var tier = crew.MedianTier();   // ⭐ D-2b (DA-42) — once, by the squad's median man
                    // ⭐ D-2l (DA-77, R-2059) — Regular or better fights a window from beside its frame; a Veteran keeps the set-back post
                    //   where the room is deep enough (D-2b / D-2j) and stands at the frame elsewhere. ⛔ SUPERSEDED: Regular set back (D-2b).
                    posts.SetBack = tier >= ProficiencyTier.Veteran ? (byte)1 : (byte)0;
                    posts.SetBackOnly = tier >= ProficiencyTier.Veteran ? (byte)1 : (byte)0;   // ⭐ D-2j (DA-16) — "set-back posts everywhere"
                    posts.FrameWanted = tier >= ProficiencyTier.Regular ? (byte)1 : (byte)0;
                    // DA-78 — ONE survey of the position's buildings gives every window post its frame; ⭐ CE-2555 (DA-105) — and every squad
                    //   its HOUSE (the building it defends), so it is asked whatever the tier
                    WorldSurveyChildSensor.Ensure(crew.World, crew.Carrier, SquadDefendPlay.FrameSite,
                        WorldSurveyRequest.OfArea(new Vector2(position.X, position.Y), radius));
                }
                if (posts.WindowSettled == 0)
                {
                    bool back = posts.SetBack != 0;
                    // ⭐ CE-13015 (DA-107) — the window ask is made now, but its answer is read only once the fighting positions are in
                    bool holesFirst = posts.HoleStage == 1;
                    if (holesFirst && ask.Sensor.IsValid && crew.World.IsAlive(ask.Sensor.ChildId)) return false;
                    bool answered = hasEa
                        ? SquadManeuverRunner.AskTerrainAll(crew.World, crew.Carrier, ref ask.Sensor, ref ask.LastAnswerTick,
                            back ? FindDefensiveWindowSetBackPosts.BlueprintId : FindDefensiveWindowPosts.BlueprintId,
                            SquadDefendPlay.WindowSite, radius, from, ea, out var buffer)
                        : SquadManeuverRunner.AskTerrainAll(crew.World, crew.Carrier, ref ask.Sensor, ref ask.LastAnswerTick,
                            back ? FindWindowSetBackPostsAllRound.BlueprintId : FindWindowPostsAllRound.BlueprintId,
                            SquadDefendPlay.WindowSite, radius, from, position, out buffer);
                    if (holesFirst) return false;
                    posts.WindowFrom = posts.Count;   // ⭐ CE-13015 — after the fighting positions, which can land after the stage began
                    if (!Settle(ref posts, ref ask, in crew, answered, in buffer, window: true)) return false;
                    posts.WindowSettled = 1;
                }
                if (posts.HomeKnown == 0 && !Frames(ref posts, in crew, position, hasEa, ea)) return false;
                // ⭐⭐ CE-2555 (DA-104) — a HOUSE still short of windows asks again at the sector's two edges (an arc only): a window that sees ANY part
                //   of the sector is a post. Only once the survey says it is a house — ⛔ on open ground the two extra asks delayed the line's cover
                //   posts past its first minute (📐 pc-corridor-fight, of-platoon-attack), and an edge window there pulls a man off the line anyway.
                //   The edge windows are sill posts (the frame pass has run).
                Vector3 leftEdge = default, rightEdge = default;
                if (posts.WindowPass < 2 && posts.HomePlusOne > 0 && hasEa && crew.FacingEdges(out leftEdge, out rightEdge)
                    && (posts.EdgeAsking != 0 || posts.WindowPass == 1 || ShortOfWindows(ref posts, in crew)))   // once short, BOTH edges: every window on the sector
                {
                    if (posts.EdgeAsking == 0)
                    {
                        // the last ask's sensor at this site is destroyed with a frame's delay: asked now, the new ask would find it and read its answer
                        if (!EqsChildSensor.Find(crew.World, crew.Carrier, SquadDefendPlay.WindowSite).IsNull) return false;
                        posts.EdgeAsking = 1; posts.StageSince = (SimInstant)crew.Now;
                    }
                    bool back = posts.SetBack != 0;
                    bool answered = SquadManeuverRunner.AskTerrainAll(crew.World, crew.Carrier, ref ask.Sensor, ref ask.LastAnswerTick,
                        back ? FindDefensiveWindowSetBackPosts.BlueprintId : FindDefensiveWindowPosts.BlueprintId,
                        SquadDefendPlay.WindowSite, radius, from, posts.WindowPass == 0 ? leftEdge : rightEdge, out var edge);
                    if (!Settle(ref posts, ref ask, in crew, answered, in edge, window: true, dedupe: true, home: HomeSurvey(ref posts, in crew))) return false;
                    posts.EdgeAsking = 0;
                    posts.WindowPass++;
                    return false;
                }
                posts.WindowStage = 2;
                PickAll(ref posts, in crew);
            }
            if (posts.RoofStage < 2 && hasEa && AnyWithoutPost(ref posts, in crew))
            {
                // ⭐ D-2g (DA-5, DA-22, DA-47) — the roof, behind its parapet, for the men the windows did not take: points the cover ask
                //   never gives (📌 measured on OBJ: 22 roof points, none hidden from the sector)
                if (posts.RoofStage == 0) { posts.RoofStage = 1; posts.StageSince = (SimInstant)crew.Now; }
                bool answered = SquadManeuverRunner.AskTerrainAll(crew.World, crew.Carrier, ref ask.Sensor, ref ask.LastAnswerTick,
                    FindRoofPosts.BlueprintId, SquadDefendPlay.RoofSite, radius, from, ea, out var buffer);
                if (!Settle(ref posts, ref ask, in crew, answered, in buffer, window: false, roof: true, home: HomeSurvey(ref posts, in crew))) return false;
                posts.RoofStage = 2;
                PickAll(ref posts, in crew);
            }
            // ⭐⭐ CE-2592 (user, 2026-12-20: "The house that doesn't have any defendable points that can see the sector is not exactly
            //   defendable.") — a HOUSE defence whose house gave no post that fights the sector (no authored post, no window and no roof post —
            //   each of those had to SEE the sector) is not a house defence: no house filter on the cover ask, no spare room corners — the squad
            //   takes the cover round the position and disperses the rest in the open. 📐 tut-4-defend-area: the squad sat in a row of houses
            //   with no window north, posted in its rooms, and never saw the attack. ⛔ SUPERSEDES DA-105's "only when it yields no post at all"
            //   (a second, wider cover ask after a house-only one)
            if (posts.HomePlusOne > 0 && hasEa && posts.CoverStage == 0 && posts.Count == 0) posts.HomePlusOne = 0;
            if (posts.CoverStage < 2 && hasEa && AnyWithoutPost(ref posts, in crew))
            {
                if (posts.CoverStage == 0)
                {
                    if (posts.Wide != 0 && !EqsChildSensor.Find(crew.World, crew.Carrier, SquadDefendPlay.CoverSite).IsNull) return false;   // ⭐ CE-2555 — the first cover ask's sensor still going
                    posts.CoverStage = 1; posts.StageSince = (SimInstant)crew.Now;
                }
                // ⭐⭐ CE-2599 — the cover ask is centred on its SELF (the first man) like the hole ask above, so it gets the same treatment: the circle is
                //   widened by his distance from the DEFENDED POSITION and only the points inside the position's radius are kept. 📐 front-trench-exit
                //   (radius 12, the squad 20 m short of the trench): every round re-asked round the first man where he now stood, kept points
                //   outside the area, and the squad walked SOUTH, away from its trench, a few metres a round — (626, 78) at 0 s to (595, 35) at 35 s.
                Vector3 fromAt = crew.World.HasComponent<SimTransform>(from) ? (Vector3)crew.World.GetComponentRO<SimTransform>(from).Position : position;
                float reach = radius + new Vector2(fromAt.X - position.X, fromAt.Y - position.Y).Length();
                bool answered = SquadManeuverRunner.AskTerrainAll(crew.World, crew.Carrier, ref ask.Sensor, ref ask.LastAnswerTick,
                    posts.HomePlusOne > 0 ? FindCoverPosts.BlueprintId : FindCoverPostsOutdoors.BlueprintId,   // ⭐ CE-2592 — no house held: no room points
                    SquadDefendPlay.CoverSite, reach, from, ea, out var buffer);   // ⭐ CE-2342 (R-2066 A)
                if (!Settle(ref posts, ref ask, in crew, answered, in buffer, window: false, home: posts.Wide == 0 ? HomeSurvey(ref posts, in crew) : null,
                        within: position, withinRadius: radius)) return false;
                posts.CoverStage = 2;
                PickAll(ref posts, in crew);
                // ⭐ CE-2555 (DA-105) — the house offered NO post at all: the cover ask once more, over the whole radius (the wider ring)
                if (posts.Wide == 0 && posts.HomePlusOne > 0 && posts.Count == 0)
                {
                    posts.Wide = 1;
                    posts.CoverStage = 0;
                    return false;
                }
            }
            // ⭐ CE-2556 (DA-106) — a man still without a post in a HOUSE defence takes a spare spot inside it (a room corner), not a dispersal spot
            if (crew.DispersesUnposted && posts.HomePlusOne > 0 && posts.Wide == 0) Spares(ref posts, in crew, hasEa, ea);
            if (posts.CoverageStage < 2 && !hasEa && !Coverage(ref posts, in crew, position, radius)) return false;   // ⭐ CE-2373 (D-2m, DL-1) — all-round only
            if (posts.FanStage < 2 && !GunOnTheLongestView(ref posts, in crew, position, hasEa, ea)) return false;
            if (crew.DispersesUnposted) Disperse(ref posts, in crew, position, radius, hasEa, ea);   // ⭐ D-13 — a man the asks gave no post still never stands next to another
            ReleaseSurvey(crew.World, crew.Carrier, SquadDefendPlay.FrameSite);   // ⭐ CE-2555 — kept from the window stage for the house filter
            posts.Ready = 1;
            posts.RoundSince = (SimInstant)crew.Now;
            return true;
        }

        /// <summary>⭐ D-13 (CE-4666, user-approved 2026-11-19) — the least distance between a dispersal spot and any other man's post (m): doctrine's
        /// 5–10 m interval between men in the open.</summary>
        public const float DispersalMetres = 5f;

        /// <summary>⭐ <c>CE-8322</c> — the line's own spots are exactly <see cref="DispersalMetres"/> apart; measured they read 4.99 and only every
        /// other spot was usable. This much short of the interval still counts as the interval (m).</summary>
        public const float SpacingTolerance = 0.05f;

        /// <summary>
        /// ⭐⭐ D-13 (CE-4666, user-approved 2026-11-19; Defend &amp; Attack §8c D-2n) — every live man the asks left WITHOUT a post (too few window /
        /// roof / cover points in reach) gets a DISPERSAL spot: on the line across the facing through the position (a ring round it when all-round),
        /// inside the radius, at least <see cref="DispersalMetres"/> from every other man's post or spot — the nearest such spot to where he stands.
        /// 📌 Live (`pc-corridor-fight`): the reserve's wait found cover for two men; the other two held where they stood, 1.6 m apart, and read as a
        /// knot. ⛔ Was: no post ⇒ <c>Hold</c> where he stands. No candidate left (a tiny radius, a full table) ⇒ he keeps no post, as before.
        /// Allocation-free (stack spans).
        /// </summary>
        private static unsafe void Disperse<TCrew>(ref DefencePosts posts, in TCrew crew, Vector3 position, float radius, bool hasEa, Vector3 facing)
            where TCrew : struct, IDefenceCrew
        {
            int n = Math.Min(crew.Count, DefencePosts.Capacity);
            Span<Vector3> taken = stackalloc Vector3[DefencePosts.Capacity];
            int t = 0;
            bool any = false;
            for (int i = 0; i < n; i++)
            {
                if (!crew.Live(i)) continue;
                if (posts.PostOf[i] != DefencePosts.None && posts.PostOf[i] < posts.Count) taken[t++] = posts.Point(posts.PostOf[i]);
                else any = true;
            }
            if (!any) return;
            // the candidates: along the line across the facing (0, ±5, ±10 …), or two rings round the point when all-round
            Span<Vector3> cand = stackalloc Vector3[16];
            int c = 0;
            var f = new Vector2(facing.X - position.X, facing.Y - position.Y);
            if (hasEa && f.LengthSquared() > 1e-4f)
            {
                f = Vector2.Normalize(f);
                var across = new Vector2(-f.Y, f.X);
                for (int k = 0; c < cand.Length; k++)
                {
                    float off = (k + 1) / 2 * DispersalMetres * (k % 2 == 0 ? 1f : -1f);
                    if (MathF.Abs(off) > radius) break;
                    cand[c++] = position + new Vector3(across * off, 0f);
                }
            }
            else
            {
                cand[c++] = position;
                for (int ring = 1; ring <= 2 && ring * DispersalMetres <= radius; ring++)
                    for (int k = 0; k < 6 && c < cand.Length; k++)
                    {
                        float a = (k + ring * 0.5f) * MathF.PI / 3f;
                        cand[c++] = position + new Vector3(MathF.Cos(a), MathF.Sin(a), 0f) * (ring * DispersalMetres);
                    }
            }
            // ⭐⭐ CE-8322 — DEFILADE first: a spot the facing (the enemy's expected position) cannot see is taken before one it can — doctrine's
            //   "out of the enemy's view". 📐 live village-street-mg-flank: the line across the facing ran over the open street, and a man waited
            //   prone IN it for 75 s in the gun's field of fire. Judged from the facing's eye to a crouched man's middle; no world ⇒ every spot alike.
            Span<bool> hidden = stackalloc bool[16];
            var query = Fdp.Toolkit.World.WorldQuery.Of(crew.World);
            if (hasEa && query != null)
            {
                float zHint = position.Z;
                if (zHint == 0f) for (int i = 0; i < n; i++) if (crew.Live(i, out var anyAt)) { zHint = anyAt.Z; break; }
                var from = Grounded(query, facing, zHint) + new Vector3(0f, 0f, DefiladeEyeMetres);
                for (int k = 0; k < c; k++)
                    hidden[k] = query.SightBlocked(from, Grounded(query, cand[k], zHint) + new Vector3(0f, 0f, DefiladeBodyMetres));
            }
            for (int i = 0; i < n && posts.Count < DefencePosts.Capacity; i++)
            {
                if (posts.PostOf[i] != DefencePosts.None && posts.PostOf[i] < posts.Count) continue;
                if (!crew.Live(i, out var at)) continue;
                int best = -1; float bestD = float.MaxValue; bool bestHidden = false;
                for (int k = 0; k < c; k++)
                {
                    bool free = true;
                    for (int j = 0; j < t && free; j++)
                        if (new Vector2(cand[k].X - taken[j].X, cand[k].Y - taken[j].Y).Length() < DispersalMetres - SpacingTolerance) free = false;   // ⭐ CE-8322 — spots ON the 5 m line are 5 m apart (float: 4.99)
                    if (!free) continue;
                    float d = new Vector2(cand[k].X - at.X, cand[k].Y - at.Y).Length();
                    if ((hidden[k] && !bestHidden) || (hidden[k] == bestHidden && d < bestD)) { bestD = d; best = k; bestHidden = hidden[k]; }
                }
                if (best < 0) continue;
                var spot = new Vector3(cand[best].X, cand[best].Y, at.Z);
                posts.Add(spot);
                posts.Open[posts.Count - 1] = 1;   // ⭐ D-13 (the prone half) — no cover there: he holds it prone
                posts.PostOf[i] = (byte)(posts.Count - 1);
                taken[t++] = spot;
            }
        }

        /// <summary>⭐ <c>CE-8322</c> — the defilade test's heights: the enemy's eye over his ground, a crouched man's middle over the spot's (m).</summary>
        public const float DefiladeEyeMetres = 1.6f, DefiladeBodyMetres = 0.9f;

        /// <summary>⭐ <c>CE-8322</c> — a 2-D point (Z 0 from a squad report, or CE-3713's order sentinel <see cref="Fdp.Core.WorldPoint.HeightNotGiven"/>) on the ground near <paramref name="zHint"/>; a point with a height as given.</summary>
        private static Vector3 Grounded(Fdp.Toolkit.World.IWorldQuery query, Vector3 p, float zHint)
            => p.Z != 0f && Fdp.Core.WorldPoint.IsHeightGiven(p.Z) ? p : query.TryStandAt(p.X, p.Y, zHint, out float z) ? p with { Z = z } : p with { Z = zHint };

        /// <summary>The asks' child sensors of <paramref name="carrier"/> go (a plan abandoned mid-stage).</summary>
        public static void Abandon(EntityRepository world, Entity carrier, ref DefenceAsk ask)
        {
            SquadManeuverRunner.DropSensor(ref ask.Sensor, world);
            var hole = EqsChildSensor.Find(world, carrier, SquadDefendPlay.HoleSite);   // ⭐ CE-13015 — the fighting-position ask runs beside the others
            if (!hole.IsNull) { var h = new EqsSensorHandle(hole); SquadManeuverRunner.DropSensor(ref h, world); }
            ReleaseSurvey(world, carrier, SquadDefendPlay.FrameSite);
            ReleaseSurvey(world, carrier, SquadDefendPlay.FanSite);
            ReleaseSurvey(world, carrier, SquadDefendPlay.CoverageSite);
        }

        private static void ReleaseSurvey(EntityRepository world, Entity carrier, int site)
        {
            var child = EqsChildSensor.Find(world, carrier, site);
            if (!child.IsNull) WorldSurveyChildSensor.Release(world, child);
        }

        /// <summary>
        /// ⭐ D-2h (DA-19, DA-25, DA-48) — the squad's automatic weapon (AR / MG) on the post with the longest view down the sector: one
        /// visibility fan from every held non-roof post toward the EA point; a post's view is the mean free distance of its rays; the gun
        /// swaps posts with the holder of a view longer by <see cref="SquadDefendPlay.LongerViewMetres"/> (never with another gun). True once
        /// the stage is over — answered, nothing to compare, or timed out (posts as picked). ⛔ Roof posts are not origins: a horizontal ray over
        /// a parapet measures the sky, not grazing fire. 📄 DESIGN_Defend_And_Attack_Position.md §8c D-2h.
        /// </summary>
        private static unsafe bool GunOnTheLongestView<TCrew>(ref DefencePosts posts, in TCrew crew, Vector3 position, bool hasEa, Vector3 ea)
            where TCrew : struct, IDefenceCrew
        {
            int gun = -1, n = 0;
            Span<int> held = stackalloc int[WorldSurveyRequest.MaxOrigins];
            for (int i = 0; i < crew.Count && i < DefencePosts.Capacity; i++)
            {
                byte post = posts.PostOf[i];
                if (!crew.Live(i) || post == DefencePosts.None || posts.Roof[post] != 0) continue;
                if (gun < 0 && crew.Support(i)) gun = i;
                if (n < held.Length) held[n++] = post;
            }
            int gunOrigin = gun < 0 ? -1 : held[..n].IndexOf(posts.PostOf[gun]);
            if (!hasEa || gunOrigin < 0 || n < 2) { posts.FanStage = 2; return true; }
            if (posts.FanStage == 0)
            {
                var origins = new List<SurveyOrigin>(n);
                for (int k = 0; k < n; k++)
                {
                    var at = posts.Point(held[k]);
                    origins.Add(new SurveyOrigin { X = at.X, Y = at.Y, Z = at.Z, Bearing = MathF.Atan2(ea.Y - at.Y, ea.X - at.X), HalfArc = MathF.PI / 4f });
                }
                float range = Math.Clamp(Flat(ea - position) * 1.5f, 50f, 300f);
                WorldSurveyChildSensor.Ensure(crew.World, crew.Carrier, SquadDefendPlay.FanSite, WorldSurveyRequest.Fan(origins, SquadDefendPlay.FanRays, range));
                posts.FanStage = 1; posts.StageSince = (SimInstant)crew.Now;
                return false;
            }
            var child = EqsChildSensor.Find(crew.World, crew.Carrier, SquadDefendPlay.FanSite);
            var read = WorldSurveyChildSensor.Read(crew.World, child, crew.Now);
            if (!read.Ready || read.Stale || read.Payload == null)
            {
                if (crew.Now - posts.StageSince < SquadDefendPlay.AskTimeoutSeconds) return false;
                WorldSurveyChildSensor.Release(crew.World, child);
                posts.FanStage = 2;
                return true;
            }
            Span<float> view = stackalloc float[WorldSurveyRequest.MaxOrigins];
            Span<int> rays = stackalloc int[WorldSurveyRequest.MaxOrigins];
            foreach (var ray in read.Payload.Rays)
                if (ray.Origin >= 0 && ray.Origin < n) { view[ray.Origin] += ray.Free; rays[ray.Origin]++; }
            for (int k = 0; k < n; k++) view[k] = rays[k] == 0 ? 0f : view[k] / rays[k];   // the mean free distance of its rays
            int best = gunOrigin;
            for (int k = 0; k < n; k++) if (view[k] > view[best]) best = k;
            if (best != gunOrigin && view[best] > view[gunOrigin] + SquadDefendPlay.LongerViewMetres)
                for (int i = 0; i < crew.Count && i < DefencePosts.Capacity; i++)
                {
                    if (i == gun || !crew.Live(i) || posts.PostOf[i] != held[best]) continue;
                    if (crew.Support(i)) break;   // never displace another gun
                    (posts.PostOf[gun], posts.PostOf[i]) = (posts.PostOf[i], posts.PostOf[gun]);
                    break;
                }
            WorldSurveyChildSensor.Release(crew.World, child);
            posts.FanStage = 2;
            return true;
        }

        /// <summary>True once the ask is over: its points kept (append), or it timed out (the sensor goes).</summary>
        private static bool Settle<TCrew>(ref DefencePosts posts, ref DefenceAsk ask, in TCrew crew, bool answered, in EqsCognitiveBuffer buffer, bool window, bool roof = false,
                                          bool dedupe = false, WorldSurveyPayload? home = null, Vector3 within = default, float withinRadius = 0f, float spacing = 0f)
            where TCrew : struct, IDefenceCrew
        {
            if (!answered)
            {
                if (crew.Now - posts.StageSince < SquadDefendPlay.AskTimeoutSeconds) return false;
                SquadManeuverRunner.DropSensor(ref ask.Sensor, crew.World);
                return true;
            }
            var points = buffer.GetSpanRO();
            for (int k = 0; k < buffer.Count && k < points.Length; k++)
            {
                // ⭐ D-2j (DA-16, DA-50) — a Veteran squad keeps only the windows its set-back pass really moved back from the sill;
                //   ⭐ D-2l (DA-77) — the others wait for the frame pass, which keeps those that have a frame (Frames)
                bool shallow = window && posts.SetBackOnly != 0 && (points[k].FlagsMeaningful & CoverPointsGenerator.FlagSetBack) != 0
                    && (points[k].Flags & CoverPointsGenerator.FlagSetBack) == 0;
                if (shallow && posts.FrameWanted == 0) continue;
                var p = new Vector3(points[k].PositionX, points[k].PositionY, points[k].PositionZ);
                if (dedupe && Known(ref posts, p)) continue;   // ⭐ CE-2555 (DA-104) — a window an earlier pass already gave
                // ⭐⭐ CE-13206 — a trench's bays are closer than the post spacing (📐 front-trench-occupy: 2.25 m), so a bay within it of a stored one can
                //   never take a man (the picker keeps them SpacingMetres apart): stored, it only fills the list (DefencePosts.Capacity 16). 📐 the first
                //   round's 16 bays filled it, 8 men got one, and the end round's 7 new bays had no room — the 9th man held in the open 25 m behind
                if (spacing > 0f && NearAPost(ref posts, p, spacing)) continue;
                if (withinRadius > 0f && new Vector2(p.X - within.X, p.Y - within.Y).Length() > withinRadius) continue;   // ⭐ CE-13015 — inside the defended area only
                if (home != null && !HouseSurvey.Holds(home, posts.HomePlusOne - 1, p)) continue;   // ⭐ CE-2555 (DA-105) — inside the house only
                int added = posts.Count;
                posts.Add(p, window, roof);
                if (shallow && posts.Count > added) unsafe { posts.Shallow[added] = 1; }
            }
            return true;
        }

        /// <summary>
        /// ⭐ D-2l (DA-78, DA-84; 📄 DESIGN_Defend_And_Attack_Position.md §8c D-2l) — the frame pass over the window ask's points: each one
        /// that is fought from the frame (every one at Regular; a Veteran's shallow ones) and has a window within
        /// <see cref="WindowFrame.MatchMetres"/> in the survey becomes a FRAME post at the frame point away from the engagement area
        /// (<see cref="WindowFrame.Facing"/>); a Veteran's shallow window with no frame is no post (D-2j); the rest stay as they were.
        /// True once the survey answered or timed out (<see cref="SquadDefendPlay.AskTimeoutSeconds"/> from the window stage) — then the survey goes.
        /// </summary>
        private static unsafe bool Frames<TCrew>(ref DefencePosts posts, in TCrew crew, Vector3 position, bool hasEa, Vector3 ea)
            where TCrew : struct, IDefenceCrew
        {
            var child = EqsChildSensor.Find(crew.World, crew.Carrier, SquadDefendPlay.FrameSite);
            var read = WorldSurveyChildSensor.Read(crew.World, child, crew.Now);
            bool ready = read.Ready && !read.Stale && read.Payload != null;
            if (!ready && crew.Now - posts.StageSince < SquadDefendPlay.AskTimeoutSeconds) return false;
            var answer = ready ? read.Payload : null;
            // ⭐ CE-2555 (DA-105) — the house the position stands in (none: no survey, or the open) — its windows only
            posts.HomeKnown = 1;
            int home = crew.HoldsBuilding ? HouseSurvey.HomeOf(answer, position) : -1;
            posts.HomePlusOne = home + 1;
            int keep = posts.WindowFrom;
            for (int k = posts.WindowFrom; k < posts.Count; k++)
            {
                bool shallow = posts.Shallow[k] != 0;
                var at = posts.Point(k);
                if (home >= 0 && !HouseSurvey.Holds(answer!, home, at)) continue;   // another building's window
                if (posts.FrameWanted == 0)
                {
                    // a squad below Regular keeps its sill posts as asked (no frame pass)
                    posts.X[keep] = at.X; posts.Y[keep] = at.Y; posts.Z[keep] = at.Z;
                    posts.Window[keep] = 1; posts.Shallow[keep] = posts.Shallow[k];
                    posts.Authored[keep] = posts.Roof[keep] = posts.Open[keep] = posts.Frame[keep] = 0;
                    posts.WatchX[keep] = posts.WatchY[keep] = posts.WatchZ[keep] = 0f;
                    keep++;
                    continue;
                }
                Vector3 a = default, b = default, opening = default;
                bool framed = (posts.SetBack == 0 || shallow) && WindowFrame.FromSurvey(answer, at, out a, out b, out opening);
                if (shallow && !framed) continue;   // DA-84 / D-2j — a Veteran's shallow window without a frame is no post
                if (framed)
                {
                    var target = hasEa ? ea : opening + (opening - position);   // all-round: straight out
                    at = WindowFrame.Facing(a, b, opening, target);
                    posts.FrameAX[keep] = a.X; posts.FrameAY[keep] = a.Y;
                    posts.FrameBX[keep] = b.X; posts.FrameBY[keep] = b.Y;
                    posts.OpeningX[keep] = opening.X; posts.OpeningY[keep] = opening.Y;
                }
                posts.X[keep] = at.X; posts.Y[keep] = at.Y; posts.Z[keep] = at.Z;
                posts.Window[keep] = 1;
                posts.Authored[keep] = posts.Roof[keep] = posts.Shallow[keep] = posts.Open[keep] = 0;
                posts.WatchX[keep] = posts.WatchY[keep] = posts.WatchZ[keep] = 0f;
                posts.Frame[keep] = framed ? (byte)1 : (byte)0;
                keep++;
            }
            posts.Count = (byte)keep;
            return true;   // ⭐ CE-2555 — the survey stays for the roof / cover house filter and the spares; Step releases it when Ready
        }

        /// <summary>⭐ <c>CE-2555</c> (DA-105) — the survey's answer while the plan holds a house, else null (no filter).</summary>
        private static WorldSurveyPayload? HomeSurvey<TCrew>(ref DefencePosts posts, in TCrew crew)
            where TCrew : struct, IDefenceCrew
        {
            if (posts.HomePlusOne <= 0) return null;
            var read = WorldSurveyChildSensor.Read(crew.World, EqsChildSensor.Find(crew.World, crew.Carrier, SquadDefendPlay.FrameSite), crew.Now);
            return read.Ready && read.Payload != null ? read.Payload : null;
        }

        /// <summary>⭐ <c>CE-2555</c> (DA-104) — a point an earlier pass of the window ask already gave (within 0.5 m).</summary>
        private static bool NearAPost(ref DefencePosts posts, Vector3 p, float metres)
        {
            float m2 = metres * metres - 1e-3f;
            for (int k = 0; k < posts.Count; k++) if (Vector3.DistanceSquared(posts.Point(k), p) < m2) return true;
            return false;
        }

        private static bool Known(ref DefencePosts posts, Vector3 p)
        {
            for (int k = 0; k < posts.Count; k++) if (Vector3.DistanceSquared(posts.Point(k), p) < 0.25f) return true;
            return false;
        }

        /// <summary>⭐ <c>CE-2555</c> (DA-104) — the window ask has found fewer windows than the live men still without an authored post.</summary>
        private static unsafe bool ShortOfWindows<TCrew>(ref DefencePosts posts, in TCrew crew)
            where TCrew : struct, IDefenceCrew
        {
            int windows = posts.Count - posts.WindowFrom, men = 0;
            int n = Math.Min(crew.Count, DefencePosts.Capacity);
            for (int i = 0; i < n; i++)
                if (crew.Live(i) && (posts.PostOf[i] == DefencePosts.None || posts.PostOf[i] >= posts.Count)) men++;
            return windows < men;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2556</c> (DA-106, R-2166) — every live man a HOUSE defence's asks left without a post gets a SPARE spot inside the house: a corner
        /// of one of its rooms (0.4 m inside, beside two walls — the survey's room corners), one out of the EA point's view first, at least
        /// <see cref="DefencePostPicker.SpacingMetres"/> (3-D) from every other post, the nearest such to where he stands. A cover post (not open): he
        /// holds it crouched and is next to take a window. 📌 Live (pc-defend-house): the man left over stood upright mid-room for 180 s.
        /// Allocation-free but for the survey's lists (read once, planning only).
        /// </summary>
        private static unsafe void Spares<TCrew>(ref DefencePosts posts, in TCrew crew, bool hasEa, Vector3 facing)
            where TCrew : struct, IDefenceCrew
        {
            var answer = HomeSurvey(ref posts, in crew);
            if (answer == null) return;
            int home = posts.HomePlusOne - 1;
            Span<Vector3> cand = stackalloc Vector3[32];
            int c = 0;
            for (int r = 0; r < answer.Rooms.Count && c < cand.Length; r++)
            {
                var room = answer.Rooms[r];
                if (room.Building != home || !room.Indoors || room.Corners.Length < 8) continue;
                for (int k = 0; k < 4 && c < cand.Length; k++) cand[c++] = new Vector3(room.Corners[2 * k], room.Corners[2 * k + 1], room.FloorZ);
            }
            if (c == 0) return;
            Span<bool> hidden = stackalloc bool[32];
            var query = Fdp.Toolkit.World.WorldQuery.Of(crew.World);
            if (hasEa && query != null)
            {
                var eye = Grounded(query, facing, cand[0].Z) + new Vector3(0f, 0f, DefiladeEyeMetres);
                for (int k = 0; k < c; k++) hidden[k] = query.SightBlocked(eye, cand[k] + new Vector3(0f, 0f, DefiladeBodyMetres));
            }
            int n = Math.Min(crew.Count, DefencePosts.Capacity);
            for (int i = 0; i < n && posts.Count < DefencePosts.Capacity; i++)
            {
                if (posts.PostOf[i] != DefencePosts.None && posts.PostOf[i] < posts.Count) continue;
                if (!crew.Live(i, out var at)) continue;
                int best = -1; float bestD = float.MaxValue; bool bestHidden = false;
                for (int k = 0; k < c; k++)
                {
                    bool free = true;
                    for (int j = 0; j < n && free; j++)
                        if (posts.PostOf[j] != DefencePosts.None && posts.PostOf[j] < posts.Count
                            && Vector3.Distance(posts.Point(posts.PostOf[j]), cand[k]) < DefencePostPicker.SpacingMetres) free = false;
                    if (!free) continue;
                    float d = Vector3.Distance(cand[k], at);
                    if ((hidden[k] && !bestHidden) || (hidden[k] == bestHidden && d < bestD)) { bestD = d; best = k; bestHidden = hidden[k]; }
                }
                if (best < 0) continue;
                posts.Add(cand[best]);
                posts.PostOf[i] = (byte)(posts.Count - 1);
            }
        }

        private static unsafe void PickAll<TCrew>(ref DefencePosts posts, in TCrew crew)
            where TCrew : struct, IDefenceCrew
        {
            int n = Math.Min(crew.Count, DefencePosts.Capacity);
            int count = posts.Count;
            // ⭐ CE-2373 (D-2m) — once the coverage pass ranked them, the picker gets the candidates in THAT order (the views' greedy union),
            //   the unranked rest after them in the ask's order; slot j of the picker is candidate order[j]
            Span<int> order = stackalloc int[DefencePosts.Capacity];
            Span<int> slotOf = stackalloc int[DefencePosts.Capacity];
            int ranked = Math.Min(posts.RankCount, count), next = 0;
            for (int r = 0; r < ranked; r++) order[next++] = posts.Rank[r];
            for (int k = 0; k < count; k++)
            {
                bool inRank = false;
                for (int r = 0; r < ranked; r++) inRank |= posts.Rank[r] == k;
                if (!inRank) order[next++] = k;
            }
            for (int j = 0; j < count; j++) slotOf[order[j]] = j;
            Span<Vector3> candidates = stackalloc Vector3[DefencePosts.Capacity];
            for (int j = 0; j < count; j++) candidates[j] = posts.Point(order[j]);
            Span<Vector3> men = stackalloc Vector3[DefencePosts.Capacity];
            Span<bool> live = stackalloc bool[DefencePosts.Capacity];
            Span<int> postOf = stackalloc int[DefencePosts.Capacity];
            for (int i = 0; i < n; i++)
            {
                live[i] = crew.Live(i, out var at);
                men[i] = at;
                postOf[i] = posts.PostOf[i] == DefencePosts.None || posts.PostOf[i] >= count ? -1 : slotOf[posts.PostOf[i]];
            }
            Span<bool> cover = stackalloc bool[DefencePosts.Capacity];
            CoverPosts(ref posts, cover);
            Span<bool> spread = stackalloc bool[DefencePosts.Capacity];
            for (int j = 0; j < count; j++) spread[j] = cover[order[j]];
            // ⭐ CE-2345 (R-2066 B) — cover posts 8 m apart; the men still without one then take them 5 m apart, never closer
            DefencePostPicker.Pick(candidates[..count], men[..n], live[..n], postOf[..n], spread[..count], DefencePostPicker.CoverSpacingMetres);
            DefencePostPicker.Pick(candidates[..count], men[..n], live[..n], postOf[..n], spread[..count], DefencePostPicker.CoverSpacingShortMetres);
            // ⭐ CE-13358 — fighting positions in a trench: never send a man past a squad-mate (one man wide)
            Span<bool> hole = stackalloc bool[DefencePosts.Capacity];
            for (int j = 0; j < count; j++) hole[j] = posts.Hole[order[j]] != 0;
            DefencePostPicker.Untangle(candidates[..count], men[..n], live[..n], postOf[..n], hole[..count]);
            for (int i = 0; i < n; i++) posts.PostOf[i] = postOf[i] < 0 ? DefencePosts.None : (byte)order[postOf[i]];
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2373</c> (AQ104 L, D-2m) — the all-round defence's posts for COVERAGE: one visibility fan from up to
        /// <see cref="WorldSurveyRequest.MaxOrigins"/> candidates, each scored by the probes of the area it sees (<see cref="CoveragePosts"/>);
        /// the candidates are ranked by the greedy union of their views, the posts given again in that order, and the first few that each add
        /// enough are a lone man's round (DL-4). True once over — answered, nothing to rank, or timed out (DL-5: the ask's own order).
        /// </summary>
        private static unsafe bool Coverage<TCrew>(ref DefencePosts posts, in TCrew crew, Vector3 position, float radius)
            where TCrew : struct, IDefenceCrew
        {
            int m = Math.Min((int)posts.Count, WorldSurveyRequest.MaxOrigins);
            if (m < 2) { posts.CoverageStage = 2; return true; }
            if (posts.CoverageStage == 0)
            {
                var origins = new List<SurveyOrigin>(m);
                float farthest = 0f;
                for (int k = 0; k < m; k++)
                {
                    var at = CoverageEye(ref posts, k);   // ⭐ CE-8312 — where he WATCHES from (a frame post's opening), not where he hides
                    farthest = MathF.Max(farthest, Flat(at - position));
                    origins.Add(new SurveyOrigin { X = at.X, Y = at.Y, Z = at.Z, Bearing = 0f, HalfArc = CoveragePosts.HalfArc });
                }
                WorldSurveyChildSensor.Ensure(crew.World, crew.Carrier, SquadDefendPlay.CoverageSite,
                    WorldSurveyRequest.Fan(origins, CoveragePosts.Rays, CoveragePosts.Range(position, radius, farthest)));
                posts.CoverageStage = 1; posts.StageSince = (SimInstant)crew.Now;
                return false;
            }
            var child = EqsChildSensor.Find(crew.World, crew.Carrier, SquadDefendPlay.CoverageSite);
            var read = WorldSurveyChildSensor.Read(crew.World, child, crew.Now);
            if (!read.Ready || read.Stale || read.Payload == null)
            {
                if (crew.Now - posts.StageSince < SquadDefendPlay.AskTimeoutSeconds) return false;
                WorldSurveyChildSensor.Release(crew.World, child);
                posts.CoverageStage = 2;
                return true;
            }
            Span<Vector3> candidates = stackalloc Vector3[WorldSurveyRequest.MaxOrigins];
            for (int k = 0; k < m; k++) candidates[k] = CoverageEye(ref posts, k);   // ⭐ CE-8312 — the same eye as the fan's origins
            Span<Vector3> probes = stackalloc Vector3[CoveragePosts.ProbeCount];
            CoveragePosts.Probes(position, radius, probes);
            Span<uint> sees = stackalloc uint[WorldSurveyRequest.MaxOrigins];
            CoveragePosts.Seen(candidates[..m], read.Payload.Rays, probes, sees[..m]);
            Span<int> order = stackalloc int[WorldSurveyRequest.MaxOrigins];
            int round = CoveragePosts.Greedy(sees[..m], order[..m]);
            for (int k = 0; k < m; k++) { posts.Rank[k] = (byte)order[k]; posts.Sees[k] = sees[k]; }
            posts.RankCount = (byte)m;
            posts.RoundCount = (byte)round;
            for (int i = 0; i < DefencePosts.Capacity; i++) posts.PostOf[i] = DefencePosts.None;   // given again, in coverage order
            PickAll(ref posts, in crew);
            WorldSurveyChildSensor.Release(crew.World, child);
            posts.CoverageStage = 2;
            return true;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-8312</c> — where a post WATCHES from, for coverage: a FRAME post's opening (he leans out of it to watch and to fire, D-2l DA-80) at
        /// the post's height; any other post its own point. 📐 live <c>ia-area-defend</c>: the frame pass runs BEFORE coverage, so every Regular's
        /// window post was a frame point 0.5 m inside the wall beside its opening — the coverage fan looked from there through the WALL, every window
        /// saw almost nothing, and the lone guard's round was two posts on the south wall: Blue East walked in from the east unseen. ⛔ Was: the post point.
        /// </summary>
        internal static unsafe Vector3 CoverageEye(ref DefencePosts posts, int k)
            => posts.Frame[k] != 0 ? new Vector3(posts.OpeningX[k], posts.OpeningY[k], posts.Z[k]) : posts.Point(k);

        /// <summary>⭐ <c>CE-2345</c> — which posts are COVER posts (not a window, the roof, or authored): those are spread wider.</summary>
        internal static unsafe void CoverPosts(ref DefencePosts posts, Span<bool> spread)
        {
            for (int k = 0; k < posts.Count; k++)
                // ⭐ CE-13015 — a trench's bay (a dug fighting position, Hole) is no open cover post either: its traverses part the bays, which the
                //   earthwork places every 2.5 m as the defender's places (Trench_Fighting FP-1) — 📐 front-trench-occupy: spread 8 m / 5 m apart, 16
                //   bays in the answer gave 4 men a bay and left five in the open
                spread[k] = posts.Window[k] == 0 && posts.Roof[k] == 0 && posts.Authored[k] == 0 && posts.Hole[k] == 0;
        }

        /// <summary>⭐ <c>CE-13015</c> — the hole ask's rounds at most (the first from the origin, the rest from a man still without a post).</summary>
        public const int HoleRounds = 5;   // ⭐ CE-2604 — the first round, then the two ends twice

        /// <summary>⭐ <c>CE-13015</c> — the first live man without a post, or -1.</summary>
        /// <summary>⭐ <c>CE-2604</c> — an END of the bays given out so far: round 1, 3, … the held bay farthest from their middle; round 2, 4, … the held bay farthest
        /// from that one (the other end). False when no man holds a bay. No allocation.</summary>
        private static unsafe bool EndOfBays<TCrew>(ref DefencePosts posts, in TCrew crew, int round, out Vector3 end)
            where TCrew : struct, IDefenceCrew
        {
            end = default;
            Vector3 sum = default; int n = 0;
            for (int i = 0; i < crew.Count && i < DefencePosts.Capacity; i++)
            {
                int k = posts.PostOf[i];
                if (!crew.Live(i) || k == DefencePosts.None || posts.Hole[k] == 0) continue;
                sum += posts.Point(k); n++;
            }
            if (n == 0) return false;
            var a = FarthestHeldBay(ref posts, in crew, sum / n);
            end = round % 2 == 1 ? a : FarthestHeldBay(ref posts, in crew, a);
            return true;
        }

        private static unsafe Vector3 FarthestHeldBay<TCrew>(ref DefencePosts posts, in TCrew crew, Vector3 from)
            where TCrew : struct, IDefenceCrew
        {
            Vector3 best = from; float far = -1f;
            for (int i = 0; i < crew.Count && i < DefencePosts.Capacity; i++)
            {
                int k = posts.PostOf[i];
                if (!crew.Live(i) || k == DefencePosts.None || posts.Hole[k] == 0) continue;
                float d = Vector3.DistanceSquared(posts.Point(k), from);
                if (d > far) { far = d; best = posts.Point(k); }
            }
            return best;
        }

        private static unsafe int FirstWithoutPost<TCrew>(ref DefencePosts posts, in TCrew crew)
            where TCrew : struct, IDefenceCrew
        {
            for (int i = 0; i < crew.Count && i < DefencePosts.Capacity; i++)
                if (crew.Live(i) && posts.PostOf[i] == DefencePosts.None) return i;
            return -1;
        }

        private static unsafe bool AnyWithoutPost<TCrew>(ref DefencePosts posts, in TCrew crew)
            where TCrew : struct, IDefenceCrew
        {
            for (int i = 0; i < crew.Count && i < DefencePosts.Capacity; i++)
                if (crew.Live(i) && posts.PostOf[i] == DefencePosts.None) return true;
            return false;
        }

        private static float Flat(Vector3 d) { d.Z = 0f; return d.Length(); }
    }
}
