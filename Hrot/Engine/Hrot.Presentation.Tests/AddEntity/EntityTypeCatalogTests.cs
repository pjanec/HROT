using Fdp.Core;
using Fdp.Presentation.Icons;
using Fdp.Toolkit.Orchestration;
using Fdp.Interfaces;
using Fdp.Toolkit.Tkb;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.Core.Mission;
using Hrot.Core.Tkb;
using Hrot.Map.Common;
using Hrot.Map.Definitions.Tkb;
using Hrot.UI.Common.AddEntity;
using Hrot.UI.Common.Facades;
using NodeEditor.UI.Picker;
using Xunit;

namespace Hrot.Presentation.Tests.AddEntity;

/// <summary>
/// ⭐ <c>CE-1017</c> S1 — the Add Entity catalog is BUILT FROM THE TKB and grouped by DIS name, and every pick arms
/// the type's tool. 📄 docs/DESIGN_Add_Entity_Picker.md D2, D4, D6, D7.
/// </summary>
public sealed class EntityTypeCatalogTests
{
    private static TkbDatabase BuiltIn()
    {
        var db = new TkbDatabase();
        NedTkbCatalog.RegisterAll(db);
        UrbanCombatTkbCatalog.RegisterAll(db);
        CivilianTkbCatalog.RegisterAll(db);   // ⭐ CE-3220 — part of the built-in set (HrotEnvironment.RegisterBuiltInTkb)
        Hrot.Core.Tkb.FunTkbCatalog.RegisterAll(db);   // ⭐ CE-4650 — the fun pack (R-4281), part of the built-in set
        return db;
    }

    private static DISEntityType Dis(string text) { Assert.True(DISEntityType.TryParse(text, out var t)); return t; }

    private static EntityTypeEntry Of(IReadOnlyList<EntityTypeEntry> c, long tkbType) => Assert.Single(c, e => e.TkbType == tkbType);

    [Fact]
    public void CE1017_APhysicalType_IsGroupedByItsNamedDisPath_WithItsIcon()
    {
        var c = EntityTypeCatalog.Build(BuiltIn());

        var t72 = Of(c, TkbEntityTypes.Tank_T72);
        Assert.Equal("T-72", t72.Name);
        Assert.Equal("Platform/Land/Russia/Tank", t72.Category);
        Assert.Equal("t72", t72.IconName);
        Assert.Equal(PlacementToolKind.Point, t72.Tool);
        Assert.True(t72.HasSide);
        Assert.StartsWith("1.1.222.1.", t72.DisText);
    }

    [Fact]
    public void CE1017_ACompositeUnit_IsListedUnderUnits()
    {
        var c = EntityTypeCatalog.Build(BuiltIn());

        Assert.Equal("Units/Land/United States/Armor", Of(c, TkbEntityTypes.Unit_TankPlatoon).Category);   // ⭐ CE-2139: the units' DIS path
        Assert.StartsWith(EntityTypeCatalog.UnitsFolder + "/", Of(c, TkbEntityTypes.Unit_InfantrySquad).Category);   // ExCon's ORBAT keys on it
        Assert.Equal(EntityTypeCatalog.UnitsFolder, DisNameTable.Default.KindName(UnitDis.Kind));
    }

    [Fact]
    public void CE1017_MapGraphics_ComeFromTheRegistry_OnceEach_SideLess_FireLineDisabled()
    {
        var c = EntityTypeCatalog.Build(BuiltIn());

        // Area and Route ARE registered as templates (without a master) — still listed exactly once.
        foreach (var g in PlacementToolRegistry.Graphics)
        {
            var e = Of(c, g.TkbType);
            Assert.Equal(EntityTypeCatalog.MapGraphicsFolder, e.Category);
            Assert.False(e.HasSide);
            Assert.Equal(g.Tool, e.Tool);
        }
        Assert.False(Of(c, TkbEntityTypes.TacGraphic_FireLine).IsEnabled);
        Assert.True(Of(c, TkbEntityTypes.TacGraphic_Area).IsEnabled);
    }

    [Fact]
    public void CE1017_AHiddenType_AndAMasterlessTemplate_AreNotListed()
    {
        var db = new TkbDatabase();
        var hidden = new TkbTemplate("Sensor Part", 90001);
        hidden.AddDescriptor(new TkbMasterDto { CustomName = "Sensor Part", HideFromPalette = true });
        db.Register(hidden);
        db.Register(new TkbTemplate("No Master", 90002));
        var shown = new TkbTemplate("Thing", 90003, categoryPath: "Props\\Crates");
        shown.AddDescriptor(new TkbMasterDto { CustomName = "Crate" });
        db.Register(shown);

        var c = EntityTypeCatalog.Build(db);

        Assert.DoesNotContain(c, e => (long)e.TkbType is 90001 or 90002);
        var crate = Of(c, 90003);
        Assert.Equal("Crate", crate.Name);
        Assert.Equal("Props/Crates", crate.Category);   // no DIS ⇒ the template's own category path
        Assert.Equal("entity/_point", EntityTypeCatalog.IconKeyOf(crate));
    }

    [Fact]
    public void CE1017_PickerEntries_SplitSideBearingFromMapGraphics()
    {
        var c = EntityTypeCatalog.Build(BuiltIn());

        var sided = EntityTypeCatalog.ToPickerEntries(c, sideBearing: true).ToList();
        var graphics = EntityTypeCatalog.ToPickerEntries(c, sideBearing: false).ToList();

        Assert.Contains(sided, p => p.Name == "T-72" && p.IconKey == "entity/t72" && p.Category == "Platform/Land/Russia/Tank");
        Assert.DoesNotContain(sided, p => p.Category == EntityTypeCatalog.MapGraphicsFolder);
        Assert.Equal(PlacementToolRegistry.Graphics.Count, graphics.Count);
        Assert.All(graphics, p => Assert.IsType<EntityTypeEntry>(p.Tag));
        Assert.Contains(graphics, p => p.Name == "Fire Line" && !p.IsEnabled && p.Description is { Length: > 0 });
    }

    // ── ⭐ CE-4142 GL1 — the gallery's groups and chips ──────────────────────────

    /// <summary>The SHIPPED <c>assets/thumbnails</c> of the repository (the folder a dev start seeds the NAS from).</summary>
    internal static GalleryData ShippedGallery()
    {
        string folder = ContentLayout.ThumbnailAssets(ContentLayout.TryFindSourceTree()!);
        var g = GalleryData.TryLoad(folder, out var error);
        Assert.True(g is not null, "assets/thumbnails did not load: " + error);
        return g!;
    }

    [Fact]
    public void CE4142_GL1_EveryShippedTkbType_IsInExactlyOneGroup_OrOther()
    {
        var gallery = ShippedGallery();
        var c = EntityTypeCatalog.Build(BuiltIn(), gallery: gallery);

        var listed = gallery.Groups.SidebarOrder.Where(n => n != gallery.Groups.RecentName).ToHashSet();
        Assert.NotEmpty(c);
        Assert.All(c, e => Assert.Contains(e.Group, listed));            // one group each, never empty, never the virtual Recent group
        Assert.Equal(c.Count, c.GroupBy(e => (long)e.TkbType).Count());   // and each type appears once in the catalogue
        Assert.Equal(c.Count, listed.Sum(n => c.Count(e => e.Group == n)));   // the groups partition the catalogue

        // The shipped groups reach the shipped types — a mask typo would shove a class into Other.
        Assert.Equal("Soldiers", Of(c, TkbEntityTypes.Infantry_Rifleman).Group);
        // ⭐ CE-4958 (U-7) — an animal is not a Soldier: it lists under Animals. 🔴 Red-proof (compiles): drop the Animals row of groups.json ⇒ "Soldiers" ⇒ red.
        var animalDb = new TkbDatabase(); Hrot.Core.Tkb.AnimalTkbCatalog.RegisterAll(animalDb);
        var animals = EntityTypeCatalog.Build(animalDb, gallery: gallery);
        Assert.NotEmpty(animals);
        var species = animals.Where(a => a.TkbType >= TkbEntityTypes.Animal_Cattle && a.TkbType <= TkbEntityTypes.Animal_Cattle + 11).ToList();
        Assert.True(species.Count >= 10, "the species are in the catalogue");
        Assert.All(species, a => Assert.Equal("Animals", a.Group));
        Assert.Equal("Ground vehicles", Of(c, TkbEntityTypes.Tank_T72).Group);
        Assert.Equal("Aircraft", Of(c, TkbEntityTypes.Heli_UH60).Group);
        Assert.Equal("Units", Of(c, TkbEntityTypes.Unit_TankPlatoon).Group);
        Assert.DoesNotContain(c, e => e.Group == GalleryGroups.OtherName && e.HasSide);   // the built-in TKB leaves nothing over
    }

    // ⭐ CE-6616 (tutorial T14) — a WEAPON SYSTEM is listed in Add Entity, in the Weapon systems group: the explosive charge a man then carries
    //   (Carries ▸ Add), the HMG, the mortar (DIS category 10) and the towed howitzer (5) — they were hidden "until the ui lane draws the class"
    //   and the drawings exist (WeaponKits). 🔴 Red-proof (compiles): put `.HiddenFromPalette(type)` back in NedTkbCatalog.WeaponSystemType ⇒ no entry.
    [Fact]
    public void CE6616_AWeaponSystem_IsListedInAddEntity_UnderWeaponSystems()
    {
        var c = EntityTypeCatalog.Build(BuiltIn(), gallery: ShippedGallery());

        foreach (long t in new[] { TkbEntityTypes.WeaponSystem_ExplosiveCharge, TkbEntityTypes.WeaponSystem_M2Hmg, TkbEntityTypes.WeaponSystem_Javelin,
                                   TkbEntityTypes.WeaponSystem_Mortar81, TkbEntityTypes.WeaponSystem_Howitzer105 })
        {
            var e = Of(c, t);
            Assert.Equal("Weapon systems", e.Group);
            Assert.True(e.HasSide);                       // placed for a side, like a unit
            Assert.Equal(PlacementToolKind.Point, e.Tool);
        }
    }

    /// <summary>⭐ CE-6621 (moving rooms §7.13 TE-1; found walking T17) — a lift car and a train car are listed: side-less Map Graphics with the point tool (the ladder's shape).
    /// 🔴 Red-proof (compiles): drop the two PlacementToolRegistry rows ⇒ neither is in the catalogue (their types carry no TkbMasterDto) ⇒ Assert.Single fails.</summary>
    [Fact]
    public void CE6621_ALiftCarAndATrainCar_AreListed_SideLess_WithThePointTool()
    {
        var c = EntityTypeCatalog.Build(BuiltIn(), gallery: ShippedGallery());
        foreach (long t in new[] { TkbEntityTypes.LiftCar, TkbEntityTypes.TrainCar })
        {
            var e = Of(c, t);
            Assert.False(e.HasSide);
            Assert.Equal(PlacementToolKind.Point, e.Tool);
            Assert.True(NodeEditor.Core.Widgets.Icons.TryGet(e.GlyphKey!, out _), e.GlyphKey + " has an icon");
        }
        Assert.Equal("graphic/liftcar", Of(c, TkbEntityTypes.LiftCar).GlyphKey);   // the mockup's own glyphs, never the generic pin
        Assert.Equal("graphic/traincar", Of(c, TkbEntityTypes.TrainCar).GlyphKey);
    }

    /// <summary>⭐ CE-6622 (moving rooms §7.13 TE-2) — a building template a TKB type wears as its cabin (lift-cabin, the Lift Car's) is not offered in Buildings; an ordinary house is.
    /// 🔴 Red-proof (compiles): the filter's condition made always-true (<c>t.Kind != TerrainPickKind.House || true</c>) ⇒ "Lift cabin" listed ⇒ red.</summary>
    [Fact]
    public void CE6622_ACarsCabinTemplate_IsNotABuildingToPlace()
    {
        var none = Array.Empty<(string Label, string Value)>();
        var picks = new[]
        {
            new TerrainPick(TerrainPickKind.House, "lift-cabin", "Lift cabin", "Buildings", null, "", none),
            new TerrainPick(TerrainPickKind.House, "lift-house", "Lift house", "Buildings", null, "", none),
        };
        var c = EntityTypeCatalog.Build(BuiltIn(), terrain: picks);
        Assert.DoesNotContain(c, e => e.Terrain is { Id: "lift-cabin" });
        Assert.Contains(c, e => e.Terrain is { Id: "lift-house" });
    }

    [Fact]
    public void CE4142_GL1_MapGraphics_GoToTheirToolsGroup()
    {
        var c = EntityTypeCatalog.Build(BuiltIn(), gallery: ShippedGallery());

        Assert.Equal("Tactical symbols", Of(c, TkbEntityTypes.TacGraphic_FireLine).Group);   // the tool-less graphic
        foreach (long t in new[] { TkbEntityTypes.TacGraphic_Area, TkbEntityTypes.TacGraphic_Route, TkbEntityTypes.TerrainZone,
                                   TkbEntityTypes.WeatherRegion, TkbEntityTypes.StoneSource, TkbEntityTypes.SpawnArea })
            Assert.Equal("Areas & routes", Of(c, t).Group);
        Assert.Equal("Areas & routes", Of(c, TkbEntityTypes.DeployRole).Group);   // ⭐ U-25 — the point-tool graphics (Deploy Role, the named Point) now have a group: Areas & routes
        Assert.Equal("Areas & routes", Of(c, TkbEntityTypes.Point).Group);
        Assert.All(c.Where(e => !e.HasSide), e => Assert.Null(e.Chip));
    }

