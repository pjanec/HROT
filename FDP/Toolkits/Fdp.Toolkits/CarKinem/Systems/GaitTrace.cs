// ⛔ TEMP CE-13468 — a per-tick trace of named walkers (HROT_GAIT_TRACE=name1,name2); removed before the batch closes.
using System;
using System.Numerics;
using Fdp.Core;

namespace CarKinem.Systems
{
    internal static class GaitTrace
    {
        private static readonly string[]? Names = Environment.GetEnvironmentVariable("HROT_GAIT_TRACE")?.Split(',', StringSplitOptions.RemoveEmptyEntries);
        public static bool On => Names != null;
        private static readonly object Gate = new();
        [ThreadStatic] public static Vector2 Raw;
        [ThreadStatic] public static float Ahead;
        [ThreadStatic] public static bool Walking;

        public static void Line(EntityRepository repo, Entity e, float dt, float targetSpeed, Vector2 desired, Vector2 avoid, Vector2 fwd0, Vector2 fwd, float speed,
            bool aimed, bool looking, bool shortStep, bool lookStep, bool bent, bool kept, Vector2 p0, Vector2 p1)
        {
            string name = repo.HasComponent<Fdp.Core.EntityInfo>(e) ? repo.GetComponentRO<Fdp.Core.EntityInfo>(e).Name.ToString() : $"#{e.Index}";
            if (Array.IndexOf(Names!, "*") < 0 && Array.IndexOf(Names!, name) < 0) return;
            double t = Fdp.Toolkit.Time.SimClock.TotalTimeOf(repo);
            float h0 = MathF.Atan2(fwd0.Y, fwd0.X) * 57.2958f, h1 = MathF.Atan2(fwd.Y, fwd.X) * 57.2958f;
            var step = p1 - p0;
            string line = FormattableString.Invariant($"GAIT {t:F2} {name} dt={dt:F3} tgt={targetSpeed:F2} des=({desired.X:F2},{desired.Y:F2}) avo=({avoid.X:F2},{avoid.Y:F2}) h {h0:F0}->{h1:F0} spd={speed:F3} raw=({Raw.X:F2},{Raw.Y:F2}) ahead={Ahead:F2} {(Walking ? "W" : "S")} p=({p1.X:F2},{p1.Y:F2}) step=({step.X:F3},{step.Y:F3}) {(aimed ? "AIM " : "")}{(looking ? "LOOK " : "")}{(shortStep ? "SHORT " : "")}{(lookStep ? "LOOKSTEP " : "")}{(bent ? "BENT " : "")}{(kept ? "KEPT" : "")}");
            lock (Gate) Console.Error.WriteLine(line);
            Raw = default; Ahead = 0f; Walking = false;
        }
    }
}
