using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Squad.Command;
using Xunit;

namespace Fdp.Toolkits.Tests.Squad.Command
{
    /// <summary>⭐ <c>CE-13315</c> (Urban Incident §21.5) — how an emergency request lands in the dispatch HQ's incident picture (the fold). New feature,
    /// no suite before.</summary>
    public sealed class IncidentPictureTests
    {
        private static EntityRepository World()
        {
            var world = new EntityRepository();
            world.RegisterComponent<CommandPicture>();
            world.RegisterComponent<IncidentBook>();
            return world;
        }

        private static void Ask(EntityRepository w, Entity from, Entity hq, RequestKind kind, Vector3 at, double now, byte count = 0, byte wia = 0, byte kia = 0)
            => StaffInboxSystem.Fold(w, from, hq, new CommandReport
            {
                Kind = ReportKind.Request, Subtype = (byte)kind, At = at, Count = count, Wia = wia, Kia = kia, ObservedAt = (SimInstant)now,
            }, (SimInstant)now);

        /// <summary>The first Casevac makes the picture (Called, its point, its counts); a later, lower one keeps the highest counts.
        /// 🔴 Red-proof (compiles): the counts assigned instead of kept at the maximum ⇒ 2 casualties.</summary>
        [Fact]
        public void CE13315_TheFirstCasevac_MakesThePicture_LaterOnesKeepTheHighestCounts()
        {
            using var w = World();
            var caller = w.CreateEntity();
            var hq = w.CreateEntity();
            var blast = new Vector3(100f, 200f, 0f);
            Ask(w, caller, hq, RequestKind.Casevac, blast, 10.0, count: 4, wia: 3, kia: 1);
            var p = w.GetComponentRO<IncidentBook>(hq).Slots[0];
            Assert.Equal((1, IncidentState.Called, blast), ((int)p.Id, p.State, p.Point));
            Assert.Equal((10.0, 10.0), (p.CalledAt.Seconds, p.StateSince.Seconds));
            Assert.Equal((4, 3, 1), ((int)p.Casualties, (int)p.Wia, (int)p.Kia));

            Ask(w, caller, hq, RequestKind.Casevac, blast + new Vector3(20f, 0f, 0f), 20.0, count: 2, wia: 5);
            p = w.GetComponentRO<IncidentBook>(hq).Slots[0];
            Assert.Equal((4, 5, 1), ((int)p.Casualties, (int)p.Wia, (int)p.Kia));
            Assert.Equal(blast + new Vector3(20f, 0f, 0f), p.Point);        // near: the point follows the latest report
            Assert.Equal((IncidentState.Called, 10.0), (p.State, p.CalledAt.Seconds));
        }

        /// <summary>A request farther than the merge distance is another incident's: the first one's point and counts stay. 🔴 Red-proof (compiles): the distance test
        /// dropped from <c>SlotFor</c> ⇒ the point jumps.</summary>
        [Fact]
        public void CE13315_AFarRequest_DoesNotMoveThePoint()
        {
            using var w = World();
            var caller = w.CreateEntity();
            var hq = w.CreateEntity();
            var blast = new Vector3(100f, 200f, 0f);
            Ask(w, caller, hq, RequestKind.Police, blast, 10.0);
            var far = blast + new Vector3(IncidentPictureOps.DefaultMergeMetres + 1f, 0f, 0f);
            Ask(w, caller, hq, RequestKind.Casevac, far, 11.0, count: 6);
            var book = w.GetComponentRO<IncidentBook>(hq);
            Assert.Equal((blast, 0), (book.Slots[0].Point, (int)book.Slots[0].Casualties));
            Assert.Equal((far, 6, 2), (book.Slots[1].Point, (int)book.Slots[1].Casualties, (int)book.Slots[1].Id));
        }

