using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.MuscleCharacter.Animation.Components;
using Fdp.Toolkit.Combat.Components;
using PostureBlend = Hrot.Look.People.PostureBlend;

namespace Hrot.UI.Common.Map3D;

/// <summary>The primitive a kit part is drawn with (one shared unit mesh each; a cone's apex points along its axis).</summary>
public enum PartShape : byte { Box, Cylinder, Cone }

/// <summary>Which body axis a cylinder or cone runs along (x = forward, y = left, z = up).</summary>
public enum PartAxis : byte { X, Y, Z }

/// <summary>Which colour a part takes: the entity's colour, or a fixed material shade. ⭐ CE-1097 (docs/DESIGN_Map_3D_Mode.md §6o F-1) —
/// <see cref="Skin"/>: a figure's head. ⭐ CE-1104 — <see cref="Canvas"/>: a stretcher's.</summary>
public enum ColourRole : byte
{
    Body, Dark, Glass, Metal, Skin, Canvas,
    /// <summary>⭐ CE-4623 (animals, DESIGN_Animals §6.3 AU-2) — the body colour LIGHTENED (a belly, a blaze, a sheep's face-wool, a pale muzzle).</summary>
    Light,
    /// <summary>⭐ CE-4623 — horn, hoof-horn and tooth: a fixed bone white.</summary>
    Bone,
    /// <summary>⭐ CE-4623 — a hen's comb and wattle: a fixed red.</summary>
    Red,
    /// <summary>⭐ CE-4623 — a bird's beak and feet: a fixed amber.</summary>
    Amber,
    /// <summary>⭐ CE-1976 (bows, BW-10) — a bow stave, an arrow shaft, a crossbow stock: a fixed seasoned wood.</summary>
    Wood,
}

/// <summary>
/// ⭐ CE-1097 (docs/DESIGN_Map_3D_Mode.md §6o F-4) — which side of a block figure's HEAD box is his face (the face is drawn on it):
/// <see cref="Front"/> the box's +x side, the top of the head +z (upright, prone, seated); <see cref="Up"/> the +z side, the top of the
/// head +x (on his back); <see cref="Down"/> the −z side, the top of the head +x (draped over a shoulder). <see cref="None"/>: not a head.
/// </summary>
public enum FaceOn : byte { None, Front, Up, Down }

/// <summary>⭐ CE-1097 (§6o F-3) — the shade a head detail is drawn in. ⭐ CE-1101 (§6r) — the eyes, nose and mouth are painted by the
/// shader now (<see cref="BodySurface"/>); only the helmet and the hair are boxes.</summary>
public enum FaceShade : byte
{
    Helmet, Hair,
    /// <summary>⭐ CE-1172 (People Display U11) — a police cap's crown, its white band and its black peak; a riot helmet's visor.</summary>
    Cap, CapBand, Peak, Visor,
}

/// <summary>⭐ CE-1097 (§6o) — one detail of a face, a box in the HEAD box's own unit frame (−0.5..0.5 on each axis; x = out of the
/// face, y = his left, z = the top of his head), before <see cref="BlockFigure.FaceFrame"/> turns it onto the side the face is on.</summary>
public readonly record struct FacePart(Vector3 Centre, Vector3 Extent, FaceShade Shade);

/// <summary>⭐ CE-1098 (docs/DESIGN_Map_3D_Mode.md §6p) — one blood spot: a flat box in figure part <paramref name="Part"/>'s unit frame
/// (the shared part order), on one of its sides; <paramref name="Fresh"/> brighter red, else darker.</summary>
public readonly record struct Stain(int Part, Vector3 Centre, Vector3 Extent, bool Fresh, bool Char = false, bool Hole = false);   // ⭐ CE-6572 — Hole: a vehicle's bullet hole (dark), not blood

/// <summary>
/// ⭐ CE-1033 — which articulated assembly a part belongs to. A <see cref="Turret"/> part turns with the turret's azimuth about the
/// kit's turret pivot; a <see cref="Gun"/> part also lifts with the gun's elevation about the trunnion. Hull parts never move.
/// A <see cref="Gear"/> part is the kit's GENERIC landing gear — replaced by the gear at the TKB's contact points when the type has
/// a <c>Body.Geometry</c> (CE-1041).
/// </summary>
public enum PartRole : byte
{
    Hull, Turret, Gun, Gear,
    /// <summary>⭐ CE-1033 S4 — a main-rotor blade: spins about its centre's vertical axis (<see cref="MotionPose.Rotor"/>).</summary>
    Rotor,
    /// <summary>⭐ CE-1033 S4 — a wheel's spoke: rolls about its centre's sideways axis (<see cref="MotionPose.WheelRoll"/>), so a
    /// wheel — a round disc that looks the same at any angle — shows that it turns.</summary>
    WheelSpoke,
    /// <summary>⭐ CE-1033 S4 — a block figure's limbs: swing about their TOP (hip, shoulder); left and right in opposite phase,
    /// each arm against its leg (<see cref="MotionPose.Swing"/>).</summary>
    LegLeft, LegRight, ArmLeft, ArmRight,
    /// <summary>⭐ CE-1093 (docs/DESIGN_Map_3D_Mode.md §6n N-9) — a tail-rotor blade: spins about its centre's SIDEWAYS axis, faster than the
    /// main rotor (<see cref="ShapeKits.TailRotorRatio"/>).</summary>
    TailRotor,
    /// <summary>⭐ CE-4618 (DESIGN_Radar_SAM §5 U-1) — a search radar's antenna: spins about the vertical axis through its <see cref="KitPart.SwingPivot"/> (the
    /// mast; else its own centre) by <see cref="MotionPose.Antenna"/> while the radar radiates, still when it is off.</summary>
    RadarAntenna,
    /// <summary>⭐ CE-4623 (animals, AU-3) — the four legs of a QUADRUPED, in this order (the order is the rail's: <c>Role - QuadFrontLeft</c> is the leg index): each swings about
    /// its hip by <see cref="QuadrupedGaits.LegAngle"/> — its OWN phase of the gait's cycle (a walk's four beats, a trot's two diagonals, a gallop's two pairs) plus the jump's tuck.</summary>
    QuadFrontLeft, QuadFrontRight, QuadHindLeft, QuadHindRight,
    /// <summary>⭐ CE-4623 — a bird's wing: flaps about its root (<see cref="KitPart.SwingPivot"/>) by <see cref="MotionPose.Wing"/> (the left tip up, the right tip up with the SAME sign — the part mirrors itself).</summary>
    WingLeft, WingRight,
    /// <summary>⭐ CE-4623 — an animal's neck, head, ears, horns and mane: pitch about the withers (<see cref="KitPart.SwingPivot"/>) by <see cref="MotionPose.Head"/> (+ = the nose DOWN: grazing).</summary>
    AnimalHead,
    /// <summary>⭐ CE-4624 (DESIGN_Minefields MS-U4) — the mine clearer's flail drum and its chains: they turn about the drum's LATERAL axis (<see cref="KitPart.SwingPivot"/>, the drum's centre) by
    /// <see cref="MotionPose.Flail"/> while the flail is on, still when it is off.</summary>
    FlailDrum,
    /// <summary>⭐ CE-4634 (DESIGN_Dragon §8.2 K-2) — a dragon's NECK: it yaws with turret 0 about the turret pivot (as a <see cref="Turret"/> does) but keeps its own place
    /// (<see cref="KitFromTkb"/> re-centres a turret onto the pivot; a neck reaches from the shoulders to the head) and does not nod (the head, a <see cref="Gun"/>, does).</summary>
    Neck,
}


/// <summary>
/// ⭐ CE-1033 — the pose of a kit's articulated parts: turret azimuth RELATIVE TO THE HULL (radians, counter-clockwise seen from
/// above, 0 = forward) and gun elevation RELATIVE TO THE TURRET (radians, positive up). Default: everything forward and level.
/// ⭐ CE-1114 — <see cref="Published"/>: the pose is a turret part's replicated <c>TurretPose</c> (every angle is true, a level gun
/// included), not a stand-in.
/// </summary>
public readonly record struct ArticulationPose(float TurretAzimuth, float GunElevation, bool Published = false)
{
    public static readonly ArticulationPose Neutral = default;
}

/// <summary>Where a kit's articulated parts turn: the turret's vertical axis (x, y) and the gun's trunnion (x, z), as fractions of
/// the type's size like every part.</summary>
public readonly record struct KitPivots(Vector2 Turret, Vector2 GunTrunnionXZ);

/// <summary>
/// One part of a shape kit. <paramref name="Centre"/> and <paramref name="Extent"/> are FRACTIONS of the type's length (x,
/// forward), width or span (y, left) and height (z, up), measured from the footprint centre on the ground. A cylinder's or cone's
/// length is its extent along <paramref name="Axis"/>; its diameter is the height fraction (or the length fraction for an upright
/// one). <paramref name="PitchDegrees"/> tilts the part nose-down about the body's y axis (a glacis, a swept fin);
/// <paramref name="YawDegrees"/> turns it about the up axis (a swept wing).
/// </summary>
/// <para>⭐ WL-6 — <paramref name="Upper"/> marks a block figure's upper-body part (torso, head, arms, rifle), which leans and twists
/// with <see cref="MotionPose.Lean"/> / <see cref="MotionPose.Twist"/>; <paramref name="SwingPivot"/> (a fraction, like the centre) is
/// where a limb swings from when it is not its own top — a forearm swings from the shoulder with its upper arm. ⭐ WL-6c —
/// <paramref name="KneePivot"/> marks a SHIN: it first bends back about its knee by <see cref="MotionPose.KneeFlexL"/> / <c>R</c>, then swings
/// with its thigh from the hip.</para>
/// <para>⭐ <paramref name="Held"/> marks a soldier's ARM or RIFLE part (an <paramref name="Upper"/> one): <see cref="MotionPose.ArmCounter"/> pitches it (and the head) back about the shoulders before the upper body leans.</para>
/// <para>⭐ <paramref name="Chest"/> marks the CHEST side of the crouched run's split torso (the chest, head, arms and rifle): <see cref="MotionPose.ChestBend"/> bends them further forward about the waist, after the upper body's lean about the hip — the hunched, rounded back.</para>
/// <para>⭐ CE-1097 (docs/DESIGN_Map_3D_Mode.md §6o) — <paramref name="Face"/> marks a figure's HEAD and which side of it is the face.</para>
/// <para>⭐ CE-4618 — <paramref name="Round"/> (≥ 0) ties a part to a ROUND the entity carries: it is drawn only while the rounds left (<see cref="LauncherLoad"/>) are MORE than
/// <c>Round</c> — a SAM canister's front cover, gone once its missile has gone. −1 = always drawn. A plain index test in the part loop: no allocation.</para>
public readonly record struct KitPart(
    PartShape Shape, Vector3 Centre, Vector3 Extent, ColourRole Colour, PartAxis Axis = PartAxis.Z, float PitchDegrees = 0f,
    float YawDegrees = 0f, PartRole Role = PartRole.Hull, bool Upper = false, Vector3? SwingPivot = null, Vector3? KneePivot = null,
    FaceOn Face = FaceOn.None, int Round = -1, float RollDegrees = 0f, bool Held = false, bool Chest = false)
{
    /// <summary>The block figure's height and how far its shoulders stand over its hips (m) — where <see cref="MotionPose.ArmCounter"/> pivots.</summary>
    private const float FigureHeight = 1.8f, ShoulderAboveHip = 0.53f, WaistAboveHip = 0.252f;

    /// <summary>⭐ the upright run's legs (§6j): the thigh swings this far forward and back (rad; it was ±0.75 for a run) and the figure sits <see cref="RunBodyDrop"/> m lower at a full run.</summary>
    public const float RunThighForward = 0.65f, RunThighBack = 0.35f, RunBodyDrop = 0.03f;

    /// <summary>The part's transform in BODY space (metres, before the entity's own rotation and position), unarticulated.</summary>
    public Matrix4x4 BodyTransform(Vector3 size) => BodyTransform(size, default, ArticulationPose.Neutral);

    /// <summary>The part's transform in BODY space, with the turret and gun posed by <paramref name="pose"/> about <paramref name="pivots"/>.</summary>
    public Matrix4x4 BodyTransform(Vector3 size, KitPivots pivots, ArticulationPose pose) => BodyTransform(size, pivots, pose, MotionPose.Still);

    /// <summary>The part's transform in BODY space, articulated by <paramref name="pose"/> and moving by <paramref name="motion"/>.</summary>
    public Matrix4x4 BodyTransform(Vector3 size, KitPivots pivots, ArticulationPose pose, MotionPose motion)
    {
        var centre = Centre * size;
        Matrix4x4 local;
        if (Shape == PartShape.Box)
        {
            local = Matrix4x4.CreateScale(Extent * size);
        }
        else
        {
            // The unit cylinder / cone runs along +Z from 0 to 1 with radius 0.5: centre it, size it, lay it along its axis.
            float length, diameter;
            Matrix4x4 lay;
            switch (Axis)
            {
                case PartAxis.X: length = Extent.X * size.X; diameter = Extent.Z * size.Z; lay = Matrix4x4.CreateRotationY(MathF.PI / 2f); break;
                case PartAxis.Y: length = Extent.Y * size.Y; diameter = Extent.Z * size.Z; lay = Matrix4x4.CreateRotationX(-MathF.PI / 2f); break;
                default: length = Extent.Z * size.Z; diameter = Extent.X * size.X; lay = Matrix4x4.Identity; break;
            }
            local = Matrix4x4.CreateTranslation(0, 0, -0.5f) * Matrix4x4.CreateScale(diameter, diameter, length) * lay;
        }
        if (RollDegrees != 0f) local *= Matrix4x4.CreateRotationX(RollDegrees * MathF.PI / 180f);   // ⭐ CE-4647 — a fin canted outward (applied FIRST: about the part's own long axis)
        if (PitchDegrees != 0f) local *= Matrix4x4.CreateRotationY(PitchDegrees * MathF.PI / 180f);
        if (YawDegrees != 0f) local *= Matrix4x4.CreateRotationZ(YawDegrees * MathF.PI / 180f);
        var m = local * Matrix4x4.CreateTranslation(centre);

        // ⭐ CE-1033 S4 — the moving parts, each about its own pivot.
        switch (Role)
        {
            case PartRole.Rotor when motion.Rotor != 0f:
            {
                var axis = new Vector3(centre.X, centre.Y, 0f);
                m *= Matrix4x4.CreateTranslation(-axis) * Matrix4x4.CreateRotationZ(motion.Rotor) * Matrix4x4.CreateTranslation(axis);
                break;
            }
            case PartRole.TailRotor when motion.Rotor != 0f:
                m *= Matrix4x4.CreateTranslation(-centre) * Matrix4x4.CreateRotationY(motion.Rotor * ShapeKits.TailRotorRatio) * Matrix4x4.CreateTranslation(centre);
                break;
            case PartRole.RadarAntenna when motion.Antenna != 0f:
            {
                // ⭐ CE-4618 — about the mast's vertical axis (SwingPivot, a fraction like every pivot), so a panel off the axis ORBITS it
                var axis = SwingPivot is { } mast ? new Vector3(mast.X * size.X, mast.Y * size.Y, 0f) : new Vector3(centre.X, centre.Y, 0f);
                m *= Matrix4x4.CreateTranslation(-axis) * Matrix4x4.CreateRotationZ(motion.Antenna) * Matrix4x4.CreateTranslation(axis);
                break;
            }
            case PartRole.FlailDrum when motion.Flail != 0f:
            {
                // ⭐ CE-4624 — about the drum's lateral (y) axis through its centre, so a chain off the axis ORBITS it (CreateRotationY: + = +x toward −z, the top forward)
                var axis = SwingPivot is { } drum ? drum * size : centre;
                m *= Matrix4x4.CreateTranslation(-axis) * Matrix4x4.CreateRotationY(motion.Flail) * Matrix4x4.CreateTranslation(axis);
                break;
            }
            case PartRole.QuadFrontLeft or PartRole.QuadFrontRight or PartRole.QuadHindLeft or PartRole.QuadHindRight
                when motion.Swing != 0f || motion.Tuck != 0f:
            {
                // ⭐ CE-4623 (AU-3) — a leg swings about its hip by ITS phase of the gait; + angle = the foot toward +x
                float angle = QuadrupedGaits.LegAngle(motion, Role - PartRole.QuadFrontLeft);
                var hip = SwingPivot is { } hp ? hp * size : centre + new Vector3(0f, 0f, Extent.Z * size.Z / 2f);
                m *= Matrix4x4.CreateTranslation(-hip) * Matrix4x4.CreateRotationY(-angle) * Matrix4x4.CreateTranslation(hip);
                break;
            }
            case PartRole.WingLeft or PartRole.WingRight when motion.Wing != 0f:
            {
                // ⭐ CE-4623 — a wing flaps about its root; the left one (y > 0) lifts its tip by + , the right one mirrors it
                var root = SwingPivot is { } wp ? wp * size : centre;
                m *= Matrix4x4.CreateTranslation(-root) * Matrix4x4.CreateRotationX(Role == PartRole.WingLeft ? motion.Wing : -motion.Wing) * Matrix4x4.CreateTranslation(root);
                break;
            }
            case PartRole.AnimalHead when motion.Head != 0f:
            {
                // ⭐ CE-4623 — the neck and head pitch about the withers: + = the nose down (CreateRotationY turns +x toward -z)
                // the HEAD (a part with a second pivot, the neck's end) first tilts back against the neck by HeadCounter, so a grazing animal's muzzle points down, not backwards
                if (KneePivot is { } neckEnd)
                {
                    var ne = neckEnd * size;
                    m *= Matrix4x4.CreateTranslation(-ne) * Matrix4x4.CreateRotationY(-QuadrupedGaits.HeadCounter * motion.Head) * Matrix4x4.CreateTranslation(ne);
                }
                var withers = SwingPivot is { } wv ? wv * size : centre;
                m *= Matrix4x4.CreateTranslation(-withers) * Matrix4x4.CreateRotationY(motion.Head) * Matrix4x4.CreateTranslation(withers);
                break;
            }
            case PartRole.WheelSpoke when motion.WheelRoll != 0f:
                // rolling forward turns the wheel's top forward: about +y, the top (+z) toward +x
                m *= Matrix4x4.CreateTranslation(-centre) * Matrix4x4.CreateRotationY(motion.WheelRoll) * Matrix4x4.CreateTranslation(centre);
                break;
            case PartRole.LegLeft or PartRole.LegRight or PartRole.ArmLeft or PartRole.ArmRight
                when motion.Swing != 0f || (KneePivot != null && (motion.KneeFlexL != 0f || motion.KneeFlexR != 0f)):
            {
                // ⭐ WL-6c — a shin bends back about its knee first (+ angle = the foot toward −x), then swings with the thigh
                if (KneePivot is { } kp)
                {
                    float flex = Role == PartRole.LegLeft ? motion.KneeFlexL : motion.KneeFlexR;
                    if (flex != 0f)
                    {
                        var knee = kp * size;
                        m *= Matrix4x4.CreateTranslation(-knee) * Matrix4x4.CreateRotationY(flex) * Matrix4x4.CreateTranslation(knee);
                    }
                }
                // + swing = the left leg forward (its foot toward +x), so the right leg and the left arm go back
                float sign = Role is PartRole.LegLeft or PartRole.ArmRight ? 1f : -1f;
                var pivot = SwingPivot is { } sp ? sp * size : centre + new Vector3(0f, 0f, Extent.Z * size.Z / 2f);
                float forward = sign * motion.Swing;   // this limb's swing, + = forward
                if (motion.Run != 0f && Role is PartRole.LegLeft or PartRole.LegRight)
                    forward *= 1f + ((forward > 0f ? RunThighForward : RunThighBack) / MotionTracker.RunSwing - 1f) * motion.Run;   // ⭐ the upright run: a shorter thigh swing, more forward than back
                m *= Matrix4x4.CreateTranslation(-pivot) * Matrix4x4.CreateRotationY(-forward) * Matrix4x4.CreateTranslation(pivot);
                break;
            }
        }

        // ⭐ CE-1204 (§8l LK-5) — the head turns on its neck (its own vertical axis) first; the torso's twist then carries it
        if (Face == FaceOn.Front && motion.HeadTurn != 0f)
        {
            var neck = new Vector3(centre.X, centre.Y, 0f);
            m *= Matrix4x4.CreateTranslation(-neck) * Matrix4x4.CreateRotationZ(motion.HeadTurn) * Matrix4x4.CreateTranslation(neck);
        }

        // ⭐ the running soldier — the arms and rifle pitch BACK about the SHOULDERS (a fixed 0.53 m over the hips), the HEAD about its own NECK (its base), by the TOTAL forward rotation they are about to receive (lean + chest bend + the gait's own):
        //   they keep their posture's angle and the eyes stay level, while the bent chest still carries the head FORWARD (pivoting it about the shoulders swung it back over the pelvis)
        if ((Held || Face == FaceOn.Front) && motion.ArmCounter != 0f)
        {
            var pivot = Face == FaceOn.Front
                ? new Vector3(centre.X, centre.Y, centre.Z - Extent.Z * size.Z / 2f)
                : new Vector3(0f, 0f, motion.HipZ * size.Z + ShoulderAboveHip * size.Z / FigureHeight);
            m *= Matrix4x4.CreateTranslation(-pivot) * Matrix4x4.CreateRotationY(-motion.ArmCounter) * Matrix4x4.CreateTranslation(pivot);
        }

        // ⭐ the hunched crouched run — the chest group (chest, head, arms, rifle) bends further forward about the WAIST (the top of the lower back, 0.252 m over the hips), then the whole upper body leans about the hip
        if (Chest && motion.ChestBend != 0f)
        {
            var waist = new Vector3(0f, 0f, motion.HipZ * size.Z + WaistAboveHip * size.Z / FigureHeight);
            m *= Matrix4x4.CreateTranslation(-waist) * Matrix4x4.CreateRotationY(motion.ChestBend) * Matrix4x4.CreateTranslation(waist);
        }

        // ⭐ WL-6 (W-13e) — the upper body leans (a run, an aim pitched down) and twists (an aim to the side) about the hip
        if (Upper && (motion.Lean != 0f || motion.Twist != 0f))
        {
            var hip = new Vector3(0f, 0f, motion.HipZ * size.Z);
            m *= Matrix4x4.CreateTranslation(-hip) * Matrix4x4.CreateRotationY(motion.Lean) * Matrix4x4.CreateRotationZ(motion.Twist)
               * Matrix4x4.CreateTranslation(hip);
        }

        // ⭐ the upright run — the whole figure sits a few cm lower: the soft stance knee would lift both feet off the ground
        if (motion.Run != 0f) m *= Matrix4x4.CreateTranslation(0f, 0f, -RunBodyDrop * motion.Run * size.Z / FigureHeight);

        if (Role == PartRole.Gun && pose.GunElevation != 0f)
        {
            // Elevation lifts the muzzle: about the trunnion's y axis, nose UP (CreateRotationY turns +X toward −Z for a negative angle).
            var trunnion = new Vector3(pivots.GunTrunnionXZ.X * size.X, 0f, pivots.GunTrunnionXZ.Y * size.Z);
            m *= Matrix4x4.CreateTranslation(-trunnion) * Matrix4x4.CreateRotationY(-pose.GunElevation) * Matrix4x4.CreateTranslation(trunnion);
        }
        if (Role is PartRole.Turret or PartRole.Gun or PartRole.Neck && pose.TurretAzimuth != 0f)
        {
            var axis = new Vector3(pivots.Turret.X * size.X, pivots.Turret.Y * size.Y, 0f);
            m *= Matrix4x4.CreateTranslation(-axis) * Matrix4x4.CreateRotationZ(pose.TurretAzimuth) * Matrix4x4.CreateTranslation(axis);
        }
        return m;
    }
}

/// <summary>A family's kit: its parts and where its articulated parts turn.</summary>
public sealed record ShapeKit(KitPart[] Parts, KitPivots Pivots)
{
    /// <summary>True when the kit has a turret or gun (computed once — the layer asks per entity per frame).</summary>
    public bool IsArticulated { get; } = Parts.Any(p => p.Role is PartRole.Turret or PartRole.Gun);
}

/// <summary>
/// ⭐ CE-1033 — what each kind of entity looks like in 3-D (<c>docs/DESIGN_Map_3D_Mode.md</c> §3.5, M7): a short list of parts as
/// fractions of the type's size, chosen by <see cref="VisualFamily"/>. The tank and AFV turret and gun are ARTICULATED parts
/// (§3.11); the rotor spins, the wheels roll and the limbs swing (S4, <see cref="MotionPose"/>). For aircraft the y extent is the SPAN (wings, main rotor), so parts may
/// reach the span's edge.
/// </summary>
public static class ShapeKits
{
    internal static KitPart Box(float cx, float cy, float cz, float ex, float ey, float ez, ColourRole c, float pitch = 0f,
                               float yaw = 0f, PartRole role = PartRole.Hull, float roll = 0f)
        => new(PartShape.Box, new Vector3(cx, cy, cz), new Vector3(ex, ey, ez), c, PartAxis.Z, pitch, yaw, role, RollDegrees: roll);

    internal static KitPart Cyl(PartAxis axis, float cx, float cy, float cz, float ex, float ey, float ez, ColourRole c,
                               PartRole role = PartRole.Hull)
        => new(PartShape.Cylinder, new Vector3(cx, cy, cz), new Vector3(ex, ey, ez), c, axis, Role: role);

    /// <summary>A wheel's spoke: a thin bar across the wheel at (cx, cy, cz), a little wider than the wheel (<paramref name="width"/>)
    /// so it shows on its face. Its length is 0.13 of the length — about the wheel's diameter on the wheeled kits' proportions.</summary>
    private static KitPart Spoke(float cx, float cy, float cz, float width)
        => new(PartShape.Box, new Vector3(cx, cy, cz), new Vector3(0.13f, width * 1.06f, 0.03f), ColourRole.Metal, Role: PartRole.WheelSpoke);

