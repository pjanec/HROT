using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Threading.Tasks;
using Fdp.Core;
using Fdp.Toolkit.Replication.Services;
using Fdp.Toolkit.Vis2D;
using Fdp.Toolkit.Vis2D.Abstractions;
using Fdp.Toolkit.Vis2D.Components;
using Fdp.Toolkit.Vis3D;
using Raylib_cs;

namespace Hrot.UI.Common.Map3D;

/// <summary>
/// ⭐ <c>CE-3289</c> (docs/DESIGN_Map_3D_Mode.md §6ab, R-3032) — what the film camera looks at: a fixed <see cref="Pose"/>, or a unit it
/// <see cref="Follow"/>s (its network id) from <see cref="Distance"/> at <see cref="Yaw"/> / <see cref="Pitch"/>, looking at its position
/// raised by <see cref="Lift"/>. Angles in radians, as <see cref="CameraPose"/> (yaw from east counter-clockwise, pitch negative down).
/// </summary>
public sealed record FilmShot
{
    public CameraPose? Pose { get; init; }
    public int Follow { get; init; }
    public float Distance { get; init; } = 30f;
    public float Yaw { get; init; }
    public float Pitch { get; init; } = -0.35f;
    public float Lift { get; init; } = 1f;

    /// <summary>The vertical field of view (degrees); null keeps the camera's (45°). Narrow = a telephoto lens.</summary>
    public float? FovDeg { get; init; }

    /// <summary>A camera at <paramref name="eye"/> looking at <paramref name="target"/>; null when the two coincide.</summary>
    public static FilmShot? Looking(Vector3 eye, Vector3 target)
    {
        var d = target - eye;
        float len = d.Length();
        if (!(len > 1e-3f)) return null;
        return new FilmShot { Pose = new CameraPose(target, len, MathF.Atan2(d.Y, d.X), MathF.Asin(Math.Clamp(d.Z / len, -1f, 1f))) };
    }
}

/// <summary>A capture asked for: the PNG's path and size; <see cref="Supersample"/> renders that many times larger and scales down.
/// ⭐ CE-4038 B8/B9 — <see cref="Caption"/> is burned in under the picture; a <see cref="Card"/> is a title card (its text on black) instead
/// of the scene. ⭐ CE-1305 — <see cref="Graphics"/> are the film graphics burned over the scene (under the subtitle), laid out as the screen lays them out.</summary>
/// <para>⭐ <c>CE-11018</c> (DESIGN_Linked_Client_Director.md D-3) — <see cref="PoseOnly"/>: the map places its camera for the shot exactly as for a capture, but renders and
/// writes NOTHING — the served frame carries the camera's pose (<see cref="FilmFrame.Camera"/>), for a linked client to render. ⛔ Refused on the 2-D map (the client
/// renders 3-D only).</para>
public sealed record FilmCaptureRequest(string Path, int Width, int Height, int Supersample = 1, Director.SubtitleFrame? Subtitle = null, string? Card = null,
                                        IReadOnlyList<Director.GraphicFrame>? Graphics = null, bool PoseOnly = false);

/// <summary>A captured frame: where it was written, its size, and the sim time it shows. ⭐ <c>CE-11018</c> — <see cref="Camera"/>: the camera it was (or, for a
/// <see cref="FilmCaptureRequest.PoseOnly"/> request, would have been) rendered with.</summary>
public readonly record struct FilmFrame(string Path, int Width, int Height, double SimTime)
{
    public Hrot.Common.Infrastructure.FilmCamera Camera { get; init; }
}

/// <summary>
/// ⭐ <c>CE-3289</c> (§6ab) — the film's mailbox between the HTTP thread and the maps, like <see cref="RenderTelemetry"/>: the shot the
/// director holds (null = released) and the captures waiting for a drawn frame. One per process (the window). Any thread.
/// </summary>
public static class FilmStudio
{
    private static readonly object Gate = new();
    private static readonly Queue<(FilmCaptureRequest Request, TaskCompletionSource<FilmFrame> Done)> Waiting = new();
    private static FilmShot? _shot;
    private static float _fade;

    /// <summary>The shot the director holds, or null when the view is the operator's.</summary>
    public static FilmShot? Shot { get { lock (Gate) return _shot; } }

    /// <summary>Holds the view on <paramref name="shot"/> from the next frame.</summary>
    public static void Direct(FilmShot shot) { lock (Gate) _shot = shot ?? throw new ArgumentNullException(nameof(shot)); }

