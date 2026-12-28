using System.Collections.Generic;
using System.Numerics;
using System;
using Raylib_cs;
using Fdp.Core;
using Fdp.Toolkit.Vis2D.Abstractions;
using Fdp.Toolkit.Vis2D.Components;
using Fdp.Toolkit.Vis2D.Input;

namespace Fdp.Toolkit.Vis2D
{
    [Fdp.Core.WorldDerived("2D map renderer/input canvas; presentation only")]
    public class MapCanvas : IResourceProvider, IDisposable
    {
        public MapCamera Camera { get; set; } = new MapCamera();
        public Vis2DInputMap InputMap { get; set; } = Vis2DInputMap.Default;
        public uint ActiveLayerMask { get; set; } = 0xFFFFFFFF;
        public IInputProvider Input => _input;

        /// <summary>
        /// Debug primitive builder injected into every <see cref="RenderContext"/> during
        /// <see cref="Draw"/>. Set by the hosting application after creating the canvas and
        /// before the first draw call. May be null until set.
        /// </summary>
        public Fdp.Toolkit.Diagnostics.Gizmos.IDebugDrawBuilder? DrawBuffer { get; set; }
        
        private readonly IInputProvider _input;

        public MapCanvas(IInputProvider? input = null)
        {
             _input = input ?? new Fdp.Toolkit.Vis2D.Defaults.RaylibInputProvider();
        }

        // ---- ⭐ CE-6664 — the GPU resources of a canvas's layers go with the canvas ----

        private List<MapCanvas>? _ownedBy;

        // ⭐ taken at the first frame, not at construction: a rail may build its canvas (a field initializer) before it opens the session
        private void JoinOwner()
        {
            var owner = t_owned;
            if (owner == null || ReferenceEquals(owner, _ownedBy)) return;
            _ownedBy = owner;
            owner.Add(this);
        }

        /// <summary>Canvases that drew or updated on this thread while an <see cref="OwnCreated"/> scope is open (null: no scope).</summary>
        [ThreadStatic] private static List<MapCanvas>? t_owned;

        /// <summary>
        /// ⭐ CE-6664 — every <see cref="MapCanvas"/> that updates or draws on THIS thread until the returned scope is disposed is disposed with it. A host that holds one GL context for many
        /// canvases (the UI frame harness keeps ONE per process, CE-1039) would otherwise keep every dropped canvas's terrain meshes and textures until the process dies
        /// (📐 ~1 GB a minute of native memory in the 3-D rails). Dispose the scope on the same thread, while the context is current. Scopes do not nest.
        /// </summary>
        public static IDisposable OwnCreated()
        {
            var owned = new List<MapCanvas>();
            t_owned = owned;
            return new OwnedScope(owned);
        }

        private sealed class OwnedScope(List<MapCanvas> owned) : IDisposable
        {
            public void Dispose()
            {
                if (ReferenceEquals(t_owned, owned)) t_owned = null;
                foreach (var canvas in owned) canvas.Dispose();
                owned.Clear();
            }
        }

        /// <summary>⭐ CE-6664 — disposes every layer that holds resources (<see cref="IDisposable"/>: the terrain meshes, the body meshes, the 2-D frame caches) and drops the
        /// layers. A second call does nothing.</summary>
        public void Dispose()
        {
            for (int i = 0; i < _layers.Count; i++) (_layers[i] as IDisposable)?.Dispose();
            _layers.Clear();
        }

        // Resources
        private readonly Dictionary<Type, object> _resources = new();

        public void AddResource<T>(T resource) where T : class
        {
            _resources[typeof(T)] = resource;
        }

        public T? Get<T>() where T : class
        {
            if (_resources.TryGetValue(typeof(T), out var res))
                return res as T;
            return null;
        }

        public bool Has<T>() where T : class
        {
            return _resources.ContainsKey(typeof(T));
        }

