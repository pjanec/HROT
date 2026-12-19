using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Perception.LineOfSight;
using Fdp.Toolkit.Physics.BodyParts;
using Fdp.Toolkit.World;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Combat
{
    /// <summary>
    /// ⭐⭐ <c>CE-3136</c> P-2 (peek-and-fire D1, revised `2026-10-09` by the user) — WHERE an aimed round aims at an entity.
    /// 🔒 User: <i>"aiming at highest point meant we wont hit, we need to aim in between the lowest seen body part and highest
    /// one"</i> · <i>"if the body is hidden behind a weak penetrable obstacle, we could aim to body center if we know where the
    /// target is"</i>. In order:
    /// <list type="number">
    ///   <item>the <b>middle</b> when the shooter's eye sees it — for a person his CHEST, where his pose puts it (<see cref="Middle"/>,
    ///     <c>CE-2325</c>); a vehicle the middle of its hull;</item>
    ///   <item>the <b>middle</b> when what hides it is WEAK: a round of this <paramref name="penetration"/> carried there through the
    ///     terrain (<see cref="TerrainPenetration.Carry"/>, the one penetration rule) arrives with at least
    ///     <see cref="ShootThroughMinFraction"/> of its damage;</item>
    ///   <item>else the <b>middle of the SEEN part</b> of the body: halfway between its lowest and highest visible heights, each edge
    ///     refined between the body samples by bisection (a crouched man behind a 0.9 m sill ⇒ ≈ 0.95 m, the band over the sill);</item>
    ///   <item>nothing seen ⇒ the middle (the sight gate, D4, normally prevents this).</item>
    /// </list>
    /// </summary>
    public static class AimPoint
    {
        /// <summary>A hidden middle is shot THROUGH when at least this share of the round's damage arrives there.</summary>
        public const float ShootThroughMinFraction = 0.5f;

        /// <summary>Bisection steps per visible edge (body samples are ≥ 0.15 m apart ⇒ ≤ 1 cm).</summary>
        private const int EdgeSteps = 5;

        /// <summary>
        /// ⭐ WL-2 — the target's MIDDLE: a person's CHEST for his pose (<see cref="Chest"/>, CE-2325), a vehicle's position raised to
        /// half its hull (CE-3116). The ONE place both the round (<c>FireProcessingSystem</c>) and the turret (<c>BallisticAim</c>) take
        /// it from, so the gun points where the round will go.
        /// </summary>
        public static Vector3 Middle(EntityRepository repo, Entity target, out StanceId stance, out float hullHeight)
        {
            var tf = repo.GetComponent<SimTransform>(target);
            var at = tf.Position;
            stance = HitModel.LogicalStance(repo, target);
            hullHeight = Fdp.Toolkit.Physics.Components.PhysicsColliderReaders.HullHeight(repo, target);
            if (hullHeight > 0f)
            {
                at.Z += TerrainWorldLosStrategy.AimHeightFor(repo, target, stance, hullHeight);
                return at;
            }
            // ⭐⭐ CE-2325 (R-2064) — a PERSON is aimed at his CHEST, where it really is: his pose's torso, part way to its head, from
            //   the same boxes his hits are taken on (PersonBody — the drawn figure). ⛔ SUPERSEDED: half the eye height — 0.85 m
            //   standing, 0.55 m crouched: the crotch and the hips, under a window's sill.
            var chest = Chest(PersonBody.PoseOf(repo, target)) * PersonBody.ScaleOf(Fdp.Toolkit.Physics.Components.PhysicsColliderReaders.Height(repo, target));
            at += Vector3.Transform(chest, tf.Rotation);
            // ⭐ CE-3257 (BR-5, LN-6) — a LEANING man: the chest of the half he shows
            at += Leans.AimOffset(repo, target, stance, chest.Z, TerrainWorldLosStrategy.EyeHeightFor(repo, target, stance));
            return at;
        }

        /// <summary>How far from the torso's centre toward the head's the chest lies (0 = the torso's centre, 1 = the head's).</summary>
        public const float ChestTowardHead = 0.35f;

        /// <summary>
        /// ⭐ <c>CE-4622</c> K-3 (Checkpoint CP-7, KV-3) — where a VEHICLE's ENGINE is, in the world: the middle of its body profile's engine region (the third
        /// of the main hull box at the engine END, <c>VehicleBody</c> S2-4: beyond ⅙ of the length from the centre), at a third of its height. Null when its type
        /// states no engine end (a person, a weapon, an aircraft). The disabling shots aim here.
        /// </summary>
        public static Vector3? Engine(EntityRepository repo, Entity vehicle)
        {
            if (!repo.HasComponent<SimTransform>(vehicle) || !CombatTkb.TryGetTemplate(repo, vehicle, out var template)) return null;
            if (Fdp.Toolkit.Physics.BodyParts.VehicleBody.Of(template) is not { } shape || shape.EngineEnd == Fdp.Toolkit.Physics.BodyParts.EngineEnd.None) return null;
            float length = shape.Size.X;
            if (repo.IsComponentTypeRegistered<global::CarKinem.Core.VehicleParams>() && repo.HasComponent<global::CarKinem.Core.VehicleParams>(vehicle)
                && repo.GetComponentRO<global::CarKinem.Core.VehicleParams>(vehicle).Length > 0f)
                length = repo.GetComponentRO<global::CarKinem.Core.VehicleParams>(vehicle).Length;
            float along = (shape.EngineEnd == Fdp.Toolkit.Physics.BodyParts.EngineEnd.Front ? 1f : -1f) * length / 3f;
            ref readonly var t = ref repo.GetComponentRO<SimTransform>(vehicle);
            return t.Position + Vector3.Transform(new Vector3(along, 0f, shape.Size.Z / 3f), t.Rotation);
        }

        /// <summary>
        /// ⭐ <c>CE-2325</c> (R-2064) — the CHEST of <paramref name="pose"/>, in the body frame of the reference figure: the torso box's centre,
        /// <see cref="ChestTowardHead"/> of the way to the head's (≈ 1.23 m standing aimed, 0.89 m crouched; on the lying torso when prone).
        /// </summary>
        public static Vector3 Chest(PersonPose pose)
        {
            Vector3 torso = default, head = default;
            foreach (var box in PersonBody.Boxes(pose))
            {
                if (box.Part == PersonPart.Torso) torso = box.Centre;
                else if (box.Part == PersonPart.Head) head = box.Centre;
            }
            return torso + (head - torso) * ChestTowardHead;
        }

        /// <summary>⭐ CE-1125 — <paramref name="point"/> in <paramref name="unit"/>'s own frame (its position and rotation), so a point the
        /// operator's crosshair put on him can be carried as he moves (<see cref="FromUnitFrame"/>).</summary>
        public static Vector3 ToUnitFrame(EntityRepository repo, Entity unit, Vector3 point)
        {
            if (!repo.HasComponent<SimTransform>(unit)) return point;
            var t = repo.GetComponentRO<SimTransform>(unit);
            return Vector3.Transform(point - t.Position, Quaternion.Inverse(t.Rotation));
        }

        /// <summary>⭐ CE-1125 — a point held in <paramref name="unit"/>'s frame (<see cref="ToUnitFrame"/>), back in the world.</summary>
        public static Vector3 FromUnitFrame(EntityRepository repo, Entity unit, Vector3 local)
        {
            if (!repo.HasComponent<SimTransform>(unit)) return local;
            var t = repo.GetComponentRO<SimTransform>(unit);
            return t.Position + Vector3.Transform(local, t.Rotation);
        }

        /// <summary>
        /// ⭐ CE-1126 (DESIGN_Entity_Control §8g F-5) — where an operator's shot locked on <paramref name="unit"/> goes: the point the crosshair
        /// put on one of his PARTS (the crosshair meets the round's own boxes now), carried with him; his <see cref="Middle"/> only when the
        /// shot names him and no point. ⛔ The 1.5 m "is it on him" test (CE-1125) is gone: it covered a crosshair box that disagreed with the
        /// parts. 🔒 User, 2026-10-16: <i>"the 1.5m hardcoded threshold also looks suspicious"</i>.
        /// </summary>
        public static Vector3 Operator(EntityRepository repo, Entity unit, Vector3 crosshair)
            => crosshair != Vector3.Zero ? crosshair : Middle(repo, unit, out _, out _);

        public static Vector3 For(ISimulationView view, IWorldQuery? world, Vector3 eye, Vector3 middle,
            Entity target, StanceId stance, float hullHeight, float penetration, List<Vector3> scratch)
        {
            if (world == null) return middle;
            if (world.SightBlocked(eye, middle) && ShootsThrough(world, eye, middle, penetration)) return middle;
            BodyProfile.Points(view, target, stance, hullHeight, scratch);   // ascending heights
            return Resolve(world, eye, middle, penetration, scratch);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-8315</c> (user, 2026-11-20: "aim") — where a BLIND round at an UNSEEN spot is aimed: the spot + <paramref name="height"/>
        /// (the blind aim height); but when that line is blocked and the spot is INSIDE a building, the nearest opening of that building on the
        /// spot's storey (a window, a door, a gap) that the shooter's eye reaches — at the spot's chest height, kept inside the opening. A man
        /// suppressing a defender he knows is upstairs fires through the window, not into the wall under it. 📐 live ia-house-hunt: the spot
        /// + 0.5 m sat under the upstairs sill, every round struck the wall and the defender, never suppressed, shot the attacker as he ran in.
        /// No world / no terrain / not in a building / no opening reached ⇒ the spot + height, as before.
        /// </summary>
        public static Vector3 BlindAt(EntityRepository repo, IWorldQuery? world, Vector3 eye, Vector3 feet, float height)
        {
            var point = feet with { Z = feet.Z + height };
            if (world == null || !world.SightBlocked(eye, point)) return point;
            if (!repo.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() || repo.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() is not { } terrain) return OverCover(world, eye, feet);
            int building = Fdp.Toolkit.Terrain.BuildingLayoutCache.BuildingAt(terrain, new Vector2(feet.X, feet.Y), feet.Z);   // ⭐ CE-3597 (A5) — at his height
            if (building < 0) return OverCover(world, eye, feet);
            float best = float.MaxValue;
            var aim = point;
            var panels = terrain.Panels;
            for (int pi = 0; pi < panels.Count; pi++)
            {
                var panel = panels[pi];
                if (panel.Building != building || panel.Openings.Count == 0) continue;
                float length = Vector2.Distance(panel.A, panel.B);
                if (length < 1e-3f) continue;
                for (int oi = 0; oi < panel.Openings.Count; oi++)
                {
                    var op = panel.Openings[oi];
                    if (op.HeadZ < feet.Z + StoreyBandLow || op.SillZ > feet.Z + StoreyBandHigh) continue;   // another storey's opening
                    var centre3 = Fdp.Toolkit.Terrain.WallGroups.OpeningCentre(terrain, pi, oi);   // ⭐ CE-11058 — the one rule that places an opening
                    var centre = new Vector2(centre3.X, centre3.Y);
                    float z = System.Math.Clamp(feet.Z + OpeningAimHeight, op.SillZ + OpeningMargin, System.Math.Max(op.SillZ + OpeningMargin, op.HeadZ - OpeningMargin));
                    var target = new Vector3(centre.X, centre.Y, z);
                    // judged to the near side of the opening (its glass, if any, is what the round meets there)
                    var toward = eye - target; toward.Z = 0f;
                    float flat = toward.Length();
                    var near = flat > 1e-3f ? target + toward / flat * NearSideMetres : target;
                    if (world.SightBlocked(eye, near)) continue;
                    float d = Vector2.DistanceSquared(centre, new Vector2(feet.X, feet.Y));
                    if (d < best) { best = d; aim = target; }
                }
            }
            return best < float.MaxValue ? aim : OverCover(world, eye, feet);
        }

        [System.ThreadStatic] private static List<Vector3>? t_overCover;

        /// <summary>⭐ <c>CE-2570</c> — a blind round at an unseen spot whose line is blocked (and no opening reached): aimed as at a CROUCHED man
        /// remembered there (<see cref="ForBodyAt"/>) — over the cover's top edge, where his head would come up, not into the cover. ⛔ Was: the spot
        /// + the blind height (0.5 m), into a low wall by design (AQ89 A) — superseded by the user, 2026-12-15.</summary>
        private static Vector3 OverCover(IWorldQuery world, Vector3 eye, Vector3 feet)
        {
            var point = feet with { Z = feet.Z + Fdp.Toolkit.Combat.Executors.AimAndFireExecutor.BlindAimHeightMetres };
            return CoverAtTarget(world, eye, point) ? ForBodyAt(world, eye, feet, StanceId.Crouched, 0f, t_overCover ??= new List<Vector3>(8)) : point;
        }

        /// <summary>⭐ <c>CE-2570</c> — the cover is AT THE TARGET: what blocks the line from <paramref name="eye"/> to <paramref name="point"/> lies
        /// within <see cref="CoverNearMetres"/> of the point (its own cover — a sill, a wall he crouches behind). ⛔ A wall in front of the
        /// SHOOTER is not his cover: aiming over it would only send the rounds high (📐 TacticsTrees CE8311: the suppressor's own 1.2 m wall).</summary>
        private static bool CoverAtTarget(IWorldQuery world, Vector3 eye, Vector3 point)
        {
            var flat = new Vector2(point.X - eye.X, point.Y - eye.Y);
            float d = flat.Length();
            if (d <= CoverNearMetres) return world.SightBlocked(eye, point);
            var near = Vector3.Lerp(eye, point, 1f - CoverNearMetres / d);
            return world.SightBlocked(near, point);
        }

        /// <summary>⭐ <c>CE-2570</c> — how far before the target, along the line, a cover counts as HIS (m).</summary>
        public const float CoverNearMetres = 3f;

        /// <summary>⭐ <c>CE-8315</c> — an opening is on the spot's storey when it spans [feet + low, feet + high] at all (m); a blind round through it
        /// goes at the spot's chest height (m), at least this far inside the opening's sill and head (m), judged this far short of its plane (m).</summary>
        public const float StoreyBandLow = 0.3f, StoreyBandHigh = 2.2f, OpeningAimHeight = 1.2f, OpeningMargin = 0.1f, NearSideMetres = 0.3f;

        /// <summary>
        /// ⭐⭐ <c>CE-2326</c> (R-3030; DESIGN_Peek_And_Fire §11.6a) — where a round aims at a BODY REMEMBERED at <paramref name="feet"/> in
        /// <paramref name="stance"/>: the man is no longer there, so his body is built from the stance — the pose's CHEST
        /// (<see cref="Chest"/>, an armed man aiming, the reference size) and the sample heights the live rule uses
        /// (<see cref="BodyProfile.Fractions"/> × the stance's default eye height) — then THE one rule (<see cref="Resolve"/>): the chest,
        /// or the middle of the band that shows over a cover that stops a round (R-2064 ③). No world ⇒ the chest.
        /// </summary>
        public static Vector3 ForBodyAt(IWorldQuery? world, Vector3 eye, Vector3 feet, StanceId stance, float penetration, List<Vector3> scratch)
        {
            var pose = Fdp.Toolkit.Physics.BodyParts.PersonBody.PoseOf(stance, armed: true, Fdp.Toolkit.Combat.Components.WeaponPostureKind.Aimed, down: false);
            var middle = feet with { Z = feet.Z + Chest(pose).Z };
            if (world == null) return middle;
            if (world.SightBlocked(eye, middle) && ShootsThrough(world, eye, middle, penetration)) return middle;
            scratch.Clear();
            float eyeHeight = TerrainWorldLosStrategy.DefaultMount.For(stance);
            foreach (float f in BodyProfile.Fractions(stance, hull: false))
                scratch.Add(feet with { Z = feet.Z + f * eyeHeight });
            return Resolve(world, eye, middle, penetration, scratch, remembered: true);
        }

        /// <summary>⭐ <c>CE-2570</c> — a round at a REMEMBERED body behind a cover that stops it goes at least this far over the cover's top edge:
        /// where his head comes up again, so the rounds crack over him instead of striking the cover (m).</summary>
        public const float OverCoverMetres = 0.3f;

        /// <summary>⭐ <c>CE-2570</c> — how high over his feet the cover's top is looked for when nothing of the remembered body shows (m).</summary>
        public const float OverCoverSearchMetres = 2.5f;

        /// <summary>
        /// THE band rule, for a live body (<see cref="For"/>) and a remembered one (<see cref="ForBodyAt"/>): <paramref name="scratch"/> holds the
        /// body's samples, ascending. The chest when seen and nothing below it is hidden (or hidden only by what a round goes through); the
        /// middle of what shows when the chest is at a cover that STOPS a round; the middle of the seen part when the chest is hidden.
        /// </summary>
        private static Vector3 Resolve(IWorldQuery world, Vector3 eye, Vector3 middle, float penetration, List<Vector3> scratch, bool remembered = false)
        {
            bool middleSeen = !world.SightBlocked(eye, middle);
            int lo = -1, hi = -1;
            for (int i = 0; i < scratch.Count; i++)
                if (!world.SightBlocked(eye, scratch[i])) { if (lo < 0) lo = i; hi = i; }
            if (lo < 0)
            {
                // ⭐⭐ CE-2570 — nothing of a REMEMBERED body shows: aim just over the cover's top on his vertical (where his head comes up),
                //   never into the cover. 🔒 User, 2026-12-15: "there is no point in firing into the cover wall all the time … they should keep
                //   firing at his exposed position". A live body (or no cover top within reach) keeps the middle, as before.
                if (!remembered || scratch.Count == 0 || !CoverAtTarget(world, eye, middle)) return middle;
                var highest = scratch[^1];
                var high = highest with { Z = scratch[0].Z + OverCoverSearchMetres };
                if (high.Z <= highest.Z || world.SightBlocked(eye, high)) return middle;
                return high with { Z = Edge(world, eye, highest, high) + OverCoverMetres };
            }
            // ⭐ CE-2325 (R-2064) — the chest seen and nothing below it hidden, or hidden only by what a round goes through: the chest
            if (middleSeen && (lo == 0 || ShootsThrough(world, eye, scratch[lo - 1], penetration))) return middle;

            float bottom = lo > 0 ? Edge(world, eye, scratch[lo - 1], scratch[lo]) : scratch[lo].Z;
            float top = hi < scratch.Count - 1 ? Edge(world, eye, scratch[hi + 1], scratch[hi]) : scratch[hi].Z;
            float band = 0.5f * (bottom + top);
            // ⭐⭐ CE-2570 — a REMEMBERED body over a cover that stops a round: no lower than OverCoverMetres above the cover's top edge — the
            //   middle of a thin strip over a sill sits centimetres above it, and with the vertical spread (CE-2566) half the rounds struck the
            //   cover (📐 of-platoon-attack: 17 % of the rounds near Red stopped by its own cover)
            if (remembered && lo > 0 && CoverAtTarget(world, eye, scratch[lo - 1])) band = System.MathF.Max(band, bottom + OverCoverMetres);
            // ⭐⭐ CE-2325 — the chest seen just over a cover that STOPS a round (a man at a window, his chest at the sill): aim no lower
            //   than the middle of what shows, or half the rounds go into the sill. 🔒 User, 2026-10-20: "firing a shot to the center
            //   results in hitting the bottom part of the window not the figure in the window".
            if (middleSeen) return middle.Z >= band ? middle : middle with { Z = band };
            return scratch[lo] with { Z = band };
        }

        /// <summary>A round of <paramref name="penetration"/> carried from <paramref name="eye"/> to <paramref name="point"/> through the terrain
        /// arrives with at least <see cref="ShootThroughMinFraction"/> of its damage (the cover in between is WEAK).</summary>
        private static bool ShootsThrough(IWorldQuery world, Vector3 eye, Vector3 point, float penetration)
        {
            float damage = 1f, pen = penetration;
            return !TerrainPenetration.Carry(world, eye, point, ref damage, ref pen, out _) && damage >= ShootThroughMinFraction;
        }

        /// <summary>The visible edge between a <paramref name="hidden"/> and a <paramref name="seen"/> point on one vertical.</summary>
        private static float Edge(IWorldQuery world, Vector3 eye, Vector3 hidden, Vector3 seen)
        {
            float h = hidden.Z, s = seen.Z;
            for (int k = 0; k < EdgeSteps; k++)
            {
                float m = 0.5f * (h + s);
                if (world.SightBlocked(eye, seen with { Z = m })) h = m; else s = m;
            }
            return s;
        }
    }
}
