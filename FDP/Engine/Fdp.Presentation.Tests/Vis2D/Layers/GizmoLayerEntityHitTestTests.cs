using System.Numerics;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Xunit;

namespace Fdp.Toolkit.Vis2D.Tests.Layers
{
    /// <summary>
    /// ⭐⭐⭐ Rails for the entity hit-test — <c>CE-259p</c>.
    /// 📄 <c>docs/UX/UX_Feature_Tool_Model.md</c> §4.7g.
    ///
    /// <para>🔴 <b>The operator-found defect:</b> <i>"when picker active clicking entity did not close the
    /// picker."</i> 📐 EVERY production <c>IMapLayer.PickEntity</c> returned <c>null</c>, so
    /// <c>MapCanvas.PickTopmostEntity</c> was dead and <c>EntityPickerGizmo</c>'s pick arm — gated on
    /// <c>_hoveredValid</c>, which is set from that hit-test — was unreachable.</para>
    ///
    /// <para>⚠ <b>These rail the TERMINAL's static hit-test, not the layer wrapper</b>, because the wrapper
    /// needs a live <c>MapCamera</c> and a Raylib context. ⭐ The wrapper is three lines over this call;
    /// the LOGIC — topmost wins, unfiltered by capture, identity-bearing only — is all here.</para>
    ///
    /// <para>⭐⭐⭐ <b>RE-BASED <c>2026-09-11</c> onto <c>PickTopmostAnchorId</c> (§6.7).</b> The seam used to
    /// be <c>PickTopmostEntityAnchor</c>, returning <c>(int Index, ushort Generation)</c> — the hit
    /// primitive's ECS handle — and every rail here asserted that handle. ⛔ That handle no longer travels:
    /// the seam answers with the anchor's <b>network id</b> and the caller resolves it in a world. ⚠ The
    /// CLAIMS are unchanged (topmost wins · capture does not blind · tool ids are disjoint); only the
    /// value each one reads changed, which is exactly what a re-base should look like.</para>
    /// </summary>
    public sealed class GizmoLayerEntityHitTestTests
    {
        private const float Zoom = 1f;

        /// <summary>
        /// A box primitive identified by <paramref name="networkId"/>, as an entity avatar draws
        /// (<c>EntityPresentationGizmoShared.EmitPickBox</c>).
        /// ⭐ §6.7 — <c>BoxAnchorId</c> is the ONLY identity stamped; offsets 8/12 are left alone.
        /// </summary>
        private static DebugPrimitive EntityBox(
            int networkId, float x, float y, float size = 4f)
        {
            var p = default(DebugPrimitive);
            p.Shape         = DebugPrimitiveShape.Box2D;
            p.BoxCenterX    = x;
            p.BoxCenterY    = y;
            p.BoxExtentX    = size;
            p.BoxExtentY    = size;
            p.BoxAnchorId   = networkId;
            return p;
        }

        /// <summary>
        /// ⭐ <c>CE-3147</c> — a box in the mode PRODUCTION actually emits: <c>MakeBox2D</c>'s <c>sizeMode</c>
        /// defaults to <see cref="SizeMode.ScreenPixels"/> (<c>DebugPrimitive.cs:331</c>), whereas
        /// <c>default(DebugPrimitive)</c> leaves <c>WorldMeters</c> (= 0). ⛔⛔ That is why this suite never saw the
        /// defect: <see cref="EntityBox"/> builds world-metre boxes AND every rail runs at <see cref="Zoom"/> = 1,
        /// the one zoom at which the drawn and picked extents agree anyway.
        /// </summary>
        private static DebugPrimitive ScreenPixelEntityBox(int networkId, float x, float y, float halfExtentPx = 8f)
        {
            var p = EntityBox(networkId, x, y, halfExtentPx);
            p.SizeMode = SizeMode.ScreenPixels;
            return p;
        }