        /// <summary>
        /// Set when the right mouse button has been held and dragged beyond a small
        /// threshold while the camera was panning.  Prevents the pan-release from
        /// being misinterpreted as a right-click (e.g. opening a context menu).
        /// Cleared on every right-button release, after the click check.
        /// </summary>
        private bool _rightButtonDragged = false;
        private const float RightDragThresholdSq = 25f; // 5 px, matches DRAG_THRESHOLD in StandardInteractionTool

        /// <summary>
        /// <c>true</c> when a layer consumed one or more key presses during the
        /// last <see cref="Update"/> call.  Use this in the hosting application to gate
        /// camera or application-level keyboard handling so that layers that capture
        /// specific keys (e.g. ESC) do not inadvertently trigger host-level actions.
        /// Reset to <c>false</c> at the start of every <see cref="ProcessInputPipeline"/> call.
        /// </summary>
        public bool KeyboardConsumedByTool { get; private set; }

        public IReadOnlyList<IMapLayer> Layers => _layers;
        private readonly List<IMapLayer> _layers = new();

        public void AddLayer(IMapLayer layer)
        {
            if (!_layers.Contains(layer))
                _layers.Add(layer);
        }

        public void RemoveLayer(IMapLayer layer)
        {
            _layers.Remove(layer);
        }

        public Entity? PickTopmostEntity(Vector2 worldPos)
        {
            // Iterate reverse (Top -> Bottom)
            for (int i = _layers.Count - 1; i >= 0; i--)
            {
                var layer = _layers[i];
                if (IsLayerVisible(layer))
                {
                    var entity = layer.PickEntity(worldPos);
                    if (entity.HasValue) return entity;
                }
            }
            return null;
        }

        public void Update(float dt)
        {
            JoinOwner();
            // Update Camera Interpolation
            Camera.Update(dt);

            // Handle Input Routing
            using (Fdp.Core.AccessTrace.Scope("map-input: pipeline (hover, drag, press, release, keys across the layers)", Fdp.Core.TraceContext.Presentation))   // ⭐ A-1
                ProcessInputPipeline();

            // Update Layers
            foreach (var layer in _layers)
            {
                using var traceUpdate = Fdp.Core.AccessTrace.On ? Fdp.Core.AccessTrace.Scope("layer.Update: " + layer.Name, Fdp.Core.TraceContext.Presentation) : default;   // ⭐ A-1
                layer.Update(dt);
            }
        }

        /// <summary>⭐ CE-1033 S1 — in 3-D, the visible layers that have no 3-D path (drawn as a dead edge in the design's module
        /// diagram; reported so their absence is visible). Updated each 3-D frame.</summary>
        public int LayersWithout3D { get; private set; }

        public void Draw()
        {
            JoinOwner();
            // ⭐ CE-1984 (docs/designs/sensor-view/DESIGN_Sensor_View.md D-3) — a sensor view: the 3-D layers into the post-process' target, the
            //   processed picture to the screen, then the screen-space overlays on top, sharp
            var post = Camera.Is3D ? PostProcess : null;
            var sensor = post?.Sensor ?? SceneSensor.None;
            if (sensor != SceneSensor.None)
            {
                var size = Raylib.IsWindowReady() ? new Vector2(Raylib.GetScreenWidth(), Raylib.GetScreenHeight()) : Vector2.Zero;
                post!.BeginScene(size);
                var sctx = DrawLayers3D(sceneOnly: false, sensor: sensor, airC: post.AirC);
                post.EndScene(size);
                DrawOverlays(sctx, sceneOnly: false);
                return;
            }
            // ⭐ CE-1033 S5b (2-D: entity cards) / S3 (M13, 3-D: labels) — the screen-space pass over the finished map
            var ctx = Camera.Is3D ? DrawLayers3D(sceneOnly: false) : DrawLayers2D(sceneOnly: false);
            DrawOverlays(ctx, sceneOnly: false);
        }

        /// <summary>⭐ <c>CE-1984</c> (DESIGN_Sensor_View D-3) — the pass around the 3-D scene (a sensor view); null = none. Set once by the host
        /// (<c>AttachMapLayers</c>); it decides per frame whether it is on (<see cref="IScenePostProcess.Sensor"/>).</summary>
        public IScenePostProcess? PostProcess { get; set; }