    /// <summary>⭐ CE-1093 — how many turns the tail rotor makes per main-rotor turn (UH-60: ~4.7).</summary>
    public const float TailRotorRatio = 4.7f;

    /// <summary>The wheels' radius on a wheeled kit, as a fraction of the type's height (the wheel cylinders' diameter is 0.42).</summary>
    public const float WheelRadiusOfHeight = Hrot.Look.Vehicles.MotionRules.WheelRadiusOfHeight;   // ⭐ CE-11003 (RR-3) — the shared value

    internal static KitPart Cone(PartAxis axis, float cx, float cy, float cz, float ex, float ey, float ez, ColourRole c)
        => new(PartShape.Cone, new Vector3(cx, cy, cz), new Vector3(ex, ey, ez), c, axis);

    public static readonly ShapeKit Tank = new(new[]
    {
        Box(0f, 0.38f, 0.19f, 1.0f, 0.24f, 0.38f, ColourRole.Dark),                          // track, left
        Box(0f, -0.38f, 0.19f, 1.0f, 0.24f, 0.38f, ColourRole.Dark),                         // track, right
        Box(0f, 0f, 0.44f, 0.92f, 0.56f, 0.36f, ColourRole.Body),                            // hull
        Box(-0.07f, 0f, 0.76f, 0.44f, 0.52f, 0.30f, ColourRole.Body, role: PartRole.Turret), // turret, set back
        Cyl(PartAxis.X, 0.42f, 0f, 0.78f, 0.56f, 0f, 0.07f, ColourRole.Metal, PartRole.Gun), // barrel, forward
    }, new KitPivots(new Vector2(-0.07f, 0f), new Vector2(0.14f, 0.78f)));

    public static readonly ShapeKit Afv = new(new[]
    {
        Box(0f, 0.38f, 0.17f, 1.0f, 0.24f, 0.34f, ColourRole.Dark),
        Box(0f, -0.38f, 0.17f, 1.0f, 0.24f, 0.34f, ColourRole.Dark),
        Box(-0.05f, 0f, 0.46f, 0.84f, 0.58f, 0.40f, ColourRole.Body),                        // hull
        Box(0.39f, 0f, 0.44f, 0.20f, 0.58f, 0.30f, ColourRole.Body, 30f),                    // sloped front wedge
        Box(-0.05f, 0f, 0.74f, 0.30f, 0.36f, 0.18f, ColourRole.Body, role: PartRole.Turret), // small turret
        Cyl(PartAxis.X, 0.24f, 0f, 0.76f, 0.40f, 0f, 0.04f, ColourRole.Metal, PartRole.Gun), // thin barrel
    }, new KitPivots(new Vector2(-0.05f, 0f), new Vector2(0.10f, 0.76f)));

    public static readonly ShapeKit WheeledCar = new(new[]
    {
        Box(0f, 0f, 0.38f, 1.0f, 1.0f, 0.40f, ColourRole.Body),           // lower body
        Box(-0.05f, 0f, 0.76f, 0.52f, 0.90f, 0.34f, ColourRole.Glass),    // cabin
        Cyl(PartAxis.Y, 0.32f, 0.45f, 0.21f, 0f, 0.12f, 0.42f, ColourRole.Dark),
        Cyl(PartAxis.Y, 0.32f, -0.45f, 0.21f, 0f, 0.12f, 0.42f, ColourRole.Dark),
        Cyl(PartAxis.Y, -0.32f, 0.45f, 0.21f, 0f, 0.12f, 0.42f, ColourRole.Dark),
        Cyl(PartAxis.Y, -0.32f, -0.45f, 0.21f, 0f, 0.12f, 0.42f, ColourRole.Dark),
        Spoke(0.32f, 0.45f, 0.21f, 0.12f), Spoke(0.32f, -0.45f, 0.21f, 0.12f),     // ⭐ S4 — spokes, so the wheels show they roll
        Spoke(-0.32f, 0.45f, 0.21f, 0.12f), Spoke(-0.32f, -0.45f, 0.21f, 0.12f),
    }, default);

    public static readonly ShapeKit WheeledUtility = new(new[]
    {
        Box(0f, 0f, 0.42f, 1.0f, 1.0f, 0.38f, ColourRole.Body),           // wide low body
        Box(0.06f, 0f, 0.78f, 0.36f, 0.92f, 0.34f, ColourRole.Glass),     // cab
        Box(-0.31f, 0f, 0.68f, 0.38f, 0.96f, 0.14f, ColourRole.Body),     // rear bed
        Cyl(PartAxis.Y, 0.33f, 0.43f, 0.21f, 0f, 0.16f, 0.42f, ColourRole.Dark),
        Cyl(PartAxis.Y, 0.33f, -0.43f, 0.21f, 0f, 0.16f, 0.42f, ColourRole.Dark),
        Cyl(PartAxis.Y, -0.33f, 0.43f, 0.21f, 0f, 0.16f, 0.42f, ColourRole.Dark),
        Cyl(PartAxis.Y, -0.33f, -0.43f, 0.21f, 0f, 0.16f, 0.42f, ColourRole.Dark),
        Spoke(0.33f, 0.43f, 0.21f, 0.16f), Spoke(0.33f, -0.43f, 0.21f, 0.16f),
        Spoke(-0.33f, 0.43f, 0.21f, 0.16f), Spoke(-0.33f, -0.43f, 0.21f, 0.16f),
    }, default);

    /// <summary>A helicopter (UH-60-like proportions; y = main-rotor diameter): fuselage, cockpit glass, tail boom and fin,
    /// tail rotor, mast, two crossed main blades, skids. ⭐ <c>CE-1209</c> — drawn DOORS-OFF (🔒 user, 2026-10-19: <i>"no problem if you
    /// draw uh60 without side door always"</i>): the fuselage is a closed rear section and a short closed front behind the cockpit, with
    /// the CABIN between them only a floor and a roof — you see through it from the side, and the door riders (seats 0.6 … 2.4 m) and the
    /// door gunners (3.0 m) sit in its openings. The sim's boxes are generated from these (CE-3214), so rounds pass the open doors.</summary>
    public static readonly ShapeKit Helicopter = new(new[]
    {
        Box(-0.04f, 0f, 0.36f, 0.28f, 0.14f, 0.40f, ColourRole.Body),                        // fuselage, behind the cabin
        Box(0.2775f, 0f, 0.36f, 0.045f, 0.14f, 0.40f, ColourRole.Body),                      // fuselage, between the cabin and the cockpit
        Box(0.1775f, 0f, 0.1675f, 0.155f, 0.14f, 0.015f, ColourRole.Body),                   // the cabin floor (its top under the riders' seats)
        Box(0.1775f, 0f, 0.545f, 0.155f, 0.14f, 0.03f, ColourRole.Body),                     // the cabin roof
        Box(0.31f, 0f, 0.38f, 0.10f, 0.12f, 0.30f, ColourRole.Glass),                        // cockpit
        Box(-0.28f, 0f, 0.50f, 0.42f, 0.04f, 0.09f, ColourRole.Body),                        // tail boom
        Box(-0.47f, 0f, 0.64f, 0.06f, 0.015f, 0.34f, ColourRole.Body, -25f),                 // tail fin
        Box(-0.48f, 0.025f, 0.70f, 0.17f, 0.004f, 0.012f, ColourRole.Dark, role: PartRole.TailRotor),   // ⭐ CE-1093 — tail-rotor blades
        Box(-0.48f, 0.025f, 0.70f, 0.006f, 0.004f, 0.56f, ColourRole.Dark, role: PartRole.TailRotor),
        Cyl(PartAxis.Z, 0.06f, 0f, 0.66f, 0.015f, 0f, 0.10f, ColourRole.Metal),              // mast
        Box(0.06f, 0f, 0.72f, 0.83f, 0.03f, 0.012f, ColourRole.Dark, role: PartRole.Rotor),  // main blade, fore–aft
        Box(0.06f, 0f, 0.72f, 0.025f, 1.0f, 0.012f, ColourRole.Dark, role: PartRole.Rotor),  // main blade, across
        Box(0.04f, 0.11f, 0.0125f, 0.40f, 0.015f, 0.025f, ColourRole.Dark, role: PartRole.Gear),                  // skids, on the ground
        Box(0.04f, -0.11f, 0.0125f, 0.40f, 0.015f, 0.025f, ColourRole.Dark, role: PartRole.Gear),
        Box(0.04f, 0.09f, 0.10f, 0.02f, 0.012f, 0.16f, ColourRole.Dark, role: PartRole.Gear),                     // skid struts
        Box(0.04f, -0.09f, 0.10f, 0.02f, 0.012f, 0.16f, ColourRole.Dark, role: PartRole.Gear),
    }, default);

    /// <summary>A fast jet (F-16-like proportions; y = wingspan): fuselage and nose cone, canopy, swept wings and tailplanes, a
    /// swept fin, the nozzle.</summary>
    public static readonly ShapeKit Jet = new(new[]
    {
        Cyl(PartAxis.X, -0.03f, 0f, 0.40f, 0.80f, 0f, 0.28f, ColourRole.Body),               // fuselage
        Cone(PartAxis.X, 0.45f, 0f, 0.40f, 0.10f, 0f, 0.28f, ColourRole.Body),               // nose cone
        Box(0.24f, 0f, 0.56f, 0.18f, 0.08f, 0.10f, ColourRole.Glass),                        // canopy
        Box(-0.08f, 0.24f, 0.38f, 0.26f, 0.46f, 0.025f, ColourRole.Body, yaw: 25f),          // wing, left (swept back)
        Box(-0.08f, -0.24f, 0.38f, 0.26f, 0.46f, 0.025f, ColourRole.Body, yaw: -25f),        // wing, right
        Box(-0.41f, 0.15f, 0.40f, 0.12f, 0.28f, 0.02f, ColourRole.Body, yaw: 30f),           // tailplane, left
        Box(-0.41f, -0.15f, 0.40f, 0.12f, 0.28f, 0.02f, ColourRole.Body, yaw: -30f),         // tailplane, right
        Box(-0.36f, 0f, 0.66f, 0.18f, 0.012f, 0.38f, ColourRole.Body, -35f),                 // fin (swept)
        Cyl(PartAxis.X, -0.46f, 0f, 0.40f, 0.06f, 0f, 0.22f, ColourRole.Dark),               // nozzle
        Box(0.30f, 0f, 0.13f, 0.02f, 0.02f, 0.26f, ColourRole.Dark, role: PartRole.Gear),                         // nose gear
        Box(-0.10f, 0.10f, 0.13f, 0.03f, 0.02f, 0.26f, ColourRole.Dark, role: PartRole.Gear),                     // main gear
        Box(-0.10f, -0.10f, 0.13f, 0.03f, 0.02f, 0.26f, ColourRole.Dark, role: PartRole.Gear),
    }, default);

    /// <summary>
    /// ⭐ CE-4647 (docs/designs/air-attack/DESIGN_Air_Combat.md §4d, AC-15; mockup <c>air-combat-body.svg</c>) — a twin-engine fighter (MiG-29-like; y = span): a wide blended body
    /// between TWO engine bays, a flat underbody, wings swept 28°, TWO fins swept 28° and canted 7° outward, TWO nozzles, the intakes UNDER the wing roots, tailplanes on the booms.
    /// ⛔ The table is the mockup's (<c>scripts/gen-air-combat-mockup.py</c> MIG): change one, change both. Its missiles: <c>JetStores</c>.
    /// </summary>
    public static readonly ShapeKit TwinEngineJet = new(new[]
    {
        Cyl(PartAxis.X, -0.02f, 0f, 0.44f, 0.62f, 0f, 0.27f, ColourRole.Body),               // the blended centre body
        Cone(PartAxis.X, 0.38f, 0f, 0.45f, 0.18f, 0f, 0.24f, ColourRole.Body),               // nose
        Box(0.17f, 0f, 0.60f, 0.16f, 0.05f, 0.09f, ColourRole.Glass),                        // canopy
        Box(0.00f, 0f, 0.36f, 0.46f, 0.20f, 0.025f, ColourRole.Body),                        // the flat underbody between the bays
        Box(-0.10f, 0.25f, 0.37f, 0.30f, 0.46f, 0.025f, ColourRole.Body, yaw: 28f),          // wing, left
        Box(-0.10f, -0.25f, 0.37f, 0.30f, 0.46f, 0.025f, ColourRole.Body, yaw: -28f),        // wing, right
        Cyl(PartAxis.X, -0.20f, 0.075f, 0.38f, 0.46f, 0f, 0.22f, ColourRole.Body),           // the two engine bays
        Cyl(PartAxis.X, -0.20f, -0.075f, 0.38f, 0.46f, 0f, 0.22f, ColourRole.Body),
        Cyl(PartAxis.X, -0.445f, 0.075f, 0.38f, 0.07f, 0f, 0.19f, ColourRole.Dark),          // TWO nozzles
        Cyl(PartAxis.X, -0.445f, -0.075f, 0.38f, 0.07f, 0f, 0.19f, ColourRole.Dark),
        Box(0.06f, 0.075f, 0.25f, 0.22f, 0.07f, 0.13f, ColourRole.Dark),                     // the intakes, under the wing roots
        Box(0.06f, -0.075f, 0.25f, 0.22f, 0.07f, 0.13f, ColourRole.Dark),
        Box(-0.43f, 0.15f, 0.36f, 0.12f, 0.26f, 0.02f, ColourRole.Body, yaw: 30f),           // tailplane, left
        Box(-0.43f, -0.15f, 0.36f, 0.12f, 0.26f, 0.02f, ColourRole.Body, yaw: -30f),         // tailplane, right
        Box(-0.37f, 0.115f, 0.68f, 0.17f, 0.012f, 0.40f, ColourRole.Body, -28f, roll: -7f),  // TWO fins, canted outward
        Box(-0.37f, -0.115f, 0.68f, 0.17f, 0.012f, 0.40f, ColourRole.Body, -28f, roll: 7f),
        Box(0.27f, 0f, 0.12f, 0.02f, 0.02f, 0.24f, ColourRole.Dark, role: PartRole.Gear),                         // nose gear
        Box(-0.06f, 0.08f, 0.12f, 0.03f, 0.02f, 0.24f, ColourRole.Dark, role: PartRole.Gear),                     // main gear
        Box(-0.06f, -0.08f, 0.12f, 0.03f, 0.02f, 0.24f, ColourRole.Dark, role: PartRole.Gear),
    }, default);

    /// <summary>A transport (C-130-like proportions; y = wingspan): round fuselage, nose, cockpit glass, a straight high wing with
    /// four engines, the raised tail and its fin and tailplane.</summary>
    public static readonly ShapeKit CargoPlane = new(new[]
    {
        Cyl(PartAxis.X, -0.02f, 0f, 0.32f, 0.80f, 0f, 0.37f, ColourRole.Body),               // fuselage
        Cone(PartAxis.X, 0.44f, 0f, 0.33f, 0.10f, 0f, 0.36f, ColourRole.Body),               // nose
        Box(0.40f, 0f, 0.47f, 0.06f, 0.08f, 0.08f, ColourRole.Glass),                        // cockpit
        Box(0.05f, 0f, 0.58f, 0.13f, 1.0f, 0.03f, ColourRole.Body),                          // high wing, straight
        Cyl(PartAxis.X, 0.12f, 0.17f, 0.54f, 0.16f, 0f, 0.12f, ColourRole.Dark),             // engines
        Cyl(PartAxis.X, 0.12f, -0.17f, 0.54f, 0.16f, 0f, 0.12f, ColourRole.Dark),
        Cyl(PartAxis.X, 0.12f, 0.33f, 0.54f, 0.16f, 0f, 0.12f, ColourRole.Dark),
        Cyl(PartAxis.X, 0.12f, -0.33f, 0.54f, 0.16f, 0f, 0.12f, ColourRole.Dark),
        Box(-0.40f, 0f, 0.42f, 0.20f, 0.07f, 0.22f, ColourRole.Body, -12f),                  // raised tail section
        Box(-0.42f, 0f, 0.72f, 0.14f, 0.012f, 0.44f, ColourRole.Body, -20f),                 // fin
        Box(-0.45f, 0f, 0.56f, 0.12f, 0.40f, 0.02f, ColourRole.Body),                        // tailplane
        Box(0.05f, 0.08f, 0.07f, 0.20f, 0.04f, 0.14f, ColourRole.Dark, role: PartRole.Gear),                      // main-gear pods
        Box(0.05f, -0.08f, 0.07f, 0.20f, 0.04f, 0.14f, ColourRole.Dark, role: PartRole.Gear),
        Box(0.36f, 0f, 0.07f, 0.03f, 0.02f, 0.14f, ColourRole.Dark, role: PartRole.Gear),                         // nose gear
    }, default);

    /// <summary>⭐ CE-1086 (§6n N-7) — a quadcopter (an FPV drone; x, y = its rotor span): a body, an X frame, four motor pods and four
    /// rotors (each spins about its own motor, <see cref="PartRole.Rotor"/>), the camera at the front, the warhead slung under it.</summary>
    public static readonly ShapeKit Drone = new(new[]
    {
        Box(0f, 0f, 0.45f, 0.36f, 0.30f, 0.34f, ColourRole.Body),                            // body
        Box(0f, 0f, 0.50f, 1.15f, 0.07f, 0.10f, ColourRole.Dark, yaw: 45f),                   // frame arm, front-left to rear-right
        Box(0f, 0f, 0.50f, 1.15f, 0.07f, 0.10f, ColourRole.Dark, yaw: -45f),                  // frame arm, front-right to rear-left
        Cyl(PartAxis.Z, 0.36f, 0.36f, 0.58f, 0.13f, 0f, 0.22f, ColourRole.Metal),            // motor pods
        Cyl(PartAxis.Z, 0.36f, -0.36f, 0.58f, 0.13f, 0f, 0.22f, ColourRole.Metal),
        Cyl(PartAxis.Z, -0.36f, 0.36f, 0.58f, 0.13f, 0f, 0.22f, ColourRole.Metal),
        Cyl(PartAxis.Z, -0.36f, -0.36f, 0.58f, 0.13f, 0f, 0.22f, ColourRole.Metal),
        Box(0.36f, 0.36f, 0.72f, 0.46f, 0.05f, 0.02f, ColourRole.Dark, role: PartRole.Rotor),   // rotors (two blades each)
        Box(0.36f, -0.36f, 0.72f, 0.46f, 0.05f, 0.02f, ColourRole.Dark, role: PartRole.Rotor),
        Box(-0.36f, 0.36f, 0.72f, 0.46f, 0.05f, 0.02f, ColourRole.Dark, role: PartRole.Rotor),
        Box(-0.36f, -0.36f, 0.72f, 0.46f, 0.05f, 0.02f, ColourRole.Dark, role: PartRole.Rotor),
        Box(0.21f, 0f, 0.50f, 0.07f, 0.10f, 0.14f, ColourRole.Glass),                        // the camera, at the front
        Cyl(PartAxis.X, 0.02f, 0f, 0.16f, 0.62f, 0f, 0.30f, ColourRole.Dark),                // the warhead, slung under
    }, default);

    /// <summary>
    /// ⭐ CE-1092 (docs/DESIGN_Map_3D_Mode.md §6n N-8) — an attack plane (A-10-like; y = span): a round fuselage with the GAU-8's barrel out
    /// of the nose, a low straight wing, two engines high on the rear fuselage, the tailplane and its TWIN fins. Its bombs are
    /// <see cref="AttackJetBombs"/>, drawn one per round left on its bomb rack.
    /// </summary>
    public static readonly ShapeKit AttackJet = new(new[]
    {
        Cyl(PartAxis.X, 0.02f, 0f, 0.40f, 0.78f, 0f, 0.30f, ColourRole.Body),               // fuselage
        Cone(PartAxis.X, 0.45f, 0f, 0.40f, 0.08f, 0f, 0.28f, ColourRole.Body),              // nose
        Cyl(PartAxis.X, 0.50f, 0f, 0.34f, 0.07f, 0f, 0.05f, ColourRole.Metal),              // the GAU-8's barrel
        Box(0.30f, 0f, 0.57f, 0.10f, 0.06f, 0.12f, ColourRole.Glass),                       // canopy
        Box(0.02f, 0f, 0.30f, 0.15f, 1.00f, 0.03f, ColourRole.Body),                        // the straight wing, low
        Cyl(PartAxis.X, -0.20f, 0.10f, 0.64f, 0.18f, 0f, 0.24f, ColourRole.Dark),           // engines, high on the rear fuselage
        Cyl(PartAxis.X, -0.20f, -0.10f, 0.64f, 0.18f, 0f, 0.24f, ColourRole.Dark),
        Box(-0.42f, 0f, 0.58f, 0.10f, 0.32f, 0.025f, ColourRole.Body),                      // tailplane
        Box(-0.43f, 0.16f, 0.74f, 0.10f, 0.012f, 0.32f, ColourRole.Body),                   // twin fins
        Box(-0.43f, -0.16f, 0.74f, 0.10f, 0.012f, 0.32f, ColourRole.Body),
        Box(0.12f, 0f, 0.13f, 0.02f, 0.02f, 0.26f, ColourRole.Dark, role: PartRole.Gear),
        Box(0.02f, 0.15f, 0.13f, 0.03f, 0.02f, 0.26f, ColourRole.Dark, role: PartRole.Gear),
        Box(0.02f, -0.15f, 0.13f, 0.03f, 0.02f, 0.26f, ColourRole.Dark, role: PartRole.Gear),
    }, default);

    // ── ⭐ CE-1103 (docs/DESIGN_Map_3D_Mode.md §6s) — the AH-64: authored in its own CENTRE-OF-GRAVITY metres (x forward, y left, z up from
    //    the CG), then put into the kit box by the geometry's own offsets (Body.Geometry: 17.73 × 14.63 × 3.87, BodyCentreX −1.5, the box
    //    bottom 1.335 m below the CG) — so a part lands where the TKB's own numbers (the turret pivot, the wheels) put things ──────────
    private const float AhL = 17.73f, AhW = 14.63f, AhH = 3.87f, AhRefX = -1.5f, AhBottom = -1.335f;

    private static KitPart AhBox(float x, float y, float z, float lx, float wy, float hz, ColourRole c, float pitch = 0f, PartRole role = PartRole.Hull)
        => Box((x - AhRefX) / AhL, y / AhW, (z - AhBottom) / AhH, lx / AhL, wy / AhW, hz / AhH, c, pitch, role: role);

    private static KitPart AhCylX(float x, float y, float z, float length, float diameter, ColourRole c, PartRole role = PartRole.Hull)
        => Cyl(PartAxis.X, (x - AhRefX) / AhL, y / AhW, (z - AhBottom) / AhH, length / AhL, 0f, diameter / AhH, c, role);

    /// <summary>
    /// ⭐ CE-1103 (§6s H-1, H-2) — an attack helicopter (AH-64-like): a slim fuselage, the gunner's canopy low in front and the pilot's
    /// raised behind it, a sensor ball on the nose, engine nacelles beside the mast, stub wings each with a rocket pod (inboard) and a
    /// missile rail (outboard), a long tail boom with a swept fin, a stabiliser and the tail rotor on its left, a four-blade main rotor, and
    /// the CHIN GUN — an articulated turret and barrel, placed by the TKB turret (<see cref="KitFromTkb"/>) and turned by its pose.
    /// </summary>
    public static readonly ShapeKit AttackHelicopter = new(new[]
    {
        AhBox(0.9f, 0f, -0.15f, 6.6f, 1.0f, 1.55f, ColourRole.Body),                   // fuselage
        AhBox(5.0f, 0f, -0.35f, 1.6f, 0.85f, 1.1f, ColourRole.Body),                   // nose
        AhBox(6.05f, 0f, -0.45f, 0.55f, 0.6f, 0.6f, ColourRole.Dark),                  // the nose sensor ball
        AhBox(4.2f, 0f, 0.55f, 1.4f, 0.8f, 0.55f, ColourRole.Glass),                   // the gunner's canopy, low in front
        AhBox(2.85f, 0f, 0.85f, 1.5f, 0.82f, 0.62f, ColourRole.Glass),                 // the pilot's, raised behind
        AhCylX(-0.4f, 0.8f, 0.6f, 2.4f, 0.62f, ColourRole.Body),                       // engine nacelles
        AhCylX(-0.4f, -0.8f, 0.6f, 2.4f, 0.62f, ColourRole.Body),
        AhBox(0f, 0f, 0.85f, 1.6f, 0.8f, 0.5f, ColourRole.Body),                       // the rotor pylon
        Cyl(PartAxis.Z, (0f - AhRefX) / AhL, 0f, (1.45f - AhBottom) / AhH, 0.3f / AhL, 0f, 0.75f / AhH, ColourRole.Metal),   // mast
        AhBox(0f, 0f, 1.95f, 14.6f, 0.55f, 0.08f, ColourRole.Dark, role: PartRole.Rotor),   // main rotor, four blades
        AhBox(0f, 0f, 1.95f, 0.55f, 14.6f, 0.08f, ColourRole.Dark, role: PartRole.Rotor),
        AhBox(-5.4f, 0f, 0.15f, 6.2f, 0.5f, 0.65f, ColourRole.Body),                   // tail boom
        AhBox(-8.4f, 0f, 1.05f, 1.1f, 0.12f, 1.9f, ColourRole.Body, pitch: -20f),      // the swept fin
        AhBox(-8.6f, 0f, 0.0f, 0.8f, 3.4f, 0.07f, ColourRole.Body),                    // horizontal stabiliser
        AhBox(-8.7f, 0.25f, 1.6f, 2.8f, 0.05f, 0.2f, ColourRole.Dark, role: PartRole.TailRotor),   // tail rotor, on the left
        AhBox(-8.7f, 0.25f, 1.6f, 0.2f, 0.05f, 2.8f, ColourRole.Dark, role: PartRole.TailRotor),
        AhBox(0.7f, 1.55f, 0.35f, 1.1f, 2.0f, 0.12f, ColourRole.Body),                 // stub wings
        AhBox(0.7f, -1.55f, 0.35f, 1.1f, 2.0f, 0.12f, ColourRole.Body),
        AhCylX(0.6f, 1.3f, 0.0f, 1.7f, 0.42f, ColourRole.Dark),                        // rocket pods, inboard
        AhCylX(0.6f, -1.3f, 0.0f, 1.7f, 0.42f, ColourRole.Dark),
        AhBox(0.7f, 2.3f, 0.0f, 1.7f, 0.45f, 0.42f, ColourRole.Metal),                 // missile rails, outboard
        AhBox(0.7f, -2.3f, 0.0f, 1.7f, 0.45f, 0.42f, ColourRole.Metal),
        AhBox(4.3f, 0f, -0.95f, 0.5f, 0.5f, 0.35f, ColourRole.Dark, role: PartRole.Turret),   // the chin turret (KitFromTkb places it)
        AhCylX(5.0f, 0f, -1.0f, 1.0f, 0.1f, ColourRole.Metal, PartRole.Gun),           // its barrel (KitFromTkb sizes it to the muzzle)
        AhBox(1.8f, 1.0f, -0.95f, 0.15f, 0.12f, 0.75f, ColourRole.Dark, role: PartRole.Gear),   // gear, when the TKB gives none
        AhBox(1.8f, -1.0f, -0.95f, 0.15f, 0.12f, 0.75f, ColourRole.Dark, role: PartRole.Gear),
        AhBox(-8.6f, 0f, -0.8f, 0.12f, 0.1f, 0.9f, ColourRole.Dark, role: PartRole.Gear),
    }, new KitPivots(new Vector2((4.3f - AhRefX) / AhL, 0f), new Vector2((4.5f - AhRefX) / AhL, (-1.0f - AhBottom) / AhH)));

