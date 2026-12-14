using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;

namespace Hrot.UI.Common.Audio
{
    /// <summary>
    /// ⭐ CE-1120 (docs/designs/audio/DESIGN_FPS_Audio.md AU-10, §1 module diagram) — the shots and bursts of the world, as the map host's
    /// <c>EffectSpawnSystem</c> reads them (it already sees every fire and detonation event, VE-A): queued here for the
    /// <see cref="AudioLayer"/> to drain each frame. It exists ONLY while the layer listens (<see cref="Listen"/> … <see cref="Release"/>),
    /// so a host that never possesses pays nothing; capped so a stalled layer cannot grow it. Held beside the world (one per world), like
    /// <c>RecentShots</c> — presentation memory, never saved or sent.
    /// </summary>
    public sealed class SoundEvents
    {
        /// <summary>A shot as the spawner saw it. ⭐ R-1066 — <paramref name="WeaponType"/> is the weapon's sound type (<c>SoundTkbCatalog.WeaponTypeOf</c>, resolved when it was queued); 0 = none.</summary>
        public readonly record struct Shot(Entity Shooter, int Mount, Vector3 At, long Ammo, float DamagePerHit, bool Automatic, long ShooterType, long WeaponType = 0);

        /// <summary>A detonation: where, of what, and whether it hit a body (a soft impact) or the world.</summary>
        public readonly record struct Burst(Vector3 At, long Ammo, float Damage, bool HitBody);

        /// <summary>⭐ CE-4600 (B-3b, V-17) — a barrier a vehicle broke (or bumped open, <paramref name="Heavy"/> false): where.</summary>
        public readonly record struct Crash(Vector3 At, bool Heavy);

        /// <summary>⭐ CE-5034 (glass windows GW-3, D-8) — a pane shattered at <paramref name="At"/> (the window's centre).</summary>
        public readonly record struct Glass(Vector3 At);

        /// <summary>The most of each kept between two frames.</summary>
        public const int Cap = 256;

        private readonly object _gate = new();
        private SoundEvents? _taken;
        public List<Shot> Shots { get; private set; } = new();
        public List<Burst> Bursts { get; private set; } = new();
        public List<Crash> Crashes { get; private set; } = new();
        public List<Glass> Glasses { get; private set; } = new();

        /// <summary>⭐ R-4277 — what was queued since the last call, as a queue of its own; the writer (the effect spawner on the NODE's thread in the threaded editor) goes on into fresh lists. Reused: no allocation once warm.</summary>
        public SoundEvents Drain()
        {
            lock (_gate)
            {
                var t = _taken ??= new SoundEvents();
                t.Shots.Clear(); t.Bursts.Clear(); t.Crashes.Clear(); t.Glasses.Clear();
                (t.Shots, Shots) = (Shots, t.Shots); (t.Bursts, Bursts) = (Bursts, t.Bursts); (t.Crashes, Crashes) = (Crashes, t.Crashes); (t.Glasses, Glasses) = (Glasses, t.Glasses);
                return t;
            }
        }

        /// <summary>⭐ R-4277 — how many of each the spawner ever queued (the verify run's diagnostics).</summary>
        public int ShotsQueued, CrashesQueued, GlassesQueued;

        public void Add(in Shot s) { lock (_gate) { ShotsQueued++; if (Shots.Count < Cap) Shots.Add(s); } }
        public void Add(in Burst b) { lock (_gate) { if (Bursts.Count < Cap) Bursts.Add(b); } }
        public void Add(in Crash c) { lock (_gate) { CrashesQueued++; if (Crashes.Count < Cap) Crashes.Add(c); } }
        public void Add(in Glass g) { lock (_gate) { GlassesQueued++; if (Glasses.Count < Cap) Glasses.Add(g); } }

        public void Clear() { lock (_gate) { Shots.Clear(); Bursts.Clear(); Crashes.Clear(); Glasses.Clear(); } }

        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<EntityRepository, SoundEvents> ByWorld = new();

        /// <summary>The world's queue while a listener is on; null otherwise — the spawner's one cheap check.</summary>
        public static SoundEvents? Of(EntityRepository world)
            => ByWorld.TryGetValue(world, out var e) ? e
             : Hrot.Common.Infrastructure.StagedPresentation.PresentationOf(world) is { } a && ByWorld.TryGetValue(a, out var staged) ? staged : null;   // ⭐ R-4277 — the threaded editor: the spawner runs on S, the layer listens on A

        /// <summary>The listener starts: the queue exists from now on.</summary>
        public static SoundEvents Listen(EntityRepository world) => ByWorld.GetValue(world, _ => new SoundEvents());

        /// <summary>The listener stops: the queue is gone and the spawner stops filling it.</summary>
        public static void Release(EntityRepository world) => ByWorld.Remove(world);
    }
}