    /// <summary>
    /// ⭐ <c>T4</c> / TE-8 — the black over the picture (0 = none, 1 = full), set by the director from <c>ProgramAt</c>'s dip. Drawn over the
    /// live picture by the cinema overlay and over every captured scene frame by the film map's capture — one value, both consumers.
    /// </summary>
    public static float Fade { get { lock (Gate) return _fade; } set { lock (Gate) _fade = Math.Clamp(value, 0f, 1f); } }

    private static bool _twoD, _animateViewSwitch = true;
    private static IReadOnlyList<Director.GraphicFrame> _graphics = Array.Empty<Director.GraphicFrame>();

    /// <summary>
    /// ⭐ <c>CE-1304</c> P6 (docs/DESIGN_Director_Timeline_Editor.md §11t V5) — the PROGRAM view's map: true = the 2-D map, false (the default) = the 3-D one. Set by the
    /// director from the take's View track; honoured by the map on screen while it holds the film camera (<see cref="FilmCaptureLayer"/>: in 2-D the map is
    /// centred on the shot's look-at at the shot's scale). Cleared by <see cref="Release"/>.
    /// </summary>
    public static bool TwoD { get { lock (Gate) return _twoD; } set { lock (Gate) _twoD = value; } }

    /// <summary>⭐ CE-1304 P6 (§11t V5) — the map's 2-D ⇄ 3-D switch animates (the existing animated switch) — false: it cuts (a capture: its frames are film frames).</summary>
    public static bool AnimateViewSwitch { get { lock (Gate) return _animateViewSwitch; } set { lock (Gate) _animateViewSwitch = value; } }

    /// <summary>
    /// ⭐ <c>CE-1305</c> P6 (§11t G3) — the film graphics on screen now (world points resolved by the director this frame), drawn over the map by its screen pass
    /// (<see cref="FilmCaptureLayer"/>) through <see cref="FilmText.Graphics"/> — the painter a captured frame uses too. Cleared by <see cref="Release"/>.
    /// </summary>
    public static IReadOnlyList<Director.GraphicFrame> Graphics
    {
        get { lock (Gate) return _graphics; }
        set { lock (Gate) _graphics = value ?? Array.Empty<Director.GraphicFrame>(); }
    }

    /// <summary>Gives the view back (the free camera keeps the last pose; the black clears; ⭐ CE-1304 / CE-1305 — the 3-D map and no graphics again).</summary>
    public static void Release() { lock (Gate) { _shot = null; _fade = 0f; _twoD = false; _graphics = Array.Empty<Director.GraphicFrame>(); _userHolds = false; _locked = false; _caption = null; } }

    private static bool _directorCamera = true, _userHolds, _locked;
    private static int _cut, _cutAtTake;

    private static Director.SubtitleFrame? _caption;
    private static int _captionSerial;
    private static string _captionText = string.Empty;

    /// <summary>
    /// ⭐ CE-11035 (R-11015; DESIGN_Look_Rules_For_Renderers.md §3.4) — the subtitle on screen now (null = none), set by the director where it hands the cinema its subtitle.
    /// The serial grows by one exactly when the TEXT shown changes (a new line; the same text again, or none, leaves it) — the suggested camera's caption serial.
    /// Cleared by <see cref="Release"/> (the serial and the last text are kept: a client compares serials).
    /// </summary>
    public static Director.SubtitleFrame? Caption
    {
        get { lock (Gate) return _caption; }
        set
        {
            lock (Gate)
            {
                _caption = value;
                if (value != null && !string.Equals(value.Text, _captionText, StringComparison.Ordinal)) { _captionText = value.Text; _captionSerial++; }
            }
        }
    }

    /// <summary>⭐ CE-11035 — the caption as one read: its serial, the text last shown, and (alpha 0 = none on screen) position and alpha. 0 B.</summary>
    public static void ReadCaption(out int serial, out string text, out byte position, out float alpha)
    {
        lock (Gate)
        {
            serial = _captionSerial; text = _captionText;
            position = _caption != null ? (byte)_caption.Position : (byte)0;
            alpha = _caption != null ? _caption.Alpha : 0f;
        }
    }


    /// <summary>
    /// ⭐ Seats H4 (📄 docs/UX/DESIGN_Seats_And_Hats.md §3.4; 🔒 user, 2026-11-06: "while director is playing, i still like to move around (director overrides
    /// whenever he wants …)") — the <i>Director camera</i> toggle: true (the default) = the director takes the camera back at its next shot after the user grabbed
    /// it; false = it never takes it back for the rest of the playback.
    /// </summary>
    public static bool DirectorCamera { get { lock (Gate) return _directorCamera; } set { lock (Gate) _directorCamera = value; } }

