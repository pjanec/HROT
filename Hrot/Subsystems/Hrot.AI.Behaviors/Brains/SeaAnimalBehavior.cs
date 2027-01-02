using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Animals;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Diagnostics;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Determinism;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb.Domain;
using Fhsm.Compiler;
using Fhsm.Compiler.Graph;
using Fhsm.Kernel.Attributes;
using Hrot.Map.Definitions.Behavior;
using Hrot.MuscleCharacter.Animation.Components;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-13481</c> (📄 docs/designs/animals/DESIGN_Sea_Animals.md SA-3…SA-6) — <c>SeaAnimalHsm</c>, the one brain of an animal in the water; the species is data (its TKB type).
    /// <b>A dolphin</b> travels in leaps (<b>Porpoise</b>), joins a boat under way and rides its bow (<b>BowRide</b>), and comes to look at a swimmer or a boat that lies still (<b>Curious</b>).
    /// <b>A shark</b> cruises with its fin out (<b>Cruise</b>), circles a still boat, tightening (<b>Circle</b>), and goes for a swimmer: from behind and below (<b>Stalk</b>), a fast last run and the bite (<b>Lunge</b>), and away
    /// (<b>Retreat</b>). ⭐ Every choice is drawn from who it is and the sim time (<see cref="SimRng"/>). It looks round twice a second, moves through the one move order, and writes only itself; the body's swimming, leaping and keeping clear of
    /// the shore and of hulls are the muscle's (<see cref="SeaAnimalMotionModel"/>).
    /// </summary>
    public static class SeaAnimalBehavior
    {
        public const float DolphinTravelMps = 4f, SharkTravelMps = 1.8f, DefaultRangeM = 120f, DefaultNoticeM = 70f, DefaultAttackChance = 0.5f;
        /// <summary>It looks round this often, and corrects its course this often (s).</summary>
        public const float LookSeconds = 0.5f, SteerSeconds = 0.2f;
        /// <summary>One leg of its way (s).</summary>
        public const float LegSeconds = 40f;
        /// <summary>A boat this fast is under way, this slow lies still (m/s).</summary>
        public const float UnderWayMps = 2.5f, LiesStillMps = 1f;
        /// <summary>The bow ride: how long (s), how far off the bow (m), and the pause before the next one (s).</summary>
        public const float RideMinSeconds = 28f, RideMaxSeconds = 45f, BowOffM = 1.8f, RideAgainSeconds = 90f;
        /// <summary>The look at somebody: how long (s), how wide (m), and the pause before the next one (s); it comes up for air this often (s).</summary>
        public const float CuriousMinSeconds = 25f, CuriousMaxSeconds = 40f, CuriousRadiusM = 5f, CuriousAgainSeconds = 90f, BreathSeconds = 20f;
        /// <summary>Round a boat: from this far in to this far (m), in this long (s); and the pause before the next time (s).</summary>
        public const float CircleFromM = 18f, CircleToM = 11f, CircleSeconds = 110f, CircleAgainSeconds = 120f;
        /// <summary>After a swimmer: it dives this near him (m), this deep (m); comes up behind him this far back (m); runs at him from this near (m) at this speed (m/s).</summary>
        public const float DiveWithinM = 28f, StalkDepthM = 3f, BehindM = 9f, LungeFromM = 12f, LungeMps = 9f;
        /// <summary>The bite: its reach (m), the damage, the stagger (s).</summary>
        public const float BiteReachM = 1.5f, BiteDamage = 35f, BiteStaggerSeconds = 0.5f;
        /// <summary>Away after it: this far (m), at this speed (m/s); and this long before it may come back (s, drawn between the two).</summary>
        public const float AwayM = 45f, AwayMps = 5f, BackMinSeconds = 40f, BackMaxSeconds = 120f;
        /// <summary>How deep it swims: a dolphin on its way, a shark with its fin out (m, its middle under the water).</summary>
        public const float DolphinDepthM = 0.7f, FinDepthM = 0.5f;

        [StructLayout(LayoutKind.Sequential)]
        public struct SeaParams
        {
            public float RangeM, TravelMps, NoticeM, AttackChance;
            public byte Shark, Quiet;
        }

        /// <summary>What it is at: the state it wants next, whom it is about, its clocks.</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct SeaState
        {
            public AnimalMode Wants;
            public byte Started, Bitten;
            public Entity Who;
            public Vector3 Home;
            public SimInstant NextLookAt, NextSteerAt, Since, Until, RideAgainAt, LookAgainAt, CircleAgainAt, HuntAgainAt;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct SeaBlackboard
        {
            public SeaParams Params;
            public SeaState Sea;
        }

        [BehaviorResolver(BehaviorNames.SeaAnimalHsm)]
        public static void Resolve(in SeaAnimalParamsJsonDto authored, ref SeaBlackboard block, EntityRepository world, Entity self)
        {
            bool shark = AnimalSpeciesOf.TryOf(world, self, out var species) && species == AnimalSpecies.Shark;
            block = new SeaBlackboard
            {
                Params = new SeaParams
                {
                    Shark = (byte)(shark ? 1 : 0), Quiet = authored.Quiet,
                    RangeM = authored.RangeM > 0f ? authored.RangeM : DefaultRangeM,
                    TravelMps = authored.TravelSpeed > 0f ? authored.TravelSpeed : shark ? SharkTravelMps : DolphinTravelMps,
                    NoticeM = authored.NoticeM > 0f ? authored.NoticeM : DefaultNoticeM,
                    AttackChance = authored.AttackChance != 0f ? MathF.Max(0f, authored.AttackChance) : DefaultAttackChance,
                },
            };
        }

        /// <summary>Its way ⇄ whatever caught its eye; down ⇒ Casualty from every state.</summary>
        [Behavior(BehaviorNames.SeaAnimalHsm, Classes = new[] { "SeaAnimal" }, Params = typeof(SeaAnimalParamsJsonDto), Categories = BehaviorCategory.Civilian)]
        [HsmDefinition(BehaviorNames.SeaAnimalHsm, Curated = true, Group = "Library/Animals", ParamsType = typeof(SeaBlackboard))]
        public static StateMachineGraph BuildSeaAnimalMachine()
        {
            var builder = new HsmBuilder("SeaAnimalHsm_HSM");
            var cruise = builder.State("Cruise").Initial().Activity<SeaBlackboard, SeaParams, SeaState>(bb => bb.Params, bb => bb.Sea, Cruise);
            var porpoise = builder.State("Porpoise").Activity<SeaBlackboard, SeaParams, SeaState>(bb => bb.Params, bb => bb.Sea, Porpoise);
            var ride = builder.State("BowRide").Activity<SeaBlackboard, SeaParams, SeaState>(bb => bb.Params, bb => bb.Sea, BowRide);
            var curious = builder.State("Curious").Activity<SeaBlackboard, SeaParams, SeaState>(bb => bb.Params, bb => bb.Sea, Curious);
            var circle = builder.State("Circle").Activity<SeaBlackboard, SeaParams, SeaState>(bb => bb.Params, bb => bb.Sea, Circle);
            var stalk = builder.State("Stalk").Activity<SeaBlackboard, SeaParams, SeaState>(bb => bb.Params, bb => bb.Sea, Stalk);
            var lunge = builder.State("Lunge").Activity<SeaBlackboard, SeaParams, SeaState>(bb => bb.Params, bb => bb.Sea, Lunge);
            var retreat = builder.State("Retreat").Activity<SeaBlackboard, SeaParams, SeaState>(bb => bb.Params, bb => bb.Sea, Retreat);
            builder.State("Casualty").Activity<SeaBlackboard, SeaParams, SeaState>(bb => bb.Params, bb => bb.Sea, Casualty);

            foreach (var s in new[] { cruise, porpoise, ride, curious, circle, stalk, lunge, retreat })
                s.On(0).GoTo("Casualty").Guard<SeaBlackboard, SeaParams, SeaState>(bb => bb.Params, bb => bb.Sea, Down).Polled().Priority(2);
            foreach (var s in new[] { porpoise, ride, curious, circle, stalk, lunge, retreat })
                s.On(0).GoTo("Cruise").Guard<SeaBlackboard, SeaParams, SeaState>(bb => bb.Params, bb => bb.Sea, WantsItsWay).Polled();
            cruise.On(0).GoTo("Porpoise").Guard<SeaBlackboard, SeaParams, SeaState>(bb => bb.Params, bb => bb.Sea, WantsToLeap).Polled();
            foreach (var s in new[] { cruise, porpoise })
            {
                s.On(0).GoTo("BowRide").Guard<SeaBlackboard, SeaParams, SeaState>(bb => bb.Params, bb => bb.Sea, WantsToRide).Polled();
                s.On(0).GoTo("Curious").Guard<SeaBlackboard, SeaParams, SeaState>(bb => bb.Params, bb => bb.Sea, WantsALook).Polled();
            }
            cruise.On(0).GoTo("Circle").Guard<SeaBlackboard, SeaParams, SeaState>(bb => bb.Params, bb => bb.Sea, WantsToCircle).Polled();
            foreach (var s in new[] { cruise, circle }) s.On(0).GoTo("Stalk").Guard<SeaBlackboard, SeaParams, SeaState>(bb => bb.Params, bb => bb.Sea, WantsHim).Polled();
            stalk.On(0).GoTo("Lunge").Guard<SeaBlackboard, SeaParams, SeaState>(bb => bb.Params, bb => bb.Sea, WantsToLunge).Polled();
            lunge.On(0).GoTo("Retreat").Guard<SeaBlackboard, SeaParams, SeaState>(bb => bb.Params, bb => bb.Sea, WantsAway).Polled();
            return builder.Build();
        }

        // ── its way ────────────────────────────────────────────────────────────

        /// <summary>On its way, quietly: a shark with its fin out, a dolphin that does not leap.</summary>
        [SharedAiAction]
        public static NodeStatus Cruise(ref SeaParams p, ref SeaState ws, Entity self, EntityRepository world) => OnItsWay(ref p, ref ws, self, world, AnimalMode.Calm);

        /// <summary>⭐ SA-3 — on its way in leaps (the leap is the muscle's, <see cref="PodLeap"/>).</summary>
        [SharedAiAction]
        public static NodeStatus Porpoise(ref SeaParams p, ref SeaState ws, Entity self, EntityRepository world) => OnItsWay(ref p, ref ws, self, world, AnimalMode.Porpoise);

        private static NodeStatus OnItsWay(ref SeaParams p, ref SeaState ws, Entity self, EntityRepository world, AnimalMode mode)
        {
            double now = world.SimulationTime;
            Enter(ref ws, self, world, mode, now);
            SetDangerous(world, self, false);
            LookRound(ref p, ref ws, self, world, now);
            if (now < (double)ws.NextSteerAt) return NodeStatus.Running;
            ws.NextSteerAt = (SimInstant)(now + 1.0);
            Swim(world, self, NextPoint(world, in p, in ws, Here(world, self), now), p.Shark != 0 ? FinDepthM : DolphinDepthM, p.TravelMps, 1f);
            return NodeStatus.Running;
        }

        /// <summary>
        /// ⭐ The point it heads for now: round its home, one leg after another by the clock alone. ⭐ The same turns for every animal at the same time, each round its OWN home: a pod placed together travels together, every one keeping its place,
        /// with nobody leading (and nobody to lose). A leg that would take it into the shallows is turned until it does not.
        /// </summary>
        private static Vector3 NextPoint(EntityRepository world, in SeaParams p, in SeaState ws, Vector3 here, double now)
        {
            long leg = (long)Math.Floor(now / LegSeconds);
            var rng = SimRng.FromSim(p.Shark != 0 ? 0x5A : 0xD0, 0x13481, leg);
            float a = rng.NextSingle() * MathF.Tau, r = p.RangeM * (0.6f + 0.4f * rng.NextSingle());
            for (int i = 0; i < 12; i++, a += MathF.PI / 6f)
            {
                var at = ws.Home + new Vector3(MathF.Cos(a), MathF.Sin(a), 0f) * r;
                if (DeepEnough(world, at) && DeepEnough(world, (at + ws.Home) * 0.5f)) return at;
            }
            return ws.Home;
        }

        // ── the dolphin ────────────────────────────────────────────────────────

        /// <summary>⭐ SA-3 — at the bow of a boat under way, at its speed, a while; then it peels off.</summary>
        [SharedAiAction]
        public static NodeStatus BowRide(ref SeaParams p, ref SeaState ws, Entity self, EntityRepository world)
        {
            double now = world.SimulationTime;
            if (Enter(ref ws, self, world, AnimalMode.BowRide, now)) ws.Until = default;
            if (!Boat(world, ws.Who, out var at, out var v, out var axis, out float half, out float beam) || v.Length() < UnderWayMps * 0.7f || ws.Until > 0 && now >= (double)ws.Until || now - (double)ws.Since > 90.0)
            {
                ws.RideAgainAt = (SimInstant)(now + RideAgainSeconds);
                ws.Wants = AnimalMode.Calm;
                return NodeStatus.Running;
            }
            if (now < (double)ws.NextSteerAt) return NodeStatus.Running;
            ws.NextSteerAt = (SimInstant)(now + SteerSeconds);
            int place = PlaceOf(world, self);
            var left = new Vector2(-axis.Y, axis.X);
            var station = at + axis * (half + BowOffM + (place & 1)) + left * (((place & 2) != 0 ? 1f : -1f) * (beam * 0.35f + 0.5f * (place & 1)));
            var me = Here(world, self);
            var off = station - new Vector2(me.X, me.Y);
            if (ws.Until == 0 && off.Length() < 4f) ws.Until = (SimInstant)(now + Draw(self, now, 1, RideMinSeconds, RideMaxSeconds));   // ⭐ the ride is counted from when it is there
            float behind = Vector2.Dot(off, axis);
            var to = station + axis * MathF.Max(5f, v.Length());   // ⭐ it aims ahead of its place, so it holds it on the boat's own course
            Swim(world, self, new Vector3(to, me.Z), DolphinDepthM, Math.Clamp(v.Length() + behind * 0.8f, 1f, 10f), 0.5f);
            return NodeStatus.Running;
        }

        /// <summary>⭐ SA-3 — round a swimmer, or a boat that lies still, a few metres off; up for air now and then.</summary>
        [SharedAiAction]
        public static NodeStatus Curious(ref SeaParams p, ref SeaState ws, Entity self, EntityRepository world)
        {
            double now = world.SimulationTime;
            if (Enter(ref ws, self, world, AnimalMode.Curious, now)) ws.Until = (SimInstant)(now + Draw(self, now, 2, CuriousMinSeconds, CuriousMaxSeconds) + 15f);
            float reach = 0f;
            if (!Swimmer(world, ws.Who, out var at))
            {
                if (!Boat(world, ws.Who, out at, out var v, out _, out reach, out _) || v.Length() > UnderWayMps) ws.Until = (SimInstant)now;
            }
            if (now >= (double)ws.Until) { ws.LookAgainAt = (SimInstant)(now + CuriousAgainSeconds); ws.Wants = AnimalMode.Calm; return NodeStatus.Running; }
            if (now < (double)ws.NextSteerAt) return NodeStatus.Running;
            ws.NextSteerAt = (SimInstant)(now + SteerSeconds);
            float breath = (float)((now + PlaceOf(world, self) * 3.1) % BreathSeconds);
            Round(world, self, at, CuriousRadiusM + reach + (PlaceOf(world, self) % 3), 2f, breath < 2.5f ? 0f : DolphinDepthM);
            return NodeStatus.Running;
        }

        // ── the shark ──────────────────────────────────────────────────────────

        /// <summary>⭐ SA-4 — round a boat that lies still, its fin out, slowly tightening.</summary>
        [SharedAiAction]
        public static NodeStatus Circle(ref SeaParams p, ref SeaState ws, Entity self, EntityRepository world)
        {
            double now = world.SimulationTime;
            Enter(ref ws, self, world, AnimalMode.Circling, now);
            SetDangerous(world, self, false);
            float t = (float)((now - (double)ws.Since) / CircleSeconds);
            if (!Boat(world, ws.Who, out var at, out var v, out _, out _, out _) || v.Length() > UnderWayMps || t > 1f)
            {
                ws.CircleAgainAt = (SimInstant)(now + CircleAgainSeconds);
                ws.Wants = AnimalMode.Calm;
                return NodeStatus.Running;
            }
            LookRound(ref p, ref ws, self, world, now);   // somebody in the water is more to it
            if (now < (double)ws.NextSteerAt) return NodeStatus.Running;
            ws.NextSteerAt = (SimInstant)(now + SteerSeconds);
            Round(world, self, at, CircleFromM + (CircleToM - CircleFromM) * t, 2.2f, FinDepthM);
            return NodeStatus.Running;
        }

        /// <summary>⭐ SA-4 — after a swimmer: its fin out until it is near, then under, and up behind him.</summary>
        [SharedAiAction]
        public static NodeStatus Stalk(ref SeaParams p, ref SeaState ws, Entity self, EntityRepository world)
        {
            double now = world.SimulationTime;
            if (Enter(ref ws, self, world, AnimalMode.Stalking, now)) ws.Bitten = 0;
            SetDangerous(world, self, true);
            if (!Swimmer(world, ws.Who, out var at) || now - (double)ws.Since > 90.0) { GiveUp(ref ws, self, now); return NodeStatus.Running; }
            if (now < (double)ws.NextSteerAt) return NodeStatus.Running;
            ws.NextSteerAt = (SimInstant)(now + SteerSeconds);
            var me = Here(world, self);
            var from = new Vector2(me.X, me.Y) - at;
            var f3 = Vector3.Transform(Vector3.UnitX, world.GetComponentRO<SimTransform>(ws.Who).Rotation);
            var facing = new Vector2(f3.X, f3.Y);
            facing = facing.LengthSquared() > 1e-4f ? Vector2.Normalize(facing) : Vector2.UnitX;
            float d = from.Length();
            bool behind = d > 1e-3f && Vector2.Dot(from / d, facing) < -0.35f;   // ⭐ out of the 220° a man sees
            var nose3 = Vector3.Transform(Vector3.UnitX, world.GetComponentRO<SimTransform>(self).Rotation);
            bool linedUp = d > 1e-3f && Vector2.Dot(new Vector2(nose3.X, nose3.Y), -from / d) > 0.93f;   // ⭐ its nose on him: ⛔ run from any heading it swept past him and turned up before his eyes
            if (d <= LungeFromM && behind && linedUp) { ws.Wants = AnimalMode.Lunge; return NodeStatus.Running; }
            // ⭐ round him, never through his sight: while it is before him it makes for his side first
            var goal = behind && d <= BehindM * 1.7f ? at : at - facing * BehindM;   // behind him: it turns on him
            if (!behind && d < BehindM * 3f)
            {
                var side = new Vector2(-facing.Y, facing.X);
                goal = at + side * (Vector2.Dot(from, side) >= 0f ? 14f : -14f) - facing * 4f;
            }
            Swim(world, self, new Vector3(goal, me.Z), d > DiveWithinM ? FinDepthM : StalkDepthM, 3.2f, 1f);
            return NodeStatus.Running;
        }

        /// <summary>⭐ SA-4 — the last run, and the bite (<see cref="Melee.Strike"/>, as the dog's).</summary>
        [SharedAiAction]
        public static NodeStatus Lunge(ref SeaParams p, ref SeaState ws, Entity self, EntityRepository world)
        {
            double now = world.SimulationTime;
            Enter(ref ws, self, world, AnimalMode.Lunge, now);
            SetDangerous(world, self, true);
            if (ws.Bitten == 0 && Swimmer(world, ws.Who, out _) && Melee.InReach(world, self, ws.Who, BiteReachM)
                && Melee.Strike(world, self, ws.Who, BiteDamage, BiteStaggerSeconds, MeleeWeapon.MeleeBite, BiteReachM)) ws.Bitten = 1;
            if (ws.Bitten != 0 || !Swimmer(world, ws.Who, out var at) || now - (double)ws.Since > 6.0) { ws.Wants = AnimalMode.Retreat; return NodeStatus.Running; }
            if (now < (double)ws.NextSteerAt) return NodeStatus.Running;
            ws.NextSteerAt = (SimInstant)(now + 0.1);
            Swim(world, self, new Vector3(at, 0f), 0.4f, LungeMps, 0.3f);
            return NodeStatus.Running;
        }

        /// <summary>⭐ SA-4 — away from there and down; whether it comes back is drawn.</summary>
        [SharedAiAction]
        public static NodeStatus Retreat(ref SeaParams p, ref SeaState ws, Entity self, EntityRepository world)
        {
            double now = world.SimulationTime;
            Enter(ref ws, self, world, AnimalMode.Retreat, now);
            SetDangerous(world, self, true);
            var me = Here(world, self);
            var from = world.IsAlive(ws.Who) && world.HasComponent<SimTransform>(ws.Who) ? (Vector3)world.GetComponentRO<SimTransform>(ws.Who).Position : ws.Home;
            var away = new Vector2(me.X - from.X, me.Y - from.Y);
            if (away.Length() > AwayM || now - (double)ws.Since > 25.0) { GiveUp(ref ws, self, now); return NodeStatus.Running; }
            if (now < (double)ws.NextSteerAt) return NodeStatus.Running;
            ws.NextSteerAt = (SimInstant)(now + 0.5);
            // ⭐ out to sea: on past him, or the way it came, whichever is deep
            var f3 = Vector3.Transform(Vector3.UnitX, world.GetComponentRO<SimTransform>(self).Rotation);
            float a = away.Length() > 4f ? MathF.Atan2(away.Y, away.X) : MathF.Atan2(f3.Y, f3.X);
            var to = me;
            for (int i = 0; i < 12; i++)
            {
                float b = a + ((i & 1) == 0 ? 1f : -1f) * ((i + 1) / 2) * (MathF.PI / 6f);
                to = me + new Vector3(MathF.Cos(b), MathF.Sin(b), 0f) * 30f;
                if (DeepEnough(world, to)) break;
            }
            Swim(world, self, to, StalkDepthM, AwayMps, 1f);
            return NodeStatus.Running;
        }

        /// <summary>Down: it does nothing more; the water carries it up (the muscle).</summary>
        [SharedAiAction]
        public static NodeStatus Casualty(ref SeaParams p, ref SeaState ws, Entity self, EntityRepository world)
        {
            SetDangerous(world, self, false);
            LocomotionMoveTo.Stop(world, self);
            return NodeStatus.Running;
        }

        // ── guards: what it wants (decided by its states) ───────────────────────

        [SharedAiCondition] public static bool Down(ref SeaParams p, ref SeaState ws, Entity self, EntityRepository world) => !Injury.IsInTheFight(world, self);
        [SharedAiCondition] public static bool WantsItsWay(ref SeaParams p, ref SeaState ws, Entity self, EntityRepository world) => ws.Wants == AnimalMode.Calm;
        [SharedAiCondition] public static bool WantsToLeap(ref SeaParams p, ref SeaState ws, Entity self, EntityRepository world) => ws.Wants == AnimalMode.Porpoise;
        [SharedAiCondition] public static bool WantsToRide(ref SeaParams p, ref SeaState ws, Entity self, EntityRepository world) => ws.Wants == AnimalMode.BowRide;
        [SharedAiCondition] public static bool WantsALook(ref SeaParams p, ref SeaState ws, Entity self, EntityRepository world) => ws.Wants == AnimalMode.Curious;
        [SharedAiCondition] public static bool WantsToCircle(ref SeaParams p, ref SeaState ws, Entity self, EntityRepository world) => ws.Wants == AnimalMode.Circling;
        [SharedAiCondition] public static bool WantsHim(ref SeaParams p, ref SeaState ws, Entity self, EntityRepository world) => ws.Wants == AnimalMode.Stalking;
        [SharedAiCondition] public static bool WantsToLunge(ref SeaParams p, ref SeaState ws, Entity self, EntityRepository world) => ws.Wants == AnimalMode.Lunge;
        [SharedAiCondition] public static bool WantsAway(ref SeaParams p, ref SeaState ws, Entity self, EntityRepository world) => ws.Wants == AnimalMode.Retreat;

        // ── what it sees ───────────────────────────────────────────────────────

        [ThreadStatic] private static EntityQuery? t_boats, t_people;
        [ThreadStatic] private static EntityRepository? t_of;

        /// <summary>Twice a second: a boat to ride or to circle, somebody in the water. Sets what it wants.</summary>
        private static void LookRound(ref SeaParams p, ref SeaState ws, Entity self, EntityRepository world, double now)
        {
            if (now < (double)ws.NextLookAt) return;
            ws.NextLookAt = (SimInstant)(now + LookSeconds);
            if (!ReferenceEquals(t_of, world) || t_boats == null)
            {
                t_boats = world.Query().With<Locomotion>().With<SimTransform>().Build();
                t_people = world.IsComponentTypeRegistered<StanceStatus>() ? world.Query().With<StanceStatus>().With<SimTransform>().Build() : null;
                t_of = world;
            }
            var me = Here(world, self);
            bool shark = p.Shark != 0;
            if (shark ? now >= (double)ws.HuntAgainAt : now >= (double)ws.LookAgainAt)
            {
                var who = Nearest(world, me, p.NoticeM, swimmers: true, 0f, float.MaxValue);
                // ⭐ a shark goes for him or it does not: drawn once a minute, for this shark and this man
                if (!who.IsNull && (!shark || SimRng.FromSim((int)self.Index * 31 + (int)who.Index, 0x5AAC, (long)(now / 60.0)).NextSingle() < p.AttackChance))
                { ws.Who = who; ws.Wants = shark ? AnimalMode.Stalking : AnimalMode.Curious; return; }
            }
            if (!shark && now >= (double)ws.RideAgainAt)
            {
                var boat = Nearest(world, me, p.NoticeM, swimmers: false, UnderWayMps, 9f);
                if (!boat.IsNull) { ws.Who = boat; ws.Wants = AnimalMode.BowRide; return; }
            }
            if (ws.Wants == AnimalMode.Circling) return;
            if (shark ? now >= (double)ws.CircleAgainAt : now >= (double)ws.LookAgainAt)
            {
                var boat = Nearest(world, me, p.NoticeM, swimmers: false, 0f, LiesStillMps);
                if (!boat.IsNull) { ws.Who = boat; ws.Wants = shark ? AnimalMode.Circling : AnimalMode.Curious; return; }
            }
            ws.Wants = shark || p.Quiet != 0 ? AnimalMode.Calm : AnimalMode.Porpoise;
        }

        private static Entity Nearest(EntityRepository world, Vector3 me, float within, bool swimmers, float slowest, float fastest)
        {
            var best = Entity.Null; float bestD = within * within;
            var query = swimmers ? t_people : t_boats;
            if (query == null) return best;
            foreach (var e in query)
            {
                var at = world.GetComponentRO<SimTransform>(e).Position.AsVector3;
                float dx = at.X - me.X, dy = at.Y - me.Y, d = dx * dx + dy * dy;
                if (d >= bestD) continue;
                if (swimmers ? !Swimmer(world, e, out _) : !Boat(world, e, out _, out var v, out _, out _, out _) || v.Length() < slowest || v.Length() > fastest) continue;
                bestD = d; best = e;
            }
            return best;
        }

        /// <summary>Somebody alive, in the water, swimming (on nobody's deck).</summary>
        private static bool Swimmer(EntityRepository world, Entity who, out Vector2 at)
        {
            at = default;
            if (who.IsNull || !world.IsAlive(who) || !world.HasComponent<SimTransform>(who) || !Fdp.Toolkit.Terrain.Swim.IsSwimming(world, who)) return false;
            if (world.IsComponentTypeRegistered<Health>() && world.HasComponent<Health>(who) && world.GetComponentRO<Health>(who).Current <= 0f) return false;
            var p = world.GetComponentRO<SimTransform>(who).Position;
            at = new Vector2(p.X, p.Y);
            return true;
        }

        /// <summary>A vessel on the water: where, how fast, which way its bow points, half its length and its beam.</summary>
        private static bool Boat(EntityRepository world, Entity who, out Vector2 at, out Vector2 v, out Vector2 axis, out float half, out float beam)
        {
            at = v = axis = default; half = beam = 0f;
            if (who.IsNull || !world.IsAlive(who) || !world.HasComponent<SimTransform>(who) || Locomotions.Of(world, who) != LocomotionClass.Surface) return false;
            ref readonly var t = ref world.GetComponentRO<SimTransform>(who);
            at = new Vector2(t.Position.X, t.Position.Y);
            if (Fdp.Toolkit.Replication.ReplicatedMotion.Of(world, who, out _, out var v3)) v = new Vector2(v3.X, v3.Y);
            var f = Vector3.Transform(Vector3.UnitX, t.Rotation);
            axis = f.X * f.X + f.Y * f.Y > 1e-6f ? Vector2.Normalize(new Vector2(f.X, f.Y)) : Vector2.UnitX;
            Fdp.Toolkit.Diagnostics.Gizmos.EntityFootprint.Dimensions(world, who, out float length, out beam);
            half = length * 0.5f;
            return true;
        }

        // ── its body ───────────────────────────────────────────────────────────

        /// <summary>The first tick of a state: its mode for every node to see, its clock. True then.</summary>
        private static bool Enter(ref SeaState ws, Entity self, EntityRepository world, AnimalMode mode, double now)
        {
            if (ws.Started == 0) { ws.Home = Here(world, self); ws.Started = 1; }
            bool first = !world.IsComponentTypeRegistered<AnimalState>() || !world.HasComponent<AnimalState>(self) || world.GetComponentRO<AnimalState>(self).Mode != mode;
            if (!first && ws.Since != 0) return false;
            if (first && world.IsComponentTypeRegistered<AnimalState>() && world.HasComponent<AnimalState>(self)) world.GetComponentRW<AnimalState>(self).Mode = mode;
            ws.Since = (SimInstant)Math.Max(now, 1e-6);
            ws.NextSteerAt = default;
            ws.Wants = mode;
            return true;
        }

        private static void GiveUp(ref SeaState ws, Entity self, double now)
        {
            ws.HuntAgainAt = (SimInstant)(now + Draw(self, now, 3, BackMinSeconds, BackMaxSeconds));
            ws.Wants = AnimalMode.Calm;
        }

        /// <summary>On round a point, <paramref name="radius"/> m off it, whichever way round it is already going.</summary>
        private static void Round(EntityRepository world, Entity self, Vector2 about, float radius, float speed, float depth)
        {
            var me = Here(world, self);
            var from = new Vector2(me.X, me.Y) - about;
            var f3 = Vector3.Transform(Vector3.UnitX, world.GetComponentRO<SimTransform>(self).Rotation);
            float turn = from.X * f3.Y - from.Y * f3.X >= 0f ? 1f : -1f, d = from.Length();
            float ahead = Math.Clamp(5f / radius, 0.3f, 0.9f), a = MathF.Atan2(from.Y, from.X) + turn * ahead;
            var to = about + new Vector2(MathF.Cos(a), MathF.Sin(a)) * radius;
            Swim(world, self, new Vector3(to, me.Z), depth, d > radius * 2f ? MathF.Max(speed, 4f) : speed, 0.5f);
        }

        /// <summary>The one move order: to a point, at a depth under the still water there.</summary>
        private static void Swim(EntityRepository world, Entity self, Vector3 to, float depth, float speed, float arrival)
        {
            float level = 0f;
            if (world.HasSingletonManaged<TerrainWorld>() && world.GetSingletonManaged<TerrainWorld>() is { } terrain)
            {
                level = TerrainWater.Of(terrain).LevelAt(terrain, new Vector2(to.X, to.Y));
                if (float.IsNaN(level)) level = 0f;
            }
            LocomotionMoveTo.Issue(world, self, new Vector3(to.X, to.Y, level - depth), speed, arrival, MoveGait.Keep, source: MoveSource.Wander);
        }

        private static bool DeepEnough(EntityRepository world, Vector3 at)
            => !world.HasSingletonManaged<TerrainWorld>() || world.GetSingletonManaged<TerrainWorld>() is not { } terrain
               || TerrainWater.Of(terrain).DepthAt(terrain, new Vector2(at.X, at.Y)) >= SeaAnimalMotionModel.MinWaterM + 0.9f;

        private static Vector3 Here(EntityRepository world, Entity self) => world.HasComponent<SimTransform>(self) ? (Vector3)world.GetComponentRO<SimTransform>(self).Position : Vector3.Zero;

        /// <summary>Its place among the others (who it is on every node).</summary>
        private static int PlaceOf(EntityRepository world, Entity self)
            => world.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.NetworkIdentity>() && world.HasComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>(self)
                ? (int)(world.GetComponentRO<Fdp.Toolkit.Replication.Components.NetworkIdentity>(self).Value & 0xFF) : (int)(self.Index & 0xFF);

        private static float Draw(Entity self, double now, int salt, float min, float max) => min + SimRng.FromSim((int)self.Index, 0x13481 + salt, (float)now).NextSingle() * (max - min);

        /// <summary>⭐ SA-5 — marked DANGEROUS while it is after somebody: those who see it flee, and it may be shot (the dog's own flag, AR-6).</summary>
        private static void SetDangerous(EntityRepository world, Entity self, bool on)
        {
            if (!world.IsComponentTypeRegistered<AnimalState>() || !world.HasComponent<AnimalState>(self)) return;
            var f = world.GetComponentRO<AnimalState>(self).Flags;
            var n = on ? f | AnimalFlags.Dangerous : f & ~AnimalFlags.Dangerous;
            if (n != f) world.GetComponentRW<AnimalState>(self).Flags = n;
        }
    }
}
