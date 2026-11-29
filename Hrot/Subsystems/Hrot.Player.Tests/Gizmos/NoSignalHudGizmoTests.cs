using System;
using System.Linq;
using System.Numerics;
using System.Reflection;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Behavior.Possession;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Diagnostics.Gizmos.Systems;
using Fdp.Toolkit.Replication.Components;
using Hrot.AI.Behaviors.Devices;
using Xunit;

namespace Hrot.Player.Tests.Gizmos
{
    /// <summary>
    /// ⭐ CE-4737 (training stations §19 TST-16, mockup <c>devices-hud-nosignal.svg</c> panels 20–21) — the NO SIGNAL banner through the production gizmo path
    /// (<see cref="StatelessGizmoRegistry"/> + <see cref="StatelessGizmoSystem"/>): drawn inside the device's HUD run while its replica is not heard — the box at
    /// the mockup's place and size, <c>NO SIGNAL</c> in amber, <c>replica &lt;id&gt;</c>; nothing once the replica is heard, for an un-operated device, on a node
    /// without the brain's authority, or for a device with no binding; 0 B per steady frame. 🔴 Red-proof: <c>IsEntityVisible</c> ignoring <c>NoSignal</c> ⇒ panel
    /// 21 draws a banner ⇒ red.
    /// </summary>
    public sealed class NoSignalHudGizmoTests : IDisposable
    {
        private const int NetId = 4646;
        private const float K = NoSignalHudGizmo.K;
        private readonly EntityRepository _w = new();
        private readonly DebugPrimitiveBuffer _buf = new(1024);
        private readonly StatelessGizmoSystem _sys;
        private readonly Entity _d;

        public NoSignalHudGizmoTests()
        {
            _w.RegisterComponent<BehaviorState>();
            _w.RegisterComponent<DeviceInfo>();
            _w.RegisterComponent<PossessedBy>();
            _w.RegisterComponent<NetworkIdentity>();
            _w.RegisterComponent<DeviceInputBinding>();
            var registry = new StatelessGizmoRegistry();
            var attr = typeof(NoSignalHudGizmo).GetCustomAttribute<GizmoProjectorAttribute>()!;
            registry.Register(new NoSignalHudGizmo(), attr.RequiredComponents);
            _sys = new StatelessGizmoSystem(registry, _buf);
            _d = _w.CreateEntity();
            _w.AddComponent(_d, new BehaviorState());
            _w.SetAuthority<BehaviorState>(_d, true);
            _w.AddComponent(_d, new DeviceInfo { DeviceType = 643 });
            _w.AddComponent(_d, new NetworkIdentity { Value = NetId });
            _w.AddComponent(_d, new PossessedBy { StationNodeId = (StationId)5, Mode = PossessionMode.Operated, Epoch = 1 });
            _w.AddComponent(_d, new DeviceInputBinding { ReplicaId = new Fdp.Core.FixedString32("R-0417"), Signal = 0 });
        }

        public void Dispose() => _w.Dispose();

        private DebugPrimitive[] Frame()
        {
            _buf.EndFrame(0f);
            _sys.Execute(_w, 0f);
            var frame = _buf.GetFrame();
            for (int i = 0; i < frame.Length; i++)
                if (HudScopes.IsScope(in frame[i]))
                {
                    Assert.Equal(NetId, frame[i].HudScopeSource);
                    return frame.Slice(i + 1, frame[i].HudScopeCount).ToArray();
                }
            Assert.Equal(0, frame.Length);
            return Array.Empty<DebugPrimitive>();
        }

        private static DebugPrimitive TextOf(DebugPrimitive[] run, string text)
            => run.Single(p => p.Shape == DebugPrimitiveShape.Text && p.TextContent.ToString() == text);

        /// <summary>Panel 20 — the banner: the box (240 × 46 at top centre, y 22, an amber rim), NO SIGNAL bold amber at its baseline, the replica line.</summary>
        [Fact]
        public void CE4737_Panel20_TheReplicaIsSilent_TheBannerAtTheMockupsPlace()
        {
            var attr = typeof(NoSignalHudGizmo).GetCustomAttribute<GizmoProjectorAttribute>()!;
            Assert.True(attr.Hud);
            var run = Frame();
            var box = run.Single(p => p.Shape == DebugPrimitiveShape.Box2D);
            Assert.Equal(320f * K, box.BoxCenterX, 1); Assert.Equal((22f + 23f) * K, box.BoxCenterY, 1);
            Assert.Equal(NoSignalHudGizmo.Amber, box.Color);
            var title = TextOf(run, "NO SIGNAL");
            Assert.Equal(NoSignalHudGizmo.Amber, title.Color);
            Assert.Equal((22f + 21f) * K, title.TextY, 1);
            Assert.Equal(NoSignalHudGizmo.Line, TextOf(run, "replica R-0417").Color);
            foreach (var p in run) { Assert.Equal(DebugTraceLayers.DeviceHud, p.DebugLayer); Assert.Equal(CoordinateSpace.ViewCanvas, p.Space); }
        }

        /// <summary>Panel 21 — the replica heard again ⇒ no banner; also none for an un-operated device, without the brain's authority, or with no binding.</summary>
        [Fact]
        public void CE4737_Panel21_TheReplicaHeard_NotOperated_NoAuthority_NoBinding_DrawNothing()
        {
            Assert.NotEmpty(Frame());
            _w.SetComponent(_d, new DeviceInputBinding { ReplicaId = new Fdp.Core.FixedString32("R-0417"), Signal = 1, Heard = 1, Source = DeviceInputSource.Replica });
            Assert.Empty(Frame());
            _w.SetComponent(_d, new DeviceInputBinding { ReplicaId = new Fdp.Core.FixedString32("R-0417"), Signal = 0 });
            _w.SetAuthority<BehaviorState>(_d, false);
            Assert.Empty(Frame());
            _w.SetAuthority<BehaviorState>(_d, true);
            _w.SetComponent(_d, new PossessedBy { StationNodeId = (StationId)5, Mode = PossessionMode.Fps, Epoch = 2 });
            Assert.Empty(Frame());
            _w.SetComponent(_d, new PossessedBy { StationNodeId = (StationId)5, Mode = PossessionMode.Operated, Epoch = 3 });
            _w.RemoveComponent<DeviceInputBinding>(_d);
            Assert.Empty(Frame());
        }

        /// <summary>0 B per steady frame (the replica line built once per id).</summary>
        [Fact]
        public void CE4737_ASteadyFrame_AllocatesNothing()
        {
            Frame(); Frame();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 20; i++) { _buf.EndFrame(0f); _sys.Execute(_w, 0f); }
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }
    }
}