    /// <summary>⭐ Seats H4 — the user holds the camera during a playback (they moved it); false again at the director's next cut while <see cref="DirectorCamera"/> is on.</summary>
    public static bool UserHoldsCamera
    {
        get
        {
            lock (Gate)
            {
                if (_userHolds && _directorCamera && _cut != _cutAtTake) _userHolds = false;   // the next shot: the director retakes it
                return _userHolds;
            }
        }
    }

    /// <summary>⭐ Seats H4 — the user moved the camera during a playback (refused while a capture films the program).</summary>
    public static bool UserTakesCamera() { lock (Gate) { if (_locked) return false; _userHolds = true; _cutAtTake = _cut; return true; } }

    /// <summary>⭐ Seats H4 — the director cut to a new camera key (the runner calls it when the key on screen changes).</summary>
    public static void NextCut() { lock (Gate) _cut++; }

    /// <summary>⭐ CE-11006 (RR-6) — how many hard cuts the director has made (the suggested camera's counter).</summary>
    public static int Cut { get { lock (Gate) return _cut; } }

    /// <summary>⭐ CE-11006 (RR-6) — the director's segment on screen (null = none), for the suggested camera's take name.</summary>
    public static string? ShotName { get { lock (Gate) return _shotName; } set { lock (Gate) _shotName = value; } }
    private static string? _shotName;

    /// <summary>⭐ Seats H4 — a capture is filming the program: the user cannot take the camera (the runner sets it with the capture, <see cref="Release"/> clears it).</summary>
    public static bool CameraLocked { get { lock (Gate) return _locked; } set { lock (Gate) { _locked = value; if (value) _userHolds = false; } } }

    private static bool _pilot;

    /// <summary>
    /// ⭐ <c>CE-1303</c> P2b (docs/DESIGN_Director_Timeline_Editor.md §11o S11) — the PILOT view: while true the maps give the camera back to the operator
    /// (it stays where the program left it, and flies freely) even though the director still holds a shot — the program keeps playing underneath, and
    /// "update key from view" takes what the operator flew. False (the default) = the PROGRAM view. ⛔ A capture always films the program (the runner
    /// clears it).
    /// </summary>
    public static bool Pilot { get { lock (Gate) return _pilot; } set { lock (Gate) _pilot = value; } }

    /// <summary>Asks for the next drawn frame's scene; completes when it is written (or faults with why it could not be).</summary>
    public static Task<FilmFrame> Capture(FilmCaptureRequest request)
    {
        if (request is null) throw new ArgumentNullException(nameof(request));
        var done = new TaskCompletionSource<FilmFrame>(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (Gate) Waiting.Enqueue((request, done));
        return done.Task;
    }

    /// <summary>The oldest capture still wanted (one a caller gave up on is skipped).</summary>
    public static bool TryTake(out FilmCaptureRequest request, out TaskCompletionSource<FilmFrame> done)
    {
        lock (Gate)
        {
            while (Waiting.Count > 0)
            {
                var next = Waiting.Dequeue();
                if (next.Done.Task.IsCompleted) continue;
                (request, done) = next;
                return true;
            }
        }
        request = null!;
        done = null!;
        return false;
    }

    /// <summary>For tests: no shot, nothing waiting.</summary>
    public static void Reset()
    {
        lock (Gate)
        {
            _shot = null;
            _fade = 0f;
            _pilot = false;
            _twoD = false;
            _animateViewSwitch = true;
            _graphics = Array.Empty<Director.GraphicFrame>();
            _directorCamera = true; _userHolds = false; _locked = false; _cut = _cutAtTake = 0; _shotName = null;
            _caption = null; _captionSerial = 0; _captionText = string.Empty;
            while (Waiting.Count > 0) Waiting.Dequeue().Done.TrySetCanceled();
        }
    }
}

/// <summary>
/// ⭐ <c>CE-3289</c> (§6ab) — the film's camera: a <see cref="ICameraDriver"/> like first person (so the operator's camera and the
/// scenario's saved camera are left alone — <c>MapCameraLayer</c> never saves a driven view), but it looks AT a point
/// (<see cref="ViewsFromEye"/> false: the weather read there, fog starting part way, as the free camera). Input is not its business.
/// </summary>
public sealed class FilmDirector : ICameraDriver, ICameraSuggests
{
    /// <summary>⭐ CE-11006 (RR-6) — the director: a fixed key pose, or chasing its follow unit (by network id) at the shot's distance; its cut counter and
    /// the segment on screen.</summary>
    public void Describe(EntityRepository world, ref Hrot.Map.Common.Components.CameraSuggestion s)
    {
        s.Source = Hrot.Map.Common.Components.CameraSource.Director;
        var shot = Shot;
        if (shot?.Pose != null) s.Mode = Hrot.Map.Common.Components.CameraMode.FixedKey;
        else if (shot is { Follow: not 0 })
        {
            s.Mode = Hrot.Map.Common.Components.CameraMode.Chase;
            s.BoundNetId = shot.Follow;
            s.Distance = shot.Distance;
        }
        s.Cut = FilmStudio.Cut;
        if (FilmStudio.ShotName is { Length: > 0 } name) s.Take = new Fdp.Core.FixedString64(name);
        // ⭐ CE-11035 (R-11015, §3.4) — the black over the picture and the subtitle: numbers on the suggestion; the TEXT on its own managed singleton, set ONLY when the serial changes
        s.Fade = FilmStudio.Fade;
        FilmStudio.ReadCaption(out int serial, out string text, out byte position, out float alpha);
        s.CaptionSerial = serial; s.CaptionPosition = position; s.CaptionAlpha = alpha;
        if (serial != _publishedSerial || !ReferenceEquals(world, _publishedWorld) || !world.HasSingletonManaged<Hrot.Map.Common.Components.FilmCaption>())
        {
            world.SetSingletonManaged(new Hrot.Map.Common.Components.FilmCaption(text));
            _publishedSerial = serial; _publishedWorld = world;
        }
    }

