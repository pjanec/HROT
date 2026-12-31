using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Diagnostics;
using Fdp.Toolkit.Civilians;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Determinism;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-13378</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §13) — <c>StreetFight</c>: a man quarrels with another and comes to blows with him. They walk up to
    /// each other, argue with their fists raised, hit each other with breathers in between, and it ends when he has had enough, when it has gone on too long, or when the police
    /// tell them to stop (<see cref="UtteranceKind.Warning"/>): then he walks away, unless he is the stubborn one, who stays with his fists up.
    /// <para>⭐ Each of the two men has the order, naming the other. ⭐ He writes only himself; a blow is an event.</para>
    /// </summary>
    public static class StreetFightBehavior
    {
        /// <summary>How near they stand to argue and to strike (m, centre to centre; <see cref="Melee.ReachMetres"/> is 1.5).</summary>
        public const float FaceToFaceM = 1.2f;
        /// <summary>A blow in a street fight: health, and how long every <see cref="KnockdownEvery"/>th one knocks the other down (s).</summary>
        public const float BlowDamage = 2f, KnockdownSeconds = 2f;
        public const int KnockdownEvery = 4;
        /// <summary>He has had enough once he lost this much health, or after this long (s).</summary>
        public const float EnoughHealth = 28f, LongestSeconds = 240f;
        /// <summary>A stubborn man left alone shouts on for this long (s).</summary>
        public const float ShoutsOnSeconds = 45f;
        /// <summary>How far off a policeman's shout still reaches him (m), and how long one shout counts as one (s).</summary>
        public const float EarshotM = 15f, OneShoutSeconds = 4f;
        /// <summary>He walks this far away from the other man (m), or for this long at most (s).</summary>
        public const float WalkOffM = 25f, WalkOffSeconds = 25f;
        /// <summary>This near (m) one of the two stands still and lets the other come.</summary>
        public const float StandsHisGroundM = 3f;
        private const float WalkSpeed = 1.4f, RewalkM = 0.5f;

        public enum Phase : byte { Meet = 0, Argue = 1, Fight = 2, Breather = 3, ShoutOn = 4, Part = 5, Quarrel = 6 }

        [StructLayout(LayoutKind.Sequential)]
        public struct StreetFightParams { public Entity Opponent; public byte Stubborn; }

        [StructLayout(LayoutKind.Sequential)]
        public struct StreetFightState
        {
            public byte Phase, Walking, Blows, BlowsLeft, Shouts, Started;
            public SimInstant Began, Until, NextBlowAt, ShoutAt;
            public float HealthAtStart;
            public Vector3 WalkTo;
            // ⭐ CE-13405 (ui; City Pattern Of Life §10, TA-10) — the argument before the fists: how long (s; 0 = straight to fists), whether it stays words, the next outburst
            public float QuarrelSeconds;
            public byte NoBlows;
            public SimInstant NextBeatAt;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct StreetFightBlackboard { public StreetFightParams Params; public StreetFightState State; }

        [BehaviorResolver(BehaviorNames.StreetFight)]
        public static void Resolve(in StreetFightParamsJsonDto authored, ref StreetFightBlackboard block, EntityRepository world, Entity self)
        {
            block.Params = new StreetFightParams { Opponent = authored.Opponent.Ref.Resolve(world), Stubborn = authored.Stubborn ? (byte)1 : (byte)0 };
            block.State = new StreetFightState { QuarrelSeconds = Math.Max(0f, authored.Quarrel), NoBlows = authored.Blows == false ? (byte)1 : (byte)0 };
        }

        [Behavior(BehaviorNames.StreetFight, Classes = new[] { "Civilian" } /* CE-6558 */, Params = typeof(StreetFightParamsJsonDto),
            Categories = BehaviorCategory.Civilian, Description = "Quarrels with another man and comes to blows, until he has had enough or the police stop it.")]
        [BTreeDefinition(BehaviorNames.StreetFight, Curated = true, Group = "Library/Orders", ParamsType = typeof(StreetFightBlackboard))]
        public static BTreeBuilder<StreetFightBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<StreetFightBlackboard, BTreeContext>()
                .StatefulAction(bb => bb.Params, bb => bb.State, Tick);

        [SharedAiAction]
        public static NodeStatus Tick(ref StreetFightParams p, ref StreetFightState s, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<SimTransform>(self)) return NodeStatus.Failure;
            var other = p.Opponent;
            bool there = !other.IsNull && other != self && world.IsAlive(other) && world.HasComponent<SimTransform>(other);
            if (!there && s.Started == 0) return NodeStatus.Failure;   // nobody to quarrel with
            double now = world.SimulationTime;
            if (s.Started == 0)
            {
                s.Started = 1;
                s.Began = (SimInstant)Math.Max(now, 1e-6);
                s.HealthAtStart = HealthOf(world, self);
            }
            var phase = (Phase)s.Phase;
            if (phase == Phase.Part) return Leave(ref p, ref s, self, world, now);
            if (!there && phase is Phase.Meet or Phase.Quarrel) return Part(ref s, self, other, world, now);   // he is gone before they met, or in mid-word

            if (now - (double)s.ShoutAt > OneShoutSeconds && Utterances.HeardWithin(world, self, UtteranceKind.Warning, EarshotM, now, out _))
            {
                s.ShoutAt = (SimInstant)Math.Max(now, 1e-6);
                if (s.Shouts < byte.MaxValue) s.Shouts++;
            }
            bool stubborn = p.Stubborn != 0;
            bool out_ = !there || !InTheFight(world, other);
            if ((s.Shouts > 0 && !stubborn) || s.HealthAtStart - HealthOf(world, self) >= EnoughHealth || now - (double)s.Began >= LongestSeconds || (out_ && !stubborn && phase is not (Phase.Meet or Phase.Quarrel)))
                return Part(ref s, self, other, world, now);

            // ⭐ a fight to see from when they square up, not while they are still walking up to each other (📐 people stopped to look at two men 6 m apart)
            // ⭐ CE-13405 — an argument draws no crowd and no police: only from the fists on is it a brawl
            if (s.QuarrelSeconds > 0f ? phase is not (Phase.Meet or Phase.Quarrel)
                : phase != Phase.Meet || Flat(world.GetComponentRO<SimTransform>(self).Position.AsVector3, world.GetComponentRO<SimTransform>(other).Position.AsVector3) <= StandsHisGroundM)
                CivilianMind.SetMode(world, self, CivilianMode.Brawl);
            if (Effects.IsKnockedDown(world, self)) { Halt(ref s, self, world); return NodeStatus.Running; }

            if (phase == Phase.ShoutOn || (out_ && phase is not (Phase.Meet or Phase.Quarrel)))
            {
                if (phase != Phase.ShoutOn) { s.Phase = (byte)Phase.ShoutOn; s.Until = (SimInstant)(now + ShoutsOnSeconds); Halt(ref s, self, world); }
                Fists(world, self);
                return now >= (double)s.Until ? Part(ref s, self, other, world, now) : NodeStatus.Running;
            }

            var him = world.GetComponentRO<SimTransform>(other).Position.AsVector3;
            float far = Flat(world.GetComponentRO<SimTransform>(self).Position.AsVector3, him);
            if (phase == Phase.Meet)
            {
                float face = s.QuarrelSeconds > 0f ? Conversation.SpacingM : FaceToFaceM;
                if (far > face + 0.2f) { Close(ref s, self, other, world, him, far, s.QuarrelSeconds > 0f ? Conversation.SpacingM : FaceToFaceM * 0.8f); return NodeStatus.Running; }
                Halt(ref s, self, world);
                if (s.QuarrelSeconds > 0f) { s.Phase = (byte)Phase.Quarrel; s.Until = (SimInstant)(now + s.QuarrelSeconds); }
                else Square(ref s, self, other, world, now);
            }
            if ((Phase)s.Phase == Phase.Quarrel) return Quarrel(ref s, self, other, world, now);
            Fists(world, self);
            if (phase is Phase.Argue or Phase.Breather)
            {
                if (now < (double)s.Until) return NodeStatus.Running;
                s.Phase = (byte)Phase.Fight;
                s.BlowsLeft = (byte)(5 + (int)(4f * Draw(self, s.Blows, 2)));
                s.NextBlowAt = (SimInstant)(now + 1.5 * Draw(self, s.Blows, 3));
                return NodeStatus.Running;
            }
            if ((Phase)s.Phase != Phase.Fight) return NodeStatus.Running;
            if (far > FaceToFaceM + 0.2f) { Close(ref s, self, other, world, him, far, FaceToFaceM * 0.8f); return NodeStatus.Running; }
            Halt(ref s, self, world);
            if (now < (double)s.NextBlowAt || Effects.IsKnockedDown(world, other)) return NodeStatus.Running;
            bool heavy = s.Blows % KnockdownEvery == KnockdownEvery - 1;
            if (!Melee.Strike(world, self, other, BlowDamage, heavy ? KnockdownSeconds : 0f)) return NodeStatus.Running;
            HostileActs.ByBlow(world, self, other);
            if (s.Blows < byte.MaxValue) s.Blows++;
            s.NextBlowAt = (SimInstant)(now + 2.0 + 2.0 * Draw(self, s.Blows, 4));
            if (s.BlowsLeft > 1) { s.BlowsLeft--; return NodeStatus.Running; }
            s.Phase = (byte)Phase.Breather;
            s.Until = (SimInstant)(now + 6.0 + 3.0 * Draw(self, s.Blows, 5));
            Utterances.Say(world, self, UtteranceKind.Insult, other, now, 3f);
            return NodeStatus.Running;
        }

        /// <summary>Fists up: the argument's last words before the first blow.</summary>
        private static void Square(ref StreetFightState s, Entity self, Entity other, EntityRepository world, double now)
        {
            s.Phase = (byte)Phase.Argue;
            s.Until = (SimInstant)(now + 10.0 + 4.0 * Draw(self, s.Blows, 1));
            Utterances.Say(world, self, UtteranceKind.Insult, other, now, 3f);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13405</c> (📄 City Pattern Of Life §10, TA-10) — the argument: he faces the other man, his anger rises from 0.3 to 1 over the quarrel, and every few
        /// seconds he talks, then yells, then points at him. Over (or the other has his fists up) ⇒ fists, or with <c>blows</c> off they part.
        /// </summary>
        private static NodeStatus Quarrel(ref StreetFightState s, Entity self, Entity other, EntityRepository world, double now)
        {
            if (Injury.IsIncapacitated(world, other) || CustodyRules.InCustody(world, other)) return Part(ref s, self, other, world, now);
            bool hisFists = Gestures.Of(world, other) == GestureKind.FistRaised;
            if (now >= (double)s.Until || hisFists)
            {
                if (s.NoBlows != 0 && !hisFists) return Part(ref s, self, other, world, now);
                Square(ref s, self, other, world, now);
                Fists(world, self);
                return NodeStatus.Running;
            }
            Partners.Set(world, self, other);
            float anger = 0.3f + 0.7f * (float)Math.Clamp(1.0 - ((double)s.Until - now) / s.QuarrelSeconds, 0.0, 1.0);
            if (world.HasComponent<CivilianState>(self) && world.GetComponentRO<CivilianState>(self).Anger < anger) world.GetComponentRW<CivilianState>(self).Anger = anger;
            if (now < (double)s.NextBeatAt) return NodeStatus.Running;
            var rng = SimRng.FromSim((int)self.Index, 0x13405A, (float)now);
            var act = anger < 0.45f ? GestureKind.Talking : anger < 0.7f || rng.NextSingle() < 0.5f ? GestureKind.Yelling : GestureKind.Pointing;
            Gestures.Set(world, self, act);
            float seconds = 2f + 2f * rng.NextSingle();
            Utterances.Say(world, self, act == GestureKind.Talking ? UtteranceKind.Talk : UtteranceKind.Insult, other, now, seconds);
            s.NextBeatAt = (SimInstant)(now + seconds);
            return NodeStatus.Running;
        }

        /// <summary>Leaving the fight (done, or replaced): his fists come down, he stands, he is no brawler any more.</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.StreetFightBehavior.Tick")]
        public static void Deactivate_Tick(ref StreetFightParams p, ref StreetFightState s, Entity self, EntityRepository world)
        {
            Halt(ref s, self, world);
            End(world, self, p.Opponent);
        }

        private static NodeStatus Part(ref StreetFightState s, Entity self, Entity other, EntityRepository world, double now)
        {
            Halt(ref s, self, world);
            End(world, self, other);
            s.Phase = (byte)Phase.Part;
            s.Until = (SimInstant)(now + WalkOffSeconds);
            return NodeStatus.Running;
        }

        private static NodeStatus Leave(ref StreetFightParams p, ref StreetFightState s, Entity self, EntityRepository world, double now)
        {
            if (Effects.IsKnockedDown(world, self)) return NodeStatus.Running;
            var me = world.GetComponentRO<SimTransform>(self).Position.AsVector3;
            if (s.Walking == 0)
            {
                bool there = !p.Opponent.IsNull && world.IsAlive(p.Opponent) && world.HasComponent<SimTransform>(p.Opponent);
                var from = there ? world.GetComponentRO<SimTransform>(p.Opponent).Position.AsVector3 : me;
                var away = new Vector2(me.X - from.X, me.Y - from.Y);
                away = away.LengthSquared() < 0.01f ? Vector2.UnitX : Vector2.Normalize(away);
                if (!LocomotionMoveTo.Issue(world, self, me + new Vector3(away * WalkOffM, 0f), WalkSpeed, 1f, MoveGait.Upright, onSurface: true, source: MoveSource.Order)) return NodeStatus.Success;
                s.Walking = 1;
                return NodeStatus.Running;
            }
            return now >= (double)s.Until || LocomotionMoveTo.Status(world, self) != NodeStatus.Running ? NodeStatus.Success : NodeStatus.Running;
        }

        private static void End(EntityRepository world, Entity self, Entity other)
        {
            if (Gestures.Of(world, self) is GestureKind.FistRaised or GestureKind.Talking or GestureKind.Yelling or GestureKind.Pointing) Gestures.Set(world, self, GestureKind.None);
            if (!other.IsNull && Partners.Of(world, self) == other) Partners.Clear(world, self);
            if (world.HasComponent<CivilianState>(self) && world.GetComponentRO<CivilianState>(self).Mode == CivilianMode.Brawl) CivilianMind.SetMode(world, self, CivilianMode.Routine);
        }

        /// <summary>The other man is still at it: up to it, free, and with his fists raised (what everybody sees of a fight).</summary>
        private static bool InTheFight(EntityRepository world, Entity other)
            => !Injury.IsIncapacitated(world, other) && !CustodyRules.InCustody(world, other)
               && (Gestures.Of(world, other) is GestureKind.FistRaised or GestureKind.Talking or GestureKind.Yelling or GestureKind.Pointing || Effects.IsKnockedDown(world, other));

        private static void Fists(EntityRepository world, Entity self)
        {
            if (Gestures.Of(world, self) != GestureKind.FistRaised) Gestures.Set(world, self, GestureKind.FistRaised);
        }

        private static float HealthOf(EntityRepository world, Entity e) => world.HasComponent<Health>(e) ? world.GetComponentRO<Health>(e).Current : 0f;

        private static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.X, a.Y), new Vector2(b.X, b.Y));

        /// <summary>0 to 1, from who he is and how far the fight is: the same every run.</summary>
        private static float Draw(Entity self, int step, int salt) => SimRng.FromSim((int)self.Index, 0x13378 + step * 8 + salt, 0f).NextSingle();

        /// <summary>
        /// ⭐ Near the other man only ONE of them walks up; the other stands his ground. 📐 Both walking: each steered round the other and they circled 1.8 m apart for good (<c>s6-street-fight</c>).
        /// </summary>
        private static void Close(ref StreetFightState s, Entity self, Entity other, EntityRepository world, Vector3 him, float far, float arrive)
        {
            if (far <= StandsHisGroundM && self.Index > other.Index) Halt(ref s, self, world);
            else Walk(ref s, self, world, him, arrive);
        }

        private static void Walk(ref StreetFightState s, Entity self, EntityRepository world, Vector3 to, float arrive)
        {
            if (s.Walking != 0 && Flat(s.WalkTo, to) <= RewalkM && LocomotionMoveTo.Status(world, self) == NodeStatus.Running) return;
            if (LocomotionMoveTo.Issue(world, self, to, WalkSpeed, arrive, MoveGait.Upright, onSurface: true, source: MoveSource.Attack)) { s.Walking = 1; s.WalkTo = to; }
        }

        private static void Halt(ref StreetFightState s, Entity self, EntityRepository world)
        {
            if (s.Walking != 0) LocomotionMoveTo.Stop(world, self);
            s.Walking = 0;
        }
    }
}