        /// <summary>
        /// ⭐ <c>CE-3289</c> (docs/DESIGN_Map_3D_Mode.md §6ab) — the WORLD alone, as a film frame shows it: the visible
        /// <see cref="ISceneLayer"/>s through the SAME layer passes <see cref="Draw"/> runs (no tool, cursor, HUD or panel). Into whatever
        /// target is bound (a render texture).
        /// <para>⭐ <c>CE-1379</c> / <c>CE-1380</c> (docs/DESIGN_Director_Timeline_Editor.md §11t "as built") — in BOTH modes (⛔ was: 3-D only, so a
        /// 2-D film frame took the whole screen pass, cursor readout and HUD included), with the scene layers' screen-space pass (the cards and
        /// labels the film's layer set turns on), and <see cref="RenderContext.Film"/> set so the gizmo layer draws its film layers only.</para>
        /// </summary>
        /// <param name="targetSize">⭐ <c>CE-1383</c> — the size of the render target being drawn into (the film's capture size); it becomes
        /// <see cref="RenderContext.ViewSize"/>, so the layers that cull cull to the target, not the window. Null: the window's.</param>
        public void DrawScene(Vector2? targetSize = null)
        {
            var ctx = Camera.Is3D ? DrawLayers3D(sceneOnly: true, targetSize) : DrawLayers2D(sceneOnly: true, targetSize);
            DrawOverlays(ctx, sceneOnly: true);
        }

        /// <summary>The screen-space pass both <see cref="Draw"/> and <see cref="DrawScene"/> run (in 3-D only the layers with a 3-D path).</summary>
        private void DrawOverlays(RenderContext ctx, bool sceneOnly)
        {
            foreach (var layer in _layers)
            {
                if (!IsLayerVisible(layer) || (sceneOnly && layer is not ISceneLayer)) continue;
                if (Camera.Is3D && !layer.Has3D) continue;
                using var traceOverlay = Fdp.Core.AccessTrace.On ? Fdp.Core.AccessTrace.Scope("layer.Overlay: " + layer.Name, Fdp.Core.TraceContext.Presentation) : default;   // ⭐ A-1
                long t = Fdp.Presentation.WindowManager.WindowTimings.Start();   // ⭐ CE-4387 — HROT_FRAME_STATS: each map layer's time + garbage (no-op when off)
                layer.DrawOverlay(ctx);
                Fdp.Presentation.WindowManager.WindowTimings.Record(layer.Name, t);
            }
        }

        private RenderContext NewContext(bool film, Vector2? targetSize = null, SceneSensor sensor = SceneSensor.None, float airC = 15f) => new()
        {
            Sensor            = sensor,   // ⭐ CE-1984
            AirC              = airC,     // ⭐ CE-1985
            ViewSize          = targetSize ?? (Raylib.IsWindowReady() ? new Vector2(Raylib.GetScreenWidth(), Raylib.GetScreenHeight()) : Vector2.Zero),   // ⭐ CE-1383
            Zoom              = Camera.Zoom,
            MouseWorldPos     = Camera.ScreenToWorld(GetMousePosition()),
            DeltaTime         = GetFrameTime(),
            VisibleLayersMask = ActiveLayerMask,
            Resources         = this,
            DrawBuilder       = DrawBuffer,
            Film              = film,
        };

        /// <summary>The 2-D layer pass (0 → N, bottom to top) both <see cref="Draw"/> and <see cref="DrawScene"/> run (one loop).</summary>
        private RenderContext DrawLayers2D(bool sceneOnly, Vector2? targetSize = null)
        {
            Camera.BeginMode();
            var ctx = NewContext(sceneOnly, targetSize);
            foreach (var layer in _layers)
                if (IsLayerVisible(layer) && (!sceneOnly || layer is ISceneLayer))
                {
                    using var traceDraw = Fdp.Core.AccessTrace.On ? Fdp.Core.AccessTrace.Scope("layer.Draw2D: " + layer.Name, Fdp.Core.TraceContext.Presentation) : default;   // ⭐ A-1
                    long t = Fdp.Presentation.WindowManager.WindowTimings.Start();   // ⭐ CE-4387 — per map layer, under HROT_FRAME_STATS
                    layer.Draw(ctx);
                    Fdp.Presentation.WindowManager.WindowTimings.Record(layer.Name, t);
                }
            Camera.EndMode();
            return ctx;
        }

