using System;
using System.Numerics;
using Fbt;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Diagnostics;
using Fdp.Toolkit.Civilians;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Determinism;
using Hrot.MuscleCharacter.Animation.Look;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-13405</c> (📄 docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §10) — THE CONVERSATION of two or three people: who pairs with whom, where each stands, whose turn it
    /// is, and how it ends. Each man runs it for himself and writes only himself; what he reads of the others (<see cref="Partner"/>, <see cref="Utterance"/>, where they
    /// stand) is last tick's, and every rule is one all of them work out the same way. ⛔ No state is kept here; no allocation in a steady tick.
    /// </summary>
    public static class Conversation
    {
        /// <summary>Seeking: how near the other man must be (m). Joining a pair: how near its middle (m).</summary>
        public const float PairWithinM = 6f, JoinWithinM = 5f;
        /// <summary>The distance a pair keep (m) — just outside the walk's avoidance (TA-8) — and how near all must be before anyone speaks.</summary>
        public const float SpacingM = 1.7f, HearingM = 2.6f;
        /// <summary>The most in one talk.</summary>
        public const int MostInIt = 3;
        /// <summary>⭐ <c>CE-13406</c> — a seated man talks only with seated ones, this near (m): the same bench.</summary>
        public const float SeatedWithinM = 1.5f;

        /// <summary>⭐ <c>CE-13406</c> — is he sitting on a bench? The seated talk and the standing talk never mix.</summary>
        public static bool Seated(EntityRepository world, Entity man) => Gestures.Of(world, man) is GestureKind.Sitting or GestureKind.SittingTalking;
        public const float TurnMinSeconds = 3f, TurnMaxSeconds = 8f, GapMinSeconds = 0.3f, GapMaxSeconds = 1.5f;
        public const float LongMinSeconds = 40f, LongMaxSeconds = 120f, GoodbyeSeconds = 1.5f, GatherSeconds = 20f;
        private const float ApproachSpeed = 1.2f, ArriveM = 0.25f;

        /// <summary>The man <paramref name="self"/> pairs with now: the nearest seeker to him, when he is that man's nearest too; Null otherwise.</summary>
        public static Entity MutualSeeker(EntityRepository world, Entity self)
        {
            var other = NearestSeeker(world, self);
            return !other.IsNull && NearestSeeker(world, other) == self ? other : Entity.Null;
        }

        /// <summary>A man near <paramref name="self"/> who already attends to him (he found him first); Null when none.</summary>
        public static Entity ChosenBy(EntityRepository world, Entity self)
        {
            var at = Flat(world.GetComponentRO<SimTransform>(self).Position.AsVector3);
            bool seated = Seated(world, self);
            foreach (var e in world.Query().With<Partner>().With<SimTransform>().Build())
                if (e != self && world.GetComponentRO<Partner>(e).Other == self && Seated(world, e) == seated
                    && Vector2.Distance(at, Flat(world.GetComponentRO<SimTransform>(e).Position.AsVector3)) <= (seated ? SeatedWithinM : PairWithinM)) return e;
            return Entity.Null;
        }

        private static Entity NearestSeeker(EntityRepository world, Entity man)
        {
            if (!world.HasComponent<SimTransform>(man)) return Entity.Null;
            var at = Flat(world.GetComponentRO<SimTransform>(man).Position.AsVector3);
            var best = Entity.Null;
            bool seated = Seated(world, man);
            float nearest = seated ? SeatedWithinM : PairWithinM;
            foreach (var e in world.Query().With<Partner>().With<SimTransform>().Build())
            {
                if (e == man || world.GetComponentRO<Partner>(e).Seeking == 0 || Seated(world, e) != seated) continue;
                float m = Vector2.Distance(at, Flat(world.GetComponentRO<SimTransform>(e).Position.AsVector3));
                if (m > nearest || (m == nearest && !best.IsNull && e.Index > best.Index)) continue;
                nearest = m; best = e;
            }
            return best;
        }

        /// <summary>
        /// The talk <paramref name="self"/> is in: him, and everybody linked to him by who attends to whom (a man who attends to nobody has left). Lowest index first;
        /// returns how many (up to <paramref name="into"/>'s length).
        /// </summary>
        public static int Ring(EntityRepository world, Entity self, Span<Entity> into)
        {
            into[0] = self;
            int count = 1;
            for (int pass = 0; pass < 2; pass++)
                foreach (var e in world.Query().With<Partner>().Build())
                {
                    var whom = world.GetComponentRO<Partner>(e).Other;
                    if (whom.IsNull || Has(into, count, e) || count >= into.Length) continue;
                    bool linked = Has(into, count, whom);
                    for (int i = 0; i < count && !linked; i++) linked = Partners.Of(world, into[i]) == e;
                    if (linked) into[count++] = e;
                }
            for (int i = 1; i < count; i++)
                for (int k = i; k > 0 && into[k].Index < into[k - 1].Index; k--) (into[k], into[k - 1]) = (into[k - 1], into[k]);
            return count;
        }

        /// <summary>A pair near <paramref name="self"/> he may join (its lowest member), when no other seeker with a lower index is after it too; Null otherwise.</summary>
        public static Entity PairToJoin(EntityRepository world, Entity self)
        {
            var at = Flat(world.GetComponentRO<SimTransform>(self).Position.AsVector3);
            Span<Entity> ring = stackalloc Entity[MostInIt + 1];
            bool seated = Seated(world, self);
            float within = seated ? SeatedWithinM : JoinWithinM;
            foreach (var e in world.Query().With<Partner>().With<SimTransform>().Build())
            {
                if (world.GetComponentRO<Partner>(e).Other.IsNull || Seated(world, e) != seated) continue;
                if (Ring(world, e, ring) != 2 || ring[0] != e) continue;
                var middle = (Flat(world.GetComponentRO<SimTransform>(ring[0]).Position.AsVector3) + Flat(world.GetComponentRO<SimTransform>(ring[1]).Position.AsVector3)) * 0.5f;
                if (Vector2.Distance(at, middle) > within) continue;
                foreach (var s in world.Query().With<Partner>().With<SimTransform>().Build())
                    if (s != self && s.Index < self.Index && world.GetComponentRO<Partner>(s).Seeking != 0 && Seated(world, s) == seated
                        && Vector2.Distance(Flat(world.GetComponentRO<SimTransform>(s).Position.AsVector3), middle) <= within) return Entity.Null;
                return ring[0];
            }
            return Entity.Null;
        }

        /// <summary>Where the comer stands: <see cref="SpacingM"/> from the man waiting, on his own side of him.</summary>
        public static Vector3 Beside(Vector3 waiting, Vector3 comer)
        {
            var away = Flat(comer) - Flat(waiting);
            away = away.LengthSquared() < 1e-4f ? Vector2.UnitX : Vector2.Normalize(away);
            var at = Flat(waiting) + away * SpacingM;
            return new Vector3(at.X, at.Y, waiting.Z);
        }

        /// <summary>Where a third stands: the third corner of the triangle over the pair, on his own side of them.</summary>
        public static Vector3 Third(Vector3 a, Vector3 b, Vector3 comer)
        {
            var middle = (Flat(a) + Flat(b)) * 0.5f;
            var along = Flat(b) - Flat(a);
            var side = along.LengthSquared() < 1e-4f ? Vector2.UnitY : Vector2.Normalize(new Vector2(-along.Y, along.X));
            if (Vector2.Dot(Flat(comer) - middle, side) < 0f) side = -side;
            var at = middle + side * (SpacingM * 0.8660254f);
            return new Vector3(at.X, at.Y, a.Z);
        }

        /// <summary>He sets off to his place; a man already there does not move (his look turns him to the talk, <see cref="Face"/>).</summary>
        public static void SetOff(ref CivilianBehavior.TalkState ws, Entity self, EntityRepository world, Vector3 place)
        {
            ws.Anchor = place;
            ws.Phase = (byte)CivilianBehavior.TalkPhase.Out;
            if (Vector2.Distance(Flat(world.GetComponentRO<SimTransform>(self).Position.AsVector3), Flat(place)) > ArriveM) Walk(world, self, place);
        }

        /// <summary>Is <paramref name="whom"/> in front of him (within 45 degrees of his body's facing)?</summary>
        public static bool Faces(EntityRepository world, Entity self, Entity whom)
        {
            if (!world.HasComponent<SimTransform>(whom)) return false;
            var me = world.GetComponentRO<SimTransform>(self);
            var ahead = Flat(Vector3.Transform(Vector3.UnitX, me.Rotation));
            var to = Flat(world.GetComponentRO<SimTransform>(whom).Position.AsVector3) - Flat(me.Position.AsVector3);
            return to.LengthSquared() < 1e-4f || Vector2.Dot(Vector2.Normalize(ahead), Vector2.Normalize(to)) > 0.7f;
        }

        /// <summary>
        /// He turns to <paramref name="whom"/> — head, and standing, body (<see cref="LookRequest"/>: the one way to face a man without walking; the same man again changes
        /// nothing).
        /// </summary>
        public static void Face(EntityRepository world, Entity self, Entity whom)
        {
            if (!whom.IsNull) LookRequest.AtEntity(world, self, whom);
        }

        private static bool Walk(EntityRepository world, Entity self, Vector3 to)
            => LocomotionMoveTo.Issue(world, self, to, ApproachSpeed, ArriveM, MoveGait.Upright, onSurface: true, source: MoveSource.Wander);

        /// <summary>
        /// ⭐ <c>CE-13406</c> — one tick of a talk under way, standing or seated: the ring, then <see cref="Speak"/>. False when it is over (nobody left, he is a fourth, or
        /// <paramref name="until"/> has come). A standing man turns to whom he attends to; a seated one never turns his body.
        /// </summary>
        public static bool Chat(Entity self, EntityRepository world, double until, double now)
        {
            Span<Entity> ring = stackalloc Entity[MostInIt + 1];
            int n = Ring(world, self, ring);
            if (n < 2 || (n > MostInIt && ring[MostInIt] == self) || now >= until) return false;
            Speak(self, world, ring[..Math.Min(n, MostInIt)], now);
            if (!Seated(world, self)) Face(world, self, Partners.Of(world, self));
            return true;
        }

        /// <summary>
        /// One tick of the talk itself for <paramref name="self"/> among <paramref name="ring"/>: he speaks when the floor is his, attends to whoever speaks, and lets
        /// his hands fall when his turn is over.
        /// </summary>
        public static void Speak(Entity self, EntityRepository world, ReadOnlySpan<Entity> ring, double now)
        {
            bool seated = Seated(world, self);
            if (Utterances.Of(world, self, now, out _) == UtteranceKind.UtterNone && Gestures.Of(world, self) is GestureKind.Talking or GestureKind.SittingTalking)
                Gestures.Set(world, self, seated ? GestureKind.Sitting : GestureKind.None);

            var at = Flat(world.GetComponentRO<SimTransform>(self).Position.AsVector3);
            var speaker = Entity.Null;
            var next = Entity.Null;
            double last = 0, quietest = double.MaxValue;
            bool together = true;
            foreach (var man in ring)
            {
                if (!world.HasComponent<SimTransform>(man) || Vector2.Distance(at, Flat(world.GetComponentRO<SimTransform>(man).Position.AsVector3)) > HearingM) together = false;
                double until = world.HasComponent<Utterance>(man) ? (double)world.GetComponentRO<Utterance>(man).Until : 0;
                if (until > now) speaker = man;
                if (until > last) last = until;
                if (until < quietest) { quietest = until; next = man; }   // ring is lowest index first: a tie goes to him
            }
            if (!speaker.IsNull)
            {
                if (speaker != self) Partners.Set(world, self, speaker);
                return;
            }
            if (!together || next != self) return;
            var rng = SimRng.FromSim((int)ring[0].Index, 0x13406, (float)last);
            if (now < last + GapMinSeconds + rng.NextSingle() * (GapMaxSeconds - GapMinSeconds)) return;
            var mine = SimRng.FromSim((int)self.Index, 0x13407, (float)last);
            var whom = ring[0] == self ? ring[1] : ring[0];
            if (ring.Length > 2 && mine.NextSingle() < 0.5f) whom = ring[2] == self ? ring[1] : ring[2];
            Partners.Set(world, self, whom);
            if (!seated && LookRequest.CanCarry(world, self) && !Faces(world, self, whom)) { Face(world, self, whom); return; }   // he turns to him first, then speaks
            Utterances.Say(world, self, UtteranceKind.Talk, whom, now, TurnMinSeconds + mine.NextSingle() * (TurnMaxSeconds - TurnMinSeconds));
            Gestures.Set(world, self, seated ? GestureKind.SittingTalking : GestureKind.Talking);
        }

        private static bool Has(ReadOnlySpan<Entity> set, int count, Entity e)
        {
            for (int i = 0; i < count; i++)
                if (set[i] == e) return true;
            return false;
        }

        private static Vector2 Flat(Vector3 v) => new(v.X, v.Y);
    }
}
