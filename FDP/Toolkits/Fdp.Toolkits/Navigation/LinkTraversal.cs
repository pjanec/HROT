using System;
using System.Numerics;
using Fdp.Core;

namespace Fdp.Toolkit.Navigation
{
    /// <summary>
    /// ⭐⭐ <c>CE-13062</c> (📄 docs/designs/motion-models/DESIGN_Link_Traversal.md LT-1…LT-11) — a body CROSSING an off-mesh link over time: a trench edge
    /// (<see cref="TraversalKind.Climb"/>), a ladder (<see cref="TraversalKind.Ladder"/>), a low wall (<see cref="TraversalKind.Vault"/>), later a lift.
    /// ONE component for every crossing; its <see cref="Kind"/> picks a <see cref="TraversalProfile"/> (how long, what path, what posture).
    /// <para>⭐ While it is on him the walker's step moves him only along it (LT-2) and the stance system holds the profile's posture (LT-3); at its end he
    /// stands ON the mesh at the link's far end and takes the stance the brain REQUESTED (the body reads no threat — V-trench VT-17). His move stays
    /// Running. Only his going down ends it early (LT-5). Unmanaged, recorded, replicated (LT-8).</para>
    /// </summary>
    [ComponentId(GlobalComponentIds.LinkTraversal)]
    [DataPolicy(DataPolicy.Default)]
    public struct LinkTraversal
    {
        /// <summary>What is crossed (<see cref="TraversalKind"/>).</summary>
        public TraversalKind Kind;
        /// <summary>0 before the first step (the posture not yet set), 1 after; a lift's phases later (LT-10).</summary>
        public byte Phase;
        /// <summary>Where it starts (his feet at the link's near end).</summary>
        public Vector3 From;
        /// <summary>Where it ends (the link's far end, on the mesh).</summary>
        public Vector3 To;
        /// <summary>Seconds spent on it so far.</summary>
        public float Elapsed;
        /// <summary>Its length (s), from the profile.</summary>
        public float Duration;
        /// <summary>The trajectory he followed when it began, and the progress (m along it) at the link's far end — his move resumes there.</summary>
        public int TrajectoryId;
        /// <inheritdoc cref="TrajectoryId"/>
        public float ProgressAtEnd;
        /// <summary>⭐ <c>CE-13409</c> (APPENDED) — through a vehicle's door: the opening's id + 1 (0 = no door), and its side: 1 the vehicle's left, −1 its right.</summary>
        public byte OpeningIdPlus1;
        /// <inheritdoc cref="OpeningIdPlus1"/>
        public sbyte Side;
        /// <summary>⭐ <c>CE-13409</c> (APPENDED; on the wire as <c>EntityLinkTraversal.VehicleId</c>, CE-13433) — the vehicle whose door it is, where the crossing began: it stands meanwhile and never runs him over (§6h DB-4).</summary>
        public Fdp.Core.Entity Vehicle;
        /// <summary>⭐ <c>CE-13418</c> (APPENDED, ⛔ not on the wire: a replica's place and heading arrive as his transform) — a door's clip on this crossing: when (0…1) he moves between the two ends, and when he
        /// turns. <see cref="MovesTo"/> 0 = none stated.</summary>
        public float MovesFrom, MovesTo, TurnsFrom, TurnsTo;
        /// <summary>⭐ <c>CE-13418</c> (APPENDED, ⛔ not on the wire) — the way he faces at its start, and how far he turns (rad, in the world; + is left).</summary>
        public float YawFrom, YawTurn;

        /// <summary>0…1 along it.</summary>
        public readonly float Progress => Duration > 0f ? Math.Clamp(Elapsed / Duration, 0f, 1f) : 1f;
    }

    /// <summary>⭐ <c>CE-13062</c> — how one kind of link is crossed (data, one row per kind).</summary>
    public readonly record struct TraversalProfile(
        float UpSeconds, float DownSeconds, float MetresPerSecond, float MountSeconds,
        Fdp.Toolkit.Tkb.Domain.StanceId Posture, bool CanFire);