        /// <summary>The 3-D layer pass both <see cref="Draw"/> and <see cref="DrawScene"/> run (one loop).</summary>
        private RenderContext DrawLayers3D(bool sceneOnly, Vector2? targetSize = null, SceneSensor sensor = SceneSensor.None, float airC = 15f)
        {
            Camera.BeginMode();
            var ctx = NewContext(sceneOnly, targetSize, sensor, airC);
            int without = 0;
            foreach (var layer in _layers)
            {
                if (!IsLayerVisible(layer)) continue;
                if (sceneOnly && layer is not ISceneLayer) continue;
                if (layer.Has3D)
                {
                    using var traceDraw3 = Fdp.Core.AccessTrace.On ? Fdp.Core.AccessTrace.Scope("layer.Draw3D: " + layer.Name, Fdp.Core.TraceContext.Presentation) : default;   // ⭐ A-1
                    long t = Fdp.Presentation.WindowManager.WindowTimings.Start();   // ⭐ CE-4387 — per map layer, under HROT_FRAME_STATS
                    layer.Draw3D(ctx);
                    Fdp.Presentation.WindowManager.WindowTimings.Record(layer.Name, t);
                }
                else without++;
            }
            if (!sceneOnly) LayersWithout3D = without;
            Camera.EndMode();
            return ctx;
        }

        /// <summary>⭐ EXPERIMENT (threaded kernel X-4) — when set, a layer it refuses is not drawn this frame (a frame without the world lock
        /// draws only the layers that read no world).</summary>
        public Func<IMapLayer, bool>? DrawFilter { get; set; }

        private bool IsLayerVisible(IMapLayer layer)
        {
            if (DrawFilter != null && !DrawFilter(layer)) return false;
            if (layer.LayerBitIndex < 0) return true; // Always visible
            if (layer.LayerBitIndex >= 32) return false; // Out of range

            uint mask = 1u << layer.LayerBitIndex;
            return (ActiveLayerMask & mask) != 0;
        }

