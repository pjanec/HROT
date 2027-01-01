using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb.Domain;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-19028</c> (📄 docs/designs/naval/DESIGN_Demo_Sea_Drones_Attack_A_Harbour.md §3a; 🔒 user `2026-12-25`: <i>"hidden inside … an openable hatch that will open before
    /// the drones will be released … not all at once take off … created on the fly"</i>) — a launch OUT OF A HATCH, a stage of the carrier: it is nearly stopped ⇒ its hatch is
    /// asked open ⇒ fully open, one drone is asked for IN it, already rising, and the stock falls by one ⇒ the next once the last is clear and the pause is over ⇒ the last
    /// one clear: the hatch shuts and <see cref="DroneStrikeGroupSystem"/> gives the group its play. What the group then does is its play's, not this class's.
    /// <para>The state is <see cref="PendingStrikeGroup.Release"/> on the carrier (no second record of one launch). Called by the group system: serial, on the carrier's own brain
    /// node. A step that changes nothing returns the same record.</para>
    /// </summary>
    public static class HatchReleases
    {
        /// <summary>Slower than this (m/s) the hatch may open · faster than this it has moved off: no more come out · how fast a drone climbs out (m/s) · how far above the
        /// hatch it is clear (m) · how high it would climb while it waits for the rest (m). ⚠ Design values.</summary>
        public const float StoppedMps = 1f, MovedOffMps = 3f, ClimbMps = 3f, ClearM = 3f, ClimbToM = 60f;

        /// <summary>It never stops, or its hatch never opens, in this long (s) ⇒ the launch is given up, the stock untouched.</summary>
        public const double GiveUpSeconds = 60.0;

        /// <summary>The hatch is asked for again this long (s) after a request that opened nothing.</summary>
        public const double AskAgainSeconds = 2.0;

        /// <summary>Is a launch of <paramref name="hq"/> still under way (coming out, or out and not yet given its play)?</summary>
        public static bool UnderWay(EntityRepository world, Entity hq)
            => world.HasManagedComponent<PendingStrikeGroups>(hq)
               && ((ISimulationView)world).GetManagedComponentRO<PendingStrikeGroups>(hq).Groups.Count > 0;

        /// <summary>The type's drone HQ data when it releases through a hatch; null otherwise.</summary>
        public static DroneHqDto? TypeOf(EntityRepository world, Entity hq)
            => Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(world, hq, out var t) && t.GetDescriptor<DroneHqDto>() is { ReleaseOpening: >= 0 } dto ? dto : null;

        /// <summary>Starts a release; false when one is under way (one hatch, one launch at a time).</summary>
        internal static bool Begin(EntityRepository world, Entity hq, string group, ReadOnlySpan<(long Type, int Count)> drones, int total, string play, string paramsJson)
        {
            if (UnderWay(world, hq)) return false;
            var names = new string[total];
            var types = new long[total];
            for (int i = 0, n = 0; i < drones.Length; i++)
                for (int c = 0; c < drones[i].Count; c++, n++) { names[n] = DroneStrikeGroups.DroneNameOf(group, n + 1); types[n] = drones[i].Type; }
            var now = (SimInstant)OneManCommand.Now(world);
            DroneStrikeGroups.Remember(world, hq, new PendingStrikeGroup
            {
                GroupName = group, DroneNames = names, DroneTypes = types, Play = play ?? "", ParamsJson = paramsJson ?? "", AskedAt = now,
                Release = new HatchRelease { Stage = HatchStage.Stopping, Since = now },
            });
            return true;
        }

        /// <summary>One step: the same record (nothing changed), a new one, one at <see cref="HatchStage.AllOut"/> (settle it), or null (given up: nothing came out).</summary>
        internal static PendingStrikeGroup? Step(EntityRepository world, Entity hq, PendingStrikeGroup p, double now)
        {
            var r = p.Release!;
            var type = TypeOf(world, hq);
            int slot = -1; OpeningDto? hatch = null;
            if (type == null || !DroneHqs.Stands(world, hq) || !Hatch(world, hq, type.ReleaseOpening, out slot, out hatch)) return Finish(world, hq, p, now, hatch);
            float speed = Speed(world, hq);
            double age = now - (double)r.Since;
            switch (r.Stage)
            {
                case HatchStage.Stopping:
                    if (speed < StoppedMps) { Ask(world, hq, hatch!, OpeningVerb.HeadOut); return With(p, r with { Stage = HatchStage.Opening, Since = (SimInstant)now }); }
                    return age >= GiveUpSeconds ? Finish(world, hq, p, now, hatch) : p;
                case HatchStage.Opening:
                {
                    var o = world.HasComponent<VehicleOpenings>(hq) ? world.GetComponentRO<VehicleOpenings>(hq) : default;
                    if (o.ProgressAt(slot, hatch!.OpenSeconds, now) >= 1f) return With(p, r with { Stage = HatchStage.Releasing, Since = (SimInstant)now });
                    if (o.IsOpenOrOpening(slot)) return p;
                    if (age >= AskAgainSeconds) { Ask(world, hq, hatch, OpeningVerb.HeadOut); return now - (double)p.AskedAt >= GiveUpSeconds ? Finish(world, hq, p, now, hatch) : With(p, r with { Since = (SimInstant)now }); }
                    return p;
                }
                default:
                    return Release(world, hq, p, r, type, hatch!, speed, now);
            }
        }

        private static PendingStrikeGroup? Release(EntityRepository world, Entity hq, PendingStrikeGroup p, HatchRelease r, DroneHqDto type, OpeningDto hatch, float speed, double now)
        {
            var force = world.GetComponentRO<EntityInfo>(hq).ForceId;
            var tf = world.GetComponentRO<SimTransform>(hq);
            var mouth = (Vector3)tf.Position + Vector3.Transform(new Vector3(hatch.HingeX, hatch.HingeY, hatch.HingeZ), tf.Rotation);
            bool clear = true;
            if (r.Asked > 0)
            {
                var last = DroneStrikeGroupSystem.FindDrone(world, p.DroneNames[r.Asked - 1], force);
                if (last.IsNull)
                {
                    if (r.Rising < r.Asked)   // asked for, not here yet
                        return now - (double)r.LastAskedAt >= DroneStrikeGroupSystem.GiveUpSeconds ? Finish(world, hq, p, now, hatch) : p;
                }
                else
                {
                    if (r.Rising < r.Asked && !LocomotionMoveTo.Issue(world, last, mouth + new Vector3(0f, 0f, ClimbToM), ClimbMps, AirOrderNodes.DefaultArrivalRadius)) return p;
                    if (r.Rising < r.Asked) return With(p, r with { Rising = r.Asked });
                    clear = !Fdp.Toolkit.Combat.CombatLife.IsAlive(world, last) || world.GetComponentRO<SimTransform>(last).Position.Z >= mouth.Z + ClearM;
                }
            }
            if (!clear) return p;
            if (r.Asked >= p.DroneNames.Count || speed > MovedOffMps) return Finish(world, hq, p, now, hatch);
            if (r.Asked > 0 && now - (double)r.LastAskedAt < type.ReleaseGapSeconds) return p;

            int nid = Fdp.Toolkit.Replication.Services.NetworkIdResolver.RuntimeNetworkIdOf(world, hq);
            var stock = world.GetComponentRO<DroneStock>(hq);
            if (nid == 0 || !DroneStocks.TryTake(ref stock, p.DroneTypes[r.Asked], 1)) return Finish(world, hq, p, now, hatch);
            if (r.Asked == 0) DroneStrikeGroups.AskForGroup(world, hq, p.GroupName, mouth, tf.Rotation, force);
            var v = world.IsComponentTypeRegistered<SimVelocity>() && world.HasComponent<SimVelocity>(hq) ? world.GetComponentRO<SimVelocity>(hq).Linear : Vector3.Zero;
            DroneStrikeGroups.AskForItem(world, p.DroneTypes[r.Asked], p.DroneNames[r.Asked], nid, mouth, tf.Rotation, force, v + new Vector3(0f, 0f, ClimbMps), null);
            world.SetComponent(hq, stock);
            return With(p, r with { Asked = r.Asked + 1, LastAskedAt = (SimInstant)now });
        }

        /// <summary>No more come out: the hatch shuts, one asked for that never came is the stock's again, and those out are the group (null: none are).</summary>
        private static PendingStrikeGroup? Finish(EntityRepository world, Entity hq, PendingStrikeGroup p, double now, OpeningDto? hatch)
        {
            var r = p.Release!;
            if (hatch != null) Ask(world, hq, hatch, OpeningVerb.HeadIn);
            var force = world.GetComponentRO<EntityInfo>(hq).ForceId;
            var names = new List<string>(r.Asked);
            var types = new List<long>(r.Asked);
            for (int k = 0; k < r.Asked; k++)
            {
                var d = DroneStrikeGroupSystem.FindDrone(world, p.DroneNames[k], force);
                if (!d.IsNull) { if (Fdp.Toolkit.Combat.CombatLife.IsAlive(world, d)) { names.Add(p.DroneNames[k]); types.Add(p.DroneTypes[k]); } }
                else if (k >= r.Rising)
                {
                    var stock = world.GetComponentRO<DroneStock>(hq);
                    if (DroneStocks.Put(ref stock, p.DroneTypes[k], recovered: false)) world.SetComponent(hq, stock);
                }
            }
            return names.Count == 0 ? null : p with { DroneNames = names.ToArray(), DroneTypes = types.ToArray(), AskedAt = (SimInstant)now, Release = r with { Stage = HatchStage.AllOut, Since = (SimInstant)now } };
        }

        /// <summary>A group with no play to give, or one that never shows it, is not waited for longer than this (s).</summary>
        public const double TakesUpSeconds = 2.0;

        /// <summary>Does the group run the play it was given (or is there nothing more to wait for)?</summary>
        internal static bool Runs(EntityRepository world, Entity group, PendingStrikeGroup p, double now)
            => group.IsNull || p.Play.Length == 0 || now - (double)p.Release!.Since >= TakesUpSeconds
               || world.HasComponent<BehaviorState>(group) && world.GetComponentRO<BehaviorState>(group).ActiveBehaviorHash != 0;

        private static PendingStrikeGroup With(PendingStrikeGroup p, HatchRelease r) => p with { Release = r };

        private static void Ask(EntityRepository world, Entity hq, OpeningDto hatch, OpeningVerb verb)
        {
            if (world.Bus.IsRegistered<OpeningRequestEvent>())
                world.Bus.Publish(new OpeningRequestEvent { Vehicle = hq, Man = hq, Verb = verb, DoorPlus1 = (byte)(hatch.Id + 1) });
        }

        /// <summary>The opening with <paramref name="id"/>: its slot and its entry.</summary>
        private static bool Hatch(EntityRepository world, Entity hq, int id, out int slot, out OpeningDto? hatch)
        {
            slot = -1; hatch = null;
            if (!Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(world, hq, out var t)) return false;
            var all = VehicleOpeningsCatalog.Of(t);
            for (int i = 0; i < all.Length; i++) if (all[i].Id == id) { slot = i; hatch = all[i]; return true; }
            return false;
        }

        private static float Speed(EntityRepository world, Entity e)
        {
            if (!world.IsComponentTypeRegistered<SimVelocity>() || !world.HasComponent<SimVelocity>(e)) return 0f;
            var l = world.GetComponentRO<SimVelocity>(e).Linear;
            return MathF.Sqrt(l.X * l.X + l.Y * l.Y);
        }
    }
}