    /// <summary>⭐ CE-1092 — the attack plane's bombs on their wing pylons (Mk-82: 2.2 m, 0.27 m), outboard first; a pylon each.</summary>
    public static readonly KitPart[] AttackJetBombs =
    [
        Cyl(PartAxis.X, 0.03f, 0.31f, 0.20f, 0.135f, 0f, 0.06f, ColourRole.Dark),
        Cyl(PartAxis.X, 0.03f, -0.31f, 0.20f, 0.135f, 0f, 0.06f, ColourRole.Dark),
        Cyl(PartAxis.X, 0.03f, 0.19f, 0.20f, 0.135f, 0f, 0.06f, ColourRole.Dark),
        Cyl(PartAxis.X, 0.03f, -0.19f, 0.20f, 0.135f, 0f, 0.06f, ColourRole.Dark),
    ];

    /// <summary>⭐ CE-1092 — the pylons the bombs hang from (drawn whether loaded or not).</summary>
    public static readonly KitPart[] AttackJetPylons =
    [
        Box(0.03f, 0.31f, 0.25f, 0.06f, 0.008f, 0.06f, ColourRole.Dark),
        Box(0.03f, -0.31f, 0.25f, 0.06f, 0.008f, 0.06f, ColourRole.Dark),
        Box(0.03f, 0.19f, 0.25f, 0.06f, 0.008f, 0.06f, ColourRole.Dark),
        Box(0.03f, -0.19f, 0.25f, 0.06f, 0.008f, 0.06f, ColourRole.Dark),
    ];

    /// <summary>⭐ CE-1089 (§6n N-5) — a self-propelled howitzer (M109-like; x includes the barrel): tracks, hull, a big boxy turret set
    /// back, a long barrel with a muzzle brake and its bore evacuator, the travel lock folded on the glacis.</summary>
    public static readonly ShapeKit SpArtillery = new(new[]
    {
        Box(-0.12f, 0.38f, 0.16f, 0.70f, 0.24f, 0.32f, ColourRole.Dark),                          // track, left (the hull is behind the barrel)
        Box(-0.12f, -0.38f, 0.16f, 0.70f, 0.24f, 0.32f, ColourRole.Dark),                         // track, right
        Box(-0.12f, 0f, 0.40f, 0.68f, 0.56f, 0.32f, ColourRole.Body),                            // hull
        Box(-0.20f, 0f, 0.72f, 0.42f, 0.62f, 0.34f, ColourRole.Body, role: PartRole.Turret),     // the big turret
        Cyl(PartAxis.X, 0.20f, 0f, 0.72f, 0.62f, 0f, 0.06f, ColourRole.Metal, PartRole.Gun),     // barrel
        Cyl(PartAxis.X, 0.17f, 0f, 0.72f, 0.07f, 0f, 0.09f, ColourRole.Metal, PartRole.Gun),     // bore evacuator
        Cyl(PartAxis.X, 0.50f, 0f, 0.72f, 0.04f, 0f, 0.10f, ColourRole.Dark, PartRole.Gun),      // muzzle brake
        Box(0.21f, 0f, 0.46f, 0.03f, 0.10f, 0.20f, ColourRole.Dark, -30f),                       // travel lock, folded
    }, new KitPivots(new Vector2(-0.20f, 0f), new Vector2(-0.06f, 0.72f)));

    // ── ⭐ CE-6007 (showcase world, DESIGN_City_Battle_Showcase V-1b; 🔒 user 2026-11-13: "no need to look armored") — the BULLDOZER ───────────────────
    private const float DzL = 8.0f, DzW = 4.3f, DzH = 4.0f;   // a D9: 8 m with the blade, the blade 4.3 m wide, 4 m to the ROPS roof

    /// <summary>A bulldozer box from METRES (x forward, y left, z up from the ground), as the fractions a part is.</summary>
    private static KitPart Dz(float cx, float cy, float cz, float lx, float ly, float lz, ColourRole c, float pitch = 0f)
        => Box(cx / DzL, cy / DzW, cz / DzH, lx / DzL, ly / DzW, lz / DzH, c, pitch);

    /// <summary>A bulldozer cylinder from METRES: <paramref name="len"/> along its axis, <paramref name="dia"/> across (an X cylinder may pitch).</summary>
    private static KitPart DzCyl(PartAxis axis, float cx, float cy, float cz, float len, float dia, ColourRole c, float pitch = 0f)
    {
        var centre = new Vector3(cx / DzL, cy / DzW, cz / DzH);
        var extent = axis switch
        {
            PartAxis.X => new Vector3(len / DzL, 0f, dia / DzH),
            PartAxis.Y => new Vector3(0f, len / DzW, dia / DzH),
            _ => new Vector3(dia / DzL, 0f, len / DzH),
        };
        return new KitPart(PartShape.Cylinder, centre, extent, c, axis, PitchDegrees: pitch);
    }

    private static KitPart[] BulldozerParts()
    {
        var p = new List<KitPart>(48);
        foreach (float s in new[] { 1f, -1f })   // the two track units: a run on the ground, a front idler, a HIGH rear sprocket, the slope between, the top run, the fender
        {
            float y = s * 1.35f;
            p.Add(Dz(0.1f, y, 0.6f, 3.8f, 0.85f, 1.2f, ColourRole.Dark));                  // track on the ground
            p.Add(DzCyl(PartAxis.Y, 2.0f, y, 0.6f, 0.85f, 1.2f, ColourRole.Dark));          // front idler
            p.Add(DzCyl(PartAxis.Y, -2.2f, y, 1.05f, 0.85f, 1.5f, ColourRole.Dark));        // the elevated rear sprocket (a dozer's high drive)
            p.Add(Dz(-1.95f, y, 0.85f, 1.7f, 0.85f, 0.35f, ColourRole.Dark, 30f));         // the slope up to it
            p.Add(Dz(0f, y, 1.32f, 4.0f, 0.85f, 0.2f, ColourRole.Dark, 6f));               // the top run
            p.Add(Dz(0.15f, y, 1.58f, 2.7f, 0.95f, 0.12f, ColourRole.Body));               // the fender
            p.Add(Dz(1.75f, s * 2.0f, 0.9f, 3.5f, 0.3f, 0.45f, ColourRole.Body));          // the push arm, outside the track, to the blade
            p.Add(Dz(2.15f, s * 0.95f, 1.9f, 0.3f, 0.3f, 0.8f, ColourRole.Body));          // the ram bracket on the radiator guard
            p.Add(DzCyl(PartAxis.X, 2.8f, s * 1.0f, 1.8f, 1.5f, 0.2f, ColourRole.Metal, 20f));   // the lift ram, hood to blade
            p.Add(Dz(3.6f, s * 2.05f, 0.9f, 0.5f, 0.2f, 1.6f, ColourRole.Body));           // the blade's end wing
        }
        // the hull: the lower tub, the hood, the grille, the exhaust stack and air cleaner, the rear deck
        p.Add(Dz(-0.2f, 0f, 1.0f, 4.4f, 1.9f, 0.6f, ColourRole.Body));                  // the lower hull
        p.Add(Dz(1.25f, 0f, 1.65f, 1.8f, 1.35f, 0.9f, ColourRole.Body));                // the hood (the engine is in FRONT on a dozer)
        p.Add(Dz(2.17f, 0f, 1.65f, 0.06f, 1.1f, 0.7f, ColourRole.Dark));                // the radiator grille
        p.Add(DzCyl(PartAxis.Z, 1.5f, -0.45f, 2.7f, 1.2f, 0.22f, ColourRole.Metal));    // the exhaust stack
        p.Add(DzCyl(PartAxis.Z, 1.2f, 0.5f, 2.5f, 0.8f, 0.3f, ColourRole.Metal));       // the air pre-cleaner
        p.Add(Dz(-2.0f, 0f, 1.55f, 1.2f, 1.9f, 0.9f, ColourRole.Body));                 // the rear deck over the final drives
        // the open cab: a floor, a seat, FOUR ROPS pillars, a roof, glass only in the upper half (the operator shows below)
        p.Add(Dz(-0.55f, 0f, 1.35f, 1.8f, 1.7f, 0.1f, ColourRole.Body));                // the cab floor
        p.Add(Dz(-0.8f, 0f, 1.8f, 0.5f, 0.5f, 0.45f, ColourRole.Dark));                 // the seat
        p.Add(Dz(-1.05f, 0f, 2.25f, 0.1f, 0.5f, 0.6f, ColourRole.Dark));                // the seat back
        foreach (float px in new[] { 0.25f, -1.35f })
            foreach (float py in new[] { 0.8f, -0.8f })
                p.Add(Dz(px, py, 2.4f, 0.1f, 0.1f, 2.2f, ColourRole.Body));              // the ROPS pillars
        p.Add(Dz(-0.55f, 0f, 3.55f, 1.9f, 1.8f, 0.08f, ColourRole.Body));               // the roof
        p.Add(Dz(0.25f, 0f, 3.0f, 0.03f, 1.5f, 0.8f, ColourRole.Glass));                // windscreen (upper)
        p.Add(Dz(-1.35f, 0f, 3.0f, 0.03f, 1.5f, 0.8f, ColourRole.Glass));               // rear glass (upper)
        p.Add(Dz(-0.55f, 0.8f, 3.0f, 1.5f, 0.03f, 0.8f, ColourRole.Glass));             // side glass, left (upper)
        p.Add(Dz(-0.55f, -0.8f, 3.0f, 1.5f, 0.03f, 0.8f, ColourRole.Glass));            // side glass, right (upper)
        // the cab's LOWER walls (CE-11114, cross-lane edit in ui's look, user/coordinator 2026-12-13): a real D9's cab is enclosed up to the glass; without them a round down the centre line passes between hood and seat
        foreach (float wy in new[] { 0.8f, -0.8f })
            p.Add(Dz(-0.5f, wy, 1.95f, 1.7f, 0.06f, 1.3f, ColourRole.Body));              // the door panel, hull top to the glass sill
        p.Add(Dz(0.25f, 0f, 1.95f, 0.06f, 1.5f, 1.3f, ColourRole.Body));                  // the firewall, hood rear to the windscreen sill
        // the blade: a wide curved mould-board (leaning a little forward), its cutting edge, a back brace
        p.Add(Dz(3.7f, 0f, 0.95f, 0.45f, 4.3f, 1.8f, ColourRole.Body, 8f));             // the blade
        p.Add(Dz(3.93f, 0f, 0.1f, 0.12f, 4.3f, 0.2f, ColourRole.Metal));                // the cutting edge
        p.Add(Dz(3.4f, 0f, 1.0f, 0.1f, 2.0f, 0.9f, ColourRole.Body));                   // the back brace
        // the rear ripper: the frame, the beam, the shank trailing behind
        p.Add(Dz(-2.95f, 0f, 1.4f, 0.7f, 1.2f, 0.5f, ColourRole.Body));                  // the ripper frame
        p.Add(Dz(-3.45f, 0f, 1.0f, 0.4f, 2.0f, 0.4f, ColourRole.Body));                 // the beam
        p.Add(Dz(-3.68f, 0f, 0.53f, 0.15f, 0.3f, 1.0f, ColourRole.Metal, 20f));          // the shank
        return p.ToArray();
    }

    /// <summary>⭐ CE-6007 — a D9-class bulldozer (x forward, the blade at +x): see <see cref="BulldozerParts"/>. No articulated part: the blade and the
    /// ripper are drawn lowered; a lift pose would be a part role of its own (not needed by the showcase).</summary>
    public static readonly ShapeKit Bulldozer = new(BulldozerParts(), default);

    // ── ⭐ CE-4624 (docs/designs/minefields/DESIGN_Minefields.md §3a MS-U4; the mockup minefields-visuals.svg "The mine clearer") — the MINE CLEARER: a tracked engineer carrier, a launcher at the rear, a flail on two arms ─────
    // Metres as the mockup (scripts/gen-minefields-mockup.py clearer()) draws them, ALL shifted by McShift in x so the box is centred on the footprint: tracks 7.0 m, hull 6.6 × 1.0 at z 1.35, a
    // superstructure 3.0 × 0.75 at z 2.2 (no turret: an engineer vehicle), the line-charge launcher box 1.6 × 0.45 at the rear top (x −2.6, z 2.75) with its rail, two arms forward to a Ø 0.75
    // flail drum (x 4.6, z 0.75) whose chains lash out to 0.9 m. The drum is the only moving part (<see cref="PartRole.FlailDrum"/>).
    private const float McL = 9.2f, McW = 3.5f, McH = 3.3f;
    private const float McShift = -1.0f;                      // the mockup's x → the kit's x (the tracks reach −3.5 → −4.5, the chain tips +5.5 → +4.5: the box is ±4.6)
    private const float McDrumX = 4.6f + McShift, McDrumZ = 0.75f;
    /// <summary>The flail drum's chains: how many per row, and the rows' y (the drum is 3.4 m wide). Alternate rows are staggered by half a pitch so the spin reads from above.</summary>
    private const int McChains = 8;
    private static readonly float[] McRows = { -1.4f, -0.7f, 0f, 0.7f, 1.4f };

    /// <summary>A mine-clearer box from the MOCKUP's metres (x forward, y left, z up; <paramref name="x"/> is the mockup's — the shift is applied here).</summary>
    private static KitPart Mc(float x, float cy, float cz, float lx, float ly, float lz, ColourRole c, float pitch = 0f, PartRole role = PartRole.Hull)
        => Box((x + McShift) / McL, cy / McW, cz / McH, lx / McL, ly / McW, lz / McH, c, pitch, role: role);

    /// <summary>A mine-clearer cylinder from the mockup's metres: <paramref name="len"/> along its axis, <paramref name="dia"/> across.</summary>
    private static KitPart McCyl(PartAxis axis, float x, float cy, float cz, float len, float dia, ColourRole c, PartRole role = PartRole.Hull)
    {
        var centre = new Vector3((x + McShift) / McL, cy / McW, cz / McH);
        var extent = axis switch
        {
            PartAxis.X => new Vector3(len / McL, 0f, dia / McH),
            PartAxis.Y => new Vector3(0f, len / McW, dia / McH),
            _ => new Vector3(dia / McL, 0f, len / McH),
        };
        // the flail's parts turn about the drum's centre (a lateral axis through it): its fraction is the pivot
        return new KitPart(PartShape.Cylinder, centre, extent, c, axis, Role: role,
                           SwingPivot: role == PartRole.FlailDrum ? new Vector3(McDrumX / McL, 0f, McDrumZ / McH) : null);
    }

    private static KitPart[] MineClearerParts()
    {
        var p = new List<KitPart>(140);
        foreach (float s in new[] { 1f, -1f })   // the two track units: a run 7.0 m long, the road wheels' faces on its outer side
        {
            float y = s * 1.3f;
            p.Add(Mc(0f, y, 0.45f, 7.0f, 0.8f, 0.9f, ColourRole.Dark));                                       // the track
            for (int i = 0; i < 7; i++)
                p.Add(McCyl(PartAxis.Y, -3.0f + i, s * 1.72f, 0.45f, 0.06f, 0.62f, ColourRole.Metal));        // a road wheel's face (the mockup's lighter squares)
            p.Add(Mc(3.6f, s * 1.55f, 1.55f, 1.8f, 0.2f, 0.22f, ColourRole.Body, 22f));                        // the arm, hull front to the drum's end (pitched down 22°)
            p.Add(Mc(4.55f, s * 1.65f, 1.0f, 0.15f, 0.2f, 0.5f, ColourRole.Dark));                             // its bracket on the drum's end
        }
        // the hull and the superstructure (no turret)
        p.Add(Mc(-0.2f, 0f, 1.35f, 6.6f, 2.5f, 1.0f, ColourRole.Body));                                       // the hull, 6.6 × 1.0
        p.Add(Mc(-0.8f, 0f, 2.2f, 3.0f, 2.0f, 0.75f, ColourRole.Body));                                       // the superstructure, 3.0 × 0.75
        p.Add(Mc(0.71f, 0f, 2.3f, 0.04f, 1.6f, 0.4f, ColourRole.Glass));                                      // the front vision slit
        p.Add(Mc(-0.4f, 1.01f, 2.3f, 1.4f, 0.04f, 0.35f, ColourRole.Glass));                                  // side glass, left
        p.Add(Mc(-0.4f, -1.01f, 2.3f, 1.4f, 0.04f, 0.35f, ColourRole.Glass));                                 // side glass, right
        p.Add(Mc(3.15f, 0f, 1.35f, 0.1f, 2.2f, 0.7f, ColourRole.Dark));                                       // the front plate the arms hang from
        // the line-charge launcher at the REAR top: the box 1.6 × 0.45 (x −2.6, z 2.75) and its two rails, raised toward the front
        p.Add(Mc(-2.6f, 0f, 2.75f, 1.6f, 1.6f, 0.45f, ColourRole.Body));                                      // the launcher box
        p.Add(Mc(-3.0f, 0f, 2.15f, 0.9f, 1.3f, 0.7f, ColourRole.Dark));                                       // its pedestal on the rear deck (the box overhangs it)
        foreach (float rs in new[] { 1f, -1f })
            p.Add(Mc(-2.0f, rs * 0.45f, 3.0f, 1.2f, 0.1f, 0.08f, ColourRole.Metal, -18f));                    // a rail, pitched up 18° (the mockup's −18)
        // the flail: the drum across the front (3.4 m wide, Ø 0.75) and the chains lashing out from it, with a ball at each tip
        p.Add(McCyl(PartAxis.Y, 4.6f, 0f, McDrumZ, 3.4f, 0.75f, ColourRole.Dark, PartRole.FlailDrum));        // the drum
        for (int r = 0; r < McRows.Length; r++)
            for (int i = 0; i < McChains; i++)
            {
                float a = (i + (r % 2) * 0.5f) * MathF.PI * 2f / McChains;   // the chain's angle on the drum (counter-clockwise from +x, z up)
                float c = MathF.Cos(a), sn = MathF.Sin(a);
                float tip = sn < -0.5f ? MathF.Min(0.9f, (McDrumZ - 0.05f) / -sn) : 0.9f;   // a chain pointing down stops at the ground, as the mockup clamps it
                float mid = (0.38f + tip) / 2f, len = tip - 0.38f;
                var chain = Mc(4.6f + c * mid, McRows[r], McDrumZ + sn * mid, len, 0.04f, 0.04f, ColourRole.Dark, -a * 180f / MathF.PI, PartRole.FlailDrum);
                var ball = Mc(4.6f + c * tip, McRows[r], McDrumZ + sn * tip, 0.14f, 0.14f, 0.14f, ColourRole.Dark, 0f, PartRole.FlailDrum);
                var pivot = new Vector3(McDrumX / McL, 0f, McDrumZ / McH);
                p.Add(chain with { SwingPivot = pivot });
                p.Add(ball with { SwingPivot = pivot });
            }
        return p.ToArray();
    }

    /// <summary>⭐ CE-4624 — the mine clearer (x forward, the flail at +x, the launcher at the rear): see <see cref="MineClearerParts"/>. No turret; the flail drum and its chains
    /// (<see cref="PartRole.FlailDrum"/>) turn on <see cref="MotionPose.Flail"/>.</summary>
    public static readonly ShapeKit MineClearer = new(MineClearerParts(), default);

    // ── ⭐ CE-6502 (docs/designs/engineering/DESIGN_Bridge_Laying.md §13 U-6; mockup UX/bridge-laying-ui-visual.svg ④) — the two bridge engineers ─────────────────────
    //    Each kit's metres ARE the TKB's box (NedTkbCatalog: 118 13.4 × 4.0 × 4.0 m, 119 11.0 × 2.6 × 3.5 m). The SPAN parts carry KitPart.Round 0: the layer draws them while the
    //    engineer carries a span (rounds = Full) and leaves them out once it is laid (BridgeLayerLook NoSpan ⇒ rounds 0) — the launcher canisters' one rule, no new hiding path.
    private const float BlL = 13.4f, BlW = 4.0f, BlH = 4.0f, FbL = 11.0f, FbW = 2.6f, FbH = 3.5f;
    /// <summary>The floating-bridge truck's wheel radius (m) — what its wheels roll on (<see cref="MotionTracker"/>).</summary>
    public const float FloatingBridgeWheelRadius = 0.55f;
    /// <summary>The <see cref="KitPart.Round"/> every span part carries: drawn while rounds &gt; 0 (a span on board), left out at 0.</summary>
    public const int BridgeSpanRound = 0;

    private static KitPart Bl(float cx, float cy, float cz, float lx, float ly, float lz, ColourRole c, bool span = false)
    {
        var p = Box(cx / BlL, cy / BlW, cz / BlH, lx / BlL, ly / BlW, lz / BlH, c);
        return span ? p with { Round = BridgeSpanRound } : p;
    }

    private static KitPart Fb(float cx, float cy, float cz, float lx, float ly, float lz, ColourRole c, bool span = false, float pitch = 0f)
    {
        var p = Box(cx / FbL, cy / FbW, cz / FbH, lx / FbL, ly / FbW, lz / FbH, c, pitch);
        return span ? p with { Round = BridgeSpanRound } : p;
    }

    private static KitPart[] BridgeLayerParts()
    {
        var p = new List<KitPart>(40);
        foreach (float s in new[] { 1f, -1f })   // the tank chassis' two track units: 7.6 m, seven road wheels each
        {
            p.Add(Bl(0f, s * 1.5f, 0.45f, 7.6f, 0.75f, 0.9f, ColourRole.Dark));
            for (int i = 0; i < 7; i++)
                p.Add(Cyl(PartAxis.Y, (-3.0f + i) / BlL, s * 1.9f / BlW, 0.45f / BlH, 0f, 0.06f / BlW, 0.62f / BlH, ColourRole.Metal));
        }
        p.Add(Bl(0f, 0f, 1.35f, 7.6f, 3.0f, 1.0f, ColourRole.Body));          // the hull
        p.Add(Bl(2.6f, 0f, 2.15f, 1.6f, 1.6f, 0.6f, ColourRole.Body));        // the driver's / commander's cupola block, front
        p.Add(Bl(3.42f, 0f, 2.2f, 0.04f, 1.2f, 0.25f, ColourRole.Glass));     // its vision block
        p.Add(Bl(-3.0f, 0f, 2.15f, 1.2f, 2.6f, 0.6f, ColourRole.Dark));       // the launching arm's frame at the rear, under the span's hinge
        p.Add(Bl(3.9f, 0f, 1.1f, 0.25f, 3.0f, 0.8f, ColourRole.Dark));        // the stabiliser blade across the front
        // the folded scissor span on the roof: two halves stacked, the length of the TKB's box, the deck's width; their hinge plates at the ends
        p.Add(Bl(0f, 0f, 2.75f, 13.4f, 4.0f, 0.45f, ColourRole.Metal, span: true));
        p.Add(Bl(0f, 0f, 3.25f, 13.4f, 4.0f, 0.45f, ColourRole.Metal, span: true));
        foreach (float s in new[] { 1f, -1f })
            p.Add(Bl(0f, s * 1.98f, 3.0f, 13.0f, 0.06f, 0.95f, ColourRole.Dark, span: true));   // the treadway's side girders
        p.Add(Bl(6.6f, 0f, 3.0f, 0.2f, 3.6f, 0.95f, ColourRole.Dark, span: true));               // the folded ends
        p.Add(Bl(-6.6f, 0f, 3.0f, 0.2f, 3.6f, 0.95f, ColourRole.Dark, span: true));
        return p.ToArray();
    }

    private static KitPart FbTyre(float x, float y)
        => Cyl(PartAxis.Y, x / FbL, y / FbW, FloatingBridgeWheelRadius / FbH, 0f, 0.45f / FbW, 2f * FloatingBridgeWheelRadius / FbH, ColourRole.Dark);

