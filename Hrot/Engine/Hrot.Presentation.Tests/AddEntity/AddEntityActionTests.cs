using System.Linq;
using System.Text.Json;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Tkb;
using Hrot.Common.Constants;
using Hrot.Common.Interactions;
using Hrot.Core.Mission;
using Hrot.Map.Common;
using Hrot.Map.Definitions.Tkb;
using Hrot.Presentation.Systems;
using Hrot.UI.Common.AddEntity;
using Hrot.UI.Common.Facades;
using NodeEditor.Core.Interfaces;
using NodeEditor.UI.Picker;
using Xunit;

namespace Hrot.Presentation.Tests.AddEntity;

/// <summary>
/// ⭐ <c>CE-1017</c> S3 — the empty-map <c>Add Entity</c> submenu: a menu item → the type picker → the picked
/// type's tool armed with the menu's side. 📄 docs/DESIGN_Add_Entity_Picker.md D4, D6, D9 and the §3 sequence.
/// </summary>
public sealed class AddEntityActionTests
{
    private sealed class RecordingSpawn : ISpawnController
    {
        public readonly List<string> Calls = new();
        public void StartPlacementMode(long tkbType, string? initialPropertiesJson = null) => Calls.Add($"point {tkbType} {initialPropertiesJson}");
        public void StartAreaAuthoringMode(string styleOverrideJson = "") => Calls.Add("area");
        public void StartAreaAuthoringMode(long tkbType, string styleOverrideJson = "") => Calls.Add($"area:{tkbType}");
        public void StartRouteAuthoringMode() => Calls.Add("route");
        public void StartZoneAuthoringMode(string styleOverrideJson = "") => Calls.Add("zone");
    }

    private sealed class Rig
    {
        public readonly TkbDatabase Tkb = new();
        public readonly RecordingSpawn Spawn = new();
        public PickerRequest? Request;
        public Action<PickerResult>? OnChosen;
        public string? Suspended;
        public bool HasPicker = true;
        public readonly AddEntityAction Action;

        public Rig(GalleryData? gallery = null)
        {
            NedTkbCatalog.RegisterAll(Tkb);
            Action = new AddEntityAction(
                () => Tkb,
                () => HasPicker ? (req, cb) => { Request = req; OnChosen = cb; } : null,
                () => Spawn,
                () => Suspended, gallery: () => gallery);
        }

        public void Pick(string name)
        {
            var entry = Request!.ItemsProvider().Single(e => e.Name == name);
            OnChosen!(new PickerResult(new[] { entry }));
        }
    }

    [Fact]
    public void CE1017_HostileMenuItem_OpensTheTreePicker_AndThePickArmsAHostilePointTool()
    {
        var rig = new Rig();
        var actions = new GlobalActionRegistry();
        rig.Action.RegisterOn(actions);

        Assert.True(actions.TryGetHandler(GlobalActionIds.AddEntityHostile, out var handler));
        handler(null!, Entity.Null);

        Assert.NotNull(rig.Request);
        Assert.Equal(PickerLayout.Tree, rig.Request!.Layout);
        Assert.True(rig.Request.FoldSingleChildFolders);
        Assert.True(rig.Request.ShowPreview);
        Assert.DoesNotContain(rig.Request.ItemsProvider(), e => e.Category == EntityTypeCatalog.MapGraphicsFolder);
        Assert.Empty(rig.Spawn.Calls);   // 🔒 D4: nothing is created or armed before the pick

        rig.Pick("T-72");

        Assert.Equal($"point {TkbEntityTypes.Tank_T72} {{\"Affiliation\":\"FORCE_OPPOSING\"}}", Assert.Single(rig.Spawn.Calls));
    }

    // ── ⭐ CE-4142 GL4 — the gallery request ────────────────────────────────────

