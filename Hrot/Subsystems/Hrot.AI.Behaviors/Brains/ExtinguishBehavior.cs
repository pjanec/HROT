using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Executors;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Spatial.Eqs;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>⭐ <c>CE-2615</c> — the firefighter's order: the house, how near its fires must be, how long, which mount throws water.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct ExtinguishParams
    {
        public Vector3 Target;
        public float SearchMetres;
        public float Seconds;
        public byte Mount;
    }

    /// <summary>⭐ <c>CE-2615</c> — what he keeps: the stage (0 pick a room · 1 ask where to stand · 2 go · 3 spray), when he began, when the stage began, how many asks,
    /// the room's fire he works (its centre), where he stands, how many stands put no water in (<c>Dry</c>), and the hose's own fire-at-point node state.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct ExtinguishState
    {
        public byte Started, Stage, Misses, Dry;
        public ushort Asks;
        public SimInstant StartedAt, Since;
        public Vector3 Aim, Stand;
        public FireAtPointNodeParams Fire;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-2615</c> (📄 docs/designs/weapons/DESIGN_Water_Jets_And_Firefighting.md §6.2 F-1/F-2) — <c>Extinguish</c>: a firefighter puts a burning house OUT, ROOM BY
    /// ROOM. He takes the burning spot nearest him within <see cref="ExtinguishParams.SearchMetres"/> of the house (<see cref="FireZones.CollectSpots"/>, the shared reader of the
    /// fire records), ASKS where his hose's water lands inside that room (<see cref="FindHoseStand"/>, solved on the muscle — R-2037: the brain never reads the building), walks
    /// there and sprays the room through its opening with the existing fire-at-point node (<see cref="FireAtPointNodes.FireAtPoint"/>) until that spot is out (the douse
    /// exists: <c>WaterJetSystem</c> → <c>FireDouseSystem</c>), then the next. ⭐ Never inside a fire: the ask's answers are filtered (<c>FireZones.RejectPositionsInFire</c>) and
    /// a stand is never inside the house. Success when no fire is left near the house, or after its time.
    /// <para>⭐ Parallel contract: reads the fire records (written by the muscle, not this phase) and its own child sensor; writes its own channels. No allocation in a
    /// steady tick (a per-thread scratch list).</para>
    /// </summary>
    public static class ExtinguishBehavior
    {
        /// <summary>How long an ask may take (s) · asks that find no stand before he gives that room up · a spot this near his aim is still his room's (m) · arrival (m) ·
        /// defaults.</summary>
        public const float AskSeconds = 8f, SameSpotMetres = 2f, ArriveMetres = 1f, DefaultSearchMetres = 25f, DefaultSeconds = 900f, WalkSpeed = 3f;
        public const int MaxMisses = 3;
        /// <summary>⭐ How long he sprays before he judges his own stream (s): water that does not get INTO the room by then (on the outside wall, short) puts nothing out —
        /// he finds another stand. 📌 CE-2615: without it he sprayed an outside wall for 100 s.</summary>
        public const float StreamCheckSeconds = 2f;
        /// <summary>The child sensor's site.</summary>
        public const int Site = 0x02615;

        [StructLayout(LayoutKind.Sequential)]
        public struct Blackboard
        {
            public ExtinguishParams Order;
            public ExtinguishState State;
        }

        [BehaviorResolver(BehaviorNames.Extinguish)]
        public static void Resolve(in ExtinguishParamsJsonDto authored, ref Blackboard block, EntityRepository world, Entity self)
        {
            block.Order = new ExtinguishParams
            {
                Target = authored.Target,
                SearchMetres = authored.SearchMetres > 0f ? authored.SearchMetres : DefaultSearchMetres,
                Seconds = authored.Seconds > 0f ? authored.Seconds : DefaultSeconds,
                Mount = authored.Mount,
            };
            block.State = default;
        }

        [Behavior(BehaviorNames.Extinguish, Classes = new[] { "Civilian", "Infantry", "SecurityForce" }, Params = typeof(ExtinguishParamsJsonDto),
            Categories = BehaviorCategory.Civilian | BehaviorCategory.Infantry,
            Description = "A firefighter puts a burning house out, room by room, spraying each room through its opening from a safe spot outside.")]
        [BTreeDefinition(BehaviorNames.Extinguish, Curated = true, Group = "Library/Combat", ParamsType = typeof(Blackboard))]
        public static BTreeBuilder<Blackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<Blackboard, BTreeContext>()
                .StatefulAction(bb => bb.Order, bb => bb.State, Run);

        [ThreadStatic] private static List<Vector4>? t_spots;
        /// <summary>⭐ CE-13331 FR-4 — the people, collected once per <see cref="PriorityFire"/> call (x,y,z + w: 1 = a casualty). Grown, never shrunk (R-2084).</summary>
        [ThreadStatic] private static List<Vector4>? t_folk;

        /// <summary>One tick.</summary>
        [SharedAiAction]
        public static NodeStatus Run(ref ExtinguishParams p, ref ExtinguishState s, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<SimTransform>(self) || !world.HasComponent<LocomotionChannel>(self)) return NodeStatus.Failure;
            double now = world.SimulationTime;
            if (s.Started == 0) { s.Started = 1; s.StartedAt = (SimInstant)now; s.Since = (SimInstant)now; }
            if (now - (double)s.StartedAt >= p.Seconds) { Stop(world, self, ref s); return NodeStatus.Success; }
            var at = world.GetComponentRO<SimTransform>(self).Position;
            switch (s.Stage)
            {
                case 0:   // the burning room nearest him, near the house
                {
                    // ⭐ CE-13331 FR-4 — the water order, one rule for every firefighter (PriorityFire; it falls back to NearestFire's answer)
                    if (!PriorityFire(world, now, p.Target, p.SearchMetres, at, out var fire)) { Stop(world, self, ref s); return NodeStatus.Success; }
                    s.Aim = fire; s.Asks++; s.Stage = 1; s.Since = (SimInstant)now;
                    return NodeStatus.Running;
                }
                case 1:   // where his water lands inside that room (the muscle answers)
                {
                    var child = EqsChildSensor.Find(world, self, Site, s.Asks);
                    if (child.IsNull)
                    {
                        EqsChildSensor.Ensure(world, self, Site, new EqsSensor
                        {
                            BlueprintId = FindHoseStand.BlueprintId, Epoch = 1, SearchRadius = FindHoseStand.OuterMetres,
                            PublishPolicy = (byte)EqsPublishPolicy.AlwaysPush, ContextSlot0 = self,
                            ContextPoint1 = s.Aim, ContextPointMask = EqsSensor.Point1Bit,
                        }, s.Asks);
                        return NodeStatus.Running;
                    }
                    bool ready = world.HasComponent<EqsCognitiveBuffer>(child) && world.GetComponentRO<EqsCognitiveBuffer>(child).IsReady;
                    if (!ready && now - (double)s.Since < AskSeconds) return NodeStatus.Running;
                    bool found = false;
                    if (ready)
                    {
                        var answer = world.GetComponentRO<EqsCognitiveBuffer>(child);
                        var spots = answer.GetSpanRO();
                        for (int i = 0; i < Math.Min(answer.Count, spots.Length); i++)
                            if (spots[i].EntityId != -1L) { s.Stand = new Vector3(spots[i].PositionX, spots[i].PositionY, spots[i].PositionZ); found = true; break; }
                    }
                    EqsChildSensor.Destroy(world, child);
                    s.Since = (SimInstant)now;
                    if (!found)
                    {
                        if (++s.Misses >= MaxMisses) { Stop(world, self, ref s); return NodeStatus.Failure; }   // no stand reaches any room: he cannot fight this fire
                        s.Stage = 0;
                        return NodeStatus.Running;
                    }
                    s.Misses = 0;
                    s.Stage = 2;
                    return LocomotionMoveTo.Issue(world, self, s.Stand, WalkSpeed, ArriveMetres) ? NodeStatus.Running : NodeStatus.Failure;
                }
                case 2:   // to the stand
                {
                    var moving = LocomotionMoveTo.Status(world, self);
                    if (moving == NodeStatus.Running) return NodeStatus.Running;
                    s.Since = (SimInstant)now;
                    s.Stage = moving == NodeStatus.Success ? (byte)3 : (byte)0;   // not reached: another room, another stand
                    return NodeStatus.Running;
                }
                default:  // spray the room until its spot is out
                {
                    if (!StillBurning(world, now, s.Aim))
                    {
                        Stop(world, self, ref s);
                        s.Stage = 0;
                        return NodeStatus.Running;
                    }
                    if (now - (double)s.Since >= StreamCheckSeconds && !StreamGetsIn(world, self))
                    {
                        Stop(world, self, ref s);
                        if (++s.Dry >= MaxMisses) return NodeStatus.Failure;   // stand after stand puts no water in: he cannot fight this fire
                        s.Stage = 0; s.Since = (SimInstant)now;   // a fresh ask (a new id)
                        return NodeStatus.Running;
                    }
                    s.Fire.Point = s.Aim;
                    s.Fire.Mount = p.Mount;
                    s.Fire.Rounds = int.MaxValue / 2;
                    s.Fire.CooldownSeconds = new SimDuration(0.1f);
                    FireAtPointNodes.FireAtPoint(ref s.Fire, self, world);   // Running while it sprays; a finished burst simply starts again next tick
                    return NodeStatus.Running;
                }
            }
        }

        /// <summary>⭐ Does his own stream land INSIDE a building (its own <see cref="LiquidStream"/>, the result of his own spraying)? No stream yet ⇒ yes (not judged).</summary>
        public static bool StreamGetsIn(EntityRepository world, Entity self)
        {
            if (!world.IsComponentTypeRegistered<LiquidStream>() || !world.HasComponent<LiquidStream>(self)) return true;
            ref readonly var stream = ref world.GetComponentRO<LiquidStream>(self);
            return stream.Active == 0 || stream.LandedOn == (byte)StreamLanding.Inside;
        }

        /// <summary>⭐ The burning spot nearest <paramref name="from"/> among those within <paramref name="radius"/> of <paramref name="house"/> (2-D) — the fire records, read the
        /// shared way (<see cref="FireZones.CollectSpots"/>). False when none burns.</summary>
        /// <summary>
        /// ⭐⭐ <c>CE-13331</c> (<c>FR-4</c>, `R-4456`; 📄 ../urban-incident/DESIGN_Urban_Incident_Response.md §16b) — <b>WHICH ROOM GETS WATER FIRST.</b>
        /// 🔒 The rule: *"water first on the room nearest a casualty, then a room on a spread path toward people, then the rest."*
        /// <para>⭐ It lives HERE, in the room pick, and not in the fire play, because <see cref="FirefightBehavior"/> gives EVERY crewman the SAME order
        /// (the house) and each man then chooses his own room — so a rule put here is followed by every firefighter whoever ordered him, BY CONSTRUCTION.
        /// ⛔ A play that ordered each man a different room would be a second order source for one man, flapping against <c>Firefight</c>'s own loop.</para>
        /// <para>⭐ The rank, among the burning spots within <paramref name="radius"/> of the house: ① a spot within <see cref="CasualtyReachM"/> of a
        /// CASUALTY (incapacitated or wounded) — nearest such casualty first; ② else a spot nearest any live PERSON (the spread path toward people);
        /// ③ else nearest <paramref name="from"/> — ⭐ which is exactly the old <see cref="NearestFire"/>, so a house with nobody near behaves as before.</para>
        /// <para>⭐ Hot path (<c>R-2084</c>): the spot list is the existing <c>[ThreadStatic]</c> buffer and the people walk is an index-free query with no
        /// allocation; ⚠ a person's injury is a READ (<c>Injury.StateOf</c>, derived from Health), never a write (<c>R-4212</c>).</para>
        /// </summary>
        public const float CasualtyReachM = 15f;   // ⭐ SP-2's danger radius: a casualty this close to fire is the one the water protects

        /// <inheritdoc cref="CasualtyReachM"/>
        /// <summary>⭐ <c>CE-13350</c> — the Vector3 form the crews use: the spot's CENTRE, radius dropped.</summary>
        public static bool PriorityFire(EntityRepository world, double now, Vector3 house, float radius, Vector3 from, out Vector3 fire)
        {
            bool any = PrioritySpot(world, now, house, radius, from, out Vector4 spot);
            fire = new Vector3(spot.X, spot.Y, spot.Z);
            return any;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13350</c> (R-4460) — the same water order, KEEPING THE SPOT'S RADIUS in <c>W</c>, so the monitor can aim at the room's OUTSIDE
        /// face instead of its centre. ⚠ The radius was already carried by <see cref="FireZones.CollectSpots"/> and simply thrown away here.
        /// </summary>
        public static bool PrioritySpot(EntityRepository world, double now, Vector3 house, float radius, Vector3 from, out Vector4 fire)
        {
            var spots = t_spots ??= new List<Vector4>(16);
            spots.Clear();
            FireZones.CollectSpots(world, now, spots);
            fire = default;
            float r2 = radius * radius;
            float bestCas = float.MaxValue, bestPerson = float.MaxValue, bestNear = float.MaxValue;
            Vector4 casFire = default, personFire = default, nearFire = default;
            bool anyCas = false, anyPerson = false, anyNear = false;
            float reach2 = CasualtyReachM * CasualtyReachM;

            // ⭐ R-2084 — the people are collected ONCE into a reused buffer; ⛔ a first draft re-ran the ECS query INSIDE the spot loop
            //   (O(spots x people) queries per man per tick), which is the hot-path cost this rule exists to stop.
            var folk = t_folk ??= new List<Vector4>(32);                    // x,y,z + w: 1 = a casualty, 0 = a live person
            folk.Clear();
            foreach (var man in world.Query().With<SimTransform>().With<Fdp.Toolkit.Combat.Components.Health>().Build())
            {
                if (!world.IsAlive(man)) continue;
                var injury = Fdp.Toolkit.Combat.Injury.StateOf(world, man);
                if (injury == Fdp.Toolkit.Combat.InjuryState.Dead) continue;
                var pos = world.GetComponentRO<SimTransform>(man).Position.AsVector3;
                bool casualty = injury == Fdp.Toolkit.Combat.InjuryState.Incapacitated || injury == Fdp.Toolkit.Combat.InjuryState.Wounded;
                folk.Add(new Vector4(pos.X, pos.Y, pos.Z, casualty ? 1f : 0f));
            }

            for (int i = 0; i < spots.Count; i++)
            {
                var c = spots[i];
                float hx = c.X - house.X, hy = c.Y - house.Y;
                if (hx * hx + hy * hy > r2) continue;                       // not this house's fire
                var at = c;   // ⭐ CE-13350 — x,y,z + the spot RADIUS in W

                // ③ the old rule, kept as the fallback
                float dx = c.X - from.X, dy = c.Y - from.Y, dz = c.Z - from.Z;
                float d = dx * dx + dy * dy + dz * dz;
                if (d < bestNear) { bestNear = d; nearFire = at; anyNear = true; }

                // ① and ② — the nearest casualty, else the nearest live person, to THIS spot
                for (int k = 0; k < folk.Count; k++)
                {
                    var m = folk[k];
                    float mx = m.X - c.X, my = m.Y - c.Y, mz = m.Z - c.Z;
                    float md = mx * mx + my * my + mz * mz;
                    if (m.W > 0.5f) { if (md <= reach2 && md < bestCas) { bestCas = md; casFire = at; anyCas = true; } }
                    else if (md < bestPerson) { bestPerson = md; personFire = at; anyPerson = true; }
                }
            }

            if (anyCas) { fire = casFire; return true; }                    // ① nearest a casualty
            if (anyPerson) { fire = personFire; return true; }              // ② toward people
            if (anyNear) { fire = nearFire; return true; }                  // ③ as before
            return false;
        }

        public static bool NearestFire(EntityRepository world, double now, Vector3 house, float radius, Vector3 from, out Vector3 fire)
        {
            var spots = t_spots ??= new List<Vector4>(16);
            spots.Clear();
            FireZones.CollectSpots(world, now, spots);
            fire = default;
            float best = float.MaxValue, r2 = radius * radius;
            for (int i = 0; i < spots.Count; i++)
            {
                var c = spots[i];
                float hx = c.X - house.X, hy = c.Y - house.Y;
                if (hx * hx + hy * hy > r2) continue;
                float dx = c.X - from.X, dy = c.Y - from.Y, dz = c.Z - from.Z;
                float d = dx * dx + dy * dy + dz * dz;
                if (d < best) { best = d; fire = new Vector3(c.X, c.Y, c.Z); }
            }
            return best < float.MaxValue;
        }

        /// <summary>A spot still burns within <see cref="SameSpotMetres"/> of <paramref name="aim"/>.</summary>
        public static bool StillBurning(EntityRepository world, double now, Vector3 aim) => NearestFire(world, now, aim, SameSpotMetres, aim, out _);

        /// <summary>Stops the hose (the fire-at-point action he started) and his walk.</summary>
        /// <summary>⭐ Stop the fire-at-point action this node started on <paramref name="self"/>'s weapon channel (the hose, the engine's monitor) — the one stop both
        /// firefighting behaviours share.</summary>
        public static void ReleaseFire(EntityRepository world, Entity self, ref FireAtPointNodeParams fire)
        {
            if (fire.Started != 0 && world.HasComponent<WeaponChannel>(self))
            {
                ref var ch = ref world.GetComponentRW<WeaponChannel>(self);
                if (ch.ActionInstanceId == fire.Started && ch.ActiveAction == CombatConstants.ActionIdFireAtPoint)
                {
                    ch.ActiveAction = 0;
                    unchecked { ch.ActionInstanceId++; if (ch.ActionInstanceId == 0) ch.ActionInstanceId = 1; }
                }
            }
            fire.Started = 0;
        }

        private static void Stop(EntityRepository world, Entity self, ref ExtinguishState s)
        {
            ReleaseFire(world, self, ref s.Fire);
            var child = EqsChildSensor.Find(world, self, Site, s.Asks);
            if (!child.IsNull) EqsChildSensor.Destroy(world, child);
        }

        /// <summary>Leaving the behaviour: the hose stops.</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.ExtinguishBehavior.Run")]
        public static void Deactivate_Run(ref ExtinguishParams p, ref ExtinguishState s, Entity self, EntityRepository world) => Stop(world, self, ref s);
    }
}
