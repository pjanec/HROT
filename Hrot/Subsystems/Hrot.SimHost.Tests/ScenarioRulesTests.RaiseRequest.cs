using System;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.ScenarioRules;
using Fdp.Toolkit.ScenarioRules.Actions;
using Fdp.Toolkit.Squad.Command;
using Xunit;

namespace Hrot.SimHost.Tests
{
    public sealed partial class ScenarioRulesTests
    {
        /// <summary>Runs the world with the staff inbox behind it (the node's own fold), for <paramref name="ticks"/> half-second ticks.</summary>
        private static void RunWithInbox(ObjWorld w, StaffInboxSystem inbox, int ticks)
        {
            for (int i = 0; i < ticks; i++) { w.Tick(); inbox.Execute(w.Repo, 0.5f); }
        }

        private static string Raise(ObjWorld w, Entity hq, string kind, Entity at, int count)
            => Step("RaiseRequest", $"{{\"to\":{w.Net(hq)},\"kind\":\"{kind}\",\"at\":{w.Net(at)},\"count\":{count}}}");

        /// <summary>
        /// ⭐ <c>CE-13314</c> (Urban Incident §21.3) — a Trigger's <c>RaiseRequest</c> puts a request in the HQ's picture, at the marker, though the Trigger is not the
        /// HQ's subordinate: Casevac ×4 and Police. 🔴 Red-proof (compiles): the report published to the trigger itself instead of <c>to</c> ⇒ nothing in the HQ's picture.
        /// </summary>
        [Theory]
        [InlineData("Casevac", RequestKind.Casevac, 4)]
        [InlineData("police", RequestKind.Police, 1)]
        public void CE13314_ARaisedCall_LandsInTheHqsPicture_AtTheMarker(string name, RequestKind kind, int count)
        {
            var w = new ObjWorld();
            if (!w.Repo.Bus.IsRegisteredManaged<SquadReportNotification>()) w.Repo.Bus.RegisterManaged<SquadReportNotification>();
            var hq = w.Man(new Vector3(500f, 500f, 0f), ForceId.Friend);
            var blast = w.Man(new Vector3(120f, 340f, 0f), ForceId.Neutral);
            var src = Cond(w);
            var t = Fire(w, src, Do(Raise(w, hq, name, blast, count)));
            Flip(w, src, true);
            RunWithInbox(w, new StaffInboxSystem(), 6);

            Assert.Equal(TriggerState.Done, Phase(w, t));
            var picture = w.Repo.GetComponentRO<CommandPicture>(hq);
            Assert.Equal(1, picture.Requests.Count);
            var request = picture.Requests.Items[0];
            Assert.Equal((kind, new Vector3(120f, 340f, 0f)), (request.Kind, request.At));
            // the picture keeps no head count for a Casevac: it is on the report the HQ's node logged
            var seen = Assert.Single(SquadReportLog.For(w.Repo).Recent(10));
            Assert.Equal((t, hq, (byte)count), (seen.FromUnit, seen.ToUnit, seen.Report.Count));
        }

        /// <summary>⭐ <c>CE-13314</c> — an unknown kind, no kind, a number for a kind or a negative count is refused at ASSIGNMENT. 🔴 Red-proof (compiles): the
        /// check accepting any name ⇒ "Bogus" passes.</summary>
        [Fact]
        public void CE13314_AnUnknownRequestKind_IsRefusedAtAssignment()
        {
            var ex = Assert.Throws<ActionListException>(() => ActionList.Validate(Do(Step("RaiseRequest", "{\"to\":5,\"kind\":\"Bogus\"}"))));
            Assert.Contains("kind 'Bogus' is not a request", ex.Message);
            foreach (var args in new[] { "{\"to\":5}", "{\"to\":5,\"kind\":\"NoRequest\"}", "{\"to\":5,\"kind\":\"9\"}", "{\"to\":5,\"kind\":\"Police\",\"count\":-1}" })
                Assert.Throws<ActionListException>(() => ActionList.Validate(Do(Step("RaiseRequest", args))));
            ActionList.Validate(Do(Step("RaiseRequest", "{\"to\":5,\"kind\":\"fireservice\",\"count\":2,\"wia\":3,\"kia\":1}")));
        }

        /// <summary>⭐ <c>CE-13314</c> — <see cref="ReportInjection.Inject"/> still addresses the unit's superior and <see cref="ReportInjection.InjectTo"/> the given
        /// unit, both marked synthetic. 🔴 Red-proof (compiles): <c>Inject</c> passing the unit itself to <c>InjectTo</c> ⇒ the superior never gets it.</summary>
        [Fact]
        public void CE13314_Inject_ReachesTheSuperior_InjectTo_TheAddresseeItIsGiven()
        {
            var w = new ObjWorld();
            if (!w.Repo.Bus.IsRegisteredManaged<SquadReportNotification>()) w.Repo.Bus.RegisterManaged<SquadReportNotification>();
            var chief = w.Man(Vector3.Zero, ForceId.Friend);
            var other = w.Man(Vector3.Zero, ForceId.Friend);
            var man = w.Man(Vector3.Zero, ForceId.Friend);
            w.Repo.AddComponent(man, new Fdp.Core.CommandHierarchy.UnitSubordinate { Commander = chief });
            var report = new CommandReport { Kind = ReportKind.Request, Subtype = (byte)RequestKind.Police };

            Assert.Null(ReportInjection.Inject(w.Repo, man, report));
            Assert.Null(ReportInjection.InjectTo(w.Repo, man, other, report));
            Assert.NotNull(ReportInjection.InjectTo(w.Repo, man, Entity.Null, report));
            w.Repo.Bus.SwapBuffers();
            var sent = w.Repo.ReadManagedEvents<SquadReportNotification>().ToArray();
            Assert.Equal(new[] { chief, other }, sent.Select(n => n.ToUnit));
            Assert.All(sent, n => Assert.Equal((man, (byte)1), (n.FromUnit, n.Report.Synthetic)));
        }
    }
}
