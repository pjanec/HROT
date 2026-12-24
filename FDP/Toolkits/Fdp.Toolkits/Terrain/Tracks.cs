using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.Interfaces;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>⭐ <c>CE-3613</c> (stage D1, 📄 docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.6a) — how a car runs on its track.</summary>
    public enum TrackKind : byte
    {
        /// <summary>A lift: straight up and down a shaft; its stops FOUND from the building (TR-2).</summary>
        Vertical = 0,
        /// <summary>A train: along its route (its <c>EditablePolyline</c>, local to where it was placed); every point a station (TR-3).</summary>
        Path = 1,
    }

    /// <summary>⭐ <c>CE-3613</c> — a car TYPE runs on a track (TKB <c>Gen.Track</c>): a lift car, a train car. Its cabin is the type's <see cref="DeckLayoutDto"/>.</summary>
    [Fdp.Toolkit.Tkb.Attributes.TkbDescriptor("Gen.Track")]
    public record TrackDto
    {
        /// <summary>Vertical (a lift) or Path (a train).</summary>
        public TrackKind Kind { get; init; }
        /// <summary>Its running speed (m/s).</summary>
        public float SpeedMps { get; init; } = 1.5f;
        /// <summary>0 = it moves only when called (a lift); &gt; 0 = it runs its route by itself, standing this long at each stop (a shuttle train).</summary>
        public float DwellSeconds { get; init; }
        /// <summary>How long its doors take to open or to close (s).</summary>
        public float DoorSeconds { get; init; } = 2f;
    }

    /// <summary>
    /// ⭐ <c>CE-3613</c> — this entity is a car on a track (from its type, <see cref="TrackDto"/>, on every node — the <see cref="TrackTkbTranslator"/>). Unmanaged, set at birth, never changed.
    /// </summary>
    [ComponentId(GlobalComponentIds.Track)]
    [DataPolicy(DataPolicy.Default)]
    public struct Track
    {
        /// <inheritdoc cref="TrackDto.Kind"/>
        public TrackKind Kind;
        /// <inheritdoc cref="TrackDto.SpeedMps"/>
        public float Speed;
        /// <inheritdoc cref="TrackDto.DwellSeconds"/>
        public float Dwell;
        /// <inheritdoc cref="TrackDto.DoorSeconds"/>
        public float DoorSeconds;
    }

    /// <summary>⭐ <c>CE-3614</c> — what a car's doors and wheels are doing.</summary>
    public enum TrackPhase : byte
    {
        /// <summary>Standing at a stop, doors shut, nothing to do.</summary>
        Idle = 0,
        /// <summary>Standing at a stop, its doors opening.</summary>
        Opening = 1,
        /// <summary>Standing at a stop, its doors open.</summary>
        Open = 2,
        /// <summary>Standing at a stop, its doors closing (they reopen if a doorway is not clear — TR-5).</summary>
        Closing = 3,
        /// <summary>Running to <see cref="TrackState.Target"/>, both doors shut.</summary>
        Moving = 4,
    }

    /// <summary>
    /// ⭐ <c>CE-3613</c> — where a car is on its track, and its calls. Added WITH its value by <c>TrackMotionSystem</c> on the car's owner the first tick it sees the car
    /// (<see cref="Origin"/> / <see cref="Yaw"/> = where it was placed: the track's frame, so its stops never drift as it moves). Unmanaged, recorded; ⛔ not saved in a
    /// scenario (derived from where the car stands).
    /// </summary>
    [ComponentId(GlobalComponentIds.TrackState)]
    [DataPolicy(DataPolicy.NoScenario)]
    [StructLayout(LayoutKind.Sequential)]
    public struct TrackState
    {
        /// <summary>Where the car was placed (its route's origin) and its heading (rad, CCW from +X).</summary>
        public Vector3 Origin;
        /// <inheritdoc cref="Origin"/>
        public float Yaw;
        /// <summary>Metres along its route from stop 0 (a lift: metres above its lowest stop).</summary>
        public float S;
        /// <summary>The stop it stands at, or <see cref="None"/> between stops.</summary>
        public byte At;
        /// <summary>The stop it runs to, or <see cref="None"/>.</summary>
        public byte Target;
        /// <summary>What its doors and wheels are doing.</summary>
        public TrackPhase Phase;
        /// <summary>How many calls are queued.</summary>
        public byte CallCount;
        /// <summary>Seconds in <see cref="Phase"/>.</summary>
        public float PhaseTime;
        /// <summary>Its speed along the track now (m/s): it starts and stops at <c>TrackMotionSystem.AccelMps2</c>.</summary>
        public float V;
        /// <summary>The queued calls, FIFO: stop i of the queue in bits 4i…4i+3 (up to <see cref="MaxCalls"/>).</summary>
        public ulong Calls;

        /// <summary>No stop.</summary>
        public const byte None = 255;
        /// <summary>The most calls queued at once (a stop already queued is not queued twice).</summary>
        public const int MaxCalls = 16;

        /// <summary>The call at queue position <paramref name="i"/>.</summary>
        public readonly byte CallAt(int i) => (byte)((Calls >> (4 * i)) & 0xF);

        /// <summary>Queue a call to <paramref name="stop"/> (false when it is already queued, the queue is full or the stop is out of range).</summary>
        public bool Enqueue(byte stop)
        {
            if (stop >= MaxCalls || CallCount >= MaxCalls) return false;
            for (int i = 0; i < CallCount; i++) if (CallAt(i) == stop) return false;
            Calls |= (ulong)stop << (4 * CallCount);
            CallCount++;
            return true;
        }

        /// <summary>Take the oldest call.</summary>
        public byte Dequeue()
        {
            byte first = CallAt(0);
            Calls >>= 4;
            CallCount--;
            return first;
        }
    }

    /// <summary>
    /// ⭐ <c>CE-3617</c> (D5) — a train's TRAILING car: it runs <see cref="Behind"/> metres behind <see cref="Leader"/> on the leader's route (the coupling), never on its own.
    /// Authored in the scenario. Unmanaged.
    /// </summary>
    [ComponentId(GlobalComponentIds.TrackCoupling)]
    [DataPolicy(DataPolicy.Default)]
    public struct TrackCoupling
    {
        /// <summary>The car in front (the lead car runs the route; a trailing car may lead another). ⭐ <c>CE-6625</c> (R-184) — an AUTHORED reference, so an
        /// <see cref="Fdp.Toolkit.Replication.EntityLink"/> (its network id + how it was authored), remapped by the ONE load walker; ⛔ was a local <see cref="Entity"/>
        /// handle — the scenario load resolved it in its scratch world, so a reloaded train's trailing car named the wrong entity (or none) and never moved
        /// (measured walking T17: car 1 live <c>[8,1]</c>, the coupling <c>[5,v1]</c>). Read it through <see cref="LeaderOf"/>.</summary>
        public Fdp.Toolkit.Replication.EntityLink Leader;
        /// <summary>Its origin's distance behind the leader's along the route (m).</summary>
        public float Behind;

        /// <summary>⭐ CE-6625 — the car in front on THIS node (the per-tick-safe resolver: the world's network map first); <see cref="Entity.Null"/> when the link names nothing alive here. 0 B.</summary>
        public static Entity LeaderOf(EntityRepository repo, in TrackCoupling c)
            => c.Leader.Ref.IsNone ? Entity.Null : Fdp.Toolkit.Replication.Services.NetworkIdResolver.ResolveNetworkId(repo, c.Leader.Ref.NetworkId);
    }

    /// <summary>
    /// ⭐ <c>CE-3613</c> (TR-4) — "car, come to stop <see cref="Stop"/>": raised by whoever calls (a man at a landing, a rider pressing a floor, an operator) on ITS node;
    /// the car's owner serves it (FIFO). ⛔ Never a write to the car (another entity — the parallel rule).
    /// </summary>
    [EventId(TerrainEventIds.TrackCall)]
    [StructLayout(LayoutKind.Sequential)]
    public struct TrackCallEvent
    {
        /// <summary>The car.</summary>
        public Entity Car;
        /// <summary>The stop (an index into <see cref="TrackStops.Of"/>).</summary>
        public byte Stop;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-3613</c> (TR-2, TR-3) — WHERE A CAR STOPS: the ONE function the mover, the bake's lift links and the rider read, so none of them can disagree.
    /// </summary>
    public static class TrackStops
    {
        /// <summary>How far out through its door (the car's +X) a lift's LANDING lies — where a man waits for it (m).</summary>
        public const float LandingOutM = 2.0f;
        /// <summary>How high a lift's shaft may reach over its foot (m).</summary>
        public const float MaxRiseM = 60f;
        /// <summary>A lift serves a level only with a ceiling over it within this (m): a storey's floor, never the roof.</summary>
        public const float MaxStoreyM = 6f;
        /// <summary>A level this far under the car's foot is still its lowest stop (m).</summary>
        public const float FootSlackM = 0.3f;

        /// <summary>The car's forward direction (its door side) for heading <paramref name="yaw"/>.</summary>
        public static Vector2 Forward(float yaw) => new(MathF.Cos(yaw), MathF.Sin(yaw));

        /// <summary>
        /// The stops of a car placed at <paramref name="origin"/> heading <paramref name="yaw"/>, into <paramref name="into"/> (cleared first), in order:
        /// <list type="bullet">
        /// <item><b>Vertical</b> — every storey level at its LANDING (<see cref="LandingOutM"/> out through its door) from its foot up to <see cref="MaxRiseM"/>,
        /// each with a ceiling over it (the roof is no stop); the stop is the car's own column at that level.</item>
        /// <item><b>Path</b> — every point of <paramref name="route"/> (offsets from the origin, as a feature's polyline), on the surface there nearest the origin's height.</item>
        /// </list>
        /// Allocation-free into a caller's list; at most <see cref="TrackState.MaxCalls"/> stops.
        /// </summary>
        public static void Of(TerrainWorld world, TrackKind kind, Vector3 origin, float yaw, IReadOnlyList<Vector2>? route, List<Vector3> into)
        {
            into.Clear();
            if (kind == TrackKind.Path)
            {
                if (route == null) return;
                for (int i = 0; i < route.Count && into.Count < TrackState.MaxCalls; i++)
                {
                    float x = origin.X + route[i].X, y = origin.Y + route[i].Y;
                    into.Add(new Vector3(x, y, world.SurfaceZ(x, y, origin.Z)));
                }
                return;
            }
            var landing = new Vector2(origin.X, origin.Y) + Forward(yaw) * LandingOutM;
            var levels = world.SurfacesAt(landing.X, landing.Y);
            for (int i = 0; i < levels.Length && into.Count < TrackState.MaxCalls; i++)
            {
                float z = levels[i];
                if (z < origin.Z - FootSlackM || z > origin.Z + MaxRiseM) continue;
                if (i + 1 >= levels.Length || levels[i + 1] - z > MaxStoreyM) continue;   // no ceiling over it: the roof
                into.Add(new Vector3(origin.X, origin.Y, z));
            }
        }

        /// <summary>Where a man waits for a vertical car at <paramref name="stop"/> (its landing).</summary>
        public static Vector3 Landing(Vector3 stop, float yaw)
        {
            var xy = new Vector2(stop.X, stop.Y) + Forward(yaw) * LandingOutM;
            return new Vector3(xy, stop.Z);
        }
    }

    /// <summary>⭐ <c>CE-3613</c> — a type with a <see cref="TrackDto"/> gets its <see cref="Track"/> at spawn on EVERY node (as <see cref="DeckLayoutTkbTranslator"/> gives the cabin).</summary>
    public sealed class TrackTkbTranslator : ITkbEntityTranslator
    {
        public IEnumerable<Type> GetConsumedDescriptors() { yield return typeof(TrackDto); }

        public IEnumerable<Type> GetProducedComponents() { yield return typeof(Track); }

        public void Inject(EntityRepository repo, Entity entity, TkbTemplate template)
        {
            if (template.GetDescriptor<TrackDto>() is not { } d || !repo.IsComponentTypeRegistered<Track>() || repo.HasComponent<Track>(entity)) return;
            repo.AddComponent(entity, new Track { Kind = d.Kind, Speed = d.SpeedMps, Dwell = d.DwellSeconds, DoorSeconds = d.DoorSeconds });
        }
    }
}
