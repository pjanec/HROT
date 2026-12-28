using System;
using System.Collections.Generic;
using System.Linq;
using Fdp.Core;
using Fdp.Presentation.Editing;
using Fdp.Toolkit.Replication;
using Hrot.Map.Definitions.Behavior;
using Hrot.Presentation.Behavior;
using Hrot.UI.Common.Panels;
using StructEdit.Core;
using Xunit;

namespace Hrot.Presentation.Tests.Behavior
{
    /// <summary>
    /// ⭐⭐ <c>CE-1023</c> (📄 <c>docs/DESIGN_Sensors_And_Doctrine.md</c> §7.6b) — THE ONE PARAMS FORM on a task (the Orders tab since P-7 7d; the retired mission panel before): a pick lands
    /// in the task's JSON through the task's scoped path, the form never rewrites a draft it only looked at, and every declared
    /// behaviour's params type draws. ⭐ The two pick rails are re-homed from <c>BehaviorUiCompilerTests</c> (CE-2023 ③, the
    /// compiled form deleted by CE-1023): the claim — a pick on a STRUCT contract reaches the JSON, not a copy — is the same.
    /// </summary>
    [Xunit.Collection(Hrot.Presentation.Tests.ImGuiTestCollection.Name)]   // ⭐ one global ImGui context
    public sealed class BehaviorParamsFormTests
    {
        private sealed class PickingContext : IMapPickContext
        {
            public int Entity;
            public PointLink? Location;
            public readonly List<string> AskedPaths = new();
            public bool IsPickPendingFor(string path) => false;
            public bool TryConsumeEntityPick(string path, out EntityRef picked)
            { AskedPaths.Add(path); picked = new EntityRef(Entity); return Entity != 0; }
            public bool TryConsumeLocationPick(string path, out PointLink location)
            { AskedPaths.Add(path); location = Location ?? default; return Location.HasValue; }
            public void RequestEntityPick(string path, string[]? filterPresets) { }
            public void RequestLocationPick(string path) { }
        }

        private static void DrawOneFrame(IEditSession session, IMapPickContext? picks)
        {
            var ctx = ImGuiNET.ImGui.CreateContext();
            ImGuiNET.ImGui.SetCurrentContext(ctx);
            var io = ImGuiNET.ImGui.GetIO();
            io.DisplaySize = new System.Numerics.Vector2(1024, 768);
            io.DeltaTime   = 1.0f / 60.0f;
            io.Fonts.AddFontDefault();
            io.Fonts.Build();
            try
            {
                ImGuiNET.ImGui.NewFrame();
                ImGuiNET.ImGui.Begin("CE1023");
                BehaviorParamsForm.DrawFields(session, picks);
                ImGuiNET.ImGui.End();
                ImGuiNET.ImGui.Render();
            }
            finally { ImGuiNET.ImGui.DestroyContext(ctx); }
        }

        /// <summary>⭐ <c>CE-4979</c> (walk 6 S-1) — the pick's other end: what the map hands back for <c>$.Sector</c>, and what it was asked for.</summary>
        private sealed class SectorContext : IMapPickContext
        {
            public Fdp.Toolkit.Vis2D.Gizmos.PickedSector? Picked;
            public (string Path, Fdp.Core.WorldPoint Apex, bool WithRange)? Asked;
            public bool IsPickPendingFor(string path) => false;
            public bool TryConsumeEntityPick(string path, out EntityRef picked) { picked = default; return false; }
            public bool TryConsumeLocationPick(string path, out PointLink location) { location = default; return false; }
            public void RequestEntityPick(string path, string[]? filterPresets) { }
            public void RequestLocationPick(string path) { }
            public void RequestSectorPick(string jsonPath, Fdp.Core.WorldPoint apex, bool withRange) => Asked = (jsonPath, apex, withRange);
            public bool TryConsumeSectorPick(string jsonPath, out Fdp.Toolkit.Vis2D.Gizmos.PickedSector sector)
            {
                sector = Picked ?? default;
                if (jsonPath != SectorPickRow.PickPath || Picked is null) return false;
                Picked = null; return true;
            }
        }

        private static EditNode FieldOf(IEditSession session, string name)
        {
            var root = session.Document.Root;
            return (root.Kind == EditNodeKind.SelectionRoot ? root.Children.First() : root).Children.Single(c => c.Name == name);
        }

        /// <summary>
        /// ⭐ <c>CE-4979</c> (walk 6 S-1; DESIGN_Orders_Params_Entity_Classes §14.6) — a platoon's Defend form offers <i>Pick sector on map</i>: disabled until the Position is set;
        /// the sector the map hands back is written into Left / Right / MaxRange in the form's buffer (so Apply commits it as one step) and read back as "300°→30° · 180 m".
        /// </summary>
        [Fact]
        public void CE4979_APlatoonsDefendForm_WritesThePickedSector_IntoLeftRightAndRange()
        {
            var session = BehaviorParamsForm.Open(ComponentEditServices.CreateBuilder().Build(), typeof(PlatoonDefendParamsJsonDto), "{}");
            var picks = new SectorContext();
            DrawOneFrame(session, picks);
            var row = BehaviorParamsForm.SectorRowFor(session);
            Assert.NotNull(row);
            Assert.False(row!.HasApex);   // no Position yet: the button waits for it

            FieldOf(session, nameof(PlatoonDefendParamsJsonDto.Position)).Binding!.SetBoxed(new PointLink(new Fdp.Core.WorldPoint(120f, 80f, 0f)));
            DrawOneFrame(session, picks);
            Assert.True(row.HasApex);
            Assert.Equal("not set", row.Readout);

            picks.Picked = new Fdp.Toolkit.Vis2D.Gizmos.PickedSector(300f, 30f, 180f);
            DrawOneFrame(session, picks);   // consumed by the row, written into the buffer
            DrawOneFrame(session, picks);
            var dto = (PlatoonDefendParamsJsonDto)session.Commit();
            Assert.Equal((300f, 30f, 180f), (dto.Left.Degrees, dto.Right.Degrees, dto.MaxRange));
            Assert.Equal("300°→30° · 180 m", row.Readout);
        }