    /// <summary>⭐ <c>CE-13062</c> — the profiles and the crossing's path (DESIGN_Link_Traversal §2).</summary>
    public static class LinkTraversals
    {
        /// <summary>The trench edge (V-trench VT-11, VT-17): out <see cref="ClimbOutSeconds"/> up over the lip into a crouch (⭐ CE-12036, the tuned clip), in ~1 s sliding; LOW; no fire.</summary>
        public static readonly TraversalProfile Climb = new(ClimbOutSeconds, 1.0f, 0f, 0f, Fdp.Toolkit.Tkb.Domain.StanceId.Crouched, false);

        /// <summary>
        /// ⭐ <c>CE-12036</c> (unreal-ig; 🔒 user <c>2026-12-22</c>: <i>"developing the whole movement in unreal and then simply tell HROT how to move the character"</i> →
        /// <i>"can you implement the HROT backend change yourself"</i>) — the climb OUT is the clip tuned in the image generator's trench lab on HROT's own V (VT-1 / VT-2):
        /// up the wall, over the lip, into a crouch on the ground. Its timed points: when (a share of the time), how far his hips still are BEFORE the far end (m) and how
        /// far up he is (a share of the rise). The far end lies where the clip's crouch ends (<see cref="ClimbLinks.ReachOutM"/>: 0.45 m past the lip).
        /// </summary>
        public const float ClimbOutSeconds = 2.87f;
        private static readonly float[] ClimbOutT = { 0f, 0.10f, 0.20f, 0.30f, 0.40f, 0.50f, 0.60f, 0.70f, 0.80f, 0.90f, 1f };
        private static readonly float[] ClimbOutBackM = { 0.74f, 0.85f, 0.84f, 0.77f, 0.60f, 0.46f, 0.32f, 0.22f, 0.13f, 0.04f, 0f };
        private static readonly float[] ClimbOutRise = { 0f, 0.13f, 0.18f, 0.44f, 0.75f, 0.87f, 0.92f, 1f, 1f, 1f, 1f };
        /// <summary>A ladder (LT-4): mount and dismount ~1 s each, ~0.5 m/s on the rungs; UPRIGHT facing them; no fire (hands on the rungs).</summary>
        public static readonly TraversalProfile Ladder = new(0f, 0f, 0.5f, 1.0f, Fdp.Toolkit.Tkb.Domain.StanceId.Standing, false);
        /// <summary>A low wall (LT-11): ~0.8 s over it, posture kept (a crouched man vaults crouched).</summary>
        public static readonly TraversalProfile Vault = new(0.8f, 0.8f, 0f, 0f, Fdp.Toolkit.Tkb.Domain.StanceId.Crouched, false);

        /// <summary>⭐ CE-3735 (§9d BW-1) — over a boat's side: down to the water ~1.5 s, up onto the deck ~3 s; LOW (a man swings his legs over the gunwale); no fire.</summary>
        public static readonly TraversalProfile OverSide = new(3.0f, 1.5f, 0f, 0f, Fdp.Toolkit.Tkb.Domain.StanceId.Crouched, false);

        /// <summary>⭐ CE-13409 (Vehicle Appearance §6h) — in and out through a vehicle's door: upright, no fire. ⭐ CE-13418 — the length is the DOOR's (<c>OpeningDto.In</c> / <c>Out</c>, set where the crossing begins); these are a low car's.</summary>
        public static readonly TraversalProfile EnterVehicle = new(Fdp.Toolkit.Tkb.Domain.BoardingClipDto.Of(default, @out: false).Seconds, Fdp.Toolkit.Tkb.Domain.BoardingClipDto.Of(default, @out: false).Seconds, 0f, 0f, Fdp.Toolkit.Tkb.Domain.StanceId.Standing, false);
        /// <inheritdoc cref="EnterVehicle"/>
        public static readonly TraversalProfile ExitVehicle = new(Fdp.Toolkit.Tkb.Domain.BoardingClipDto.Of(default, @out: true).Seconds, Fdp.Toolkit.Tkb.Domain.BoardingClipDto.Of(default, @out: true).Seconds, 0f, 0f, Fdp.Toolkit.Tkb.Domain.StanceId.Standing, false);