    private static KitPart FbSpoke(float x, float y)   // the bar across the wheel, so the roll shows
        => new(PartShape.Box, new Vector3(x / FbL, y / FbW, FloatingBridgeWheelRadius / FbH), new Vector3(1.15f / FbL, 0.5f / FbW, 0.12f / FbH), ColourRole.Metal, Role: PartRole.WheelSpoke);

    private static KitPart[] FloatingBridgeParts()
    {
        var p = new List<KitPart>(40);
        foreach (float x in new[] { 4.0f, 2.5f, -2.0f, -3.5f })   // four axles
            foreach (float s in new[] { 1f, -1f })
            {
                p.Add(FbTyre(x, s * 1.05f));
                p.Add(FbSpoke(x, s * 1.05f));
            }
        p.Add(Fb(0f, 0f, 1.05f, 10.6f, 1.9f, 0.5f, ColourRole.Dark));       // the chassis frame
        p.Add(Fb(-1.2f, 0f, 1.45f, 7.6f, 2.5f, 0.3f, ColourRole.Body));     // the bed
        // the cab, forward
        p.Add(Fb(4.45f, 0f, 2.05f, 2.0f, 2.5f, 1.7f, ColourRole.Body));
        p.Add(Fb(5.47f, 0f, 2.45f, 0.04f, 2.1f, 0.7f, ColourRole.Glass));    // the windscreen
        p.Add(Fb(4.55f, 1.26f, 2.45f, 1.2f, 0.04f, 0.6f, ColourRole.Glass));
        p.Add(Fb(4.55f, -1.26f, 2.45f, 1.2f, 0.04f, 0.6f, ColourRole.Glass));
        p.Add(Fb(5.42f, 0f, 1.35f, 0.12f, 2.5f, 0.3f, ColourRole.Dark));     // the front bumper
        p.Add(Fb(-0.4f, 0f, 1.85f, 0.4f, 0.5f, 0.5f, ColourRole.Dark, pitch: -35f));   // the hydraulic launching arm's foot
        // the folded ribbon bay on the bed: a block the bed's length and width, the W of its folded pontoons on each side
        p.Add(Fb(-1.4f, 0f, 2.45f, 6.8f, 2.6f, 1.7f, ColourRole.Metal, span: true));
        foreach (float s in new[] { 1f, -1f })
            for (int k = 0; k < 4; k++)
                p.Add(Fb(-4.2f + k * 1.85f, s * 1.27f, 2.6f, 1.9f, 0.05f, 0.08f, ColourRole.Dark, span: true, pitch: k % 2 == 0 ? 28f : -28f));   // the pontoons' folds
        p.Add(Fb(-1.4f, 0f, 3.32f, 6.8f, 2.4f, 0.06f, ColourRole.Dark, span: true));   // the roadway's top
        return p.ToArray();
    }

    // ── ⭐ CE-6503 (DESIGN_Bridge_Laying §13.4; mockup UX/laid-bridge-visual.svg) — the LAID bridges: the terrain draws the deck slab and its ramps (where units stand, U-7);
    //    these kits draw only what makes it read as a bridge, on it and under it. x along the deck (the entity's heading), z up from the BANK (the entity stands at the bank's height),
    //    every part a fraction of the entity's ObstacleShape (Length between the deck ends, Width, Height above the banks) — so a short or a long laid deck fits.
    private const float LaL = 26f, LaW = 4f, LaH = 1.2f, LfL = 100f, LfW = 4.5f, LfH = 0.6f;
    private static KitPart La(float cx, float cy, float cz, float lx, float ly, float lz, ColourRole c) => Box(cx / LaL, cy / LaW, cz / LaH, lx / LaL, ly / LaW, lz / LaH, c);
    private static KitPart Lf(float cx, float cy, float cz, float lx, float ly, float lz, ColourRole c) => Box(cx / LfL, cy / LfW, cz / LfH, lx / LfL, ly / LfW, lz / LfH, c);

    private static KitPart[] LaidAssaultBridgeParts()
    {
        var p = new List<KitPart>(8);
        foreach (float s in new[] { 1f, -1f })
            p.Add(La(0f, s * 1.85f, 1.25f, 26f, 0.3f, 0.7f, ColourRole.Metal));    // a side girder: 0.3 m below the deck's top to 0.4 m above it
        p.Add(La(0f, 0f, 1.0f, 0.35f, 4.0f, 0.9f, ColourRole.Dark));                // the scissor hinge at mid-span, under the deck
        p.Add(La(12.875f, 0f, 1.25f, 0.25f, 4.0f, 0.7f, ColourRole.Dark));          // the end plates, flush with the deck's ends
        p.Add(La(-12.875f, 0f, 1.25f, 0.25f, 4.0f, 0.7f, ColourRole.Dark));
        p.Add(La(0f, 0f, 1.22f, 26f, 0.7f, 0.04f, ColourRole.Dark));                // the gap between the two treadways
        return p.ToArray();
    }

    /// <summary>The floating bridge's bays (pontoon sections) along its deck.</summary>
    public const int FloatingBridgeBays = 10;

    private static KitPart[] LaidFloatingBridgeParts()
    {
        var p = new List<KitPart>(32);
        float bay = LfL / FloatingBridgeBays;
        for (int k = 0; k < FloatingBridgeBays; k++)
            p.Add(Lf(-LfL / 2f + bay * (k + 0.5f), 0f, 0.2f, bay - 0.7f, 5.4f, 0.75f, ColourRole.Body));   // a pontoon bay: half in the water, wider than the deck
        for (int k = 1; k < FloatingBridgeBays; k++)
            p.Add(Lf(-LfL / 2f + bay * k, 0f, 0.62f, 0.25f, 4.5f, 0.08f, ColourRole.Dark));                 // the joint between two bays, on the deck
        foreach (float s in new[] { 1f, -1f })
            p.Add(Lf(0f, s * 2.2f, 0.7f, 100f, 0.15f, 0.22f, ColourRole.Metal));                           // a curb along the edge
        return p.ToArray();
    }

    /// <summary>⭐ CE-6503 — a laid assault bridge's details (the terrain draws its deck): girders, hinge, end plates, treadways.</summary>
    public static readonly ShapeKit LaidAssaultBridge = new(LaidAssaultBridgeParts(), default);
    /// <summary>⭐ CE-6503 — a laid floating bridge's details: the pontoon bays, the joints, the curbs.</summary>
    public static readonly ShapeKit LaidFloatingBridge = new(LaidFloatingBridgeParts(), default);

    /// <summary>⭐ CE-6502 — the assault bridge layer (x forward): tracks, hull, the folded span on the roof (<see cref="BridgeSpanRound"/>).</summary>
    public static readonly ShapeKit BridgeLayer = new(BridgeLayerParts(), default);
    /// <summary>⭐ CE-6502 — the floating-bridge truck (x forward): four axles that roll, a cab, the folded ribbon bay on the bed (<see cref="BridgeSpanRound"/>).</summary>
    public static readonly ShapeKit FloatingBridge = new(FloatingBridgeParts(), default);

    // ── ⭐ CE-4618 (docs/designs/air-attack/DESIGN_Radar_SAM.md §5 U-1) — the RADAR SAM truck: an 8×8 carrier, a cab, a four-canister launcher on a turntable, a radar mast ─────
    private const float SaL = 9.1f, SaW = 2.8f, SaH = 4.2f;   // a short-range radar SAM on an 8×8 truck (Tor / Pantsir-like, generic): the TKB's own box (type 114: 9.1 × 2.8 × 4.2 m) — so the kit's metres ARE metres
    /// <summary>The SAM truck's wheel radius (m) — what its wheels roll on (<see cref="MotionTracker"/>; the car kits' radius is a fraction of THEIR height).</summary>
    public const float SamWheelRadius = Hrot.Look.Vehicles.MotionRules.SamWheelRadius;   // ⭐ CE-11003 (RR-3)
    // the turntable's axis, the cradle's hinge (x, z) — ⭐ the TKB's own TurretDto (NedTkbCatalog.RadarSam: PivotX −1.5, PivotZ 2.6, TrunnionX 0.4 ⇒ hinge x −1.1), so the kit
    // WITHOUT a TKB and the kit placed FROM the TKB (KitFromTkb) are the same picture — and the radar mast
    private const float SamAxisX = -1.5f, SamTrunnionX = -1.1f, SamTrunnionZ = 2.6f, SamMastX = 2.5f;
    /// <summary>⭐ CE-4618 — the launcher's canisters: how many, and the FIRE ORDER (the part <see cref="KitPart.Round"/> index of each: the round fired FIRST takes the
    /// highest index, so a launcher with <c>n</c> rounds left shows the covers of parts <c>0 … n−1</c>). Order: top-left, top-right, bottom-left, bottom-right.</summary>
    public const int SamCanisters = 4;

    /// <summary>A SAM-truck box from METRES (x forward, y left, z up from the ground).</summary>
    private static KitPart Sa(float cx, float cy, float cz, float lx, float ly, float lz, ColourRole c, PartRole role = PartRole.Hull)
        => Box(cx / SaL, cy / SaW, cz / SaH, lx / SaL, ly / SaW, lz / SaH, c, role: role);

    private static KitPart SaTyre(float x, float y)   // a wheel: a cylinder across the truck, 1.2 m across, 0.5 m wide
        => Cyl(PartAxis.Y, x / SaL, y / SaW, SamWheelRadius / SaH, 0f, 0.5f / SaW, 2f * SamWheelRadius / SaH, ColourRole.Dark);

    private static KitPart SaSpoke(float x, float y)   // the bar across the wheel, so the roll shows
        => new(PartShape.Box, new Vector3(x / SaL, y / SaW, SamWheelRadius / SaH), new Vector3(1.25f / SaL, 0.56f / SaW, 0.12f / SaH), ColourRole.Metal, Role: PartRole.WheelSpoke);

    /// <summary>A search-antenna part: spins about the mast (<see cref="SamMastX"/>, centre line).</summary>
    private static KitPart SaAntenna(float cx, float cy, float cz, float lx, float ly, float lz, ColourRole c)
        => new(PartShape.Box, new Vector3(cx / SaL, cy / SaW, cz / SaH), new Vector3(lx / SaL, ly / SaW, lz / SaH), c, Role: PartRole.RadarAntenna,
               SwingPivot: new Vector3(SamMastX / SaL, 0f, 0f));

    private static KitPart[] AirDefenceVehicleParts()
    {
        var p = new List<KitPart>(56);
        foreach (float x in new[] { 3.3f, 1.95f, -1.8f, -3.15f })   // four axles
            foreach (float s in new[] { 1f, -1f })
            {
                p.Add(SaTyre(x, s * 1.1f));
                p.Add(SaSpoke(x, s * 1.1f));
            }
        p.Add(Sa(0f, 0f, 1.05f, 8.8f, 2.1f, 0.5f, ColourRole.Dark));                       // the chassis frame
        p.Add(Sa(-0.85f, 0f, 1.5f, 7.4f, 2.6f, 0.4f, ColourRole.Body));                    // the rear deck (the equipment bed), top at 1.7 m
        p.Add(Sa(-4.52f, 0f, 1.2f, 0.12f, 2.2f, 0.4f, ColourRole.Dark));                   // the rear bumper
        // the cab: forward, over the front axles
        p.Add(Sa(3.7f, 0f, 2.1f, 1.8f, 2.5f, 1.6f, ColourRole.Body));                      // the cab
        p.Add(Sa(4.62f, 0f, 2.5f, 0.04f, 2.1f, 0.7f, ColourRole.Glass));                   // the windscreen
        p.Add(Sa(3.8f, 1.26f, 2.5f, 1.2f, 0.04f, 0.6f, ColourRole.Glass));                 // side glass, left
        p.Add(Sa(3.8f, -1.26f, 2.5f, 1.2f, 0.04f, 0.6f, ColourRole.Glass));                // side glass, right
        p.Add(Sa(4.52f, 0f, 1.45f, 0.12f, 2.5f, 0.3f, ColourRole.Dark));                   // the front bumper
        p.Add(Sa(3.55f, 0f, 3.05f, 0.5f, 0.5f, 0.3f, ColourRole.Dark));                    // the optical sensor on the cab roof
        // the launcher: a turntable and its pedestal (TURRET parts, on the axis — KitFromTkb centres every turret part on the TKB's pivot), the cradle of four
        // canisters (GUN parts, boxes — a Gun cylinder along x is the TKB's BARREL and would be re-sized to its muzzle) hinged near the REAR, so it elevates.
        // Canisters 3.5 m long: 0.7 m behind the hinge, 2.8 m ahead of it — the mouth is where the round leaves (the TKB's muzzle offset is hinge + 2.8 m)
        p.Add(Sa(SamAxisX, 0f, 1.85f, 2.4f, 2.2f, 0.3f, ColourRole.Metal, PartRole.Turret));    // the turntable
        p.Add(Sa(SamAxisX, 0f, 2.1f, 1.0f, 1.2f, 0.25f, ColourRole.Body, PartRole.Turret));     // the pedestal
        // fire order: top-left (3), top-right (2), bottom-left (1), bottom-right (0) — the round fired first uncovers the highest index
        var order = new (float Y, float Z, int Round)[] { (0.33f, 0.3f, 3), (-0.33f, 0.3f, 2), (0.33f, -0.3f, 1), (-0.33f, -0.3f, 0) };
        foreach (var (cy, cz, round) in order)
        {
            p.Add(Sa(SamTrunnionX + 1.05f, cy, SamTrunnionZ + cz, 3.5f, 0.55f, 0.55f, ColourRole.Body, PartRole.Gun));       // a canister
            p.Add(Sa(SamTrunnionX + 2.8f + 0.025f, cy, SamTrunnionZ + cz, 0.05f, 0.5f, 0.5f, ColourRole.Body, PartRole.Gun) with { Round = round });   // its front COVER — gone once its round is fired
            p.Add(Sa(SamTrunnionX + 2.8f - 0.012f, cy, SamTrunnionZ + cz, 0.025f, 0.46f, 0.46f, ColourRole.Dark, PartRole.Gun));   // the dark open mouth behind it
        }
        p.Add(Sa(SamTrunnionX - 0.7f, 0f, SamTrunnionZ, 0.15f, 1.4f, 1.4f, ColourRole.Dark, PartRole.Gun));                  // the rear frame
        p.Add(Sa(SamTrunnionX + 0.3f, 0f, SamTrunnionZ, 0.2f, 1.34f, 1.34f, ColourRole.Dark, PartRole.Gun));                // two straps round the bundle
        p.Add(Sa(SamTrunnionX + 1.9f, 0f, SamTrunnionZ, 0.2f, 1.34f, 1.34f, ColourRole.Dark, PartRole.Gun));
        // the radar mast: on the hull between the cab and the launcher, so it does not turn with the launcher; the antenna spins on top
        p.Add(Cyl(PartAxis.Z, SamMastX / SaL, 0f, 2.55f / SaH, 0.35f / SaL, 0f, 1.7f / SaH, ColourRole.Metal));      // the mast, 1.7 → 3.4 m
        p.Add(Sa(SamMastX, 0f, 3.45f, 0.5f, 0.5f, 0.12f, ColourRole.Dark));                                          // the rotary joint
        p.Add(Sa(SamMastX, 0f, 3.75f, 0.6f, 0.6f, 0.5f, ColourRole.Dark));                                           // ⭐ CE-3833 (backend's NOTE) — the antenna's HUB: fixed (the antenna spins round it), a hull part ⇒ the sim's Sensor box a round can meet (top 4.0 m)
        p.Add(SaAntenna(SamMastX, 0f, 3.8f, 0.14f, 2.0f, 0.8f, ColourRole.Body));                                    // the flat search antenna, 2.0 × 0.8 m (top at 4.2 m)
        p.Add(SaAntenna(SamMastX - 0.12f, 0f, 3.8f, 0.1f, 1.8f, 0.65f, ColourRole.Dark));                            // its backing
        p.Add(SaAntenna(SamMastX + 0.1f, 0.8f, 3.85f, 0.16f, 0.3f, 0.2f, ColourRole.Metal));                         // the IFF feed at one end — tells the spin apart
        return p.ToArray();
    }

    /// <summary>⭐ CE-4618 — the radar SAM truck (x forward): see <see cref="AirDefenceVehicleParts"/>. The launcher turns and elevates through the turret pose; the
    /// antenna spins on <see cref="MotionPose.Antenna"/>; the wheels roll.</summary>
    public static readonly ShapeKit AirDefenceVehicle = new(AirDefenceVehicleParts(),
        new KitPivots(new Vector2(SamAxisX / SaL, 0f), new Vector2(SamTrunnionX / SaL, SamTrunnionZ / SaH)));

    // ── ⭐ CE-4621 (docs/designs/vehicle-tactics/DESIGN_Motorcycle.md §2a, U-2) — the MOTORCYCLE: two wheels, a tank, a long seat, a rack; the riders are men drawn at the seats ─────
    private const float MoL = 2.1f, MoW = 0.8f, MoH = 1.2f;   // backend's type 115: 2.1 m long, 0.8 m across the bars, 1.2 m to the bars (the riders sit above)
    /// <summary>The motorcycle's wheel radius (m) — what its wheels roll on (<see cref="MotionTracker"/>), a 0.62 m tyre.</summary>
    public const float MotoWheelRadius = Hrot.Look.Vehicles.MotionRules.MotoWheelRadius;   // ⭐ CE-11003 (RR-3)

    /// <summary>A motorcycle box from METRES (x forward, y left, z up from the ground).</summary>
    private static KitPart Mo(float cx, float cy, float cz, float lx, float ly, float lz, ColourRole c, float pitch = 0f)
        => Box(cx / MoL, cy / MoW, cz / MoH, lx / MoL, ly / MoW, lz / MoH, c, pitch: pitch);

    private static KitPart[] MotorcycleParts()
    {
        var p = new List<KitPart>(40);
        foreach (var (x, width) in new[] { (0.70f, 0.12f), (-0.70f, 0.17f) })   // the front tyre is narrower than the rear
        {
            p.Add(Cyl(PartAxis.Y, x / MoL, 0f, MotoWheelRadius / MoH, 0f, width / MoW, 2f * MotoWheelRadius / MoH, ColourRole.Dark));
            p.Add(new KitPart(PartShape.Box, new Vector3(x / MoL, 0f, MotoWheelRadius / MoH),
                              new Vector3(2f * MotoWheelRadius * 0.92f / MoL, (width + 0.02f) / MoW, 0.05f / MoH), ColourRole.Metal, Role: PartRole.WheelSpoke));
        }
        p.Add(Mo(0.17f, 0f, 0.45f, 0.34f, 0.30f, 0.30f, ColourRole.Metal));                  // the engine block
        p.Add(Mo(-0.05f, 0f, 0.70f, 0.95f, 0.12f, 0.07f, ColourRole.Dark));                   // the frame's top rail
        p.Add(Mo(0.52f, 0f, 0.74f, 0.07f, 0.12f, 0.50f, ColourRole.Dark, pitch: -25f));       // the neck down tube
        foreach (float s in new[] { 1f, -1f })
        {
            p.Add(Mo(-0.52f, s * 0.10f, 0.39f, 0.48f, 0.04f, 0.05f, ColourRole.Dark, pitch: -22f));   // the swing arm, from the pivot to the rear axle
            p.Add(Mo(0.65f, s * 0.07f, 0.66f, 0.04f, 0.03f, 0.80f, ColourRole.Metal, pitch: -8f));    // a fork leg, raked back
            p.Add(Mo(0.26f, s * 0.24f, 0.27f, 0.06f, 0.08f, 0.03f, ColourRole.Metal));                 // the rider's foot peg (his hips are backend's seat 0: x 0.1, z 0.75)
            p.Add(Mo(-0.29f, s * 0.24f, 0.37f, 0.06f, 0.08f, 0.03f, ColourRole.Metal));                // the pillion's foot peg (seat 1: x −0.45, z 0.85)
            p.Add(Mo(0.55f, s * 0.38f, 1.08f, 0.07f, 0.10f, 0.05f, ColourRole.Dark));                  // a grip
        }
        p.Add(Mo(0.70f, 0f, 0.65f, 0.55f, 0.12f, 0.04f, ColourRole.Body));                    // the front mudguard
        p.Add(Mo(0.66f, 0f, 0.93f, 0.10f, 0.20f, 0.20f, ColourRole.Metal));                   // the headlight's housing
        p.Add(Mo(0.725f, 0f, 0.93f, 0.02f, 0.16f, 0.16f, ColourRole.Glass));                  // its lens
        p.Add(Mo(0.55f, 0f, 1.08f, 0.05f, 0.74f, 0.04f, ColourRole.Dark));                    // the handlebar
        p.Add(Mo(0.28f, 0f, 0.90f, 0.50f, 0.30f, 0.20f, ColourRole.Body));                    // the fuel tank
        p.Add(Mo(-0.05f, 0f, 0.66f, 0.60f, 0.28f, 0.09f, ColourRole.Dark));                   // the seat: the rider's low front (top 0.705, his hips at 0.75)
        p.Add(Mo(-0.50f, 0f, 0.76f, 0.50f, 0.28f, 0.09f, ColourRole.Dark));                   // the pillion's raised pad (top 0.805, his hips at 0.85)
        p.Add(Mo(-0.82f, 0f, 0.80f, 0.30f, 0.22f, 0.14f, ColourRole.Body));                   // the tail
        p.Add(Mo(-0.92f, 0f, 0.90f, 0.22f, 0.30f, 0.03f, ColourRole.Metal));                  // the rear rack
        p.Add(Mo(-0.72f, 0f, 0.60f, 0.40f, 0.18f, 0.04f, ColourRole.Body));                   // the rear mudguard
        p.Add(Mo(-0.35f, -0.19f, 0.32f, 0.65f, 0.08f, 0.08f, ColourRole.Metal));              // the exhaust, on the right
        return p.ToArray();
    }

    /// <summary>⭐ CE-4621 — the motorcycle (x forward): see <see cref="MotorcycleParts"/>. No turret; the wheels roll; a turn banks the whole body (<see cref="MotionPose.Bank"/>).</summary>
    public static readonly ShapeKit Motorcycle = new(MotorcycleParts(), default);

    public static readonly ShapeKit Unknown = new(new[] { Box(0f, 0f, 0.5f, 1f, 1f, 1f, ColourRole.Body) }, default);
    public static readonly ShapeKit None = new(System.Array.Empty<KitPart>(), default);

    /// <summary>The kit of a family (a person's is posed — <see cref="BlockFigure.Parts"/>); empty for a unit.</summary>
    public static ShapeKit For(VisualFamily family) => family switch
    {
        VisualFamily.Tank => Tank,
        VisualFamily.Afv => Afv,
        VisualFamily.WheeledCar => WheeledCar,
        VisualFamily.WheeledUtility => WheeledUtility,
        VisualFamily.Helicopter => Helicopter,
        VisualFamily.Jet => Jet,
        VisualFamily.CargoPlane => CargoPlane,
        VisualFamily.Drone => Drone,
        VisualFamily.SpArtillery => SpArtillery,
        VisualFamily.AttackJet => AttackJet,
        VisualFamily.TwinEngineJet => TwinEngineJet,   // ⭐ CE-4647
        VisualFamily.AttackHelicopter => AttackHelicopter,   // ⭐ CE-1103
        VisualFamily.Bulldozer => Bulldozer,                 // ⭐ CE-6007
        VisualFamily.AirDefenceVehicle => AirDefenceVehicle, // ⭐ CE-4618
        VisualFamily.MineClearer => MineClearer,             // ⭐ CE-4624
        VisualFamily.BridgeLayer => BridgeLayer,             // ⭐ CE-6502
        VisualFamily.FloatingBridge => FloatingBridge,       // ⭐ CE-6502
        VisualFamily.LaidAssaultBridge => LaidAssaultBridge,     // ⭐ CE-6503
        VisualFamily.LaidFloatingBridge => LaidFloatingBridge,   // ⭐ CE-6503
        VisualFamily.Motorcycle => Motorcycle,               // ⭐ CE-4621
        VisualFamily.PlacedLadder => LadderKits.PlacedLadder,   // ⭐ CE-3723
        VisualFamily.Ugv => UgvKits.Ugv,                     // ⭐ CE-3781
        VisualFamily.DroneTeamPost => UgvKits.DroneTeamPost, // ⭐ CE-3781
        VisualFamily.StationPost => UgvKits.StationPost,     // ⭐ CE-13294
        VisualFamily.PatrolCraft => BoatKits.PatrolCraft,    // ⭐ CE-3781 — the Swift boat
        VisualFamily.CombatBoat => BoatKits.CombatBoat,      // ⭐ CE-6564 — the CB90: its turret turns
        VisualFamily.LandingCraft => BoatKits.LandingCraft,  // ⭐ CE-3781 — ALSO backend's part kit (CE-3751)
        VisualFamily.Motorboat => BoatKits.Motorboat,        // ⭐ CE-3781
        VisualFamily.AssaultRhib => BoatKits.AssaultRhib,    // ⭐ CE-6579 — the raid's RHIB
        VisualFamily.SmallShip => BoatKits.SmallShip,        // ⭐ CE-6579
        VisualFamily.Dragon => DragonKits.Flying,            // ⭐ CE-4634 — the layer picks the folded kit when it stands (DragonKits.For)
        VisualFamily.Cattle or VisualFamily.Sheep or VisualFamily.Horse or VisualFamily.Dog or VisualFamily.Cat or VisualFamily.Bird
            or VisualFamily.Poultry or VisualFamily.Pig or VisualFamily.Goat or VisualFamily.Rabbit => AnimalKits.For(family),   // ⭐ CE-4623
        VisualFamily.Unit => None,
        _ => Unknown,
    };

