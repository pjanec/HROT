using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Behavior.Possession;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Malfunctions;
// the gizmo primitive's string (GizmoMap.Contracts), not Fdp.Core's
using HudText = Fdp.Toolkit.Diagnostics.Gizmos.FixedString32;

namespace Hrot.AI.Behaviors.Devices
{
    /// <summary>
    /// ⭐ CE-2506 (docs/designs/malfunctions/DESIGN_Malfunctions.md §5a, mockup <c>docs/designs/malfunctions/mockups/malfunctions-device.svg</c> D1) — a device whose VIDEO is lost
    /// (<c>device.video-loss</c>): ONE stateless projector for every device type, on the BRAIN (as every device HUD), drawing a black frame over the whole view and the
    /// NO SIGNAL banner's box with <c>NO VIDEO</c>. The device's own HUD is hidden meanwhile (<see cref="DeviceHuds.IsVisible"/>); a power loss hides this too (the device is dark).
    /// <para>The box is <see cref="NoSignalHudGizmo"/>'s (240 × 46 mockup px at top centre, y 22, black 70 % with an amber rim). 0 B per frame.</para>
    /// </summary>
    [GizmoProjector(typeof(DeviceInfo), typeof(PossessedBy), typeof(Malfunctions), Hud = true)]
    public sealed class DeviceVideoLossHudGizmo : IStatelessGizmo, IGizmoVisibilityPolicy
    {
        private const float K = NoSignalHudGizmo.K, W = NoSignalHudGizmo.MockupWidth;
        private static readonly Rgba32 Black = new(0, 0, 0), Fill = new(0, 0, 0, 178), Clear = new(0, 0, 0, 0);
        private const byte L = DebugTraceLayers.DeviceHud;
        public static readonly HudText Title = new("NO VIDEO");

        public bool IsGloballyEnabled(ISimulationView view) => true;

        /// <summary>Operated, this node runs its brain (the device HUD rule, R7-3), and its video is lost while it has power.</summary>
        public bool IsEntityVisible(ISimulationView view, Entity entity)
        {
            if (view is not EntityRepository w) return false;
            if (w.GetComponentRO<PossessedBy>(entity).Mode != PossessionMode.Operated) return false;
            if (!w.IsComponentTypeRegistered<BehaviorState>() || !w.HasComponent<BehaviorState>(entity) || !w.HasAuthority<BehaviorState>(entity)) return false;
            return DeviceMalfunctions.VideoLost(w, entity);
        }

        public void Draw(ISimulationView view, Entity entity, IDebugDrawBuilder draw)
        {
            draw.EmitRaw(ViewCanvas.Rect(Vector2.Zero, new Vector2(ViewCanvas.Width, ViewCanvas.Height), Black, Clear, 0f, L));
            float cx = W / 2f;
            var at = new Vector2((cx - NoSignalHudGizmo.BoxWidth / 2f) * K, NoSignalHudGizmo.BoxTop * K);
            draw.EmitRaw(ViewCanvas.Rect(at, new Vector2(NoSignalHudGizmo.BoxWidth * K, NoSignalHudGizmo.BoxHeight * K), Fill, NoSignalHudGizmo.Amber, 2f * K, L));
            draw.EmitRaw(ViewCanvas.Text(cx * K, (NoSignalHudGizmo.BoxTop + 29f) * K, Title, NoSignalHudGizmo.Amber, 17f * K, L, ViewCanvasAlign.Centre, GizmoTextStyle.HaloBold));
        }
    }
}