        /// <summary>The profile of <paramref name="kind"/>; a kind with none (Walk, Door, Fly, Lift until stage D) is no timed crossing.</summary>
        public static TraversalProfile? Of(TraversalKind kind) => kind switch
        {
            TraversalKind.Climb => Climb,
            TraversalKind.Ladder => Ladder,
            TraversalKind.Vault or TraversalKind.Jump => Vault,
            TraversalKind.OverSide => OverSide,
            TraversalKind.EnterVehicle => EnterVehicle,
            TraversalKind.ExitVehicle => ExitVehicle,
            _ => null,
        };

        /// <summary>How close (m, horizontally) to a link's mark a walker begins the crossing.</summary>
        public const float StartReachM = 0.6f;

        /// <summary>⭐ <c>CE-16040</c> (user, <c>2026-12-28</c>) — how far across he moves WHILE RISING on an <see cref="TraversalKind.OverSide"/> climb (m).
        /// ⛔ Not a share of the span: a share makes a long crossing a shallow ramp, which is what the user saw as "float-walking" up a ramp that is not
        /// there. ⭐ A fixed short distance keeps the climb steep whatever the span — he goes up where he is, then walks.</summary>
        public const float ClimbSpanM = 0.35f;

        /// <summary>⭐ <c>CE-3734</c> — a crossing's mark is begun from beyond <see cref="StartReachM"/> (a big step) only when it lies within this height of him (m): the mark's own level, never the far end's.</summary>
        public const float StartLevelM = 0.75f;

        /// <summary>On a ladder, where the rungs stand between the link's two ends (a share of the way from the LOWER end): its bottom point is out in front of the wall, its top point in over the roof.</summary>
        public const float RungShare = 0.35f;

        /// <summary>A new crossing of <paramref name="kind"/> from <paramref name="from"/> to <paramref name="to"/>, or null when the kind is no timed crossing.</summary>
        public static LinkTraversal? Begin(TraversalKind kind, Vector3 from, Vector3 to, int trajectoryId, float progressAtEnd)
        {
            if (kind == TraversalKind.Lift) return LiftRide.Begin(from, to, trajectoryId, progressAtEnd);   // ⭐ CE-3616 (LT-10) — no clock: phases that wait on the car
            if (Of(kind) is not { } p) return null;
            float rise = MathF.Abs(to.Z - from.Z);
            float duration = p.MetresPerSecond > 0f ? 2f * p.MountSeconds + rise / p.MetresPerSecond : (to.Z > from.Z ? p.UpSeconds : p.DownSeconds);
            return new LinkTraversal { Kind = kind, From = from, To = to, Duration = duration, TrajectoryId = trajectoryId, ProgressAtEnd = progressAtEnd };
        }

        /// <summary>0 before <paramref name="from"/>, 1 after <paramref name="to"/>, even in between.</summary>
        private static float Between(float t, float from, float to) => to > from ? Math.Clamp((t - from) / (to - from), 0f, 1f) : t >= to ? 1f : 0f;