        /// <summary>
        /// ⭐ <c>CE-4985</c> (T4b, NOTE_Coordinator_To_Ui_Sector_Range) — a re-pick ended with Enter (the banner: "Enter = no limit") clears the earlier range:
        /// the stored MaxRange is 0 and the row reads the bare arc. 🔴 Red-proof: write the range only when &gt; 0 (the old <c>SectorPickRow.Apply</c>) ⇒ 180 stays ⇒ red.
        /// </summary>
        [Fact]
        public void CE4985_ARePickEndedWithEnter_ClearsTheRange()
        {
            var session = BehaviorParamsForm.Open(ComponentEditServices.CreateBuilder().Build(), typeof(PlatoonDefendParamsJsonDto), "{}");
            var picks = new SectorContext();
            FieldOf(session, nameof(PlatoonDefendParamsJsonDto.Position)).Binding!.SetBoxed(new PointLink(new Fdp.Core.WorldPoint(120f, 80f, 0f)));
            DrawOneFrame(session, picks);
            picks.Picked = new Fdp.Toolkit.Vis2D.Gizmos.PickedSector(300f, 30f, 180f);
            DrawOneFrame(session, picks);
            picks.Picked = new Fdp.Toolkit.Vis2D.Gizmos.PickedSector(330f, 30f, 0f);   // the re-pick, Enter at the range step
            DrawOneFrame(session, picks);
            DrawOneFrame(session, picks);
            var dto = (PlatoonDefendParamsJsonDto)session.Commit();
            Assert.Equal((330f, 30f, 0f), (dto.Left.Degrees, dto.Right.Degrees, dto.MaxRange));
            Assert.Equal("330°→30°", BehaviorParamsForm.SectorRowFor(session)!.Readout);
        }

        /// <summary>
        /// ⭐ <c>CE-4986</c> (T4b) — after a pick writes the range, the <i>Max range</i> cell SHOWS it: it read the "default" placeholder (its text was formatted before the
        /// pick and never re-read) while the row said 180 m. 🔴 Red-proof: drop <c>Drawer?.ValuesWrittenOutside()</c> in <c>SectorPickRow.Apply</c> ⇒ the cell still reads default ⇒ red.
        /// </summary>
        [Fact]
        public void CE4986_AfterAPick_TheMaxRangeCell_ShowsThePickedRange()
        {
            var session = BehaviorParamsForm.Open(ComponentEditServices.CreateBuilder().Build(), typeof(PlatoonDefendParamsJsonDto), "{}");
            var picks = new SectorContext();
            FieldOf(session, nameof(PlatoonDefendParamsJsonDto.Position)).Binding!.SetBoxed(new PointLink(new Fdp.Core.WorldPoint(120f, 80f, 0f)));
            DrawOneFrame(session, picks);
            var range = FieldOf(session, nameof(PlatoonDefendParamsJsonDto.MaxRange));
            var drawer = BehaviorParamsForm.DrawerFor(session)!;
            string before = drawer.CellTextOf(range) ?? "";
            Assert.True(before == "0" || drawer.CellReadsDefault(range), $"before the pick Max range reads 0 or default (cell text '{before}')");   // the live path (DefendOrder) reads "default"; this DTO a bare 0 — either way, the pre-pick text

            picks.Picked = new Fdp.Toolkit.Vis2D.Gizmos.PickedSector(300f, 30f, 180.19757f);   // a click's range, unrounded (the coordinator's live check read 200.19757 in the field)
            DrawOneFrame(session, picks);   // the row (drawn after the Max range cell) consumes the pick
            DrawOneFrame(session, picks);   // the cell's next frame
            Assert.False(drawer.CellReadsDefault(range), "after the pick Max range does not read default");
            Assert.Equal("180", drawer.CellTextOf(range));   // whole metres
        }

        /// <summary>⭐ <c>CE-4979</c> — the pick is offered only where the behaviour READS the sector: the platoon (<c>plan.Area</c>) and, since behaviors' CE-2585
        /// (<c>d6edd7d65c</c>), the squad (its commander's engagement area); not the company (its Left / Right are "accepted — unused at this echelon", R-8300).</summary>
        [Fact]
        public void CE4979_OnlyADefendThatReadsItsSector_OffersThePick()
        {
            Assert.NotNull(SectorPickRow.For(typeof(PlatoonDefendParamsJsonDto)));
            Assert.NotNull(SectorPickRow.For(typeof(SquadDefendParamsJsonDto)));
            Assert.Null(SectorPickRow.For(typeof(CompanyDefendParamsJsonDto)));
            var company = BehaviorParamsForm.Open(ComponentEditServices.CreateBuilder().Build(), typeof(CompanyDefendParamsJsonDto), "{}");
            DrawOneFrame(company, new SectorContext());
            Assert.Null(BehaviorParamsForm.SectorRowFor(company));
            Assert.Equal("300°→30°", SectorPickRow.FormatReadout(-60f, 390f, 0f));   // normalised, no range when none
        }