    [Fact]
    public void CE4142_GL4_WithGalleryData_TheMenuOpensTheGallery_GridSidebarPanePlaceAndRememberedSize()
    {
        var rig = new Rig(EntityTypeCatalogTests.ShippedGallery());
        Assert.True(rig.Action.Open(GlobalActionIds.AddEntityHostile));
        var r = rig.Request!;

        Assert.Equal(PickerLayout.Grid, r.Layout);
        Assert.Equal(new[] { PickerLayout.Tree, PickerLayout.Grid }, r.LayoutChoices);   // List ⇄ Thumbnails, remembered per ContextKey by the view store
        Assert.NotNull(r.GroupSidebar);
        Assert.Equal("Recent & favourites", r.GroupSidebar!.RecentGroup);
        Assert.Equal("Recent & favourites", r.GroupSidebar.Order[0]);
        Assert.Equal(GalleryGroups.OtherName, r.GroupSidebar.Order[^1]);
        Assert.True(r.ShowSidePane);
        Assert.NotNull(r.DrawPane);
        Assert.Equal(new System.Numerics.Vector2(1100f, 700f), r.DefaultSize);
        var place = Assert.Single(r.Actions!);
        Assert.Equal(("place", "Place on map", true), (place.Id, place.Label, place.IsDefault));
        Assert.Equal("add-entity/gallery-types", r.ContextKey);

        // rows: Group/Chip categories, the tile line, side-bearing only
        var rows = r.ItemsProvider().ToList();
        var t72 = rows.Single(e => e.Name == "T-72");
        Assert.Equal("Ground vehicles/Tank", t72.Category);
        Assert.Contains("Tank", t72.Description);
        Assert.DoesNotContain(rows, e => e.Category!.StartsWith("Areas"));
    }