    [Fact]
    public void CE4142_GL1_Chips_AreTheNextDisLevel_NamedByDisNameTable()
    {
        var names = DisNameTable.Default;
        var c = EntityTypeCatalog.Build(BuiltIn(), names, ShippedGallery());

        Assert.Equal(names.CategoryName(1, 1, 1), Of(c, TkbEntityTypes.Tank_T72).Chip);           // "Tank", not a country, not "Land"
        Assert.Equal("Tank", Of(c, TkbEntityTypes.Tank_T72).Chip);
        Assert.Equal("Ground vehicles/Tank", Of(c, TkbEntityTypes.Tank_T72).GalleryCategory);
        Assert.Equal(names.CategoryName(1, 2, 21), Of(c, TkbEntityTypes.Heli_UH60).Chip);   // an aircraft chip is its category
        Assert.Equal(names.CategoryName(11, 1, 2), Of(c, TkbEntityTypes.Unit_TankPlatoon).Chip);  // a unit chip is its arm ("Armor")
        Assert.Equal("Soldiers/" + names.CategoryName(3, 1, Fdp.Core.DisCodes.LifeFormCategory.Army), Of(c, TkbEntityTypes.Infantry_Rifleman).GalleryCategory);   // "Soldiers/Army" (SISO v37, R-1067)
    }

    [Fact]
    public void CE4142_GL1_TheMostSpecificMask_WinsAcrossGroups_ATieGoesToTheFirstListed()
    {
        var groups = GalleryGroups.Parse("""
            { "groups": [
              { "name": "Vehicles", "masks": [ "1.1" ] },
              { "name": "Weapons",  "masks": [ "1.1.*.50" ] },
              { "name": "Twin A",   "masks": [ "1.2.*.1" ] },
              { "name": "Twin B",   "masks": [ "1.2.*.1" ] } ] }
            """);
        var names = DisNameTable.Default;

        Assert.Equal("Weapons", groups.Classify(Dis("1.1.225.50.2"), PlacementToolKind.Point, true, names).Group);
        Assert.Equal("Vehicles", groups.Classify(Dis("1.1.225.1.1"), PlacementToolKind.Point, true, names).Group);
        Assert.Equal("Twin A", groups.Classify(Dis("1.2.225.1.1"), PlacementToolKind.Point, true, names).Group);
        Assert.Equal(GalleryGroups.OtherName, groups.Classify(Dis("2.1.225.1"), PlacementToolKind.Point, true, names).Group);
        Assert.Equal(GalleryGroups.OtherName, groups.Classify(null, PlacementToolKind.Point, true, names).Group);   // no DIS type
    }

    [Theory]
    [InlineData("""{ "groups": [ { "name": "A", "masks": [ "x.y" ] } ] }""")]                       // not a mask
    [InlineData("""{ "groups": [ { "name": "A", "tools": [ "Teleport" ] } ] }""")]                  // not a tool
    [InlineData("""{ "groups": [ { "name": "A", "masks": [ "1" ] }, { "name": "a", "masks": [ "2" ] } ] }""")]   // twice
    [InlineData("""{ "groups": [ { "name": "Other", "masks": [ "1" ] } ] }""")]                     // the catch-all is built in
    [InlineData("""{ "groups": [ { "name": "A" } ] }""")]                                           // takes nothing
    [InlineData("""{ "nothing": 1 }""")]
    public void CE4142_GL1_ABrokenGroupsFile_IsRefused_NotHalfRead(string json)
        => Assert.Throws<FormatException>(() => GalleryGroups.Parse(json));

    [Fact]
    public void CE4142_GL1_WithoutAGalleryTheCatalogueIsTheOldTree()
    {
        var c = EntityTypeCatalog.Build(BuiltIn());

        Assert.All(c, e => { Assert.Equal("", e.Group); Assert.Null(e.Thumbnail); });
        Assert.Equal(Of(c, TkbEntityTypes.Tank_T72).Category, Of(c, TkbEntityTypes.Tank_T72).GalleryCategory);
    }

    // ── ⭐ CE-4142 GL2 — which thumbnail (G4 precedence) ─────────────────────────

    private static TkbDatabase OneTank(string? explicitThumb)
    {
        var db = new TkbDatabase();
        var t = new TkbTemplate("Tank X", 90100) { DisType = Dis("1.1.225.1.1.1.0") };
        t.AddDescriptor(new TkbMasterDto { CustomName = "Tank X", DisType = "1.1.225.1.1.1.0" });
        t.AddDescriptor(new VisualDefinitionDto { ThumbnailName = explicitThumb });
        db.Register(t);
        return db;
    }

    private static GalleryData Gallery(params string[] existingFiles)
    {
        var map = ThumbnailMap.Parse("""
            { "thumbnails": [ { "mask": "1.1", "file": "land.png" }, { "mask": "1.1.*.1", "file": "tank.png" }, { "mask": "3", "file": "man.png" } ] }
            """, "/th", p => existingFiles.Contains(Path.GetFileName(p)));
        return new GalleryData(ShippedGallery().Groups, map);
    }

    [Fact]
    public void CE4142_GL2_Precedence_ExplicitName_BeatsTheMask_BeatsTheGlyph()
    {
        string P(string f) => Path.Combine("/th", f);

        // ① the explicit name wins over every mask
        Assert.Equal(P("mine.png"), Of(EntityTypeCatalog.Build(OneTank("mine"), gallery: Gallery("mine.png", "tank.png", "land.png")), 90100).Thumbnail);
        // ② no explicit name: the MOST SPECIFIC mask (tank beats land, though land is listed first)
        Assert.Equal(P("tank.png"), Of(EntityTypeCatalog.Build(OneTank(null), gallery: Gallery("tank.png", "land.png")), 90100).Thumbnail);
        // ② a missing file is skipped: the next mask answers
        Assert.Equal(P("land.png"), Of(EntityTypeCatalog.Build(OneTank(null), gallery: Gallery("land.png")), 90100).Thumbnail);
        // an explicit name whose file is missing falls through to the mask, not to a broken tile
        Assert.Equal(P("tank.png"), Of(EntityTypeCatalog.Build(OneTank("gone"), gallery: Gallery("tank.png")), 90100).Thumbnail);
        // ③ nothing there ⇒ null (the tile draws the DIS glyph on a dashed tile) and the entry keeps its icon key
        var none = Of(EntityTypeCatalog.Build(OneTank(null), gallery: Gallery()), 90100);
        Assert.Null(none.Thumbnail);
        Assert.StartsWith("entity/", EntityTypeCatalog.IconKeyOf(none));
    }

    /// <summary>
    /// ⭐ CE-4268 (§2i) — step ③: <c>generated/&lt;TKB Name&gt;.png</c> fills a gap and only a gap. The template's Name is "Tank X" ⇒ the file <c>Tank_X.png</c> (spaces sanitized, the rule <c>scripts/thumbnails.py</c> shares).
    /// 🔴 Red-proof (compiles): step ③ returning the generated file BEFORE the masks ⇒ the "mask wins" row goes red.
    /// </summary>
    [Fact]
    public void CE4268_AGeneratedPicture_FillsTheGap_AndNeverBeatsAnExplicitNameOrAMask()
    {
        string G(string f) => Path.Combine("/th", "generated", f);
        // ① and ② miss ⇒ the generated picture
        Assert.Equal(G("Tank_X.png"), Of(EntityTypeCatalog.Build(OneTank(null), gallery: Gallery("Tank_X.png")), 90100).Thumbnail);
        // a hand-made ② mask picture wins over it, and so does an explicit ① name
        Assert.Equal(Path.Combine("/th", "tank.png"), Of(EntityTypeCatalog.Build(OneTank(null), gallery: Gallery("Tank_X.png", "tank.png")), 90100).Thumbnail);
        Assert.Equal(Path.Combine("/th", "mine.png"), Of(EntityTypeCatalog.Build(OneTank("mine"), gallery: Gallery("Tank_X.png", "mine.png")), 90100).Thumbnail);
        // no generated file either ⇒ null (the glyph)
        Assert.Null(Of(EntityTypeCatalog.Build(OneTank(null), gallery: Gallery()), 90100).Thumbnail);
    }

    /// <summary>⭐ CE-4268 — the type name is untrusted: one holding <c>..</c> is refused, a separator is sanitized away (the picture stays inside <c>generated/</c>).</summary>
    [Fact]
    public void CE4268_ATypeNameWithDotDot_IsRefused_AndASeparatorIsSanitized()
    {
        var map = new ThumbnailMap("/th", Array.Empty<ThumbnailRule>(), _ => true);   // every file "exists": only the name guard can refuse
        Assert.Null(map.Resolve(null, null, "../secret"));
        Assert.Null(map.Resolve(null, null, "a..b"));
        Assert.Null(map.Resolve(null, null, "  "));
        Assert.Equal(Path.Combine("/th", "generated", "a_b_c.png"), map.Resolve(null, null, "a/b c"));
        Assert.Null(ThumbnailMap.GeneratedFileName(null));
    }

    // ── ⭐ CE-4271 (docs/DESIGN_Add_Entity_Picker.md §2j) — step ④: the EMBEDDED atlas ─────────────────────────────────────────────────────────

    private const string AtlasJson = """{ "version": 1, "cell": [320,180], "page": [2048,2048], "pages": ["entities-0.jpg"], "items": { "Tank_X": [0, 2, 1], "Other": [0, 0, 0] } }""";

    private static ThumbnailAtlas AtlasOf(Func<string, (IntPtr tex, int w, int h)?>? upload = null) => new(AtlasIndex.Parse(AtlasJson), upload ?? (_ => ((IntPtr)5, 2048, 2048)));

    private static GalleryData GalleryWithAtlas(ThumbnailAtlas? atlas, params string[] existingFiles)
    {
        var map = ThumbnailMap.Parse("""{ "thumbnails": [ { "mask": "1.1.*.1", "file": "tank.png" } ] }""", "/th", p => existingFiles.Contains(Path.GetFileName(p)), atlas);
        return new GalleryData(ShippedGallery().Groups, map);
    }

    /// <summary>④ fills the last gap: with no ① / ② / ③ the type shows <c>atlas:entities/&lt;stem&gt;</c>; ③ (a loose generated file — a fresh capture) wins over ④; ① and ② win over both; a type the atlas lacks, or a map built with no atlas, gives null.
    /// 🔴 Red-proof (compiles): step ④ answering BEFORE ③ ⇒ the "loose wins" row goes red.</summary>
    [Fact]
    public void CE4271_TheAtlas_IsStepFour_AfterTheLooseFile_ThroughTheMask_AndTheExplicitName()
    {
        var atlas = AtlasOf();
        Assert.Equal("atlas:entities/Tank_X", Of(EntityTypeCatalog.Build(OneTank(null), gallery: GalleryWithAtlas(atlas)), 90100).Thumbnail);
        Assert.Equal(Path.Combine("/th", "generated", "Tank_X.png"), Of(EntityTypeCatalog.Build(OneTank(null), gallery: GalleryWithAtlas(atlas, "Tank_X.png")), 90100).Thumbnail);   // ③ beats ④
        Assert.Equal(Path.Combine("/th", "tank.png"), Of(EntityTypeCatalog.Build(OneTank(null), gallery: GalleryWithAtlas(atlas, "tank.png")), 90100).Thumbnail);                      // ② beats ④
        Assert.Equal(Path.Combine("/th", "mine.png"), Of(EntityTypeCatalog.Build(OneTank("mine"), gallery: GalleryWithAtlas(atlas, "mine.png")), 90100).Thumbnail);                     // ① beats ④
        Assert.Null(Of(EntityTypeCatalog.Build(OneTank(null), gallery: GalleryWithAtlas(null)), 90100).Thumbnail);                                                                       // no atlas passed ⇒ nothing from it
        Assert.Null(Of(EntityTypeCatalog.Build(OneTank(null), gallery: GalleryWithAtlas(new ThumbnailAtlas(AtlasIndex.Empty, _ => null))), 90100).Thumbnail);                            // not in the atlas ⇒ glyph
    }