        private sealed class PointContext : IMapPickContext
        {
            public PointLink? Picked;
            public bool IsPickPendingFor(string path) => false;
            public bool TryConsumeEntityPick(string path, out EntityRef picked) { picked = default; return false; }
            public bool TryConsumeLocationPick(string path, out PointLink location)
            {
                location = Picked ?? default;
                if (path != PointPickRow.PickPath || Picked is null) return false;
                Picked = null; return true;
            }
            public void RequestEntityPick(string path, string[]? filterPresets) { }
            public void RequestLocationPick(string path) { }
        }

        /// <summary>⭐ <c>CE-18077</c> (tutorial T60) — Fire at point keeps its place as three numbers: a pick writes x and y, and the height only when the pick has one.
        /// 🔴 Red-proof: drop <c>[PointFields]</c> from <c>FireAtPointParamsJsonDto</c> ⇒ the pick is never consumed ⇒ red.</summary>
        [Fact]
        public void CE18077_FireAtPoint_TakesItsPlaceFromTheMap()
        {
            var session = BehaviorParamsForm.Open(ComponentEditServices.CreateBuilder().Build(), typeof(FireAtPointParamsJsonDto), "{\"z\":2.5}");
            var picks = new PointContext { Picked = new PointLink(new Fdp.Core.WorldPoint(340f, 300f, 0f)) };
            DrawOneFrame(session, picks);
            var dto = (FireAtPointParamsJsonDto)session.Commit();
            Assert.Equal((340f, 300f, 2.5f), (dto.X, dto.Y, dto.Z));   // a 2-D click: the typed height stays
            session = BehaviorParamsForm.Open(ComponentEditServices.CreateBuilder().Build(), typeof(FireAtPointParamsJsonDto), "{}");
            picks.Picked = new PointLink(new Fdp.Core.WorldPoint(10f, 20f, 6f));
            DrawOneFrame(session, picks);
            dto = (FireAtPointParamsJsonDto)session.Commit();
            Assert.Equal((10f, 20f, 6f), (dto.X, dto.Y, dto.Z));
            Assert.Null(PointPickRow.For(typeof(SquadDefendParamsJsonDto)));   // its place is a PointLink, with its own pick

            session = BehaviorParamsForm.Open(ComponentEditServices.CreateBuilder().Build(), typeof(CarryCasualtyParamsJsonDto), "{}");   // no height field: the row follows y
            picks.Picked = new PointLink(new Fdp.Core.WorldPoint(7f, 8f, 3f));
            DrawOneFrame(session, picks);
            var carry = (CarryCasualtyParamsJsonDto)session.Commit();
            Assert.Equal((7f, 8f), (carry.X, carry.Y));
        }