    /// <summary>A family's size (length, width or span, height in metres) when the TKB gives none.</summary>
    public static Vector3 DefaultSize(VisualFamily family) => family switch
    {
        VisualFamily.Person => Hrot.Look.People.PersonLook.DefaultSize,   // ⭐ CE-4671 LK-S2 — one owner
        VisualFamily.Tank => new Vector3(7.9f, 3.7f, 2.4f),
        VisualFamily.Afv => new Vector3(6.5f, 3.3f, 2.6f),
        VisualFamily.WheeledCar => new Vector3(4.5f, 1.8f, 1.5f),
        VisualFamily.WheeledUtility => new Vector3(4.6f, 2.2f, 1.8f),
        VisualFamily.Helicopter => new Vector3(19.8f, 16.4f, 5.1f),
        VisualFamily.Jet => new Vector3(15f, 10f, 4.9f),
        VisualFamily.CargoPlane => new Vector3(29.8f, 40.4f, 11.6f),
        VisualFamily.Drone => new Vector3(0.6f, 0.6f, 0.3f),
        VisualFamily.SpArtillery => new Vector3(9.7f, 3.6f, 3.3f),
        VisualFamily.AttackJet => new Vector3(16.3f, 17.5f, 4.5f),
        VisualFamily.TwinEngineJet => new Vector3(17.3f, 11.4f, 4.7f),   // ⭐ CE-4647 — a MiG-29's length, span, height (the TKB's own wins)
        VisualFamily.AttackHelicopter => new Vector3(AhL, AhW, AhH),   // ⭐ CE-1103 — the AH-64's box (the TKB's own wins)
        VisualFamily.Bulldozer => new Vector3(8.0f, 4.3f, 4.0f),       // ⭐ CE-6007 — a D9: 8 m with the blade, the blade 4.3 m wide, 4 m to the ROPS
        VisualFamily.MineClearer => new Vector3(McL, McW, McH),         // ⭐ CE-4624 — 9.2 × 3.5 × 3.3 m: the tracks + the flail's reach, the flail's width, the launcher rail's top (the TKB's own wins)
        VisualFamily.BridgeLayer => new Vector3(BlL, BlW, BlH),         // ⭐ CE-6502 — 13.4 × 4.0 × 4.0 m: the folded span's length and width, to its top (the TKB's own wins)
        VisualFamily.FloatingBridge => new Vector3(FbL, FbW, FbH),
        VisualFamily.LaidAssaultBridge => new Vector3(LaL, LaW, LaH),     // ⭐ CE-6503 — the TKB 8825 deck; the entity's ObstacleShape wins
        VisualFamily.LaidFloatingBridge => new Vector3(LfL, LfW, LfH),    // ⭐ CE-6503 — the TKB 8826 deck      // ⭐ CE-6502 — 11.0 × 2.6 × 3.5 m (the TKB's own wins)
        VisualFamily.AirDefenceVehicle => new Vector3(SaL, SaW, SaH),   // ⭐ CE-4618 — 9.1 × 2.8 × 4.2 m (the TKB's box, to the antenna's top; the TKB's own wins)
        VisualFamily.PlacedLadder => new Vector3(LadderKits.Length, LadderKits.Width, 7f),   // ⭐ CE-3723 — the TKB 8827 box (its height is its reach; the drawn one is the found top's: LadderKits.FitOf)
        VisualFamily.Ugv => new Vector3(1.5f, 1.0f, 0.8f),              // ⭐ CE-3781 — the TKB 129 / 130 box (the TKB's own wins)
        VisualFamily.DroneTeamPost => new Vector3(6f, 4f, 2.2f),        // ⭐ CE-3781 — the TKB 8828 box
        VisualFamily.StationPost => new Vector3(0.6f, 0.6f, 1.2f),      // ⭐ CE-13294 — the TKB 660–663 box
        VisualFamily.PatrolCraft or VisualFamily.CombatBoat or VisualFamily.LandingCraft or VisualFamily.Motorboat or VisualFamily.AssaultRhib or VisualFamily.SmallShip => BoatKits.SizeOf(family),   // ⭐ CE-3781 — keel to the top (the TKB's own wins)
        VisualFamily.Dragon => DragonKits.Size,   // ⭐ CE-4634 — the TKB 411 box: 20 m long, 26 m span, 6 m tall (the TKB's own wins)
        VisualFamily.Motorcycle => new Vector3(MoL, MoW, MoH),   // ⭐ CE-4621 — 2.1 × 0.8 × 1.15 m (to the bars; the TKB's own wins)
        VisualFamily.Cattle or VisualFamily.Sheep or VisualFamily.Horse or VisualFamily.Dog or VisualFamily.Cat or VisualFamily.Bird
            or VisualFamily.Poultry or VisualFamily.Pig or VisualFamily.Goat or VisualFamily.Rabbit => AnimalKits.SizeOf(family),   // ⭐ CE-4623 — the kit's own metres (the TKB's own wins)
        _ => new Vector3(2f, 2f, 2f),
    };
}

/// <summary>
/// ⭐ CE-1033 S1 — the person kit: a block figure (U14) posed by the shared stance rule (<see cref="LogicalStance"/>, M7), with a
/// rifle for a soldier. Parts are fractions of a 1.8 m standing figure's size (<see cref="ShapeKits.DefaultSize"/>), so a taller or
/// shorter TKB person scales. ⭐ S4: a civilian's limbs swing with the walking speed (<see cref="MotionPose"/>).
/// ⭐⭐ WL-6 (docs/DESIGN_Weapon_Layers.md W-13e) — each arm is an upper arm and a forearm, built point to point (shoulder → elbow →
/// hand), and a SOLDIER's arms hold the rifle in the weapon brain's posture (<see cref="WeaponPostureKind"/>): at ease (carried low,
/// muzzle down), ready (at the chest, muzzle forward and down), aimed (shouldered, level); his arms do not swing. Every pose has the
/// same parts in the same order — left thigh, left shin, right thigh, right shin (WL-6c), torso, head, left upper arm, left forearm,
/// right upper arm, right forearm (+ rifle) — so a
/// stance change and a fall can blend.
/// </summary>
public static partial class BlockFigure
{
    private static readonly Vector3 S = new(0.35f, 0.55f, 1.8f);

    /// <summary>⭐ CE-1073 — the head's place in every figure's parts (the shared order above: four leg parts, the torso, the head).
    /// The first-person camera reads the eyes from it; a rail holds the order for every stance, posture and fall.</summary>
    public const int HeadIndex = PersonParts.HeadIndex;   // ⭐ CE-4671 LK-S2 — the part order lives with the outfit rules (Hrot.Look)

    // Metres for a 1.8 m figure, converted to fractions of (0.35, 0.55, 1.8) below.
    private static KitPart P(float cx, float cy, float cz, float ex, float ey, float ez, ColourRole c, PartRole role = PartRole.Hull,
                             bool upper = false)
        => new KitPart(PartShape.Box, new Vector3(cx, cy, cz) / S, new Vector3(ex, ey, ez) / S, c, Role: role, Upper: upper);

    /// <summary>⭐ CE-1097 (docs/DESIGN_Map_3D_Mode.md §6o) — a figure's HEAD: a skin-coloured box whose <paramref name="face"/> side carries
    /// the face (<see cref="FaceParts"/>), drawn on it by the renderer.</summary>
    private static KitPart Head(float cx, float cy, float cz, float ex, float ey, float ez, FaceOn face, bool upper = false)
        => P(cx, cy, cz, ex, ey, ez, ColourRole.Skin, upper: upper) with { Face = face };

    // ── ⭐ CE-1097 (§6o F-2, F-3) — the face, in the head box's unit frame (x out of the face, y his left, z the top of his head) ──────

    /// <summary>A soldier's helmet: over the top of his head, a little wider than it and its brim over his brow.</summary>
    private static readonly FacePart[] SoldierFace =
        [new(new(-0.02f, 0f, 0.37f), new(1.16f, 1.16f, 0.42f), FaceShade.Helmet)];

    /// <summary>A civilian's hair, close over the top and back of his head.</summary>
    private static readonly FacePart[] CivilianFace =
        [new(new(-0.06f, 0f, 0.41f), new(1.06f, 1.06f, 0.24f), FaceShade.Hair)];

    /// <summary>⭐ CE-1172 (People Display §5 U11) — a police officer's PEAKED CAP: the crown over the top of his head, a white band round
    /// it, a black peak over his brow.</summary>
    private static readonly FacePart[] PoliceCap =
        [new(new(-0.02f, 0f, 0.45f), new(1.10f, 1.10f, 0.20f), FaceShade.Cap),
         new(new(-0.02f, 0f, 0.33f), new(1.12f, 1.12f, 0.07f), FaceShade.CapBand),
         new(new(0.56f, 0f, 0.31f), new(0.26f, 0.92f, 0.04f), FaceShade.Peak)];

    /// <summary>⭐ CE-1172 (U11) — the shield man's RIOT HELMET: a full shell, and a clear visor down over his face.</summary>
    private static readonly FacePart[] RiotHelmet =
        [new(new(-0.02f, 0f, 0.30f), new(1.22f, 1.22f, 0.60f), FaceShade.Helmet),
         new(new(0.62f, 0f, -0.04f), new(0.05f, 1.04f, 0.64f), FaceShade.Visor)];

    /// <summary>⭐ CE-1172 — a police officer's head boxes: the riot helmet for the shield man, else the cap.</summary>
    public static IReadOnlyList<FacePart> PoliceHead(bool riot) => riot ? RiotHelmet : PoliceCap;

    /// <summary>⭐ CE-1097 — the boxes drawn on a figure's head: a soldier's helmet or a civilian's hair (⭐ CE-1101 — the features are the
    /// shader's).</summary>
    public static IReadOnlyList<FacePart> FaceParts(bool soldier) => soldier ? SoldierFace : CivilianFace;

    /// <summary>⭐ CE-1097 (§6o F-4) — turns the face's frame (x out of the face, z the top of the head) onto the side of the head box
    /// the face is on: <see cref="FaceOn.Up"/> x → +z, z → +x; <see cref="FaceOn.Down"/> x → −z, z → +x (both proper rotations).</summary>
    public static Matrix4x4 FaceFrame(FaceOn on) => on switch
    {
        FaceOn.Up => new Matrix4x4(0f, 0f, 1f, 0f, 0f, -1f, 0f, 0f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f),
        FaceOn.Down => new Matrix4x4(0f, 0f, -1f, 0f, 0f, 1f, 0f, 0f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f),
        _ => Matrix4x4.Identity,
    };

    // ── ⭐ CE-1098 (§6p) — blood: repeatably random spots on the body, more as health drops ──────────────────────────────────────

    /// <summary>⭐ CE-1098 — the most blood spots a figure shows (at no health left: a dead man shows them all).</summary>
    public const int MaxStains = 8;

    /// <summary>⭐ CE-1098 (§6p B-2) — how many spots a man with <paramref name="health"/> of <paramref name="max"/> shows: none unhurt, one
    /// after any hit, <see cref="MaxStains"/> at none left.</summary>
    public static int StainCount(float health, float max)
    {
        if (!(max > 0f) || health >= max) return 0;
        float lost = 1f - Math.Clamp(health, 0f, max) / max;
        return Math.Clamp((int)MathF.Ceiling(lost * MaxStains), 1, MaxStains);
    }

    /// <summary>The parts a spot may be on (the shared order: thighs 0 / 2, shins 1 / 3, torso 4, upper arms 6 / 8, forearms 7 / 9) — the
    /// torso three times as often; never the head (the face is there).</summary>
    private static readonly int[] StainParts = [TorsoIndex, TorsoIndex, TorsoIndex, 0, 2, 1, 3, 6, 8, 7, 9];

    /// <summary>
    /// ⭐ CE-1098 (§6p B-1, B-3) — spot <paramref name="k"/> of the man seeded <paramref name="seed"/> (his network id — the same on every node):
    /// which part it is on, and a flat box in that part's unit frame lying on one of its sides — for the torso its front, back, sides or
    /// shoulders; for a limb a side along its length. The same seed and k always give the same spot, so a man's spots stay put and the
    /// earlier ones stay as more appear.
    /// </summary>
    public static Stain StainOf(long seed, int k)
    {
        ulong s = Mix((ulong)seed * 0x9E3779B1UL + (ulong)k * 0x85EBCA77UL + 0x2545F491UL);
        float U() { s = Mix(s); return (s >> 40) / (float)(1 << 24); }   // [0, 1)
        int part = StainParts[(int)(U() * StainParts.Length)];
        bool torso = part == TorsoIndex;
        int side = (int)(U() * (torso ? 6 : 4));
        float w = 0.36f + U() * 0.28f, h = w * (0.7f + U() * 0.6f);
        var (c, e) = SpotOnSide(torso, side, U(), U(), w, h);
        return new Stain(part, c, e, Fresh: U() < 0.5f);
    }

    /// <summary>⭐ CE-1098 / CE-1099 — a flat box lying on one SIDE of a figure part, in the part's unit frame: for the torso
    /// (<paramref name="torso"/>) side 0–1 its chest, 2 its back, 3 / 4 its sides, 5 its shoulders; for a limb (which runs along its own x)
    /// sides 0–3 the four faces along it. <paramref name="w"/> × <paramref name="h"/> is its size (fractions of the side), and
    /// <paramref name="u"/>, <paramref name="v"/> (0..1) place it so the WHOLE box stays on the side. Shared by the blood and the camouflage.</summary>
    internal static (Vector3 Centre, Vector3 Extent) SpotOnSide(bool torso, int side, float u, float v, float w, float h)
    {
        float a = (u - 0.5f) * 2f * (0.5f - w / 2f) * 0.9f, b = (v - 0.5f) * 2f * (0.5f - h / 2f) * 0.9f;
        const float Proud = 0.51f, Thin = 0.03f;
        return torso
            ? side switch
            {
                0 or 1 => (new Vector3(Proud, a, b), new Vector3(Thin, w, h)),   // chest (twice as often: the side a man is seen from)
                2 => (new Vector3(-Proud, a, b), new Vector3(Thin, w, h)),    // back
                3 => (new Vector3(a, Proud, b), new Vector3(w, Thin, h)),     // left side
                4 => (new Vector3(a, -Proud, b), new Vector3(w, Thin, h)),    // right side
                _ => (new Vector3(a, b, Proud), new Vector3(w, h, Thin)),     // shoulders (seen from above; the chest of a man on his back)
            }
            : side switch   // a limb runs along its own x: a spot on one of the four sides along it
            {
                0 => (new Vector3(a, Proud, b), new Vector3(w, Thin, h)),
                1 => (new Vector3(a, -Proud, b), new Vector3(w, Thin, h)),
                2 => (new Vector3(a, b, Proud), new Vector3(w, h, Thin)),
                _ => (new Vector3(a, b, -Proud), new Vector3(w, h, Thin)),
            };
    }

    /// <summary>⭐ CE-1122 (docs/DESIGN_Map_3D_Mode.md §6y HM-2) — a mark's size across (m): a bullet's blood, a fragment's, a burn's char.</summary>
    public const float BulletMarkM = 0.09f, FragmentMarkM = 0.06f, BurnMarkM = 0.16f;

    /// <summary>
    /// ⭐ CE-1122 (§6y HM-1, HM-2; hit location HL-8) — a replicated hit mark as a stain on its part: <paramref name="local"/> is the point in
    /// the hit box's unit frame (−0.5 … 0.5, on the face it entered — the axis nearest ±0.5); the stain lies flat on that face, just proud of
    /// it, and is <see cref="BulletMarkM"/> / <see cref="FragmentMarkM"/> / <see cref="BurnMarkM"/> across in METRES on a part
    /// <paramref name="partMetres"/> big (so a spot on a forearm is round, not stretched along it).
    /// </summary>
    public static Stain MarkStain(int part, Vector3 local, Fdp.Toolkit.Physics.BodyParts.HitMarkKind kind, bool fresh, Vector3 partMetres)
    {
        int axis = MathF.Abs(local.X) >= MathF.Abs(local.Y) && MathF.Abs(local.X) >= MathF.Abs(local.Z) ? 0 : MathF.Abs(local.Y) >= MathF.Abs(local.Z) ? 1 : 2;
        float across = kind switch
        {
            Fdp.Toolkit.Physics.BodyParts.HitMarkKind.Burn => BurnMarkM,
            Fdp.Toolkit.Physics.BodyParts.HitMarkKind.Fragment => FragmentMarkM,
            _ => BulletMarkM,
        };
        float U(float metres) => metres > 1e-4f ? Math.Clamp(across / metres, 0.05f, 0.9f) : 0.5f;
        var extent = new Vector3(U(partMetres.X), U(partMetres.Y), U(partMetres.Z));
        var centre = local;
        const float Proud = 0.51f, Thin = 0.03f;
        switch (axis)
        {
            case 0: centre.X = MathF.CopySign(Proud, local.X); extent.X = Thin; break;
            case 1: centre.Y = MathF.CopySign(Proud, local.Y); extent.Y = Thin; break;
            default: centre.Z = MathF.CopySign(Proud, local.Z); extent.Z = Thin; break;
        }
        return new Stain(part, centre, extent, fresh, kind == Fdp.Toolkit.Physics.BodyParts.HitMarkKind.Burn);
    }

    /// <summary>⭐ <c>CE-6572</c> (§6y, vehicles) — a hole's size across (m) on a vehicle: a bullet's, a fragment's, a through-penetration's (a burn chars <see cref="BurnMarkM"/>).</summary>
    public const float BulletHoleM = 0.05f, FragmentHoleM = 0.04f, PenetrationHoleM = 0.09f;

    /// <summary>
    /// ⭐ <c>CE-6572</c> — a hit mark on a VEHICLE part as a small dark hole: <paramref name="local"/> the point in the part's unit box, on the face of axis
    /// <paramref name="axis"/>; the slab is a few millimetres thick and sized in METRES on a part <paramref name="partMetres"/> big (⛔ not <see cref="MarkStain"/>'s
    /// limb clamp — 5 % of a hull is 20 cm).
    /// </summary>
    public static Stain HoleStain(int part, Vector3 local, int axis, Fdp.Toolkit.Physics.BodyParts.HitMarkKind kind, Vector3 partMetres)
    {
        float across = kind switch
        {
            Fdp.Toolkit.Physics.BodyParts.HitMarkKind.Burn => BurnMarkM,
            Fdp.Toolkit.Physics.BodyParts.HitMarkKind.Fragment => FragmentHoleM,
            Fdp.Toolkit.Physics.BodyParts.HitMarkKind.Penetration => PenetrationHoleM,
            _ => BulletHoleM,
        };
        float U(float metres, float m) => metres > 1e-4f ? Math.Min(m / metres, 0.9f) : 0.5f;
        var extent = new Vector3(U(partMetres.X, across), U(partMetres.Y, across), U(partMetres.Z, across));
        var centre = local;
        float n = axis == 0 ? partMetres.X : axis == 1 ? partMetres.Y : partMetres.Z;
        float side = axis == 0 ? local.X : axis == 1 ? local.Y : local.Z;
        float proud = 0.5f + (n > 1e-4f ? 0.002f / n : 0f), thin = U(n, 0.008f);
        switch (axis)
        {
            case 0: centre.X = MathF.CopySign(proud, side); extent.X = thin; break;
            case 1: centre.Y = MathF.CopySign(proud, side); extent.Y = thin; break;
            default: centre.Z = MathF.CopySign(proud, side); extent.Z = thin; break;
        }
        bool burn = kind == Fdp.Toolkit.Physics.BodyParts.HitMarkKind.Burn;
        return new Stain(part, centre, extent, Fresh: false, Char: burn, Hole: !burn);
    }

    /// <summary>⭐ CE-1098 — where spot <paramref name="st"/> is drawn: a unit box sized and placed in its part's frame, carried by that part's
    /// own transform <paramref name="part"/> (so it moves with the limb).</summary>
    public static Matrix4x4 StainDetail(in Stain st, Matrix4x4 part)
        => Matrix4x4.CreateScale(st.Extent) * Matrix4x4.CreateTranslation(st.Centre) * part;

    private static ulong Mix(ulong z)   // SplitMix64's finaliser
    {
        z += 0x9E3779B97F4A7C15UL;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }

    /// <summary>⭐ CE-1097 — where face detail <paramref name="d"/> is drawn: a unit box sized and placed in the head box's frame, turned onto
    /// the face's side, then carried by the head part's own transform <paramref name="head"/> (its lean, twist, blend and fall).</summary>
    public static Matrix4x4 FaceDetail(in FacePart d, FaceOn on, Matrix4x4 head)
        => Matrix4x4.CreateScale(d.Extent) * Matrix4x4.CreateTranslation(d.Centre) * FaceFrame(on) * head;

    /// <summary>A box from <paramref name="a"/> to <paramref name="b"/> (metres), <paramref name="w"/> wide and <paramref name="h"/>
    /// tall across — an arm segment or the rifle.</summary>
    private static KitPart Limb(Vector3 a, Vector3 b, float w, float h, ColourRole c, PartRole role = PartRole.Hull, Vector3? pivot = null)
    {
        var d = b - a;
        float length = d.Length();
        float yaw = MathF.Atan2(d.Y, d.X) * 180f / MathF.PI;
        float pitch = MathF.Atan2(-d.Z, MathF.Sqrt(d.X * d.X + d.Y * d.Y)) * 180f / MathF.PI;   // + = nose down (KitPart's convention)
        if (MathF.Abs(d.X) < 1e-5f && MathF.Abs(d.Y) < 1e-5f) yaw = 0f;
        return new KitPart(PartShape.Box, (a + b) / 2f / S, new Vector3(length, w, h) / S, c, PartAxis.Z, pitch, yaw, role, Upper: true,
                           SwingPivot: pivot is { } p ? p / S : null);
    }

    private const float ArmWidth = 0.11f, RifleLength = 0.80f;

    /// <summary>A two-segment arm, shoulder → elbow → hand; a swinging arm (a civilian's) swings both from the shoulder.</summary>
    private static KitPart[] Arm(Vector3 shoulder, Vector3 elbow, Vector3 hand, PartRole role)
        => [Limb(shoulder, elbow, ArmWidth, ArmWidth, ColourRole.Body, role, role == PartRole.Hull ? null : shoulder) with { Held = true },
            Limb(elbow, hand, ArmWidth * 0.9f, ArmWidth * 0.9f, ColourRole.Body, role, role == PartRole.Hull ? null : shoulder) with { Held = true }];

    // ── ⭐ WL-6c — legs: thigh + shin, the knee solved from hip and ankle ─────────────────────────────────────────────────────────

    private const float Thigh = 0.44f, Shin = 0.44f;

    /// <summary>Two-bone IK: the knee between <paramref name="hip"/> and <paramref name="ankle"/> for a thigh and shin of the given
    /// lengths, bending toward <paramref name="bend"/> (a straight leg when the ankle is out of reach).</summary>
    public static Vector3 Knee(Vector3 hip, Vector3 ankle, float thigh, float shin, Vector3 bend)
    {
        var d = ankle - hip;
        float len = d.Length();
        var dir = d / len;
        if (len >= thigh + shin - 1e-4f) return hip + dir * thigh;
        float a = (thigh * thigh - shin * shin + len * len) / (2f * len);
        float h = MathF.Sqrt(MathF.Max(0f, thigh * thigh - a * a));
        var perp = bend - dir * Vector3.Dot(bend, dir);
        if (perp.LengthSquared() < 1e-6f) perp = Vector3.UnitZ - dir * Vector3.Dot(Vector3.UnitZ, dir);
        return hip + dir * a + Vector3.Normalize(perp) * h;
    }

    /// <summary>A leg from <paramref name="hip"/> to <paramref name="ankle"/>, the knee bending toward <paramref name="bend"/> (forward
    /// for a standing man). A swinging leg swings from the hip, its shin bending at the knee as it goes.</summary>
    private static KitPart[] Leg(Vector3 hip, Vector3 ankle, bool left, bool swings, Vector3? bend = null)
    {
        var knee = Knee(hip, ankle, Thigh, Shin, bend ?? Vector3.UnitX);
        var role = swings ? (left ? PartRole.LegLeft : PartRole.LegRight) : PartRole.Hull;
        Vector3? pivot = swings ? hip : null;
        return [Limb(hip, knee, 0.13f, 0.15f, ColourRole.Dark, role, pivot) with { Upper = false },
                Limb(knee, ankle, 0.12f, 0.14f, ColourRole.Dark, role, pivot) with { Upper = false, KneePivot = knee / S }];
    }

    private static KitPart[] Legs(Vector3 hipL, Vector3 ankleL, Vector3 hipR, Vector3 ankleR, bool swings, Vector3? bend = null)
        => [.. Leg(hipL, ankleL, true, swings, bend), .. Leg(hipR, ankleR, false, swings, bend)];

    // ── the bodies (legs, torso, head) per stance ──────────────────────────────────────────────────────────────────────────────────

    private static readonly KitPart[] StandingBody =
    [
        .. Legs(new(0f, 0.11f, 0.90f), new(0f, 0.11f, 0.02f), new(0f, -0.11f, 0.90f), new(0f, -0.11f, 0.02f), swings: true),
        P(0f, 0f, 1.18f, 0.24f, 0.40f, 0.56f, ColourRole.Body, upper: true),                       // torso
        Head(0f, 0f, 1.60f, 0.21f, 0.20f, 0.24f, FaceOn.Front, upper: true),                      // head
    ];

    /// <summary>⭐ WL-6c — how much lower the athletic fighting stance carries the hips (m): knees bent, weight forward.</summary>
    public const float AthleticDrop = Hrot.Look.People.UpperBody.AthleticDrop;   // ⭐ CE-11002 (RR-2) — the shared value
    private static readonly Vector3 Drop = new(0f, 0f, -AthleticDrop);

