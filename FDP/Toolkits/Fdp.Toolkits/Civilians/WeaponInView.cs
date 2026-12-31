using System;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;

namespace Fdp.Toolkit.Civilians
{
    /// <summary>
    /// ⭐⭐ <c>CE-13380</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §11) — THE rule of a weapon in view: who frightens a civilian just by being seen with a weapon, and how much.
    /// ⛔ Never the police and never a soldier who is not hostile: people are used to a uniform with a rifle.
    /// </summary>
    public static class WeaponInView
    {
        /// <summary><c>Fear.Seen</c>: he sees a weapon · it is aimed at HIM. (0 = the last fright was heard or felt.)</summary>
        public const byte Seen = 1, AimedAtHim = 2;

        /// <summary>His fear while he sees it (a LEVEL, not an impulse: a rifle seen for a minute is no more frightening than at first): carried, under the alarm (0.3), he only keeps away · aimed at somebody, he
        /// crouches · carried close by and he is one of the fearful, past panic (0.6) · aimed at him.</summary>
        public const float CarriedLevel = 0.25f, AimedLevel = 0.4f, FearfulLevel = 0.65f, AimedAtHimLevel = 0.9f;

        /// <summary>A fearful man bolts from a weapon this near (m), and the share of people who are fearful.</summary>
        public const float FearfulWithinM = 10f, FearfulShare = 0.25f;

        /// <summary>A weapon merely carried troubles him this near (m); farther off he goes on with his day. One that is AIMED troubles him as far as he sees (30 m).</summary>
        public const float CarriedWithinM = 20f;

        /// <summary>He looks round this often (s); what he saw counts as in view this long after his last look (s).</summary>
        public const double LookSeconds = 0.25, FreshSeconds = 1.0;

        /// <summary>For this long after a shot or a blast he keeps THAT fright and where it came from (s), unless the weapon frightens him more.</summary>
        public const double SoundWinsSeconds = 10.0;

        /// <summary>Would people be frightened to see <paramref name="man"/> with a weapon: hostile, or in civilian clothes; not the police. (Whether he HAS one is the observer's to judge.)</summary>
        public static bool OutOfUniform(EntityRepository world, Entity man)
            => !Armament.IsSecurityForce(world, man)
               && (Armament.IsCivilianClass(world.GetDisType(man))
                   || world.IsComponentTypeRegistered<EntityInfo>() && world.HasComponent<EntityInfo>(man) && world.GetComponentRO<EntityInfo>(man).ForceId == ForceId.Hostile);

        /// <summary>The fear <paramref name="civilian"/> feels at the sight of <paramref name="man"/>, <paramref name="distance"/> m away; 0 = none. <paramref name="seen"/> = what <c>Fear.Seen</c> says of it.</summary>
        public static float LevelOf(EntityRepository world, Entity civilian, Entity man, float distance, out byte seen)
        {
            seen = 0;
            if (man == civilian || man.IsNull || !world.IsAlive(man) || !OutOfUniform(world, man)) return 0f;
            if (!Fdp.Toolkit.Physics.Components.PhysicsColliderReaders.IsPerson(world, man) || !Injury.IsInTheFight(world, man)) return 0f;
            if (CustodyRules.InCustody(world, man) || Armament.Judge(world, civilian, man) != ArmedJudgement.IdentifiedLethal) return 0f;
            seen = Seen;
            if (world.IsComponentTypeRegistered<WeaponPosture>() && world.HasComponent<WeaponPosture>(man))
            {
                ref readonly var p = ref world.GetComponentRO<WeaponPosture>(man);
                if (p.Kind != WeaponPostureKind.AtEase && p.Target == civilian) { seen = AimedAtHim; return AimedAtHimLevel; }   // ⭐ CE-13381 — held on him, raised (the weapon brain keeps a weapon it may not fire at Ready)
                if (p.Kind == WeaponPostureKind.Aimed)
                {
                    return distance <= FearfulWithinM && Fearful(civilian) ? FearfulLevel : AimedLevel;
                }
            }
            if (distance > CarriedWithinM) { seen = 0; return 0f; }
            return distance <= FearfulWithinM && Fearful(civilian) ? FearfulLevel : CarriedLevel;
        }