        /// <summary>
        /// Where he is <paramref name="t"/> (0…1) along the crossing:
        /// <list type="bullet">
        /// <item><b>Climb up</b> — ⭐ CE-12036: the tuned clip's points (up the wall, over the lip, into a crouch at the far end).</item>
        /// <item><b>Climb down</b> — he slides across and down together, falling faster at the end.</item>
        /// <item><b>Ladder</b> — he steps to the rungs (the mount), goes straight up or down them, steps off (the dismount).</item>
        /// <item><b>Vault</b> — an arc over the top, half a metre above the higher end.</item>
        /// </list>
        /// </summary>
        public static Vector3 At(in LinkTraversal c, float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            var a = new Vector2(c.From.X, c.From.Y); var b = new Vector2(c.To.X, c.To.Y);
            switch (c.Kind)
            {
                case TraversalKind.Ladder:
                {
                    bool up = c.To.Z >= c.From.Z;
                    var lowXy = up ? a : b; var highXy = up ? b : a;
                    var rung = Vector2.Lerp(lowXy, highXy, RungShare);
                    float m = c.Duration > 0f ? Ladder.MountSeconds / c.Duration : 0f;
                    if (t < m) { var xy = Vector2.Lerp(a, rung, t / m); return new Vector3(xy, c.From.Z); }
                    if (t > 1f - m) { var xy = Vector2.Lerp(rung, b, (t - (1f - m)) / m); return new Vector3(xy, c.To.Z); }
                    float s = (t - m) / MathF.Max(1e-4f, 1f - 2f * m);
                    return new Vector3(rung, c.From.Z + (c.To.Z - c.From.Z) * s);
                }
                case TraversalKind.EnterVehicle:   // ⭐ CE-13409 (§6h, step 2) — the IG's boarding lab: he stands at the door while it opens, moves into the seat, and sits while he pulls it shut
                case TraversalKind.ExitVehicle:    // — and out: he sits while it opens, gets out, and stands while he shuts it. ⭐ CE-13418 — when, by the door's own clip
                    return Vector3.Lerp(c.From, c.To, c.MovesTo > 0f ? Between(t, c.MovesFrom, c.MovesTo) : t);
                case TraversalKind.Vault:
                case TraversalKind.Jump:
                {
                    var xy = Vector2.Lerp(a, b, t);
                    float top = MathF.Max(c.From.Z, c.To.Z) + 0.5f;
                    float z = t < 0.5f ? c.From.Z + (top - c.From.Z) * (t * 2f) : top + (c.To.Z - top) * ((t - 0.5f) * 2f);
                    return new Vector3(xy, z);
                }
                default:
                    if (c.To.Z > c.From.Z && c.Kind == TraversalKind.Climb)   // ⭐ CE-12036 — a TRENCH climb out: the tuned clip's points (SUPERSEDES the hand-made shape below for it)
                    {
                        int k = 0; while (k + 2 < ClimbOutT.Length && t > ClimbOutT[k + 1]) k++;
                        float u = Math.Clamp((t - ClimbOutT[k]) / (ClimbOutT[k + 1] - ClimbOutT[k]), 0f, 1f);
                        float back = ClimbOutBackM[k] + (ClimbOutBackM[k + 1] - ClimbOutBackM[k]) * u;
                        float rise = ClimbOutRise[k] + (ClimbOutRise[k + 1] - ClimbOutRise[k]) * u;
                        var d = b - a; float span = d.Length();
                        var onPath = span > 1e-4f ? b - d / span * MathF.Min(back, span) : b;
                        var xy = t < ClimbOutT[1] ? Vector2.Lerp(a, onPath, t / ClimbOutT[1]) : onPath;   // from where he began (the boards' edge) to the clip's first point
                        return new Vector3(xy, c.From.Z + (c.To.Z - c.From.Z) * rise);
                    }
                    if (c.To.Z > c.From.Z)   // up over a boat's side (CE-3737), ⭐ CE-16040 — he climbs where he IS, then walks
                    {
                        // 🔒 USER, 2026-12-28, watching the Unreal render — of a man boarding from the water AND of a man already aboard walking up to a
                        //   gunner seat higher than the deck: "much steeper climb would be apreaciated in both cases as there is no visual ramp"; the men
                        //   were "float-walking". ⛔ The old shape rose the full height over a QUARTER OF THE WHOLE SPAN — a share, so the longer the
                        //   crossing the shallower the ramp (on a 16 m one he rose 0.85 m over 4 m: the "45 degree ramp" with nothing under it).
                        // ⭐ The rise is now a fixed SHORT DISTANCE in metres, so it is steep whatever the span — the same idea as StartReachM, and the
                        //   same shape the LADDER arm already has (mount, straight up the rungs, dismount).
                        const float Rise = 0.7f;
                        float span = Vector2.Distance(a, b);
                        float atTop = span > ClimbSpanM ? ClimbSpanM / span : 1f;
                        float across = t < Rise ? atTop * (t / Rise) : atTop + (1f - atTop) * ((t - Rise) / (1f - Rise));
                        return new Vector3(Vector2.Lerp(a, b, across), c.From.Z + (c.To.Z - c.From.Z) * MathF.Min(1f, t / Rise));
                    }
                    return new Vector3(Vector2.Lerp(a, b, t), c.From.Z + (c.To.Z - c.From.Z) * t * t);
            }
        }