        /// <summary>
        /// ⭐⭐⭐ <c>CE-3147</c> — <b>a screen-pixel box's PICK area must shrink with zoom exactly as its DRAWN area
        /// does.</b> 🔒 User, <c>2026-10-09</c>: <i>"select sensitive area still big, diameter shouldn't be much
        /// bigger than entity symbol."</i>
        /// <para>📐 The renderer scales a <see cref="SizeMode.ScreenPixels"/> extent by <c>1/zoom</c>
        /// (<c>DebugPrimitiveRenderer2D.cs:211</c>), so at zoom 10 an 8 px half-extent covers 0.8 m of world. The
        /// hit-test used to compare the RAW 8 and scale only its 5 px slack ⇒ ~8.5 m of world, a 10× oversized
        /// target. A probe 5 m away must therefore MISS.</para>
        /// </summary>
        [Fact]
        public void CE3147_AScreenPixelBoxesPickArea_ShrinksWithZoom_LikeItsDrawnArea()
        {
            var prims = new[] { ScreenPixelEntityBox(networkId: 4242, x: 100f, y: 50f, halfExtentPx: 8f) };

            // At zoom 10 the symbol covers 0.8 m; with the 0.5 m slack, 5 m away is far outside it.
            Assert.Null(GizmoMap.Presentation.DebugGizmoLayer.PickTopmostAnchorId(
                prims, new Vector2(105f, 50f), zoom: 10f));

            // …and dead centre still hits, at the same zoom.
            var centre = GizmoMap.Presentation.DebugGizmoLayer.PickTopmostAnchorId(
                prims, new Vector2(100f, 50f), zoom: 10f);
            Assert.Equal(4242L, centre!.Value);
        }