    /// <summary>⭐ WL-6c — the ATHLETIC FIGHTING STANCE of an aimed soldier standing still: hips lower, knees bent, the support (left)
    /// foot forward and the firing-side foot back; the upper body is the standing one lowered (it leans forward by
    /// <see cref="MotionPose.Lean"/>, <c>EntityBodyLayer3D</c>).</summary>
    private static readonly KitPart[] AthleticBody =
    [
        .. Legs(new(-0.02f, 0.12f, 0.80f), new(0.24f, 0.15f, 0.02f), new(-0.02f, -0.12f, 0.80f), new(-0.20f, -0.16f, 0.02f), swings: true),
        P(0f, 0f, 1.18f - AthleticDrop, 0.24f, 0.40f, 0.56f, ColourRole.Body, upper: true),
        Head(0.02f, 0f, 1.60f - AthleticDrop, 0.21f, 0.20f, 0.24f, FaceOn.Front, upper: true),
    ];

    /// <summary>⭐ WL-6c — the COMBAT GLIDE's legs (an aimed soldier on the move): hips as low as the athletic stance, both feet under
    /// them, knees bent — the gait then swings them in short steps (<c>EntityBodyLayer3D</c> shortens the swing).</summary>
    private static readonly KitPart[] GlideLegs =
        Legs(new(0f, 0.12f, 0.80f), new(0.03f, 0.14f, 0.02f), new(0f, -0.12f, 0.80f), new(0.03f, -0.14f, 0.02f), swings: true);

    /// <summary>
    /// ⭐ CE-1064 (docs/DESIGN_Map_3D_Mode.md §6j) — crouched and still: the KNEEL. The right (firing-side) knee and shin lie on the
    /// ground, the left foot is planted forward with its shin upright, and the hips sit back over the right heel. The upper body is
    /// unchanged, so the head stays at the stance's 1.1 m eye. ⛔ This replaces a squat with both feet under the hips: its thighs were
    /// level, its knees stuck out in front and its upright torso sat behind its feet, so it read as a man sitting on an invisible chair.
    /// Each leg keeps one y from hip to ankle, so no segment gets a sideways yaw that a stance blend would sweep through.
    /// </summary>
    private static readonly KitPart[] CrouchedBody =
    [
        .. Leg(new(-0.05f, 0.12f, 0.50f), new(0.40f, 0.12f, 0.02f), true, swings: false, bend: Vector3.UnitZ),   // support knee up
        .. KneelingLeg(new(-0.05f, -0.12f, 0.50f), new(-0.40f, -0.12f, 0.07f)),                                  // firing-side knee down
        P(-0.02f, 0f, 0.76f, 0.26f, 0.40f, 0.52f, ColourRole.Body, upper: true),
        Head(0.04f, 0f, 1.14f, 0.21f, 0.20f, 0.24f, FaceOn.Front, upper: true),
    ];

    /// <summary>A leg kneeling: the knee forward and down on the ground, the shin lying back from it to the foot. The shin is built
    /// from the foot TO the knee, so it points forward (yaw 0) like every other leg segment and a blend turns it in the leg's own plane.</summary>
    private static KitPart[] KneelingLeg(Vector3 hip, Vector3 ankle)
    {
        var knee = Knee(hip, ankle, Thigh, Shin, Vector3.UnitX);
        return [Limb(hip, knee, 0.13f, 0.15f, ColourRole.Dark) with { Upper = false },
                Limb(ankle, knee, 0.12f, 0.14f, ColourRole.Dark) with { Upper = false }];
    }

    /// <summary>⭐ CE-1064 — how much lower a crouched RUN carries the hips than standing (m), how far its LOWER BACK leans forward from them (radians, 10°; <c>EntityBodyLayer3D.RunPose</c>) and how far its CHEST bends further
    /// about the waist (radians, 40°; round 3 first built 0.52 / 30°, too little to read — the chest is now about 50° forward in total). ⭐ The running soldier's posture, round 3 (§6j): HUNCHED — the back rises from the pelvis nearly upright, then the upper back and shoulders curve forward, a rounded C; the head stays up and the
    /// rifle at its posture's angle (the counter-pitch). Hips 0.80 m, the knee bent about 55°. ⛔ SUPERSEDED: round 1–2's one torso leaning 0.55 rad (with an aimed floor of 0.44) and drop 0.30 / lean 0.45 before it.</summary>
    public const float CrouchRunDrop = 0.10f, CrouchRunLean = 0.17f, CrouchRunChestBend = 0.70f;

    /// <summary>⭐ CE-1064 — how much shorter a crouched run's steps are than an upright one's (a long stride from bent knees swung the
    /// back shin out flat behind him — a lunge, not a run). ⭐ 0.35 → 0.20: the knees now bend about 55°, not 95°, so a longer stride no longer throws the back shin flat.</summary>
    public const float CrouchRunStepCut = 0.20f;

    private static readonly Vector3 RunDrop = new(0.02f, 0f, -CrouchRunDrop);

    /// <summary>⭐ CE-1064 — the CROUCHED RUN (R-265: a threatened or cautious soldier moves in a crouch): hips 0.8 m, both feet under
    /// them, knees bent forward; the legs SWING (thigh and shin from the hip, the shin bending at the knee) and the upper body is the
    /// standing one lowered by <see cref="CrouchRunDrop"/>, leaning forward by <see cref="CrouchRunLean"/>.</summary>
    private static readonly KitPart[] CrouchRunBody =
    [
        .. Legs(new(0f, 0.12f, 0.90f - CrouchRunDrop), new(0.06f, 0.12f, 0.02f), new(0f, -0.12f, 0.90f - CrouchRunDrop), new(0.06f, -0.12f, 0.02f), swings: true),
        P(0.02f, 0f, 1.306f - CrouchRunDrop, 0.24f, 0.40f, 0.308f, ColourRole.Body, upper: true) with { Chest = true },   // the CHEST (waist → shoulders) takes the old torso's slot: outfit details and stains keep their index
        Head(0.02f, 0f, 1.60f - CrouchRunDrop, 0.21f, 0.20f, 0.24f, FaceOn.Front, upper: true) with { Chest = true },
    ];

    /// <summary>⭐ the hunched crouched run — the LOWER BACK (pelvis → waist, the lower 45 % of the old torso), appended AFTER the shared parts so every index the outfit, stain and held-item rules use stays where it was; it leans with the hips and does not bend.</summary>
    private static readonly KitPart LowerBack = P(0.02f, 0f, 1.026f - CrouchRunDrop, 0.24f, 0.40f, 0.252f, ColourRole.Body, upper: true);

    /// <summary>The crouched run for a set of arms: the shared body, the arms and rifle on the chest side, the lower back last.</summary>
    private static KitPart[] CrouchRunOf(KitPart[] arms) => [.. CrouchRunBody, .. arms.Select(a => a with { Chest = true }), LowerBack];

    private static readonly KitPart[] ProneBody =
    [
        .. Legs(new(-0.20f, 0.12f, 0.09f), new(-1.06f, 0.14f, 0.07f), new(-0.20f, -0.12f, 0.09f), new(-1.06f, -0.14f, 0.07f), swings: false),
        P(0.04f, 0f, 0.13f, 0.60f, 0.42f, 0.24f, ColourRole.Body),
        Head(0.48f, 0f, 0.17f, 0.24f, 0.20f, 0.21f, FaceOn.Front),
    ];

    /// <summary>Where the shoulders are, per stance (metres; left is +y).</summary>
    private static readonly Vector3 StandShoulderL = new(0f, 0.26f, 1.43f), StandShoulderR = new(0f, -0.26f, 1.43f);
    private static readonly Vector3 CrouchDrop = new(0.02f, 0f, -0.45f);   // a crouched shoulder: lower, a little forward

    /// <summary>The hip height of a stance as a fraction of the figure's height — where its upper body leans and turns from.</summary>
    public static float HipFraction(StanceId stance) => stance switch { StanceId.Crouched => 0.28f, StanceId.Prone => 0.05f, _ => 0.5f };

    /// <summary>⭐ CE-1064 — the crouched run's hip height as a fraction of the figure's height.</summary>
    public const float CrouchRunHipFraction = (0.90f - CrouchRunDrop) / 1.8f;

    // ── the arms and the rifle ────────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>A civilian's arms hanging at his sides and swinging (standing, a crouched run), or resting forward (crouched, still).</summary>
    private static KitPart[] CivilianArms(Vector3 drop, bool swing)
    {
        var l = StandShoulderL + drop; var r = StandShoulderR + drop;
        bool hanging = swing || drop == Vector3.Zero;
        var reach = hanging ? new Vector3(0.02f, 0f, -0.60f) : new Vector3(0.30f, -0.02f, -0.24f);
        var bend = hanging ? new Vector3(0f, 0f, -0.30f) : new Vector3(0.06f, 0f, -0.20f);
        return [.. Arm(l, l + bend, l + reach with { Y = -reach.Y }, swing ? PartRole.ArmLeft : PartRole.Hull),
                .. Arm(r, r + bend, r + reach, swing ? PartRole.ArmRight : PartRole.Hull)];
    }

    /// <summary>A soldier's arms and rifle in <paramref name="posture"/>, shifted by <paramref name="drop"/> (crouched). The rifle runs
    /// from its stock <c>stock</c> along <c>dir</c>; the right (trigger) hand grips it 0.22 along, the left (support) hand 0.52 along.</summary>
    private static KitPart[] SoldierArms(WeaponPostureKind posture, Vector3 drop)
    {
        Vector3 stock, dir, elbowL, elbowR;
        switch (posture)
        {
            case WeaponPostureKind.Aimed:     // shouldered, level, under the eye
                stock = new(0.00f, -0.13f, 1.41f); dir = new(1f, 0.07f, 0f);
                elbowR = new(0.04f, -0.36f, 1.30f); elbowL = new(0.24f, 0.08f, 1.22f);
                break;
            case WeaponPostureKind.Ready:     // at the chest, muzzle forward and down
                stock = new(0.06f, -0.15f, 1.30f); dir = new(0.88f, 0.12f, -0.46f);
                elbowR = new(0.00f, -0.32f, 1.15f); elbowL = new(0.18f, 0.14f, 1.08f);
                break;
            default:                          // at ease: carried low in front, muzzle down toward the ground ahead
                stock = new(0.12f, -0.17f, 1.17f); dir = new(0.52f, 0.20f, -0.83f);
                elbowR = new(0.00f, -0.30f, 1.15f); elbowL = new(0.06f, 0.20f, 1.12f);
                break;
        }
        dir = Vector3.Normalize(dir);
        stock += drop; elbowL += drop; elbowR += drop;
        var grip = stock + dir * (RifleLength * 0.22f) + new Vector3(0f, 0f, -0.04f);
        var handguard = stock + dir * (RifleLength * 0.52f) + new Vector3(0f, 0f, -0.04f);
        return [.. Arm(StandShoulderL + drop, elbowL, handguard, PartRole.Hull),
                .. Arm(StandShoulderR + drop, elbowR, grip, PartRole.Hull),
                Limb(stock, stock + dir * RifleLength, 0.05f, 0.08f, ColourRole.Metal) with { Held = true }];
    }

    private static readonly Vector3 ProneShoulderL = new(0.30f, 0.21f, 0.15f), ProneShoulderR = new(0.30f, -0.21f, 0.15f);
    private static KitPart[] ProneArms(bool soldier)
    {
        if (!soldier)
            return [.. Arm(ProneShoulderL, new(0.50f, 0.25f, 0.07f), new(0.78f, 0.22f, 0.07f), PartRole.Hull),
                    .. Arm(ProneShoulderR, new(0.50f, -0.25f, 0.07f), new(0.78f, -0.22f, 0.07f), PartRole.Hull)];
        var stock = new Vector3(0.40f, -0.12f, 0.15f);
        var dir = new Vector3(1f, 0.02f, 0.02f);
        return [.. Arm(ProneShoulderL, new(0.58f, 0.20f, 0.05f), stock + dir * (RifleLength * 0.55f) + new Vector3(0, 0, -0.03f), PartRole.Hull),
                .. Arm(ProneShoulderR, new(0.46f, -0.28f, 0.05f), stock + dir * (RifleLength * 0.22f) + new Vector3(0, 0, -0.03f), PartRole.Hull),
                Limb(stock, stock + Vector3.Normalize(dir) * RifleLength, 0.05f, 0.08f, ColourRole.Metal)];
    }

    // ── the poses, built once ─────────────────────────────────────────────────────────────────────────────────────────────────────

    private static readonly KitPart[] Standing = [.. StandingBody, .. CivilianArms(Vector3.Zero, swing: true)];
    private static readonly KitPart[] Crouched = [.. CrouchedBody, .. CivilianArms(CrouchDrop, swing: false)];

    /// <summary>
    /// ⭐ CE-1164 (civilian U-3, docs/DESIGN_Civilians_And_Crowd_Control.md §8 U3-a) — COWERING: crouched low, both forearms up over the
    /// head (elbows forward, hands on top of it) — what a civilian under fire with nowhere to go does (the CivilianHsm's Cower state,
    /// <c>EffectState.Cowering</c>).
    /// </summary>
    public static readonly KitPart[] Cower = [.. CrouchedBody, .. CowerArms()];

    private static KitPart[] CowerArms()
    {
        var l = StandShoulderL + CrouchDrop; var r = StandShoulderR + CrouchDrop;
        return [.. Arm(l, l + new Vector3(0.22f, 0.07f, 0.10f), l + new Vector3(0.10f, -0.13f, 0.34f), PartRole.Hull),
                .. Arm(r, r + new Vector3(0.22f, -0.07f, 0.10f), r + new Vector3(0.10f, 0.13f, 0.34f), PartRole.Hull)];
    }
    private static readonly KitPart[] Prone = [.. ProneBody, .. ProneArms(false)];
    private static readonly KitPart[] ProneArmed = [.. ProneBody, .. ProneArms(true)];
    private static readonly KitPart[][] StandingArmed =
        [[.. StandingBody, .. SoldierArms(WeaponPostureKind.AtEase, Vector3.Zero)],
         [.. StandingBody, .. SoldierArms(WeaponPostureKind.Ready, Vector3.Zero)],
         [.. AthleticBody, .. SoldierArms(WeaponPostureKind.Aimed, Drop)]];   // ⭐ WL-6c — aimed: the athletic fighting stance

    /// <summary>The index of the first part after the four leg parts (torso).</summary>
    public const int TorsoIndex = PersonParts.TorsoIndex;   // ⭐ CE-4671 LK-S2

    /// <summary>
    /// ⭐ WL-6c — the COMBAT GLIDE: a standing figure's legs part-way (<paramref name="weight"/> 0..1 — aimed × moving) from the pose's
    /// own legs to <see cref="GlideLegs"/> (feet under the lowered hips, knees bent). Only the four leg parts change; their roles stay,
    /// so the gait swings them.
    /// </summary>
    public static KitPart[] Glide(KitPart[] parts, float weight)
    {
        weight = Math.Clamp(weight, 0f, 1f);
        if (weight <= 0f || parts.Length < TorsoIndex) return parts;
        var glided = (KitPart[])parts.Clone();
        for (int i = 0; i < TorsoIndex; i++)
            glided[i] = GlideLegs[i] with
            {
                Centre = Vector3.Lerp(parts[i].Centre, GlideLegs[i].Centre, weight),
                Extent = Vector3.Lerp(parts[i].Extent, GlideLegs[i].Extent, weight),
                YawDegrees = parts[i].YawDegrees + (GlideLegs[i].YawDegrees - parts[i].YawDegrees) * weight,
                PitchDegrees = parts[i].PitchDegrees + (GlideLegs[i].PitchDegrees - parts[i].PitchDegrees) * weight,
                SwingPivot = parts[i].SwingPivot is { } a && GlideLegs[i].SwingPivot is { } b ? Vector3.Lerp(a, b, weight) : GlideLegs[i].SwingPivot,
                KneePivot = parts[i].KneePivot is { } ka && GlideLegs[i].KneePivot is { } kb ? Vector3.Lerp(ka, kb, weight) : GlideLegs[i].KneePivot,
            };
        return glided;
    }
    private static readonly KitPart[][] CrouchedArmed =
        [[.. CrouchedBody, .. SoldierArms(WeaponPostureKind.AtEase, CrouchDrop)],
         [.. CrouchedBody, .. SoldierArms(WeaponPostureKind.Ready, CrouchDrop)],
         [.. CrouchedBody, .. SoldierArms(WeaponPostureKind.Aimed, CrouchDrop)]];

    // ⭐ CE-1064 — the crouched run, per posture (a soldier's arms stay on the rifle; a civilian's swing)
    private static readonly KitPart[] CrouchRun = CrouchRunOf(CivilianArms(RunDrop, swing: true));
    private static readonly KitPart[][] CrouchRunArmed =
        [CrouchRunOf(SoldierArms(WeaponPostureKind.AtEase, RunDrop)),
         CrouchRunOf(SoldierArms(WeaponPostureKind.Ready, RunDrop)),
         CrouchRunOf(SoldierArms(WeaponPostureKind.Aimed, RunDrop))];

    /// <summary>
    /// ⭐ CE-1064 (docs/DESIGN_Map_3D_Mode.md §6j) — a crouched figure ON THE MOVE: part-way (<paramref name="weight"/> 0..1, how much he
    /// is walking or running — <see cref="MotionPose.Stride"/>) from <paramref name="still"/> (the kneel, in its posture) to the
    /// crouched run in the same posture blend. Every part takes the run's role, so the legs (and a civilian's arms) swing with the gait;
    /// the shared parts-in-order rule makes the blend part by part, like <see cref="Glide"/>.
    /// </summary>
    public static KitPart[] CrouchedMoving(KitPart[] still, bool soldier, WeaponPostureKind from, WeaponPostureKind to, float postureT, float weight)
    {
        weight = Math.Clamp(weight, 0f, 1f);
        if (weight <= 0f) return still;
        var run = PostureMix(soldier ? CrouchRunArmed : [CrouchRun, CrouchRun, CrouchRun], from, to, postureT);
        // ⭐ the run's LOWER BACK is one part more than the kneel has: it grows out of the kneel's torso (zero height there), so the blend stays part by part
        if (run.Length == still.Length + 1)
            still = [.. still, run[^1] with { Centre = still[TorsoIndex].Centre, Extent = run[^1].Extent with { Z = 0f } }];
        if (run.Length != still.Length) return run;
        var moving = new KitPart[run.Length];
        for (int i = 0; i < run.Length; i++)
            moving[i] = run[i] with
            {
                Centre = Vector3.Lerp(still[i].Centre, run[i].Centre, weight),
                Extent = Vector3.Lerp(still[i].Extent, run[i].Extent, weight),
                YawDegrees = still[i].YawDegrees + (run[i].YawDegrees - still[i].YawDegrees) * weight,
                PitchDegrees = still[i].PitchDegrees + (run[i].PitchDegrees - still[i].PitchDegrees) * weight,
                SwingPivot = still[i].SwingPivot is { } a && run[i].SwingPivot is { } b ? Vector3.Lerp(a, b, weight) : run[i].SwingPivot,
                KneePivot = still[i].KneePivot is { } ka && run[i].KneePivot is { } kb ? Vector3.Lerp(ka, kb, weight) : run[i].KneePivot,
            };
        return moving;
    }

    /// <summary>⭐ W4 (docs/DESIGN_Visual_Effects.md §7 VE-S) — a dead man: on his back, head forward (+X, like prone), legs apart,
    /// arms flung out; a soldier's rifle dropped beside him. Same parts in the same order as every stance, so a fall can blend.</summary>
    private static readonly KitPart[] DeadPose =
    [
        .. Legs(new(-0.17f, 0.12f, 0.08f), new(-1.02f, 0.32f, 0.07f), new(-0.17f, -0.12f, 0.08f), new(-1.02f, -0.32f, 0.07f), swings: false),
        P(0.02f, 0f, 0.12f, 0.60f, 0.42f, 0.22f, ColourRole.Body),
        Head(0.46f, 0f, 0.11f, 0.22f, 0.20f, 0.21f, FaceOn.Up),
        .. Arm(new(0.28f, 0.21f, 0.08f), new(0.36f, 0.48f, 0.06f), new(0.30f, 0.76f, 0.06f), PartRole.Hull),
        .. Arm(new(0.28f, -0.21f, 0.08f), new(0.36f, -0.48f, 0.06f), new(0.30f, -0.76f, 0.06f), PartRole.Hull),
    ];

    private static readonly KitPart RifleDropped = P(0.30f, -0.95f, 0.04f, 0.80f, 0.05f, 0.08f, ColourRole.Metal) with { YawDegrees = 20f };
    private static readonly KitPart[] DeadArmed = [.. DeadPose, RifleDropped];

    /// <summary>⭐ W4 (VE-S) — the dead figure. ⛔ Not a <see cref="StanceId"/>: the stance is the animation contract shared with the
    /// Muscle; death is a health fact, and the renderer draws it because the man is destroyed (<c>CombatLife.IsDestroyed</c>).</summary>
    public static KitPart[] Dead(bool soldier) => soldier ? DeadArmed : DeadPose;

    // ── ⭐ CE-1081 … CE-1084 (docs/DESIGN_Map_3D_Mode.md §6m) — the held, the seated and the downed; every one in the shared part order ──

    private static readonly KitPart RifleOnBack = Limb(new(-0.12f, -0.05f, 0.27f), new(0.62f, 0.05f, 0.27f), 0.05f, 0.08f, ColourRole.Metal);

    /// <summary>
    /// ⭐ CE-1081 (C-1) — CARRIED across a man's shoulders (a fireman's carry), limp: his middle is the figure's origin, his torso lies
    /// along +X toward his head, which hangs a little lower; his legs hang down the other side, knees folded; his arms hang straight down;
    /// a soldier's rifle stays slung on his back. <c>Carriage.OnShoulders</c> places this frame on the carrier.
    /// </summary>
    public static readonly KitPart[] DrapedBody =
    [
        .. Legs(new(-0.10f, 0.11f, 0.02f), new(-0.32f, 0.13f, -0.80f), new(-0.10f, -0.11f, 0.02f), new(-0.32f, -0.13f, -0.80f), swings: false,
                bend: new Vector3(-1f, 0f, 0f)),
        P(0.22f, 0f, 0.06f, 0.60f, 0.40f, 0.24f, ColourRole.Body),                 // torso, lying across
        Head(0.62f, 0f, -0.12f, 0.22f, 0.20f, 0.24f, FaceOn.Down),                 // head, hanging
        .. Arm(new(0.48f, 0.21f, 0.02f), new(0.56f, 0.22f, -0.28f), new(0.58f, 0.18f, -0.58f), PartRole.Hull),
        .. Arm(new(0.48f, -0.21f, 0.02f), new(0.56f, -0.22f, -0.28f), new(0.58f, -0.18f, -0.58f), PartRole.Hull),
    ];

    /// <summary>⭐ CE-1081 — the carried figure (with his rifle on his back when a soldier).</summary>
    public static KitPart[] Draped(bool soldier) => soldier ? [.. DrapedBody, RifleOnBack] : DrapedBody;

    /// <summary>
    /// ⭐ CE-1081 (C-1) — DRAGGED on his back, head toward the man pulling him (+X, like the dead and the prone), legs trailing together,
    /// both arms up over his head to the carrier's hand; a soldier's rifle on his chest.
    /// </summary>
    public static readonly KitPart[] TowedBody =
    [
        .. Legs(new(-0.17f, 0.11f, 0.08f), new(-1.02f, 0.15f, 0.07f), new(-0.17f, -0.11f, 0.08f), new(-1.02f, -0.15f, 0.07f), swings: false),
        P(0.02f, 0f, 0.12f, 0.60f, 0.42f, 0.22f, ColourRole.Body),
        Head(0.46f, 0f, 0.13f, 0.22f, 0.20f, 0.21f, FaceOn.Up),
        .. Arm(new(0.28f, 0.21f, 0.12f), new(0.52f, 0.20f, 0.40f), new(0.74f, 0.10f, 0.75f), PartRole.Hull),
        .. Arm(new(0.28f, -0.21f, 0.12f), new(0.52f, -0.20f, 0.40f), new(0.74f, -0.10f, 0.75f), PartRole.Hull),
    ];

    /// <summary>
    /// ⭐ CE-1104 (docs/DESIGN_Map_3D_Mode.md §6t T-b1, T-b2) — ON A STRETCHER: on his back, head forward (+X, toward the front man), legs
    /// together, arms along his sides (a soldier's rifle on his chest), centred on the litter — and the litter itself, appended after the
    /// shared part order: its canvas and two poles 1.7 m long whose ends are the carriers' handles. The frame is the litter's
    /// (<see cref="Carriage.TeamFrame"/>): its origin is where the poles are held.
    /// </summary>
    public static KitPart[] OnLitter(bool soldier) => soldier ? LitterArmed : LitterPlain;

    /// <summary>⭐ CE-1104 — half a stretcher pole: the handle is this far ahead of (front) or behind (rear) the litter's middle (m).</summary>
    public const float LitterHalfLength = 0.85f;

    private static readonly Vector3 OnLitterShift = new(0.24f, 0f, 0.03f);   // his middle on the litter's, lying on the canvas

    private static KitPart[] Shifted(KitPart[] parts, Vector3 by)
    {
        var moved = new KitPart[parts.Length];
        for (int i = 0; i < parts.Length; i++)
            moved[i] = parts[i] with
            {
                Centre = parts[i].Centre + by / S,
                SwingPivot = parts[i].SwingPivot is { } sp ? sp + by / S : null,
                KneePivot = parts[i].KneePivot is { } kp ? kp + by / S : null,
            };
        return moved;
    }

    private static readonly KitPart[] LitterBody = Shifted(
    [
        .. Legs(new(-0.17f, 0.10f, 0.08f), new(-1.02f, 0.11f, 0.07f), new(-0.17f, -0.10f, 0.08f), new(-1.02f, -0.11f, 0.07f), swings: false),
        P(0.02f, 0f, 0.12f, 0.60f, 0.42f, 0.22f, ColourRole.Body),
        Head(0.46f, 0f, 0.12f, 0.22f, 0.20f, 0.21f, FaceOn.Up),
        .. Arm(new(0.28f, 0.22f, 0.10f), new(0.02f, 0.25f, 0.08f), new(-0.24f, 0.24f, 0.08f), PartRole.Hull),
        .. Arm(new(0.28f, -0.22f, 0.10f), new(0.02f, -0.25f, 0.08f), new(-0.24f, -0.24f, 0.08f), PartRole.Hull),
    ], OnLitterShift);

