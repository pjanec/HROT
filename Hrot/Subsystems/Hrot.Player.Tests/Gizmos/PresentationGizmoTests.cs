using System.Linq;
using Fdp.Toolkit.Combat.Components;
using System;
using System.Numerics;
using System.Reflection;
using CarKinem.Core;
using Fdp.Core;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Replication.Components;
using Hrot.Player.Gizmos;
using Hrot.ScenarioEditor.Gizmos;
using Hrot.Map.Common;
using Hrot.Map.Common.Components;
using Xunit;

namespace Hrot.Player.Tests.Gizmos
{
    // SC-GZ057/GZ058: tests for IgEntityPresentationGizmo, EffectPresentationGizmo, RouteGizmo.
    public sealed class PresentationGizmoTests : IDisposable
    {
        private const uint ConditionDamaged = 1u << 0;
        private const uint ConditionImmobile = 1u << 1;

        private readonly EntityRepository _repo;

        public PresentationGizmoTests()
        {
            _repo = new EntityRepository();
            _repo.RegisterComponent<SimTransform>();
            _repo.RegisterComponent<NetworkIdentity>();
            _repo.RegisterComponent<CullingState>();
            _repo.RegisterComponent<Health>();
            _repo.RegisterComponent<VehicleParams>();
            _repo.RegisterComponent<VisualEffectState>();
            _repo.RegisterComponent<TracerTarget>();
            _repo.RegisterComponent<TkbIdentity>();
        }

        public void Dispose() => _repo.Dispose();

        // ── UXI-23 S2: three tests RE-HOMED, not deleted ──────────────────────────────────────
        //
        // SC_GZ057_5 / _6 / _7 asserted claims about IgEntityPresentationGizmo, which S2 merged into the
        // shared Hrot.ScenarioEditor.Gizmos.EntityPresentationGizmo. All three claims still hold and are
        // now asserted ONCE, over the shared projector, in:
        //
        //     Hrot/Engine/Hrot.Presentation.Tests/Gizmos/EntityPresentationGizmoTests.cs
        //
        // ⚠ SC_GZ057_5 is deliberately INVERTED there. It asserted that the query CONTAINS CullingState;
        // the merged query must NOT, because a [GizmoProjector] requirement is a hard mask filter and
        // keeping it would make the rule match nothing on SimHost and CGF — neither produces
        // CullingState — silently emptying their maps. Culling did not go away: it is presence-decided
        // inside Draw, so IG keeps it and the other hosts gain it (R-137).
        //
        // 📄 docs/UX/UX_Feature_Map_Parity.md §3.9j.

        // ⛔ SC_GZ058_1 / SC_GZ058_2 removed with EffectPresentationGizmo (CE-1042 E3, VE-F): the effects are TKB-typed entities
        //   drawn by the map's EffectLayer in both modes — its rails are Hrot.Presentation.Tests' EffectTests.

