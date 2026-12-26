using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Vis2D.Abstractions;
using Fdp.Toolkit.Vis3D;

namespace Hrot.UI.Common.Map3D;

/// <summary>
/// ⭐ <c>CE-1293</c> (docs/DESIGN_Unit_Camera.md UC-2, R-1032) — WATCHING a unit: the 3-D camera follows it on the distance continuum
/// (<see cref="UnitCameraRig"/>). The wheel moves along it — far, the camera orbits the unit and looks at it; near, it is over his
/// shoulder looking where the camera points; all the way in, it is at his eyes looking where HE looks (his gaze, <c>LookOf.EyeForward</c>).
/// The right mouse button drags the orbit (at his eyes: offsets the look while held, springing back). W / A / S / D, Esc or a map
/// (middle-button) drag hand the camera back to the free camera; so does the unit's end. Not possession: the unit is not controlled.
/// </summary>
public sealed class FollowCameraDriver : ICameraDriver, ICameraSuggests
{
    /// <summary>⭐ CE-11006 (RR-6) — following a unit: at its eyes under <see cref="EyesBelow"/>, else orbiting it at <see cref="Distance"/>.</summary>
    public void Describe(EntityRepository world, ref Hrot.Map.Common.Components.CameraSuggestion s)
    {
        s.Source = Hrot.Map.Common.Components.CameraSource.Follow;
        s.Mode = Distance < EyesBelow ? Hrot.Map.Common.Components.CameraMode.Eyes : Hrot.Map.Common.Components.CameraMode.Orbit;
        s.Bound = Unit;
        s.Distance = Distance < EyesBelow ? 0f : Distance;
    }

    private readonly Func<EntityRepository?> _world;
    private readonly EntityBodyLayer3D? _bodies;
    private readonly List<Fdp.Toolkit.World.TraceCrossing> _trace = new();
    private float _yaw, _pitch, _arm, _lookYawOffset, _lookPitchOffset;
    private bool _placed;

    public FollowCameraDriver(Func<EntityRepository?> world, Entity unit, EntityBodyLayer3D? bodies, float distance = StartDistance)
    {
        _world = world ?? throw new ArgumentNullException(nameof(world));
        Unit = unit;
        _bodies = bodies;
        Distance = distance;
    }

    /// <summary>The unit followed.</summary>
    public Entity Unit { get; }

    /// <summary>⭐ <c>CE-1329</c> — the operator let go (Esc, W/A/S/D, a map click): the remembered follow is forgotten.</summary>
    public Action? Released { get; init; }

    /// <summary>⭐ <c>CE-1329</c> — the unit is gone (a preview's rewind, a respawn): the remembered follow waits for it to return.</summary>
    public Action? Lost { get; init; }

    /// <summary>Where on the continuum the camera is (m; 0 = his eyes).</summary>
    public float Distance { get; private set; }

    /// <summary>How far away the follow starts (m): far enough to see him in his surroundings.</summary>
    public const float StartDistance = 14f;

    /// <summary>The farthest the wheel goes (m).</summary>
    public const float MaxDistance = 400f;

    /// <summary>Below this the camera is at his eyes (m).</summary>
    public const float EyesBelow = 0.4f;

    /// <summary>Each wheel notch scales the distance by this (in) or its inverse (out).</summary>
    public const float WheelFactor = 1.2f;

    /// <summary>How fast a held-look offset at his eyes springs back (1/s).</summary>
    public const float LookSpringRate = 4f;

    /// <summary>The orbit's turn per pixel of a right-button drag (rad).</summary>
    public const float OrbitPerPixel = 0.005f;

    /// <summary>⭐ SD-S2c (devices §3.13c D-109) — a GIMBAL: at the eyes the camera looks along the unit's HEADING at this pitch (radians, 0 level … −π/2 down)
    /// instead of along its gaze — a drone's camera filmed through a ground station (<c>DeviceView</c>); null ⇒ his gaze.</summary>
    public float? EyePitch { get; set; }

    /// <summary>SD-S4b (devices sec 3.13a D-89) - a CHASE FLIGHT: behind a flying round (<c>DeviceViewMode.Chase</c>), looking along its velocity vector as it turns.</summary>
    public bool ChaseFlight { get; set; }

    /// <summary>At his eyes the view is a pair of eyes; elsewhere it looks AT him like the free camera.</summary>
    public bool ViewsFromEye => Distance < EyesBelow;

    /// <summary>⭐ SD-S2c — the steepest a gimbal looks down (just short of straight down, where the camera's yaw is undefined).</summary>
    public const float GimbalPitchLimit = 1.55f;