        /// <summary>⭐ <c>CE-18094</c> (tutorial T87) — an order's place is a point field (Pick Map), never a bare <c>Vector3</c> typed as three numbers; the saved array reads as before.
        /// ⚠ Named here: the landing's lanes (a flotilla's play sends them to its boats) and the drone team's (left alone, R-4445).</summary>
        [Fact]
        public void CE18094_AnOrdersPlace_IsAPointField()
        {
            var bare = typeof(SupportByFireParamsJsonDto).Assembly.GetTypes().Where(t => t.IsDefined(typeof(ParamsDtoAttribute), false))
                .SelectMany(t => t.GetFields().Where(f => f.FieldType == typeof(System.Numerics.Vector3)).Select(f => t.Name + "." + f.Name)).OrderBy(x => x, StringComparer.Ordinal).ToArray();
            Assert.Equal(new[] { /* the landing's two Lanes became map points with drone's CE-15011 (merge 2026-12-27) */ "BoatWaveParamsJsonDto.Home", "BoatWaveParamsJsonDto.Lane", "DroneTeamParamsJsonDto.Strike", "DroneTeamParamsJsonDto.Watch" }, bare);
            var dto = System.Text.Json.JsonSerializer.Deserialize<SupportByFireParamsJsonDto>("{\"Position\":[1,2,3],\"Post1\":[4,5,6]}", Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
            Assert.Equal((new System.Numerics.Vector3(1, 2, 3), new System.Numerics.Vector3(4, 5, 6)), ((System.Numerics.Vector3)dto.Position, (System.Numerics.Vector3)dto.Post1));
        }

        /// <summary>⭐ <c>CE-18093</c> (tutorial T85) — Fire at target names its target "Target"; the saved key stays. 🔴 Red-proof: the suffix rule dropped ⇒ no label.</summary>
        [Fact]
        public void CE18093_ALinkField_IsNamedForTheUnit_NotForItsNetworkId()
        {
            var notes = new ParamFieldNotes();
            Assert.Equal("Target", notes.Label(typeof(FireAtTargetParamsJsonDto), nameof(FireAtTargetParamsJsonDto.TargetNetworkId)));
            Assert.Null(notes.Label(typeof(SuppressParamsJsonDto), nameof(SuppressParamsJsonDto.Target)));   // named well already
        }

        /// <summary>⭐ <c>CE-18090</c> (tutorial T84) — every params DTO that keeps a place as bare X / Y offers the map pick, so a new one cannot forget it.
        /// ⚠ <c>StopAtSignal</c> is a reaction a checkpoint sends; nobody authors it.</summary>
        [Fact]
        public void CE18090_EveryPlaceKeptAsNumbers_OffersTheMapPick()
        {
            var bare = typeof(FireAtPointParamsJsonDto).Assembly.GetTypes().Where(t => t.IsDefined(typeof(ParamsDtoAttribute), false)
                && t.GetField("X")?.FieldType == typeof(float) && t.GetField("Y")?.FieldType == typeof(float)).ToArray();
            Assert.Contains(typeof(BatonChargeParamsJsonDto), bare);
            Assert.Equal(new[] { nameof(StopAtSignalParamsJsonDto) }, bare.Where(t => PointPickRow.For(t) is null).Select(t => t.Name).ToArray());
        }

        /// <summary>⭐ <c>CE-4979</c> (the squad half, walk 6 S-1) — a squad's Defend form writes the picked arc and its range (behaviors reads <c>MaxRange</c>, 0 = no limit).
        /// 🔴 Red-proof: drop <c>[SectorFields]</c> from <c>SquadDefendParamsJsonDto</c> ⇒ no row ⇒ red.</summary>
        [Fact]
        public void CE4979_ASquadsDefendForm_WritesThePickedSector()
        {
            var session = BehaviorParamsForm.Open(ComponentEditServices.CreateBuilder().Build(), typeof(SquadDefendParamsJsonDto), "{}");
            var picks = new SectorContext();
            FieldOf(session, nameof(SquadDefendParamsJsonDto.Position)).Binding!.SetBoxed(new PointLink(new Fdp.Core.WorldPoint(10f, 20f, 0f)));
            DrawOneFrame(session, picks);
            var row = BehaviorParamsForm.SectorRowFor(session);
            Assert.NotNull(row);
            Assert.True(row!.HasApex);

            picks.Picked = new Fdp.Toolkit.Vis2D.Gizmos.PickedSector(45f, 135f, 90f);
            DrawOneFrame(session, picks);
            DrawOneFrame(session, picks);
            var dto = (SquadDefendParamsJsonDto)session.Commit();
            Assert.Equal((45f, 135f, 90f), (dto.Left.Degrees, dto.Right.Degrees, dto.MaxRange));
        }

        /// <summary>⭐ <c>CE-4981</c> (walk 6 S-3) — the NoFire areas are a LIST of area pickers on both Defend forms, narrowed to drawn areas (tactical graphics):
        /// the field's <c>[MapPickableEntity]</c> rides on the list and on each element (StructEdit passes it down), which is what the entity chip reads.</summary>
        [Fact]
        public void CE4981_BothDefendForms_OfferNoFireAreas_PickedFromTheDrawnAreas()
        {
            foreach (var type in new[] { typeof(SquadDefendParamsJsonDto), typeof(PlatoonDefendParamsJsonDto) })
            {
                var session = BehaviorParamsForm.Open(ComponentEditServices.CreateBuilder().Build(), type, "{}");
                var field = FieldOf(session, "NoFire");
                Assert.Equal(typeof(Fdp.Toolkit.Replication.EntityLink[]), field.ClrType);
                var pickable = Assert.Single(field.Metadata.CustomAttributes.OfType<Fdp.Toolkit.Behavior.Attributes.MapPickableEntityAttribute>());
                Assert.Equal(new[] { "tactical_graphics" }, pickable.FilterPresets);

                // ⭐ the list starts NULL and must still take an area: StructEdit binds an empty container (🔴 red before: no binding ⇒ a fixed list, no Add)
                var ops = Assert.IsAssignableFrom<StructEdit.Core.IContainerOps>(field.Binding);
                Assert.True(ops.CanInsertRemove);
                ops.Insert(0, new EntityLink(new EntityRef(42)));
                var noFire = (EntityLink[]?)type.GetField("NoFire")!.GetValue(session.Commit());
                Assert.Equal(42, Assert.Single(noFire!).Ref.NetworkId);
                var s2 = BehaviorParamsForm.Open(ComponentEditServices.CreateBuilder().Build(), type, "{\"NoFire\":[42]}");
                var el = Assert.Single(FieldOf(s2, "NoFire").Children);
                Assert.Equal(new[] { "tactical_graphics" }, Assert.Single(el.Metadata.CustomAttributes.OfType<Fdp.Toolkit.Behavior.Attributes.MapPickableEntityAttribute>()).FilterPresets);   // what the element's chip filters by (🔴 red before: the custom-editor path dropped it)
            }
        }

        /// <summary>⭐ <c>CE-15024</c> (T80) / <c>CE-13273</c> — an order whose place is bare X / Y (/ Z) numbers takes it from the map through the ONE point row, in one edit,
        /// rounded to 0.1 m; the height is written because the pick has one. 🔴 Red-proof: <c>drawer.AfterField = point.AfterField</c> not set ⇒ the pick is never consumed ⇒ 0 stays ⇒ red.</summary>
        [Fact]
        public void CE15024_BareXYNumbers_ArePickedOnTheMap_InOneEdit()
        {
            var bare = new[] { typeof(FireAtPointParamsJsonDto), typeof(SuppressParamsJsonDto), typeof(BatonChargeParamsJsonDto), typeof(CarryCasualtyParamsJsonDto), typeof(DoorLocksmithParamsJsonDto) };
            foreach (var type in bare)
            {
                var session = BehaviorParamsForm.Open(ComponentEditServices.CreateBuilder().Build(), type, "{}");
                var picks = new PickingContext { Location = new PointLink(new Fdp.Core.WorldPoint(299.04f, 252.06f, 0.43f)) };
                DrawOneFrame(session, picks);
                Assert.Contains(PointPickRow.PickPath, picks.AskedPaths);
                var dto = session.Commit();
                Assert.Equal(299.0f, (float)type.GetField("X")!.GetValue(dto)!, 0.001f);   // a click is not finer than 0.1 m
                Assert.Equal(252.1f, (float)type.GetField("Y")!.GetValue(dto)!, 0.001f);
                if (type.GetField("Z") is { } z) Assert.Equal(0.4f, (float)z.GetValue(dto)!, 0.001f);
            }
            Assert.Null(PointPickRow.For(typeof(FireAtTargetParamsJsonDto)));
        }

        /// <summary>⭐ P-7 7d — the pick scope of a task's form (what the retired <c>Task0</c> answered): a field <c>X</c> picks at <c>$.tasks[0].X</c>.</summary>
        private const string Task0 = "$.tasks[0]";

        /// <summary>⭐ P-7 7d — a task's params form, built the way the Orders tab builds it (one editor over the shared edit service, the host's lookup — here the declared contracts).
        /// Null when the behaviour has no params type.</summary>
        private static BehaviorParamsEditor? TryFormOf(string behaviour, string json)
        {
            var type = BehaviorParamsForm.ParamsTypeOf(behaviour, null);
            if (type == null) return null;
            var form = new BehaviorParamsEditor(Fdp.Presentation.Editing.ComponentEditServices.CreateBuilder().Build());
            form.Sync(type, json);
            return form;
        }

        private static BehaviorParamsEditor FormOf(string behaviour, string json) => TryFormOf(behaviour, json)!;

        [Fact]
        public void CE1023_AnEntityPick_LandsInTheTasksJson_AtTheTasksScopedPath()
        {
            Assert.True(typeof(FireAtTargetParamsJsonDto).IsValueType);
            var form = FormOf(FireAtTargetParamsJsonDto.BehaviorId, "{\"targetNetworkId\":42,\"maxRounds\":5,\"cooldownSeconds\":1.0}");
            var ctx  = new PickingContext { Entity = 99 };

            DrawOneFrame(form.Session!, new ScopedMapPickContext(ctx, Task0));
            string? json = form.Edited();

            Assert.NotNull(json);
            Assert.Contains("\"targetNetworkId\":99", json);
            Assert.Contains("\"maxRounds\":5", json);
            Assert.Contains("$.tasks[0].TargetNetworkId", ctx.AskedPaths);   // ⭐ the task's scope — the path the broker keys on
        }

        [Fact]
        public void CE1023_ALocationPick_LandsInTheTasksJson()
        {
            Assert.True(typeof(MoveToLocationParamsJsonDto).IsValueType);
            var form = FormOf(MoveToLocationParamsJsonDto.BehaviorId, "{\"target\":[1,2,0],\"speed\":5}");

            DrawOneFrame(form.Session!, new ScopedMapPickContext(new PickingContext { Location = new PointLink(new Fdp.Core.WorldPoint(50.5f, 14.25f, 0f)) },
                                                                Task0));
            string? json = form.Edited();

            Assert.NotNull(json);
            Assert.Contains("\"target\":[50.5, 14.25, 0]", json);
            Assert.Contains("\"speed\":5", json);
        }

        /// <summary>⭐ F4 — opening (and drawing with no edit) never rewrites the draft; an OUTSIDE change reopens; the form's own
        /// commit does not.</summary>
        [Fact]
        public void CE1023_TheForm_NeverRewritesADraftItOnlyLookedAt_AndFollowsAnOutsideChange()
        {
            var form = FormOf(FireAtTargetParamsJsonDto.BehaviorId, "{\"targetNetworkId\":42}");
            var first = form.Session;
            DrawOneFrame(form.Session!, picks: null);
            Assert.Null(form.Edited());

            form.Sync(typeof(FireAtTargetParamsJsonDto), "{\"targetNetworkId\":42}");
            Assert.Same(first, form.Session);                                           // same JSON: kept (an edit in progress survives)

            form.Sync(typeof(FireAtTargetParamsJsonDto), "{\"targetNetworkId\":7}");   // a snapshot sync from outside
            Assert.NotSame(first, form.Session);
            Assert.Contains("\"targetNetworkId\":7", BehaviorParamsForm.CommitToJson(form.Session!, typeof(FireAtTargetParamsJsonDto)));

            var second = form.Session;
            DrawOneFrame(second!, new PickingContext { Entity = 11 });
            string? own = form.Edited();
            Assert.Contains("\"targetNetworkId\":11", own);
            form.Sync(typeof(FireAtTargetParamsJsonDto), own);                          // the panel writes the edit back to the draft
            Assert.Same(second, form.Session);                                          // its own commit: not reopened
        }

        /// <summary>
        /// ⭐ R-137 guard — every declared behaviour's params type opens and draws in THE form (the deleted compiled form drew only
        /// float/double/int/long/bool/EntityRef/PickableGeoPoint properties; a type it could not draw fell to raw JSON).
        /// </summary>
        [Fact]
        public void CE1023_EveryDeclaredBehavioursParams_OpenAndDraw()
        {
            var behaviours = ParamsDtoRegistry.Default.Behaviors;
            Assert.NotEmpty(behaviours);
            foreach (var d in behaviours)
            {
                var form = TryFormOf(d.Name, "{}");
                Assert.True(form?.Session != null, $"{d.Name}: no form for {d.ParamsType.Name}");
                DrawOneFrame(form!.Session!, new PickingContext());
                Assert.Null(form.Edited());
            }
        }

        [Fact]
        public void CE1023_TheScopedContext_RewritesAFormPath_IntoItsScope()
        {
            var ctx = new PickingContext();
            var scoped = new ScopedMapPickContext(ctx, "$.tasks[3]");
            Assert.Equal("$.tasks[3].Vehicle", scoped.Path("$.Vehicle"));
            Assert.Equal("$.tasks[3]", scoped.Path("$"));
            scoped.TryConsumeEntityPick("$.Vehicle", out _);
            Assert.Equal("$.tasks[3].Vehicle", ctx.AskedPaths.Single());
        }


        // ── CE-1061 U5b (§13.10c E1/E2): an asset's params defaults ─────────────────────────────

        public struct DefaultsRailDto
        {
            public float Radius = 1.5f;
            public int Rounds = 4;
            public DefaultsRailDto() { }
        }

        private static void SetField(IEditSession session, string name, object value)
        {
            var root = session.Document.Root;
            var fields = root.Kind == EditNodeKind.SelectionRoot ? root.Children.First() : root;
            fields.Children.Single(c => c.Name == name).Binding!.SetBoxed(value);
        }

        /// <summary>⭐ <c>CE-4970</c> (LC-44) — a number the DTO documents as "0 = …" reads <i>default</i> while it is 0, in the ONE form's text cell (CE-4955 reached only
        /// <c>NumberInput</c>, which a number cell never calls, and Hrot.Core shipped no XML doc, so <i>Squad defend</i>'s Search radius read a bare "0"); a typed value shows as itself.
        /// 🔴 Red-proof (compile): <c>TextOf</c> without the zero-default branch ⇒ the cell holds "0" ⇒ red.</summary>
        /// <summary>⭐ CE-4970 (LC-44), found live — the editor HOT-SWAPS <c>Hrot.AI.Behaviors</c> (the order DTOs), loading it from a stream: its
        /// <c>Location</c> is empty, so the notes found no XML doc and every params field lost its help and its "default". The doc of an assembly
        /// loaded that way is found by its name in the app's folder. ⚠ The rail loads <c>NodeEditor.Primitives</c> (no registry scans it): a second
        /// <c>Hrot.Core</c> in the process makes <c>ParamsDtoRegistry</c> see every DTO twice.
        /// 🔴 Red-proof (compile): <c>DocPathOf</c> by <c>Location</c> only ⇒ ".xml" ⇒ red.</summary>
        [Fact]
        public void CE4970_AHotSwappedAssembly_StillFindsItsXmlDoc()
        {
            var onDisk = typeof(NodeEditor.Primitives.NodeId).Assembly;
            Assert.Equal(System.IO.Path.ChangeExtension(onDisk.Location, ".xml"), ParamFieldNotes.DocPathOf(onDisk));
            var alc = new System.Runtime.Loader.AssemblyLoadContext("ce4970-hot-swap", isCollectible: true);
            try
            {
                using var fs = System.IO.File.OpenRead(onDisk.Location);
                var swapped = alc.LoadFromStream(fs);
                Assert.Equal("", swapped.Location);                                                      // as the hot reload loads it
                string path = ParamFieldNotes.DocPathOf(swapped);
                Assert.True(System.IO.File.Exists(path), path);
            }
            finally { alc.Unload(); }
        }

        [Fact]
        public void CE4970_AZeroThatMeansDefault_ReadsDefault_InTheNumberCell_UntilAValueIsTyped()
        {
            var session = BehaviorParamsForm.Open(ComponentEditServices.CreateBuilder().Build(), typeof(SquadDefendParamsJsonDto), "{}");
            DrawOneFrame(session, null);
            var drawer = BehaviorParamsForm.DrawerFor(session)!;
            var root = session.Document.Root;
            var fields = root.Kind == EditNodeKind.SelectionRoot ? root.Children.First() : root;
            var radius = fields.Children.Single(c => c.Name == nameof(SquadDefendParamsJsonDto.SearchRadius));
            Assert.True(drawer.CellReadsDefault(radius), $"Search radius at 0 reads 'default' (cell text '{drawer.CellTextOf(radius)}')");
            var set = BehaviorParamsForm.Open(ComponentEditServices.CreateBuilder().Build(), typeof(SquadDefendParamsJsonDto), "{\"SearchRadius\":8}");   // a stored value reads as itself
            DrawOneFrame(set, null);
            var setRoot = set.Document.Root;
            var setRadius = (setRoot.Kind == EditNodeKind.SelectionRoot ? setRoot.Children.First() : setRoot).Children.Single(c => c.Name == nameof(SquadDefendParamsJsonDto.SearchRadius));
            Assert.False(BehaviorParamsForm.DrawerFor(set)!.CellReadsDefault(setRadius));
            Assert.Equal("8", BehaviorParamsForm.DrawerFor(set)!.CellTextOf(setRadius));
        }

        /// <summary>⭐ <c>CE-1061</c> U5b (acceptance 4) — the form opens on the EFFECTIVE value (the DTO's initialisers, the asset's
        /// overrides on top); editing one field writes ONLY that key; Reset removes it; the form's own commit does not reopen the session,
        /// an outside change (an undo) does.</summary>
        [Fact]
        public void CE1061_EditingADefault_WritesOnlyThatKey_AndResetRemovesIt()
        {
            var model = new ParamsDefaultsModel(ComponentEditServices.CreateBuilder().Build());
            model.Sync(typeof(DefaultsRailDto), "{\"radius\":2.5}");
            var opened = (DefaultsRailDto)model.Session!.Commit();
            Assert.Equal((2.5f, 4), (opened.Radius, opened.Rounds));          // override on top of the initialiser
            Assert.True(model.IsOverridden("Radius"));
            Assert.False(model.IsOverridden("Rounds"));
            Assert.False(model.TryEdited(out _, out _));                       // nothing edited yet

            SetField(model.Session, "Rounds", 7);
            Assert.True(model.TryEdited(out var json, out var field));
            Assert.Equal("Rounds", field);
            var written = System.Text.Json.Nodes.JsonNode.Parse(json!)!.AsObject();
            Assert.Equal(new[] { "radius", "Rounds" }, written.Select(kv => kv.Key));   // the old override + ONLY the edited key
            Assert.Equal(7, (int)written["Rounds"]!);

            var session = model.Session;
            model.Sync(typeof(DefaultsRailDto), json);                         // the asset now holds the form's own commit
            Assert.Same(session, model.Session);                               // not reopened (a drag keeps its widget)

            Assert.Equal("{\"Rounds\":7}", model.Without("Radius"));          // Reset Radius: its key goes, the DTO default returns
            Assert.Null(new ParamsDefaultsModel(ComponentEditServices.CreateBuilder().Build()).Without("Radius"));

            model.Sync(typeof(DefaultsRailDto), "{\"radius\":2.5}");          // an outside change (an undo)
            Assert.NotSame(session, model.Session);
            Assert.Equal(4, ((DefaultsRailDto)model.Session!.Commit()).Rounds);
        }

        /// <summary>⭐ CE-3384 — an override is a DIFFERENCE: a value written equal to the DTO's own default drops the key (what the table's ↺ writes), and the model offers the struct table its defaults.</summary>
        [Fact]
        public void CE3384_AValueEqualToTheDtoDefault_IsNoOverride_AndTheModelOffersTheTableItsDefaults()
        {
            var model = new ParamsDefaultsModel(ComponentEditServices.CreateBuilder().Build());
            model.Sync(typeof(DefaultsRailDto), "{\"radius\":2.5}");
            Assert.NotNull(model.Defaults);
            var radius = (model.Session!.Document.Root.Kind == EditNodeKind.SelectionRoot ? model.Session.Document.Root.Children.First() : model.Session.Document.Root).Children.Single(c => c.Name == "Radius");
            Assert.True(model.Defaults!.TryGetDefault(radius, out var d)); Assert.Equal(1.5f, d);
            SetField(model.Session, "Radius", 1.5f);                           // ↺: the default written back
            Assert.True(model.TryEdited(out var json, out _));
            Assert.Null(json);                                                  // no override is left
            Assert.False(model.IsOverridden("Radius"));
        }

        // ── ⭐ CE-4955 (LC-27) — units, help, "default", "A or B", what does not apply, and no clipped Pick ───────────────────────────

        private struct NotesDto
        {
            [StructEdit.Core.Attributes.EditDoc("How fast (m/s); 0 = the play's default. Anything more is detail.")] public float Speed;
            public float SearchRadius;
            public int Count;
            [Hrot.Map.Definitions.Behavior.Orders.RequiredAnyOf("G")] public EntityLink Target;
            [Hrot.Map.Definitions.Behavior.Orders.RequiredAnyOf("G")] public PointLink Position;
            public int Lights;
        }

        /// <summary>⭐ CE-6676 — a tooltip carries no design citation: the MoveToLocation doc leaked "(rules §9.8.0, )".</summary>
        [Fact]
        public void CE6676_TheHelpCitesNoDesign()
        {
            var help = ParamFieldNotes.FirstSentence("\u2B50 S0 item 5 (DESIGN_Scenario_Rules §9.8.0, SR-135) — WHERE to go: one place. More.");
            Assert.Equal("WHERE to go: one place.", help);
        }

        /// <summary>⭐ CE-4955 — what the notes say: the unit (from the doc, else the name), the first sentence as the help, a documented "0 =" reads <i>default</i> (a plain count does not), a
        /// <c>[RequiredAnyOf]</c> pair is labelled as "or", and <i>Lights</i> is hidden for a man (DIS kind 3) but not for a vehicle or when no unit is known.
        /// 🔴 Red-proof (compiles): <c>ZeroReadsDefault</c> returning false ⇒ the "default" assert fails.</summary>
        [Fact]
        public void CE4955_TheNotes_GiveUnitsHelpDefaultOrLabelsAndWhatDoesNotApply()
        {
            var n = new ParamFieldNotes();
            var t = typeof(NotesDto);
            Assert.Equal("m/s", n.Unit(t, "Speed"));
            Assert.Equal("m", n.Unit(t, "SearchRadius"));
            Assert.Null(n.Unit(t, "Count"));
            Assert.Equal("How fast (m/s); 0 = the play's default.", n.Help(t, "Speed"));
            Assert.True(n.ZeroReadsDefault(t, "Speed"));
            Assert.False(n.ZeroReadsDefault(t, "Count"));
            Assert.Equal("Target (or position)", n.Label(t, "Target"));
            Assert.Equal("Position (or target)", n.Label(t, "Position"));
            Assert.False(n.Hidden(t, "Lights"));                                                   // no unit known: nothing hidden
            n.HasUnit = true; n.Dis = new Fdp.Core.DISEntityType { Kind = 3, Domain = 1, Category = 1 };
            Assert.True(n.Hidden(t, "Lights")); Assert.False(n.Hidden(t, "Speed"));                // a man has no lights
            n.Dis = new Fdp.Core.DISEntityType { Kind = 1, Domain = 1, Category = 1 };
            Assert.False(n.Hidden(t, "Lights"));                                                   // a vehicle has
            Fdp.Presentation.Editing.NumberInput.ZeroReads = "default";
            try { Assert.Equal("default", Fdp.Presentation.Editing.NumberInput.FormatOf(0, "m")); Assert.Equal("%g m", Fdp.Presentation.Editing.NumberInput.FormatOf(5, "m")); }
            finally { Fdp.Presentation.Editing.NumberInput.ZeroReads = null; }
        }

        /// <summary>Draws the form <paramref name="frames"/> times in a window <paramref name="width"/> wide (no scrollbar) and answers the cursor's height (the form's drawn height); a rail reads <c>KitProbe</c> for the Pick Map button's rect.</summary>
        private static (float OverflowX, float Height) DrawAt(IEditSession session, IMapPickContext picks, float width, Fdp.Core.DISEntityType? unit = null, int frames = 3)
        {
            var ctx = ImGuiNET.ImGui.CreateContext();
            ImGuiNET.ImGui.SetCurrentContext(ctx);
            var io = ImGuiNET.ImGui.GetIO();
            io.DisplaySize = new System.Numerics.Vector2(1024, 768); io.DeltaTime = 1f / 60f;
            io.Fonts.AddFontDefault(); io.Fonts.Build();
            float over = 0, h = 0;
            try
            {
                for (int f = 0; f < frames; f++)
                {
                    ImGuiNET.ImGui.NewFrame();
                    ImGuiNET.ImGui.SetNextWindowPos(new System.Numerics.Vector2(0, 0)); ImGuiNET.ImGui.SetNextWindowSize(new System.Numerics.Vector2(width, 600));
                    ImGuiNET.ImGui.Begin("CE4955", ImGuiNET.ImGuiWindowFlags.NoScrollbar | ImGuiNET.ImGuiWindowFlags.NoMove);
                    BehaviorParamsForm.DrawFields(session, picks, "p", unit: unit);
                    over = ImGuiNET.ImGui.GetScrollMaxX(); h = ImGuiNET.ImGui.GetCursorPosY();
                    ImGuiNET.ImGui.End(); ImGuiNET.ImGui.Render();
                }
            }
            finally { ImGuiNET.ImGui.DestroyContext(ctx); }
            return (over, h);
        }

        /// <summary>⭐ CE-4955 — a place field's row (radios · x y z · Pick Map · List…) at the panel's MINIMUM width overflows nothing: it wraps (the buttons were clipped at the edge).
        /// 🔴 Red-proof (compiles): <c>wrap = false</c> in <c>DrawPointLink</c> ⇒ the button ends past the panel ⇒ red.</summary>
        [Fact]
        public void CE4955_APlaceRow_AtTheMinimumPanelWidth_OverflowsNothing()
        {
            var form = FormOf(MoveToLocationParamsJsonDto.BehaviorId, "{\"target\":[1,2,0],\"speed\":5}");
            var picks = new ScopedMapPickContext(new PickingContext(), Task0);
            DrawAt(form.Session!, picks, 320f);
            Assert.True(NodeEditor.Core.Widgets.KitProbe.TryGet(NodeEditor.Core.Widgets.KitProbe.PickMap, out _, out var max), "the Pick Map button was drawn");
            Assert.True(max.X <= 320f - 4f, $"the Pick Map button ends at x={max.X:0} in a 320 px panel — clipped");
        }

        /// <summary>⭐ CE-4955 — a field that does not apply to this unit is not drawn: the form is shorter for a man than for a vehicle (<i>Lights</i> row).</summary>
        [Fact]
        public void CE4955_AFieldThatDoesNotApplyToTheUnit_IsNotDrawn()
        {
            var type = typeof(NotesDto);
            var svc = Fdp.Presentation.Editing.ComponentEditServices.CreateBuilder().Build();
            var man = BehaviorParamsForm.Open(svc, type, "{}"); var vehicle = BehaviorParamsForm.Open(svc, type, "{}");
            var picks = new ScopedMapPickContext(new PickingContext(), Task0);
            var (_, hMan) = DrawAt(man, picks, 600f, new Fdp.Core.DISEntityType { Kind = 3, Domain = 1, Category = 1 });
            var (_, hVehicle) = DrawAt(vehicle, picks, 600f, new Fdp.Core.DISEntityType { Kind = 1, Domain = 1, Category = 1 });
            Assert.True(hMan < hVehicle, $"man {hMan} should be shorter than vehicle {hVehicle}");
        }

        /// <summary>⭐ CE-18034 (tutorial) — a task's own fields say where they are, by the label a person reads, ONLY while a host asked for the layout; clearing forgets them, so no other form inherits a stale
        /// rectangle. 🔴 Red-proof (compiles): <c>ClearLastFieldRects</c> doing nothing ⇒ the second half is red.</summary>
        [Fact]
        public void CE18034_ATasksFields_PublishTheirRectangles_OnlyWhenAsked_AndAreForgottenWhenCleared()
        {
            var session = BehaviorParamsForm.Open(ComponentEditServices.CreateBuilder().Build(), typeof(SquadDefendParamsJsonDto), "{}");
            bool was = BehaviorParamsForm.CaptureLayout;
            try
            {
                BehaviorParamsForm.CaptureLayout = true;
                DrawOneFrame(session, null);
                Assert.Contains(BehaviorParamsForm.LastFieldRects, r => r.Label == "Position");
                Assert.All(BehaviorParamsForm.LastFieldRects, r => Assert.True(r.Label.Length > 0 && r.Max.X > r.Min.X && r.Max.Y > r.Min.Y, $"{r}"));
                BehaviorParamsForm.ClearLastFieldRects();
                Assert.Empty(BehaviorParamsForm.LastFieldRects);
                BehaviorParamsForm.CaptureLayout = false;
                DrawOneFrame(session, null);
                Assert.Empty(BehaviorParamsForm.LastFieldRects);
            }
            finally { BehaviorParamsForm.CaptureLayout = was; BehaviorParamsForm.ClearLastFieldRects(); }
        }
    }
}