    private static readonly KitPart[] Litter =
    [
        P(0f, 0f, -0.01f, 1.55f, 0.56f, 0.03f, ColourRole.Canvas),                     // the canvas
        P(0f, 0.30f, 0f, 2f * LitterHalfLength, 0.04f, 0.04f, ColourRole.Metal),       // the poles, their ends the handles
        P(0f, -0.30f, 0f, 2f * LitterHalfLength, 0.04f, 0.04f, ColourRole.Metal),
    ];

    private static readonly KitPart RifleOnChest = Limb(new(0.30f, -0.10f, 0.27f), new(-0.40f, 0.10f, 0.27f), 0.05f, 0.08f, ColourRole.Metal);
    private static readonly KitPart[] LitterPlain = [.. LitterBody, .. Litter];
    private static readonly KitPart[] LitterArmed = [.. LitterBody, Shifted([RifleOnChest], OnLitterShift)[0], .. Litter];

    /// <summary>
    /// ⭐ CE-1104 (§6t T-b3, T-b4) — a standing figure's arms on a TEAM load's handles: the front man's hands just behind his hips (the load
    /// is behind him), the rear man's just ahead of him, both at <see cref="Carriage.HandleHeight"/> and the poles' width apart; a
    /// soldier's rifle slung across his back. Only the arm parts (and the rifle) change; the legs keep their gait.
    /// </summary>
    public static KitPart[] HandleArms(KitPart[] standing, bool front, bool soldier)
    {
        if (standing.Length < TorsoIndex + 2 + 4) return standing;
        var parts = (KitPart[])standing.Clone();
        float x = front ? -0.15f : 0.15f, z = Carriage.HandleHeight;
        var handL = new Vector3(x, 0.30f, z); var handR = new Vector3(x, -0.30f, z);
        KitPart[] arms =
        [
            .. Arm(StandShoulderL, new(x * 0.5f, 0.31f, 1.12f), handL, PartRole.Hull),
            .. Arm(StandShoulderR, new(x * 0.5f, -0.31f, 1.12f), handR, PartRole.Hull),
        ];
        for (int i = 0; i < 4; i++) parts[TorsoIndex + 2 + i] = arms[i];
        if (soldier && parts.Length > TorsoIndex + 6)
            parts[TorsoIndex + 6] = Limb(new(-0.16f, 0.22f, 1.55f), new(-0.14f, -0.24f, 0.85f), 0.05f, 0.08f, ColourRole.Metal);   // slung
        return parts;
    }

    /// <summary>⭐ CE-1081 — the dragged figure.</summary>
    public static KitPart[] Towed(bool soldier)
        => soldier ? [.. TowedBody, Limb(new(-0.25f, -0.05f, 0.26f), new(0.45f, 0.05f, 0.27f), 0.05f, 0.08f, ColourRole.Metal)] : TowedBody;

    /// <summary>
    /// ⭐ CE-1081 (C-1) — the CARRIER's arms on a standing figure: carrying, both hands up on the load on his shoulders; dragging, the left
    /// arm hangs and the right reaches back and down to the casualty's hands. A soldier's rifle is slung across his back (he cannot fire —
    /// <c>Embarkation</c> takes his CanShoot). Only the arm parts (and the rifle) change; the legs keep their gait roles.
    /// </summary>
    public static KitPart[] CarrierArms(KitPart[] standing, bool drag, bool soldier)
    {
        if (standing.Length < TorsoIndex + 2 + 4) return standing;
        var parts = (KitPart[])standing.Clone();
        var arms = drag
            ? (KitPart[])[.. Arm(StandShoulderL, StandShoulderL + new Vector3(0.02f, 0.02f, -0.30f), StandShoulderL + new Vector3(0.04f, -0.02f, -0.60f), PartRole.Hull),
                          .. Arm(StandShoulderR, new(-0.20f, -0.28f, 1.15f), new(-0.32f, -0.12f, 0.85f), PartRole.Hull)]
            : [.. Arm(StandShoulderL, new(0.20f, 0.32f, 1.25f), new(0.16f, 0.20f, 1.58f), PartRole.Hull),
               .. Arm(StandShoulderR, new(0.20f, -0.32f, 1.25f), new(0.18f, -0.20f, 1.60f), PartRole.Hull)];
        for (int i = 0; i < 4; i++) parts[TorsoIndex + 2 + i] = arms[i];
        if (soldier && parts.Length > TorsoIndex + 6)
            parts[TorsoIndex + 6] = Limb(new(-0.16f, 0.22f, 1.55f), new(-0.14f, -0.24f, 0.85f), 0.05f, 0.08f, ColourRole.Metal);   // slung
        return parts;
    }

    /// <summary>
    /// ⭐ CE-1166 (civilian U-6, docs/DESIGN_Civilians_And_Crowd_Control.md §8.7 U6-c) — what a man's ARMS show (CV-13, R-2024): the
    /// drawing's own names for backend's replicated <c>Gesture</c> (B-6), the same six, byte for byte (U6-b).
    /// </summary>
    public enum ArmGesture : byte { None, HandsUp, FistRaised, HoldSign, Waving, Throwing, Warning, PanicRun = 11, Treating = 12, PhoneCall = 13, Cuffed = 14, Talking = 15, Pointing = 16, Yelling = 17, Sitting = 18, SittingTalking = 19 }

    /// <summary>⭐ CE-1166 (U6-d) — the placard's pole and board, appended after every indexed part (no index moves).</summary>
    public const int PlacardParts = 2;

    /// <summary>
    /// ⭐ CE-1166 (§8.7 U6-a, U6-c) — the ARMS of a standing or crouched figure showing <paramref name="gesture"/>, the shape of
    /// <see cref="CarrierArms"/>: only the four arm parts change (the legs keep their gait), a soldier's rifle is slung across his back, and
    /// <see cref="ArmGesture.HoldSign"/> appends a pole held in both hands with a board above his head. <see cref="ArmGesture.None"/>
    /// returns the figure as it is.
    /// ⭐ CE-1175 (docs/DESIGN_People_Display.md §5 U14) — ANIMATED on <paramref name="t"/>, the man's own clock in seconds (sim time plus
    /// his seed's offset, so neighbours are out of step), with no state: the fist PUMPS (forearm ±25° about the elbow, 1.4 Hz), the sign
    /// BOBS (hands and board ±6 cm, 0.8 Hz), hands-up SWAYS (both arms ±8° about the shoulders, 0.5 Hz), the wave WAVES (forearm ±30°,
    /// 1.8 Hz); the warning and the wind-up hold still. ⭐ <c>t = 0</c> is the static pose.
    /// </summary>
    public static KitPart[] GestureArms(KitPart[] parts, ArmGesture gesture, bool crouched, bool soldier, float t = 0f)
    {
        // ⭐ CE-13375 — a running or a kneeling man keeps his own arms (the IG animates those); ⛔ without this they fell to the wind-up
        if (gesture is ArmGesture.None or ArmGesture.PanicRun or ArmGesture.Treating or ArmGesture.Sitting or ArmGesture.SittingTalking || parts.Length < TorsoIndex + 2 + 4) return parts;
        var drop = crouched ? CrouchDrop : Vector3.Zero;
        var l = StandShoulderL + drop; var r = StandShoulderR + drop;
        float Swing(float degrees, float hz) => degrees * (MathF.PI / 180f) * MathF.Sin(2f * MathF.PI * hz * t);
        float pump = gesture == ArmGesture.FistRaised ? Swing(25f, 1.4f) : 0f;
        float sway = gesture == ArmGesture.HandsUp ? Swing(8f, 0.5f) : 0f;
        float wave = gesture == ArmGesture.Waving ? Swing(30f, 1.8f) : 0f;
        var bob = gesture == ArmGesture.HoldSign ? new Vector3(0f, 0f, 0.06f * MathF.Sin(2f * MathF.PI * 0.8f * t)) : Vector3.Zero;
        var hangL = Arm(l, l + new Vector3(0f, 0.02f, -0.30f), l + new Vector3(0.02f, 0.02f, -0.60f), PartRole.Hull);
        var hangR = Arm(r, r + new Vector3(0f, -0.02f, -0.30f), r + new Vector3(0.02f, -0.02f, -0.60f), PartRole.Hull);
        KitPart[] arms = gesture switch
        {
            // both arms straight up, a little apart: "don't shoot"
            ArmGesture.HandsUp => [.. Arm(l, l + Sideways(new Vector3(0.02f, 0.06f, 0.30f), sway), l + Sideways(new Vector3(0.04f, 0.10f, 0.60f), sway), PartRole.Hull),
                                   .. Arm(r, r + Sideways(new Vector3(0.02f, -0.06f, 0.30f), sway), r + Sideways(new Vector3(0.04f, -0.10f, 0.60f), sway), PartRole.Hull)],
            // the right fist punched up, the left arm hanging; the forearm pumps forward and back about the elbow
            ArmGesture.FistRaised => [.. hangL, .. Arm(r, r + new Vector3(0.04f, -0.04f, 0.30f),
                                                       r + new Vector3(0.04f, -0.04f, 0.30f) + Forward(new Vector3(0.02f, 0.02f, 0.30f), pump), PartRole.Hull)],
            // both hands on the pole in front of his face, one above the other; hands, pole and board bob together
            ArmGesture.HoldSign => [.. Arm(l, l + new Vector3(0.22f, 0.08f, -0.10f) + bob, new Vector3(0.32f, 0.02f, 1.30f) + drop + bob, PartRole.Hull),
                                    .. Arm(r, r + new Vector3(0.24f, -0.08f, 0.08f) + bob, new Vector3(0.34f, -0.02f, 1.62f) + drop + bob, PartRole.Hull)],
            // ⭐ the police WARNING (behaviors' escalation ladder, EL-3): the right arm straight out in front at shoulder height, the palm up —
            //   "stop" — the left hanging
            ArmGesture.Warning => [.. hangL, .. Arm(r, r + new Vector3(0.30f, 0.02f, 0.02f), r + new Vector3(0.56f, 0.04f, 0.12f), PartRole.Hull)],
            // the right arm up and out, the forearm tilted outward
            ArmGesture.Waving => [.. hangL, .. Arm(r, r + new Vector3(0.02f, -0.24f, 0.16f),
                                                   r + new Vector3(0.02f, -0.24f, 0.16f) + Sideways(new Vector3(0.02f, -0.12f, 0.28f), wave), PartRole.Hull)],
            // ⭐ CE-13375 — cuffed: both hands drawn back to meet behind the hips
            ArmGesture.Cuffed => [.. Arm(l, l + new Vector3(-0.10f, 0.02f, -0.28f), new Vector3(-0.20f, 0.04f, 0.95f) + drop, PartRole.Hull),
                                  .. Arm(r, r + new Vector3(-0.10f, -0.02f, -0.28f), new Vector3(-0.20f, -0.04f, 0.95f) + drop, PartRole.Hull)],
            // ⭐ CE-13375 (PhoneCall, CE-13333) — the right hand at his ear, the left hanging
            ArmGesture.PhoneCall => [.. hangL, .. Arm(r, r + new Vector3(0.16f, -0.06f, -0.16f), new Vector3(0.04f, -0.12f, 1.62f) + drop, PartRole.Hull)],
            // ⭐ CE-13405 — talking: the right forearm raised, the hand moving as he speaks
            ArmGesture.Talking => [.. hangL, .. Arm(r, r + new Vector3(0.10f, -0.06f, -0.24f), r + new Vector3(0.32f, -0.04f, -0.14f) + Forward(new Vector3(0f, 0f, 0.06f), Swing(30f, 1.2f)), PartRole.Hull)],
            // ⭐ CE-13405 — pointing: the right arm straight at the other man, at shoulder height
            ArmGesture.Pointing => [.. hangL, .. Arm(r, r + new Vector3(0.30f, 0f, 0f), r + new Vector3(0.62f, 0f, 0.02f), PartRole.Hull)],
            // ⭐ CE-13405 — yelling: both arms thrown out to the sides
            ArmGesture.Yelling => [.. Arm(l, l + new Vector3(0.14f, 0.22f, -0.06f), l + new Vector3(0.32f, 0.40f, 0.04f), PartRole.Hull),
                                   .. Arm(r, r + new Vector3(0.14f, -0.22f, -0.06f), r + new Vector3(0.32f, -0.40f, 0.04f), PartRole.Hull)],
            // the wind-up: the throwing hand back above the shoulder, the other arm forward toward the target
            _ => [.. Arm(l, l + new Vector3(0.28f, 0.02f, -0.04f), l + new Vector3(0.56f, -0.02f, 0.02f), PartRole.Hull),
                  .. Arm(r, r + new Vector3(-0.22f, -0.06f, 0.10f), r + new Vector3(-0.30f, -0.04f, 0.38f), PartRole.Hull)],
        };
        var shaped = (KitPart[])parts.Clone();
        for (int i = 0; i < 4; i++) shaped[TorsoIndex + 2 + i] = arms[i];
        if (soldier && shaped.Length > WeaponIndex)
            shaped[WeaponIndex] = Limb(new Vector3(-0.16f, 0.22f, 1.55f) + drop, new Vector3(-0.14f, -0.24f, 0.85f) + drop, 0.05f, 0.08f, ColourRole.Metal);   // slung
        return gesture == ArmGesture.HoldSign ? [.. shaped, .. Placard(drop + bob)] : shaped;
    }

    // ── ⭐ CE-1308 (docs/DESIGN_People_Display.md §7d U19; behaviors' CE-2368, AQ103 I) — the IDLE gestures: a mood, never an act ──────

    /// <summary>⭐ U19a — the smoker's cycle (s): the hand rises, rests at his lips, comes down, and stays low the rest of it.</summary>
    public const float SmokeCycle = 9f, SmokeRise = 1f, SmokeAtLips = 2.5f;

    /// <summary>⭐ U19b — the weight shift's cycle (s) and how far the upper body sways over the standing leg (m).</summary>
    public const float ShiftCycle = 6f, ShiftSway = 0.04f;

    /// <summary>⭐ U19c — the stretch's cycle (s): up, held, down, then a long rest.</summary>
    public const float StretchCycle = 11f, StretchRise = 0.8f, StretchHold = 2f;

    /// <summary>The smoker's lips in a standing figure (metres): the front of the head, a little below its middle.</summary>
    public static readonly Vector3 Lips = new(0.13f, -0.02f, 1.55f);

    /// <summary>⭐ U19a — how far up the smoker's hand is at <paramref name="t"/> (0 low … 1 at his lips), eased.</summary>
    public static float SmokeLift(float t) => Envelope(t, SmokeCycle, SmokeRise, SmokeAtLips);

    /// <summary>⭐ U19c — how far up the stretch is at <paramref name="t"/> (0 … 1), eased.</summary>
    public static float StretchLift(float t) => Envelope(t, StretchCycle, StretchRise, StretchHold);

    /// <summary>⭐ U19b — the upper body's sway at <paramref name="t"/> (m, + = toward his left: the weight on the left leg).</summary>
    public static float ShiftOf(float t) => ShiftSway * MathF.Sin(2f * MathF.PI * t / ShiftCycle);

    /// <summary>Rise over <paramref name="rise"/> s, hold <paramref name="hold"/> s, fall over <paramref name="rise"/> s, then 0 to the end
    /// of the <paramref name="cycle"/>; smoothstepped.</summary>
    private static float Envelope(float t, float cycle, float rise, float hold)
    {
        float u = ((t % cycle) + cycle) % cycle;
        float x = u < rise ? u / rise : u < rise + hold ? 1f : u < rise + hold + rise ? 1f - (u - rise - hold) / rise : 0f;
        return x * x * (3f - 2f * x);
    }

    /// <summary>
    /// ⭐ <c>CE-1308</c> (People Display §7d U19) — a standing or crouched figure showing an IDLE mood on his own clock <paramref name="t"/>
    /// (stateless, like <see cref="GestureArms"/>): SMOKING — the right hand to his lips and down, a cigarette in the fingers; a STRETCH —
    /// both arms up over his head (a soldier: the right only, the left stays on his rifle); SHIFTING WEIGHT — the upper body swaying over
    /// the standing leg (the knee is the motion pose's, <c>EntityBodyLayer3D.IdleMotion</c>); LOOKING ABOUT — the head only (also the
    /// motion pose's). ⛔ A mood, not an act: a soldier's rifle stays where his posture holds it (never slung).
    /// </summary>
    public static KitPart[] IdleArms(KitPart[] parts, Fdp.Toolkit.Combat.GestureKind kind, bool crouched, bool soldier, float t)
    {
        if (parts.Length < TorsoIndex + 2 + 4) return parts;
        var drop = crouched ? CrouchDrop : Vector3.Zero;
        var l = StandShoulderL + drop; var r = StandShoulderR + drop;
        switch (kind)
        {
            case Fdp.Toolkit.Combat.GestureKind.IdleSmoking:
            {
                float up = SmokeLift(t);
                var elbow = Vector3.Lerp(r + new Vector3(0.02f, -0.04f, -0.28f), r + new Vector3(0.12f, -0.10f, -0.22f), up);
                var hand = Vector3.Lerp(r + new Vector3(0.22f, -0.02f, -0.36f), Lips + drop + new Vector3(0.02f, 0f, 0f), up);
                var shaped = (KitPart[])parts.Clone();
                var arm = Arm(r, elbow, hand, PartRole.Hull);
                shaped[TorsoIndex + 4] = arm[0];
                shaped[TorsoIndex + 5] = arm[1];
                var dir = Vector3.Normalize(hand - elbow);
                return [.. shaped, Limb(hand + dir * 0.02f, hand + dir * 0.02f + new Vector3(dir.X, dir.Y, 0f) * 0.08f, 0.012f, 0.012f, ColourRole.Canvas)];
            }
            case Fdp.Toolkit.Combat.GestureKind.IdleStretch:
            {
                float up = StretchLift(t);
                if (up <= 0f) return parts;
                var shaped = (KitPart[])parts.Clone();
                var armR = Arm(r, Vector3.Lerp(r + new Vector3(0f, -0.02f, -0.30f), r + new Vector3(-0.02f, 0.02f, 0.30f), up),
                                  Vector3.Lerp(r + new Vector3(0.02f, -0.02f, -0.60f), r + new Vector3(-0.04f, 0.16f, 0.60f), up), PartRole.Hull);
                shaped[TorsoIndex + 4] = armR[0];
                shaped[TorsoIndex + 5] = armR[1];
                if (!soldier)
                {
                    var armL = Arm(l, Vector3.Lerp(l + new Vector3(0f, 0.02f, -0.30f), l + new Vector3(-0.02f, -0.02f, 0.30f), up),
                                      Vector3.Lerp(l + new Vector3(0.02f, 0.02f, -0.60f), l + new Vector3(-0.04f, -0.16f, 0.60f), up), PartRole.Hull);
                    shaped[TorsoIndex + 2] = armL[0];
                    shaped[TorsoIndex + 3] = armL[1];
                }
                return shaped;
            }
            case Fdp.Toolkit.Combat.GestureKind.IdleShiftWeight:
            {
                var shift = new Vector3(0f, ShiftOf(t), 0f) / S;
                var shaped = (KitPart[])parts.Clone();
                for (int i = TorsoIndex; i < shaped.Length; i++)   // everything above the legs: torso, head, arms, rifle, what he holds
                    shaped[i] = shaped[i] with { Centre = shaped[i].Centre + shift, SwingPivot = shaped[i].SwingPivot is { } p ? p + shift : null };
                return shaped;
            }
            default:
                return parts;   // LookAbout: the head turns in the motion pose
        }
    }

    /// <summary>⭐ <c>CE-1195</c> — how long a throw is drawn after its shot, s.</summary>
    public const float ThrowSeconds = 0.6f;

    /// <summary>
    /// ⭐ <c>CE-1195</c> — the overarm THROW at <paramref name="phase"/> 0 … 1: the throwing (right) arm sweeps over the shoulder from the
    /// wind-up (<see cref="ArmGesture.Throwing"/>'s, the hand back above it) to the follow-through (the hand forward and down), the other
    /// arm swinging back from pointing at the target; a soldier's rifle slung. No state: the phase is the time since the throw /
    /// <see cref="ThrowSeconds"/>.
    /// </summary>
    public static KitPart[] ThrowArms(KitPart[] parts, bool crouched, bool soldier, float phase)
    {
        if (parts.Length < TorsoIndex + 2 + 4) return parts;
        var shaped = GestureArms(parts, ArmGesture.Throwing, crouched, soldier);   // the wind-up, a slung rifle
        float p = Math.Clamp(phase, 0f, 1f);
        float swing = (1f - (1f - p) * (1f - p)) * 170f * MathF.PI / 180f;          // fast, then easing out
        var drop = crouched ? CrouchDrop : Vector3.Zero;
        var l = StandShoulderL + drop; var r = StandShoulderR + drop;
        KitPart[] arms =
        [
            .. Arm(l, l + Forward(new Vector3(0.28f, 0.02f, -0.04f), -0.6f * swing), l + Forward(new Vector3(0.56f, -0.02f, 0.02f), -0.6f * swing), PartRole.Hull),
            .. Arm(r, r + Forward(new Vector3(-0.22f, -0.06f, 0.10f), swing), r + Forward(new Vector3(-0.30f, -0.04f, 0.38f), swing), PartRole.Hull),
        ];
        for (int i = 0; i < 4; i++) shaped[TorsoIndex + 2 + i] = arms[i];
        return shaped;
    }

    /// <summary>⭐ <c>CE-1171</c> — how long a blow is drawn after its strike, s (People Display §5 U10).</summary>
    public const float StrikeSeconds = 0.45f;

    /// <summary>
    /// ⭐ <c>CE-1171</c> (docs/DESIGN_People_Display.md §5 U10) — a BLOW at <paramref name="phase"/> 0 … 1, the right arm striking, the left
    /// up as a guard, a soldier's rifle slung: a FIST punches straight out at the chin's height and back; a KNIFE stabs out and back at the
    /// belly's (a short blade in the hand); a BATON swings from raised above and behind the head, over and down in front (the stick in the
    /// hand). No state: the phase is the time since the strike / <see cref="StrikeSeconds"/>.
    /// </summary>
    public static KitPart[] StrikeArms(KitPart[] parts, bool crouched, bool soldier, Fdp.Toolkit.Combat.MeleeWeapon weapon, float phase)
    {
        if (parts.Length < TorsoIndex + 2 + 4) return parts;
        var shaped = GestureArms(parts, ArmGesture.Throwing, crouched, soldier);   // a slung rifle
        float p = Math.Clamp(phase, 0f, 1f);
        var drop = crouched ? CrouchDrop : Vector3.Zero;
        var l = StandShoulderL + drop; var r = StandShoulderR + drop;
        Vector3 elbow, hand, item;
        float itemLength;
        if (weapon == Fdp.Toolkit.Combat.MeleeWeapon.MeleeBaton)
        {
            float swing = (1f - (1f - p) * (1f - p)) * 150f * MathF.PI / 180f;   // fast, then easing out
            elbow = r + Forward(new Vector3(-0.08f, 0.02f, 0.26f), swing);
            hand = r + Forward(new Vector3(-0.14f, 0.04f, 0.52f), swing);
            item = Vector3.Normalize(hand - elbow); itemLength = 0.60f;
        }
        else
        {
            float reach = MathF.Sin(MathF.PI * p);                                // out, then back
            float low = weapon == Fdp.Toolkit.Combat.MeleeWeapon.MeleeKnife ? -0.30f : 0f;
            elbow = r + Vector3.Lerp(new Vector3(0.10f, 0.04f, -0.22f), new Vector3(0.28f, 0.05f, -0.02f + low * 0.5f), reach);
            hand = r + Vector3.Lerp(new Vector3(0.26f, 0.08f, -0.06f), new Vector3(0.60f, 0.10f, low), reach);
            item = Vector3.Normalize(hand - elbow); itemLength = weapon == Fdp.Toolkit.Combat.MeleeWeapon.MeleeKnife ? 0.20f : 0f;
        }
        KitPart[] arms =
        [
            .. Arm(l, l + new Vector3(0.10f, -0.04f, -0.22f), l + new Vector3(0.24f, -0.08f, -0.04f), PartRole.Hull),   // the guard
            .. Arm(r, elbow, hand, PartRole.Hull),
        ];
        for (int i = 0; i < 4; i++) shaped[TorsoIndex + 2 + i] = arms[i];
        return itemLength > 0f ? [.. shaped, Limb(hand, hand + item * itemLength, 0.035f, 0.035f, ColourRole.Metal)] : shaped;
    }

    /// <summary>⭐ CE-1175 — <paramref name="v"/> turned by <paramref name="radians"/> in the figure's side plane (about its forward axis X).</summary>
    private static Vector3 Sideways(Vector3 v, float radians)
    {
        if (radians == 0f) return v;
        float c = MathF.Cos(radians), s = MathF.Sin(radians);
        return new Vector3(v.X, v.Y * c - v.Z * s, v.Y * s + v.Z * c);
    }

    /// <summary>⭐ CE-1175 — <paramref name="v"/> turned by <paramref name="radians"/> in the figure's fore-aft plane (about its side axis Y).</summary>
    private static Vector3 Forward(Vector3 v, float radians)
    {
        if (radians == 0f) return v;
        float c = MathF.Cos(radians), s = MathF.Sin(radians);
        return new Vector3(v.X * c + v.Z * s, v.Y, -v.X * s + v.Z * c);
    }