    private int _publishedSerial = -1;
    private EntityRepository? _publishedWorld;

    private readonly Func<EntityRepository?> _world;

    public FilmDirector(Func<EntityRepository?> world) => _world = world ?? throw new ArgumentNullException(nameof(world));

    /// <summary>The shot it holds.</summary>
    public FilmShot? Shot { get; set; }

    public bool ViewsFromEye => false;

    private float? _fovBefore;

    public void Update(MapCamera3D camera, float dt)
    {
        // ⭐ CE-4038 — the newest shot, read when the camera updates: a cut lands THIS frame, before the layers (the weather) read the
        //   camera — so a new shot's first frame needs no throwaway settle capture any more
        if (FilmStudio.Shot is { } latest) Shot = latest;
        Place(camera);
    }

    /// <summary>Gives the lens back: the field of view the camera had before a shot changed it.</summary>
    public void Detached(MapCamera3D camera)
    {
        if (_fovBefore is { } fov) camera.FovyDegrees = fov;
        _fovBefore = null;
    }

    /// <summary>
    /// ⭐ Seats H4 (§3.4) — the director is a camera SOURCE, not an exclusive owner: any camera gesture of the user (the wheel, the right button's look,
    /// the middle button's pan) takes the camera at once — the free camera flies on from the current shot; the director retakes it at its next shot
    /// (<see cref="FilmStudio.DirectorCamera"/>). ⛔ A left click stays the map's (select). ⛔ Not while a capture films the program.
    /// </summary>
    public bool HandleInput(MapCamera3D camera, IInputProvider input)
    {
        if (input.IsMouseCaptured) return false;
        bool grab = input.MouseWheelMove != 0f || input.IsMouseButtonPressed(MapMouseButton.Right) || input.IsMouseButtonPressed(MapMouseButton.Middle)
                    || input.IsMouseButtonDown(MapMouseButton.Middle);
        if (grab && FilmStudio.UserTakesCamera()) camera.Driver = null;   // the free camera takes the gesture from the next frame
        return false;
    }

    /// <summary>Puts the camera on the shot; false (the camera left where it was) when there is none or the followed unit is not here.</summary>
    public bool Place(MapCamera3D camera)
    {
        if (Shot is not { } shot) return false;
        _fovBefore ??= camera.FovyDegrees;
        camera.FovyDegrees = shot.FovDeg is { } fov ? Math.Clamp(fov, 1f, 120f) : _fovBefore.Value;
        if (shot.Pose is { } pose) { camera.Pose = pose; return true; }
        var world = _world();
        var unit = NetworkIdResolver.ResolveNetworkId(world, shot.Follow);
        if (world == null || unit.IsNull || !world.HasComponent<SimTransform>(unit)) return false;
        var at = world.GetComponentRO<SimTransform>(unit).Position + new Vector3(0f, 0f, shot.Lift);
        camera.Pose = new CameraPose(at, shot.Distance, shot.Yaw, shot.Pitch);
        return true;
    }
}

/// <summary>
/// ⭐ <c>CE-3289</c> (docs/DESIGN_Map_3D_Mode.md §6ab, R-3032) — films the map: holds the camera on the <see cref="FilmStudio"/>'s shot
/// (through <see cref="FilmDirector"/>) and serves its captures — the scene ALONE (<see cref="MapCanvas.DrawScene"/>: the sky and the
/// <see cref="ISceneLayer"/>s, no tool, cursor or HUD, and none of the window's panels) into a render texture, written as a PNG.
/// ⭐ CE-1379 / CE-1380 — in 2-D and 3-D alike, the gizmo buffer's film layers included (the scenario's tactical graphics, the unit symbols).
/// <para>⭐ Only a map the window DREW last frame serves a capture: in <c>--mode all</c> several hosts own a map in one process, and the
/// film is of the one on screen. ⭐ It runs in <see cref="Update"/>, outside the window's <c>BeginDrawing</c>, so its offscreen pass never
/// disturbs the frame. Every map host gets it (<c>MapInteractionPack.AttachMapLayers</c>).</para>
/// </summary>
public sealed class FilmCaptureLayer : IMapLayer, IDisposable
{
    /// <summary>The largest frame side asked for (px), supersampling included.</summary>
    public const int MaxSide = 4096;