        /// <summary>
        /// ⭐⭐⭐ <c>CE-3147</c> — <b>among equal layers the NEAREST entity wins, not the first emitted.</b>
        /// 🔒 User: <i>"clicking on entity in vicinity of another is ignored as the click falls into the sensitive
        /// area of the first one."</i> 📐 The test had no distance term at all, so emission order decided.
        /// </summary>
        [Fact]
        public void CE3147_AmongEqualLayers_TheNearestEntityWins_NotTheFirstEmitted()
        {
            // Both world-metre boxes overlap the probe; 'far' is emitted FIRST and used to win for that reason.
            var far  = EntityBox(networkId: 1, x: 100f, y: 50f, size: 6f);
            var near = EntityBox(networkId: 2, x: 104f, y: 50f, size: 6f);

            var hit = GizmoMap.Presentation.DebugGizmoLayer.PickTopmostAnchorId(
                new[] { far, near }, new Vector2(103.5f, 50f), Zoom);

            Assert.Equal(2L, hit!.Value);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4957</c> (LC-29) — ONE PICK RULE: a click picks the unit whose POINT is nearest; a drawn box that merely carries a neighbour's anchor id (a label, a ring) on a
        /// HIGHER layer is no point and never beats it. 🔴 The walk: a click at the squad's point selected the soldier next to it, whose decoration covered the spot. A tool handle on a
        /// higher layer still beats the unit under it. 🔴 Red-proof (compiles): the old layer-first comparison ⇒ the soldier wins ⇒ red.
        /// </summary>
        [Fact]
        public void CE4957_AClickAtASquadsPoint_PicksTheSquad_NotTheNeighbourWhoseLabelCoversIt()
        {
            var squad = EntityBox(networkId: 10, x: 100f, y: 50f, size: 2f);
            var soldier = EntityBox(networkId: 11, x: 103f, y: 50f, size: 2f);
            var soldiersLabel = EntityBox(networkId: 11, x: 101f, y: 50f, size: 12f);   // a drawn (visible) box of the soldier, over the squad's point
            soldiersLabel.Color = new Rgba32(255, 255, 255, 255);
            soldiersLabel.DebugLayer = 11;
            var click = new Vector2(100f, 50f);

            Assert.Equal(10L, GizmoMap.Presentation.DebugGizmoLayer.PickTopmostAnchorId(new[] { squad, soldier, soldiersLabel }, click, Zoom)!.Value);
            Assert.Equal(11L, GizmoMap.Presentation.DebugGizmoLayer.PickTopmostAnchorId(new[] { squad, soldier, soldiersLabel }, new Vector2(103f, 50f), Zoom)!.Value);   // the soldier's own point
            Assert.Equal(11L, GizmoMap.Presentation.DebugGizmoLayer.PickTopmostAnchorId(new[] { soldiersLabel }, click, Zoom)!.Value);                                 // no point near: the label is the answer

            var handle = EntityBox(networkId: 0, x: 100f, y: 50f, size: 3f);                 // a tool's handle: a disjoint id, higher layer
            handle.BoxAnchorId = GizmoMap.Presentation.DebugGizmoLayer.ToolCaptureIdForTests(1); handle.DebugLayer = 20; handle.Color = new Rgba32(255, 0, 0, 255);
            Assert.Equal(GizmoMap.Presentation.DebugGizmoLayer.ToolCaptureIdForTests(1), GizmoMap.Presentation.DebugGizmoLayer.PickTopmostAnchorId(new[] { squad, handle }, click, Zoom)!.Value);
        }

        /// <summary>
        /// ⭐⭐ CE-4965 (V-4, LC-38) — in 3-D the pick ray stops at the first body: a plan marker on the ground BEHIND a car, at the same pixel, was never tested (the ray point is the car's own position) and the car's box won. An ACTIVE tool's handle
        /// (a disjoint tool id) beats an entity box — Tool Model §4.7g, and the 2-D rule — so when the camera also gives the TERRAIN point under the pixel the handles are tested there and win. A unit with no handle behind it is still the car.
        /// 🔴 Red-proof (compiles): <c>FindTopmostWithHandles</c> returning the ray pick only ⇒ the car wins ⇒ red.
        /// </summary>
        [Fact]
        public void CE4965_In3D_APlanMarkerBehindACarBox_IsThePick_NotTheCar()
        {
            var car = EntityBox(networkId: 20, x: 100f, y: 50f, size: 3f);
            var marker = EntityBox(networkId: 0, x: 130f, y: 80f, size: 1f);                // the plan's handle, 40 m behind it on the ground
            marker.BoxAnchorId = GizmoMap.Presentation.DebugGizmoLayer.ToolCaptureIdForTests(2); marker.DebugLayer = 20;
            var prims = new[] { car, marker };
            var ray = new Vector2(100f, 50f);      // the ray stopped on the car
            var ground = new Vector2(130f, 80f);   // the terrain under the same pixel
            Func<long, bool> notRayOnly = _ => false;

            Assert.Equal(GizmoMap.Presentation.DebugGizmoLayer.ToolCaptureIdForTests(2),
                GizmoMap.Presentation.DebugGizmoLayer.PickTopmostAnchorIdIn3D(prims, ray, Zoom, notRayOnly, ground)!.Value);
            Assert.Equal(20L, GizmoMap.Presentation.DebugGizmoLayer.PickTopmostAnchorIdIn3D(new[] { car }, ray, Zoom, notRayOnly, ground)!.Value);   // nothing behind it: the car
            Assert.Equal(20L, GizmoMap.Presentation.DebugGizmoLayer.PickTopmostAnchorIdIn3D(prims, ray, Zoom, notRayOnly)!.Value);                  // the 2-D-style call (no terrain point) is unchanged
        }

        /// <summary>⭐⭐⭐ THE claim: a click over an entity's drawn primitive resolves that entity.</summary>
        [Fact]
        public void AClickOverAnEntitysPrimitiveResolvesThatEntity()
        {
            var prims = new[] { EntityBox(networkId: 7003, x: 100f, y: 50f) };

            var hit = GizmoMap.Presentation.DebugGizmoLayer.PickTopmostAnchorId(
                prims, new Vector2(100f, 50f), Zoom);

            Assert.NotNull(hit);
            Assert.Equal(7003L, hit!.Value);
        }

        /// <summary>⭐ A click on empty map resolves nothing — and must not fabricate an anchor.</summary>
        [Fact]
        public void AClickOnEmptyMapResolvesNothing()
        {
            var prims = new[] { EntityBox(networkId: 7003, x: 100f, y: 50f) };

            Assert.Null(GizmoMap.Presentation.DebugGizmoLayer.PickTopmostAnchorId(
                prims, new Vector2(9000f, 9000f), Zoom));
        }

        /// <summary>⭐ An empty frame resolves nothing.</summary>
        [Fact]
        public void AnEmptyFrameResolvesNothing()
        {
            Assert.Null(GizmoMap.Presentation.DebugGizmoLayer.PickTopmostAnchorId(
                System.Array.Empty<DebugPrimitive>(), new Vector2(0f, 0f), Zoom));
        }

        /// <summary>
        /// ⛔⛔ <b>A primitive with no anchor id is NOT reportable</b> — it is a sub-element-only handle,
        /// and answering with <c>0</c> would let the caller resolve "entity zero" or route an interaction
        /// to whatever happens to sit at that id.
        /// <para>⚠ §6.7 — the DISCRIMINATOR changed: this used to be <c>AnchorGeneration == 0</c>
        /// ("no live local entity"). It is now <c>BoxAnchorId == 0</c> ("no identity"), which is the same
        /// claim expressed in the field that actually carries identity. A TOOL handle is no longer in this
        /// bucket at all — it has a real id, in the disjoint range, and correctly resolves to no
        /// entity.</para>
        /// </summary>
        [Fact]
        public void APrimitiveWithNoAnchorIdIsNotReported()
        {
            var subElementOnly = EntityBox(networkId: 0, x: 100f, y: 50f);
            subElementOnly.SubElementId = 4;   // interactive, but nothing identifies its owner

            Assert.Null(GizmoMap.Presentation.DebugGizmoLayer.PickTopmostAnchorId(
                new[] { subElementOnly }, new Vector2(100f, 50f), Zoom));
        }

        /// <summary>⭐⭐ Topmost wins — the LAST submitted primitive is the one on top.</summary>
        [Fact]
        public void TheTopmostPrimitiveWins()
        {
            var prims = new[]
            {
                EntityBox(networkId: 1001, x: 100f, y: 50f),
                EntityBox(networkId: 1002, x: 100f, y: 50f),   // drawn later ⇒ on top
            };

            var hit = GizmoMap.Presentation.DebugGizmoLayer.PickTopmostAnchorId(
                prims, new Vector2(100f, 50f), Zoom);

            Assert.Equal(1002L, hit!.Value);
        }

        /// <summary>
        /// ⭐⭐⭐ <b>UNFILTERED BY THE CAPTURE BINDING — this is the whole point.</b>
        /// 🔒 A picker holds exclusive focus so that nothing ELSE starts an interaction underneath it;
        /// ⛔ but it must still see what it is pointing at, or it can never pick. This rail pins that a
        /// capture binding in the frame does not blind the hit-test.
        /// </summary>
        [Fact]
        public void ACaptureBindingInTheFrameDoesNotBlindTheHitTest()
        {
            var binding = DebugPrimitive.MakeInputCaptureBinding(
                networkId: 4242, subElementId: 0, exclusive: true, wantsRawInput: true);

            var prims = new[] { binding, EntityBox(networkId: 7003, x: 100f, y: 50f) };

            var hit = GizmoMap.Presentation.DebugGizmoLayer.PickTopmostAnchorId(
                prims, new Vector2(100f, 50f), Zoom);

            Assert.NotNull(hit);          // 🔴 null here is the picker going blind again
            Assert.Equal(7003L, hit!.Value);
        }

        // ── S5 (DESIGN_Gizmo_Anchor_Identity.md §6) — THE EXCLUSIVE FILTER COMPARES THE NETWORK ID ──
        //
        // ⚠ These replace the interim S0 rails. S0 compared the WHOLE anchor (value + generation) as a
        //   stop-gap while two id domains still existed; S5 collapses identity to the NETWORK ID, so the
        //   generation is no longer part of the comparison and the rails say so in those terms.

        private const int EntityNetId = 4242;

        /// <summary>
        /// 🔴🔴🔴 <b>The defect, in S5 terms: a TOOL capture must not admit an ENTITY.</b>
        ///
        /// <para>📐 Tool ids and entity network ids now share ONE numeric space, so they are allocated
        /// disjointly — <c>GlobalGizmoManager.ToolAnchorIdBase</c> (§6.1). Before that, tool ids ran
        /// 1, 2, 3… and network ids 2, 3, 4…, so a global tool's exclusive binding admitted whichever
        /// entity's id collided, and the picker's click reached it: it dragged and got selected.</para>
        /// </summary>
        [Fact]
        public void AToolCaptureDoesNotAdmitAnEntity()
        {
            var prims = new[] { EntityBox(networkId: EntityNetId, x: 100f, y: 50f) };

            var hit = GizmoMap.Presentation.DebugGizmoLayer.PickTopmostAnchorIdUnderCapture(
                prims, new Vector2(100f, 50f), Zoom,
                exclusiveAnchorId: GizmoMap.Presentation.DebugGizmoLayer.ToolCaptureIdForTests(1));

            Assert.Null(hit);
        }

        /// <summary>
        /// ⭐⭐⭐ <b>The disjoint-range guarantee, asserted rather than assumed (§6.1).</b> A tool anchor id
        /// can never equal a plausible entity network id — <c>SequentialIdAllocator</c> starts at 2 and the
        /// editor's at 1000, while tool ids start above 2^40.
        /// </summary>
        [Fact]
        public void AToolAnchorIdCanNeverCollideWithAnEntityNetworkId()
        {
            long firstToolId = GizmoMap.Presentation.DebugGizmoLayer.ToolCaptureIdForTests(1);

            Assert.True(firstToolId > 1L << 39,
                $"tool ids must live in a disjoint high range; got {firstToolId}");
            Assert.True(firstToolId > 1_000_000_000L, "a network id could never reach the tool range");
        }

        /// <summary>
        /// ⭐⭐ <b>The counter-case, so the fix cannot over-filter.</b> An entity-scoped capture — what
        /// <c>DataDrivenGizmoSystem</c> emits, keyed by the entity's NETWORK id (S5) — must still admit
        /// that entity, or handle dragging breaks.
        /// </summary>
        [Fact]
        public void AnEntityCaptureStillAdmitsItsOwnEntity()
        {
            var prims = new[] { EntityBox(networkId: EntityNetId, x: 100f, y: 50f) };

            var hit = GizmoMap.Presentation.DebugGizmoLayer.PickTopmostAnchorIdUnderCapture(
                prims, new Vector2(100f, 50f), Zoom, exclusiveAnchorId: EntityNetId);

            Assert.NotNull(hit);
            Assert.Equal(EntityNetId, hit!.Value);
        }

        /// <summary>⭐ A capture for a DIFFERENT entity does not admit this one.</summary>
        [Fact]
        public void AnEntityCaptureDoesNotAdmitADifferentEntity()
        {
            var prims = new[] { EntityBox(networkId: EntityNetId, x: 100f, y: 50f) };

            var hit = GizmoMap.Presentation.DebugGizmoLayer.PickTopmostAnchorIdUnderCapture(
                prims, new Vector2(100f, 50f), Zoom, exclusiveAnchorId: EntityNetId + 1);

            Assert.Null(hit);
        }

        /// <summary>⭐ With NO capture binding the filter is inert — the unfiltered picker path.</summary>
        [Fact]
        public void WithNoCaptureBindingEveryEntityIsStillPickable()
        {
            var prims = new[] { EntityBox(networkId: EntityNetId, x: 100f, y: 50f) };

            var hit = GizmoMap.Presentation.DebugGizmoLayer.PickTopmostAnchorIdUnderCapture(
                prims, new Vector2(100f, 50f), Zoom, exclusiveAnchorId: null);

            Assert.NotNull(hit);
            Assert.Equal(EntityNetId, hit!.Value);
        }
    }
}
