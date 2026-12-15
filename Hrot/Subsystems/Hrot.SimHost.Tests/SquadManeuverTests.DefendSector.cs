using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Hrot.AI.Behaviors.Brains;
using Hrot.Map.Definitions.Behavior;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>⭐ <c>CE-2585</c> (ui's CE-4979 / CE-4981; R-4397 "Defend area … accepting your leans") — a Defend order's own sector and NoFire areas.</summary>
    public partial class SquadManeuverTests
    {
        private static EngagementArea AreaOf(Squad s) => s.Repo.HasComponent<EngagementArea>(s.Commander) ? s.Repo.GetComponentRO<EngagementArea>(s.Commander) : default;

        /// <summary>
        /// ⭐⭐ <c>CE-2585</c> (CE-4979 / CE-4981) — a SquadDefend order that names its sector (Left ≠ Right, a range) and a NoFire area gives the squad's
        /// commander that arc and that area, as the order's (Superior): the posts then face it (DA-36) and no round ends in the area (DA-L). ⛔ Was:
        /// "accepted — unused at this echelon" (R-8300). 🔴 Red-proof: <c>GiveSector</c> not called at the play's start ⇒ no arc ⇒ red.
        /// </summary>
        [Fact]
        public void CE2585_ASquadDefendWithASector_GivesItsCommanderTheArcAndTheNoFireAreas()
        {
            var s = new Squad(members: 2);
            s.Order("{\"Position\":[6,20,0],\"SearchRadius\":25,\"Left\":330,\"Right\":30,\"MaxRange\":200,\"NoFire\":[77]}", BehaviorNames.SquadDefend);
            s.Tick(); s.Tick(); s.Tick(); s.Tick();
            var a = AreaOf(s);
            Assert.Equal((1, 330f, 30f, 200f), (a.ArcSet, (float)a.LeftBearing, (float)a.RightBearing, a.MaxRange));
            Assert.Equal(new Vector3(6, 20, 0), (Vector3)a.ArcOrigin);
            Assert.Equal(BehaviorOrigin.Superior, a.SetBy);
            Assert.Equal(1, a.NoFire.Count);
            Assert.Equal(77, a.NoFire.Items[0]);
        }

        /// <summary>
        /// ⭐ <c>CE-2585</c> — an order with NO sector (Left = Right, no NoFire — what a platoon sends its squads, DA-52) changes nothing on the
        /// commander: the sector it already has stays. A NoFire area alone is given without an arc. 🔴 Red-proof: publish on every order ⇒ the
        /// operator's arc is replaced ⇒ red.
        /// </summary>
        [Fact]
        public void CE2585_ASquadDefendWithoutASector_LeavesTheCommandersSector_ANoFireAloneComesWithoutAnArc()
        {
            var s = new Squad(members: 2);
            s.Repo.Bus.Publish(new SetEngagementAreaEvent { Entity = s.Commander, Origin = BehaviorOrigin.Operator, ArcSet = 1, ArcOrigin = Vector3.Zero,
                                                           LeftBearing = 90f, RightBearing = 120f });
            s.Order("{\"Position\":[6,20,0],\"SearchRadius\":25}", BehaviorNames.SquadDefend);
            s.Tick(); s.Tick(); s.Tick(); s.Tick();
            var a = AreaOf(s);
            Assert.Equal((1, 90f, 120f), (a.ArcSet, (float)a.LeftBearing, (float)a.RightBearing));
            Assert.Equal(BehaviorOrigin.Operator, a.SetBy);

            var n = new Squad(members: 2);
            n.Order("{\"Position\":[6,20,0],\"SearchRadius\":25,\"NoFire\":[55,56]}", BehaviorNames.SquadDefend);
            n.Tick(); n.Tick(); n.Tick(); n.Tick();
            var b = AreaOf(n);
            Assert.Equal((0, 2), (b.ArcSet, b.NoFire.Count));
            Assert.Equal((55, 56), (b.NoFire.Items[0], b.NoFire.Items[1]));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2585</c> (CE-4981) — the platoon's NoFire areas reach EVERY squad: the line squads with their split of the arc, the reserve (no
        /// arc of its own) with the NoFire alone — never a withdrawn sector that drops them. 🔴 Red-proof: the reserve's branch withdrawing as before ⇒ red.
        /// </summary>
        [Fact]
        public void CE2585_ThePlatoonsNoFireAreas_ReachEverySquad_TheReserveIncluded()
        {
            var p = new Platoon(squads: 3);
            p.S.Order("{\"Position\":[0,0,0],\"Left\":330,\"Right\":30,\"MaxRange\":150,\"NoFire\":[91]}", BehaviorNames.PlatoonDefend);
            p.Ticks(6);
            var a = SectorOf(p, p.Alpha);
            var c = SectorOf(p, p.Charlie);
            Assert.Equal((1, 1, 91), (a.ArcSet, a.NoFire.Count, a.NoFire.Items[0]));   // a line squad: its split and the NoFire
            Assert.Equal((0, 1, 91), (c.ArcSet, c.NoFire.Count, c.NoFire.Items[0]));   // the reserve: the NoFire alone
        }
    }
}