        /// <summary>Below this a man who sees a weapon is wary, not frightened (a civilian's default alarm).</summary>
        public const float WaryBelow = 0.3f;

        /// <summary>Does the fear <paramref name="his"/> spread to a neighbour standing at <paramref name="me"/>? ⛔ Not mere wariness of a weapon in view, and not to the very man he is afraid of. 📐 ua-armed-celebration: the
        /// guests feared the rifle of the man firing into the air, he caught their fear of him, and crouched in alarm beside them.</summary>
        public static bool Spreads(in Fdp.Toolkit.Creatures.Fear his, System.Numerics.Vector3 me)
        {
            if (his.Seen == 0) return true;
            if (his.Value < WaryBelow) return false;
            float dx = his.FrightFrom.X - me.X, dy = his.FrightFrom.Y - me.Y;
            return his.HasFrightFrom == 0 || dx * dx + dy * dy > 4f;
        }

        /// <summary>⭐ <c>CE-13381</c> — the man out of uniform <paramref name="civilian"/> sees nearest to <paramref name="at"/> (within 5 m), or Null: whom he can name to the police.</summary>
        public static unsafe Entity SeenAt(EntityRepository world, Entity civilian, System.Numerics.Vector3 at)
        {
            var found = Entity.Null;
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Perception.Components.ActiveSensorTracks>() || !world.HasComponent<Fdp.Toolkit.Perception.Components.ActiveSensorTracks>(civilian)) return found;
            ref readonly var tracks = ref world.GetComponentRO<Fdp.Toolkit.Perception.Components.ActiveSensorTracks>(civilian);
            float best = 25f;
            for (int i = 0; i < tracks.Count; i++)
            {
                var man = new Entity((ulong)tracks.EntityIds[i]);
                if (!world.IsAlive(man) || !world.HasComponent<SimTransform>(man) || !OutOfUniform(world, man)) continue;
                float d = System.Numerics.Vector3.DistanceSquared((System.Numerics.Vector3)world.GetComponentRO<SimTransform>(man).Position, at);
                if (d < best) { best = d; found = man; }
            }
            return found;
        }

        /// <summary>One of the fearful share, fixed by who he is.</summary>
        public static bool Fearful(Entity civilian) => (((uint)civilian.Index * 2654435761u) ^ 0x13380u) * 2654435761u / 4294967296f < FearfulShare;

        /// <summary>Does <paramref name="unit"/> see a weapon NOW (within <see cref="FreshSeconds"/>), at least as bad as <paramref name="atLeast"/>? Reads only his own fear.</summary>
        public static bool Now(EntityRepository world, Entity unit, byte atLeast = Seen)
        {
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Creatures.Fear>() || !world.HasComponent<Fdp.Toolkit.Creatures.Fear>(unit)) return false;
            ref readonly var f = ref world.GetComponentRO<Fdp.Toolkit.Creatures.Fear>(unit);
            return f.Seen >= atLeast && f.HasFrightFrom != 0 && world.SimulationTime - (double)f.LastFrightAt <= FreshSeconds;
        }

        /// <summary>Is this civilian due to look round between <paramref name="now"/> − <paramref name="dt"/> and <paramref name="now"/>? Every one 4 times a second, a quarter of them at a time; no state kept.</summary>
        public static bool Due(Entity unit, double now, double dt)
        {
            const double slot = LookSeconds / 4.0;
            long k = (long)Math.Floor(now / slot), was = (long)Math.Floor((now - dt) / slot);
            return k - was >= 4 || ((unit.Index - (was + 1)) & 3) < k - was;
        }
    }
}
