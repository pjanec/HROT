using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Spatial.Eqs;
using Xunit;

namespace Fdp.Toolkit.Tests.Eqs
{
    /// <summary>
    /// ⭐ <c>CE-13313</c> (📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §21.2) — the walking wounded's collection point: only the Point markers
    /// named CCS…, only within the radius, nearest first. 🔴 Red-proof (compiles): the insertion keeps arrival order ⇒ the farther CCS is first.
    /// </summary>
    public sealed class CollectionPointGeneratorTests
    {
        private static Entity At(EntityRepository w, float x, long type, string name)
        {
            var e = w.CreateEntity();
            w.AddComponent(e, new SimTransform { Position = new Vector3(x, 0f, 0f), Rotation = Quaternion.Identity });
            w.AddComponent(e, new TkbIdentity { TkbType = (TkbTypeId)type });
            w.AddComponent(e, new EntityInfo { Name = name });
            return e;
        }

        [Fact]
        public void CE13313_TheCollectionPoints_AreTheLabelledMarkersInReach_NearestFirst()
        {
            using var w = new EntityRepository();
            w.RegisterComponent<SimTransform>();
            w.RegisterComponent<TkbIdentity>();
            w.RegisterComponent<EntityInfo>();
            var self = w.CreateEntity();
            w.AddComponent(self, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            var farther = At(w, 100f, CollectionPointGenerator.PointMarkerType, "CCS north");
            var nearer = At(w, -40f, CollectionPointGenerator.PointMarkerType, "CCS south");
            At(w, 10f, CollectionPointGenerator.PointMarkerType, "Drop point");   // a Point, not a CCS
            At(w, 400f, CollectionPointGenerator.PointMarkerType, "CCS too far");
            At(w, 5f, 8803, "CCS area");                                           // a CCS name, not a Point

            var sensor = new EqsSensor { ContextSlot0 = self, SearchRadius = 300f };
            Span<EqsResult> found = stackalloc EqsResult[4];
            int n = new CollectionPointGenerator().Generate(self, ref sensor, w, found);

            Assert.Equal(2, n);
            Assert.Equal(((long)nearer.PackedValue, -40f), (found[0].EntityId, found[0].PositionX));
            Assert.Equal(((long)farther.PackedValue, 100f), (found[1].EntityId, found[1].PositionX));
            Span<EqsResult> one = stackalloc EqsResult[1];
            Assert.Equal(1, new CollectionPointGenerator().Generate(self, ref sensor, w, one));
            Assert.Equal((long)nearer.PackedValue, one[0].EntityId);                // a full list keeps the nearest
        }
    }
}