        // SC_GZ058_3: RouteGizmo emits N-1 lines for N waypoints in a non-loop route.
        [Fact]
        public void SC_GZ058_3_RouteGizmo_EmitsLinesForWaypoints()
        {
            _repo.RegisterManagedComponent<RoutePlan>();

            var entity = _repo.CreateEntity();
            _repo.AddComponent(entity, new TkbIdentity
            {
                TkbType = (Fdp.Core.TkbTypeId)(Hrot.Map.Common.TkbEntityTypes.TacGraphic_Route),
            });

            var plan = new RoutePlan();
            plan = plan.WithWaypoints(list =>
            {
                list.Add(new RouteWaypoint { Position = new Vector3(0f, 0f, 0f) });
                list.Add(new RouteWaypoint { Position = new Vector3(10f, 0f, 20f) });
                list.Add(new RouteWaypoint { Position = new Vector3(20f, 0f, 30f) });
            });

            var ecb = (Fdp.Core.EntityCommandBuffer)((Fdp.ModuleHost.Abstractions.ISimulationView)_repo).GetCommandBuffer();
            ecb.AddManagedComponent(entity, plan);
            ecb.Playback(_repo);

            var draw  = new FullCapturingDrawBuilder();
            var gizmo = new RouteGizmo();
            gizmo.Draw(_repo, entity, draw);

            // 3 waypoints, not a loop → 2 line segments.
            Assert.Equal(2, draw.LineCalls.Count);

            // ⭐ CE-1233 (routes-1 §8.1) — a circle at EACH waypoint, and a line thick enough to see over the road lanes; blue.
            //   🔒 User, 2026-10-20: "routes are not rendered as waypoints connect as lines". (SelectionState is not even
            //   registered here: an unselected route on a host without selection.)
            Assert.Equal(3, draw.SphereCalls.Count);
            Assert.Equal(new[] { 0f, 10f, 20f }, draw.SphereCalls.Select(c => c.Center.X).ToArray());
            Assert.All(draw.LineCalls, l => { Assert.Equal(RouteGizmo.LinePixels, l.Thickness); Assert.Equal(RouteGizmo.NormalColor, l.Color); });
            Assert.All(draw.SphereCalls, c => { Assert.Equal(RouteGizmo.WaypointPixels, c.Radius); Assert.Equal(RouteGizmo.NormalColor, c.Color); });

            // the circles are a constant size ON SCREEN and filled (a handle, not a world disc)
            var buffer = new DebugPrimitiveBuffer();
            gizmo.Draw(_repo, entity, buffer);
            var dots = buffer.GetFrame().ToArray().Where(p => p.Shape == DebugPrimitiveShape.Sphere).ToArray();
            Assert.Equal(3, dots.Length);
            Assert.All(dots, d => { Assert.Equal(SizeMode.ScreenPixels, d.SizeMode); Assert.True(d.FillColor.A > 0, "a filled circle"); });

            // selected ⇒ the whole route in the selected colour, thicker
            _repo.RegisterComponent<Hrot.Map.Common.Components.SelectionState>();
            _repo.AddComponent(entity, new Hrot.Map.Common.Components.SelectionState { IsSelected = true });
            var picked = new FullCapturingDrawBuilder();
            gizmo.Draw(_repo, entity, picked);
            Assert.All(picked.LineCalls, l => { Assert.Equal(RouteGizmo.SelectedColor, l.Color); Assert.Equal(RouteGizmo.SelectedLinePixels, l.Thickness); });
            Assert.All(picked.SphereCalls, c => { Assert.Equal(RouteGizmo.SelectedColor, c.Color); Assert.Equal(RouteGizmo.SelectedWaypointPixels, c.Radius); });
            Assert.Equal(3, picked.SphereCalls.Count);
            // ⭐ CE-1203 (§5e FL-3) — the Routes row
            Fdp.TestShared.GizmoLayerProbe.AssertOnItsOwnLayer(d => gizmo.Draw(_repo, entity, d), DebugTraceLayers.Routes);
        }

        // SC_GZ058_4: DrawSpatialAnchor via DebugPrimitiveBuffer emits correct primitive.
        [Fact]
        public void SC_GZ058_4_DrawSpatialAnchor_EmitsCorrectPrimitive()
        {
            var buffer = new DebugPrimitiveBuffer();
            buffer.DrawSpatialAnchor(networkId: 42, worldX: 100f, worldY: 200f, worldZ: 5f, headingDeg: 45f);

            var frame = buffer.GetFrame();
            Assert.Equal(1, frame.Length);

            var prim = frame[0];
            Assert.Equal(DebugPrimitiveShape.SpatialAnchor, prim.Shape);
            Assert.Equal(42L,  prim.NetworkId);
            Assert.Equal(100f, prim.AnchorWorldX);
            Assert.Equal(200f, prim.AnchorWorldY);
            Assert.Equal(5f,   prim.AnchorWorldZ);
            Assert.Equal(45f,  prim.Heading);
        }

        // SC_GZ058_5: MapOverlayGizmo emits N-1 line segments for N points (open polyline).
        [Fact]
        public void SC_GZ058_5_MapOverlayGizmo_EmitsLinesForOpenPolyline()
        {
            _repo.RegisterComponent<MapOverlayStyle>();
            _repo.RegisterManagedComponent<EditablePolyline>();

            var entity = _repo.CreateEntity();
            _repo.AddComponent(entity, new SimTransform { Position = new Vector3(10f, 20f, 0f) });
            _repo.AddComponent(entity, new MapOverlayStyle
            {
                BorderR       = 255,
                BorderG       = 255,
                BorderB       = 255,
                BorderA       = 255,
                LineThickness = 2f,
                IsClosed      = false,
            });

            var polyline = new EditablePolyline { Points = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(5f, 0f),
                new Vector2(5f, 5f),
            } };

            var ecb = (Fdp.Core.EntityCommandBuffer)((Fdp.ModuleHost.Abstractions.ISimulationView)_repo).GetCommandBuffer();
            ecb.AddManagedComponent(entity, polyline);
            ecb.Playback(_repo);

            var draw  = new FullCapturingDrawBuilder();
            var gizmo = new MapOverlayGizmo();
            gizmo.Draw(_repo, entity, draw);

            // 3 points, not closed → 2 segments.
            Assert.Equal(2, draw.LineCalls.Count);
            // ⭐ CE-1203 (§5e FL-3) — the Tactical graphics row
            Fdp.TestShared.GizmoLayerProbe.AssertOnItsOwnLayer(d => gizmo.Draw(_repo, entity, d), DebugTraceLayers.TacticalGraphics);
        }

