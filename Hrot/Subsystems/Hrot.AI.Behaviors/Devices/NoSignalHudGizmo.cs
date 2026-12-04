using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Behavior.Possession;
using Fdp.Toolkit.Diagnostics.Gizmos;
// the gizmo primitive's string (GizmoMap.Contracts), not Fdp.Core's
using HudText = Fdp.Toolkit.Diagnostics.Gizmos.FixedString32;

namespace Hrot.AI.Behaviors.Devices
{
    /// <summary>
    /// ⭐ CE-4737 (docs/designs/training/DESIGN_Training_Stations_And_Equipment.md §19 TST-16, mockup <c>docs/designs/devices/mockups/devices-hud-nosignal.svg</c>
    /// panels 20–21) — the NO SIGNAL banner of EVERY replica-served device: ONE stateless projector on the BRAIN (as every device HUD), run inside the device's
    /// <c>HudScope</c> beside its own HUD, drawn while its <see cref="DeviceInputBinding"/> says the replica is not heard. A device without a replica has no binding
    /// and never a banner; a HUD click (a Virtual source) never clears it — only a Replica or Tracker source does (<see cref="DeviceInputMerge.Heard(Entity, double, double, out DeviceInputSource, out bool)"/>).
    /// <para>The mockup's numbers (a 640 × 360 frame) × <see cref="K"/>: a 240 × 46 box at top centre, y 22, black 70 % with an amber rim; <c>NO SIGNAL</c> bold 17
    /// amber; <c>replica &lt;id&gt;</c> 10.5 light grey. ⭐ 0 B per steady frame: the replica line is built once per id and kept.</para>
    /// </summary>
    [GizmoProjector(typeof(DeviceInfo), typeof(PossessedBy), typeof(DeviceInputBinding), Hud = true)]
    public sealed class NoSignalHudGizmo : IStatelessGizmo, IGizmoVisibilityPolicy
    {
        public const float MockupWidth = 640f;
        /// <summary>Mockup pixels → canvas pixels.</summary>
        public const float K = ViewCanvas.Width / MockupWidth;
        /// <summary>The box (mockup px).</summary>
        public const float BoxWidth = 240f, BoxHeight = 46f, BoxTop = 22f;

        public static readonly Rgba32 Amber = new(242, 192, 51), Line = new(232, 232, 238);
        private static readonly Rgba32 Fill = new(0, 0, 0, 178);
        private const byte L = DebugTraceLayers.DeviceHud;
        private static readonly HudText Title = new("NO SIGNAL");

        private Fdp.Core.FixedString32 _id;
        private HudText _line;
        private bool _set;

        public bool IsGloballyEnabled(ISimulationView view) => true;

        /// <summary>Operated, this node runs its brain (the device HUD rule, R7-3), and its replica is not heard.</summary>
        public bool IsEntityVisible(ISimulationView view, Entity entity)
        {
            if (view is not EntityRepository w) return false;
            if (w.GetComponentRO<PossessedBy>(entity).Mode != PossessionMode.Operated) return false;
            if (!w.IsComponentTypeRegistered<BehaviorState>() || !w.HasComponent<BehaviorState>(entity) || !w.HasAuthority<BehaviorState>(entity)) return false;
            if (Fdp.Toolkit.Malfunctions.DeviceMalfunctions.PowerLost(w, entity)) return false;   // ⭐ CE-2506 — a dead device draws nothing, not even this banner
            return w.GetComponentRO<DeviceInputBinding>(entity).NoSignal;
        }

        public void Draw(ISimulationView view, Entity entity, IDebugDrawBuilder draw)
        {
            var w = (EntityRepository)view;
            ref readonly var b = ref w.GetComponentRO<DeviceInputBinding>(entity);
            if (!_set || !_id.Equals(b.ReplicaId)) { _id = b.ReplicaId; _line = new HudText("replica " + b.ReplicaId.ToString()); _set = true; }   // once per id
            float cx = MockupWidth / 2f;
            var at = new Vector2((cx - BoxWidth / 2f) * K, BoxTop * K);
            var size = new Vector2(BoxWidth * K, BoxHeight * K);
            draw.EmitRaw(ViewCanvas.Rect(at, size, Fill, Amber, 2f * K, L));
            draw.EmitRaw(ViewCanvas.Text(cx * K, (BoxTop + 21f) * K, Title, Amber, 17f * K, L, ViewCanvasAlign.Centre, GizmoTextStyle.HaloBold));
            draw.EmitRaw(ViewCanvas.Text(cx * K, (BoxTop + 38f) * K, _line, Line, 10.5f * K, L, ViewCanvasAlign.Centre));
        }
    }
}
