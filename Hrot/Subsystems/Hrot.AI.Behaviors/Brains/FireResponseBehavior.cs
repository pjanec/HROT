using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Hrot.AI.Behaviors.Orders;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-13331</c> / <c>CE-13332</c> (<c>R-4456</c>; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md **§16b**, `FR-1`…`FR-5`) — the
    /// FIRE COMMANDER's play at an incident.
    /// <para>🔒 <c>FR-5</c> is its whole shape: <b>⛔ never a second firefight or extinguish behaviour — this play ORDERS the existing ones.</b> Every action
    /// below goes out through <see cref="CommandOrders.Assign"/>, each once (<see cref="CommandOrders.Gave"/>), exactly as <see cref="FirefightBehavior"/>
    /// already orders its crew.</para>
    /// <para>⭐ <c>FR-2</c> RESCUE FIRST — the one exception to <c>C1</c>: while a casualty lies within a fire's danger radius, a crewman is ordered
    /// <c>CarryCasualty</c> to the CCS BEFORE the engine is set to work. ⭐ <c>FR-3</c> the carry is a FIREFIGHTER's; ⚠ *"medics never enter the danger
    /// radius"* is <c>MD-2</c>'s own rule through SP-2's <c>HazardTest</c> and is ⛔ NOT re-implemented here.</para>
    /// <para>⭐ <c>FR-4</c>, the water order, is NOT here either — it lives in the ROOM PICK
    /// (<see cref="ExtinguishBehavior.PriorityFire"/>), so every firefighter follows it whoever ordered him (§16b AS BUILT).</para>
    /// <para>⭐ Parallel rules (<c>R-4212</c>): it writes only its OWN blackboard and issues ORDERS (the command seam's own buffer); a casualty's injury and
    /// a subordinate's position are declared READS. Hot path (<c>R-2084</c>): index loops over the fixed roster, no allocation, no LINQ.</para>
    /// </summary>
    public static class FireResponseBehavior
    {
        public const float DefaultSearchMetres = 40f;
        /// <summary>⭐ <c>FR-3</c> — a casualty this near a fire is in its danger and is carried out by firefighters (SP-2's radius, the same
        /// <see cref="ExtinguishBehavior.CasualtyReachM"/> the water order uses: ⭐ ONE number for "in the fire's danger", never two).</summary>
        public const float DangerM = ExtinguishBehavior.CasualtyReachM;

        /// <summary>The play's phases. ⚠ Stored as a byte: ⛔ never renumber.</summary>
        public enum Phase : byte { Rescue = 0, Fight = 1, Done = 2 }

        [StructLayout(LayoutKind.Sequential)]
        public struct FireResponseParams
        {
            public Vector3 Scene, Ccs;
            public float SearchMetres;
            /// <summary>The fire engine, packed; 0 = none named ⇒ the play rescues only.</summary>
            public long EnginePacked;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct FireResponseState
        {
            /// <summary><see cref="Phase"/>.</summary>
            public byte Phase;
            /// <summary>1 once the engine has been set to work (the <c>Firefight</c> order given).</summary>
            public byte EngineWorking;
            /// <summary>⭐ <c>CE-13436</c> — the engine's own crew, the riders it came with less its driver (packed): a station's group is its engine alone, so nobody else can go in.</summary>
            public byte CrewCount;
            public long Crew0, Crew1, Crew2, Crew3;
            /// <summary>⭐ <c>CE-13489</c> — 1 once a crewman was sent in for somebody; 1 once the commander has called an ambulance for them.</summary>
            public byte Rescued, Called;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct FireResponseBlackboard
        {
            public FireResponseParams Params;
            public FireResponseState State;
        }

        [BehaviorResolver(BehaviorNames.FireResponse)]
        public static void Resolve(in FireResponseOrder order, ref FireResponseBlackboard block, EntityRepository world, Entity self)
        {
            block = default;
            block.Params = new FireResponseParams
            {
                Scene = (Vector3)order.Scene,
                Ccs = (Vector3)order.Ccs,
                SearchMetres = order.SearchMetres > 0f ? order.SearchMetres : DefaultSearchMetres,
                EnginePacked = Engine(world, in order),
            };
        }

        [Behavior(BehaviorNames.FireResponse, Params = typeof(FireResponseOrder), Fulfils = nameof(OrderKind.FireResponse), Categories = BehaviorCategory.Civilian,
            Description = "The fire commander at an incident: a crew goes in for anyone caught in the fire's danger BEFORE the engine is set to work, then the engine fights the fire. It orders the built firefighting; it fights none itself.")]
        [BTreeDefinition(BehaviorNames.FireResponse, Curated = true, Group = "Library/Orders", ParamsType = typeof(FireResponseBlackboard))]
        public static BTreeBuilder<FireResponseBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<FireResponseBlackboard, BTreeContext>()
                .StatefulAction(bb => bb.Params, bb => bb.State, Tick);

        /// <summary>
        /// ⭐ <c>FR-2</c> / <c>FR-3</c> — the first casualty within <see cref="DangerM"/> of a burning spot near <paramref name="scene"/>, or a null entity.
        /// ⭐ An index loop; ⛔ no allocation, no LINQ (<c>R-2084</c>). ⚠ A READ of another entity's injury and position, never a write.
        /// </summary>
        /// <summary>⭐ The engine the order names, packed (0 = none) — resolved ONCE, at resolve time, through the entity map.
        /// ⚠ Named rather than sniffed from the roster: a man and an engine are told apart today only by muscle-written components
        /// (<c>StanceStatus</c>) or by the TKB class, and ⛔ a brain-side play must key on neither (<c>R-2037</c>).</summary>
        public static long Engine(EntityRepository world, in FireResponseOrder order)
        {
            if (order.Engine.IsNone || !world.HasSingletonManaged<Fdp.Toolkit.Replication.Services.NetworkEntityMap>()) return 0;
            var map = world.GetSingletonManaged<Fdp.Toolkit.Replication.Services.NetworkEntityMap>();
            if (map != null && map.TryGetEntity(order.Engine.Ref.NetworkId, out var e) && world.IsAlive(e)) return (long)e.PackedValue;
            Hrot.AI.Behaviors.Logging.BehaviorLog.ParseWarn("FireResponse engine=" + order.Engine.Ref.NetworkId + " not found in the entity map; the play will rescue only.");
            return 0;
        }

        /// <summary>⭐ Is anything burning at <paramref name="scene"/> yet? ⛔ Until something is, there is neither a rescue nor a fire to fight.
        /// 📌 MEASURED on <c>ir-blast-fire</c>: the charge bursts at 3 s, and a first build concluded <i>"nobody in danger"</i> at <b>t 0.25 s</b>,
        /// ordered the engine to work and LATCHED it — so the man the blast set alight two seconds later was never gone in for. ⭐ It now WAITS.</summary>
        public static bool SceneIsBurning(EntityRepository world, Vector3 scene, float searchMetres)
        {
            double now = world.HasSingleton<GlobalTime>() ? world.GetSingleton<GlobalTime>().TotalTime : 0d;
            return ExtinguishBehavior.PriorityFire(world, now, scene, searchMetres, scene, out _);
        }

        public static Entity CasualtyInDanger(EntityRepository world, Vector3 scene, float searchMetres)
        {
            double now = world.HasSingleton<GlobalTime>() ? world.GetSingleton<GlobalTime>().TotalTime : 0d;
            if (!ExtinguishBehavior.PriorityFire(world, now, scene, searchMetres, scene, out var fire)) return default;   // nothing burning here
            float danger2 = DangerM * DangerM, scene2 = searchMetres * searchMetres;
            foreach (var man in world.Query().With<SimTransform>().With<Fdp.Toolkit.Combat.Components.Health>().Build())
            {
                if (!world.IsAlive(man)) continue;
                var injury = Fdp.Toolkit.Combat.Injury.StateOf(world, man);
                if (injury != Fdp.Toolkit.Combat.InjuryState.Incapacitated && injury != Fdp.Toolkit.Combat.InjuryState.Wounded) continue;
                if (world.HasComponent<IsEmbarkedTag>(man)) continue;                 // already aboard something: not lying in the fire
                var at = world.GetComponentRO<SimTransform>(man).Position.AsVector3;
                float sx = at.X - scene.X, sy = at.Y - scene.Y;
                if (sx * sx + sy * sy > scene2) continue;                             // not at this incident
                float fx = at.X - fire.X, fy = at.Y - fire.Y, fz = at.Z - fire.Z;
                if (fx * fx + fy * fy + fz * fz <= danger2) return man;               // ⭐ in the fire's danger
            }
            return default;
        }

        /// <summary>The commander's first live subordinate that is a MAN with his hands free — ⛔ never the named engine. Null when there is none.</summary>
        public static Entity FreeCrewman(EntityRepository world, Entity commander, long enginePacked = 0)
        {
            if (!world.HasComponent<UnitRoster>(commander)) return default;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(commander);
            for (int i = 0; i < roster.Count; i++)
            {
                var m = roster.SubordinateEntities[i];
                if (m.IsNull || !world.IsAlive(m)) continue;
                if (enginePacked != 0 && (long)m.PackedValue == enginePacked) continue;                                        // ⛔ the engine is not a stretcher bearer
                if (world.HasComponent<PassengerBuffer>(m) && world.GetComponentRO<PassengerBuffer>(m).Count > 0) continue;   // his hands are full
                return m;
            }
            return default;
        }

        /// <summary>⭐ <c>CE-13374</c> — one of the commander's men is carrying somebody.</summary>
        public static bool Carrying(EntityRepository world, Entity commander)
        {
            if (!world.HasComponent<UnitRoster>(commander)) return false;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(commander);
            for (int i = 0; i < roster.Count; i++)
            {
                var m = roster.SubordinateEntities[i];
                if (!m.IsNull && world.IsAlive(m) && Fdp.Toolkit.Combat.CombatLife.IsAlive(world, m) && Embarkation.IsPersonCarrier(world, m)
                    && world.HasComponent<PassengerBuffer>(m) && world.GetComponentRO<PassengerBuffer>(m).Count > 0) return true;
            }
            return false;
        }

        /// <summary>⭐ ONE TICK — §16b's sequence: rescue while anyone is in the fire's danger, then set the engine to work.</summary>
        public static NodeStatus Tick(ref FireResponseParams p, ref FireResponseState s, Entity self, EntityRepository world)
        {
            var phase = (Phase)s.Phase;
            if (phase == Phase.Done) return NodeStatus.Success;
            if (p.EnginePacked != 0) TakeCrew(ref s, world, new Entity((ulong)p.EnginePacked));

            // NOTHING BURNING YET => wait. Never conclude "nobody is in danger" from a scene that is not alight: the casualty may be made
            //   by the fire itself a moment later (ir-blast-fire's charge bursts at 3 s, and a first build latched the engine at 0.25 s).
            if (!SceneIsBurning(world, p.Scene, p.SearchMetres)) return NodeStatus.Running;

            // ⭐ FR-2 — RESCUE FIRST, before the engine is set to work. The one exception to C1.
            var casualty = CasualtyInDanger(world, p.Scene, p.SearchMetres);
            if (!casualty.IsNull)
            {
                var crew = FreeCrewman(world, self, p.EnginePacked);
                if (!crew.IsNull) { OrderRescue(world, self, crew, casualty, p.Ccs); s.Rescued = 1; CallForThem(ref p, ref s, self, world); }
                else if (p.EnginePacked != 0 && s.CrewCount > 0)
                {
                    // ⭐ CE-13436 — the rescuers ride IN the engine: it goes now (Firefight drives up and lets them out), and the first one out goes in for him. ⛔ Before, the engine was held at its station until
                    //   somebody else had carried the last casualty out of the fire
                    SetToWork(ref p, ref s, self, world);
                    for (int i = 0; i < s.CrewCount; i++)
                    {
                        var man = new Entity((ulong)CrewAt(in s, i));
                        if (!FreeAndOut(world, man)) continue;
                        OrderRescue(world, self, man, casualty, p.Ccs);
                        s.Rescued = 1;
                        CallForThem(ref p, ref s, self, world);
                        break;
                    }
                }
                s.Phase = (byte)Phase.Rescue;
                return NodeStatus.Running;                     // ⛔ an engine whose crew is not its own waits while a man lies in the fire
            }

            // ⭐ FR-1 — nobody left in danger: the engine fights the fire (Firefight drives it up, puts the crew out, plays the monitor)
            s.Phase = (byte)Phase.Fight;
            if (s.EngineWorking == 0)
            {
                // ⭐ CE-13374 — a man in somebody's arms is not saved yet: the play ends its orders with it. 📐 s6-window-rescue: it ended the moment he was lifted, and the firefighter stood there
                //   with him, upstairs, until the fire came
                if (p.EnginePacked == 0 && Carrying(world, self)) { s.Phase = (byte)Phase.Rescue; return NodeStatus.Running; }
                if (p.EnginePacked == 0) { s.Phase = (byte)Phase.Done; return NodeStatus.Success; }   // ⭐ no engine named: the play rescued, and that is all it was given
                SetToWork(ref p, ref s, self, world);
            }
            // ⭐ CE-13436 — a crewman back from a rescue takes up his hose again
            for (int i = 0; i < s.CrewCount; i++)
            {
                var man = new Entity((ulong)CrewAt(in s, i));
                if (!FreeAndOut(world, man) || !CommandOrders.LastOrder(world, self, man, out var last, out _) || last is not (BehaviorNames.CarryCasualty or BehaviorNames.LadderRescue)) continue;
                CommandOrders.Assign(world, self, man, BehaviorNames.Extinguish, FirefightBehavior.ExtinguishJson(p.Scene, p.SearchMetres), newOrder: true);
            }
            return NodeStatus.Running;
        }

        /// <summary>How far round the CCS the commander counts the people his crew brought out (m).</summary>
        public const float CcsCountM = 15f;

        /// <summary>
        /// ⭐⭐ <c>CE-13489</c> — THE AMBULANCE FOR THE RESCUED: the moment he sends a crewman in for somebody, the commander calls his HQ for an ambulance to the CCS, once —
        /// ⭐ a <c>ManDown</c> call (an ambulance straight away), ⛔ not a <c>Casevac</c>: that opens a MAJOR incident whose ambulances wait for the police to report the scene
        /// secure (📐 lc-showcase-window-rescue: no police there, and the ambulance never came). ⭐ At the rescue's START, as crews call EMS when they confirm a casualty:
        /// 📐 called once he was laid down, the man bled to death (117 s) before it could come. ⛔ Before, nobody called: 📐 lc-showcase-window-rescue (the user, live) — <i>"i would also expect ambulance to come and take the saved
        /// civilian (laying on the ground) to a hospital"</i>; the witness across the street had not counted a man inside the house. No HQ ⇒ nobody is reached (as before).
        /// </summary>
        private static void CallForThem(ref FireResponseParams p, ref FireResponseState s, Entity self, EntityRepository world)
        {
            if (s.Rescued == 0 || s.Called != 0) return;
            s.Called = 1;
            byte wia = EmergencyDispatch.WoundedHeNoticed(world, self, p.Ccs, CcsCountM);
            EmergencyDispatch.Call(world, self, Fdp.Toolkit.Squad.Command.RequestKind.ManDown, p.Ccs, wia > 0 ? wia : (byte)1);
        }

        /// <summary>One crewman goes in for <paramref name="casualty"/> and carries him to <paramref name="ccs"/>.</summary>
        private static void OrderRescue(EntityRepository world, Entity self, Entity crew, Entity casualty, Vector3 ccs)
        {
            // ⭐ CE-13374 — a man on an upper storey is fetched through a window, over a ladder; the stairs of a burning house are the last way in
            bool upstairs = world.HasComponent<SimTransform>(crew) && world.GetComponentRO<SimTransform>(casualty).Position.Z - world.GetComponentRO<SimTransform>(crew).Position.Z > UpstairsM;
            string how = upstairs || CommandOrders.LastOrder(world, self, crew, out var last, out _) && last == BehaviorNames.LadderRescue ? BehaviorNames.LadderRescue : BehaviorNames.CarryCasualty;
            string json = how == BehaviorNames.LadderRescue ? LadderJson(world, casualty, ccs) : CarryJson(world, casualty, ccs);
            if (!CommandOrders.Gave(world, self, crew, how, json)) CommandOrders.Assign(world, self, crew, how, json, newOrder: true);
        }

        private static void SetToWork(ref FireResponseParams p, ref FireResponseState s, Entity self, EntityRepository world)
        {
            if (s.EngineWorking != 0) return;
            var engine = new Entity((ulong)p.EnginePacked);
            string json = FirefightJson(p.Scene, p.SearchMetres);
            if (!CommandOrders.Gave(world, self, engine, BehaviorNames.Firefight, json))
                CommandOrders.Assign(world, self, engine, BehaviorNames.Firefight, json, newOrder: true);
            s.EngineWorking = 1;
        }

        /// <summary>⭐ <c>CE-13436</c> — the riders the engine came with, its driver left out; read once, while they still sit in it.</summary>
        private static void TakeCrew(ref FireResponseState s, EntityRepository world, Entity engine)
        {
            if (s.CrewCount > 0 || s.EngineWorking != 0 || !world.IsAlive(engine) || !world.HasComponent<PassengerBuffer>(engine)) return;
            ref readonly var buf = ref world.GetComponentRO<PassengerBuffer>(engine);
            for (int i = 0; i < PassengerBuffer.Capacity && s.CrewCount < FirefightBehavior.MaxCrew; i++)
            {
                var man = buf.Passengers[i];
                if (man.IsNull || !world.IsAlive(man) || !Embarkation.IsPersonCarrier(world, man) || IncidentScene.IsDriver(world, engine, man)) continue;
                long packed = (long)man.PackedValue;
                switch (s.CrewCount++) { case 0: s.Crew0 = packed; break; case 1: s.Crew1 = packed; break; case 2: s.Crew2 = packed; break; default: s.Crew3 = packed; break; }
            }
        }

        private static long CrewAt(in FireResponseState s, int i) => i switch { 0 => s.Crew0, 1 => s.Crew1, 2 => s.Crew2, _ => s.Crew3 };

        /// <summary>Alive, out of the engine, his arms free.</summary>
        private static bool FreeAndOut(EntityRepository world, Entity man)
            => world.IsAlive(man) && Fdp.Toolkit.Combat.CombatLife.IsAlive(world, man) && !world.HasComponent<IsEmbarkedTag>(man)
               && !(world.HasComponent<PassengerBuffer>(man) && world.GetComponentRO<PassengerBuffer>(man).Count > 0);

        /// <summary>
        /// ⭐ The <c>CarryCasualty</c> order json. ⚠ SERIALISED FROM THE REAL DTO, exactly as <c>SquadManeuverRunner:793</c> does it — ⛔ a first build
        /// hand-wrote the json with a bare integer for <c>casualty</c>, but that field is an <c>EntityLink</c>, so the order named nobody and the
        /// crewman never took it up (📌 ir-fire-rescue: the engine was correctly held back, and no firefighter ever went in).
        /// </summary>
        public static string CarryJson(EntityRepository world, Entity casualty, Vector3 ccs)
            => System.Text.Json.JsonSerializer.Serialize(new Hrot.Map.Definitions.Behavior.CarryCasualtyParamsJsonDto
            {
                Casualty = Fdp.Toolkit.Replication.EntityRef.Of(world, casualty), X = ccs.X, Y = ccs.Y,
            }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);

        /// <summary>⭐ <c>CE-13374</c> — a casualty this much over the firefighter's own ground is upstairs (m).</summary>
        public const float UpstairsM = 2f;

        /// <summary>⭐ <c>CE-13374</c> — the <c>LadderRescue</c> order json, from the real DTO.</summary>
        public static string LadderJson(EntityRepository world, Entity casualty, Vector3 ccs)
            => System.Text.Json.JsonSerializer.Serialize(new Hrot.Map.Definitions.Behavior.LadderRescueParamsJsonDto
            {
                Casualty = Fdp.Toolkit.Replication.EntityRef.Of(world, casualty), X = ccs.X, Y = ccs.Y,
            }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);

        /// <summary>⭐ How long an ordered <c>Firefight</c> may last before it gives up — a SAFETY CAP, not the expected length: the behaviour ends on
        /// its own as soon as no fire is left (<c>PrioritySpot</c> finds nothing). ⭐ <c>StandOff</c> is `SP-4` / `R-4459`'s hazard margin: the engine
        /// stops 15 m short of the burning house, never on top of it.</summary>
        public const float FirefightSeconds = 3600f, FirefightStandOffMetres = 15f;

        /// <summary>
        /// ⭐⭐ The <c>Firefight</c> order json: the burning house, how far its fire counts, HOW LONG, and HOW FAR SHORT to stop.
        /// <para>⛔⛔⛔ <c>CE-13350</c> (`2026-12-30`) — A FIRST BUILD HAND-WROTE THIS JSON as <c>"Target":[x,y,z]</c>. 📐 <c>Target</c> is a
        /// <see cref="Fdp.Toolkit.Replication.PointLink"/>, NOT an array ⇒ it never bound, the engine fought a fire at THE ORIGIN,
        /// <c>PrioritySpot</c> found nothing there, and <c>FirefightBehavior</c> returned <c>Success</c> and RELEASED the monitor — so the engine
        /// stood in reach, its task reading <c>Firefight</c>, and NEVER FIRED A DROP (`ir-blast-fire`'s <c>WeaponAmmo.Ammo0</c> row, DECISIONS_Ship §4a).
        /// ⇒ 🔒 **SERIALISE THE DTO, NEVER HAND-WRITE THE JSON** — the SECOND time this exact shape bit this file (<c>CarryJson</c> passed a bare int
        /// where an <c>EntityLink</c> was wanted). The working precedent is <c>SupportCommandBehavior:260</c>.</para>
        /// ⚠ The tell was <c>ir-blast-fire</c>: the engine ordered, in reach, and <c>WeaponAmmo.Ammo0</c> never falling (DECISIONS_Ship §4a).
        /// </summary>
        public static string FirefightJson(Vector3 scene, float searchMetres)
            => System.Text.Json.JsonSerializer.Serialize(new Hrot.Map.Definitions.Behavior.FirefightParamsJsonDto
            {
                Target = new Fdp.Toolkit.Replication.PointLink(new Fdp.Core.WorldPoint(scene.X, scene.Y, scene.Z)),
                SearchMetres = searchMetres,
                StandOffMetres = FirefightStandOffMetres,
                Seconds = FirefightSeconds,
            }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
    }
}