    private readonly MapCanvas _canvas;
    private readonly MapViewSwitch _view;
    private readonly Func<EntityRepository?> _world;
    private readonly FilmDirector _director;
    private RenderTexture2D _target;
    private bool _drawn;

    public FilmCaptureLayer(MapCanvas canvas, MapViewSwitch view, Func<EntityRepository?> world)
    {
        _canvas = canvas ?? throw new ArgumentNullException(nameof(canvas));
        _view = view ?? throw new ArgumentNullException(nameof(view));
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _director = new FilmDirector(world);
    }

    public string Name => "Film";
    public int LayerBitIndex => -1;
    public bool Has3D => true;

    /// <summary>The director this map's camera is handed while a shot is held.</summary>
    public FilmDirector Director => _director;

    /// <summary>Captures served by this map (rails).</summary>
    public int Served { get; private set; }

    public void Update(float dt)
    {
        bool drawn = _drawn;
        _drawn = false;
        Direct();
        if (!drawn) return;
        while (FilmStudio.TryTake(out var request, out var done)) Serve(request, done);
    }

    private bool _directing, _capturing;

    /// <summary>
    /// Hands the camera to the director while a shot is held, back when released. ⭐ <c>CE-1304</c> P6 (docs/DESIGN_Director_Timeline_Editor.md §11t V5) — the
    /// program's MAP is <see cref="FilmStudio.TwoD"/>'s: in 3-D the film camera drives the 3-D camera (as before); in 2-D the map is put in 2-D through the ONE
    /// switch (<see cref="MapViewSwitch"/>, animated unless <see cref="FilmStudio.AnimateViewSwitch"/> is off) and held on the shot — its look-at the centre,
    /// its distance the scale (<see cref="MapViewSwitch.ShowPose"/> of the overhead pose). The first held frame of a film snaps, as before.
    /// </summary>
    private void Direct()
    {
        var camera = _view.Camera3D;
        if (FilmStudio.Shot is { } shot && !FilmStudio.Pilot && !FilmStudio.UserHoldsCamera)   // ⭐ CE-1303 P2b — the pilot view leaves the camera to the operator; ⭐ Seats H4 — so does a user who took it
        {
            _personsMap ??= _view.Is3D;   // ⭐ CE-1304 P6 (§11t V7) — the person's map mode, taken when the film first holds the view
            _director.Shot = shot;
            bool animate = _directing && FilmStudio.AnimateViewSwitch;
            _directing = true;
            if (_view.IsSwitching) return;   // ⚠ the switch finishes its move through the camera's own Update — no driver may hold it
            if (FilmStudio.TwoD)
            {
                if (ReferenceEquals(camera.Driver, _director)) camera.Driver = null;   // the 2-D map has no driver
                if (_view.Is3D) _view.Set(false, animate);
                else if (_director.Place(camera))
                    _view.ShowPose(camera.Pose with { Yaw = MapCamera3D.NorthUpYaw, Pitch = MapCamera3D.OverheadPitch });
                return;
            }
            if (!_view.Is3D)
            {
                camera.Driver = null;
                _view.Set(true, animate);
                // ⭐ CE-1394 (R-1046) — a 3-D request that WAITS for the map's background build is not a switch in progress yet: the director must not take the camera now, or the switch, when the build lands,
                //   animates a camera a driver holds (a driven camera never advances the animation) and the map is stuck "switching" for good — nothing could be filmed.
                if (_view.IsSwitching || _view.Pending3D) return;
            }
            if (!ReferenceEquals(camera.Driver, _director)) camera.Driver = _director;
        }
        else
        {
            _directing = false;
            if (ReferenceEquals(camera.Driver, _director)) camera.Driver = null;
            // ⭐ CE-1304 P6 (§11t V7) — the film released (its end, Stop: FilmStudio.Release, where the runner also clears the layer override): the
            //   map goes back to the mode the person had before the film, through the ONE switch. ⛔ Not while the pilot view flies (the program
            //   still holds its shot); a switch still landing is let finish first.
            if (FilmStudio.Shot == null && _personsMap is { } theirs && !_view.IsSwitching)
            {
                _personsMap = null;
                if (_view.Is3D != theirs) _view.Set(theirs, animate: FilmStudio.AnimateViewSwitch);
            }
        }
    }