        /// <summary>⭐⭐ <c>CE-13432</c> S2 (§21.5a D-2) — a call of another kind opens its own incident, far away or 50 m off. 🔴 Red-proof (compiles): <c>SlotFor</c>
        /// takes any open slot ⇒ slot 1 stays None.</summary>
        [Theory]
        [InlineData(500f)]
        [InlineData(50f)]
        public void CE13432_S2_ACallElsewhere_OfAnotherKind_OpensSlotOne(float apart)
        {
            using var w = World();
            var caller = w.CreateEntity();
            var hq = w.CreateEntity();
            var fight = new Vector3(100f, 200f, 0f);
            Ask(w, caller, hq, RequestKind.Disturbance, fight, 10.0);
            Ask(w, caller, hq, RequestKind.TrafficAccident, fight + new Vector3(apart, 0f, 0f), 70.0);
            var book = w.GetComponentRO<IncidentBook>(hq);
            Assert.Equal((2, 1, 2), ((int)book.NextId, (int)book.Slots[0].Id, (int)book.Slots[1].Id));
            Assert.Equal((IncidentKind.Disturbance, IncidentKind.TrafficAccident), (book.Slots[0].Kind, book.Slots[1].Kind));
            Assert.Equal(fight, book.Slots[0].Point);
        }

        /// <summary>⭐ <c>CE-13432</c> S2 — a casualty call 50 m from a fight is more help HERE. 🔴 Red-proof (compiles): <c>IsServiceCall</c> false ⇒ a second slot.</summary>
        [Fact]
        public void CE13432_S2_ANearCall_OfACompatibleKind_JoinsTheSlot()
        {
            using var w = World();
            var caller = w.CreateEntity();
            var hq = w.CreateEntity();
            var fight = new Vector3(100f, 200f, 0f);
            Ask(w, caller, hq, RequestKind.Disturbance, fight, 10.0);
            Ask(w, caller, hq, RequestKind.Casevac, fight + new Vector3(50f, 0f, 0f), 11.0, count: 2, wia: 1);
            var book = w.GetComponentRO<IncidentBook>(hq);
            Assert.Equal((1, IncidentState.None, 2), ((int)book.NextId, book.Slots[1].State, (int)book.Slots[0].Casualties));
        }

        /// <summary>⭐⭐ <c>CE-13432</c> S2 (drone's T119 walk) — two fights farther apart than the merge distance are two incidents.</summary>
        [Fact]
        public void CE13432_S2_TwoFightsThreeHundredMetresApart_AreTwoIncidents()
        {
            using var w = World();
            var caller = w.CreateEntity();
            var hq = w.CreateEntity();
            var first = new Vector3(100f, 200f, 0f);
            Ask(w, caller, hq, RequestKind.Disturbance, first, 10.0);
            Ask(w, caller, hq, RequestKind.Disturbance, first + new Vector3(IncidentPictureOps.DefaultMergeMetres + 1f, 0f, 0f), 11.0);
            var book = w.GetComponentRO<IncidentBook>(hq);
            Assert.Equal((2, IncidentState.Called), ((int)book.NextId, book.Slots[1].State));
            Assert.Equal(first, book.Slots[0].Point);
        }

        /// <summary>⭐ <c>CE-13432</c> S2 (D-3) — one incident holds every unit a full roster can send it, and the ones that replaced them. 🔴 Red-proof (compiles):
        /// <c>MaxUnits</c> 8 ⇒ the ninth is dropped.</summary>
        [Fact]
        public void CE13432_S2_OneIncident_HoldsEveryUnitOfAFullRoster_Twice()
        {
            var incident = new IncidentPicture();
            int units = 2 * Fdp.Core.CommandHierarchy.UnitRoster.Capacity;
            for (int unit = 1; unit <= units; unit++) incident.Give(unit);
            for (int unit = 1; unit <= units; unit++) Assert.True(incident.Holds(unit), $"unit {unit}");
        }