        // CE-3014: a closed area with a visible fill colour is FILLED (it carried the colour and was never drawn).
        [Fact]
        public void CE3014_MapOverlayGizmo_FillsAClosedAreaWithAFillColour_AndNotOtherwise()
        {
            var (entity, _) = MakeOverlay(isClosed: true);
            var style = _repo.GetComponent<MapOverlayStyle>(entity);

            var unfilled = new FullCapturingDrawBuilder();
            new MapOverlayGizmo().Draw(_repo, entity, unfilled);
            Assert.Empty(unfilled.TriangleCalls);                  // FillColor.A == 0 → border only

            style.FillColor = new Color32 { R = 255, A = 80 };
            _repo.SetComponent(entity, style);
            var filled = new FullCapturingDrawBuilder();
            new MapOverlayGizmo().Draw(_repo, entity, filled);

            var tri = Assert.Single(filled.TriangleCalls);         // 3 points → 1 triangle
            Assert.Equal(80, tri.Color.A);
            Assert.Contains(new Vector2(110f, 120f), new[] { tri.A, tri.B, tri.C });   // origin (10,20) + (100,100)
        }

        // Terrain world map layer (docs/DESIGN_Terrain_World.md §7.1 W2): fills every footprint, labels buildings.
        // ⭐ CE-4588 — re-pointed: an `open` surface IS drawn now. The base never writes plain open ground as a surface; an open surface is a
        // block's lane / street / trench strip, drawn road grey (docs/DESIGN_Terrain_Authoring.md §18i I-3, CE-4430). The rail pinned W2's
        // "open is skipped", which I-3 superseded.
        [Fact]
        public void TerrainWorldGizmo_FillsTheWorld_OnTheBottomLayer_AndLabelsNoHeights()
        {
            var world = Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""
                {"type":"FeatureCollection","features":[
                  {"type":"Feature","properties":{"kind":"building","height":12,"floors":3},
                   "geometry":{"type":"Polygon","coordinates":[[[0,0],[10,0],[10,10],[0,10],[0,0]]]}},
                  {"type":"Feature","properties":{"kind":"surface","surface":"forest"},
                   "geometry":{"type":"Polygon","coordinates":[[[20,0],[30,0],[30,10],[20,10],[20,0]]]}},
                  {"type":"Feature","properties":{"kind":"surface","surface":"open"},
                   "geometry":{"type":"Polygon","coordinates":[[[40,0],[50,0],[50,10],[40,10],[40,0]]]}}]}
                """);
            _repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            _repo.SetSingletonManaged(world);

            var draw = new FullCapturingDrawBuilder();
            new TerrainPlan2D().Draw(_repo, draw);

            Assert.Equal(6, draw.TriangleCalls.Count);             // building 2 + forest 2 + the open strip 2 (I-3)
            Assert.All(draw.TriangleCalls, t => Assert.Equal(TerrainPlan2D.TerrainLayer, t.Layer));
            Assert.Equal(2, draw.TriangleCalls.Count(t => t.Color.Equals(TerrainPlan2D.ForestFill)));
            Assert.Equal(2, draw.TriangleCalls.Count(t => t.Color.Equals(TerrainPlan2D.LaneFill)));   // the open strip, road grey
            Assert.Empty(draw.TextCalls);                          // ⭐ CE-6515 S-5 — NO height / storeys label on the plan any more (user, 2026-12-07: "the height label are not needed, they belong to contour lines only"; R-1062)
            Assert.Equal(4, draw.LineCalls.Count);                 // the building outline
        }

        /// <summary>⭐ CE-1021 — a 0.3 m wall is narrower than a pixel at most zooms, so what shows is its outline: drawn in the
        /// wall's own colour (light, not the near-black building outline) and thicker, a plain wall and a brick one alike.</summary>
        [Fact]
        public void CE1021_AThinWall_IsOutlinedInItsOwnColour_ThickEnoughToSee()
        {
            var world = Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""
                {"type":"FeatureCollection","features":[
                  {"type":"Feature","properties":{"kind":"wall","thickness":0.3,"height":2},
                   "geometry":{"type":"LineString","coordinates":[[0,0],[20,0]]}},
                  {"type":"Feature","properties":{"kind":"wall","thickness":0.3,"height":2,"material":"brick"},
                   "geometry":{"type":"LineString","coordinates":[[0,10],[20,10]]}}]}
                """);
            _repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            _repo.SetSingletonManaged(world);

            var draw = new FullCapturingDrawBuilder();
            new TerrainPlan2D().Draw(_repo, draw);

