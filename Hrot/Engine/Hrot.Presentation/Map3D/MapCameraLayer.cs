using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Extensions;
using Fdp.Toolkit.Vis2D.Abstractions;
using Fdp.Toolkit.Vis3D;
using Hrot.Core.Tkb;
using Hrot.Map.Common;

namespace Hrot.UI.Common.Map3D;

/// <summary>
/// ⭐ CE-1033 S5 (docs/DESIGN_Map_3D_Mode.md §3.12, R-260) — the camera entity's pose in its ordinary <see cref="SimTransform"/>
/// (U7): the POSITION is the eye, the ROTATION turns +X onto the view direction with +Z as the camera's up. The look-at point and
/// the distance are recovered by casting the view ray onto the ground — the 3-D camera keeps its look-at ON the ground (R-248),
/// so nothing is lost for a camera that looks down. ⚠ Looking level or up there is no ground hit: the distance falls back.
/// </summary>
public static class MapCameraPose
{
    /// <summary>The distance used when the view ray never meets the ground (looking level or up).</summary>
    public const float FallbackDistance = 300f;

    public static SimTransform ToTransform(CameraPose pose)
    {
        var forward = CameraPose.ForwardOf(pose.Yaw, pose.Pitch);   // ⭐ CE-6518 — the ONE formula
        var up = CameraPose.UpOf(pose.Yaw, pose.Pitch);
        var left = Vector3.Cross(up, forward);
        // row-vector convention: the rows are the images of +X, +Y, +Z
        var m = new Matrix4x4(
            forward.X, forward.Y, forward.Z, 0f,
            left.X, left.Y, left.Z, 0f,
            up.X, up.Y, up.Z, 0f,
            0f, 0f, 0f, 1f);
        return new SimTransform
        {
            Position = pose.LookAt - forward * pose.Distance,
            Rotation = Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(m)),
        };
    }

    /// <param name="ground">The ground height at a point (null = 0).</param>
    public static CameraPose FromTransform(in SimTransform t, Func<float, float, float>? ground)
    {
        var f = Vector3.Normalize(Vector3.Transform(Vector3.UnitX, t.Rotation));
        var u = Vector3.Normalize(Vector3.Transform(Vector3.UnitZ, t.Rotation));
        float pitch = MathF.Asin(Math.Clamp(f.Z, -1f, 1f));
        // the yaw from whichever axis still has a horizontal part: the view direction, or (looking almost straight down) the up
        float yaw = MathF.Cos(pitch) >= MathF.Abs(MathF.Sin(pitch))
            ? MathF.Atan2(f.Y, f.X)
            : MathF.Atan2(-MathF.Sign(MathF.Sin(pitch)) * u.Y, -MathF.Sign(MathF.Sin(pitch)) * u.X);
        var eye = t.Position;
        float distance = FallbackDistance;
        float down = -MathF.Sin(pitch);
        if (down > 0.02f)
        {
            // the first ground hit along the view ray: bracket it with doubling steps, then bisect (relief, R-248 — a fixed-point
            //   step converges slowly, or not at all, when the ray runs up a slope)
            float Above(float d) { var p = eye + f * d; return p.Z - (ground?.Invoke(p.X, p.Y) ?? 0f); }
            float lo = 0f, hi = 1f;
            while (hi < 60000f && Above(hi) > 0f) { lo = hi; hi *= 2f; }
            if (Above(hi) <= 0f)
            {
                for (int i = 0; i < 40; i++)
                {
                    float mid = 0.5f * (lo + hi);
                    if (Above(mid) > 0f) lo = mid; else hi = mid;
                }
                distance = Math.Clamp(0.5f * (lo + hi), 2f, 30000f);
            }
        }
        var fwd = CameraPose.ForwardOf(yaw, pitch);
        return new CameraPose(eye + fwd * distance, distance, yaw, pitch);
    }
}

/// <summary>
/// ⭐ CE-1033 S5 (docs/DESIGN_Map_3D_Mode.md §3.12, R-260) — the scenario's CAMERA ENTITY on the map, the SAME on every host (added
/// by <c>MapInteractionPack.AttachMapLayers</c>; nothing to wire per host). When the scenario's camera appears and the user has not
/// moved the map since the scenario opened, the map ADOPTS it — its pose, and 2-D or 3-D by its pitch. On the first camera move
/// with no camera yet, the layer REQUESTS one, UNOWNED, through the world's entity-creation request source (published by the shared
/// <c>EntityCreationPack</c>): the default processor (the Brain, or the editor's one-node cluster) creates and OWNS it — the shape
/// R-140 prescribes, so an IG never owns it. The owner keeps its pose once the view has been still for <see cref="SettleSeconds"/>.
/// A host with no request source (the replay browser) only adopts.
/// <para>⚠ A host that does not OWN the camera does not move it: a change request would need a pitch path the attribute vocabulary
/// does not have (only geodetic position and heading) — named in CE-1047.</para>
/// </summary>
public sealed class MapCameraLayer : IMapLayer
{
    /// <summary>How long the view must be still before its pose is written to the camera entity.</summary>
    public const float SettleSeconds = 0.5f;