        protected virtual void ProcessInputPipeline()
        {
            KeyboardConsumedByTool = false;

            // 0. Keyboard routing to layers (highest index = top priority).
            // ⭐ B-10 K1 (docs/UX/DESIGN_Input_And_Commands.md §5, CE-4282) — the KEYBOARD follows focus, not the mouse: it runs before the
            //    mouse gate below, and only while the map has the keyboard (IsKeyboardCaptured is false — RaylibInputProvider asks
            //    KeyboardFocus.MapHasKeyboard). ⛔ SUPERSEDED: keys read only while the mouse was over the map, whichever panel was focused.
            if (!_input.IsKeyboardCaptured)
            {
                int rawKey;
                while ((rawKey = _input.GetKeyPressed()) != 0)
                {
                    for (int i = _layers.Count - 1; i >= 0; i--)
                    {
                        if (_layers[i].HandleKeyInput((MapKeyboardKey)rawKey))
                        {
                            KeyboardConsumedByTool = true;
                            break;
                        }
                    }
                }
            }

            if (_input.IsMouseCaptured) return;

            Vector2 mouseScreen = _input.MousePosition;
            bool leftPressed = _input.IsMouseButtonPressed(MapMouseButton.Left);
            bool rightPressed = _input.IsMouseButtonPressed(MapMouseButton.Right);
            bool leftDown = _input.IsMouseButtonDown(MapMouseButton.Left);
            bool rightDown = _input.IsMouseButtonDown(MapMouseButton.Right);
            bool leftReleased = _input.IsMouseButtonReleased(MapMouseButton.Left);
            bool rightReleased = _input.IsMouseButtonReleased(MapMouseButton.Right);
            // ⭐ CE-4558 (docs/DESIGN_Map_3D_Mode.md §6ak D-6) — the 3-D pick is cached while the mouse and the camera are still; a press or a release picks afresh,
            //   so a click selects what is under the cursor NOW, not what was there when the mouse stopped
            if ((leftPressed || rightPressed || leftReleased || rightReleased) && Camera is Fdp.Toolkit.Vis3D.MapCamera3D camera3D) camera3D.InvalidatePicks();
            Vector2 mouseWorld = Camera.ScreenToWorld(mouseScreen);

            Vector2 delta = _input.MouseDelta;
            Vector2 deltaWorld = Camera.ScreenDeltaToWorld(delta);   // ⭐ CE-1033 S1 — the camera knows its own scale (2-D: /Zoom)

            bool consumed = false;
            Vector2? dragWorld = null;

            // Track right-button drags so that pan-then-release does not fire a click.
            if (rightDown && delta.LengthSquared() > RightDragThresholdSq)
                _rightButtonDragged = true;

            // Save right-drag state before reset so 3.5 can check it correctly.
            bool wasRightDragged = _rightButtonDragged;

            // 1. Hover and drag to layers (informational; no consume semantics for hover).
            for (int i = _layers.Count - 1; i >= 0; i--)
            {
                var layer = _layers[i];
                if (!IsLayerVisible(layer)) continue;
                layer.HandleHover(mouseWorld);
                if ((leftDown || rightDown) && delta.LengthSquared() > 0f)
                {
                    // ⭐ CE-1033 S2 (P2) — a drag follows the terrain under the cursor, never an entity (2-D: the same point).
                    dragWorld ??= Camera.ScreenToWorldForDrag(mouseScreen);
                    if (layer.HandleDrag(dragWorld.Value, deltaWorld))
                        consumed = true;
                }
            }

            // Reset right-drag flag unconditionally so it never leaks across frames.
            if (rightReleased)
                _rightButtonDragged = false;

            // 2. Camera Priority
            if (!consumed)
            {
                if (Camera.HandleInput(_input)) consumed = true;
            }

            // 3. Layer Priority (Reverse) -- press events only.
            if (!consumed)
            {
                for (int i = _layers.Count - 1; i >= 0; i--)
                {
                    var layer = _layers[i];
                    if (!IsLayerVisible(layer)) continue;

                    if (leftPressed)
                    {
                        if (layer.HandleInput(mouseWorld, MapMouseButton.Left, true)) return;
                    }
                    if (rightPressed)
                    {
                        if (layer.HandleInput(mouseWorld, MapMouseButton.Right, true)) return;
                    }
                }
            }

            // 3.5. Layer release routing (for interaction commit/cancel).
            if (leftReleased || (rightReleased && !wasRightDragged))
            {
                for (int i = _layers.Count - 1; i >= 0; i--)
                {
                    var layer = _layers[i];
                    if (!IsLayerVisible(layer)) continue;

                    if (leftReleased)
                    {
                        if (layer.HandleInput(mouseWorld, MapMouseButton.Left, false)) break;
                    }
                    if (rightReleased && !wasRightDragged)
                    {
                        if (layer.HandleInput(mouseWorld, MapMouseButton.Right, false)) break;
                    }
                }
            }
        }

        // Virtual for testing
        protected virtual Vector2 GetMousePosition() => _input.MousePosition;
        protected virtual float GetFrameTime() => Raylib.GetFrameTime();
        protected virtual bool IsMouseButtonPressed(MapMouseButton button) => _input.IsMouseButtonPressed(button);
        protected virtual bool IsMouseButtonDown(MapMouseButton button) => _input.IsMouseButtonDown(button);
        protected virtual Vector2 GetMouseDelta() => _input.MouseDelta;
        protected virtual bool IsMouseCaptured() => _input.IsMouseCaptured;
    }
}