    /// <summary>⭐ CE-1304 P6 (§11t V7) — the map mode (true = 3-D) the person had when the film took the view; null while no film holds it.</summary>
    private bool? _personsMap;

    /// <summary>World → this map's pixels: the 3-D camera's projection (null behind it) or the 2-D map's.</summary>
    private Func<Vector3, Vector2?> Projector()
    {
        if (_view.Is3D)
        {
            var cam = _view.Camera3D;
            return p => cam.WorldToScreen(p) is var s && s.X > -1e5f ? s : null;
        }
        var cam2 = _canvas.Camera;
        return p => cam2.WorldToScreen(new Vector2(p.X, p.Y));
    }

    private void Serve(FilmCaptureRequest request, TaskCompletionSource<FilmFrame> done)
    {
        try
        {
            // ⭐ CE-11018 (D-3) — a linked client renders 3-D only: a 2-D view (or one switching to it) is refused with THAT reason, first
            if (request.PoseOnly && (FilmStudio.TwoD || !_view.Is3D)) throw new InvalidOperationException(Hrot.UI.Common.Map3D.Director.RoutingFrameSink.TwoDRefused);
            // ⭐ CE-1304 P6 (§11t V6) — a 2-D map is filmed too (the 2-D map as the screen draws it, its layers the take's); ⛔ not half way through the switch
            if (_view.IsSwitching && request.Card == null) throw new InvalidOperationException("the map is switching between 2-D and 3-D — capture when it has landed");
            int ss = Math.Clamp(request.Supersample, 1, 4);
            int w = request.Width * ss, h = request.Height * ss;
            if (request.Width < 16 || request.Height < 16 || w > MaxSide || h > MaxSide)
                throw new ArgumentOutOfRangeException(nameof(request), $"a frame of {request.Width}×{request.Height} ×{ss} — each side 16…{MaxSide} px");
            var camera = _view.Camera3D;
            if (ReferenceEquals(camera.Driver, _director)) _director.Place(camera);   // the shot may be newer than this frame's camera update
            if (request.PoseOnly)
            {
                // ⭐ CE-11018 (D-3) — the linked client renders this frame: the pose this map would have rendered, nothing drawn or written
                double at = _world() is { } posed ? Fdp.Toolkit.Time.SimClock.Of(posed).TotalTime : 0d;
                Served++;
                done.TrySetResult(new FilmFrame(request.Path, request.Width, request.Height, at)
                    { Camera = new Hrot.Common.Infrastructure.FilmCamera(camera.Eye, camera.Forward, camera.Up, camera.FovyDegrees) });
                return;
            }
            var full = System.IO.Path.GetFullPath(request.Path);
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(full)!);

            if (_target.Id == 0 || _target.Texture.Width != w || _target.Texture.Height != h)
            {
                if (_target.Id != 0) Raylib.UnloadRenderTexture(_target);
                _target = Raylib.LoadRenderTexture(w, h);
            }
            var viewport = camera.ViewportOverride;
            camera.ViewportOverride = new Vector2(w, h);   // the projection and every pixel-sized thing, at the frame's size
            var centreSource = camera.ViewCentreSource;
            camera.ViewCentreSource = vp => vp / 2f;      // ⭐ CE-4084 — a film frame has no docked panels: its centre is its own middle
            var camera2D = _view.Is3D ? null : _canvas.Camera;
            var view2D = camera2D?.GetCameraView();
            try
            {
                _capturing = true;
                if (camera2D != null && view2D is { } v2)
                {
                    // ⭐ CE-1304 P6 (§11t V6) — the 2-D map at the frame's size: the screen's centre at the frame's centre, the same ground height in view
                    var screen = new Vector2(Raylib.GetScreenWidth(), Raylib.GetScreenHeight());
                    var centre = camera2D.ScreenToWorld(screen / 2f);
                    float zoom = v2.Zoom * h / MathF.Max(1f, screen.Y);
                    camera2D.ApplyCameraView(new MapCameraView { Target = centre, Offset = new Vector2(w / 2f, h / 2f), Zoom = zoom, SmoothTarget = centre, SmoothZoom = zoom });
                }
                Raylib.BeginTextureMode(_target);
                Raylib.ClearBackground(Color.Black);
                if (request.Card != null) FilmText.Card(request.Card, w, h);
                else
                {
                    // ⭐ CE-1379 / CE-1380 (§11t "as built") — ONE film pass in both modes: the scene layers through the screen's own layer passes, the
                    //   gizmo buffer's film layers among them (the scenario's tactical graphics, the unit symbols — as the set in force shows them).
                    //   ⛔ Was: 2-D took the WHOLE screen pass (cursor readout, HUD, selection ring, panels), 3-D no gizmo at all.
                    _canvas.DrawScene(new Vector2(w, h));   // ⭐ CE-1383 — the layers that cull cull to THIS target, not the window
                    // ⭐ CE-1305 (§11t G3) — the film graphics, laid out through THIS frame's camera, under the subtitle
                    if (request.Graphics is { Count: > 0 } graphics) FilmText.Graphics(graphics, Projector(), h);
                    if (request.Subtitle is { } sub && !string.IsNullOrWhiteSpace(sub.Text)) FilmText.Caption(sub, w, h);
                    if (FilmStudio.Fade is > 0f and var fade) Raylib.DrawRectangle(0, 0, w, h, new Color((byte)0, (byte)0, (byte)0, (byte)Math.Round(fade * 255f)));
                }
                Fdp.Presentation.Raylib.TextureModes.End();   // ⭐ CE-6693
                Fdp.Presentation.Raylib.HiddenWindow.Resume();   // ⭐ CE-4386 — inside a hidden frame, back onto its target (no-op otherwise)
            }
            finally
            {
                _capturing = false;
                camera.ViewportOverride = viewport;
                camera.ViewCentreSource = centreSource;
                if (camera2D != null && view2D is { } restore) camera2D.ApplyCameraView(restore);
            }

            var image = Raylib.LoadImageFromTexture(_target.Texture);
            try
            {
                Raylib.ImageFlipVertical(ref image);   // GL's rows run bottom-up
                if (ss > 1) Raylib.ImageResize(ref image, request.Width, request.Height);
                if (!Raylib.ExportImage(image, full)) throw new IOException($"could not write {full}");
            }
            finally { Raylib.UnloadImage(image); }

            double simTime = _world() is { } world ? Fdp.Toolkit.Time.SimClock.Of(world).TotalTime : 0d;
            Served++;
            done.TrySetResult(new FilmFrame(full, request.Width, request.Height, simTime)
                { Camera = new Hrot.Common.Infrastructure.FilmCamera(camera.Eye, camera.Forward, camera.Up, camera.FovyDegrees) });
        }
        catch (Exception ex)
        {
            done.TrySetException(ex);
        }
    }