    /// <summary>True while the unit is there to follow.</summary>
    public bool Alive => _world() is { } w && w.IsAlive(Unit) && w.HasComponent<SimTransform>(Unit);

    public void Update(MapCamera3D camera, float dt)
    {
        if (!Alive) { camera.Driver = null; Lost?.Invoke(); return; }   // ⭐ CE-1329 — gone (a rewind, a respawn): the layer waits for it
        var w = _world()!;
        var tf = w.GetComponentRO<SimTransform>(Unit);
        var scheme = ChaseFlight ? ControlScheme.Vehicle : SchemeOf(w);
        Vector3 eye = ChaseFlight ? (Vector3)tf.Position : EyeOf(w, tf, scheme);
        Vector3 centre = ChaseFlight ? (Vector3)tf.Position : new Vector3(eye.X, eye.Y, (tf.Position.Z + eye.Z) * 0.5f);
        if (ChaseFlight && Fdp.Toolkit.Replication.ReplicatedMotion.Of(w, Unit, out _, out var flightVel) && flightVel.LengthSquared() > 1e-4f)
        {
            var flightDir = Vector3.Normalize(flightVel);
            _yaw = MathF.Atan2(flightDir.Y, flightDir.X);
            _pitch = Math.Clamp(MathF.Asin(Math.Clamp(flightDir.Z, -1f, 1f)) - 0.12f, -1.4f, 1.4f);
            _placed = true;
        }
        else if (!_placed) { _yaw = HeadingOf(tf.Rotation); _pitch = -0.35f; _placed = true; }

        if (ViewsFromEye)
        {
            // at his eyes: where HE looks, the mouse's held offset springing back
            var gaze = GazeOf(w, tf);
            float k = MathF.Exp(-LookSpringRate * dt);
            _lookYawOffset *= k; _lookPitchOffset *= k;
            if (EyePitch is { } gimbal)
            {
                camera.Yaw = HeadingOf(tf.Rotation) + _lookYawOffset;
                camera.Pitch = Math.Clamp(gimbal + _lookPitchOffset, -GimbalPitchLimit, 1.4f);
            }
            else
            {
                camera.Yaw = MathF.Atan2(gaze.Y, gaze.X) + _lookYawOffset;
                camera.Pitch = Math.Clamp(MathF.Asin(Math.Clamp(gaze.Z, -1f, 1f)) + _lookPitchOffset, -1.4f, 1.4f);
            }
            camera.Distance = camera.MinDistance;
            camera.LookAt = eye + camera.Forward * camera.Distance;
            return;
        }

        camera.Yaw = _yaw;
        camera.Pitch = _pitch;
        var forward = camera.Forward;
        var pivot = UnitCameraRig.Pivot(centre, eye, forward, Distance, scheme, side: 1);
        var wanted = UnitCameraRig.Camera(pivot, forward, Distance, orbitPitch: true);
        var free = UnitCameraRig.SpringArm(pivot, wanted, FirstHit);
        _arm = UnitCameraRig.EaseArm(_arm == 0f ? Vector3.Distance(pivot, free) : _arm, Vector3.Distance(pivot, free), dt, UnitCameraRig.ScaleOf(scheme));
        var at = pivot + Vector3.Normalize(wanted - pivot) * _arm;
        at = UnitCameraRig.AboveHeadWhenSqueezed(at, eye, _arm, Vector3.Distance(pivot, wanted));   // ⭐ CE-1338 — a wall: over his head, not his belly
        if (camera.GroundHeight is { } ground) at.Z = MathF.Max(at.Z, ground(at.X, at.Y) + FpsCameraDriver.CameraAboveGround);
        camera.Distance = camera.MinDistance;
        camera.LookAt = at + forward * camera.Distance;
    }

    /// <summary>⭐ <c>CE-1352</c> — just before drawing: placed again on the unit as the sim moved it this frame (no easing).</summary>
    public void BeforeDraw(MapCamera3D camera)
    {
        if (Alive) Update(camera, 0f);
    }

    /// <summary>⭐ B-10 K2 (R-4169) — the follow camera's own keys (the ones that hand the camera back): a CAMERA scope in front of the map scope, overriding only these.
    /// Every other map letter (Center, Select …) keeps working while following — the follow is Observe's camera, not a hat.</summary>
    public bool OwnsKey(MapKeyboardKey key)
        => key == (MapKeyboardKey)Raylib_cs.KeyboardKey.Escape || key == (MapKeyboardKey)Raylib_cs.KeyboardKey.W || key == (MapKeyboardKey)Raylib_cs.KeyboardKey.A
        || key == (MapKeyboardKey)Raylib_cs.KeyboardKey.S || key == (MapKeyboardKey)Raylib_cs.KeyboardKey.D;