        /// <summary>The way he faces on it: across the link; on a ladder, toward the rungs (from the lower end to the higher).</summary>
        public static Vector2 Facing(in LinkTraversal c)
        {
            var d = new Vector2(c.To.X - c.From.X, c.To.Y - c.From.Y);
            if (c.Kind == TraversalKind.Ladder && c.To.Z < c.From.Z) d = -d;
            return d.LengthSquared() > 1e-6f ? Vector2.Normalize(d) : Vector2.UnitX;
        }

        /// <summary>⭐ <c>CE-13418</c> — the way he faces <paramref name="t"/> (0…1) along it: through a vehicle's door he turns as its clip does (facing the door, then the car's way; or out of it and round to walk
        /// away); on every other crossing <see cref="Facing(in LinkTraversal)"/>.</summary>
        public static Vector2 Facing(in LinkTraversal c, float t)
        {
            if (c.Kind is not (TraversalKind.EnterVehicle or TraversalKind.ExitVehicle) || c.MovesTo <= 0f) return Facing(in c);
            float yaw = c.YawFrom + c.YawTurn * Between(t, c.TurnsFrom, c.TurnsTo);
            return new Vector2(MathF.Cos(yaw), MathF.Sin(yaw));
        }

        /// <summary>⭐ <c>CE-3724</c> — the link kinds a MAN crosses on a <see cref="LinkTraversal"/> (a climb, a ladder); a Jump link is the animals', crossed inline (LT-11). The ONE test, for the walker and the crowd.</summary>
        public static bool IsMansCrossing(TraversalKind kind) => kind == TraversalKind.Climb || kind == TraversalKind.Ladder || kind == TraversalKind.Lift   // ⭐ CE-3616 — and a lift's ride
                                                               || kind == TraversalKind.OverSide;   // ⭐ CE-3826 — and a SHORE link's climb out / drop in (Swimmers R2): the boat-side crossing, up or down

        /// <summary>
        /// ⭐ <c>CE-3724</c> (LT-7) — ONE TICK of a crossing, the ONE rule for every mover that carries one (the walker, <c>CarKinematicsSystem</c>; a crowd agent, <see cref="Systems.OffMeshLinkDetectionSystem"/>):
        /// the time on it advances by <paramref name="dt"/>, <paramref name="position"/> is where he is now (<see cref="At"/>; the far end once done), <paramref name="facing"/> the way he faces
        /// (<see cref="Facing"/>). Returns true when the crossing is over (the caller removes it); otherwise <paramref name="c"/> is the advanced value to store. Pure: no world, no allocation.
        /// </summary>
        public static bool Advance(ref LinkTraversal c, float dt, out Vector3 position, out Vector2 facing)
        {
            float elapsed = c.Elapsed + MathF.Max(dt, 0f);
            bool done = elapsed >= c.Duration;
            position = done ? c.To : At(in c, elapsed / c.Duration);
            facing = Facing(in c, done ? 1f : elapsed / c.Duration);
            c.Elapsed = elapsed; c.Phase = 1;
            return done;
        }

        /// <summary>⭐ LT-4 — may <paramref name="e"/> fire now? Not while on a crossing whose profile has his hands busy (a ladder, a climb) — ⭐ CE-13095 — nor
        /// while he SWIMS (<see cref="Fdp.Toolkit.Terrain.Swim"/>).</summary>
        public static bool HandsFree(EntityRepository repo, Entity e)
            => !Fdp.Toolkit.Terrain.Swim.IsSwimming(repo, e)
               && (!repo.IsComponentTypeRegistered<LinkTraversal>() || !repo.HasComponent<LinkTraversal>(e)
                   || (repo.GetComponentRO<LinkTraversal>(e) is var c && !InTheCabin(in c) && (Of(c.Kind) is not { } p || p.CanFire)));

        /// <summary>⭐ CE-3616 (behaviors' answer ④) — a lift rider who has ENTERED the cabin (Enter / Ride / Exit) does not fire: the closed cabin blocks it, and the
        /// weapon code gets ONE answer here instead of relying on sight (an open cage would fire through its frame). Waiting at the landing he may.</summary>
        public static bool InTheCabin(in LinkTraversal c)
            => c.Kind == TraversalKind.Lift && c.Phase is LiftRide.Enter or LiftRide.Ride or LiftRide.Exit;
    }
}