    private readonly MapViewSwitch _switch;
    private readonly Func<EntityRepository?> _world;

    /// <summary>How long to wait for a requested camera to appear before asking again.</summary>
    public const float RequestRetrySeconds = 5f;

    /// <summary>⭐ <c>CE-1221</c> — how long the world's entity count must stay unchanged before a load counts as finished.</summary>
    public const float LoadSettleSeconds = 1f;

    /// <summary>⭐ <c>CE-1221</c> — the share of the view the framed entities may fill (the rest is margin).</summary>
    public const float FrameFill = 0.8f;

    /// <summary>⭐ <c>CE-1221</c> — the smallest ground extent framed (m): a lone entity is not zoomed into.</summary>
    public const float FrameMinExtent = 200f;

    private Entity? _camera;
    private bool _adopted, _userMoved, _dirty, _haveLast;
    private bool _framePending = true;   // ⭐ CE-1221 — a scenario may still be framed (no saved camera, not moved yet)
    private int _settleCount = -1;
    private float _settled;
    private CameraPose _last;
    private Vector2 _lastViewport, _lastViewCentre;
    private float _still, _scanIn, _requestedFor = -1f;
    private int _lastCount;

    public MapCameraLayer(MapViewSwitch viewSwitch, Func<EntityRepository?> world)
    {
        _switch = viewSwitch ?? throw new ArgumentNullException(nameof(viewSwitch));
        _world = world ?? throw new ArgumentNullException(nameof(world));
    }

    /// <summary>True while a camera this map asked for has not appeared yet.</summary>
    public bool Requested => _requestedFor >= 0f;

    /// <summary>The camera entity this map follows, once found or created.</summary>
    public Entity? Camera => _camera;

    /// <summary>True once the saved view was adopted (or this map created the camera).</summary>
    public bool Adopted => _adopted;

    /// <summary>⭐ <c>CE-1221</c> — true once this map framed a scenario that had no saved camera.</summary>
    public bool Framed { get; private set; }

    /// <summary>
    /// ⭐ <c>CE-6552</c> — the OPENING view has one rule: a saved camera wins; only a scenario without one is framed. The terrain framing
    /// (<c>TerrainFramingLayer</c>) asks this before it frames.
    /// </summary>
    public static bool HasSavedView(EntityRepository? w)
        => w != null && w.IsComponentTypeRegistered<TkbIdentity>() && w.IsComponentTypeRegistered<SimTransform>() && Find(w) != null;

    /// <summary>
    /// ⭐ <c>CE-6552</c> — the map was framed BY THE PROGRAM (the terrain on load). That is not the user's move: the next frame is a new
    /// baseline, so the saved camera, which arrives with the scenario's entities AFTER its terrain, is still adopted, and no view is saved.
    /// </summary>
    public void ViewWasFramed() => _haveLast = _dirty = false;

    public string Name => "Map camera";
    public int LayerBitIndex => -1;

