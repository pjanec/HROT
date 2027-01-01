using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text.Json;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Executors;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>⭐ <c>CE-2615</c> — the order of a fire engine's <c>Firefight</c> (resolved from <see cref="FirefightParamsJsonDto"/>).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct FirefightParams
    {
        public Vector3 Target;
        public float StandOffMetres, SearchMetres, Seconds;
    }

    /// <summary>⭐ <c>CE-2615</c> — what the engine keeps: the stage (0 plan · 1 drive · 2 crew out · 3 fight · 4 crew back in), when it began, when the stage began, where it stops, its
    /// crew (the riders it set out with — at most <see cref="FirefightBehavior.MaxCrew"/>), and the roof monitor's own fire-at-point node state.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct FirefightState
    {
        public byte Started, Stage, CrewCount;
        /// <summary>⭐ CE-13436 — 1 while it is still on the way through the traffic (beacon and siren).</summary>
        public byte Responding;
        public SimInstant StartedAt, Since;
        public Vector3 Stand;
        public Entity Crew0, Crew1, Crew2, Crew3;
        public FireAtPointNodeParams Monitor;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-2615</c> (📄 docs/designs/weapons/DESIGN_Water_Jets_And_Firefighting.md §6.6) — <c>Firefight</c> on a FIRE ENGINE: it drives to a point
    /// <see cref="FirefightParams.StandOffMetres"/> clear of the edge of every fire of the house (<see cref="ClearOfFires"/>, on the line from where it starts), stops, puts its RIDERS out (the library <c>Disembark</c>) and gives
    /// each man the library <c>Extinguish</c> on the house (he finds his own stand — R-2037); meanwhile its roof monitor plays on the burning spot nearest it
    /// (<see cref="FireAtPointNodes.FireAtPoint"/>). Success when no fire is left near the house, or after its time. ⭐ The crew are the riders it set out with — read
    /// from its OWN <see cref="PassengerBuffer"/>; ⛔ it never reads another entity's components. Orders go out through the command helper
    /// (<see cref="CommandOrders.Assign"/>), each once (<see cref="CommandOrders.Gave"/>).
    /// </summary>
    public static class FirefightBehavior
    {
        public const int MaxCrew = 4;
        public const float DefaultStandOffMetres = 25f, DefaultSearchMetres = 25f, DefaultSeconds = 900f, DriveSpeed = 8f, ArriveMetres = 3f;
        /// <summary>⭐ <c>CE-13436</c> — farther than this from where it stops, it drives through the traffic with right of way (beacon and siren) at this speed; the last metres are its own careful drive.</summary>
        public const float RespondBeyondM = 80f, RespondSpeed = 14f;
        /// <summary>⭐ <c>CE-13436</c> — how long the crew may take getting back in (s).</summary>
        public const float BoardSeconds = 60f;
        /// <summary>How long the crew may take getting out (s) before the engine gives the orders to whoever is out.</summary>
        public const float DismountSeconds = 15f;

        [StructLayout(LayoutKind.Sequential)]
        public struct Blackboard
        {
            public FirefightParams Order;
            public FirefightState State;
        }

        [BehaviorResolver(BehaviorNames.Firefight)]
        public static void Resolve(in FirefightParamsJsonDto authored, ref Blackboard block, EntityRepository world, Entity self)
        {
            block.Order = new FirefightParams
            {
                Target = authored.Target,
                StandOffMetres = authored.StandOffMetres > 0f ? authored.StandOffMetres : DefaultStandOffMetres,
                SearchMetres = authored.SearchMetres > 0f ? authored.SearchMetres : DefaultSearchMetres,
                Seconds = authored.Seconds > 0f ? authored.Seconds : DefaultSeconds,
            };
            block.State = default;
        }

        [Behavior(BehaviorNames.Firefight, Classes = new[] { "WheeledUtility" }, Params = typeof(FirefightParamsJsonDto),
            Description = "A fire engine drives up to a burning house, puts its crew out to fight the fire room by room, and plays its roof monitor on the fire.")]
        [BTreeDefinition(BehaviorNames.Firefight, Curated = true, Group = "Library/Weapons and vehicles", ParamsType = typeof(Blackboard))]
        public static BTreeBuilder<Blackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<Blackboard, BTreeContext>()
                .StatefulAction(bb => bb.Order, bb => bb.State, Run);

        /// <summary>One tick.</summary>
        [SharedAiAction]
        public static NodeStatus Run(ref FirefightParams p, ref FirefightState s, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<SimTransform>(self)) return NodeStatus.Failure;
            double now = world.SimulationTime;
            var at = world.GetComponentRO<SimTransform>(self).Position;
            if (s.Started == 0) { s.Started = 1; s.StartedAt = (SimInstant)now; s.Since = (SimInstant)now; }
            if (now - (double)s.StartedAt >= p.Seconds) { EmergencyRunBehavior.SetBeacon(world, self, false); ExtinguishBehavior.ReleaseFire(world, self, ref s.Monitor); return NodeStatus.Success; }
            if (s.Stage != 0 && s.Responding == 0) EmergencyRunBehavior.SetBeacon(world, self, true);   // ⭐ CE-13436 — at work it keeps its beacon (the one helper every emergency vehicle uses)
            switch (s.Stage)
            {
                case 0:   // where to stop, and who rides
                {
                    s.Stand = StandOff(at, p.Target, ClearOfFires(world, now, at, p.Target, p.SearchMetres, p.StandOffMetres));
                    TakeCrew(world, self, ref s);
                    s.Stage = 1; s.Since = (SimInstant)now;
                    if (Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(s.Stand.X, s.Stand.Y)) <= ArriveMetres) { s.Stage = 2; return NodeStatus.Running; }
                    if (!world.HasComponent<LocomotionChannel>(self)) return NodeStatus.Failure;
                    // ⭐ CE-13436 — a fire engine on call has right of way in the traffic, beacon and siren on (LightRuleSystem). ⛔ Before, it drove across the city at 8 m/s, dark and silent (lc-showcase-square)
                    if (Flat(at, s.Stand) > RespondBeyondM && EmergencyRunBehavior.TrafficRuns(world)
                        && LocomotionMoveTo.Issue(world, self, s.Stand, RespondSpeed, ArriveMetres, onSurface: true, roadUse: Fdp.Toolkit.Navigation.RoadUse.InTrafficPriority)) { s.Responding = 1; return NodeStatus.Running; }
                    return LocomotionMoveTo.Issue(world, self, s.Stand, DriveSpeed, ArriveMetres, onSurface: true) ? NodeStatus.Running : NodeStatus.Failure;
                }
                case 1:   // drive there
                {
                    // ⭐ CE-18115 ② — it is close enough the moment it stands p.StandOffMetres off the edge of a fire, wherever its road brought it: stop there. ⛔ Was: it drove on to its point
                    //   past the fire, and round again (ir-incident-fire: along the burning wall, damaged).
                    if (TooNearAFire(world, now, at, p.Target, p.SearchMetres, p.StandOffMetres)) { LocomotionMoveTo.Stop(world, self); s.Stage = 2; s.Since = (SimInstant)now; return NodeStatus.Running; }
                    var moving = LocomotionMoveTo.Status(world, self);
                    if (s.Responding != 0)
                    {
                        if (moving == NodeStatus.Running && Flat(at, s.Stand) > RespondBeyondM) return NodeStatus.Running;
                        s.Responding = 0;   // near the scene, or the traffic let go of it: the rest it drives itself
                        // from the side it came by: 📐 the stand chosen at the station lay beyond the fire from where the streets brought it (lc-showcase-square)
                        s.Stand = StandOff(at, p.Target, ClearOfFires(world, now, at, p.Target, p.SearchMetres, p.StandOffMetres));
                        if (Flat(at, s.Stand) <= ArriveMetres) { s.Stage = 2; s.Since = (SimInstant)now; return NodeStatus.Running; }
                        return LocomotionMoveTo.Issue(world, self, s.Stand, DriveSpeed, ArriveMetres, onSurface: true) ? NodeStatus.Running : NodeStatus.Failure;
                    }
                    if (moving == NodeStatus.Running) return NodeStatus.Running;
                    s.Stage = 2; s.Since = (SimInstant)now;   // arrived, or stopped short: the crew gets out here
                    return NodeStatus.Running;
                }
                case 2:   // the crew out
                {
                    bool aboard = false;
                    for (int i = 0; i < s.CrewCount; i++)
                    {
                        var man = CrewAt(ref s, i);
                        if (!Riding(world, self, man)) continue;
                        aboard = true;
                        if (!CommandOrders.Gave(world, self, man, BehaviorNames.Disembark, "{}")) CommandOrders.Assign(world, self, man, BehaviorNames.Disembark, "{}", newOrder: true);
                    }
                    if (aboard && now - (double)s.Since < DismountSeconds) return NodeStatus.Running;
                    s.Stage = 3; s.Since = (SimInstant)now;
                    return NodeStatus.Running;
                }
                case 4:   // ⭐ CE-13436 — the fire is out: the hoses are packed and the crew climbs back in. 📐 Before, each man lay where he had sprayed from, to the end (lc-showcase-square)
                {
                    bool all = true;
                    for (int i = 0; i < s.CrewCount; i++)
                    {
                        var man = CrewAt(ref s, i);
                        if (man.IsNull || !world.IsAlive(man) || !CombatLife.IsAlive(world, man) || Riding(world, self, man)) continue;
                        all = false;
                        if (!Embarkation.LoadOf(world, man).IsNull) continue;   // he brings a casualty out first
                        if (!CommandOrders.LastOrder(world, self, man, out var last, out _) || last != BehaviorNames.Embark) SquadManeuverRunner.Board(world, self, man, self, 0f);
                    }
                    if (!all && now - (double)s.Since < BoardSeconds) return NodeStatus.Running;
                    EmergencyRunBehavior.SetBeacon(world, self, false);
                    return NodeStatus.Success;
                }
                default:  // fight: every man out gets Extinguish; the monitor plays on the nearest fire
                {
                    // ⭐ CE-13331 FR-4 — the MONITOR follows the same water order as the crew
                    if (!ExtinguishBehavior.PrioritySpot(world, now, p.Target, p.SearchMetres, at, out Vector4 fire))   // ⭐ CE-13350 — W is the spot radius
                    {
                        ExtinguishBehavior.ReleaseFire(world, self, ref s.Monitor);
                        s.Stage = 4; s.Since = (SimInstant)now;   // the fire is out: the crew back aboard
                        return NodeStatus.Running;
                    }
                    string json = ExtinguishJson(world, p);
                    for (int i = 0; i < s.CrewCount; i++)
                    {
                        var man = CrewAt(ref s, i);
                        if (man.IsNull || !world.IsAlive(man) || Riding(world, self, man)) continue;
                        if (!CommandOrders.Gave(world, self, man, BehaviorNames.Extinguish, json)) CommandOrders.Assign(world, self, man, BehaviorNames.Extinguish, json, newOrder: true);
                    }
                    var aim = OutsideFace(in fire, at);   // ⭐ CE-13350 (R-4460) — play on the OUTSIDE of the burning room, nearest the engine
                    // ⭐ CE-18115 ③ — the running fire order holds the point it was STARTED with, so another point needs a new order. ⛔ Was: the point was written here every tick and never
                    //   read: the monitor played on the first fire it picked for good, while the next room burnt on (ir-fire-response).
                    if (s.Monitor.Started != 0 && Vector3.DistanceSquared((Vector3)s.Monitor.Point, aim) > ReaimMetres * ReaimMetres) ExtinguishBehavior.ReleaseFire(world, self, ref s.Monitor);
                    if (s.Monitor.Started == 0) s.Monitor.Point = aim;
                    s.Monitor.Mount = 0;
                    s.Monitor.Rounds = int.MaxValue / 2;
                    s.Monitor.CooldownSeconds = new SimDuration(0.1f);
                    FireAtPointNodes.FireAtPoint(ref s.Monitor, self, world);
                    return NodeStatus.Running;
                }
            }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13350</c> (R-4460) — WHERE THE MONITOR PLAYS: the face of the burning room NEAREST THE ENGINE, not the spot's centre deep inside it.
        /// <para>🔒 The user: <i>"Our goal is to show the rescue services in action and actually extinguishing the fire of the house."</i> ⇒ the stream
        /// visibly hits the HOUSE. ⭐ It still douses, because <see cref="Fdp.Toolkit.Combat.FireDousing.ExteriorShare"/> now gives outside water half
        /// strength instead of blocking it — ⛔ before this row, aiming here would have doused NOTHING.</para>
        /// ⭐ Hot path (R-2084): pure vector maths on a struct, no allocation, no LINQ, no terrain lookup — the near face is one spot-radius back along
        /// the line from the fire toward the engine. ⚠ The engine ON the spot (distance ~0) keeps the centre.
        /// </summary>
        public static Vector3 OutsideFace(in Vector4 fire, Vector3 engine)
        {
            float r = fire.W;
            var centre = new Vector3(fire.X, fire.Y, fire.Z);
            if (!(r > 0f)) return centre;
            float dx = engine.X - fire.X, dy = engine.Y - fire.Y;
            float d = MathF.Sqrt(dx * dx + dy * dy);
            if (!(d > 0.01f)) return centre;
            return new Vector3(fire.X + dx / d * r, fire.Y + dy / d * r, fire.Z);
        }

        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.FirefightBehavior.Run")]
        public static void Deactivate_Run(ref FirefightParams p, ref FirefightState s, Entity self, EntityRepository world) => ExtinguishBehavior.ReleaseFire(world, self, ref s.Monitor);

        /// <summary>⭐ Where the engine stops: <paramref name="standOff"/> short of the house on the line from <paramref name="from"/>, a 2-D point (the surface there);
        /// already nearer ⇒ where it is.</summary>
        public static Vector3 StandOff(Vector3 from, Vector3 house, float standOff)
        {
            var d = new Vector2(from.X - house.X, from.Y - house.Y);
            float len = d.Length();
            if (len <= standOff || len < 1e-3f) return from;
            d /= len;
            // ⭐ a 2-D point (z 0, sent with the on-surface flag as MoveToLocation does — CE-1035 Q0b). 📌 CE-2615: the engine's own z (7.9 m on a slope) put the
            //   stand in the air — unreachable
            return new Vector3(house.X + d.X * standOff, house.Y + d.Y * standOff, 0f);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-18115</c> (R-4459; user, `2026-12-30`: measure the 15 m from the edge of the burning room) — how far short of the house the engine stops so that it is
        /// <paramref name="standOff"/> clear of the EDGE of every fire within <paramref name="search"/> of the house (a spot's radius: half its room's diagonal), measured on
        /// the line it comes by. ⛔ Was: <paramref name="standOff"/> from the house POINT, the middle of a room — under the roof of a 24 m market hall (lc-showcase-square).
        /// Never less than <paramref name="standOff"/>; no fire there ⇒ exactly that. 0 B once the buffer has grown.
        /// </summary>
        public static float ClearOfFires(EntityRepository world, double now, Vector3 from, Vector3 house, float search, float standOff)
        {
            var d = new Vector2(from.X - house.X, from.Y - house.Y);
            float len = d.Length();
            if (len < 1e-3f) return standOff;
            d /= len;
            var spots = t_spots ??= new List<Vector4>(16);
            spots.Clear();
            Fdp.Toolkit.Combat.FireZones.CollectSpots(world, now, spots);
            float back = standOff;
            for (int i = 0; i < spots.Count; i++)
            {
                var c = new Vector2(spots[i].X - house.X, spots[i].Y - house.Y);
                if (c.LengthSquared() > search * search) continue;   // not this house's fire
                float along = Vector2.Dot(c, d), off = (c - d * along).Length(), keep = spots[i].W + standOff;
                if (off < keep) back = MathF.Max(back, along + MathF.Sqrt(keep * keep - off * off));   // where the line leaves this fire's keep-out circle
            }
            return back;
        }

        /// <summary>⭐ <c>CE-18115</c> ② — is <paramref name="at"/> nearer than <paramref name="standOff"/> to the EDGE of a fire within <paramref name="search"/> of the house?</summary>
        public static bool TooNearAFire(EntityRepository world, double now, Vector3 at, Vector3 house, float search, float standOff)
        {
            var spots = t_spots ??= new List<Vector4>(16);
            spots.Clear();
            Fdp.Toolkit.Combat.FireZones.CollectSpots(world, now, spots);
            for (int i = 0; i < spots.Count; i++)
            {
                var c = new Vector2(spots[i].X, spots[i].Y);
                if (Vector2.DistanceSquared(c, new Vector2(house.X, house.Y)) > search * search) continue;
                if (Vector2.Distance(c, new Vector2(at.X, at.Y)) < spots[i].W + standOff) return true;
            }
            return false;
        }

        [ThreadStatic] private static List<Vector4>? t_spots;

        /// <summary>⭐ <c>CE-18115</c> ③ — the monitor is laid again when its aim has moved this far (m): less than its splash (2.5 m), more than a rolling engine's jitter.</summary>
        public const float ReaimMetres = 1f;

        private static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.X, a.Y), new Vector2(b.X, b.Y));

        private static void TakeCrew(EntityRepository world, Entity self, ref FirefightState s)
        {
            s.CrewCount = 0;
            if (!world.IsComponentTypeRegistered<PassengerBuffer>() || !world.HasComponent<PassengerBuffer>(self)) return;
            ref readonly var buf = ref world.GetComponentRO<PassengerBuffer>(self);
            for (int i = 0; i < buf.Count && s.CrewCount < MaxCrew; i++)
            {
                var man = buf.Passengers[i];
                if (man.IsNull || IncidentScene.IsDriver(world, self, man)) continue;   // ⭐ CE-13436 — the driver stays at the wheel: he works the pump and the monitor
                SetCrew(ref s, s.CrewCount++, man);
            }
        }

        /// <summary>Is <paramref name="man"/> still among the engine's own riders (its <see cref="PassengerBuffer"/>)?</summary>
        private static bool Riding(EntityRepository world, Entity self, Entity man)
        {
            if (man.IsNull || !world.IsComponentTypeRegistered<PassengerBuffer>() || !world.HasComponent<PassengerBuffer>(self)) return false;
            ref readonly var buf = ref world.GetComponentRO<PassengerBuffer>(self);
            for (int i = 0; i < buf.Count; i++) if (buf.Passengers[i] == man) return true;
            return false;
        }

        /// <summary>The crew's order, built once per (house, radius) per thread — ⛔ never a string per tick (the hot-path rule).</summary>
        private static string ExtinguishJson(EntityRepository world, in FirefightParams p) => ExtinguishJson(p.Target, p.SearchMetres);

        /// <summary>The same order from the fire commander: a crewman back from a rescue (<c>FireResponse</c>).</summary>
        internal static string ExtinguishJson(Vector3 target, float searchMetres)
        {
            if (t_json != null && t_jsonFor == target && t_jsonRadius == searchMetres) return t_json;
            t_json = JsonSerializer.Serialize(new ExtinguishParamsJsonDto { Target = target, SearchMetres = searchMetres },
                                              Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
            t_jsonFor = target; t_jsonRadius = searchMetres;
            return t_json;
        }
        [ThreadStatic] private static string? t_json;
        [ThreadStatic] private static Vector3 t_jsonFor;
        [ThreadStatic] private static float t_jsonRadius;

        private static Entity CrewAt(ref FirefightState s, int i) => i switch { 0 => s.Crew0, 1 => s.Crew1, 2 => s.Crew2, _ => s.Crew3 };
        private static void SetCrew(ref FirefightState s, int i, Entity e) { switch (i) { case 0: s.Crew0 = e; break; case 1: s.Crew1 = e; break; case 2: s.Crew2 = e; break; default: s.Crew3 = e; break; } }
    }
}