    /// <summary>⭐ CE-1166 (U6-d) — the protest sign: a pole through both hands (from below the low hand to above the head) and a board on top.</summary>
    public static KitPart[] Placard(Vector3 drop)
        => [Limb(new Vector3(0.33f, 0f, 1.05f) + drop, new Vector3(0.35f, 0f, 2.05f) + drop, 0.04f, 0.04f, ColourRole.Metal),
            P(0.36f + drop.X, 0f, 2.25f + drop.Z, 0.03f, 0.70f, 0.45f, ColourRole.Canvas)];

    /// <summary>⭐ CE-1085 … CE-1090 — a soldier's weapon part in the shared order (after the four leg parts, torso, head and four arm parts).</summary>
    public const int WeaponIndex = TorsoIndex + 6;

    /// <summary>
    /// ⭐ CE-1088 (docs/DESIGN_Map_3D_Mode.md §6n N-2) — a man AT HIS WEAPON: kneeling (<paramref name="kneel"/>, the kneel's legs) or
    /// standing, both hands forward on its grips or handles (0.5 m in front of him, at the grips' height), a soldier's rifle slung across his
    /// back. The figure's frame is placed at the weapon's gunner spot (<see cref="WeaponKits.GunnerSpot"/>) or his seat.
    /// </summary>
    public static KitPart[] AtWeapon(bool kneel, bool soldier)
    {
        var body = kneel ? CrouchedBody : StandingBody;
        var drop = kneel ? CrouchDrop : Vector3.Zero;
        float gripZ = kneel ? 0.62f : 0.98f;
        var l = StandShoulderL + drop;
        var r = StandShoulderR + drop;
        KitPart[] parts =
        [
            .. body,
            .. Arm(l, l + new Vector3(0.24f, 0.02f, -0.20f), new Vector3(0.50f, 0.10f, gripZ), PartRole.Hull),
            .. Arm(r, r + new Vector3(0.24f, -0.02f, -0.20f), new Vector3(0.50f, -0.10f, gripZ), PartRole.Hull),
        ];
        if (!soldier) return parts;
        var back = drop + new Vector3(0f, 0f, 0f);
        return [.. parts, Limb(new Vector3(-0.16f, 0.22f, 1.55f) + back, new Vector3(-0.14f, -0.24f, 0.85f) + back, 0.05f, 0.08f, ColourRole.Metal)];
    }

    /// <summary>The length and diameter of a shoulder-fired tube (m) — a Javelin's, near enough for an NLAW or an RPG.</summary>
    public const float TubeLength = 1.10f, TubeDiameter = 0.13f;

    /// <summary>
    /// ⭐ CE-1090 (§6n N-4) — the soldier's rifle replaced by a launcher TUBE on his shoulder, along the rifle's line (his aim): the tube
    /// sits a little higher and further back than the rifle, so a third of it sticks out behind the shoulder (where the backblast leaves).
    /// Only the weapon part changes — the hands stay where they hold the rifle. A figure with no weapon part is returned as it is.
    /// </summary>
    public static KitPart[] Shouldered(KitPart[] parts)
    {
        if (parts.Length <= WeaponIndex) return parts;
        var rifle = parts[WeaponIndex];
        float p = rifle.PitchDegrees * MathF.PI / 180f, y = rifle.YawDegrees * MathF.PI / 180f;
        var dir = new Vector3(MathF.Cos(p) * MathF.Cos(y), MathF.Cos(p) * MathF.Sin(y), -MathF.Sin(p));   // the rifle's +X, in the body
        var centre = rifle.Centre * S - dir * 0.18f + new Vector3(0f, 0f, 0.06f);
        var shouldered = (KitPart[])parts.Clone();
        shouldered[WeaponIndex] = rifle with
        {
            Shape = PartShape.Cylinder, Axis = PartAxis.X, Centre = centre / S,
            Extent = new Vector3(TubeLength, 0f, TubeDiameter) / S, Colour = ColourRole.Body,
        };
        return shouldered;
    }

    /// <summary>⭐ CE-1081 — how far a carrier's upper body leans under the load (radians): carrying ~11°, dragging ~17°.</summary>
    public const float CarryLean = 0.20f, DragLean = 0.30f;

    /// <summary>
    /// ⭐ CE-1083 (C-3) — SEATED, his hips the figure's origin: on a bench (<paramref name="legsOut"/> false) thighs forward and shins down
    /// to the floor; on a sill (true) legs hanging out over its edge. Upper body upright, hands on his thighs — a soldier holds his rifle
    /// upright between his knees.
    /// </summary>
    public static KitPart[] Seated(bool legsOut, bool soldier, bool talking = false)
    {
        var legs = legsOut
            ? Legs(new(0f, 0.11f, 0f), new(0.30f, 0.13f, -0.80f), new(0f, -0.11f, 0f), new(0.30f, -0.13f, -0.80f), swings: false)
            : Legs(new(0f, 0.11f, 0f), new(0.46f, 0.11f, -0.44f), new(0f, -0.11f, 0f), new(0.46f, -0.11f, -0.44f), swings: false,
                   bend: new Vector3(1f, 0f, 1f));
        var shoulderL = new Vector3(0f, 0.26f, 0.53f);
        var shoulderR = new Vector3(0f, -0.26f, 0.53f);
        KitPart[] body =
        [
            .. legs,
            P(-0.02f, 0f, 0.28f, 0.24f, 0.40f, 0.56f, ColourRole.Body, upper: true),
            Head(0f, 0f, 0.70f, 0.21f, 0.20f, 0.24f, FaceOn.Front, upper: true),
        ];
        if (!soldier)
            return [.. body, .. Arm(shoulderL, new(0.12f, 0.30f, 0.28f), new(0.30f, 0.16f, 0.05f), PartRole.Hull),
                             .. Arm(shoulderR, new(0.12f, -0.30f, 0.28f),
                                    talking ? new(0.36f, -0.26f, 0.42f) : new(0.30f, -0.16f, 0.05f), PartRole.Hull)];   // ⭐ CE-13406 — talking: one hand up
        return [.. body, .. Arm(shoulderL, new(0.16f, 0.26f, 0.30f), new(0.32f, 0.04f, 0.18f), PartRole.Hull),
                         .. Arm(shoulderR, new(0.16f, -0.26f, 0.24f), new(0.30f, -0.04f, 0.02f), PartRole.Hull),
                         Limb(new(0.28f, 0f, -0.32f), new(0.34f, 0f, 0.48f), 0.05f, 0.08f, ColourRole.Metal)];
    }

    /// <summary>
    /// ⭐ CE-1082 (C-2) — DOWN BUT ALIVE (incapacitated): on his back like the dead, but one knee up and a hand on his chest — alive,
    /// hurt; a soldier's rifle dropped beside him.
    /// </summary>
    public static readonly KitPart[] DownedBody =
    [
        .. Leg(new(-0.17f, 0.12f, 0.08f), new(-1.02f, 0.22f, 0.07f), true, swings: false),
        .. Leg(new(-0.17f, -0.12f, 0.08f), new(-0.62f, -0.14f, 0.07f), false, swings: false, bend: Vector3.UnitZ),   // knee up
        P(0.02f, 0f, 0.12f, 0.60f, 0.42f, 0.22f, ColourRole.Body),
        Head(0.46f, 0f, 0.12f, 0.22f, 0.20f, 0.21f, FaceOn.Up),
        .. Arm(new(0.28f, 0.21f, 0.10f), new(0.14f, 0.30f, 0.20f), new(0.08f, 0.02f, 0.27f), PartRole.Hull),        // hand on his chest
        .. Arm(new(0.28f, -0.21f, 0.08f), new(0.36f, -0.48f, 0.06f), new(0.30f, -0.76f, 0.06f), PartRole.Hull),
    ];

    /// <summary>⭐ CE-1082 — the downed figure.</summary>
    public static KitPart[] Downed(bool soldier) => soldier ? [.. DownedBody, RifleDropped] : DownedBody;

    /// <summary>⭐ CE-1082 — the collapse: <paramref name="from"/> part-way to <see cref="Downed"/> (<paramref name="t"/> 0..1, as the fall).</summary>
    public static KitPart[] Collapse(KitPart[] from, float t, bool soldier) => Lerp(from, Downed(soldier), t);

    /// <summary>⭐ CE-1082 — a WOUNDED man's limp (radians / shares): his upper body bent forward ~15°, steps this much shorter.</summary>
    public const float WoundedLean = 0.26f, WoundedStepCut = 0.30f;

    /// <summary>⭐ W4 (VE-S) — the fall: <paramref name="from"/> (his last stance's parts) part-way to <see cref="Dead"/>, every part's
    /// centre, size, yaw and pitch interpolated (<paramref name="t"/> 0..1 over <see cref="DeathFall.Seconds"/>).</summary>
    public static KitPart[] Fall(KitPart[] from, float t, bool soldier) => Lerp(from, Dead(soldier), t);

    private static KitPart[] Lerp(KitPart[] a, KitPart[] b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        if (t <= 0f) return a;
        if (t >= 1f || a.Length != b.Length) return b;
        var blended = new KitPart[a.Length];
        for (int i = 0; i < a.Length; i++)
            blended[i] = b[i] with
            {
                Centre = Vector3.Lerp(a[i].Centre, b[i].Centre, t),
                Extent = Vector3.Lerp(a[i].Extent, b[i].Extent, t),
                YawDegrees = a[i].YawDegrees + (b[i].YawDegrees - a[i].YawDegrees) * t,
                PitchDegrees = a[i].PitchDegrees + (b[i].PitchDegrees - a[i].PitchDegrees) * t,
                Role = PartRole.Hull,
                Face = t < 0.5f ? a[i].Face : b[i].Face,   // ⭐ CE-1097 (§6o F-4) — the face turns over halfway through a fall
            };
        return blended;
    }

    /// <summary>
    /// ⭐ CE-1033 S4 — the figure part-way from <paramref name="from"/> to <paramref name="to"/> (<paramref name="t"/> 0..1, the
    /// replicated <c>StanceStatus.TransitionProgress</c>): every stance has the same parts in the same order, so each part's centre
    /// and size are interpolated. A standing figure's limbs keep their roles (they swing); a blend's do not.
    /// </summary>
    public static KitPart[] Blend(StanceId from, StanceId to, float t, bool soldier, WeaponPostureKind posture = WeaponPostureKind.AtEase)
    {
        return Lerp(Parts(from, soldier, posture), Parts(to, soldier, posture), t);   // ⭐ W4 — the one interpolation, shared with the fall
    }

    /// <summary>
    /// ⭐ WL-6b (docs/DESIGN_Weapon_Layers.md §5h) — the figure part-way from weapon posture <paramref name="from"/> to
    /// <paramref name="to"/> in <paramref name="stance"/> (<paramref name="t"/> 0..1, eased in and out; <see cref="PostureBlend"/> times
    /// it). Unlike a stance blend every part KEEPS its role, so a soldier walking while he raises his rifle keeps swinging his legs.
    /// </summary>
    public static KitPart[] Parts(StanceId stance, bool soldier, WeaponPostureKind from, WeaponPostureKind to, float t)
        => PostureLerp(Parts(stance, soldier, from), Parts(stance, soldier, to), from, to, t);

    /// <summary>The same posture blend over a per-posture set of poses (index = <see cref="WeaponPostureKind"/>, 0..2).</summary>
    private static KitPart[] PostureMix(KitPart[][] byPosture, WeaponPostureKind from, WeaponPostureKind to, float t)
        => PostureLerp(byPosture[Math.Clamp((int)from, 0, 2)], byPosture[Math.Clamp((int)to, 0, 2)], from, to, t);

    private static KitPart[] PostureLerp(KitPart[] a, KitPart[] b, WeaponPostureKind from, WeaponPostureKind to, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        if (from == to || t >= 1f) return b;
        if (t <= 0f) return a;
        t = t * t * (3f - 2f * t);   // smoothstep: the rifle starts and stops gently
        var blended = new KitPart[b.Length];
        for (int i = 0; i < b.Length; i++)
            blended[i] = b[i] with
            {
                Centre = Vector3.Lerp(a[i].Centre, b[i].Centre, t),
                Extent = Vector3.Lerp(a[i].Extent, b[i].Extent, t),
                YawDegrees = a[i].YawDegrees + (b[i].YawDegrees - a[i].YawDegrees) * t,
                PitchDegrees = a[i].PitchDegrees + (b[i].PitchDegrees - a[i].PitchDegrees) * t,
                SwingPivot = a[i].SwingPivot is { } sa && b[i].SwingPivot is { } sb ? Vector3.Lerp(sa, sb, t) : b[i].SwingPivot,
                KneePivot = a[i].KneePivot is { } ka && b[i].KneePivot is { } kb ? Vector3.Lerp(ka, kb, t) : b[i].KneePivot,
            };
        return blended;
    }

    /// <summary>⭐ WL-6b — a stance blend whose two ends are themselves part-way between two weapon postures (a posture change during a
    /// stance change).</summary>
    public static KitPart[] Blend(StanceId from, StanceId to, float t, bool soldier, WeaponPostureKind postureFrom, WeaponPostureKind postureTo,
                                  float postureT)
        => Lerp(Parts(from, soldier, postureFrom, postureTo, postureT), Parts(to, soldier, postureFrom, postureTo, postureT), t);

    // ── ⭐ WL-6d — the CRAWL: an elbow-and-knee combat crawl, procedural, one cycle per MotionTracker.CrawlMetres ────────────────

    private static readonly Vector3 CrawlHipL = new(-0.20f, 0.12f, 0.09f), CrawlHipR = new(-0.20f, -0.12f, 0.09f);

    /// <summary>
    /// ⭐ WL-6d — the prone figure CRAWLING, part-way (<paramref name="weight"/> 0..1, how much he is moving) from <paramref name="still"/>
    /// (his prone pose) into the crawl at <paramref name="phase"/>: the elbows take turns reaching forward and pulling (lifted a little as
    /// they come forward), the OPPOSITE knee draws up and out to the side, the body stays flat with a small shimmy; a soldier carries his
    /// rifle in his right hand, never aimed. Same parts in the same order as <paramref name="still"/>.
    /// </summary>
    public static KitPart[] Crawl(KitPart[] still, bool soldier, float phase, float weight)
    {
        weight = Math.Clamp(weight, 0f, 1f);
        if (weight <= 0f) return still;
        var pose = CrawlPose(soldier, phase);
        if (pose.Length != still.Length) return still;
        return Mix(still, pose, weight);
    }

    /// <summary>The crawl itself at <paramref name="phase"/> (sin φ > 0: the LEFT elbow reaching, the RIGHT knee drawn up).</summary>
    public static KitPart[] CrawlPose(bool soldier, float phase)
    {
        float reachL = MathF.Sin(phase), reachR = -reachL;                 // + = that elbow forward
        float liftL = MathF.Max(0f, MathF.Cos(phase)), liftR = MathF.Max(0f, -MathF.Cos(phase));   // lifted while coming forward
        float pullR = MathF.Max(0f, reachL), pullL = MathF.Max(0f, reachR);                        // the opposite knee draws up
        float shimmy = 4f * reachL;                                          // degrees: the body twists a little toward the reaching arm

        Vector3 Ankle(float pull, float side) => Vector3.Lerp(new(-1.06f, 0.14f * side, 0.07f), new(-0.66f, 0.42f * side, 0.07f), pull);
        // elbows out wide (a crawl reads from above by its limbs), forearms forward and a little in
        Vector3 Elbow(float reach, float lift, float side) => new(0.44f + 0.17f * reach, 0.31f * side, 0.05f + 0.05f * lift);
        var elbowL = Elbow(reachL, liftL, 1f); var elbowR = Elbow(reachR, liftR, -1f);
        var handL = elbowL + new Vector3(0.25f, -0.06f, 0.03f + 0.03f * liftL);
        var handR = elbowR + new Vector3(0.25f, 0.06f, 0.03f + 0.03f * liftR);
        KitPart[] parts =
        [
            .. Leg(CrawlHipL, Ankle(pullL, 1f), true, swings: false, bend: new Vector3(0.3f, 1f, 0.1f)),
            .. Leg(CrawlHipR, Ankle(pullR, -1f), false, swings: false, bend: new Vector3(0.3f, -1f, 0.1f)),
            P(0.04f, 0f, 0.14f, 0.60f, 0.42f, 0.24f, ColourRole.Body) with { YawDegrees = shimmy },
            Head(0.50f, 0f, 0.20f, 0.24f, 0.20f, 0.21f, FaceOn.Front) with { YawDegrees = shimmy * 1.5f },
            .. Arm(ProneShoulderL + new Vector3(0f, 0f, 0.01f), elbowL, handL, PartRole.Hull),
            .. Arm(ProneShoulderR + new Vector3(0f, 0f, 0.01f), elbowR, handR, PartRole.Hull),
        ];
        if (!soldier) return parts;
        // the rifle in the right hand, held a quarter along, muzzle forward and a little in — dragged along with that arm
        var dir = Vector3.Normalize(new Vector3(1f, 0.10f, -0.02f));
        var stock = handR + new Vector3(0f, 0f, 0.03f) - dir * (RifleLength * 0.25f);
        return [.. parts, Limb(stock, stock + dir * RifleLength, 0.05f, 0.08f, ColourRole.Metal)];
    }

    /// <summary>Part-way from <paramref name="a"/> to <paramref name="b"/>, every part keeping <paramref name="b"/>'s role.</summary>
    private static KitPart[] Mix(KitPart[] a, KitPart[] b, float t)
    {
        var mixed = new KitPart[b.Length];
        for (int i = 0; i < b.Length; i++)
            mixed[i] = b[i] with
            {
                Centre = Vector3.Lerp(a[i].Centre, b[i].Centre, t),
                Extent = Vector3.Lerp(a[i].Extent, b[i].Extent, t),
                YawDegrees = a[i].YawDegrees + (b[i].YawDegrees - a[i].YawDegrees) * t,
                PitchDegrees = a[i].PitchDegrees + (b[i].PitchDegrees - a[i].PitchDegrees) * t,
            };
        return mixed;
    }

    /// <summary>The posed parts for <paramref name="stance"/> (anything but crouched or prone stands — the rule's own default); a
    /// soldier's rifle and hands in the weapon brain's <paramref name="posture"/> (WL-6; prone is always on the rifle).</summary>
    public static KitPart[] Parts(StanceId stance, bool soldier, WeaponPostureKind posture = WeaponPostureKind.AtEase)
    {
        int p = Math.Clamp((int)posture, 0, 2);
        return stance switch
        {
            StanceId.Crouched => soldier ? CrouchedArmed[p] : Crouched,
            StanceId.Prone => soldier ? ProneArmed : Prone,
            _ => soldier ? StandingArmed[p] : Standing,
        };
    }
}

/// <summary>
/// ⭐ <c>CE-1348</c> — the DRAWN stance of each figure, moving smoothly to his logical stance (<see cref="LogicalStance"/>, which changes in the
/// tick it is ordered) over <see cref="SecondsBetween"/> of sim time; the muscle's own blend (<see cref="StanceStatus"/>) is followed when it
/// runs the same change, never stepped back from. 🔴 The figure used to draw the NEW stance in full until the muscle reported its transition
/// a tick later, then snap back to the OLD one as that blend started at 0 — and the camera at his eyes jumped down and up with it.
/// 🔒 User, 2026-10-25: "when pressing C for crouch or Z for prone, the camera jump vertically down and up before finally settles … i would
/// expect the camera (as well as the character body) to smoothly go into the new height."
/// </summary>
public sealed class StanceBlend
{
    /// <summary>Standing ↔ crouched (s, sim time).</summary>
    public const float CrouchSeconds = StanceTiming.CrouchSeconds;   // ⭐ CE-11014 — the ONE stance timing (the muscle applies it too)

    /// <summary>Into or out of prone (s, sim time).</summary>
    public const float ProneSeconds = StanceTiming.ProneSeconds;

    public static float SecondsBetween(StanceId a, StanceId b) => StanceTiming.SecondsBetween(a, b);

    private struct State
    {
        public StanceId From, To;
        public double ChangedAt;
        public float Floor;   // the progress already shown (the muscle's, when it ran ahead) — never stepped back from
    }

    private readonly Dictionary<Entity, State> _states = new();
    private readonly List<Entity> _gone = new();

    /// <summary>Where <paramref name="e"/>'s figure is this frame: between <c>From</c> and <c>To</c>, <c>T</c> of the way (1 = there, eased
    /// in and out). <paramref name="muscle"/>: the replicated transition, when the unit has one.</summary>
    public (StanceId From, StanceId To, float T) Of(Entity e, StanceId now, double simTime, StanceStatus? muscle = null)
    {
        // ⭐ CE-4862 (re-check) — the body has SETTLED in the stance he is drawn toward (the muscle idle in it): he is there, whatever was drawn before (a seek landed
        //   on a held frame would otherwise start the blend at the frame's own time and stay at 0 while the clock is paused — 📐 a still drew a prone man crouched)
        if (!_states.TryGetValue(e, out var st) || (muscle is { Phase: not StanceTransitionPhase.Transitioning } settled && settled.CurrentStance == now && (st.To != now || st.From != now)))
        {
            _states[e] = new State { From = now, To = now, ChangedAt = double.NegativeInfinity, Floor = 1f };
            return (now, now, 1f);
        }
        if (now != st.To)
        {
            float done = Raw(st, simTime);
            if (now == st.From && done < 1f)
            {
                // back where it came from, mid-way: turn round from where the figure is
                float seconds = SecondsBetween(st.To, now);
                st = new State { From = st.To, To = now, ChangedAt = simTime - (1f - done) * seconds, Floor = 0f };
            }
            else st = new State { From = done < 0.5f ? st.From : st.To, To = now, ChangedAt = simTime, Floor = 0f };
        }
        float t = Raw(st, simTime);
        if (muscle is { Phase: StanceTransitionPhase.Transitioning } m && m.CurrentStance == st.From && now == st.To)
            t = MathF.Max(t, m.TransitionSeconds.Seconds > 0f ? StanceTiming.ProgressAt(in m, simTime) : Math.Clamp(m.TransitionProgress, 0f, 1f));   // ⭐ CE-11014 — the body's own start and duration
        t = MathF.Max(t, st.Floor);
        st.Floor = t;
        _states[e] = st;
        return (st.From, st.To, t * t * (3f - 2f * t));
    }

    private static float Raw(in State st, double simTime)
    {
        float seconds = SecondsBetween(st.From, st.To);
        if (seconds <= 0f || double.IsNegativeInfinity(st.ChangedAt)) return 1f;
        if (simTime < st.ChangedAt) return st.Floor;   // a clock step back (a rewind): hold
        return (float)Math.Clamp((simTime - st.ChangedAt) / seconds, 0.0, 1.0);
    }

    /// <summary>⭐ CE-4862 — a seek / world replacement: forget every figure (the next frame shows each in the pose the world holds, no blend from before the jump).</summary>
    public void Forget() => _states.Clear();

    /// <summary>Forgets everyone not drawn this frame.</summary>
    public void EndFrame(HashSet<Entity> drawn)
    {
        _gone.Clear();
        foreach (var e in _states.Keys) if (!drawn.Contains(e)) _gone.Add(e);
        foreach (var e in _gone) _states.Remove(e);
    }
}

/// <summary>
/// ⭐ W4 (docs/DESIGN_Visual_Effects.md §7 VE-S) — when each dead man fell, so the renderer can blend him from his last stance into
/// <see cref="BlockFigure.Dead"/> over <see cref="Seconds"/> of SIMULATION time (a pause freezes the fall). Only a death SEEN happening
/// falls: a body first seen already dead (a load, a late host, a replay jump) is simply lying there.
/// </summary>
public sealed class DeathFall
{
    /// <summary>How long the fall takes (s, sim time).</summary>
    public const float Seconds = 0.6f;

    /// <summary>A death further than this from the last frame he was seen alive was not seen happening (a jump) ⇒ no fall.</summary>
    public const double SeenWithin = 0.5;

    private readonly Dictionary<Entity, (double At, StanceId Stance)> _lastAlive = new();
    private readonly Dictionary<Entity, (double At, StanceId From)> _fell = new();
    private readonly List<Entity> _gone = new();

    /// <summary>He is alive this frame, in <paramref name="stance"/>.</summary>
    public void Alive(Entity e, StanceId stance, double now)
    {
        _lastAlive[e] = (now, stance);
        _fell.Remove(e);
    }

    /// <summary>He is dead this frame: how far through the fall (0..1, 1 = lying) and the stance he fell from.</summary>
    public (float T, StanceId From) Dead(Entity e, double now)
    {
        if (!_fell.TryGetValue(e, out var fall))
        {
            fall = _lastAlive.TryGetValue(e, out var alive) && now >= alive.At && now - alive.At <= SeenWithin
                ? (now, alive.Stance)
                : (double.NegativeInfinity, StanceId.Standing);
            _fell[e] = fall;
            _lastAlive.Remove(e);
        }
        if (double.IsNegativeInfinity(fall.At) || now < fall.At) return (1f, fall.From);
        return ((float)Math.Clamp((now - fall.At) / Seconds, 0.0, 1.0), fall.From);
    }

    /// <summary>⭐ CE-4862 — a seek / world replacement: forget every figure (the next frame shows each in the pose the world holds, no blend from before the jump).</summary>
    public void Forget() { _lastAlive.Clear(); _fell.Clear(); }

    /// <summary>Forgets everyone not drawn this frame.</summary>
    public void EndFrame(HashSet<Entity> drawn)
    {
        _gone.Clear();
        foreach (var e in _lastAlive.Keys) if (!drawn.Contains(e)) _gone.Add(e);
        foreach (var e in _fell.Keys) if (!drawn.Contains(e)) _gone.Add(e);
        foreach (var e in _gone) { _lastAlive.Remove(e); _fell.Remove(e); }
    }
}
