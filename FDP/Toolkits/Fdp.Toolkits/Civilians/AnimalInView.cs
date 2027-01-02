using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Perception.Components;

namespace Fdp.Toolkit.Civilians
{
    /// <summary>
    /// ⭐⭐ <c>CE-13379</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §17) — an ANIMAL THAT ATTACKS, in view: how much it frightens, and whether somebody sees one. The flag is the
    /// animal's own (<see cref="Fdp.Toolkit.Animals.AnimalFlags.Dangerous"/>, replicated); a calm animal frightens nobody.
    /// </summary>
    public static class AnimalInView
    {
        /// <summary>His fear while he sees it: near, he runs for his life; farther off he is past panic (0.6) all the same.</summary>
        public const float NearLevel = 0.9f, FarLevel = 0.65f;

        /// <summary>How near is near, and beyond what distance it troubles nobody (m).</summary>
        public const float NearM = 8f, FarM = 30f;

        /// <summary>The fear of seeing <paramref name="animal"/>, <paramref name="distance"/> m away; 0 when it is no animal or attacks nobody, ⭐ or is down (CE-13465): one shot
        /// in its charge keeps its flag. 📐 s6-buffalo: a man 23 m from the dead buffalo cowered for good.</summary>
        public static float LevelOf(EntityRepository world, Entity animal, float distance)
            => distance <= FarM && Fdp.Toolkit.Animals.Animals.IsDangerous(world, animal) && Fdp.Toolkit.Combat.Injury.IsInTheFight(world, animal) ? distance <= NearM ? NearLevel : FarLevel : 0f;

        /// <summary>The nearest animal <paramref name="unit"/> SEES (his own eyes, <c>ActiveSensorTracks</c>) that attacks now; <paramref name="any"/> also takes one that could (its temperament), calm or not.</summary>
        public static unsafe Entity SeenBy(EntityRepository world, Entity unit, out Vector3 at, bool any = false)
        {
            at = default;
            var found = Entity.Null;
            if (!world.IsComponentTypeRegistered<ActiveSensorTracks>() || !world.HasComponent<ActiveSensorTracks>(unit) || !world.HasComponent<SimTransform>(unit)) return found;
            var me = world.GetComponentRO<SimTransform>(unit).Position.AsVector3;
            ref readonly var tracks = ref world.GetComponentRO<ActiveSensorTracks>(unit);
            float best = float.MaxValue;
            for (int i = 0; i < tracks.Count; i++)
            {
                if ((tracks.Modalities[i] & (byte)SensorModality.Visual) == 0) continue;
                var a = new Entity((ulong)tracks.EntityIds[i]);
                if (!world.IsAlive(a) || !world.HasComponent<SimTransform>(a) || !Fdp.Toolkit.Combat.Injury.IsInTheFight(world, a)) continue;
                if (!Fdp.Toolkit.Animals.Animals.IsDangerous(world, a) && !(any && Attacks(world, a))) continue;
                var there = world.GetComponentRO<SimTransform>(a).Position.AsVector3;
                float d = Vector3.DistanceSquared(me, there);
                if (d >= best) continue;
                best = d; found = a; at = there;
            }
            return found;
        }

        /// <summary>At arm's length he knows it is there, whichever way he looks (m).</summary>
        public const float ArmsLengthM = 3f;

        /// <summary>⭐ <c>CE-13425</c> — the nearest animal of a kind that attacks that <paramref name="unit"/> REMEMBERS, heard or seen (<c>TargetMemory</c>), and where he believes it is.
        /// 📐 <c>lc-showcase-dog-attack</c>: an officer heard the dog behind a door frame, then at his back; he looked with his eyes only, and it bit him three times.</summary>
        public static unsafe Entity KnownTo(EntityRepository world, Entity unit, out Vector3 at)
        {
            at = default;
            var found = Entity.Null;
            if (!world.IsComponentTypeRegistered<TargetMemory>() || !world.HasComponent<TargetMemory>(unit) || !world.HasComponent<SimTransform>(unit)) return found;
            var me = world.GetComponentRO<SimTransform>(unit).Position.AsVector3;
            ref readonly var memory = ref world.GetComponentRO<TargetMemory>(unit);
            float best = float.MaxValue;
            for (int i = 0; i < memory.Count; i++)
            {
                var a = new Entity((ulong)memory.EntityIds[i]);
                if (!world.IsAlive(a) || !Attacks(world, a) || !Fdp.Toolkit.Combat.Injury.IsInTheFight(world, a)) continue;
                var there = new Vector3(memory.PositionsX[i], memory.PositionsY[i], memory.PositionsZ[i]);
                float d = Vector3.DistanceSquared(me, there);
                if (d >= best) continue;
                best = d; found = a; at = there;
            }
            return found;
        }

        /// <summary>⭐ <c>CE-13425</c> — the animal he SEES, or the one he knows of that is at arm's length of him.</summary>
        public static Entity NoticedBy(EntityRepository world, Entity unit, out Vector3 at)
        {
            var seen = SeenBy(world, unit, out at, any: true);
            if (!seen.IsNull) return seen;
            var known = KnownTo(world, unit, out _);
            if (known.IsNull || !world.HasComponent<SimTransform>(known)) return Entity.Null;
            var there = world.GetComponentRO<SimTransform>(known).Position.AsVector3;
            if (Vector3.Distance(world.GetComponentRO<SimTransform>(unit).Position.AsVector3, there) > ArmsLengthM) return Entity.Null;
            at = there;
            return known;
        }

        /// <summary>Is <paramref name="e"/> an animal of a kind that attacks people (a stray, a buffalo)?</summary>
        public static bool Attacks(EntityRepository world, Entity e)
            => Fdp.Toolkit.Animals.Animals.IsAnimal(world, e) && Fdp.Toolkit.Animals.AnimalFear.TemperamentOf(world, e) is { } t && (t.GoesForPeople || t.Gores);

        /// <summary>⭐ <c>CE-13486</c> — the same on any view, a solver's snapshot included: its type from <paramref name="tkb"/>. 📐 <c>lc-showcase-buffalo</c>, live: the buffalo calmed down and nobody saw it any more.</summary>
        public static bool Attacks(Fdp.ModuleHost.Abstractions.ISimulationView view, Fdp.Interfaces.ITkbDatabase tkb, Entity e)
            => Fdp.Toolkit.Animals.Animals.IsAnimal(view, e) && Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(view, tkb, e, out var type)
               && type.GetDescriptor<Fdp.Toolkit.Tkb.Domain.AnimalTemperamentDto>() is { } t && (t.GoesForPeople || t.Gores);
    }
}