    public void Update(float dt)
    {
        var w = _world();
        if (w == null || !w.IsComponentTypeRegistered<TkbIdentity>() || !w.IsComponentTypeRegistered<SimTransform>()) return;

        // a scenario load / New empties the world: the next scenario's camera may be adopted again
        int count = w.EntityCount;
        if (count == 0 && _lastCount > 0) Reset();
        _lastCount = count;
        if (_camera is { } known && !w.IsAlive(known)) Reset();

        if (_requestedFor >= 0f) _requestedFor += dt;
        if (_camera == null && (_scanIn -= dt) <= 0f)
        {
            _camera = Find(w);
            _scanIn = 0.5f;
            if (_camera != null && _requestedFor >= 0f)
            {
                _adopted = true;          // the camera THIS map asked for: nothing to adopt, its pose is ours
                _requestedFor = -1f;
                _dirty = true;            // the view may have moved while it was being created — keep it
                _still = SettleSeconds;
            }
        }

        // ⭐ CE-3174 (M-9, R-260) — a driven camera (a first-person view) is not the operator's view: never saved, and the pose it
        //   hands back is a fresh baseline, so leaving the view restores the scenario camera without writing it.
        if (_switch.Camera3D.Driver != null) { _haveLast = false; _dirty = false; return; }

        // ⭐ CE-6552 — the 2-D pose follows the window and the dock layout (its distance and visible centre): a resize is not a move
        var viewport = _switch.Camera3D.Viewport;
        var viewCentre = _switch.Camera3D.ViewCentre;
        if (viewport != _lastViewport || viewCentre != _lastViewCentre)
        {
            _lastViewport = viewport; _lastViewCentre = viewCentre;
            if (!_switch.Is3D) _haveLast = false;
        }

        var now = _switch.CurrentPose;
        if (_switch.IsSwitching || _switch.Camera3D.IsAnimating)
        {
            _userMoved = _dirty = true;   // toggling 2-D / 3-D is a camera move; its end pose is written once still
            _still = 0f;
            _last = now; _haveLast = true;
            return;
        }

        if (_camera is { } cam && !_adopted && !_userMoved && w.HasComponent<SimTransform>(cam))
        {
            _switch.ShowPose(MapCameraPose.FromTransform(w.GetComponentRO<SimTransform>(cam), _switch.Camera3D.GroundHeight));
            _adopted = true;
            _last = _switch.CurrentPose; _haveLast = true;
            return;
        }

        // ⭐ CE-1221 — a scenario WITHOUT a saved camera: once its load has settled (the entity count unchanged for LoadSettleSeconds —
        //   on every host alike, the networkless editor included), the 2-D map frames all its placed entities. Never over a saved view,
        //   never after the user moved the map.
        if (_framePending && _camera == null && !_adopted && !_userMoved)
        {
            if (count != _settleCount) { _settleCount = count; _settled = 0f; }
            else if ((_settled += dt) >= LoadSettleSeconds && count > 0)
            {
                _framePending = false;
                if (Find(w) == null && FramePose(w, _switch.Camera3D) is { } framed)
                {
                    _switch.ShowPose(framed);
                    Framed = true;
                    _last = _switch.CurrentPose; _haveLast = true;   // the framing is not the user's move: nothing to save
                    return;
                }
            }
        }

        if (!_haveLast) { _last = now; _haveLast = true; return; }   // the first frame is the baseline, not a move
        if (!Same(now, _last))
        {
            _userMoved = _dirty = true;
            _still = 0f;
            _last = now;
            return;
        }
        if (!_dirty) return;
        _still += dt;
        if (_still < SettleSeconds) return;
        _dirty = false;
        Commit(w, now);
    }