    public void Draw(RenderContext ctx) => _drawn = true;
    public void Draw3D(RenderContext ctx) => _drawn = true;
    /// <summary>⭐ <c>CE-1305</c> P6 (§11t G3) — the film graphics on screen, over the finished map (2-D or 3-D), through the painter a captured frame uses.</summary>
    public void DrawOverlay(RenderContext ctx)
    {
        if (_capturing || FilmStudio.Graphics is not { Count: > 0 } graphics) return;
        FilmText.Graphics(graphics, Projector(), _view.Camera3D.Viewport.Y);
    }

    public bool HandleInput(Vector2 worldPos, MapMouseButton button, bool isPressed) => false;
    public Entity? PickEntity(Vector2 worldPos) => null;

    public void Dispose()
    {
        if (_target.Id != 0) Raylib.UnloadRenderTexture(_target);
        _target = default;
        if (ReferenceEquals(_view.Camera3D.Driver, _director)) _view.Camera3D.Driver = null;
    }
}

/// <summary>
/// ⭐ <c>CE-4038</c> B9 (docs/DESIGN_Film_Director.md D-6) — the director's words on the picture, the same on screen and burned into a frame:
/// a caption in a dark band under the picture, a title card centred on black. Sized from the frame's height.
/// </summary>
public static class FilmText
{
    /// <summary>
    /// A subtitle on a <paramref name="w"/>×<paramref name="h"/> picture — at its position (top / middle / bottom) and opacity (its fade), exactly as
    /// the cinema overlay draws it: the band's geometry is <see cref="Director.SubtitleBand"/> (⭐ CE-1370), shared with <c>WindowCinema</c>.
    /// </summary>
    public static void Caption(Director.SubtitleFrame sub, int w, int h)
    {
        int size = (int)Director.SubtitleBand.TextSizeFor(h);
        var font = HudText.Font();   // ⭐ CE-4128 — the editor's face, not raylib's bitmap font
        var lines = Wrap(font, sub.Text, size, (int)(w * 0.86f));
        int lineH = (int)(size * 1.25f);
        var band = Director.SubtitleBand.Of(sub, h, lineH * lines.Count);
        Raylib.DrawRectangle(0, (int)band.Top, w, (int)band.Height, new Color((byte)0, (byte)0, (byte)0, band.BandAlpha));
        for (int i = 0; i < lines.Count; i++)
        {
            float tw = HudText.Measure(font, lines[i], size);
            HudText.Draw(font, lines[i], (w - tw) / 2f, (int)band.Top + size / 2 + i * lineH, size, new Color((byte)245, (byte)245, (byte)245, band.TextAlpha));
        }
    }