    /// <summary>The atlas's resident image: a page is decoded and uploaded ONCE, on the first ask for any of its pictures; the picture is the page texture with its CELL's UV rectangle (not the whole page); an unknown key and a page
    /// that will not load answer null (the failure remembered, not retried each frame); after the first upload the lookup allocates nothing (R-2084). 🔴 Red-proof: the whole page's UV (0,0)–(1,1) returned ⇒ the cell row goes red.</summary>
    [Fact]
    public void CE4271_ThumbnailAtlas_UploadsAPageOnce_ServesTheCellsUv_AndAllocatesNothingAfterwards()
    {
        int uploads = 0;
        var atlas = AtlasOf(name => { uploads++; return ((IntPtr)5, 2048, 2048); });
        Assert.Equal(0, uploads);                                         // nothing is uploaded until a picture is asked for
        Assert.True(atlas.Contains("Tank_X") && !atlas.Contains("Nope"));   // the pure half never touches the GPU
        Assert.Equal(0, uploads);

        var img = atlas.TryGetImage("atlas:entities/Tank_X")!.Value;      // col 2, row 1 of 320 x 180 cells
        Assert.Equal(((IntPtr)5, 320, 180), (img.Texture, img.Width, img.Height));
        Assert.Equal(new System.Numerics.Vector2(640f / 2048f, 180f / 2048f), img.Uv0);
        Assert.Equal(new System.Numerics.Vector2(960f / 2048f, 360f / 2048f), img.Uv1);
        Assert.NotNull(atlas.TryGetImage("atlas:entities/Other"));
        Assert.Equal(1, uploads);                                         // two pictures, one page, one upload
        Assert.Null(atlas.TryGetImage("atlas:entities/Nope"));
        Assert.Null(atlas.TryGetImage(Path.Combine("/th", "x.png")));     // a file path is not an atlas key

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++) { _ = atlas.TryGetImage("atlas:entities/Tank_X"); _ = atlas.TryGetImage("atlas:entities/Other"); }
        Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);   // the steady frame allocates nothing

        int failed = 0;
        var broken = AtlasOf(_ => { failed++; return null; });
        Assert.Null(broken.TryGetImage("atlas:entities/Tank_X"));
        Assert.Null(broken.TryGetImage("atlas:entities/Other"));
        Assert.Equal(1, failed);                                          // a page that will not load is remembered, not retried
    }

    /// <summary>⭐ CE-4271 — round trip over the SHIPPED files (<c>Thumbnails/entities.atlas.json</c> + its pages, embedded in the assembly): the index parses,
    /// holds the 75 committed pictures sorted by stem with slot == position (6 x 11 cells per page, row-major), every page is an embedded JPEG
    /// well under 1 MB, and <see cref="ThumbnailAtlas.Shared"/> serves the same set. 🔴 Red-proof: a packer that re-orders slots or drops a page ⇒ red.</summary>
    [Fact]
    public void CE4271_TheShippedAtlas_RoundTrips_SortedStems_SlotIsPosition_PagesAreEmbeddedJpegs()
    {
        var asm  = typeof(ThumbnailAtlas).Assembly;
        var json = System.Text.Encoding.UTF8.GetString(EmbeddedAtlasResources.TryRead(asm, ThumbnailAtlas.IndexResourceName) ?? Array.Empty<byte>());
        var idx  = AtlasIndex.Parse(json);
        // ⭐ CE-4273 (Next_2 A-10) — the seed's 75 + the Car. ⛔ SUPERSEDED: "slot = position in sorted order" — true of the seed only; §2j says a name
        //   KEEPS its slot and an addition takes the next free one (the Car sorts among the C's and sits in slot 75). The invariant now: one cell per
        //   name, on the grid, inside the pages.
        Assert.Equal(271, idx.Count);   // ⭐ CE-13444 — + the taxi, its station and the station building (and one picture added before without this number)
           // ⭐ CE-13349 — + the incendiary device (632, page 3); ⭐ CE-13351 — + the patrol policeman (page 3); ⭐ CE-13294 / CE-13296 — + the ambulance, the news van, three helicopters and four station posts (page 3); ⭐ CE-3908 — + the two tankers, the feeder and the two patrol boats (page 3); ⭐ CE-3902 — + the fire engine and the firefighter (page 3); ⭐ CE-3899 — + the two jet skis (page 3); ⭐ CE-3890 — + 2029, the soldier with human eyes (page 3); ⭐ CE-3884 — + the binocular observer (217, page 3); ⭐ CE-19040 — + the LSV, the Shilka, the Fennek, the police Defender, the F/A-18C, the Flak 88, the M-10; ⭐ CE-19037 — + the sea drone charge; ⭐ CE-19027 — + the two Maguras; ⭐ CE-5121 — + the two ferries and the cutter (page 3); ⭐ CE-13187 — + the 19 new unreal-ig types (page 3); ⭐ merge 2026-12-24 — acro's MB-339 (CE-19003) and backend's AAV7A1 (CE-3856) both took page 3 slot (5,0); the AAV7A1 repacked to (0,1); ⭐ CE-19003 — + the MB-339 (page 3); ⭐ CE-3856 — + the AAV7A1 (page 3); ⭐ CE-6616 — + the ten weapon systems listed for the first time (page 2-3); ⭐ CE-13178 — + the three small boats; ⭐ CE-3818 — + the aircraft carrier (page 2); ⭐ CE-3816 — + the ten unreal-ig vehicle models (page 2); ⭐ CE-6579 — + the Assault RHIB and the small ship (page 2); ⭐ CE-4987 — + the US grenadier (216, behaviors `3e91ad81`) and the infantry machine gunner (2028, ui `thumbnails.py --types 2028 --pack`); ⭐ CE-6521 — + the 21 terrain-pick renders (blocks, houses: page 2);// ⭐ CE-3924 — + the police cruiser and the paramedic (page 3); ⭐ U-1b — + the 6 shooting-range targets (page 1, row 7-8); ⭐ CE-4648 — + the 6 Afghan civilians and 3 Afghan fighters (R-1066); + the 6 Middle-East civilians and 3 fighters (the Insurgent REPLACED, not added); ⭐ CE-4623 AU-2 — + the 11 animal thumbnails (80cc7fdda); ⭐ CE-6007 — + the bulldozer (page 1, slot 4/1); ⭐ CE-4618 — + the radar SAM truck (page 1, slot 5/1); ⭐ CE-4621 — + the motorcycle (page 1, slot 0/2); ⭐ CE-4624 — + the mine clearer (page 1, slot 2/2)
        Assert.Equal(271, ThumbnailAtlas.Shared.Count);   // ⭐ CE-13349 — + the incendiary device; ⭐ CE-13351 — + 1; ⭐ CE-13294 / CE-13296 — + the ambulance, the news van, three helicopters and four station posts (page 3); ⭐ CE-3908 — + 5; ⭐ CE-3902 — + 2; ⭐ CE-3899 — + 2; ⭐ CE-3890 — + 2029; ⭐ CE-3884 — + 217; ⭐ CE-19040 — + 7; ⭐ CE-19037 — + 1; ⭐ CE-19027 — + 2; ⭐ CE-5121 — + the two ferries and the cutter (page 3); ⭐ CE-13187 — + 19; ⭐ CE-19003 — + the MB-339; ⭐ CE-3856 — + the AAV7A1   // ⭐ CE-3924 — + the police cruiser and the paramedic (page 3); ⭐ CE-4967 (W-2) — + the 30 captures of the types that had a model and no photo (page 2): animals, soldiers, aircraft, ground vehicles
        Assert.True(idx.TryGet("Car", out _, out _, out _, out _, out _));

        var names = idx.Names.ToList();
        Assert.Equal(names.OrderBy(n => n, StringComparer.Ordinal).ToList(), names);   // the INDEX keeps its keys sorted (one line a name)
        var cells = new HashSet<(int, int, int)>();
        for (int i = 0; i < names.Count; i++)
        {
            Assert.True(idx.TryGet(names[i], out int page, out int x, out int y, out int w, out int h));
            Assert.InRange(page, 0, idx.Pages.Count - 1);
            Assert.Equal(0, x % idx.CellW);
            Assert.Equal(0, y % idx.CellH);
            Assert.InRange(x / idx.CellW, 0, idx.Columns - 1);
            Assert.InRange(y / idx.CellH, 0, idx.Rows - 1);
            Assert.True(cells.Add((page, x, y)), names[i] + " shares a cell");
            Assert.Equal((idx.CellW, idx.CellH), (w, h));
            Assert.True(ThumbnailAtlas.Shared.Contains(names[i]));
        }
        long total = 0;
        foreach (var pg in idx.Pages)
        {
            var bytes = EmbeddedAtlasResources.TryRead(asm, "Thumbnails/" + pg);
            Assert.NotNull(bytes);
            Assert.True(bytes!.Length > 1000 && bytes[0] == 0xFF && bytes[1] == 0xD8, pg + " is not a JPEG");
            total += bytes.Length;
        }
        Assert.True(total < 2_250_000, "the shipped atlas grew to "   // ⭐ CE-13391 — 2.15 → 2.25 MB for the 4 police / gang photos (2.21 MB measured, page 4 opened); ⭐ CE-13296 — 2.05 → 2.15 MB for the 9 station / emergency photos (2.10 MB measured, page 3); ⭐ CE-19040 — 1.95 → 2.05 MB for the 7 new type photos (1.96 MB measured); ⭐ CE-13187 — 1.8 → 1.95 MB for the 19 new type photos (1.87 MB measured, page 3); ⭐ CE-6616 — 1.7 → 1.8 MB for the 10 weapon-system photos (1.73 MB measured, page 3 = 86 KB); ⭐ CE-13178 — 1.6 → 1.7 MB for the 3 small-boat photos (1.62 MB measured); ⭐ CE-3781 — 1.4 → 1.6 MB for the 9 renders of the boats, robots, drone team post and drone carriers (1.50 MB measured); ⭐ CE-6521 — 1 MB → 1.25 MB for the 21 terrain-pick renders (1.16 MB measured); ⭐ CE-4967 (W-2) — 1.25 → 1.4 MB for the 30 type photos (1.38 MB measured, page 2 grew 155 → 312 KB; JPEG q85 unchanged)
             + total + " bytes");
    }

    /// <summary>⭐ The silent-default rule — a forwarding rail PER production caller of <see cref="ThumbnailAtlas.Shared"/>, asserted on the CONSTRUCTED object: <c>GalleryData.Shipped</c> (its one build, <c>ShippedOver</c>) hands the shared atlas to the
    /// thumbnail map it builds, and <c>EntityAuthoring.CreatePickers</c> wires the same atlas as the image cache's RESIDENT lookup. 🔴 Red-proof: either caller dropping the argument ⇒ red.</summary>
    [Fact]
    public void CE4271_EveryProductionCaller_PassesTheSharedAtlas()
    {
        var shipped = GalleryData.ShippedOver(ContentLayout.ThumbnailAssets(ContentLayout.TryFindSourceTree()!));
        Assert.NotNull(shipped);
        Assert.Same(ThumbnailAtlas.Shared, shipped!.Thumbnails.Atlas);

        var pickers = Hrot.UI.Common.AddEntity.EntityAuthoring.CreatePickers(recent: new NodeEditor.UI.Picker.RecentStore());
        var resident = pickers.Images.Resident;
        Assert.NotNull(resident);
        Assert.Same(ThumbnailAtlas.Shared, Assert.IsType<ResidentPickerImages>(resident!.Target).Atlas);   // the delegate is the combined resident lookup (atlas + unit symbols, CE-4967) over the SHARED atlas

        // and the source says so, in the one place each is built (a second `new ThumbnailMap(` / `new PickerImageCache(` in production would be a path round the rail)
        string pack = File.ReadAllText(Path.Combine(Fdp.Testing.TestRepo.Root, "Hrot/Engine/Hrot.Presentation/AddEntity/ThumbnailMap.cs"));
        Assert.Contains("TryLoad(folder, out _, ThumbnailAtlas.Shared)", pack);
    }

    [Fact]
    public void CE4142_GL2_TheThumbnailPath_IsThePickerEntrysImageKey_OnlyInTheGallery()
    {
        var db = OneTank("mine");
        var g = Gallery("mine.png");
        var c = EntityTypeCatalog.Build(db, gallery: g);

        Assert.Equal(Path.Combine("/th", "mine.png"), EntityTypeCatalog.ToPickerEntries(c, true, gallery: true).Single().ImageKey);
        Assert.Null(EntityTypeCatalog.ToPickerEntries(c, true).Single().ImageKey);   // the plain tree row stays as it was
    }

    [Fact]
    public void CE4142_GL2_ShippedMapJson_Parses_AndAnExplicitNameSurvivesTheTkbBuilder()
    {
        Assert.NotNull(ShippedGallery().Thumbnails);   // map.json shipped (empty until the director-stills run) and valid

        var db = new TkbDatabase();
        db.Register(new TkbTemplate("Thing", 90101));
        new NedTkbBuilder(db).WithVisual(90101, v => v.ThumbnailName = "thing");
        Assert.Equal("thing", db.GetByType(90101).GetDescriptor<VisualDefinitionDto>()!.ThumbnailName);
    }

    [Theory]
    [InlineData("""{ "thumbnails": [ { "mask": "q", "file": "a.png" } ] }""")]
    [InlineData("""{ "thumbnails": [ { "mask": "1.1" } ] }""")]
    public void CE4142_GL2_ABrokenMapFile_IsRefused(string json)
        => Assert.Throws<FormatException>(() => ThumbnailMap.Parse(json, "/th"));

    // ── PlacementToolRegistry.Arm ────────────────────────────────────────────

    private sealed class RecordingSpawn : ISpawnController
    {
        public readonly List<string> Calls = new();
        public void StartPlacementMode(long tkbType, string? initialPropertiesJson = null) => Calls.Add($"point {tkbType} {initialPropertiesJson}");
        public void StartAreaAuthoringMode(string styleOverrideJson = "") => Calls.Add("area");
        public void StartAreaAuthoringMode(long tkbType, string styleOverrideJson = "") => Calls.Add($"area:{tkbType}");
        public void StartRouteAuthoringMode() => Calls.Add("route");
        public void StartZoneAuthoringMode(string styleOverrideJson = "") => Calls.Add("zone");
    }

    [Fact]
    public void CE1017_Arm_APhysicalType_ArmsThePointToolWithTheSide()
    {
        var spawn = new RecordingSpawn();

        Assert.True(PlacementToolRegistry.Arm(spawn, TkbEntityTypes.Tank_T72, eForceIdentifier.FORCE_OPPOSING));

        Assert.Equal($"point {TkbEntityTypes.Tank_T72} {{\"Affiliation\":\"FORCE_OPPOSING\"}}", Assert.Single(spawn.Calls));
    }

    /// <summary>⭐ Player Join S2-a — a Deploy Role is a graphic placed with the POINT tool (a role has no outline): arming it starts placement mode for 8815. ✅ Red-proof: its tool registered as an area ⇒ red.</summary>
    [Fact]
    public void PlayerJoinS2_ADeployRole_ArmsThePointTool()
    {
        var spawn = new RecordingSpawn();
        Assert.True(PlacementToolRegistry.Arm(spawn, TkbEntityTypes.DeployRole, eForceIdentifier.FORCE_FRIENDLY));
        Assert.StartsWith($"point {TkbEntityTypes.DeployRole} ", Assert.Single(spawn.Calls));
        Assert.Equal(PlacementToolKind.Point, PlacementToolRegistry.ToolFor(TkbEntityTypes.DeployRole));
    }

    [Theory]
    [InlineData(TkbEntityTypes.TacGraphic_Area, "area")]
    [InlineData(TkbEntityTypes.TacGraphic_Route, "route")]
    [InlineData(TkbEntityTypes.TerrainZone, "zone")]
    [InlineData(TkbEntityTypes.WeatherRegion, "area:8811")]   // ⭐ CE-1161 — an area born as a Weather Region
    [InlineData(TkbEntityTypes.StoneSource, "area:8812")]     // ⭐ CE-3235 — an area born as a Stone Source
    [InlineData(TkbEntityTypes.AnimalArea, "area:712")]       // ⭐ CE-18057 — an area born with animals in it. 🔴 Red-proof: its row out of Graphics ⇒ the point tool is armed ⇒ red
    [InlineData(TkbEntityTypes.SpawnArea, "area:8814")]       // ⭐ Player Join S2-b — an area born as a Spawn Area
    public void CE1017_Arm_AGraphic_ArmsItsOwnTool_NoSideAsked(long tkbType, string expected)
    {
        var spawn = new RecordingSpawn();

        Assert.True(PlacementToolRegistry.Arm(spawn, tkbType, eForceIdentifier.FORCE_FRIENDLY));

        Assert.Equal(expected, Assert.Single(spawn.Calls));
    }

    [Fact]
    public void CE1017_Arm_ATypeWithNoTool_ArmsNothing()
    {
        var spawn = new RecordingSpawn();

        Assert.False(PlacementToolRegistry.Arm(spawn, TkbEntityTypes.TacGraphic_FireLine, eForceIdentifier.FORCE_FRIENDLY));

        Assert.Empty(spawn.Calls);
    }
    // ── ⭐ CE-4210 MA-7 — Add Entity ▸ Macros ────────────────────────────────────────────────────

    private static readonly string[] SomeMacros = { "test/fire-team", "forces/squad", "solo" };

    [Fact]
    public void CE4210_MA7_TheBareMacroInstanceType_IsNotAPlaceableProp()
    {
        var c = EntityTypeCatalog.Build(BuiltIn(), gallery: ShippedGallery());
        Assert.DoesNotContain(c, e => e.TkbType == TkbEntityTypes.ScenarioMacro && e.MacroPath is null);   // 8813 (DIS 5.0.0.90) used to land in Props
        Assert.DoesNotContain(c, e => e.Group == "Props" && e.DisText == "5.0.0.90");
        Assert.DoesNotContain(EntityTypeCatalog.SpawnerEntries(BuiltIn()), e => (long)e.TkbId == TkbEntityTypes.ScenarioMacro);
    }

    [Fact]
    public void CE4210_MA7_TheMacroFiles_AreTheMacrosGroup_EachWithItsPath()
    {
        var c = EntityTypeCatalog.Build(BuiltIn(), gallery: ShippedGallery(), macros: SomeMacros);

        var macros = c.Where(e => e.MacroPath is not null).ToList();
        Assert.Equal(SomeMacros.OrderBy(x => x), macros.Select(e => e.MacroPath!).OrderBy(x => x));
        Assert.All(macros, e => { Assert.Equal("Macros", e.Group); Assert.True(e.HasSide); Assert.Equal(PlacementToolKind.Point, e.Tool); Assert.Equal(TkbEntityTypes.ScenarioMacro, (long)e.TkbType); });
        var fire = macros.Single(e => e.MacroPath == "test/fire-team");
        Assert.Equal("fire-team", fire.Name);
        Assert.Equal("test", fire.Chip);                       // the folder is the chip
        Assert.Equal("Macros/test", fire.GalleryCategory);
        Assert.Equal("Macros", macros.Single(e => e.MacroPath == "solo").GalleryCategory);
        Assert.Contains("Macros", ShippedGallery().Groups.SidebarOrder);
        Assert.Equal(EntityTypeCatalog.ToPickerEntries(c, sideBearing: true, gallery: true).Count(p => ((EntityTypeEntry)p.Tag!).MacroPath is not null), 3);
    }

    [Fact]
    public void CE4210_MA7_WithNoMacroListing_ThereAreNoMacroEntries()
        => Assert.DoesNotContain(EntityTypeCatalog.Build(BuiltIn(), gallery: ShippedGallery()), e => e.MacroPath is not null);

    [Fact]
    public void CE4210_MA7_ArmMacro_ArmsThePointToolOnTheInstanceType_WithThePathInTheJson()
    {
        var spawn = new RecordingSpawn();
        Assert.True(PlacementToolRegistry.ArmMacro(spawn, "test/fire-team", eForceIdentifier.FORCE_FRIENDLY));
        var call = Assert.Single(spawn.Calls);
        Assert.StartsWith($"point {TkbEntityTypes.ScenarioMacro} ", call);
        var (rest, macro) = MacroBirth.Split(call.Substring(call.IndexOf('{')));
        Assert.Equal("test/fire-team", macro);
        Assert.Contains("FORCE_FRIENDLY", rest);   // the affiliation stays for the attribute compiler
        Assert.False(PlacementToolRegistry.ArmMacro(spawn, " ", eForceIdentifier.FORCE_FRIENDLY));
    }

    /// <summary>⭐ CE-4953 K-5 — the with-its-men marker round-trips through the placement JSON: marked, it splits back out (rest intact); unmarked, nothing changes. ✅ Red-proof: make <c>Mark</c> a no-op ⇒ red.</summary>
    [Fact]
    public void CE4953_MembersBirth_MarkThenSplit_RoundTrips_AndLeavesTheRestOfTheJsonAlone()
    {
        Assert.Equal((null, false), MembersBirth.Split(null));
        Assert.Equal(("{\"Affiliation\":\"x\"}", false), MembersBirth.Split("{\"Affiliation\":\"x\"}"));

        var bare = MembersBirth.Mark(null);
        Assert.Equal((null, true), MembersBirth.Split(bare));

        var marked = MembersBirth.Mark("{\"Affiliation\":\"x\"}");
        Assert.Contains(MembersBirth.MembersKey, marked);
        Assert.Equal(("{\"Affiliation\":\"x\"}", true), MembersBirth.Split(marked));
        Assert.Equal(marked, MembersBirth.Mark(marked));                                     // marking twice changes nothing

        // composes with the other per-placement carriers: each Split takes only its own key
        var both = MembersBirth.Mark(MacroBirth.PlacementJson(eForceIdentifier.FORCE_FRIENDLY, "p"));
        var (afterMembers, on) = MembersBirth.Split(both);
        Assert.True(on);
        var (rest, macro) = MacroBirth.Split(afterMembers);
        Assert.Equal("p", macro);
        Assert.Contains("FORCE_FRIENDLY", rest);
        Assert.DoesNotContain(MembersBirth.MembersKey, rest);

        Assert.Equal(("not json {", false), MembersBirth.Split("not json {"));               // unparseable passes through
    }

    [Fact]
    public void CE4210_MA7_MacroBirth_SplitsThePathOut_AndAddsTheInstanceOnce()
    {
        Assert.Equal(("{\"Affiliation\":\"x\"}", null), MacroBirth.Split("{\"Affiliation\":\"x\"}"));
        Assert.Equal((null, "p"), MacroBirth.Split("{\"$macro\":\"p\"}"));
        Assert.Equal((null, null), MacroBirth.Split(null));

        var comps = new List<object>();
        MacroBirth.BornWith(TkbEntityTypes.ScenarioMacro, "p", comps);
        MacroBirth.BornWith(TkbEntityTypes.ScenarioMacro, "p", comps);                       // never twice
        var mi = Assert.IsType<Fdp.Toolkit.Scenario.MacroInstance>(Assert.Single(comps));
        Assert.Equal(("p", "{}"), (mi.Macro, mi.ArgsJson));
        var other = new List<object>();
        MacroBirth.BornWith(TkbEntityTypes.Tank_T72, "p", other);                            // only the instance type
        MacroBirth.BornWith(TkbEntityTypes.ScenarioMacro, null, other);                      // and only with a path
        Assert.Empty(other);
    }

    [Fact]
    public void CE4210_MA7_TheGroupsFile_MayNameAMacrosGroup_ButItTakesNoMasks()
    {
        Assert.Equal("Macros", GalleryGroups.Parse("""{ "groups": [ { "name": "Macros", "macros": true } ] }""").MacrosName);
        Assert.Throws<FormatException>(() => GalleryGroups.Parse("""{ "groups": [ { "name": "M", "macros": true, "masks": [ "1" ] } ] }"""));
    }

    /// <summary>⭐ SD-S5e (DESIGN_Simulated_Devices §3.10b D-179; mockup panels 29 / 31) — the gallery's DEVICES group: a device type (no DIS type) lands in it, not in
    /// <i>Other</i>; the shipped groups file names one; it takes no masks. 🔴 Red-proof: <c>Classify</c> ignoring <c>device</c> ⇒ <i>Other</i> ⇒ red.</summary>
    [Fact]
    public void SDS5e_DeviceTypes_AreTheDevicesGroup()
    {
        var groups = GalleryGroups.Parse("""{ "groups": [ { "name": "Soldiers", "masks": [ "3" ] }, { "name": "Devices", "devices": true } ] }""");
        Assert.Equal("Devices", groups.DevicesName);
        Assert.Equal(("Devices", (string?)null), groups.Classify(null, PlacementToolKind.Point, hasSide: true, DisNameTable.Default, device: true));
        Assert.Equal(GalleryGroups.OtherName, groups.Classify(null, PlacementToolKind.Point, hasSide: true, DisNameTable.Default).Group);   // not a device: as before
        Assert.Throws<FormatException>(() => GalleryGroups.Parse("""{ "groups": [ { "name": "D", "devices": true, "masks": [ "1" ] } ] }"""));
        var shipped = GalleryGroups.Parse(File.ReadAllText(Path.Combine(Fdp.Testing.TestRepo.Root, "assets", "thumbnails", "groups.json")));
        Assert.Equal("Devices", shipped.DevicesName);
    }

    /// <summary>⭐ SD-S5e (DESIGN_Simulated_Devices §3.10b D-174; mockup panel 29) — the type CHOOSER is the same gallery: opened on <i>Devices</i>, titled by the asking list,
    /// with ONE footer action (<i>Equip</i>, not <i>Place on map</i>); a confirmed pick of a device hands its TYPE back and arms nothing; another action's result is ignored.
    /// 🔴 Red-proof: <c>OpenTypePick</c> not passing the group ⇒ red.</summary>
    [Fact]
    public void SDS5e_TheTypeChooser_IsTheGalleryOnDevices_AndAPickHandsBackTheType()
    {
        var tkb = BuiltIn();
        PickerRequest? opened = null; Action<PickerResult>? confirm = null;
        var action = new AddEntityAction(() => tkb, () => (r, c) => { opened = r; confirm = c; }, () => null, gallery: () => ShippedGallery());
        long chosen = 0;
        Assert.True(action.OpenTypePick("Devices", "Equip a device", "Equip", t => chosen = t));
        Assert.Equal("Devices", opened!.InitialGroup);
        Assert.Equal("Equip a device", opened.Title);
        var footer = Assert.Single(opened.Actions!);
        Assert.Equal(("Equip", AddEntityAction.ChooseActionId), (footer.Label, footer.Id));
        var bino = opened.ItemsProvider!().Single(p => p.Tag is EntityTypeEntry e && e.TkbType == Hrot.Map.Common.TkbEntityTypes.Device_Binoculars);
        Assert.Null(footer.DisabledReason!(bino));
        confirm!(new PickerResult(new[] { bino }) { ActionId = "place" });
        Assert.Equal(0, chosen);   // not the chooser's action
        confirm(new PickerResult(new[] { bino }) { ActionId = AddEntityAction.ChooseActionId });
        Assert.Equal(Hrot.Map.Common.TkbEntityTypes.Device_Binoculars, chosen);
        Assert.False(new AddEntityAction(() => tkb, () => (_, _) => { }, () => null).OpenTypePick("Devices", "t", "a", _ => { }));   // no gallery data ⇒ nothing opens
    }

    /// <summary>⭐ CE-6665 — the device chooser offers EVERY device, palette-hidden ones included (the RWS console: T56 authors a man holding one), and nothing
    /// that is not a device; the Add Entity palette still hides the console. 🔴 Red-proof: <c>TypePickRequest</c> not passing <c>devicesOnly</c> ⇒ red.</summary>
    [Fact]
    public void CE6665_TheDeviceChooser_OffersEveryDevice_AndOnlyDevices()
    {
        var tkb = BuiltIn();
        var offered = AddEntityAction.TypePickRequest(tkb, ShippedGallery(), "Devices", "Equip a device", "Equip").ItemsProvider!()
            .Select(p => p.Tag).OfType<EntityTypeEntry>().ToList();
        Assert.Contains(offered, e => e.TkbType == Hrot.Map.Common.TkbEntityTypes.Device_RwsConsole);
        Assert.Contains(offered, e => e.TkbType == Hrot.Map.Common.TkbEntityTypes.Device_Binoculars);
        Assert.All(offered, e => Assert.NotNull(tkb.GetByType(e.TkbType.Value)!.GetDescriptor<Fdp.Toolkit.Tkb.Domain.DeviceDefDto>()));
        Assert.DoesNotContain(EntityTypeCatalog.Build(tkb, gallery: ShippedGallery()), e => e.TkbType == Hrot.Map.Common.TkbEntityTypes.Device_RwsConsole);
    }

    // ── CE-2138 C2 — the class table must not move a built-in type (handoff Track C §3: a golden taken BEFORE C2) ─────────

    /// <summary>Every built-in type's 3-D family, picker folder and fallback icon, one line each, ordered by type.</summary>
    internal static string BuiltInSnapshot(ITkbDatabase db)
    {
        var lines = new List<string>();
        foreach (var t in db.GetAll().OrderBy(t => t.TkbType))
            lines.Add($"{t.TkbType} {t.Name} | dis {(t.DisType.Value != 0 ? t.DisType.ToString() : "-")} | " +
                      $"family {Hrot.UI.Common.Map3D.VisualFamilies.Of(t)} | folder {EntityTypeCatalog.CategoryOf(t, DisNameTable.Default)} | " +
                      $"icon {EntityTypeCatalog.FallbackIconName(t) ?? "-"}");
        return string.Join("\n", lines);
    }

    /// <summary>Every DIS level the names table names (a number it does not name reads "Category 7" and is left out).</summary>
    internal static string DisNamesSnapshot(DisNameTable names)
    {
        var lines = new List<string>();
        for (int k = 1; k <= 255; k++)
        {
            string kn = names.KindName((byte)k);
            if (kn != $"Kind {k}") lines.Add($"{k} {kn}");
            for (int d = 1; d <= 255; d++)
            {
                string dn = names.DomainName((byte)k, (byte)d);
                if (dn != $"Domain {d}") lines.Add($"{k}.{d} {dn}");
                for (int c = 1; c <= 255; c++)
                {
                    string cn = names.CategoryName((byte)k, (byte)d, (byte)c);
                    if (cn != $"Category {c}") lines.Add($"{k}.{d}.*.{c} {cn}");
                }
            }
        }
        for (int c = 1; c <= ushort.MaxValue; c++)
        {
            string n = names.CountryName((ushort)c);
            if (n != $"Country {c}") lines.Add($"country {c} {n}");
        }
        return string.Join("\n", lines);
    }

    /// <summary>⭐ The golden, taken on the pre-C2 code (<c>VisualFamilies</c>' switches + <c>DisNames.json</c>). C2 (CE-2138)
    /// must keep every line; C3 (CE-2139) moves only the three units, on purpose: DIS 1.1.225 → 11.1.225.&lt;arm&gt;.&lt;echelon&gt;.&lt;variant&gt;,
    /// folder Units/United States → Units/Land/United States/&lt;arm&gt; (family and icon unchanged).</summary>
    private const string BuiltInGolden = """
        100 M1 Abrams | dis 1.1.225.1.1.3.0 | family Tank | folder Platform/Land/United States/Tank | icon _tank
        101 M2 Bradley IFV | dis 1.1.225.2.1.1.0 | family Afv | folder Platform/Land/United States/Armored Fighting Vehicle | icon _afv
        102 HMMWV (M2, crewed) | dis 1.1.225.6.1.18.0 | family WheeledUtility | folder Platform/Land/United States/Small Wheeled Utility Vehicle | icon _wheeled
        103 T-72 | dis 1.1.222.1.2.1.0 | family Tank | folder Platform/Land/Russia/Tank | icon _tank
        104 Technical (HMG) | dis 1.1.0.6.4.0.1 | family WheeledUtility | folder Platform/Land/Small Wheeled Utility Vehicle | icon _wheeled
        105 Technical (ATGM) | dis 1.1.0.6.4.0.2 | family WheeledUtility | folder Platform/Land/Small Wheeled Utility Vehicle | icon _wheeled
        106 Pickup (Toyota) | dis 1.1.0.6.4.0.0 | family WheeledUtility | folder Platform/Land/Small Wheeled Utility Vehicle | icon _wheeled
        107 M109 155 mm self-propelled howitzer | dis 1.1.225.4.3.7.0 | family SpArtillery | folder Platform/Land/United States/Self-Propelled Artillery | icon _tank
        108 Technical (DShK) | dis 1.1.0.6.4.0.3 | family WheeledUtility | folder Platform/Land/Small Wheeled Utility Vehicle | icon _wheeled
        109 Technical (minigun) | dis 1.1.0.6.4.0.4 | family WheeledUtility | folder Platform/Land/Small Wheeled Utility Vehicle | icon _wheeled
        110 Technical (ZU-23-2) | dis 1.1.0.6.4.0.5 | family WheeledUtility | folder Platform/Land/Small Wheeled Utility Vehicle | icon _wheeled
        111 HMMWV (M2, no crew) | dis 1.1.225.6.1.18.200 | family WheeledUtility | folder Platform/Land/United States/Small Wheeled Utility Vehicle | icon _wheeled
        112 Bulldozer (D9-class) | dis 1.1.225.3.22.0.0 | family Bulldozer | folder Platform/Land/United States/Armored Utility Vehicle | icon -
        113 HMMWV (drone jammer) | dis 1.1.225.6.1.34.200 | family WheeledUtility | folder Platform/Land/United States/Small Wheeled Utility Vehicle | icon _wheeled
        114 Radar SAM vehicle | dis 1.1.222.28.200.0.0 | family AirDefenceVehicle | folder Platform/Land/Russia/Air Defence Vehicle | icon _wheeled
        115 Motorcycle | dis 1.1.0.80.0.0.0 | family Motorcycle | folder Platform/Land/Motorcycle | icon _motorcycle
        116 Mine Clearer (engineer tank) | dis 1.1.225.3.31.0.0 | family MineClearer | folder Platform/Land/United States/Armored Utility Vehicle | icon _tank
        117 M67 flame tank | dis 1.1.225.1.1.3.200 | family Tank | folder Platform/Land/United States/Tank | icon _tank
        118 Assault Bridge Layer | dis 1.1.225.3.4.1.0 | family BridgeLayer | folder Platform/Land/United States/Armored Utility Vehicle | icon _tank
        119 Floating Bridge Engineer | dis 1.1.225.7.200.0.0 | family FloatingBridge | folder Platform/Land/United States/Large Wheeled Utility Vehicle | icon _wheeled
        120 HMMWV (observer, rangefinder) | dis 1.1.225.6.1.7.200 | family WheeledUtility | folder Platform/Land/United States/Small Wheeled Utility Vehicle | icon _wheeled
        121 HMMWV (RWS) | dis 1.1.225.6.1.32.0 | family WheeledUtility | folder Platform/Land/United States/Small Wheeled Utility Vehicle | icon _wheeled
        122 HMMWV (cabin) | dis 1.1.225.6.1.7.0 | family WheeledUtility | folder Platform/Land/United States/Small Wheeled Utility Vehicle | icon _wheeled
        123 HMMWV (cabin, RWS) | dis 1.1.225.6.1.32.200 | family WheeledUtility | folder Platform/Land/United States/Small Wheeled Utility Vehicle | icon _wheeled
        124 Swift boat (PCF) | dis 1.3.225.7.0.0.0 | family PatrolCraft | folder Platform/Surface/United States/Patrol Craft | icon -
        125 CB90 combat boat | dis 1.3.205.7.0.0.0 | family CombatBoat | folder Platform/Surface/Sweden/Patrol Craft | icon -
        126 Landing craft (LCM) | dis 1.3.225.11.0.0.0 | family LandingCraft | folder Platform/Surface/United States/Landing Craft | icon -
        127 Speedboat | dis 1.3.0.84.1.0.0 | family Motorboat | folder Platform/Surface/Private Motorboat | icon -
        128 HMMWV (drone launcher) | dis 1.1.225.6.1.18.201 | family WheeledUtility | folder Platform/Land/United States/Small Wheeled Utility Vehicle | icon _wheeled
        129 Gun robot | dis 1.1.0.50.200.0.0 | family Ugv | folder Platform/Land/Unmanned Ground Vehicle | icon -
        130 Kamikaze robot | dis 1.1.0.50.201.0.0 | family Ugv | folder Platform/Land/Unmanned Ground Vehicle | icon -
        131 Assault RHIB | dis 1.3.225.18.0.0.0 | family AssaultRhib | folder Platform/Surface/United States/Assault Boat | icon -
        132 Small ship (patrol / support) | dis 1.3.225.16.0.0.0 | family SmallShip | folder Platform/Surface/United States/Small Ship | icon -
        133 Leopard 2 | dis 1.1.78.1.2.0.0 | family Tank | folder Platform/Land/Germany/Tank | icon _tank
        134 T-62A | dis 1.1.222.1.4.1.0 | family Tank | folder Platform/Land/Russia/Tank | icon _tank
        135 EBRC Jaguar | dis 1.1.71.2.17.0.0 | family Afv | folder Platform/Land/France/Armored Fighting Vehicle | icon _afv
        136 Patriot launcher (trailer) | dis 1.1.225.28.2.2.2 | family AirDefenceVehicle | folder Platform/Land/United States/Air Defence Vehicle | icon _wheeled
        137 Patriot launcher (MAN truck) | dis 1.1.78.28.4.2.2 | family AirDefenceVehicle | folder Platform/Land/Germany/Air Defence Vehicle | icon _wheeled
        138 Renault TRM radar truck | dis 1.1.71.28.200.0.0 | family AirDefenceVehicle | folder Platform/Land/France/Air Defence Vehicle | icon _wheeled
        139 Aircraft carrier (CVN-65) | dis 1.3.225.1.2.1.0 | family SmallShip | folder Platform/Surface/United States/Carrier | icon -
        140 Rescue inflatable | dis 1.3.0.101.3.0.0 | family AssaultRhib | folder Platform/Surface/Life-Saving Equipment | icon -
        141 Combat rubber raiding craft (CRRC) | dis 1.3.225.65.2.0.0 | family AssaultRhib | folder Platform/Surface/United States/Inflatable Boat | icon -
        142 Fast RIB | dis 1.3.225.65.200.0.0 | family AssaultRhib | folder Platform/Surface/United States/Inflatable Boat | icon -
        143 AAV7A1 amphibious assault vehicle | dis 1.1.225.2.4.1.0 | family Afv | folder Platform/Land/United States/Armored Fighting Vehicle | icon _afv
        144 Magura V5 USV | dis 1.3.260.50.200.0.0 | family Motorboat | folder Platform/Surface/Ukraine/Unmanned Surface Vehicle | icon -
        145 Magura V3 USV | dis 1.3.260.50.201.0.0 | family Motorboat | folder Platform/Surface/Ukraine/Unmanned Surface Vehicle | icon -
        146 Sea Baby USV | dis 1.3.260.50.202.0.0 | family Motorboat | folder Platform/Surface/Ukraine/Unmanned Surface Vehicle | icon -
        147 Frigate (FFG-7 Oliver Hazard Perry) | dis 1.3.225.6.200.0.0 | family SmallShip | folder Platform/Surface/United States/Guided Missile Frigate | icon -
        148 Frigate (Type 054A) | dis 1.3.45.6.200.0.0 | family SmallShip | folder Platform/Surface/China/Guided Missile Frigate | icon -
        149 SPz Puma IFV | dis 1.1.78.2.200.0.0 | family Afv | folder Platform/Land/Germany/Armored Fighting Vehicle | icon _afv
        150 T-72B3 | dis 1.1.222.1.200.0.0 | family Tank | folder Platform/Land/Russia/Tank | icon _tank
        151 Dongfeng EQ240 truck | dis 1.1.45.7.201.0.0 | family WheeledUtility | folder Platform/Land/China/Large Wheeled Utility Vehicle | icon _wheeled
        152 M978 HEMTT fuel tanker | dis 1.1.225.7.202.0.0 | family WheeledUtility | folder Platform/Land/United States/Large Wheeled Utility Vehicle | icon _wheeled
        153 GAZ Tigr | dis 1.1.222.6.200.0.0 | family WheeledUtility | folder Platform/Land/Russia/Small Wheeled Utility Vehicle | icon _wheeled
        154 Oshkosh M-ATV | dis 1.1.225.6.200.0.0 | family WheeledUtility | folder Platform/Land/United States/Small Wheeled Utility Vehicle | icon _wheeled
        155 Foxhound LPPV | dis 1.1.224.6.200.0.0 | family WheeledUtility | folder Platform/Land/United Kingdom/Small Wheeled Utility Vehicle | icon _wheeled
        156 S-400 launcher (5P85TE2) | dis 1.1.222.28.201.0.0 | family AirDefenceVehicle | folder Platform/Land/Russia/Air Defence Vehicle | icon _wheeled
        157 Coastal EO lookout (mast) | dis 1.1.71.28.201.0.0 | family AirDefenceVehicle | folder Platform/Land/France/Air Defence Vehicle | icon _wheeled
        158 Car ferry (LCT) | dis 1.3.120.80.4.0.0 | family SmallShip | folder Platform/Surface/South Korea/Passenger Vessel | icon -
        159 Cruise ferry (Cinderella) | dis 1.3.70.80.2.0.0 | family SmallShip | folder Platform/Surface/Finland/Passenger Vessel | icon -
        160 Coast guard cutter | dis 1.3.225.7.200.0.0 | family CombatBoat | folder Platform/Surface/United States/Patrol Craft | icon -
        161 Magura V5 drone carrier | dis 1.3.260.50.203.0.0 | family Motorboat | folder Platform/Surface/Ukraine/Unmanned Surface Vehicle | icon -
        162 Magura V7 USV | dis 1.3.260.50.204.0.0 | family Motorboat | folder Platform/Surface/Ukraine/Unmanned Surface Vehicle | icon -
        163 Landing / support ship (Damen LSV) | dis 1.3.153.16.200.0.0 | family SmallShip | folder Platform/Surface/Netherlands/Small Ship | icon -
        164 ZSU-23-4 Shilka | dis 1.1.222.2.202.0.0 | family Afv | folder Platform/Land/Russia/Armored Fighting Vehicle | icon _afv
        165 Fennek | dis 1.1.78.2.201.0.0 | family Afv | folder Platform/Land/Germany/Armored Fighting Vehicle | icon _afv
        166 Police car (Defender 110) | dis 1.1.0.81.210.0.0 | family WheeledCar | folder Platform/Land/Car | icon _wheeled
        167 Submarine (Type 209) | dis 1.4.120.5.200.0.0 | family SmallShip | folder Platform/Subsurface/South Korea/Attack Submarine (conventional) | icon -
        168 Jet ski | dis 1.3.0.84.200.0.0 | family Motorboat | folder Platform/Surface/Private Motorboat | icon -
        169 Jet ski (swim platform) | dis 1.3.0.84.201.0.0 | family Motorboat | folder Platform/Surface/Private Motorboat | icon -
        170 Fire engine | dis 1.1.0.7.210.0.0 | family WheeledUtility | folder Platform/Land/Large Wheeled Utility Vehicle | icon _wheeled
        171 Crude tanker (Suezmax) | dis 1.3.0.82.200.0.0 | family SmallShip | folder Platform/Surface/Tanker | icon -
        172 Crude tanker (VLCC) | dis 1.3.0.82.201.0.0 | family SmallShip | folder Platform/Surface/Tanker | icon -
        173 Container feeder (coaster) | dis 1.3.0.81.200.0.0 | family SmallShip | folder Platform/Surface/Dry Cargo Ship | icon -
        174 Patrol boat (18 m) | dis 1.3.0.7.201.0.0 | family CombatBoat | folder Platform/Surface/Patrol Craft | icon -
        175 Patrol boat (M21) | dis 1.3.0.7.202.0.0 | family CombatBoat | folder Platform/Surface/Patrol Craft | icon -
        176 Ambulance | dis 1.1.0.81.211.0.0 | family WheeledCar | folder Platform/Land/Car | icon _wheeled
        177 News van | dis 1.1.0.81.212.0.0 | family WheeledCar | folder Platform/Land/Car | icon _wheeled
        178 Police cruiser | dis 1.1.0.81.213.0.0 | family WheeledCar | folder Platform/Land/Car | icon _wheeled
        179 Armed response vehicle | dis 1.1.0.81.210.1.0 | family WheeledCar | folder Platform/Land/Car | icon _wheeled
        180 VAB armoured personnel carrier | dis 1.1.71.2.200.0.0 | family Afv | folder Platform/Land/France/Armored Fighting Vehicle | icon _afv
        181 Taxi | dis 1.1.0.81.214.0.0 | family WheeledCar | folder Platform/Land/Car | icon _wheeled
        200 Rifleman | dis 3.1.225.11.5.42.0 | family Person | folder Life Form/Land/United States/Army | icon _person
        201 Officer | dis 3.1.225.11.150.30.0 | family Person | folder Life Form/Land/United States/Army | icon _person
        202 Rifleman (Stinger) | dis 3.1.225.11.85.2.0 | family Person | folder Life Form/Land/United States/Army | icon _person
        203 Rifleman (Igla) | dis 3.1.222.11.85.22.0 | family Person | folder Life Form/Land/Russia/Army | icon _person
        204 Paratrooper | dis 3.1.225.11.5.42.200 | family Person | folder Life Form/Land/United States/Army | icon _person
        205 SF operator | dis 3.1.225.30.5.43.0 | family Person | folder Life Form/Land/United States/Special Operations Forces | icon _person
        206 Pilot | dis 3.1.225.13.80.31.0 | family Person | folder Life Form/Land/United States/Air Force | icon _person
        207 Automatic rifleman (M249) | dis 3.1.225.11.35.20.0 | family Person | folder Life Form/Land/United States/Army | icon _person
        208 Machine gunner (PKM) | dis 3.1.222.11.35.140.0 | family Person | folder Life Form/Land/Russia/Army | icon _person
        209 Sniper (M24) | dis 3.1.225.11.15.37.0 | family Person | folder Life Form/Land/United States/Army | icon _person
        210 Marksman (M110) | dis 3.1.225.11.15.46.0 | family Person | folder Life Form/Land/United States/Army | icon _person
        211 Marksman (SVD) | dis 3.1.222.11.15.40.0 | family Person | folder Life Form/Land/Russia/Army | icon _person
        212 Rifleman (anti-drone shotgun) | dis 3.1.225.11.25.41.0 | family Person | folder Life Form/Land/United States/Army | icon _person
        213 Rifleman (anti-drone shotgun, red) | dis 3.1.222.11.25.41.0 | family Person | folder Life Form/Land/Russia/Army | icon _person
        214 Hunter (12-gauge) | dis 3.1.225.130.25.38.0 | family Person | folder Life Form/Land/United States/Civilian | icon _person
        215 Observer (thermal sight) | dis 3.1.225.11.151.0.0 | family Person | folder Life Form/Land/United States/Army | icon _person
        216 Rifleman (grenadier) | dis 3.1.225.11.1.20.0 | family Person | folder Life Form/Land/United States/Army | icon _person
        217 Observer (binoculars) | dis 3.1.225.11.150.0.0 | family Person | folder Life Form/Land/United States/Army | icon _person
        301 Tank Platoon | dis 11.1.225.2.4.1.0 | family Unit | folder Units/Land/United States/Armor | icon _unit
        302 Infantry Squad | dis 11.1.225.1.2.1.0 | family Unit | folder Units/Land/United States/Infantry | icon _unit
        303 Tank Platoon (Auto Spawn) | dis 11.1.225.2.4.2.0 | family Unit | folder Units/Land/United States/Armor | icon _unit
        304 Artillery Battery | dis 11.1.225.4.5.1.0 | family Unit | folder Units/Land/United States/Artillery | icon _unit
        305 Infantry Platoon | dis 11.1.225.1.4.1.0 | family Unit | folder Units/Land/United States/Infantry | icon _unit
        306 Infantry Company | dis 11.1.225.1.5.1.0 | family Unit | folder Units/Land/United States/Infantry | icon _unit
        307 Aircraft Flight | dis 11.2.225.1.3.1.0 | family Unit | folder Units/Air/United States/Aircraft | icon _unit
        308 Police patrol | dis 11.1.0.50.1.1.0 | family Unit | folder Units/Land/Police | icon _unit
        309 Fire crew | dis 11.1.0.70.1.1.0 | family Unit | folder Units/Land/Fire Service | icon _unit
        310 Ambulance crew | dis 11.1.0.120.1.1.0 | family Unit | folder Units/Land/Medical | icon _unit
        311 News crew | dis 11.1.0.130.1.1.0 | family Unit | folder Units/Land/Civil | icon _unit
        400 UH-60A Black Hawk | dis 1.2.225.21.2.1.0 | family Helicopter | folder Platform/Air/United States/Utility Helicopter | icon -
        401 F-16C Fighting Falcon | dis 1.2.225.1.3.3.0 | family Jet | folder Platform/Air/United States/Fighter/Air Defense | icon -
        402 C-130H Hercules | dis 1.2.225.4.1.23.0 | family CargoPlane | folder Platform/Air/United States/Cargo/Tanker | icon -
        403 FPV drone | dis 1.2.0.50.200.0.0 | family Drone | folder Platform/Air/Unmanned Air Vehicle | icon -
        404 UH-60A Black Hawk (doors off) | dis 1.2.225.21.2.1.200 | family Helicopter | folder Platform/Air/United States/Utility Helicopter | icon -
        405 A-10C Thunderbolt II | dis 1.2.225.2.4.3.0 | family AttackJet | folder Platform/Air/United States/Attack/Strike | icon -
        406 AH-64 Apache (attack helicopter) | dis 1.2.225.20.1.0.0 | family AttackHelicopter | folder Platform/Air/United States/Attack Helicopter | icon -
        407 Recon drone | dis 1.2.0.50.201.0.0 | family Drone | folder Platform/Air/Unmanned Air Vehicle | icon -
        408 Bomber drone | dis 1.2.0.50.202.0.0 | family Drone | folder Platform/Air/Unmanned Air Vehicle | icon -
        409 MiG-29 Fulcrum | dis 1.2.222.1.2.0.0 | family TwinEngineJet | folder Platform/Air/Russia/Fighter/Air Defense | icon -
        410 A-10C (napalm) | dis 1.2.225.2.4.3.200 | family AttackJet | folder Platform/Air/United States/Attack/Strike | icon -
        411 Dragon | dis 1.2.0.20.199.0.0 | family Dragon | folder Platform/Air/Attack Helicopter | icon -
        412 AH-64 (flame) | dis 1.2.225.20.1.0.200 | family AttackHelicopter | folder Platform/Air/United States/Attack Helicopter | icon -
        413 A-10C (GBU-12) | dis 1.2.225.2.4.3.201 | family AttackJet | folder Platform/Air/United States/Attack/Strike | icon -
        414 UH-60A Black Hawk (drone carrier) | dis 1.2.225.21.2.1.201 | family Helicopter | folder Platform/Air/United States/Utility Helicopter | icon -
        415 CH-47 Chinook | dis 1.2.225.23.1.1.0 | family Helicopter | folder Platform/Air/United States/Cargo Helicopter | icon -
        416 MH-6 Little Bird | dis 1.2.225.25.4.1.0 | family Helicopter | folder Platform/Air/United States/Special Operations Helicopter | icon -
        417 RAH-66 Comanche (attack helicopter) | dis 1.2.225.20.4.0.0 | family AttackHelicopter | folder Platform/Air/United States/Attack Helicopter | icon -
        418 Cessna 172 | dis 1.2.225.85.11.1.0 | family Jet | folder Platform/Air/United States/Civilian Fixed Wing Aircraft | icon -
        419 MB-339 PAN | dis 1.2.106.40.200.0.0 | family Jet | folder Platform/Air/Italy/Trainer | icon -
        420 Orion-E UAV | dis 1.2.222.50.200.0.0 | family Jet | folder Platform/Air/Russia/Unmanned Air Vehicle | icon -
        421 Chaklun UAV | dis 1.2.260.50.203.0.0 | family Jet | folder Platform/Air/Ukraine/Unmanned Air Vehicle | icon -
        422 P1-SUN interceptor drone | dis 1.2.260.50.204.0.0 | family Drone | folder Platform/Air/Ukraine/Unmanned Air Vehicle | icon -
        423 Su-75 Checkmate | dis 1.2.222.1.200.0.0 | family Jet | folder Platform/Air/Russia/Fighter/Air Defense | icon -
        424 UH-1Y Venom | dis 1.2.225.21.200.0.0 | family Helicopter | folder Platform/Air/United States/Utility Helicopter | icon -
        425 V-22 Osprey | dis 1.2.225.23.200.0.0 | family Helicopter | folder Platform/Air/United States/Cargo Helicopter | icon -
        426 F/A-18C Hornet | dis 1.2.225.1.9.3.0 | family Jet | folder Platform/Air/United States/Fighter/Air Defense | icon -
        427 Air ambulance (H135) | dis 1.2.0.21.210.0.0 | family Helicopter | folder Platform/Air/Utility Helicopter | icon -
        428 Police helicopter (H135) | dis 1.2.0.21.211.0.0 | family Helicopter | folder Platform/Air/Utility Helicopter | icon -
        429 News helicopter (AS350) | dis 1.2.0.21.212.0.0 | family Helicopter | folder Platform/Air/Utility Helicopter | icon -
        600 M2 HMG | dis 1.1.0.42.1.1.0 | family WeaponSystem | folder Platform/Land/Fixed Gun | icon -
        601 DShK HMG | dis 1.1.0.42.1.2.0 | family WeaponSystem | folder Platform/Land/Fixed Gun | icon -
        602 M134 minigun | dis 1.1.0.42.2.0.0 | family WeaponSystem | folder Platform/Land/Fixed Gun | icon -
        603 Javelin | dis 1.1.0.43.1.1.0 | family WeaponSystem | folder Platform/Land/Fixed Missile Launcher | icon -
        604 NLAW | dis 1.1.0.43.2.1.0 | family WeaponSystem | folder Platform/Land/Fixed Missile Launcher | icon -
        605 M72 LAW | dis 1.1.0.43.2.2.0 | family WeaponSystem | folder Platform/Land/Fixed Missile Launcher | icon -
        606 Kornet (tripod) | dis 1.1.0.43.1.2.0 | family WeaponSystem | folder Platform/Land/Fixed Missile Launcher | icon -
        607 TOW (tripod) | dis 1.1.0.43.1.3.0 | family WeaponSystem | folder Platform/Land/Fixed Missile Launcher | icon -
        608 Sentry gun | dis 1.1.0.42.4.0.0 | family WeaponSystem | folder Platform/Land/Fixed Gun | icon -
        609 60 mm mortar | dis 1.1.225.10.2.0.0 | family WeaponSystem | folder Platform/Land/United States/Mortar | icon -
        610 81 mm mortar | dis 1.1.225.10.8.0.0 | family WeaponSystem | folder Platform/Land/United States/Mortar | icon -
        611 120 mm mortar | dis 1.1.225.10.9.0.0 | family WeaponSystem | folder Platform/Land/United States/Mortar | icon -
        612 105 mm towed howitzer | dis 1.1.225.5.4.0.0 | family WeaponSystem | folder Platform/Land/United States/Towed Artillery | icon -
        613 Stinger (MANPADS) | dis 1.1.0.43.3.1.0 | family WeaponSystem | folder Platform/Land/Fixed Missile Launcher | icon -
        614 Igla (MANPADS) | dis 1.1.0.43.3.2.0 | family WeaponSystem | folder Platform/Land/Fixed Missile Launcher | icon -
        615 ZU-23-2 | dis 1.1.0.42.5.0.0 | family WeaponSystem | folder Platform/Land/Fixed Gun | icon -
        616 Rifle (pick-up) | dis 1.1.0.42.6.0.0 | family WeaponSystem | folder Platform/Land/Fixed Gun | icon -
        617 Pistol (pick-up) | dis 1.1.0.42.7.0.0 | family WeaponSystem | folder Platform/Land/Fixed Gun | icon -
        618 Explosive charge | dis 1.1.0.43.4.0.0 | family WeaponSystem | folder Platform/Land/Fixed Missile Launcher | icon -
        619 TOW (tripod, sight unit) | dis 1.1.0.43.1.3.1 | family WeaponSystem | folder Platform/Land/Fixed Missile Launcher | icon -
        620 RWS 7.62 mm MG | dis 1.1.0.42.3.0.0 | family WeaponSystem | folder Platform/Land/Fixed Gun | icon -
        621 Malyutka (suitcase) | dis 1.1.0.43.1.4.0 | family WeaponSystem | folder Platform/Land/Fixed Missile Launcher | icon -
        622 Spike-LR (tripod, lock unit) | dis 1.1.0.43.1.5.0 | family WeaponSystem | folder Platform/Land/Fixed Missile Launcher | icon -
        623 Javelin (tripod, lock unit) | dis 1.1.0.43.1.1.1 | family WeaponSystem | folder Platform/Land/Fixed Missile Launcher | icon -
        624 Spike-LR (tripod, auto-view) | dis 1.1.0.43.1.5.1 | family WeaponSystem | folder Platform/Land/Fixed Missile Launcher | icon -
        625 M4A1 | dis 1.1.0.42.6.1.0 | family WeaponSystem | folder Platform/Land/Fixed Gun | icon -
        626 Glock 17 | dis 1.1.0.42.7.1.0 | family WeaponSystem | folder Platform/Land/Fixed Gun | icon -
        627 Gun robot 7.62 mm MG | dis 1.1.0.42.3.1.0 | family WeaponSystem | folder Platform/Land/Fixed Gun | icon -
        628 7.62 mm MG (pintle) | dis 1.1.0.42.8.0.0 | family WeaponSystem | folder Platform/Land/Fixed Gun | icon -
        629 Sea drone charge | dis 1.1.0.43.4.1.0 | family WeaponSystem | folder Platform/Land/Fixed Missile Launcher | icon -
        630 88 mm Flak 18/36 | dis 1.1.78.42.200.0.0 | family WeaponSystem | folder Platform/Land/Germany/Fixed Gun | icon -
        631 152 mm M-10 howitzer | dis 1.1.222.5.200.0.0 | family WeaponSystem | folder Platform/Land/Russia/Towed Artillery | icon -
        632 Incendiary device | dis 1.1.0.43.4.0.7 | family WeaponSystem | folder Platform/Land/Fixed Missile Launcher | icon -
        640 Laser rangefinder | dis - | family Device | folder Devices | icon -
        641 Binoculars | dis - | family Device | folder Devices | icon -
        642 Drone station | dis - | family Device | folder Devices | icon -
        643 Laser designator | dis - | family Device | folder Devices | icon -
        644 Launcher sight unit | dis - | family Device | folder Devices | icon -
        645 RWS console | dis - | family Device | folder Devices | icon -
        646 9S415 control box | dis - | family Device | folder Devices | icon -
        647 Lock-on missile unit | dis - | family Device | folder Devices | icon -
        648 Lock-on missile unit (auto-view) | dis - | family Device | folder Devices | icon -
        649 Rifle device | dis - | family Device | folder Devices | icon -
        650 Driver controls | dis - | family Device | folder Devices | icon -
        651 Heart-rate belt | dis - | family Device | folder Devices | icon -
        652 Hand jammer | dis - | family Device | folder Devices | icon -
        660 Hospital station | dis 5.1.0.30.210.0.0 | family StationPost | folder Cultural Feature/Land/Temporary Building Structure | icon -
        661 Fire station | dis 5.1.0.30.211.0.0 | family StationPost | folder Cultural Feature/Land/Temporary Building Structure | icon -
        662 Police station | dis 5.1.0.30.212.0.0 | family StationPost | folder Cultural Feature/Land/Temporary Building Structure | icon -
        663 News station | dis 5.1.0.30.213.0.0 | family StationPost | folder Cultural Feature/Land/Temporary Building Structure | icon -
        664 Taxi station | dis 5.1.0.30.214.0.0 | family StationPost | folder Cultural Feature/Land/Temporary Building Structure | icon -
        1002 CivilianCar | dis 1.1.0.81.10.0.0 | family WheeledCar | folder Platform/Land/Car | icon _wheeled
        1050 Hatchback | dis 1.1.0.81.52.0.0 | family WheeledCar | folder Platform/Land/Car | icon _wheeled
        1051 DeliveryVan | dis 1.1.0.83.74.0.0 | family WheeledCar | folder Platform/Land/Cargo Truck | icon _wheeled
        1052 CityBus | dis 1.1.0.82.1.0.0 | family WheeledCar | folder Platform/Land/Bus | icon _wheeled
        1053 BoxTruck | dis 1.1.0.83.101.0.0 | family WheeledCar | folder Platform/Land/Cargo Truck | icon _wheeled
        1054 Sedan | dis 1.1.0.81.43.0.0 | family WheeledCar | folder Platform/Land/Car | icon _wheeled
        1055 Estate | dis 1.1.0.81.63.0.0 | family WheeledCar | folder Platform/Land/Car | icon _wheeled
        1056 Suv | dis 1.1.0.81.113.0.0 | family WheeledCar | folder Platform/Land/Car | icon _wheeled
        1101 CivilianAdultMale | dis 3.1.0.130.0.0.70 | family Person | folder Life Form/Land/Civilian | icon _person
        1102 CivilianAdultFemale | dis 3.1.0.130.0.0.170 | family Person | folder Life Form/Land/Civilian | icon _person
        1103 CivilianMinor | dis 3.1.0.130.0.0.30 | family Person | folder Life Form/Land/Civilian | icon _person
        1104 CivilianElderly | dis 3.1.0.130.0.0.90 | family Person | folder Life Form/Land/Civilian | icon _person
        1105 CivilianMiddleEastMan | dis 3.1.102.130.0.0.70 | family Person | folder Life Form/Land/Iraq/Civilian | icon _person
        1106 CivilianMiddleEastWoman | dis 3.1.102.130.0.0.170 | family Person | folder Life Form/Land/Iraq/Civilian | icon _person
        1107 CivilianMiddleEastBoy | dis 3.1.102.130.0.0.30 | family Person | folder Life Form/Land/Iraq/Civilian | icon _person
        1108 CivilianMiddleEastGirl | dis 3.1.102.130.0.0.130 | family Person | folder Life Form/Land/Iraq/Civilian | icon _person
        1109 CivilianMiddleEastElderlyMan | dis 3.1.102.130.0.0.90 | family Person | folder Life Form/Land/Iraq/Civilian | icon _person
        1110 CivilianMiddleEastElderlyWoman | dis 3.1.102.130.0.0.190 | family Person | folder Life Form/Land/Iraq/Civilian | icon _person
        1111 CivilianAfghanMan | dis 3.1.1.130.0.0.70 | family Person | folder Life Form/Land/Afghanistan/Civilian | icon _person
        1112 CivilianAfghanWoman | dis 3.1.1.130.0.0.170 | family Person | folder Life Form/Land/Afghanistan/Civilian | icon _person
        1113 CivilianAfghanBoy | dis 3.1.1.130.0.0.30 | family Person | folder Life Form/Land/Afghanistan/Civilian | icon _person
        1114 CivilianAfghanGirl | dis 3.1.1.130.0.0.130 | family Person | folder Life Form/Land/Afghanistan/Civilian | icon _person
        1115 CivilianAfghanElderlyMan | dis 3.1.1.130.0.0.90 | family Person | folder Life Form/Land/Afghanistan/Civilian | icon _person
        1116 CivilianAfghanElderlyWoman | dis 3.1.1.130.0.0.190 | family Person | folder Life Form/Land/Afghanistan/Civilian | icon _person
        1117 Firefighter | dis 3.1.0.130.200.0.70 | family Person | folder Life Form/Land/Civilian | icon _person
        1118 Paramedic | dis 3.1.0.130.201.0.70 | family Person | folder Life Form/Land/Civilian | icon _person
        1119 CivilianRobber | dis 3.1.0.130.13.0.70 | family Person | folder Life Form/Land/Civilian | icon _person
        1201 SecurityShield | dis 3.1.0.50.150.0.0 | family Person | folder Life Form/Land/Law Enforcement | icon _person
        1202 SecurityBaton | dis 3.1.0.50.1.0.0 | family Person | folder Life Form/Land/Law Enforcement | icon _person
        1203 SecurityLauncher | dis 3.1.0.50.30.0.0 | family Person | folder Life Form/Land/Law Enforcement | icon _person
        1204 SecurityPatrol | dis 3.1.0.50.13.0.0 | family Person | folder Life Form/Land/Law Enforcement | icon _person
        1205 SecurityArmedResponse | dis 3.1.0.50.5.0.0 | family Person | folder Life Form/Land/Law Enforcement | icon _person
        2001 MilitaryAPC | dis 1.1.0.2.0.0.0 | family Afv | folder Platform/Land/Armored Fighting Vehicle | icon _afv
        2002 InfantrySoldier | dis 3.1.0.10.5.0.0 | family Person | folder Life Form/Land/Conventional Armed Forces | icon _person
        2003 Insurgent | dis 3.1.0.102.45.110.0 | family Person | folder Life Form/Land/Insurgent | icon _person
        2004 Grenadier | dis 3.1.0.10.1.20.0 | family Person | folder Life Form/Land/Conventional Armed Forces | icon _person
        2005 MortarTeam | dis 3.1.0.10.75.0.0 | family Person | folder Life Form/Land/Conventional Armed Forces | icon _person
        2006 JavelinTeam | dis 3.1.0.10.50.60.0 | family Person | folder Life Form/Land/Conventional Armed Forces | icon _person
        2007 NlawGunner | dis 3.1.0.10.50.83.0 | family Person | folder Life Form/Land/Conventional Armed Forces | icon _person
        2008 UnarmedFighter | dis 3.1.0.100.0.0.0 | family Person | folder Life Form/Land/Irregular Forces | icon _person
        2009 AssaultRifleman | dis 3.1.0.10.5.0.200 | family Person | folder Life Form/Land/Conventional Armed Forces | icon _person
        2010 MiddleEastFighter | dis 3.1.0.102.5.112.0 | family Person | folder Life Form/Land/Insurgent | icon _person
        2012 MiddleEastMachineGunner | dis 3.1.0.102.35.140.0 | family Person | folder Life Form/Land/Insurgent | icon _person
        2013 Archer | dis 3.1.0.100.1.200.0 | family Person | folder Life Form/Land/Irregular Forces | icon _person
        2014 Crossbowman | dis 3.1.0.100.1.201.0 | family Person | folder Life Form/Land/Irregular Forces | icon _person
        2015 ArcheryTarget | dis 5.1.0.5.25.200.0 | family Target | folder Cultural Feature/Land/Obstacle | icon -
        2016 Native American warrior | dis 3.1.0.100.1.202.0 | family Person | folder Life Form/Land/Irregular Forces | icon _person
        2017 TraineeBody | dis 3.1.0.10.0.0.0 | family Person | folder Life Form/Land/Conventional Armed Forces | icon _person
        2019 AfghanFighter | dis 3.1.1.101.5.112.0 | family Person | folder Life Form/Land/Afghanistan/Terrorist Combatant | icon _person
        2020 AfghanFighterRpg | dis 3.1.1.101.45.110.0 | family Person | folder Life Form/Land/Afghanistan/Terrorist Combatant | icon _person
        2021 AfghanMachineGunner | dis 3.1.1.101.35.140.0 | family Person | folder Life Form/Land/Afghanistan/Terrorist Combatant | icon _person
        2022 FlamethrowerSoldier | dis 3.1.0.10.65.0.0 | family Person | folder Life Form/Land/Conventional Armed Forces | icon _person
        2023 RoundTenRing | dis 5.1.0.5.25.201.0 | family Target | folder Cultural Feature/Land/Obstacle | icon -
        2024 FullSilhouette | dis 5.1.0.5.25.202.0 | family Target | folder Cultural Feature/Land/Obstacle | icon -
        2025 HalfSilhouette | dis 5.1.0.5.25.203.0 | family Target | folder Cultural Feature/Land/Obstacle | icon -
        2026 HeadTarget | dis 5.1.0.5.25.204.0 | family Target | folder Cultural Feature/Land/Obstacle | icon -
        2027 NoShootSilhouette | dis 5.1.0.5.25.205.0 | family Target | folder Cultural Feature/Land/Obstacle | icon -
        2028 InfantryMachineGunner | dis 3.1.0.10.35.0.0 | family Person | folder Life Form/Land/Conventional Armed Forces | icon _person
        2029 InfantrySoldierHumanEyes | dis 3.1.0.10.5.0.201 | family Person | folder Life Form/Land/Conventional Armed Forces | icon _person
        2030 GangMember | dis 3.1.0.100.5.112.0 | family Person | folder Life Form/Land/Irregular Forces | icon _person
        2031 GangMemberPistol | dis 3.1.0.100.13.0.0 | family Person | folder Life Form/Land/Irregular Forces | icon _person
        8801 TacGraphic_FireLine | dis - | family Unknown | folder Other | icon -
        8802 TacGraphic_Route | dis - | family Unknown | folder Other | icon -
        8803 TacGraphic_Area | dis - | family Unknown | folder Other | icon -
        8805 Door | dis - | family Unknown | folder Other | icon -
        8806 Car | dis 1.1.0.81.0.0.0 | family WheeledCar | folder Platform/Land/Car | icon _wheeled
        8807 Sandbag wall | dis 5.1.0.5.47.0.0 | family Unknown | folder Cultural Feature/Land/Obstacle | icon -
        8808 Concrete block | dis 5.1.0.5.15.0.0 | family Unknown | folder Cultural Feature/Land/Obstacle | icon -
        8809 Crate | dis 5.1.0.5.21.0.0 | family Unknown | folder Cultural Feature/Land/Obstacle | icon -
        8810 World Environment | dis - | family Unknown | folder Other | icon -
        8811 Weather Region | dis - | family Unknown | folder Other | icon -
        8812 Stone Source | dis - | family Unknown | folder Other | icon -
        8813 Scenario Macro | dis 5.0.0.90.0.0.0 | family Unknown | folder Cultural Feature/Scenario Macro | icon -
        8814 Spawn Area | dis - | family Unknown | folder Other | icon -
        8815 Deploy Role | dis - | family Unknown | folder Other | icon -
        8816 Point | dis - | family Unknown | folder Other | icon -
        8817 Terrain Block | dis - | family Unknown | folder Other | icon -
        8818 Terrain Feature | dis - | family Unknown | folder Other | icon -
        8819 Wreck | dis 5.1.0.5.200.0.0 | family Unknown | folder Cultural Feature/Land/Obstacle | icon -
        8820 Barrel | dis 5.1.0.5.54.0.0 | family Unknown | folder Cultural Feature/Land/Obstacle | icon -
        8821 Jersey barrier | dis 5.1.0.5.15.0.1 | family Unknown | folder Cultural Feature/Land/Obstacle | icon -
        8822 Guard booth | dis 5.1.0.30.0.0.0 | family Unknown | folder Cultural Feature/Land/Temporary Building Structure | icon -
        8823 Barrel, water-filled | dis 5.1.0.5.54.0.1 | family Unknown | folder Cultural Feature/Land/Obstacle | icon -
        8824 Barrel, sand-filled | dis 5.1.0.5.54.0.2 | family Unknown | folder Cultural Feature/Land/Obstacle | icon -
        8825 Assault bridge | dis 5.1.0.1.11.0.0 | family LaidAssaultBridge | folder Cultural Feature/Land/Bridge | icon -
        8826 Floating bridge | dis 5.1.0.1.12.0.0 | family LaidFloatingBridge | folder Cultural Feature/Land/Bridge | icon -
        8827 Ladder | dis 5.1.0.5.201.0.0 | family PlacedLadder | folder Cultural Feature/Land/Obstacle | icon -
        8828 Drone team post | dis 5.1.0.30.201.0.0 | family DroneTeamPost | folder Cultural Feature/Land/Temporary Building Structure | icon -
        8830 Minefield | dis 5.1.0.5.11.0.0 | family Unknown | folder Cultural Feature/Land/Obstacle | icon -
        8840 Air Arena | dis - | family Unknown | folder Other | icon -
        8841 Ambience Layer | dis - | family Unknown | folder Other | icon -
        8850 Traffic | dis - | family Unknown | folder Other | icon -
        8851 SUMO car | dis 1.1.0.81.0.0.200 | family WheeledCar | folder Platform/Land/Car | icon _wheeled
        8860 Objective | dis - | family Unknown | folder Other | icon -
        8861 Trigger | dis - | family Unknown | folder Other | icon -
        8870 Course | dis - | family Unknown | folder Other | icon -
        8880 Lift Car | dis 5.1.0.5.202.0.0 | family Unknown | folder Cultural Feature/Land/Obstacle | icon -
        8881 Train Car | dis 5.1.0.5.203.0.0 | family Unknown | folder Cultural Feature/Land/Obstacle | icon -
        """;

    /// <summary>⭐ The DIS names as <c>DisNames.json</c> held them — the class table must name exactly these levels; ⭐ C3 adds the
    /// unit Kind (11) and its arms, nothing else. ⭐ Weapon systems WS-1 adds the land class 1.1.*.50 (DESIGN_Weapon_Systems §5),
    /// deliberately.</summary>
    private const string DisNamesGolden = """
        1 Platform
        1.1 Land
        1.1.*.1 Tank
        1.1.*.2 Armored Fighting Vehicle
        1.1.*.3 Armored Utility Vehicle
        1.1.*.4 Self-Propelled Artillery
        1.1.*.5 Towed Artillery
        1.1.*.6 Small Wheeled Utility Vehicle
        1.1.*.7 Large Wheeled Utility Vehicle
        1.1.*.8 Small Tracked Utility Vehicle
        1.1.*.9 Large Tracked Utility Vehicle
        1.1.*.10 Mortar
        1.1.*.28 Air Defence Vehicle
        1.1.*.42 Fixed Gun
        1.1.*.43 Fixed Missile Launcher
        1.1.*.50 Unmanned Ground Vehicle
        1.1.*.80 Motorcycle
        1.1.*.81 Car
        1.1.*.82 Bus
        1.1.*.83 Cargo Truck
        1.2 Air
        1.2.*.1 Fighter/Air Defense
        1.2.*.2 Attack/Strike
        1.2.*.3 Bomber
        1.2.*.4 Cargo/Tanker
        1.2.*.5 ASW/Patrol/Observation
        1.2.*.6 Electronic Warfare
        1.2.*.7 Reconnaissance
        1.2.*.8 Surveillance/C2 (AEW)
        1.2.*.20 Attack Helicopter
        1.2.*.21 Utility Helicopter
        1.2.*.22 ASW/Patrol Helicopter
        1.2.*.23 Cargo Helicopter
        1.2.*.24 Observation Helicopter
        1.2.*.25 Special Operations Helicopter
        1.2.*.40 Trainer
        1.2.*.47 Light/Patrol Craft
        1.2.*.50 Unmanned Air Vehicle
        1.2.*.57 Non-Combatant Commercial Aircraft
        1.2.*.85 Civilian Fixed Wing Aircraft
        1.3 Surface
        1.3.*.1 Carrier
        1.3.*.6 Guided Missile Frigate
        1.3.*.7 Patrol Craft
        1.3.*.11 Landing Craft
        1.3.*.16 Small Ship
        1.3.*.18 Assault Boat
        1.3.*.50 Unmanned Surface Vehicle
        1.3.*.65 Inflatable Boat
        1.3.*.80 Passenger Vessel
        1.3.*.81 Dry Cargo Ship
        1.3.*.82 Tanker
        1.3.*.84 Private Motorboat
        1.3.*.101 Life-Saving Equipment
        1.4 Subsurface
        1.4.*.5 Attack Submarine (conventional)
        1.5 Space
        2 Munition
        3 Life Form
        3.1 Land
        3.1.*.10 Conventional Armed Forces
        3.1.*.11 Army
        3.1.*.13 Air Force
        3.1.*.30 Special Operations Forces
        3.1.*.50 Law Enforcement
        3.1.*.100 Irregular Forces
        3.1.*.101 Terrorist Combatant
        3.1.*.102 Insurgent
        3.1.*.130 Civilian
        3.1.*.200 Mammal
        3.2 Air
        3.2.*.200 Bird
        3.3 Surface
        3.4 Subsurface
        4 Environmental
        5 Cultural Feature
        5.1 Land
        5.1.*.1 Bridge
        5.1.*.5 Obstacle
        5.1.*.30 Temporary Building Structure
        6 Supply
        7 Radio
        8 Expendable
        9 Sensor/Emitter
        11 Units
        11.1 Land
        11.1.*.1 Infantry
        11.1.*.2 Armor
        11.1.*.3 Mechanized Infantry
        11.1.*.4 Artillery
        11.1.*.5 Reconnaissance
        11.1.*.50 Police
        11.1.*.70 Fire Service
        11.1.*.120 Medical
        11.1.*.130 Civil
        11.2 Air
        11.2.*.1 Aircraft
        country 1 Afghanistan
        country 45 China
        country 70 Finland
        country 71 France
        country 78 Germany
        country 102 Iraq
        country 105 Israel
        country 106 Italy
        country 120 South Korea
        country 153 Netherlands
        country 205 Sweden
        country 222 Russia
        country 224 United Kingdom
        country 225 United States
        country 260 Ukraine
        """;

    [Fact]
    public void CE2138_EveryBuiltInType_KeepsIts3dFamily_PickerFolder_AndIcon()
        => Assert.Equal(BuiltInGolden, BuiltInSnapshot(BuiltIn()));

    [Fact]
    public void CE2138_TheDisNames_AreUnchanged_ByTheMoveIntoCode()
        => Assert.Equal(DisNamesGolden, DisNamesSnapshot(DisNameTable.Default));

    // ── ⭐ CE-4967 (W-2) — every type the picker offers shows a PICTURE ─────────────────────────────────────────────────────────────────────

    private static (IReadOnlyList<EntityTypeEntry> Catalog, TkbDatabase Db) AllBuiltIn(GalleryData g)
    {
        var db = new TkbDatabase(); Hrot.Map.Common.HrotEnvironment.RegisterBuiltInTkb(db);
        return (EntityTypeCatalog.Build(db, gallery: g, symbolSide: GizmoMap.Contracts.Symbology.SymbolAffiliation.Friend), db);
    }

    /// <summary>
    /// ⭐ CE-18076 (found walking tutorial T60) — whoever the picker places can be HURT: every person, vehicle, aircraft and boat it offers gets its health from its type (a scenario file
    /// used to write it by hand; a man placed in the editor stood in a flame unharmed). 🔴 Red-proof: the UnarmedFighter's health out ⇒ he is named here.
    /// </summary>
    [Fact]
    public void CE18076_EveryPersonAndPlatformThePickerOffers_HasHealth()
    {
        var db = new TkbDatabase(); Hrot.Map.Common.HrotEnvironment.RegisterBuiltInTkb(db);
        var without = EntityTypeCatalog.Build(db).Where(e => e.HasSide && e.Terrain is null && e.MacroPath is null)
            .Select(e => db.TryGetByType(e.TkbType, out var t) ? t : null)
            .Where(t => t is not null && t.DisType.Kind is 1 or 3 && !(t!.GetDescriptor<Fdp.Toolkit.Tkb.Domain.CombatPlatformDefDto>() is { MaxHealth: > 0 }))
            .Select(t => $"{t!.TkbType} {t.Name} {t.DisType}").ToList();
        Assert.True(without.Count == 0, "placed without health: " + string.Join(" · ", without));
    }

    /// <summary>The types the picker offers (every built-in TKB type and map graphic) whose tile has NO picture: no photo (the atlas / a loose capture), no unit symbol, no glyph. ⭐ The count is the rail; the list is the message.</summary>
    internal static List<string> TypesWithoutAPicture(GalleryData g)
        => AllBuiltIn(g).Catalog.Where(e => e.Terrain is null && e.MacroPath is null && e.Thumbnail is null && e.GlyphKey is null).Select(e => $"{e.TkbType} {e.Name} [{e.Group}]").ToList();

    /// <summary>
    /// ⭐ CE-4967 (W-2, docs/DESIGN_Add_Entity_Picker.md §2j.1) — the picker never shows a bare tile: a type with a model has its PHOTO in the embedded atlas, a UNIT shows its NATO symbol (the map's and the ORBAT's own, <c>symbol/&lt;code&gt;</c>), a map graphic and an
    /// abstract device show their coloured glyph. 🔴 Red-proof built in: the same count over a gallery whose atlas holds nothing is NOT zero (the rail can see a missing photo), and a type's atlas stem removed ⇒ the list names it.
    /// </summary>
    [Fact]
    public void CE4967_EveryTypeThePickerOffers_HasAPhotoASymbolOrAGlyph_NeverABareTile()
    {
        var shipped = GalleryData.ShippedOver(ContentLayout.ThumbnailAssets(ContentLayout.TryFindSourceTree()!))!;
        var bare = TypesWithoutAPicture(shipped);
        Assert.True(bare.Count == 0, "types with no picture (capture them: scripts/thumbnails.py --types <id> --pack): " + string.Join("; ", bare));

        var blind = new GalleryData(shipped.Groups, ThumbnailMap.Parse("""{ "thumbnails": [] }""", "/th", _ => false, new ThumbnailAtlas(AtlasIndex.Empty, _ => null)));
        Assert.NotEmpty(TypesWithoutAPicture(blind));   // no atlas ⇒ the photo types are bare: the rail sees them

        // a unit's picture is its symbol (a key the cache serves), a graphic's and a device's a glyph the Icons table knows
        var (cat, _) = AllBuiltIn(shipped);
        var squad = cat.Single(e => e.Name == "Infantry Squad");
        Assert.StartsWith("symbol/SFGP", squad.Thumbnail);
        Assert.True(GizmoMap.Contracts.Symbology.SymbolCode.TryParse(squad.Thumbnail!.AsSpan(7), out var sym) && sym.Affiliation == GizmoMap.Contracts.Symbology.SymbolAffiliation.Friend);
        foreach (var g in cat.Where(e => e.GlyphKey is not null))
            Assert.True(NodeEditor.Core.Widgets.Icons.TryGet(g.GlyphKey!, out _), g.Name + " names a glyph " + g.GlyphKey + " the Icons table lacks");
        Assert.Contains(cat, e => e.GlyphKey == "gallery/device");
        Assert.Contains(cat, e => e.GlyphKey == "graphic/route");
    }
}