            Assert.Equal(8, draw.LineCalls.Count);   // two walls, four edges each
            Assert.All(draw.LineCalls, l =>
            {
                Assert.Equal(TerrainPlan2D.WallEdgePixels, l.Thickness);
                Assert.True(l.Color.R + l.Color.G + l.Color.B > 200, $"outline {l.Color} reads as black");
            });
            Assert.Contains(draw.LineCalls, l => l.Color.R > l.Color.G + 20);   // the brick wall's edge is brick-coloured
        }

        [Fact]
        public void TerrainWorldGizmo_DrawsNothing_WhenNoTerrainIsLoaded()
        {
            var draw = new FullCapturingDrawBuilder();
            new TerrainPlan2D().Draw(_repo, draw);
            Assert.Empty(draw.TriangleCalls);
            Assert.Empty(draw.LineCalls);
        }

        // =====================================================================
        // CE-259ae — polygon areas and routes are selectable / right-clickable BY THEIR LINES
        // 🔒 User, 2026-09-11: "polygon areas and routes entities should be selectable by clicking on
        //    their lines, also context menu by right clicking them."
        // 📄 EntityPresentationGizmoShared.EmitPickSegments · DESIGN_Gizmo_Anchor_Identity.md §6.4
        // =====================================================================

        /// <summary>
        /// ⭐ CE-3024 (E2) — right-clicking a TERRAIN ZONE offers "Load zone"; a plain area does not. ⛔ Before this the
        /// item existed only in the shared populator, whose sole production caller (ExCon) no-ops it — so the map menu
        /// on the editor never offered it at all.
        /// </summary>
        [Fact]
        public void ZoneMenu_OffersLoadZone_PlainAreaMenuDoesNot_CE3024()
        {
            var (zone, _) = MakeOverlay(isClosed: true, networkId: 501);
            _repo.AddComponent(zone, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.TerrainZone) });
            var (area, _) = MakeOverlay(isClosed: true, networkId: 502);

            string loadZone = $"\"id\":{Hrot.Common.Constants.GlobalActionIds.LoadZone},";   // the DTO serialises camelCase
            Assert.Contains(loadZone,
                Hrot.Common.Diagnostics.Gizmos.ContextMenuProjectorGizmo.MenuJsonFor(_repo, zone));
            Assert.DoesNotContain(loadZone,
                Hrot.Common.Diagnostics.Gizmos.ContextMenuProjectorGizmo.MenuJsonFor(_repo, area));
        }

        private (Entity entity, EditablePolyline poly) MakeOverlay(bool isClosed, int networkId = 90210)
        {
            _repo.RegisterComponent<MapOverlayStyle>();
            _repo.RegisterManagedComponent<EditablePolyline>();
            _repo.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();

            var entity = _repo.CreateEntity();
            _repo.AddComponent(entity, new SimTransform { Position = new Vector3(10f, 20f, 0f) });
            _repo.AddComponent(entity, new MapOverlayStyle
            {
                BorderR = 255, BorderG = 255, BorderB = 255, BorderA = 255,
                LineThickness = 2f, IsClosed = isClosed,
            });
            _repo.AddComponent(entity, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = networkId });

            var poly = new EditablePolyline { Points = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(100f, 0f),
                new Vector2(100f, 100f),
            } };

            var ecb = (Fdp.Core.EntityCommandBuffer)((Fdp.ModuleHost.Abstractions.ISimulationView)_repo).GetCommandBuffer();
            ecb.AddManagedComponent(entity, poly);
            ecb.Playback(_repo);
            return (entity, poly);
        }

        // SC-GZ058-6: a CLOSED overlay (an area) emits one pick box per edge, including the closing one.
        [Fact]
        public void SC_GZ058_6_ClosedArea_EmitsAPickSegmentPerEdge()
        {
            var (entity, _) = MakeOverlay(isClosed: true);
            var buffer = new DebugPrimitiveBuffer(64);

            new MapOverlayGizmo().Draw(_repo, entity, buffer);

            var picks = CollectPickBoxes(buffer);
            Assert.Equal(3, picks.Count);   // 3 points, closed → 3 edges
        }

        // SC-GZ058-6b: an OPEN overlay (a route) emits n-1 — it must not close the loop.
        [Fact]
        public void SC_GZ058_6b_OpenRoute_EmitsOneFewerPickSegment()
        {
            var (entity, _) = MakeOverlay(isClosed: false);
            var buffer = new DebugPrimitiveBuffer(64);

            new MapOverlayGizmo().Draw(_repo, entity, buffer);

            Assert.Equal(2, CollectPickBoxes(buffer).Count);
        }

        // SC-GZ058-7: ⭐⭐ THE REQUIREMENT — clicking ON a line yields this entity, so
        // SelectionInteractionSystem selects it and the terminal finds its context menu.
        // ⛔ RED-PROOF SHAPE: remove the EmitPickSegments call from MapOverlayGizmo and this misses.
        [Fact]
        public void SC_GZ058_7_ClickingOnALine_PicksTheEntity()
        {
            var (entity, _) = MakeOverlay(isClosed: true);
            var buffer = new DebugPrimitiveBuffer(64);
            new MapOverlayGizmo().Draw(_repo, entity, buffer);

            // Mid-way along the first edge, which runs from (10,20) to (110,20) in world space
            // (points are RELATIVE to the SimTransform origin).
            var hit = GizmoMap.Presentation.DebugGizmoLayer.PickTopmostAnchorId(
                buffer.GetFrame(), new Vector2(60f, 20f), zoom: 1f);

            // ⭐ §6.7 — the hit-test answers with the anchor's NETWORK id; the consumer resolves it to
            //   an Entity in its own world. ⛔ It used to return the primitive's (Index, Generation).
            Assert.NotNull(hit);
            Assert.Equal(
                Fdp.Toolkit.Replication.Services.NetworkIdResolver.RuntimeNetworkIdOf(_repo, entity),
                hit!.Value);
        }

        // SC-GZ058-7b: ...and the token carries the NETWORK id, which is what the right-click path
        // looks the CONTEXT MENU up by (menuBindings keyed on ContextMenuBinding.StructNetworkId).
        [Fact]
        public void SC_GZ058_7b_ClickingOnALine_CarriesTheNetworkIdForTheContextMenu()
        {
            var (entity, _) = MakeOverlay(isClosed: true, networkId: 4242);
            var buffer = new DebugPrimitiveBuffer(64);
            new MapOverlayGizmo().Draw(_repo, entity, buffer);

            var picks = CollectPickBoxes(buffer);

            // ⭐ EVERY edge carries the SAME entity id — that is the point: whichever edge you click,
            //   the terminal resolves the same entity and therefore the same context menu.
            Assert.Equal(3, picks.Count);
            Assert.All(picks, p => Assert.Equal(4242L, p.BoxAnchorId));

            var pick  = picks[0];
            var token = GizmoMap.Presentation.DebugGizmoLayer.MakePickToken(in pick);

            Assert.Equal(4242L, token.AnchorId);
            // ⛔ 0, NOT the edge index: an injected VertexEditGizmo has strict routing priority and
            //   would read a non-zero SubElementId as "drag vertex i". See EmitPickSegments' note.
            Assert.Equal(0u, token.SubElementId);
        }

        // SC-GZ058-7c: a click well AWAY from every edge misses — the interior of an area is not
        // clickable, only its boundary. ⭐ Paired with 7 so neither always-hit nor always-miss passes.
        [Fact]
        public void SC_GZ058_7c_ClickingInsideTheAreaButOffTheLines_IsMiss()
        {
            var (entity, _) = MakeOverlay(isClosed: true);
            var buffer = new DebugPrimitiveBuffer(64);
            new MapOverlayGizmo().Draw(_repo, entity, buffer);

            // Well inside the triangle's bounding box but far from all three edges.
            Assert.Null(GizmoMap.Presentation.DebugGizmoLayer.PickTopmostAnchorId(
                buffer.GetFrame(), new Vector2(40f, 80f), zoom: 1f));
        }

        // SC-GZ058-7d: an overlay with NO NetworkIdentity gets no pick target — identity is the network
        // id (constraint C2), the same rule EmitPickBox follows.
        [Fact]
        public void SC_GZ058_7d_UnreplicatedOverlay_EmitsNoPickSegments()
        {
            var (entity, _) = MakeOverlay(isClosed: true, networkId: 0);
            var buffer = new DebugPrimitiveBuffer(64);

            new MapOverlayGizmo().Draw(_repo, entity, buffer);

            Assert.Empty(CollectPickBoxes(buffer));
        }

        // =====================================================================
        // BP-517 / A1 — ONE ENTITY, TWO GIZMOS, AND THEY MUST AGREE
        //
        // 📐 The live case, measured on scenarios/hill-attack/scenario.json entity 5525100c: it carries
        //    TkbIdentity.TkbType = 8803 (TacGraphic_Area) AND MapOverlayStyle AND a non-zero SimTransform,
        //    with Points that are small offsets. GizmoReflectionRegistrar discovers EVERY [GizmoProjector]
        //    in the loaded assemblies, and both of these live in Hrot.Presentation ⇒ BOTH match this one
        //    entity and BOTH run. The area was therefore drawn TWICE, ~820 m apart, with picking off by
        //    the same amount, because TacticalAreaGizmo treated relative Points as absolute.
        //
        // ⭐ RED-PROOF SHAPE: revert TacticalAreaGizmo to drawing raw Points (origin Vector2.Zero) and
        //    SC_GZ058_8 fails on the very first vertex — 617 vs -53.
        // 📄 docs/DESIGN_Terrain_Zones_And_Assets.md §2.2 (RELATIVE COORDINATES EVERYWHERE).
        // =====================================================================

        /// <summary>
        /// The hill-attack shape: an entity that is BOTH a tactical area (TkbType 8803) and a map
        /// overlay, with a non-zero origin and relative points — so both projectors match it.
        /// </summary>
        private Entity MakeDualProjectedArea(int networkId = 5525100)
        {
            _repo.RegisterComponent<MapOverlayStyle>();
            _repo.RegisterManagedComponent<EditablePolyline>();
            _repo.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();

            var entity = _repo.CreateEntity();
            // The real origin from the shipped scenario.
            _repo.AddComponent(entity, new SimTransform { Position = new Vector3(670f, 473.5f, 0f) });
            _repo.AddComponent(entity, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.TacGraphic_Area) });
            _repo.AddComponent(entity, new MapOverlayStyle
            {
                BorderR = 200, BorderG = 180, BorderB = 0, BorderA = 230,
                LineThickness = 1.5f, IsClosed = true,
            });
            _repo.AddComponent(entity, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = networkId });

            var poly = new EditablePolyline { Points = new[]
            {
                new Vector2(-53f, -88.5f),   // the real relative offsets
                new Vector2(47f, -88.5f),
                new Vector2(47f, 11.5f),
            } };

            var ecb = (Fdp.Core.EntityCommandBuffer)((Fdp.ModuleHost.Abstractions.ISimulationView)_repo).GetCommandBuffer();
            ecb.AddManagedComponent(entity, poly);
            ecb.Playback(_repo);
            return entity;
        }

        // SC-GZ058-8: ⭐⭐ THE DEFECT — the two projectors that both match this entity must emit the
        // SAME vertices. Before the fix they differed by exactly the SimTransform origin (~820 m).
        [Fact]
        public void SC_GZ058_8_BothGizmosDrawingOneEntity_EmitTheSameVertices()
        {
            var entity = MakeDualProjectedArea();

            var overlayDraw = new FullCapturingDrawBuilder();
            new MapOverlayGizmo().Draw(_repo, entity, overlayDraw);

            var areaDraw = new FullCapturingDrawBuilder();
            new TacticalAreaGizmo().Draw(_repo, entity, areaDraw);

            // Both close the loop over 3 points ⇒ 3 segments each.
            Assert.Equal(3, overlayDraw.LineCalls.Count);
            Assert.Equal(3, areaDraw.LineCalls.Count);

            for (int i = 0; i < overlayDraw.LineCalls.Count; i++)
            {
                Assert.Equal(overlayDraw.LineCalls[i].Start.X, areaDraw.LineCalls[i].Start.X, 3);
                Assert.Equal(overlayDraw.LineCalls[i].Start.Y, areaDraw.LineCalls[i].Start.Y, 3);
                Assert.Equal(overlayDraw.LineCalls[i].End.X,   areaDraw.LineCalls[i].End.X,   3);
                Assert.Equal(overlayDraw.LineCalls[i].End.Y,   areaDraw.LineCalls[i].End.Y,   3);
            }
        }

        // SC-GZ058-8b: and they are at ORIGIN + POINTS, not at raw Points — pins the absolute answer so
        // "both agree" cannot be satisfied by making both of them wrong in the same way.
        [Fact]
        public void SC_GZ058_8b_TacticalAreaGizmo_DrawsAtOriginPlusPoints()
        {
            var entity = MakeDualProjectedArea();

            var draw = new FullCapturingDrawBuilder();
            new TacticalAreaGizmo().Draw(_repo, entity, draw);

            // 670 + (-53) = 617 ; 473.5 + (-88.5) = 385
            Assert.Equal(617f, draw.LineCalls[0].Start.X, 3);
            Assert.Equal(385f, draw.LineCalls[0].Start.Y, 3);
            Fdp.TestShared.GizmoLayerProbe.AssertOnItsOwnLayer(d => new TacticalAreaGizmo().Draw(_repo, entity, d), DebugTraceLayers.TacticalGraphics);   // ⭐ CE-1203
        }

        // SC-GZ058-8c: picking follows the drawing — EmitPickSegments must use the same origin, or a
        // click on the drawn outline misses by the same ~820 m.
        [Fact]
        public void SC_GZ058_8c_ClickingTheDrawnOutline_PicksTheEntity()
        {
            var entity = MakeDualProjectedArea(networkId: 777);
            var buffer = new DebugPrimitiveBuffer(64);
            new TacticalAreaGizmo().Draw(_repo, entity, buffer);

            // Midpoint of the first edge in WORLD space: (617,385) → (717,385).
            var hit = GizmoMap.Presentation.DebugGizmoLayer.PickTopmostAnchorId(
                buffer.GetFrame(), new Vector2(667f, 385f), zoom: 1f);


            // ⭐ CE-1203 (CE-1160) — with "Tactical graphics" unticked the outline is gone but the area is still clickable: its pick
            //   segments stay on layer 0 and are never refused by a toggle.
            var hidden = new DebugPrimitiveBuffer(64);
            var mask = new LayerMask256();
            for (int i = 0; i < 256; i++) if (i != DebugTraceLayers.TacticalGraphics) mask.SetBit(i);
            hidden.SetActiveLayers(mask);
            new TacticalAreaGizmo().Draw(_repo, entity, hidden);
            Assert.DoesNotContain(hidden.GetFrame().ToArray(), Fdp.TestShared.GizmoLayerProbe.IsDrawing);
            Assert.Equal(777L, GizmoMap.Presentation.DebugGizmoLayer.PickTopmostAnchorId(hidden.GetFrame(), new Vector2(667f, 385f), zoom: 1f));
            Assert.NotNull(hit);
            Assert.Equal(777L, hit!.Value);
        }

        // ══════════════════════════════════════════════════════════════════════════════════════
        // E1 — the ZONE gizmo renders LOAD STATE in the stroke
        // ══════════════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// A terrain ZONE at the same real origin/points as the area fixture, so the geometry assertions
        /// carry over and only the STATE differs between these rails.
        /// </summary>
        private Entity MakeZone(int networkId = 8880)
        {
            _repo.RegisterManagedComponent<EditablePolyline>();
            _repo.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            _repo.RegisterComponent<Fdp.Toolkit.Terrain.TerrainAssetLoadState>();

            var entity = _repo.CreateEntity();
            _repo.AddComponent(entity, new SimTransform { Position = new Vector3(670f, 473.5f, 0f) });
            _repo.AddComponent(entity, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.TerrainZone) });
            _repo.AddComponent(entity, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = networkId });

            var poly = new EditablePolyline { Points = new[]
            {
                new Vector2(-53f, -88.5f),
                new Vector2(47f, -88.5f),
                new Vector2(47f, 11.5f),
            } };

            var ecb = (Fdp.Core.EntityCommandBuffer)((Fdp.ModuleHost.Abstractions.ISimulationView)_repo).GetCommandBuffer();
            ecb.AddManagedComponent(entity, poly);
            ecb.Playback(_repo);
            return entity;
        }


        /// <summary>Marks the zone loaded FOR ITS CURRENT SHAPE — the only combination that reads solid.</summary>
        private void MarkLoadedForCurrentShape(Entity zone)
        {
            var poly   = ((Fdp.ModuleHost.Abstractions.ISimulationView)_repo)
                .GetManagedComponentRO<EditablePolyline>(zone)!;
            var origin = _repo.GetComponent<SimTransform>(zone).Position;

            _repo.AddComponent(zone, new Fdp.Toolkit.Terrain.TerrainAssetLoadState
            {
                Phase      = Fdp.Toolkit.Terrain.LoadPhase.Loaded,
                SourceHash = Fdp.Toolkit.Terrain.ZoneFootprint.Compute(origin, poly.Points),
            });
        }

        /// <summary>
        /// ⭐⭐⭐ <c>E1</c>'s success condition, verbatim from the plan: <i>"a zone drawn, then reshaped,
        /// visibly changes stroke without a reload"</i>. ⛔ This is the rail that matters, because it is
        /// the one that proves staleness is COMPUTED from the footprint rather than stored — reshaping
        /// writes no marker, and the stroke still changes.
        /// </summary>
        [Fact]
        public void E1_AZoneReshapedAfterLoading_ChangesStroke_WithNoReload()
        {
            var zone = MakeZone();
            MarkLoadedForCurrentShape(zone);

            var loaded = new FullCapturingDrawBuilder();
            new TerrainZoneGizmo().Draw(_repo, zone, loaded);
            Assert.Equal(3, loaded.LineCalls.Count);
            Assert.All(loaded.LineCalls, l => Assert.Equal(LineStyle.Solid, l.Style));

            // ⭐ RESHAPE ONLY — no marker write, no reload, nothing told the gizmo anything changed.
            var poly = ((Fdp.ModuleHost.Abstractions.ISimulationView)_repo)
                .GetManagedComponentRO<EditablePolyline>(zone)!;
            var reshaped = poly.Points.ToList();   // CE-4046 — EditablePolyline is an immutable record: reshape = a NEW value, Set
            reshaped[2] = new Vector2(99f, 60f);
            _repo.SetManagedComponent(zone, poly with { Points = reshaped });

            var stale = new FullCapturingDrawBuilder();
            new TerrainZoneGizmo().Draw(_repo, zone, stale);
            Assert.All(stale.LineCalls, l => Assert.Equal(LineStyle.Dashed, l.Style));
        }

        /// <summary>
        /// ⚠ A zone with NO marker reads STALE, never loaded. A freshly loaded scenario carries no
        /// marker (the component is <c>NoScenario</c>), so "absent" honestly means "not resident here" —
        /// showing it as loaded is the error design §9.1 retracts.
        /// </summary>
        [Fact]
        public void E1_AZoneWithNoMarker_ReadsStale_NotLoaded()
        {
            var zone = MakeZone(networkId: 8881);

            var draw = new FullCapturingDrawBuilder();
            new TerrainZoneGizmo().Draw(_repo, zone, draw);

            Assert.Equal(3, draw.LineCalls.Count);
            Assert.All(draw.LineCalls, l => Assert.Equal(LineStyle.Dashed, l.Style));
            Fdp.TestShared.GizmoLayerProbe.AssertOnItsOwnLayer(d => new TerrainZoneGizmo().Draw(_repo, zone, d), DebugTraceLayers.TerrainZones);   // ⭐ CE-1203
        }

        /// <summary>⛔ A FAILED load must be loud, not a subtle dash — §8.3 N3, two outcomes only.</summary>
        [Fact]
        public void E1_AFailedZone_IsDrawnLoud()
        {
            var zone = MakeZone(networkId: 8882);
            _repo.AddComponent(zone, new Fdp.Toolkit.Terrain.TerrainAssetLoadState
            {
                Phase = Fdp.Toolkit.Terrain.LoadPhase.Failed,
            });

            var draw = new FullCapturingDrawBuilder();
            new TerrainZoneGizmo().Draw(_repo, zone, draw);

            Assert.All(draw.LineCalls, l => Assert.Equal(LineStyle.Solid, l.Style));
            // Red-dominant: the failure colour, not the calm loaded green.
            Assert.All(draw.LineCalls, l => Assert.True(l.Color.R > l.Color.G && l.Color.R > l.Color.B,
                "a failed zone must be drawn in a loud colour an operator cannot skim past"));
        }

        /// <summary>
        /// ⭐ The zone gizmo draws at ORIGIN + POINTS and its picking follows, exactly as the area gizmo
        /// does — the BP-517 pair, re-asserted on the new projector because it is a NEW caller of the
        /// same shared outline helper.
        /// </summary>
        [Fact]
        public void E1_TheZoneGizmo_DrawsAtOriginPlusPoints_AndPickingFollows()
        {
            var zone = MakeZone(networkId: 8883);

            var draw = new FullCapturingDrawBuilder();
            new TerrainZoneGizmo().Draw(_repo, zone, draw);
            Assert.Equal(617f, draw.LineCalls[0].Start.X, 3);
            Assert.Equal(385f, draw.LineCalls[0].Start.Y, 3);

            var buffer = new DebugPrimitiveBuffer(64);
            new TerrainZoneGizmo().Draw(_repo, zone, buffer);
            var hit = GizmoMap.Presentation.DebugGizmoLayer.PickTopmostAnchorId(
                buffer.GetFrame(), new Vector2(667f, 385f), zoom: 1f);

            Assert.NotNull(hit);
            Assert.Equal(8883L, hit!.Value);
        }

        /// <summary>
        /// ⛔ The zone projector must NOT draw a tactical area, and the area projector must not draw a
        /// zone — <c>TkbType</c> is the ONE discriminator (§2.1), and both carry <c>TkbIdentity</c> so
        /// <c>GizmoReflectionRegistrar</c> runs both against both.
        /// </summary>
        [Fact]
        public void E1_TheTwoPolylineProjectors_DoNotDrawEachOthersKind()
        {
            var area = MakeDualProjectedArea(networkId: 8884);
            var zoneDrawOnArea = new FullCapturingDrawBuilder();
            new TerrainZoneGizmo().Draw(_repo, area, zoneDrawOnArea);
            Assert.Empty(zoneDrawOnArea.LineCalls);

            var zone = MakeZone(networkId: 8885);
            var areaDrawOnZone = new FullCapturingDrawBuilder();
            new TacticalAreaGizmo().Draw(_repo, zone, areaDrawOnZone);
            Assert.Empty(areaDrawOnZone.LineCalls);
        }

        /// <summary>The Box2D pick targets in a frame — the visual edges are Line primitives.</summary>
        private static System.Collections.Generic.List<DebugPrimitive> CollectPickBoxes(
            DebugPrimitiveBuffer buffer)
        {
            var list = new System.Collections.Generic.List<DebugPrimitive>();
            foreach (ref readonly var p in buffer.GetFrame())
                if (p.Shape == DebugPrimitiveShape.Box2D) list.Add(p);
            return list;
        }
    }
}