    /// <summary>A title card: each line of <paramref name="text"/> centred, the first one larger.</summary>
    public static void Card(string text, int w, int h)
    {
        Raylib.DrawRectangle(0, 0, w, h, Color.Black);
        var lines = text.Split('\n');
        var font = HudText.Font();   // ⭐ CE-4128
        int big = Math.Max(16, h / 14), small = Math.Max(12, h / 24);
        int total = 0;
        for (int i = 0; i < lines.Length; i++) total += (int)((i == lines.Length - 1 ? big : small) * 1.4f);
        int y = (h - total) / 2;
        for (int i = 0; i < lines.Length; i++)
        {
            int size = i == lines.Length - 1 ? big : small;
            var color = i == lines.Length - 1 ? Color.RayWhite : new Color(200, 200, 200, 255);
            float tw = HudText.Measure(font, lines[i], size);
            HudText.Draw(font, lines[i], (w - tw) / 2f, y, size, color);
            y += (int)(size * 1.4f);
        }
    }

    /// <summary>
    /// ⭐ <c>CE-1305</c> P6 (docs/DESIGN_Director_Timeline_Editor.md §11t G3) — the film graphics on a picture <paramref name="h"/> pixels tall, each laid out by
    /// <see cref="Director.GraphicLayout"/> through <paramref name="project"/> (the camera drawing the picture): a translucent fill, the line, the arrow head,
    /// the text on a dark box. ONE painter for the map's screen pass and a captured frame (the <see cref="Caption"/> pattern, CE-1370).
    /// </summary>
    public static void Graphics(IReadOnlyList<Director.GraphicFrame> graphics, Func<Vector3, Vector2?> project, float h)
    {
        Rlgl.DisableBackfaceCulling();   // a projected triangle's winding is whatever the camera makes it
        try
        {
            foreach (var g in graphics)
            {
                if (Director.GraphicLayout.Of(g, project, h) is not { } plot || plot.Alpha == 0) continue;
                byte r = (byte)(plot.Colour >> 16), gr = (byte)(plot.Colour >> 8), b = (byte)plot.Colour;
                var colour = new Color(r, gr, b, plot.Alpha);
                var fill = new Color(r, gr, b, (byte)(plot.Alpha / 4));
                for (int i = 0; i + 2 < plot.Fill.Count; i += 3) Raylib.DrawTriangle(plot.Fill[i], plot.Fill[i + 1], plot.Fill[i + 2], fill);
                int n = plot.Line.Count;
                for (int i = 0; i + 1 < n; i++) Raylib.DrawLineEx(plot.Line[i], plot.Line[i + 1], plot.Thickness, colour);
                if (plot.Closed && n > 2) Raylib.DrawLineEx(plot.Line[n - 1], plot.Line[0], plot.Thickness, colour);
                if (plot.Head.Count == 3) Raylib.DrawTriangle(plot.Head[0], plot.Head[1], plot.Head[2], colour);
                if (plot.TextAt is { } at && !string.IsNullOrEmpty(plot.Text))
                {
                    int size = (int)plot.TextSize;
                    var font = HudText.Font();   // ⭐ CE-4128
                    int tw = (int)HudText.Measure(font, plot.Text, size);
                    int pad = size / 3;
                    Raylib.DrawRectangle((int)(at.X - tw / 2f) - pad, (int)(at.Y - size / 2f) - pad, tw + 2 * pad, size + 2 * pad,
                                         new Color((byte)0, (byte)0, (byte)0, (byte)(plot.Alpha * 0.6f)));
                    HudText.Draw(font, plot.Text, at.X - tw / 2f, at.Y - size / 2f, size, colour);
                }
            }
        }
        finally { Rlgl.EnableBackfaceCulling(); }
    }

    private static List<string> Wrap(Font? font, string text, int size, int width)
    {
        var lines = new List<string>();
        var line = "";
        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var next = line.Length == 0 ? word : line + " " + word;
            if (line.Length > 0 && HudText.Measure(font, next, size) > width) { lines.Add(line); line = word; }
            else line = next;
        }
        if (line.Length > 0) lines.Add(line);
        return lines;
    }
}