        /// <summary>⭐ <c>CE-13432</c> S3 — the officer's own shots phoned in after his animal incident closed are still his: nothing opens. 🔴 Red-proof (compiles): only a
        /// live incident asked ⇒ a second, major incident.</summary>
        [Fact]
        public void CE13432_S3_HisOwnShots_PhonedInAfterTheAnimalIncidentClosed_OpenNothing()
        {
            using var w = World();
            var caller = w.CreateEntity();
            var hq = w.CreateEntity();
            var park = new Vector3(100f, 200f, 0f);
            Ask(w, caller, hq, RequestKind.DangerousAnimal, park, 10.0);
            w.GetComponentRW<IncidentBook>(hq).Slots[0].State = IncidentState.Closed;
            int asked = w.GetComponentRO<CommandPicture>(hq).Requests.Count;
            Ask(w, caller, hq, RequestKind.ShotsFired, park, 60.0);
            Assert.Equal(asked, w.GetComponentRO<CommandPicture>(hq).Requests.Count);   // no police, no armed team for them
            var book = w.GetComponentRO<IncidentBook>(hq);
            Assert.Equal((1, IncidentState.Closed, IncidentState.None), ((int)book.NextId, book.Slots[0].State, book.Slots[1].State));
        }

        /// <summary>A request that is no emergency makes no picture. 🔴 Red-proof (compiles): the kind test dropped ⇒ a picture for a fire support.</summary>
        [Fact]
        public void CE13315_AFireSupportRequest_MakesNoPicture()
        {
            using var w = World();
            var hq = w.CreateEntity();
            Ask(w, w.CreateEntity(), hq, RequestKind.FireSupport, new Vector3(5f, 5f, 0f), 10.0, count: 3);
            Assert.False(w.HasComponent<IncidentBook>(hq));
            Assert.True(w.HasComponent<CommandPicture>(hq));   // it landed in the command picture as before
        }

        /// <summary>
        /// ⭐ <c>CE-18119</c> — a commander of more than six hears the seventh: a full table gives up the row without a progress that has been silent longest, never one with a progress.
        /// 📌 lc-showcase-square: the police lead's "scene secure" was lost because three stations, ordered once, held rows. 🔴 Red-proofs: no row gives way ⇒ the seventh is not heard; any
        /// row may (the progress test dropped) ⇒ the squad that is Set is forgotten.
        /// </summary>
        [Fact]
        public void CE18119_AFullTable_HearsTheSeventh_AndForgetsNoProgress()
        {
            using var w = World();
            var hq = w.CreateEntity();
            var units = new Entity[CommandPicture.MaxSubordinates];
            for (int i = 0; i < units.Length; i++) units[i] = w.CreateEntity();
            Progress(w, units[0], hq, ProgressKind.Set, 1.0);                                   // the oldest, but it carries a progress
            for (int i = 1; i < units.Length; i++) Progress(w, units[i], hq, ProgressKind.NoProgress, 10.0 + i);
            var police = w.CreateEntity();
            Progress(w, police, hq, ProgressKind.ObjectiveSecure, 212.0);
            Assert.Equal(ProgressKind.ObjectiveSecure, Heard(w, hq, police));
            Assert.Equal(ProgressKind.Set, Heard(w, hq, units[0]));
            Assert.Null(Heard(w, hq, units[1]));                                                // silent longest: it gave way
            Assert.NotNull(Heard(w, hq, units[2]));

            for (int i = 2; i < units.Length; i++) Progress(w, units[i], hq, ProgressKind.Set, 300.0);
            Progress(w, w.CreateEntity(), hq, ProgressKind.Set, 301.0);                         // every row carries a progress: none gives way
            Assert.Equal(ProgressKind.ObjectiveSecure, Heard(w, hq, police));
        }

        private static void Progress(EntityRepository w, Entity from, Entity hq, ProgressKind kind, double now)
            => StaffInboxSystem.Fold(w, from, hq, new CommandReport { Kind = ReportKind.Progress, Subtype = (byte)kind, ObservedAt = (SimInstant)now }, (SimInstant)now);

        private static ProgressKind? Heard(EntityRepository w, Entity hq, Entity unit)
        {
            var p = w.GetComponentRO<CommandPicture>(hq);
            int row = CommandPictureOps.RowOf(in p, CommandPictureOps.NetIdOf(w, unit));
            return row < 0 ? null : p.Subordinates.Items[row].Progress;
        }
    }
}