    public bool HandleInput(MapCamera3D camera, IInputProvider input)
    {
        // ⭐ B-10 K3 — one level out: Esc is an armed tool's while one is armed (it cancels the tool, the follow stays); W A S D and the map drag are the camera's own
        if ((input.IsKeyPressed((MapKeyboardKey)Raylib_cs.KeyboardKey.Escape) && camera.EscapeIsFree)
            || input.IsKeyDown((MapKeyboardKey)Raylib_cs.KeyboardKey.W) || input.IsKeyDown((MapKeyboardKey)Raylib_cs.KeyboardKey.A)
            || input.IsKeyDown((MapKeyboardKey)Raylib_cs.KeyboardKey.S) || input.IsKeyDown((MapKeyboardKey)Raylib_cs.KeyboardKey.D)
            || input.IsMouseButtonDown(MapMouseButton.Middle))   // a map drag (UC-2)
        {
            camera.Driver = null;   // the operator takes the camera back
            Released?.Invoke();     // ⭐ CE-1329 — and the remembered follow is forgotten
            return false;
        }
        bool used = false;
        float wheel = input.MouseWheelMove;
        if (wheel != 0f)
        {
            Distance = Step(Distance, wheel);
            used = true;
        }
        if (input.IsMouseButtonDown(MapMouseButton.Right))
        {
            var d = input.MouseDelta;
            if (ViewsFromEye) { _lookYawOffset -= d.X * OrbitPerPixel; _lookPitchOffset = Math.Clamp(_lookPitchOffset - d.Y * OrbitPerPixel, -1.2f, 1.2f); }
            else { _yaw -= d.X * OrbitPerPixel; _pitch = Math.Clamp(_pitch - d.Y * OrbitPerPixel, -1.4f, 1.4f); }
            used = true;
        }
        return used;
    }

    /// <summary>The distance after a wheel move: in (positive) brings him closer, to his eyes below <see cref="EyesBelow"/>; out from his
    /// eyes starts at the shoulder.</summary>
    public static float Step(float distance, float wheel)
    {
        if (distance < EyesBelow) return wheel < 0f ? UnitCameraRig.SideFullAt : 0f;
        float next = wheel > 0f ? distance / MathF.Pow(WheelFactor, wheel) : distance * MathF.Pow(WheelFactor, -wheel);
        return next < EyesBelow * 2f && wheel > 0f ? 0f : Math.Clamp(next, EyesBelow, MaxDistance);
    }

    public void Detached(MapCamera3D camera) => camera.Roll = 0f;

    private float? FirstHit(Vector3 from, Vector3 to)
    {
        if (_world() is not { } w || Fdp.Toolkit.World.WorldQuery.Of(w) is not { } query) return null;
        query.Trace(from, to, Fdp.Toolkit.World.TracePurpose.Sight, _trace);
        foreach (var c in _trace)
            if (c.ClosedBarrier || c.Loss < FpsCameraDriver.ArmOpaque) return c.T;
        return null;
    }

    private ControlScheme SchemeOf(EntityRepository w) => Fdp.Toolkit.Motion.Locomotions.Of(w, Unit) switch
    {
        Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft or Fdp.Toolkit.Tkb.Domain.LocomotionClass.FixedWing => ControlScheme.Rotorcraft,
        Fdp.Toolkit.Tkb.Domain.LocomotionClass.Wheeled or Fdp.Toolkit.Tkb.Domain.LocomotionClass.Tracked or Fdp.Toolkit.Tkb.Domain.LocomotionClass.Amphibious => ControlScheme.Vehicle,   // ⭐ CE-3856
        _ => ControlScheme.Person,
    };

    private Vector3 EyeOf(EntityRepository w, in SimTransform tf, ControlScheme scheme)
    {
        if (_bodies is { } bodies && bodies.TryGetEyeLocal(Unit, out var local)) return tf.Position + Vector3.Transform(local, tf.Rotation);
        return tf.Position + new Vector3(0f, 0f, scheme == ControlScheme.Person ? 1.6f : 2.2f);
    }

    /// <summary>Where his eyes point: his gaze where the sim keeps one (<c>LookOf.EyeForward</c>), else his heading.</summary>
    private Vector3 GazeOf(EntityRepository w, in SimTransform tf)
    {
        var gaze = Fdp.Toolkit.Perception.Look.LookOf.EyeForward(w, Unit, tf.Rotation);
        return gaze.LengthSquared() > 1e-6f ? Vector3.Normalize(gaze) : Vector3.UnitX;
    }

    private static float HeadingOf(Quaternion rotation)
    {
        var f = Vector3.Transform(Vector3.UnitX, rotation);
        return MathF.Atan2(f.Y, f.X);
    }
}
