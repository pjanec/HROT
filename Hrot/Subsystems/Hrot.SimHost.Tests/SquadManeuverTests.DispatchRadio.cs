using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Squad.Command;
using Hrot.AI.Behaviors.Brains;
using Hrot.Map.Definitions.Behavior;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>⭐⭐ <c>CE-13499</c> (docs/designs/city-life/DESIGN_Dispatch_Radio.md) — what an incident HQ and its units say on the radio, read from the log every node keeps.</summary>
    public partial class SquadManeuverTests
    {
        private static List<(double At, string Line, CommandReport Report)> Radio(Platoon p)
            => (SquadReportLog.Peek(p.S.Repo)?.Recent(SquadReportLog.Capacity) ?? Array.Empty<SquadReportLogEntry>()).Reverse()
                .Where(e => DispatchRadio.IsRadio(e.Report.Kind)).Select(e => (e.Report.ObservedAt.Seconds, DispatchRadio.Line(e.Report)!, e.Report)).ToList();

        /// <summary>Sim time passes in short steps, so that the channel is asked often.</summary>
        private static void Listen(Platoon p, double seconds) { for (double t = 0; t < seconds; t += 0.5) { p.S.Pause(0.5); p.Ticks(1); } }

        /// <summary>
        /// ⭐⭐ One call, one patrol: the call · Control sends Patrol 1 · its answer 1–2 s after that line ended · on scene · clear, each once, in this order, never two at once. The inbox only
        /// logs them. 🔴 Red-proofs (compiling): the channel never taken ⇒ lines overlap · the answer after the other lines ⇒ out of order · radio lines folded ⇒ their verdict is another.
        /// </summary>
        [Fact]
        public void CE13499_OneCall_IsHeardFromTheCallToClear()
        {
            var p = Headquarters();
            EmergencyTypes(p);
            var (_, car) = Responder(p, CallPoliceCar, new Vector3(0f, 300f, 0f));
            Ask(p, RequestKind.Theft, Blast);
            Listen(p, 30);
            Assert.Equal(new[] { "Call to Control: a theft.", "Control to Patrol 1: respond, a theft.", "Patrol 1 to Control: copy, en route." }, Radio(p).Select(r => r.Line));
            Running(p, car, BehaviorNames.EmergencyRun);
            Drive(p, car, RunTo(p, car).Stand);
            double there = CommandPictureOps.Now(p.S.Repo).Seconds;
            Listen(p, 6);
            var arrived = Assert.Single(Radio(p), r => r.Line == "Patrol 1 to Control: on scene.");
            Assert.InRange(arrived.At - there, 0.0, 5.0);
            p.S.Repo.SetComponent(car, new Fdp.Toolkit.Behavior.Components.BehaviorState { Origin = Fdp.Toolkit.Behavior.Components.BehaviorOrigin.Superior });
            Listen(p, 60);
            var all = Radio(p);
            Assert.Equal(("Patrol 1 to Control: clear.", 5), (all.Last().Line, all.Count));
            double answer = all[2].At - (all[1].At + DispatchRadio.SecondsOf(all[1].Report.Kind));
            Assert.InRange(answer, 1.0, 2.0);
            NeverTwoAtOnce(all);
            Assert.All(SquadReportLog.Peek(p.S.Repo)!.Recent(SquadReportLog.Capacity).Where(e => DispatchRadio.IsRadio(e.Report.Kind)), e => Assert.Equal("radio", e.Verdict));
        }

        private static void NeverTwoAtOnce(List<(double At, string Line, CommandReport Report)> all)
        {
            for (int i = 1; i < all.Count; i++)
                Assert.True(all[i].At >= all[i - 1].At + DispatchRadio.SecondsOf(all[i - 1].Report.Kind), $"'{all[i].Line}' at {all[i].At:0.00} while '{all[i - 1].Line}' was on air");
        }

        /// <summary>
        /// ⭐ Nobody was reported hurt at an accident; the crew that came first finds a man hurt and asks for an ambulance, once, and one is sent: "Ambulance 1". Nobody hurt ⇒ it asks for nothing.
        /// 🔴 Red-proofs (compiling): <c>ReportHurt</c> never called ⇒ no ambulance · the incident not held open while the request lands ⇒ a second call · the answer last in the order ⇒ somebody speaks between.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CE13499_TheCrewThatFindsSomebodyHurt_AsksForAnAmbulance(bool hurt)
        {
            var p = Headquarters();
            EmergencyTypes(p);
            var repo = p.S.Repo;
            var (_, police) = Responder(p, CallPoliceCar, new Vector3(0f, 300f, 0f));
            var (_, ambulance) = Responder(p, CallAmbulance, new Vector3(0f, 500f, 0f));
            var driver = repo.CreateEntity();
            repo.AddComponent(driver, new SimTransform { Position = Blast + new Vector3(5f, 0f, 0f), Rotation = Quaternion.Identity });
            repo.AddComponent(driver, new Fdp.Toolkit.Combat.Components.Health { Current = hurt ? 20f : 100f, Max = 100f });
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.InjuryThresholds>()) repo.RegisterComponent<Fdp.Toolkit.Combat.Components.InjuryThresholds>();
            repo.AddComponent(driver, new Fdp.Toolkit.Combat.Components.InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f });
            repo.AddComponent(driver, new Fdp.Toolkit.Behavior.Components.BehaviorState());
            Ask(p, RequestKind.TrafficAccident, Blast);
            SceneTimesOut(p);
            Listen(p, 20);
            Assert.DoesNotContain(Radio(p), r => r.Line.Contains("Ambulance"));
            Running(p, police, BehaviorNames.EmergencyRun);
            Drive(p, police, RunTo(p, police).Stand);
            Listen(p, 40);
            var lines = Radio(p).Select(r => r.Line).ToList();
            Assert.Equal(hurt ? 1 : 0, (int)EmergencyDispatch.HurtHeNoticed(repo, police, Blast, IncidentScene.HurtSightM));
            Assert.True((hurt ? 1 : 0) == lines.Count(l => l == "Patrol 1 to Control: requesting an ambulance."), string.Join(" / ", Radio(p).Select(r => $"{r.At:0.0} {r.Line}")) + $" state {Incident(p).State} wia {Incident(p).Wia} asked {Incident(p).HelpAsked} by {Incident(p).AmbulanceAskedBy} units {Incident(p).UnitCount} log {string.Join(",", SquadReportLog.Peek(repo)!.Recent(40).Select(e => e.Report.Kind + ":" + e.Report.Subtype + ":" + e.Verdict))}");
            Assert.Equal(hurt ? 1 : 0, lines.Count(l => l == "Control to Ambulance 1: respond, a traffic accident."));
            Assert.Equal(hurt, p.OrdersTo(ambulance, BehaviorNames.EmergencyRun) > 0);
            Assert.Equal(1, lines.Count(l => l.StartsWith("Call to Control")));   // ⭐ its request joins the accident, which has not closed meanwhile
            for (int i = 0; i < lines.Count; i++) if (lines[i].Contains("respond")) Assert.EndsWith("copy, en route.", lines[i + 1]);   // who is sent answers before anybody else speaks
            NeverTwoAtOnce(Radio(p));
        }

        /// <summary>⭐ DR-5 — a car its author named "Patrol 2" is called so, and the one beside it takes the free number; a name that only begins so is no callsign.</summary>
        [Theory]
        [InlineData("Patrol 2", 2)]
        [InlineData("patrol 12", 12)]
        [InlineData("Patrol", 0)]
        [InlineData("Patrol 2 #1", 0)]
        [InlineData("Police station strike 2 #1", 0)]
        [InlineData("Patrol 999", 0)]
        public void CE13499_ANumberInTheName_IsTheCallsigns(string name, int number) => Assert.Equal(number, DispatchRadio.NumberInName(name, RadioCall.Patrol));

        /// <summary>⭐ R-2084 — a steady tick of the radio (units on the way, nothing to say) allocates nothing. 🔴 Red-proof: an allocation in <c>Note</c>.</summary>
        [Fact]
        public void CE13499_ASilentTick_AllocatesNothing()
        {
            var p = Headquarters();
            EmergencyTypes(p);
            Responder(p, CallPoliceCar, new Vector3(0f, 300f, 0f));
            Responder(p, CallAmbulance, new Vector3(0f, 500f, 0f));
            Ask(p, RequestKind.Police, Blast);
            SceneTimesOut(p);
            Listen(p, 30);
            ref var book = ref p.S.Repo.GetComponentRW<IncidentBook>(p.S.Commander);
            var now = (SimInstant)(CommandPictureOps.Now(p.S.Repo).Seconds + 10.0);
            for (int i = 0; i < 5; i++) IncidentRadio.Tick(ref book, p.S.Commander, p.S.Repo, now, 60f);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 20; i++) IncidentRadio.Tick(ref book, p.S.Commander, p.S.Repo, now, 60f);
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }
    }
}
