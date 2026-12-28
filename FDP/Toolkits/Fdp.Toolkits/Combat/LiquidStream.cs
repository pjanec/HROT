using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fdp.Core;

namespace Fdp.Toolkit.Combat
{
    /// <summary>⭐ <c>CE-3909</c> (R-3136) — where a liquid stream came down.</summary>
    public enum StreamLanding : byte
    {
        /// <summary>No stream (inactive).</summary>
        None = 0,
        /// <summary>It fell on open ground short of its aim (the ground stopped it).</summary>
        Ground = 1,
        /// <summary>A building's wall (or a solid obstacle) stopped it, outside.</summary>
        Wall = 2,
        /// <summary>It came down INSIDE a building — through a window, a door, a breach: <see cref="LiquidStream.Building"/> / <see cref="LiquidStream.Room"/> say where.</summary>
        Inside = 3,
        /// <summary>It reached its aim in the open.</summary>
        Aim = 4,
        /// <summary>It came down on a water surface.</summary>
        Water = 5,
    }

    /// <summary>
    /// ⭐⭐ <c>CE-3909</c> (📄 docs/designs/weapons/DESIGN_Flame_Weapons.md §9.8; user ruling R-3136: <i>"HROT needs to calculate and send the point where the arc ends …
    /// it must come precalculated from HROT … it must be able to end up inside a room through a building window, door or a hole"</i> · <i>"flamethrower is no straight line
    /// either … the new component is needed for telling where the stream ends, and yes it can contain the whole arc parameters"</i>) — a unit's LIQUID STREAM, a flame's
    /// burning fuel or a hose's water, as THE owner computed it: the arc (<see cref="Origin"/> + <see cref="Velocity"/>·t − ½·9.81·t², t ∈ [0, <see cref="FlightSeconds"/>])
    /// and where it ENDS (<see cref="Landing"/>, <see cref="LandedOn"/>, the room). ONE unmanaged component on the thrower, kept and flipped (<see cref="Active"/>) — never
    /// added and removed per burst; written only by the MUSCLE (<c>LiquidStreamSystem</c> in <c>DamageAssessmentModule</c>, the muscle group) from the brain's intent (aim, mount, trigger), recorded, replicated as
    /// <c>dtLiquidStream</c>, so every node and the image generator read the SAME arc and end — nothing re-traces it. ⛔ not saved (a scenario starts unlit).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.LiquidStream)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct LiquidStream
    {
        /// <summary>1 while the stream flows, 0 when it is off (the other fields keep the last stream).</summary>
        public byte Active;
        /// <summary>0 flame (burning fuel), 1 water (<see cref="FlameJets.StreamKind"/>).</summary>
        public byte Kind;
        /// <summary>The weapon mount (0 = primary).</summary>
        public byte Mount;
        /// <summary>Where it came down (<see cref="StreamLanding"/>).</summary>
        public byte LandedOn;
        /// <summary>The nozzle, world metres.</summary>
        public WorldPoint Origin;
        /// <summary>The launch velocity (m/s, world).</summary>
        public Vector3 Velocity;
        /// <summary>Seconds of flight from the nozzle to <see cref="Landing"/>.</summary>
        public float FlightSeconds;
        /// <summary>Where the stream ends (world metres).</summary>
        public WorldPoint Landing;
        /// <summary>The building it came down in or against (−1 none) and, inside, the room (−1 none) — the terrain's indices (<c>BuildingLayout.Rooms</c>).</summary>
        public int Building, Room;
        /// <summary>Water: litres per second · the radius it wets where it lands (m). Flame: 0 · the radius it splashes burning fuel (m).</summary>
        public float FlowLps, SplashRadiusM;
        /// <summary>Flame: 0..1 how hard it burns · how long what it lights burns (s). Water: 0 · 0.</summary>
        public float Intensity, BurnSeconds;
        /// <summary>The stream's spread (radians: the half-angle its width grows by along the arc).</summary>
        public float HalfAngleRad;

        public readonly bool IsActive => Active != 0;
        public readonly bool IsWater => Kind == (byte)FlameJets.StreamKind.Water;
        public readonly bool IsFlame => Kind == (byte)FlameJets.StreamKind.Flame;

        /// <summary>The stream at <paramref name="t"/> seconds from the nozzle (the arc formula every reader uses).</summary>
        public readonly Vector3 At(float t) => StreamArc.Point((Vector3)Origin, Velocity, t);

        /// <summary>Same stream (the writer sets the record only when it changed — no version bump on a steady frame).</summary>
        public readonly bool SameAs(in LiquidStream o)
            => Active == o.Active && Kind == o.Kind && Mount == o.Mount && LandedOn == o.LandedOn && Origin.Equals(o.Origin) && Velocity == o.Velocity
               && FlightSeconds == o.FlightSeconds && Landing.Equals(o.Landing) && Building == o.Building && Room == o.Room && FlowLps == o.FlowLps
               && SplashRadiusM == o.SplashRadiusM && Intensity == o.Intensity && BurnSeconds == o.BurnSeconds && HalfAngleRad == o.HalfAngleRad;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-3909</c> — THE stream law, once: the low ballistic arc to the aim (<see cref="StreamArc"/>), traced piece by piece against the world's sight line (live doors,
    /// windows, breaches — <c>EqsTerrainSight</c>), and what it came down on. Read by the writer (<c>LiquidStreamSystem</c>) and nothing else that decides; a renderer with no
    /// component (an old recording) may call it too.
    /// </summary>
    public static class LiquidStreams
    {
        /// <summary>⭐ How far below its aim a stream is followed (m): it flies on past the aim point (a window, a man) until something stops it, at most this far down.</summary>
        public const float PastAimDropM = 1f;

        /// <summary>The descending time at which the arc reaches height <paramref name="z"/> (≥ <paramref name="time"/>, the aim's).</summary>
        public static float PastAim(Vector3 origin, Vector3 velocity, float time, float z)
        {
            const float g = 9.81f;
            float c = origin.Z - z, disc = velocity.Z * velocity.Z + 2f * g * c;
            if (disc < 0f) return time;
            float t = (velocity.Z + MathF.Sqrt(disc)) / g;
            return t > time ? t : time;
        }

        /// <summary>⭐ The widest a stream is on its way (m, radius): a liquid stream stays a rod in flight — the half-angle widens it only up to this.</summary>
        public const float StreamRadiusMaxM = 1.5f;
        /// <summary>⭐ The widest burning fuel splashes where it lands (m, radius).</summary>
        public const float FlameSplashMaxM = 2f;

        /// <summary>Halvings of the stopped piece (the end's precision).</summary>
        public const int RefineSteps = 5;

        /// <summary>How far past the stopped piece a wall is looked for (m).</summary>
        public const float WallProbeM = 0.6f;

        /// <summary>The sight line the arc asks of each piece: none ⇒ every piece is clear.</summary>
        public struct SightLine : StreamArc.ILine
        {
            public Fdp.Toolkit.Spatial.Eqs.ILosService? Sight;
            public bool Clear(Vector3 a, Vector3 b) => Sight == null || Sight.HasLineOfSight(a, b);
        }

        /// <summary>The arc from <paramref name="origin"/> to <paramref name="aim"/> at <paramref name="speed"/>: its launch, its flight to where it comes down, where, and
        /// whether something stopped it (the next piece's end, inside the obstacle, when it did).</summary>
        public static (Vector3 Velocity, float FlightSeconds, Vector3 Landing, bool Stopped, Vector3 Beyond) Trace(Vector3 origin, Vector3 aim, float speed, Fdp.Toolkit.Spatial.Eqs.ILosService? sight)
        {
            StreamArc.Launch(origin, aim, speed, out var velocity, out float time);
            if (sight != null) time = PastAim(origin, velocity, time, aim.Z - PastAimDropM);   // ⭐ a stream does not stop at its aim: through the window it was aimed at, on to what it hits (no world to fly into ⇒ the aim)
            var line = new SightLine { Sight = sight };
            var at = StreamArc.Landing(origin, velocity, time, ref line, out _, out int pieces);
            bool stopped = pieces < StreamArc.Segments;
            float ta = time * pieces / StreamArc.Segments;
            if (!stopped) return (velocity, ta, at, false, at);
            // ⭐ the stopped piece is BISECTED (5 halvings: ~3 % of a piece) so the end lies at the obstacle, not up to a piece short of it — where the fire is put out
            float tb = time * (pieces + 1) / StreamArc.Segments;
            for (int k = 0; k < RefineSteps; k++)
            {
                float tm = 0.5f * (ta + tb);
                if (line.Clear(StreamArc.Point(origin, velocity, ta), StreamArc.Point(origin, velocity, tm))) ta = tm; else tb = tm;
            }
            return (velocity, ta, StreamArc.Point(origin, velocity, ta), true, StreamArc.Point(origin, velocity, tb));
        }

        /// <summary>
        /// ⭐ What the stream came down on: INSIDE a house when the landing is in its footprint (the room by the CE-3906 rule, <c>BuildingFires.RoomOf</c>) · a WALL when
        /// an obstacle stopped it and the piece beyond enters a footprint · WATER on a water surface · GROUND when the ground stopped it · AIM when it reached its aim.
        /// </summary>
        public static StreamLanding Classify(Fdp.Toolkit.Terrain.TerrainWorld? terrain, Vector3 landing, bool stopped, Vector3 beyond, out int building, out int room)
        {
            building = -1; room = -1;
            if (terrain != null && terrain.Buildings.Count > 0)
            {
                int inside = Fdp.Toolkit.Terrain.BuildingLayoutCache.BuildingAt(terrain, new Vector2(landing.X, landing.Y), landing.Z);
                if (inside >= 0)
                {
                    building = inside;
                    room = Fdp.Toolkit.Terrain.BuildingFires.RoomOf(Fdp.Toolkit.Terrain.BuildingLayoutCache.Of(terrain, inside), landing + new Vector3(0f, 0f, 1f));
                    return StreamLanding.Inside;
                }
                if (stopped)
                {
                    // the obstacle lies in the piece landing → beyond; a wall's centre line can sit just past its end (📌 a 0.3 m wall on the footprint's edge), so probe a little on
                    var d = beyond - landing;
                    var probe = d.LengthSquared() > 1e-6f ? beyond + Vector3.Normalize(d) * WallProbeM : beyond;
                    int wall = Fdp.Toolkit.Terrain.BuildingLayoutCache.BuildingAt(terrain, new Vector2(probe.X, probe.Y), probe.Z);
                    if (wall >= 0) { building = wall; return StreamLanding.Wall; }
                }
            }
            if (terrain != null && terrain.SurfaceTypeAt(landing.X, landing.Y) == Fdp.Toolkit.Terrain.TerrainSurfaceType.Water) return StreamLanding.Water;
            return stopped ? StreamLanding.Ground : StreamLanding.Aim;
        }

        /// <summary>⭐ The stream of <paramref name="jet"/> from <paramref name="thrower"/>, as THE owner writes it (active).</summary>
        public static LiquidStream Of(EntityRepository repo, Entity thrower, in FlameJets.Jet jet, Fdp.Toolkit.Spatial.Eqs.ILosService? sight, Fdp.Toolkit.Terrain.TerrainWorld? terrain)
        {
            var origin = FlameJets.Origin(repo, thrower, in jet);
            var t = Trace(origin, (Vector3)jet.AimPoint, jet.StreamSpeedMps, sight);
            var on = Classify(terrain, t.Landing, t.Stopped, t.Beyond, out int building, out int room);
            bool water = jet.Kind == FlameJets.StreamKind.Water;
            float along = Vector3.Distance(origin, t.Landing);
            return new LiquidStream
            {
                Active = 1, Kind = (byte)jet.Kind, Mount = (byte)Math.Clamp(jet.Mount, 0, 255), LandedOn = (byte)on,
                Origin = (WorldPoint)origin, Velocity = t.Velocity, FlightSeconds = t.FlightSeconds, Landing = (WorldPoint)t.Landing,
                Building = building, Room = room,
                FlowLps = water ? jet.FlowLps : 0f,
                SplashRadiusM = water ? jet.SplashRadiusM : Math.Clamp(MathF.Tan(jet.HalfAngleRad) * along, 1f, FlameSplashMaxM),   // a flame splashes as wide as its stream has spread, 1 … 2 m
                Intensity = water ? 0f : jet.Intensity, BurnSeconds = water ? 0f : jet.BurnSeconds, HalfAngleRad = jet.HalfAngleRad,
            };
        }
    }
}