    /// <summary>
    /// ⭐ CE-4271 ④ (docs/DESIGN_Add_Entity_Picker.md §2j) — THE MEASUREMENT: does a RUNNING editor's Add Entity picker show a picture written after it started? ✅ <b>Yes, with no reload route.</b> 📐 The catalogue is re-resolved on EVERY open
    /// (<c>AddEntityAction.RequestFor</c> → <c>BuildGalleryRequest</c> → <c>EntityTypeCatalog.Build</c> → <c>ThumbnailMap.Resolve</c>'s <c>File.Exists</c>), and a loose <c>generated/&lt;stem&gt;.png</c> that did not exist at the first open
    /// was never OFFERED as a key, so the image cache holds no remembered failure for it. ⚠ The one thing a running picker does NOT see is a file REPLACED at the same path (the cache keeps its texture by key until restart).
    /// </summary>
    [Fact]
    public void CE4271_ARunningPicker_SeesAPictureWrittenAfterItStarted_TheCatalogIsReResolvedOnEveryOpen()
    {
        string dir = Path.Combine(Path.GetTempPath(), "hrot-ce4271-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var rig = new Rig(new GalleryData(EntityTypeCatalogTests.ShippedGallery().Groups, ThumbnailMap.Empty(dir)));
            Assert.True(rig.Action.Open(GlobalActionIds.AddEntityHostile));
            Assert.Null(rig.Request!.ItemsProvider().Single(e => e.Name == "T-72").ImageKey);        // nothing yet: the glyph

            Directory.CreateDirectory(Path.Combine(dir, "generated"));
            File.WriteAllBytes(Path.Combine(dir, "generated", "T-72.png"), new byte[] { 1 });          // a capture lands while the editor runs

            Assert.True(rig.Action.Open(GlobalActionIds.AddEntityHostile));                            // the next open of the SAME running action
            Assert.EndsWith("T-72.png", rig.Request!.ItemsProvider().Single(e => e.Name == "T-72").ImageKey);
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void CE4142_GL4_PlaceOnMap_ArmsExactlyAsTheTreePickDid_AnotherActionDoesNot()
    {
        var rig = new Rig(EntityTypeCatalogTests.ShippedGallery());
        rig.Action.Open(GlobalActionIds.AddEntityHostile);
        var entry = rig.Request!.ItemsProvider().Single(e => e.Name == "T-72");

        rig.OnChosen!(new PickerResult(new[] { entry }) { ActionId = "something-else" });
        Assert.Empty(rig.Spawn.Calls);

        rig.OnChosen!(new PickerResult(new[] { entry }) { ActionId = AddEntityAction.PlaceActionId });
        Assert.Equal($"point {TkbEntityTypes.Tank_T72} {{\"Affiliation\":\"FORCE_OPPOSING\"}}", Assert.Single(rig.Spawn.Calls));
    }

    [Fact]
    public void CE4142_GL4_MapGraphicsGallery_GroupsTheGraphics_AndFireLineCannotBePlaced()
    {
        var rig = new Rig(EntityTypeCatalogTests.ShippedGallery());
        rig.Action.Open(GlobalActionIds.AddMapGraphic);
        var r = rig.Request!;

        Assert.Equal("add-entity/gallery-graphics", r.ContextKey);
        var rows = r.ItemsProvider().ToList();
        Assert.Equal("Areas & routes", rows.Single(e => e.Name == "Route").Category);
        var fire = rows.Single(e => e.Name == "Fire Line");
        Assert.Equal("Tactical symbols", fire.Category);
        Assert.NotNull(r.Actions![0].DisabledReason!(fire));       // Place on map says why
        Assert.Null(r.Actions[0].DisabledReason!(rows.Single(e => e.Name == "Area")));
    }

    [Fact]
    public void CE4142_GL4_SidePaneRows_NameTheSide_AndTheFactsTheTkbHolds()
    {
        var rig = new Rig(EntityTypeCatalogTests.ShippedGallery());
        rig.Action.Open(GlobalActionIds.AddEntityFriendly);
        var entry = rig.Request!.ItemsProvider().Single(e => e.Name == "T-72");

        var rows = AddEntityPane.Rows(rig.Tkb, entry, eForceIdentifier.FORCE_FRIENDLY);

        Assert.Contains(("Placed as", "Friendly"), rows);
        Assert.Contains(rows, r => r.Label == "DIS" && r.Value.StartsWith("1.1.222.1."));
        Assert.Empty(AddEntityPane.Rows(rig.Tkb, new PickerEntry("x", "x", null, null, null, null, null), null));   // not a type ⇒ nothing

        // ⭐ CE-4958 (U-7) — a squad's preview says it comes EMPTY (until CE-4953 gives it its men); a tank's says nothing of the kind. 🔴 Red-proof: drop the AutoCreateChildren row in EntityRoleLine.Facts ⇒ red.
        var squad = rig.Request!.ItemsProvider().FirstOrDefault(e => e.Name.StartsWith("Infantry Squad", StringComparison.Ordinal));
        Assert.NotNull(squad); Assert.Contains(AddEntityPane.Rows(rig.Tkb, squad, eForceIdentifier.FORCE_FRIENDLY), r => r.Label == "Men" && r.Value.Contains("comes empty"));   // no switch (the tree / a type chooser): as before
        // ⭐ CE-4953 (W-1) — with the picker's switch the fact FOLLOWS it (default ON)
        Assert.Contains(AddEntityPane.Rows(rig.Tkb, squad, eForceIdentifier.FORCE_FRIENDLY, rig.Action.WithItsMen), r => r.Label == "Men" && r.Value.StartsWith("9 - a squad leader and two fire teams of four"));
        Assert.DoesNotContain(rows, r => r.Label == "Men");
    }

    /// <summary>⭐ CE-4973 (LC-47) — a person's EMPTY HANDS (the Grenade-category throw mount every person gets, <c>PersonHands</c>) are no weapon: a civilian lists
    /// no <i>Weapons</i>, a rifleman lists his rifle only. 🔴 Red-proof (compile): <c>EntityRoleLine.Weapons</c> without the hands filter ⇒ the civilian lists "Grenade" ⇒ red.</summary>
    [Fact]
    public void CE4973_APersonsEmptyHands_AreNoWeapon_InTheSidePanesFacts()
    {
        var civ = new TkbTemplate("Civilian", 1101);
        civ.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { Fdp.Toolkit.Combat.PersonHands.Mount() } });
        Assert.Empty(EntityRoleLine.Weapons(civ));
        Assert.Null(EntityRoleLine.MainWeapon(civ));
        Assert.DoesNotContain(EntityRoleLine.Facts(civ, null), r => r.Label == "Weapons");

        var rifleman = new TkbTemplate("Rifleman", 2002);
        rifleman.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.SmallArms }, Fdp.Toolkit.Combat.PersonHands.Mount() } });
        Assert.Equal(new[] { "Small arms" }, EntityRoleLine.Weapons(rifleman));
    }

    [Fact]
    public void CE4142_GL4_WithoutGalleryData_TheTreeStaysAsBefore_AndARootedRequestIsAlwaysTheTree()
    {
        var rig = new Rig(gallery: null);
        rig.Action.Open(GlobalActionIds.AddEntityFriendly);
        Assert.Equal(PickerLayout.Tree, rig.Request!.Layout);
        Assert.Null(rig.Request.GroupSidebar);
        Assert.Null(rig.Request.Actions);

        var rooted = AddEntityAction.BuildRequest(rig.Tkb, null, null, EntityTypeCatalog.UnitsFolder, EntityTypeCatalogTests.ShippedGallery());
        Assert.Equal(PickerLayout.Tree, rooted.Layout);   // the ExCon ORBAT's New Unit keeps its DIS folder tree
    }

    /// <summary>⭐ L-13 / CE-4313 (LC-5) — the ORBAT's <i>New group…</i> opens the SAME picker rooted at the units folder, titled
    /// <i>New group</i>; a pick arms placement like any entity; suspended ⇒ nothing opens.
    /// 🔴 Red-proof (compiles): <c>NewGroupRequest</c> passing <c>rootFolder: null</c> ⇒ non-unit entries offered ⇒ red.</summary>
    [Fact]
    public void L13_NewGroup_OpensTheUnitsOnlyPicker_TitledNewGroup_AndAPickArmsPlacement()
    {
        var rig = new Rig(gallery: EntityTypeCatalogTests.ShippedGallery());

        Assert.True(rig.Action.OpenNewGroup());
        Assert.Equal("New group", rig.Request!.Title);
        Assert.Equal(PickerLayout.Tree, rig.Request.Layout);
        var entries = rig.Request.ItemsProvider().ToList();
        Assert.NotEmpty(entries);
        Assert.All(entries, e => Assert.StartsWith(EntityTypeCatalog.UnitsFolder, e.Category));

        rig.Pick(entries[0].Name);
        Assert.Single(rig.Spawn.Calls);

        var suspended = new Rig { Suspended = "suspended in Preview" };
        Assert.False(suspended.Action.OpenNewGroup());
        Assert.Null(suspended.Request);
    }

    [Fact]
    public void CE1017_MapGraphicsMenuItem_ListsOnlyGraphics_AndAnAreaPickArmsTheAreaTool()
    {
        var rig = new Rig();

        Assert.True(rig.Action.Open(GlobalActionIds.AddMapGraphic));
        Assert.All(rig.Request!.ItemsProvider(), e => Assert.Equal(EntityTypeCatalog.MapGraphicsFolder, e.Category));

        rig.Pick("Area");

        Assert.Equal("area", Assert.Single(rig.Spawn.Calls));
    }

    [Fact]
    public void CE1017_ACancelledPicker_ArmsNothing()
    {
        var rig = new Rig();
        rig.Action.Open(GlobalActionIds.AddEntityFriendly);

        rig.OnChosen!(new PickerResult(Array.Empty<PickerEntry>()));

        Assert.Empty(rig.Spawn.Calls);
    }

    [Fact]
    public void CE1017_WhileSuspended_NothingOpens()
    {
        var rig = new Rig { Suspended = "suspended in Preview" };

        Assert.False(rig.Action.Open(GlobalActionIds.AddEntityFriendly));
        Assert.Null(rig.Request);
    }

    // ── the canvas menu ──────────────────────────────────────────────────────

    private static List<JsonElement> Items(string json)
        => JsonDocument.Parse(json).RootElement.EnumerateArray().ToList();

    [Fact]
    public void CE1017_CanvasMenu_OffersAddEntity_WithTheFourItems_OnACapableHost()
    {
        var rig = new Rig();
        var json = new CanvasMenuUpdateSystem(rig.Action).CurrentJson();

        var add = Items(json)[0];
        Assert.Equal("Add Entity", add.GetProperty("label").GetString());
        Assert.True(add.GetProperty("enabled").GetBoolean());
        var ids = add.GetProperty("children").EnumerateArray()
            .Where(c => c.TryGetProperty("id", out _)).Select(c => c.GetProperty("id").GetInt32());
        Assert.Equal(new[] { GlobalActionIds.AddEntityFriendly, GlobalActionIds.AddEntityHostile,
                             GlobalActionIds.AddEntityNeutral, GlobalActionIds.AddMapGraphic }, ids);
        Assert.Contains(Items(json), i => i.TryGetProperty("id", out var id) && id.GetInt32() == GlobalActionIds.Measure);
    }

    [Fact]
    public void CE1017_CanvasMenu_GreysAddEntity_WithItsReason_WhileSuspended()
    {
        var rig = new Rig { Suspended = "suspended in Preview" };

        var add = Items(new CanvasMenuUpdateSystem(rig.Action).CurrentJson())[0];

        Assert.False(add.GetProperty("enabled").GetBoolean());
        Assert.Contains("suspended in Preview", add.GetProperty("label").GetString());
    }

    /// <summary>⭐ A5 C3 (docs/UX/DESIGN_Entity_Copy_Paste.md §4) — the empty map offers <i>Paste</i> (the ONE paste action) once the map's clipboard holds a copy,
    /// greyed with Add Entity's reason (the seat, a recording); no copy ⇒ no row. 🔴 Red-proof (compiles): the row added without <c>CanPaste</c> ⇒ the
    /// empty-clipboard assertion fails.</summary>
    [Fact]
    public void A5_TheEmptyMap_OffersPaste_OnceSomethingIsCopied_GreyedLikeAddEntity()
    {
        bool copied = false;
        var menu = new CanvasMenuUpdateSystem(new Rig().Action) { CanPaste = () => copied };
        bool HasPaste(string json) => Items(json).Any(i => i.TryGetProperty("id", out var id) && id.GetInt32() == GlobalActionIds.PasteEntities);
        Assert.False(HasPaste(menu.CurrentJson()));
        copied = true;
        var paste = Items(menu.CurrentJson()).Single(i => i.TryGetProperty("id", out var id) && id.GetInt32() == GlobalActionIds.PasteEntities);
        Assert.Equal("Paste", paste.GetProperty("label").GetString());

        var greyed = Items(new CanvasMenuUpdateSystem(new Rig { Suspended = "a recording is shown" }.Action) { CanPaste = () => true }.CurrentJson())
            .Single(i => i.TryGetProperty("id", out var id) && id.GetInt32() == GlobalActionIds.PasteEntities);
        Assert.False(greyed.GetProperty("enabled").GetBoolean());
        Assert.Contains("a recording is shown", greyed.GetProperty("label").GetString());
    }

    [Fact]
    public void CE1017_CanvasMenu_OmitsAddEntity_OnAHostThatCannotServiceIt()
    {
        var noPicker = new Rig { HasPicker = false };

        Assert.DoesNotContain("Add Entity", new CanvasMenuUpdateSystem(noPicker.Action).CurrentJson());
        Assert.DoesNotContain("Add Entity", new CanvasMenuUpdateSystem().CurrentJson());
    }

    [Fact]
    public void CE1017_CanvasMenu_FollowsAvailability_WhenThePickerArrivesLater()
    {
        var rig = new Rig { HasPicker = false };
        var sys = new CanvasMenuUpdateSystem(rig.Action);
        Assert.DoesNotContain("Add Entity", sys.CurrentJson());

        rig.HasPicker = true;   // the host builds its picker shell after the map

        Assert.Contains("Add Entity", sys.CurrentJson());
    }

    // ── ⭐ CE-4953 (W-1) — the picker's *with its men* switch (DESIGN_Add_Entity_Picker §2k.2) ─────────────────────────────

    private static PickerEntry SquadEntry(Rig rig) => rig.Request!.ItemsProvider().First(e => e.Name.StartsWith("Infantry Squad", StringComparison.Ordinal));

    [Fact]
    public void CE4953_W1_SwitchOn_TheMarkReachesTheArmedPointTool_Off_NothingDoes()
    {
        var rig = new Rig(EntityTypeCatalogTests.ShippedGallery());
        rig.Action.Open(GlobalActionIds.AddEntityFriendly);
        Assert.True(rig.Action.WithItsMen.On);   // default ON
        rig.OnChosen!(new PickerResult(new[] { SquadEntry(rig) }));
        var on = Assert.Single(rig.Spawn.Calls);
        Assert.Contains("\"$members\":true", on);
        Assert.Contains("FORCE_FRIENDLY", on);   // the side still rides with it

        rig.Spawn.Calls.Clear();
        rig.Action.WithItsMen.On = false;
        rig.Action.Open(GlobalActionIds.AddEntityFriendly);
        rig.OnChosen!(new PickerResult(new[] { SquadEntry(rig) }));
        Assert.DoesNotContain("$members", Assert.Single(rig.Spawn.Calls));   // OFF ⇒ placed empty, as today

        // a type that cannot have men never carries the mark, whatever the switch says
        rig.Action.WithItsMen.On = true; rig.Spawn.Calls.Clear();
        rig.Action.Open(GlobalActionIds.AddEntityFriendly);
        rig.Pick("T-72");
        Assert.DoesNotContain("$members", Assert.Single(rig.Spawn.Calls));
    }

    /// <summary>⭐ CE-13182 (found walking tutorial T18) — <i>as one unit</i>: the armed point tool's JSON carries the side and <c>Aggregate.Resolution</c> = Stochastic (3), never the men mark;
    /// the Men fact says it stands for its 27 men and splits into its sub-units. 🔴 Red-proof (compiles): <c>Place</c> passing <c>asOneUnit: false</c> ⇒ no resolution in the JSON ⇒ red.</summary>
    [Fact]
    public void CE13182_AsOneUnit_PlacesOneStochasticUnit_AndTheMenFactSaysSo()
    {
        var rig = new Rig(EntityTypeCatalogTests.ShippedGallery());
        rig.Action.WithItsMen.Mode = WithItsMenSwitch.MenMode.AsOneUnit;
        rig.Action.Open(GlobalActionIds.AddEntityFriendly);
        rig.OnChosen!(new PickerResult(new[] { SquadEntry(rig) }));
        var json = Assert.Single(rig.Spawn.Calls);
        Assert.Contains("\"Aggregate.Resolution\":3", json);
        Assert.Contains("FORCE_FRIENDLY", json);
        Assert.DoesNotContain("$members", json);
        Assert.False(rig.Action.WithItsMen.On);

        Assert.True(rig.Tkb.TryGetByType(TkbEntityTypes.Unit_InfantryPlatoon, out var platoon));
        Assert.Contains(("Men", "27 - as one stochastic unit; it splits into its sub-units near the enemy"), EntityRoleLine.Facts(platoon, null, rig.Action.WithItsMen, rig.Tkb));

        rig.Spawn.Calls.Clear();   // a type that cannot have men is placed plainly, whatever the choice
        rig.Action.Open(GlobalActionIds.AddEntityFriendly);
        rig.Pick("T-72");
        Assert.DoesNotContain("Aggregate.Resolution", Assert.Single(rig.Spawn.Calls));
    }

    /// <summary>⭐ CE-13182 — a unit placed as one unit has Echelon 0 until the sim's fill runs (Edit shows it before that): the Resolution section's Echelon reads the TKB composite then —
    /// a platoon says Platoon, not Squad; a set echelon wins. 🔴 Red-proof (compiles): <c>EchelonText</c> without the TypeEchelon fallback ⇒ "Squad" ⇒ red.</summary>
    [Fact]
    public void CE13182_AnUnfilledUnitsEchelon_IsReadFromItsComposite()
    {
        var rig = new Rig();
        using var w = new Fdp.Core.EntityRepository();
        w.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>(); w.RegisterComponent<Fdp.Toolkit.Aggregate.AggregateUnit>();
        w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(rig.Tkb);
        Fdp.Core.Entity Unit(long type, byte echelon)
        {
            var e = w.CreateEntity();
            w.AddComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)type });
            w.AddComponent(e, new Fdp.Toolkit.Aggregate.AggregateUnit { Resolution = Fdp.Toolkit.Aggregate.AggregateResolution.Stochastic, Echelon = echelon });
            return e;
        }
        Assert.Equal("Platoon", Hrot.Presentation.Forms.UnitFacts.EchelonText(w, Unit(TkbEntityTypes.Unit_InfantryPlatoon, 0)).ToString());
        Assert.Equal("Squad", Hrot.Presentation.Forms.UnitFacts.EchelonText(w, Unit(TkbEntityTypes.Unit_InfantrySquad, 0)).ToString());
        Assert.Equal("Company", Hrot.Presentation.Forms.UnitFacts.EchelonText(w, Unit(TkbEntityTypes.Unit_InfantryPlatoon, 2)).ToString());
    }

    /// <summary>⭐ CE-4980 (walk 6 S-2) — a platoon's <i>Men</i> fact counts down to the men of its squads, as the creation tail places them: 27, three squads of nine; a company 81.
    /// ✅ Red-proof: drop the TKB from <c>AddEntityPane.Rows</c> ⇒ the platoon says "3".</summary>
    [Fact]
    public void CE4980_APlatoonsMenFact_CountsTheMenOfItsSquads()
    {
        var rig = new Rig();
        Assert.True(rig.Tkb.TryGetByType(TkbEntityTypes.Unit_InfantryPlatoon, out var platoon));
        Assert.True(WithItsMenSwitch.Offered(platoon));
        var comp = platoon.GetDescriptor<Hrot.Map.Definitions.Tkb.TkbCompositionDef>()!;
        Assert.Equal(27, WithItsMenSwitch.MenCount(comp, rig.Tkb));
        var men = new WithItsMenSwitch { On = true };
        var facts = EntityRoleLine.Facts(platoon, null, men, rig.Tkb);
        Assert.Contains(("Men", "27 - three squads of nine, with their roles"), facts);
        Assert.True(rig.Tkb.TryGetByType(TkbEntityTypes.Unit_InfantryCompany, out var company));
        Assert.Contains(("Men", "81 - three platoons of 27, with their roles"), EntityRoleLine.Facts(company, null, men, rig.Tkb));
        // the squad's own fact is unchanged
        Assert.True(rig.Tkb.TryGetByType(TkbEntityTypes.Unit_InfantrySquad, out var squad));
        Assert.Contains(("Men", "9 - a squad leader and two fire teams of four, with their roles"), EntityRoleLine.Facts(squad, null, men, rig.Tkb));
    }

    [Fact]
    public void CE4953_W1_TheSwitchIsOfferedForASquad_NotForAPerson_NotForATypeWithChildBlueprints()
    {
        var rig = new Rig();
        Assert.True(rig.Tkb.TryGetByType(TkbEntityTypes.Unit_InfantrySquad, out var squad));
        Assert.True(WithItsMenSwitch.Offered(squad));
        Assert.Equal(9, WithItsMenSwitch.MenCount(squad.GetDescriptor<Hrot.Map.Definitions.Tkb.TkbCompositionDef>()!));
        Assert.True(rig.Tkb.TryGetByType(TkbEntityTypes.Infantry_Rifleman, out var person));
        Assert.False(WithItsMenSwitch.Offered(person));
        Assert.True(rig.Tkb.TryGetByType(TkbEntityTypes.Tank_T72, out var tank));
        Assert.False(WithItsMenSwitch.Offered(tank));
        Assert.True(rig.Tkb.TryGetByType(TkbEntityTypes.Unit_TankPlatoon_Auto, out var platoon));
        Assert.True(platoon.ChildBlueprints.Count > 0);
        Assert.False(WithItsMenSwitch.Offered(platoon));
        Assert.False(WithItsMenSwitch.Offered(null));

        // and the gallery request carries the footer hook the switch is drawn from
        var g = new Rig(EntityTypeCatalogTests.ShippedGallery());
        g.Action.Open(GlobalActionIds.AddEntityFriendly);
        Assert.NotNull(g.Request!.DrawFooterExtra);
        Assert.Null(AddEntityAction.BuildRequest(g.Tkb, null, null, EntityTypeCatalog.UnitsFolder, EntityTypeCatalogTests.ShippedGallery()).DrawFooterExtra);   // the tree has no switch
    }

    [Fact]
    public void CE4953_W1_TheMenFact_FollowsTheSwitch_AndOnlyForAMenCapableType()
    {
        var rig = new Rig(EntityTypeCatalogTests.ShippedGallery());
        rig.Action.Open(GlobalActionIds.AddEntityFriendly);
        var squad = SquadEntry(rig);
        var men = rig.Action.WithItsMen;
        Assert.Contains(AddEntityPane.Rows(rig.Tkb, squad, null, men), r => r == ("Men", "9 - a squad leader and two fire teams of four, with their roles"));
        men.On = false;
        Assert.Contains(AddEntityPane.Rows(rig.Tkb, squad, null, men), r => r == ("Men", WithItsMenSwitch.OffText));
        men.On = true;
        Assert.DoesNotContain(AddEntityPane.Rows(rig.Tkb, rig.Request!.ItemsProvider().Single(e => e.Name == "T-72"), null, men), r => r.Label == "Men");
    }
}