    private void Commit(EntityRepository w, CameraPose pose)
    {
        var tf = MapCameraPose.ToTransform(pose);
        if (_camera is { } cam)
        {
            // ⭐ N-6 (CE-4468) — the settled pose is a WRITE to the simulation: in a threaded node a sim job (the checks on the world it writes),
            //   on a single-world host at once — the same code either way
            Fdp.Core.Threading.SimJobs.Run(w, s =>
            {
                if (!s.IsAlive(cam) || !s.HasComponent<SimTransform>(cam) || !s.HasAuthority(cam)) return;   // not ours to move (CE-1047)
                s.GetComponentRW<SimTransform>(cam) = tf;
            }, "map camera: settled pose");
            return;
        }
        if (_requestedFor >= 0f && _requestedFor < RequestRetrySeconds) return;      // asked already; wait for it
        // ⭐ CE-3228 / CE-3226 (Entity Creation §3.4d) — asked for on the bus; a world whose bus cannot carry the request creates nothing.
        if (!w.Bus.IsRegisteredManaged<Fdp.Toolkit.NetworkSpawning.Events.EntityCreationRequest>()) return;
        // ⭐ R-140 — UNOWNED (owner 0): the default processor creates and owns it, never an IG. Nobody has to acknowledge a view.
        w.Bus.PublishManaged(new Fdp.Toolkit.NetworkSpawning.Events.EntityCreationRequest
        {
            RequestId = Guid.NewGuid(),
            OwnerAppInstanceId = Hrot.Core.Network.EntityCreationRouting.DefaultEntityCreationRequestProcessor,
            TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.MapCamera),
            InitialComponents = new List<object> { tf },
            InitType = Fdp.Toolkit.Replication.ReliableInitType.None,
        });
        _requestedFor = 0f;
        _dirty = true;   // write the latest pose once it exists
    }

    private void Reset()
    {
        _camera = null;
        _adopted = _userMoved = _dirty = false;
        _framePending = true; _settleCount = -1; _settled = 0f; Framed = false;   // ⭐ CE-1221 — the next scenario may be framed
        _still = _scanIn = 0f;
        _requestedFor = -1f;
    }

    /// <summary>
    /// ⭐ <c>CE-1221</c> — the 2-D pose (straight down, north up) that shows every PLACED entity of the scenario: the middle of their
    /// bounding box, far enough that it fills <see cref="FrameFill"/> of the view (at least <see cref="FrameMinExtent"/> across). Left
    /// out: the camera itself, SUMO's traffic (its own route — ambient, it would frame the whole road net) and any non-finite position.
    /// Null when there is nothing to frame.
    /// </summary>
    public static CameraPose? FramePose(EntityRepository w, MapCamera3D camera)
    {
        bool routes = w.IsComponentTypeRegistered<ReplicationRoute>();
        float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
        int n = 0;
        foreach (var e in w.Query().With<TkbIdentity>().With<SimTransform>().Build())
        {
            if (MapCameraTkb.Is(w.GetComponentRO<TkbIdentity>(e).TkbType)) continue;
            if (routes && w.HasComponent<ReplicationRoute>(e) && w.GetComponentRO<ReplicationRoute>(e).RouteId == ReplicationRoute.SumoSharp) continue;
            var p = w.GetComponentRO<SimTransform>(e).Position;
            if (!float.IsFinite(p.X) || !float.IsFinite(p.Y)) continue;
            minX = MathF.Min(minX, p.X); maxX = MathF.Max(maxX, p.X);
            minY = MathF.Min(minY, p.Y); maxY = MathF.Max(maxY, p.Y);
            n++;
        }
        if (n == 0) return null;
        var centre = new Vector2((minX + maxX) / 2f, (minY + maxY) / 2f);
        float width = MathF.Max(maxX - minX, FrameMinExtent), height = MathF.Max(maxY - minY, FrameMinExtent);
        var vp = camera.Viewport;
        float aspect = vp.Y > 0f ? vp.X / vp.Y : 16f / 9f;
        float tanHalf = MathF.Tan(camera.FovyDegrees * MathF.PI / 360f);
        // the view shows 2·d·tan(fov/2) metres tall and aspect times that wide; both extents must fit in FrameFill of it
        float distance = MathF.Max(height, width / aspect) / FrameFill / (2f * tanHalf);
        float ground = camera.GroundHeight?.Invoke(centre.X, centre.Y) ?? 0f;
        return new CameraPose(new Vector3(centre, ground), distance, MapCamera3D.NorthUpYaw, MapCamera3D.OverheadPitch);
    }

    /// <summary>The scenario's camera: the camera-type entity with the lowest network id (two saving hosts may each have made
    /// one; every map then agrees on the same one), else the first found.</summary>
    public static Entity? Find(EntityRepository w)
    {
        Entity? best = null;
        long bestId = long.MaxValue;
        bool hasNet = w.IsComponentTypeRegistered<NetworkIdentity>();
        foreach (var e in w.Query().With<TkbIdentity>().With<SimTransform>().Build())
        {
            if (!MapCameraTkb.Is(w.GetComponentRO<TkbIdentity>(e).TkbType)) continue;
            long id = hasNet && w.HasComponent<NetworkIdentity>(e) && w.GetComponentRO<NetworkIdentity>(e).Value != 0
                ? w.GetComponentRO<NetworkIdentity>(e).Value : long.MaxValue - 1;
            if (best == null || id < bestId) { best = e; bestId = id; }
        }
        return best;
    }

    // ⭐ CE-6552 — straight down, north up (the 2-D map) the look-at's height is the ground's, not the user's: terrain arriving is not a move
    private static bool Same(in CameraPose a, in CameraPose b)
        => Vector2.DistanceSquared(new(a.LookAt.X, a.LookAt.Y), new(b.LookAt.X, b.LookAt.Y)) < 1e-4f
           && (MapViewSwitch.IsTwoDPose(a) || MathF.Abs(a.LookAt.Z - b.LookAt.Z) < 1e-2f) && MathF.Abs(a.Distance - b.Distance) < 1e-3f
           && MathF.Abs(a.Yaw - b.Yaw) < 1e-4f && MathF.Abs(a.Pitch - b.Pitch) < 1e-4f;

    public void Draw(RenderContext ctx) { }

    /// <summary>Nothing to draw in either mode.</summary>
    public bool Has3D => true;
    public void Draw3D(RenderContext ctx) { }
    public bool HandleInput(Vector2 worldPos, MapMouseButton button, bool isPressed) => false;
    public Entity? PickEntity(Vector2 worldPos) => null;
}
