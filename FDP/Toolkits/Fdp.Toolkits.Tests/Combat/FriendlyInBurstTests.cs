using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Perception;
using Fdp.Toolkit.Scenario;
using Xunit;

namespace Fdp.Toolkit.Combat.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-2524</c> (CE-4866) — the danger-close / collateral test counts only BODIES (<see cref="PhysicalPresence.IsHidden"/>, the one rule):
    /// a friendly MAP MARKER (a phase line, a sector — <see cref="MapGraphic"/>) or a macro's instance near the point is no veto; a friendly man there
    /// is. 📐 City battle: a fire mission on the hill's ZU-23 was refused "danger close (friends within 600 m)" by the phase-line marker
    /// 'PL D (river)', 552 m from the point — no man within 1 km. 🔴 Red-proof: drop the IsHidden skip in <c>FriendlyInBurst</c> ⇒ red.
    /// </summary>
    public sealed class FriendlyInBurstTests
    {
        private static EntityRepository World()
        {
            var w = new EntityRepository();
            w.RegisterComponent<EntityInfo>();
            w.RegisterComponent<SimTransform>();
            w.RegisterComponent<Health>();
            w.RegisterComponent<MapGraphic>();
            w.RegisterComponent<MacroExpansionStatus>();
            return w;
        }

        private static Entity At(EntityRepository w, ForceId force, Vector3 at)
        {
            var e = w.CreateEntity();
            w.AddComponent(e, new EntityInfo { ForceId = force });
            w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            return e;
        }

        [Fact]
        public void CE2524_AFriendlyMarkerOrMacroInstanceNearThePoint_IsNoVeto_AFriendlyManIs()
        {
            using var w = World();
            var battery = At(w, ForceId.Friend, new Vector3(-1200f, 0f, 0f));
            var marker = At(w, ForceId.Friend, new Vector3(300f, 460f, 0f));                 // 550 m from the point: a phase line
            w.AddComponent(marker, new MapGraphic());
            var macro = At(w, ForceId.Friend, new Vector3(100f, 0f, 0f));                     // a company macro's anchor
            w.AddComponent(macro, new MacroExpansionStatus { State = MacroExpansionState.Done });
            Assert.False(HiddenTargetThrow.FriendlyInBurst(w, battery, Vector3.Zero, 600f), "a marker / a macro instance is not a body");

            var man = At(w, ForceId.Friend, new Vector3(0f, 500f, 0f));
            w.AddComponent(man, new Health { Current = 100f, Max = 100f });
            Assert.True(HiddenTargetThrow.FriendlyInBurst(w, battery, Vector3.Zero, 600f), "a friendly man within the radius is");

            w.GetComponentRW<Health>(man).Current = 0f;
            Assert.False(HiddenTargetThrow.FriendlyInBurst(w, battery, Vector3.Zero, 600f), "a dead one is not");
        }
    }
}
