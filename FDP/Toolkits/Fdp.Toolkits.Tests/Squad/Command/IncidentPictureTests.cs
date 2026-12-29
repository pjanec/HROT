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
            world.RegisterComponent<IncidentPicture>();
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
            var p = w.GetComponentRO<IncidentPicture>(hq);
            Assert.Equal((1, IncidentState.Called, blast), ((int)p.Id, p.State, p.Point));
            Assert.Equal((10.0, 10.0), (p.CalledAt.Seconds, p.StateSince.Seconds));
            Assert.Equal((4, 3, 1), ((int)p.Casualties, (int)p.Wia, (int)p.Kia));

            Ask(w, caller, hq, RequestKind.Casevac, blast + new Vector3(20f, 0f, 0f), 20.0, count: 2, wia: 5);
            p = w.GetComponentRO<IncidentPicture>(hq);
            Assert.Equal((4, 5, 1), ((int)p.Casualties, (int)p.Wia, (int)p.Kia));
            Assert.Equal(blast + new Vector3(20f, 0f, 0f), p.Point);        // near: the point follows the latest report
            Assert.Equal((IncidentState.Called, 10.0), (p.State, p.CalledAt.Seconds));
        }

        /// <summary>A request farther than the merge distance is counted but does not move the point. 🔴 Red-proof (compiles): the distance test dropped ⇒ the
        /// point jumps.</summary>
        [Fact]
        public void CE13315_AFarRequest_DoesNotMoveThePoint()
        {
            using var w = World();
            var caller = w.CreateEntity();
            var hq = w.CreateEntity();
            var blast = new Vector3(100f, 200f, 0f);
            Ask(w, caller, hq, RequestKind.Police, blast, 10.0);
            Ask(w, caller, hq, RequestKind.Casevac, blast + new Vector3(IncidentPictureOps.DefaultMergeMetres + 1f, 0f, 0f), 11.0, count: 6);
            var p = w.GetComponentRO<IncidentPicture>(hq);
            Assert.Equal(blast, p.Point);
            Assert.Equal(6, (int)p.Casualties);
        }

        /// <summary>A request that is no emergency makes no picture. 🔴 Red-proof (compiles): the kind test dropped ⇒ a picture for a fire support.</summary>
        [Fact]
        public void CE13315_AFireSupportRequest_MakesNoPicture()
        {
            using var w = World();
            var hq = w.CreateEntity();
            Ask(w, w.CreateEntity(), hq, RequestKind.FireSupport, new Vector3(5f, 5f, 0f), 10.0, count: 3);
            Assert.False(w.HasComponent<IncidentPicture>(hq));
            Assert.True(w.HasComponent<CommandPicture>(hq));   // it landed in the command picture as before
        }
    }
}
