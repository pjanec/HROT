using System.Runtime.InteropServices;
using Fbt;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Perception.Components;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>⭐ <c>CE-13030</c> — the posture's sky-watch parameter: 1 = he is his fireteam's sky watcher (the order's <c>skyWatch</c>).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct SkyWatchParams
    {
        public byte On;
    }

    /// <summary>⭐ <c>CE-13030</c> — whether this run set the mark (so leaving the posture clears only a mark it set).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct SkyWatchState
    {
        public byte Marked;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13030</c> (D-16, user `2026-12-22`: "approved as proposed"; 📄 docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §6.2a) — THE SKY
    /// WATCH, beside the posture's work (as its eyes are, <see cref="LookNodes.Look"/>): the man his squad names as his fireteam's sky watcher keeps the
    /// <see cref="AirWatch"/> mark on HIMSELF while he holds his post; the perception stage then acquires an AIRCRAFT for him after a quarter of the dwell
    /// (<c>Acquisition.AirWatchDwellFactor</c>), and his existing <c>AirThreat</c> edge tells the squad. Not the watcher (the rota handed the watch on) ⇒
    /// the mark off. Always Running.
    /// <para>⭐ The parallel rule: it writes his OWN entity only, a missing component ADDED with its final value (D-31). The brain reads no terrain or sky
    /// (R-2037): the effect is the perception stage's. 0 B.</para>
    /// </summary>
    public static class SkyWatchNodes
    {
        [SharedAiAction]
        public static NodeStatus Watch(ref SkyWatchParams p, ref SkyWatchState ws, Entity self, EntityRepository world)
        {
            if (!world.IsComponentTypeRegistered<AirWatch>()) return NodeStatus.Running;
            byte want = p.On != 0 ? (byte)1 : (byte)0;
            Set(world, self, want);
            ws.Marked = want;
            return NodeStatus.Running;
        }

        /// <summary>Leaving the posture: a mark this run set goes off (the watcher's next order sets it again).</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.SkyWatchNodes.Watch")]
        public static void Deactivate_Watch(ref SkyWatchParams p, ref SkyWatchState ws, Entity self, EntityRepository world)
        {
            if (ws.Marked != 0 && world.IsComponentTypeRegistered<AirWatch>()) Set(world, self, 0);
            ws = default;
        }

        private static void Set(EntityRepository world, Entity self, byte on)
        {
            if (!world.HasComponent<AirWatch>(self))
            {
                if (on != 0) world.AddComponent(self, new AirWatch { On = on });   // ⭐ D-31 — added WITH its final value
                return;
            }
            if (world.GetComponentRO<AirWatch>(self).On != on) world.GetComponentRW<AirWatch>(self).On = on;
        }
    }
}
