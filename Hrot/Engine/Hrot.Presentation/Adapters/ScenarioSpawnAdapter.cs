using System;
using System.Linq;
using System.Numerics;
using Fdp.Interfaces;
using Fdp.Core;
using Fdp.Toolkit.Vis2D;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.Replication.Patching;
using Fdp.Toolkit.Vis2D.Components;
using Fdp.Toolkit.Vis2D.Gizmos;
using Fdp.Toolkit.Diagnostics.Gizmos.Systems;
// ⭐ `Hrot.Player.Components` is a NAMESPACE IN Hrot.Core, ⛔ not in the Hrot.Player assembly — measured
//   2026-08-27 after I wrongly called this using stale and the compiler corrected me
//   (EditablePolyline + MapOverlayStyle are declared under it in Hrot.Core/Components/Map).
//   ⇒ it carries NO Hrot.Player reference, which is why this adapter can live here at all.
using Hrot.Map.Common;
using Hrot.Map.Common.Components;
using Hrot.UI.Common.Facades;
using Hrot.ScenarioEditor.Gizmos;
using Fdp.Toolkit.Replication;
using Hrot.Core.Network;
using Hrot.Common.EntityCreation;

namespace Hrot.UI.Common.Adapters
{
    /// <summary>
    /// Implements <see cref="ISpawnController"/> for the offline editor.
    /// Translates spawn requests into <see cref="MapCanvas"/> tool activations:
    /// <list type="bullet">
    ///   <item>Entity placement → <see cref="GlobalGizmoManager"/> (wrapping <see cref="EntityPlacementGizmo"/>).</item>
    ///   <item>Area authoring → <see cref="PointSequenceGizmo"/> registered with <see cref="GlobalGizmoManager"/>.</item>
    ///   <item>Route authoring → <see cref="PointSequenceGizmo"/> registered with <see cref="GlobalGizmoManager"/>.</item>
    /// </list>
    /// No DDS or CycloneDDS references; all dispatch is done through the in-process
    /// <see cref="FdpEventBus"/>.
    /// </summary>
    public sealed class ScenarioSpawnAdapter : ISpawnController, Hrot.UI.Common.AddEntity.ITerrainDrawSource
    {
        private readonly EntityCreation     _creation;
        private readonly Func<string>?      _nameResolver;
        /// <summary>⭐ CE-4312 — the numbered names handed out by recent placements (a placement's entities are created a frame later).</summary>
        private readonly System.Collections.Generic.List<string> _handedOut = new();
        private readonly System.Collections.Generic.List<long> _handedAt = new();
        /// <summary>⭐ CE-6592 — a handed-out name counts only while its creation can still be on the way; after this it is the WORLD's (or gone with a scenario load).
        /// Without it a new scenario in the same session numbered on from the last one ("Infantry Squad 2" first).</summary>
        internal const long HandedOutMs = 5_000;
        internal System.Func<long> NowMs = () => System.Environment.TickCount64;
        private readonly JsonAttributeCompiler? _jsonCompiler;
        private readonly ITkbDatabase?      _tkbDb;
        private readonly GlobalGizmoManager? _globalGizmoManager;
        private readonly Hrot.ScenarioEditor.Tools.ToolController? _tools;
        private long?                        _activeSequenceId;
        // ⭐ Terrain authoring follow-up 2 — what the user chose for the terrain feature being drawn (the drawing panel edits it, the commit reads it)
        private Hrot.UI.Common.AddEntity.TerrainDrawOptions? _terrainDraw;
        Hrot.UI.Common.AddEntity.TerrainDrawOptions? Hrot.UI.Common.AddEntity.ITerrainDrawSource.Options => _terrainDraw;
        private Hrot.UI.Common.AddEntity.TerrainDrawGhost? _ghost;
        /// <summary>⭐ CE-5011 B — the drawing ghost and the just-committed shapes waiting for the bake (this adapter's world).</summary>
        public Hrot.UI.Common.AddEntity.TerrainDrawGhost Ghost => _ghost ??= new Hrot.UI.Common.AddEntity.TerrainDrawGhost(() => _creation.World);
        private Hrot.UI.Common.AddEntity.ObstacleRowOptions? _obstacleRow;   // ⭐ CE-5008 (TE-5) — the armed obstacle-row tool's options
        Hrot.UI.Common.AddEntity.ObstacleRowOptions? Hrot.UI.Common.AddEntity.ITerrainDrawSource.Row => _obstacleRow;
        IReadOnlyList<System.Numerics.Vector2> Hrot.UI.Common.AddEntity.ITerrainDrawSource.Points => (IReadOnlyList<System.Numerics.Vector2>?)_areaArm?.ActiveGizmo?.Session.Points ?? System.Array.Empty<System.Numerics.Vector2>();
        Hrot.UI.Common.AddEntity.TerrainGhostContext? Hrot.UI.Common.AddEntity.ITerrainDrawSource.Context => TerrainContext?.Invoke();   // ⭐ CE-4592 — the ghost's context: the ground read-outs
        void Hrot.UI.Common.AddEntity.ITerrainDrawSource.Finish() => _areaArm?.ActiveGizmo?.OnKeyEvent(Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapKeyboardKey.Enter, true);
        void Hrot.UI.Common.AddEntity.ITerrainDrawSource.Cancel() => _areaArm?.ActiveGizmo?.OnKeyEvent(Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapKeyboardKey.Escape, true);
        /// <summary>⭐ Terrain authoring follow-up 2 — the scatter recipes the drawing panel offers (the host sets them from the recipes that carry a <c>scatter</c> section); empty ⇒ none.</summary>
        public System.Collections.Generic.IReadOnlyList<(string Id, string Name, float Density)> ScatterRecipes { get; set; } = System.Array.Empty<(string, string, float)>();

        /// <summary>
        /// ⭐ <c>E5</c> — the ONE area-authoring mechanism, shared with IG. Created lazily because it
        /// needs the gizmo manager, which is optional on this adapter.
        /// </summary>
        private Hrot.ScenarioEditor.Tools.AreaAuthoringArm? _areaArm;

        // ⚠⚠ The per-invocation parameters, held between Activate() and the arm body — the same shape
        //    EditorZoneAdapter and MapCommandController use, because ToolActivation takes only an Entity.
        // ⭐⭐ _pendingPropertiesJson is CONSUMED by the arm (read-then-clear), and that is load-bearing:
        //    it is what keeps the toolbar's behaviour IDENTICAL to before this split. 📐 Before, the
        //    toolbar path was StartPlacementModeWithLastType() => StartPlacementMode(last, json: null),
        //    i.e. the toolbar always cleared the properties. If the field merely PERSISTED, a toolbar
        //    press after an ORBAT create would silently re-apply that unit's affiliation JSON.
        private string? _pendingPropertiesJson;
        private string  _pendingStyleJson = string.Empty;
        // ⭐ CE-1161 (Weather and Time §7 E-4) — the TKB type the next area tool activation births (a Weather Region, 8811); the plain
        //   StartAreaAuthoringMode resets it to the tactical area.
        private TkbTypeId    _pendingAreaTkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.TacGraphic_Area);

        /// <summary>
        /// The TKB entity type most recently passed to <see cref="StartPlacementMode"/>.
        /// Used by <see cref="StartPlacementModeWithLastType"/> to re-activate placement
        /// without needing a new type selection.
        /// </summary>
        public TkbTypeId LastSelectedTkbType { get; private set; } = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Tank_M1Abrams);

        /// <param name="creation">⭐ <c>CE-259ax</c> — the host's creation pack: every affordance (placement, area, zone, route) ends in ONE call,
        /// <see cref="EntityCreation.RequestEntityCreation"/> (Entity Authoring Surface G1 / acceptance ⑧, §4). ⛔ This adapter no longer maps a
        /// request itself — that was a second copy of what the affordance does.</param>
        /// <param name="nameResolver">⭐ <c>G2</c> — optional: supplies the NAME of each placed entity (a session-sequential generator).
        /// It replaces the TKB-default name; an explicit <c>name</c> in the properties JSON still wins, being compiled on top.</param>
        /// <param name="jsonCompiler">
        /// The JSON->ECS attribute compiler (from <c>AttributeCompilerFactory.Build</c>).
        /// Used to parse <c>InitialAttributesJson</c> into concrete ECS component objects
        /// so the offline spawning pipeline attaches <see cref="EntityInfo"/> (name,
        /// affiliation) without going through the DDS pipeline.
        /// </param>
        /// <param name="tkbDb">
        /// Optional TKB database used to look up the default entity name for the
        /// baseline <see cref="EntityInfo"/> component. When <c>null</c>, the
        /// name defaults to <c>"New Unit"</c>.
        /// </param>
        /// <param name="tools">
        /// 🔒 <b>The host's arbiter</b> — <c>MapInteraction.Tools</c>. ⛔ Optional so tests and
        /// unconverted hosts still work, but a production caller that HAS it must PASS it.
        ///
        /// <para>⚠⚠ <b>This adapter registers only <c>PlaceArea</c> and <c>PlaceRoute</c> — NOT
        /// <c>Spawn</c>.</b> 📐 <c>Spawn</c> is registered by <c>MapInteractionPack.Build</c> (its arm calls
        /// the pack's <c>StartPlacementMode</c> delegate), and the duplicate-id guard is strict, so
        /// registering it here too would throw at composition. ⇒ placement REACHES the arbiter by
        /// <c>Activate(Spawn)</c>, while area/route bring their own ids.</para>
        /// </param>
        public ScenarioSpawnAdapter(
            EntityCreation creation,
            JsonAttributeCompiler? jsonCompiler = null,
            ITkbDatabase? tkbDb = null,
            GlobalGizmoManager? globalGizmoManager = null,
            Hrot.ScenarioEditor.Tools.ToolController? tools = null,
            Func<string>? nameResolver = null)
        {
            _creation     = creation ?? throw new ArgumentNullException(nameof(creation));
            _nameResolver = nameResolver;
            _jsonCompiler = jsonCompiler;
            _tkbDb        = tkbDb;
            _globalGizmoManager = globalGizmoManager;
            _tools        = tools;

            // ⭐ Registered ONCE, here — ⛔ not per activation (the G4 duplicate-id lesson).
            _tools?.Register(
                new Hrot.ScenarioEditor.Tools.ToolDescriptor(
                    Hrot.ScenarioEditor.Tools.ScenarioToolIds.PlaceArea,
                    "Draw Area",
                    Hrot.ScenarioEditor.Tools.ToolModality.Modal,
                    Hrot.ScenarioEditor.Tools.ToolArbiter.Global,
                    Hint: Hrot.ScenarioEditor.Tools.DrawingMenu.AreaHint, Glyph: Fdp.Presentation.Fonts.IconsFontAwesome6.DrawPolygon),   // ⭐ B-17 P2 — the D11 words, stated once
                _ => ArmAreaAuthoring(_pendingAreaTkbType));

            _tools?.Register(
                new Hrot.ScenarioEditor.Tools.ToolDescriptor(
                    Hrot.ScenarioEditor.Tools.ScenarioToolIds.PlaceRoute,
                    "Draw Route",
                    Hrot.ScenarioEditor.Tools.ToolModality.Modal,
                    Hrot.ScenarioEditor.Tools.ToolArbiter.Global,
                    Hint: Hrot.ScenarioEditor.Tools.DrawingMenu.RouteHint, Glyph: Fdp.Presentation.Fonts.IconsFontAwesome6.Route),   // ⭐ B-17 P2 — the D11 words, stated once
                _ => ArmRouteAuthoring());

            // ⭐⭐ E5 — a terrain zone is drawn by the SAME mechanism with a different TkbType, so the
            //   tool costs one registration. ⛔ Without it `TerrainZone` (B1) would be a type nothing
            //   can author — R-133's "a capability reported present that silently no-ops" in its
            //   other direction: a whole stage of zone surfaces (E1 gizmo, E2 menu, E3 view) with no
            //   way to make a zone in the first place.
            _tools?.Register(
                new Hrot.ScenarioEditor.Tools.ToolDescriptor(
                    Hrot.ScenarioEditor.Tools.ScenarioToolIds.PlaceZone,
                    "Draw Zone",
                    Hrot.ScenarioEditor.Tools.ToolModality.Modal,
                    Hrot.ScenarioEditor.Tools.ToolArbiter.Global,
                    Hint: Hrot.ScenarioEditor.Tools.DrawingMenu.AreaHint, Glyph: Fdp.Presentation.Fonts.IconsFontAwesome6.DrawPolygon),   // ⭐ B-17 P2 — the D11 words, stated once
                _ => ArmZoneAuthoring());
        }

        /// <summary>⭐ Terrain authoring U-2 — the ground a block's ghost fits itself to (the editor's base terrain and its folder); null on a host with none (the ghost then draws nothing — the click still places).
        /// Set by <c>EntityAuthoring</c> from its inputs.</summary>
        public Func<Hrot.UI.Common.AddEntity.TerrainGhostContext?>? TerrainContext { get; set; }

        /// <inheritdoc/>
        /// <remarks>
        /// Creates an <see cref="EntityPlacementGizmo"/> registered with <see cref="GlobalGizmoManager"/>.
        /// The gizmo delegate seeds a baseline <see cref="EntityInfo"/> (so the entity always appears
        /// in the ORBAT tree) then uses the shared <see cref="JsonAttributeCompiler"/> to compile
        /// <c>InitialAttributesJson</c> overrides on top, then publishes the completed
        /// <see cref="SpawnEntityCommand"/> onto the local bus.
        /// </remarks>
        public void StartPlacementMode(long tkbType, string? initialPropertiesJson = null)
        {
            LastSelectedTkbType    = (Fdp.Core.TkbTypeId)(tkbType);
            _pendingPropertiesJson = initialPropertiesJson;

            // ⭐⭐⭐ UXI-07 step 4a — ACTIVATE through the arbiter instead of arming directly.
            //   🔴 This used to register an EntityPlacementGizmo straight on GlobalGizmoManager, which is
            //   §4.8's bypass: the gizmo took focus while ToolController still believed a tool held it.
            //   📐 Reached from ScenarioOrbatAdapter.CreateUnit and SpawnerPanel.HandleActivatePlacementTool
            //   — both shared surfaces, so both were bypassing on every host that composes this adapter.
            if (_tools != null)
            {
                _tools.Activate(Hrot.ScenarioEditor.Tools.ScenarioToolIds.Spawn);
                return;
            }

            // ⚠ No arbiter wired ⇒ arm anyway and SAY SO. 🔒 R-137: refusing would cost a capability on a
            //   host that simply has not been converted; silence would hide the bypass this step removes.
            Hrot.ScenarioEditor.Tools.ToolReport.Say(null,
                "entity placement armed WITHOUT an arbiter — ScenarioSpawnAdapter was constructed with no "
              + "ToolController, so this modal cannot displace another (UXI-07 step 4a).");
            ArmPlacement();
        }

        /// <summary>
        /// ⭐⭐⭐ <b>The arm body — and splitting it out is what BREAKS THE RECURSION.</b>
        ///
        /// <para>📐 The loop this avoids, measured: the pack's <c>Spawn</c> arm calls its
        /// <c>StartPlacementMode</c> delegate; the hosts used to point that delegate at
        /// <see cref="StartPlacementModeWithLastType"/>. ⇒ had <see cref="StartPlacementMode"/> simply
        /// called <c>Activate(Spawn)</c>, the chain would be
        /// <c>Activate → arm → StartPlacementModeWithLastType → StartPlacementMode → Activate → …</c>.
        /// ⭐ The hosts now pass THIS body instead, so the cycle cannot form.</para>
        ///
        /// <para>⚠ Reached either through <c>ToolController.Activate</c> (production) or directly when no
        /// arbiter was wired. It CONSUMES <c>_pendingPropertiesJson</c> — see the field's remarks.</para>
        /// </summary>
        private readonly Hrot.UI.Common.AddEntity.TerrainSnap _ladderSnap = new();   // ⭐ CE-3723 — the wall index a placed ladder snaps to

        public Hrot.ScenarioEditor.Tools.ToolActivationOutcome ArmPlacement()
        {
            if (_globalGizmoManager == null)
                return Hrot.ScenarioEditor.Tools.ToolActivationOutcome.Unserviceable;

            var tkbType = LastSelectedTkbType;

            // ⭐⭐ CONSUMED, not merely read — the toolbar path must see null, exactly as it did before.
            // ⭐ CE-4210 MA-7 — a macro placement rides its path in the JSON; split it out here, in the ONE point commit every host passes
            var (initialPropertiesJson, macroPath) = Hrot.UI.Common.AddEntity.MacroBirth.Split(_pendingPropertiesJson);
            // ⭐ Terrain authoring U-2 — a block / house placement rides its spec the same way; its placement state (the seed the next click uses, R's turn, the cached ghost) lives for this armed tool
            (initialPropertiesJson, var terrainSpec) = Hrot.UI.Common.AddEntity.TerrainBirth.Split(initialPropertiesJson);
            // ⭐ CE-4953 — a composite placed WITH ITS MEN rides the marker the same way (DESIGN_Add_Entity_Picker §2k, K-5)
            (initialPropertiesJson, bool withMembers) = Hrot.UI.Common.AddEntity.MembersBirth.Split(initialPropertiesJson);
            var terrainPick = Hrot.UI.Common.AddEntity.TerrainBirth.Parse(terrainSpec);
            var terrainPlacement = terrainPick is { } tp ? new Hrot.UI.Common.AddEntity.TerrainPlacement(tp.Kind, tp.Id, TerrainContext) : null;
            _pendingPropertiesJson    = null;

            var station = terrainPick is { Kind: Hrot.UI.Common.AddEntity.TerrainPickKind.Station } sp ? Hrot.UI.Common.AddEntity.StationBirth.Of(sp.Id) : null;
            var stationKeys = station is null ? null : new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);   // ⭐ CE-13305 — handed out this arming (not yet in the world)

            var id = GlobalGizmoManager.NewId();
            Hrot.Common.Macros.MacroPreviewResult? previewCache = null;
            EntityPlacementGizmo? gizmo = null;
            gizmo = new EntityPlacementGizmo(
                onEntityCreated: cmd =>
                {
                    cmd.InitialComponents ??= new System.Collections.Generic.List<object>();
                    if (withMembers) cmd.WithMembers = true;   // ⭐ CE-4953 — the creation tail spawns the composition's men
                    Hrot.UI.Common.AddEntity.MacroBirth.BornWith(cmd.TkbType, macroPath, cmd.InitialComponents);   // ⭐ CE-4210 MA-7 — the instance is born with its MacroInstance
                    Hrot.UI.Common.AddEntity.GameplayBirth.BornWith(cmd.TkbType, cmd.InitialComponents, cmd.InitialTransform?.Position);          // ⭐ Player Join S2-a — a Deploy Role is born with its DeployRole
                    Hrot.UI.Common.AddEntity.TrackBirth.BornWith(_tkbDb, cmd.TkbType, cmd.InitialTransform?.Rotation ?? Hrot.ScenarioEditor.Gizmos.EntityPlacementGizmo.FacingNorth, cmd.InitialComponents);   // ⭐ CE-6623 — a train car is born with its route
                    if (terrainPlacement is not null)                                                              // ⭐ Terrain authoring U-2 — a block / house is born with its TerrainBlock / TerrainFeature: the seed its ghost showed, the heading the drag and R gave
                        Hrot.UI.Common.AddEntity.TerrainBirth.BornWith(cmd.TkbType, terrainSpec, cmd.InitialTransform?.Rotation ?? Hrot.ScenarioEditor.Gizmos.EntityPlacementGizmo.FacingNorth, cmd.InitialComponents, terrainPlacement.Seed, terrainPlacement.RotationDeg);
                    // ⭐ CE-5030 (BE-4, Base Edits D-5) — a building edit names the BAKED building under the click; a click on no building places nothing
                    var clickAt = cmd.InitialTransform?.Position ?? default;
                    if (!Hrot.UI.Common.AddEntity.TerrainBirth.ResolveEdit(TerrainContext?.Invoke()?.Base, new System.Numerics.Vector2(clickAt.X, clickAt.Y), cmd.InitialComponents)) return;

                    if (station is not null) { PlaceStation(station, cmd, terrainPlacement!, stationKeys!); return; }   // ⭐ CE-13305 — the building and its post, one undo step

                    if (!gizmo!.ClickedFree) Hrot.UI.Common.AddEntity.LadderBirth.BornAt(_ladderSnap, Hrot.UI.Common.AddEntity.LadderBirth.WallsOf(gizmo.Repo, TerrainContext?.Invoke()?.Base), ref cmd);   // ⭐ CE-3723 — a placed ladder lands on the wall line, facing the wall
                    NameNew(ref cmd);
                    Hrot.UI.Common.AddEntity.PlayableBirth.BornWith(_tkbDb, cmd.TkbType, cmd.InitialComponents!);   // ⭐ CE-11098 (Player Join D-9) — a person, ground vehicle or aircraft is born Playable (its side, its name as the slot); the author may untick it

                    Request(cmd);
                },
                tkbType:               tkbType,
                initialPropertiesJson: initialPropertiesJson,
                // ⭐ CE-1017 S2 (D5 rev 3, approved): ALWAYS MULTI for physical entities — each click places,
                //   right-click / Esc ends. (Areas, routes and zones keep their own single-shot tools.)
                autoPopOnPlace:        false,
                nameResolver:          _nameResolver,
                // ⭐ CE-4971 (LC-45, §4.7h) — right-click / Esc END the tool, not only the gizmo: unregistering alone left Spawn armed in the controller
                //   (the toolbar and the status bar's "right-click or Esc: done" stayed, and the next right-click reached the ground menu — only Select ended it)
                onRemove:              () => { _globalGizmoManager!.Unregister(id); _tools?.NotifyToolEnded(Hrot.ScenarioEditor.Tools.ScenarioToolIds.Spawn); },
                displayName:           _tkbDb != null && _tkbDb.TryGetByType(tkbType, out var shown)
                                            && !string.IsNullOrWhiteSpace(shown.Name) ? shown.Name : null,
                // ⭐ CE-4244 (MA-10 MP-2 a) — a macro placement shows its ghosts at the cursor: expanded ONCE (at the origin), moved with the cursor
                macroPreview:          macroPath is null ? null : (() => previewCache ??= PreviewOf(macroPath, "{}")),
                terrain:               terrainPlacement,
                // ⭐ CE-6565 — a ladder's ghost snaps live, by the click's own rule
                wallSnap:              tkbType != TkbEntityTypes.Obstacle_Ladder ? null : cursor => Hrot.UI.Common.AddEntity.LadderBirth.Ghost(_ladderSnap, Hrot.UI.Common.AddEntity.LadderBirth.WallsOf(gizmo?.Repo, TerrainContext?.Invoke()?.Base), cursor),
                // ⭐ CE-13144 — a plane that uses a runway parks on a free spot near a pad
                parkSnap:              ParkSnapOf(tkbType));
            _globalGizmoManager!.Register(id, gizmo);
            LastPlacementGizmo = gizmo;
            return Hrot.ScenarioEditor.Tools.ToolActivationOutcome.Armed;
        }

        private Func<Fdp.Core.EntityRepository?, System.Numerics.Vector2, Hrot.UI.Common.AddEntity.RunwayParking.ParkSpot?>? ParkSnapOf(long tkbType)
        {
            if (_tkbDb == null || !_tkbDb.TryGetByType(tkbType, out var t) || !Fdp.Toolkit.Motion.RunwayChecks.UsesRunway(t, out _)) return null;
            var parking = new Hrot.UI.Common.AddEntity.RunwayParking();
            return parking.Find;
        }

        /// <summary>
        /// ⭐ <c>CE-13305</c> (docs/DESIGN_Add_Entity_Picker.md §2l) — one click places the station's BUILDING (the house the click made, its label = a fresh key) and its station POST at the
        /// building's bay door (<c>@Key</c> = the same key), inside ONE edit step. A template without a bay, or no terrain, places nothing.
        /// </summary>
        private void PlaceStation(Hrot.UI.Common.AddEntity.StationBirth.Station station, SpawnEntityCommand building, Hrot.UI.Common.AddEntity.TerrainPlacement placement,
                                  System.Collections.Generic.HashSet<string> handedOut)
        {
            var context = TerrainContext?.Invoke();
            var clicked = building.InitialTransform;
            if (context is null || clicked is not { } at) return;
            int index = building.InitialComponents!.FindIndex(c => c is Fdp.Toolkit.Terrain.TerrainFeature);
            if (index < 0) return;
            var feature = (Fdp.Toolkit.Terrain.TerrainFeature)building.InitialComponents[index];
            if (!Hrot.UI.Common.AddEntity.StationBirth.TryBay(context.Assets, station.Template, new System.Numerics.Vector2(at.Position.X, at.Position.Y), feature.HeadingDeg, out var spot, out var outward)) return;

            var world = _creation.World;
            var submitOn = Hrot.Common.Infrastructure.StagedPresentation.PresentationOf(world) ?? world;
            string key = Hrot.UI.Common.AddEntity.StationBirth.NewKey(submitOn, context.Base, station.Template, handedOut);
            handedOut.Add(key);
            building.InitialComponents[index] = feature with { Target = new Fdp.Core.FixedString64(key) };   // the building's LABEL (FeatureExpander.House)

            var post = building;
            post.TkbType = (Fdp.Core.TkbTypeId)station.TkbType;
            post.DisType = default;
            post.RequestId = Guid.NewGuid();
            post.InitialTransform = new SimTransform
            {
                Position = new System.Numerics.Vector3(spot.X, spot.Y, context.Base.GroundHeightAt(spot.X, spot.Y)),
                Rotation = System.Numerics.Quaternion.CreateFromAxisAngle(System.Numerics.Vector3.UnitZ, MathF.Atan2(outward.Y, outward.X)),
            };
            post.InitialComponents = new System.Collections.Generic.List<object> { new Fdp.Toolkit.Scenario.RefKey(key) };
            NameNew(ref post);                       // its side comes from the placement's Affiliation
            building.InitialAttributesJson = null;   // a house has no side
            NameNew(ref building);

            Fdp.Toolkit.Replication.Edits.EditSteps.Begin(submitOn, "Place " + station.Name.ToLowerInvariant());
            try
            {
                Request(building);
                Request(post);
            }
            finally { Fdp.Toolkit.Replication.Edits.EditSteps.End(submitOn); }
        }

        /// <summary>⭐ CE-6565 — the point gizmo the last <see cref="ArmPlacement"/> armed (a forwarding rail reads what it was given).</summary>
        internal EntityPlacementGizmo? LastPlacementGizmo { get; private set; }

        /// <summary>The name a placed unit is born with: its TKB type's name, numbered unique in the scenario (a resolver's or the JSON's own name is kept), and the JSON overrides applied — shared by a click and by an obstacle row.</summary>
        private void NameNew(ref SpawnEntityCommand cmd)
        {
            cmd.InitialComponents ??= new System.Collections.Generic.List<object>();
            // Seed a baseline EntityInfo so the entity is guaranteed to appear
            // in the ORBAT tree even when no Name property is supplied in JSON.
            string defaultName = "New Unit";
            if (_tkbDb != null
             && _tkbDb.TryGetByType(cmd.TkbType, out var template)
             && !string.IsNullOrWhiteSpace(template.Name))
            {
                // ⭐ CE-6592 — a tactical graphic's template name is an internal one: a drawn route was "TacGraphic_Route 1", it is "Route 1"
                defaultName = template.Name switch { "TacGraphic_Route" => "Route", "TacGraphic_Area" => "Area", "TacGraphic_FireLine" => "Fire line", "AnimalArea" => "Population area", var n => n };
            }

            // ⭐ G2 — a resolver-supplied name (the gizmo put an EntityInfo on the command) replaces the TKB default.
            if (!cmd.InitialComponents.Exists(c => c is EntityInfo))
                cmd.InitialComponents.Add(new EntityInfo
                {
                    Name    = new Fdp.Core.FixedString64(defaultName),
                    ForceId = ForceId.Neutral,
                });

            // Apply JSON overrides (e.g. Affiliation) on top of the baseline.
            if (!string.IsNullOrEmpty(cmd.InitialAttributesJson) && _jsonCompiler != null)
            {
                var ctx = new ListPatchContext(cmd.InitialComponents);
                _jsonCompiler.Compile(cmd.InitialAttributesJson, ctx);
                cmd.InitialComponents = ctx.FlushComponents();
            }

            // ⭐⭐ CE-4312 (lifecycle LC-2) — a unit still carrying its TYPE's bare name is NUMBERED, unique in the scenario ("Rifleman 3");
            //   a resolver's or the JSON's own name is kept. The names handed out this placement count until they are in the world.
            int infoAt = cmd.InitialComponents.FindIndex(c => c is EntityInfo);
            if (infoAt >= 0 && cmd.InitialComponents[infoAt] is EntityInfo info && info.Name.ToString() == defaultName)
            {
                long now = NowMs();
                while (_handedAt.Count > 0 && now - _handedAt[0] > HandedOutMs) { _handedAt.RemoveAt(0); _handedOut.RemoveAt(0); }
                string numbered = Hrot.Common.EntityCreation.EntityNames.Next(_creation.World, defaultName, _handedOut);
                _handedOut.Add(numbered); _handedAt.Add(now);
                if (_handedOut.Count > 256) { _handedOut.RemoveAt(0); _handedAt.RemoveAt(0); }
                info.Name = new Fdp.Core.FixedString64(numbered);
                cmd.InitialComponents[infoAt] = info;
            }
        }

        /// <summary>⭐ CE-4244 — the preview of <paramref name="macroPath"/> (anchored at <paramref name="anchor"/>, default the origin), from THIS node's one expander (<c>EntityCreation.MacroExpansionSystem.Expander</c>). Pure: nothing is created.</summary>
        public Hrot.Common.Macros.MacroPreviewResult PreviewOf(string macroPath, string? argsJson, Fdp.Core.SimTransform? anchor = null)
            => Hrot.Common.Macros.MacroPreview.Of(_creation.MacroExpansionSystem.Expander, macroPath, argsJson, anchor ?? new Fdp.Core.SimTransform { Rotation = System.Numerics.Quaternion.Identity },
                                                         Fdp.Toolkit.Scenario.LiveRefScope.Of(_creation.World));

        private long _previewGizmo;

        /// <summary>⭐ CE-4244 — this node's one macro expander (null on a host that cannot expand).</summary>
        public Hrot.Common.Macros.MacroExpander? ExpanderOrNull => _creation.MacroExpansionSystem.Expander;

        /// <summary>⭐ A5 — the ids this node's expansions take (a paste expands through the same expander with them).</summary>
        public Fdp.Toolkit.NetworkSpawning.INetworkIdAllocator IdAllocator => _creation.MacroExpansionSystem.IdAllocator;

        /// <summary>⭐ A5 (📄 docs/UX/DESIGN_Entity_Copy_Paste.md §3) — arms the paste tool over <paramref name="clipboard"/> (the placement gesture, the copy's
        /// ghosts); false with no gizmo manager or nothing copied.</summary>
        public bool ArmPaste(Hrot.Common.Macros.EntityClipboard clipboard)
        {
            if (_globalGizmoManager == null || !clipboard.HasCopy) return false;
            var id = GlobalGizmoManager.NewId();
            _globalGizmoManager.Register(id, new Hrot.ScenarioEditor.Gizmos.PasteGizmo(clipboard, _creation.World, () => _globalGizmoManager!.Unregister(id)));
            return true;
        }

        /// <summary>⭐ CE-4244 (MP-2 b) — shows <paramref name="preview"/> at <paramref name="anchor"/> as a gizmo (replacing one already shown); false when this host has no gizmo manager.</summary>
        public bool ShowPreview(Hrot.Common.Macros.MacroPreviewResult preview, System.Numerics.Vector3 anchor)
        {
            if (_globalGizmoManager == null) return false;
            ClosePreview();
            _previewGizmo = GlobalGizmoManager.NewId();
            _globalGizmoManager.Register(_previewGizmo, new Hrot.ScenarioEditor.Gizmos.MacroPreviewGizmo(preview, anchor));
            return true;
        }

        /// <summary>⭐ CE-4244 — removes the preview gizmo; nothing else exists to clean up.</summary>
        public void ClosePreview()
        {
            if (_previewGizmo != 0) _globalGizmoManager?.Unregister(_previewGizmo);
            _previewGizmo = 0;
        }

        /// <summary>
        /// Activates entity placement using the last entity type that was passed to
        /// <see cref="StartPlacementMode"/>.  Useful when the toolbar's "Place Entity"
        /// button fires without an explicit type selection.
        /// </summary>
        /// <remarks>
        /// ⚠⚠ <b>Hosts must NOT pass this as the pack's <c>StartPlacementMode</c> delegate</b> — pass
        /// <see cref="ArmPlacement"/> instead, or the cycle described there re-forms.
        /// </remarks>
        public void StartPlacementModeWithLastType()
            => StartPlacementMode(LastSelectedTkbType);

        /// <inheritdoc/>
        /// <remarks>
        /// Registers a <see cref="PointSequenceGizmo"/> requiring >= 3 points with
        /// <see cref="GlobalGizmoManager"/>. On completion, emits a
        /// <see cref="SpawnEntityCommand"/> carrying an <see cref="EditablePolyline"/>
        /// and optional <see cref="MapOverlayStyle"/>.
        /// </remarks>
        public void StartAreaAuthoringMode(string styleOverrideJson = "")
            => StartAreaAuthoringMode(TkbEntityTypes.TacGraphic_Area, styleOverrideJson);

        /// <inheritdoc/>
        /// <inheritdoc/>
        public void NameArmedTool(string? title) => _tools?.SetTitle(title);   // ⭐ CE-1977

        public void StartAreaAuthoringMode(long tkbType, string styleOverrideJson = "")
        {
            _pendingStyleJson = styleOverrideJson;
            _pendingAreaTkbType = (Fdp.Core.TkbTypeId)(tkbType == 0 ? TkbEntityTypes.TacGraphic_Area : tkbType);

            // ⭐⭐⭐ UXI-07 step 4a — see StartPlacementMode. ⭐ Area/route bring their OWN tool ids
            //   (PlaceArea/PlaceRoute) because nothing else registers them, and §4.9 ④ measured that
            //   neither has the recursion Spawn has: no host wires them into the pack.
            if (_tools != null)
            {
                _tools.Activate(Hrot.ScenarioEditor.Tools.ScenarioToolIds.PlaceArea);
                return;
            }

            ArmAreaAuthoring(_pendingAreaTkbType);
        }

        // ⭐ CE-4624 MS-U3 (MR-18) — "Add lane": the area tool in LINE mode whose finish adds a LANE to the selected minefield instead of creating an entity
        private (Fdp.Core.EntityRepository World, Fdp.Core.Entity Field)? _pendingLane;

        /// <summary>
        /// ⭐ CE-4624 MS-U3 (MR-18) — arms the ONE area tool as an open LINE (two points least) for a LANE of <paramref name="field"/>: its finish calls <see cref="Hrot.UI.Common.AddEntity.MinefieldOps.AddLane"/> with the line's first and
        /// last points (click A, click B, then Enter or the on-map ✓) — one undo step — instead of spawning an entity. The tool ends after the lane.
        /// </summary>
        public void StartLaneAuthoringMode(Fdp.Core.EntityRepository world, Fdp.Core.Entity field)
        {
            _pendingLane = (world, field);
            if (_tools != null) { _tools.Activate(Hrot.ScenarioEditor.Tools.ScenarioToolIds.PlaceArea); return; }
            ArmAreaAuthoring(_pendingAreaTkbType);
        }

        private Hrot.ScenarioEditor.Tools.ToolActivationOutcome ArmLaneAuthoring((Fdp.Core.EntityRepository World, Fdp.Core.Entity Field) lane)
        {
            if (_globalGizmoManager == null) return Hrot.ScenarioEditor.Tools.ToolActivationOutcome.Unserviceable;
            var arm = _areaArm ??= new Hrot.ScenarioEditor.Tools.AreaAuthoringArm(_globalGizmoManager, tools: _tools);
            if (_activeSequenceId.HasValue) { _globalGizmoManager.Unregister(_activeSequenceId.Value); _activeSequenceId = null; }
            var outcome = arm.Arm(new Hrot.ScenarioEditor.Tools.AreaAuthoringRequest(
                TkbType:    (Fdp.Core.TkbTypeId)(TkbEntityTypes.TacGraphic_Area),   // never spawned: the sink below takes the line
                StyleJson:  "",
                OnCommit:   cmd =>
                {
                    // the line's points are relative to its anchor (the centroid): the lane runs from the first to the last
                    var pts = cmd.InitialComponents?.OfType<Hrot.Map.Common.Components.EditablePolyline>().FirstOrDefault()?.Points;
                    if (pts is not { Count: >= 2 }) return;
                    var at = new System.Numerics.Vector2(cmd.InitialTransform?.Position.X ?? 0f, cmd.InitialTransform?.Position.Y ?? 0f);
                    Hrot.UI.Common.AddEntity.MinefieldOps.AddLane(lane.World, lane.Field, at + pts[0], at + pts[^1]);
                },
                MinPoints:  2,
                Closed:     false,
                OnDisarmed: () => { _activeSequenceId = null; }));
            _activeSequenceId = arm.ActiveGizmoId;
            return outcome;
        }

        /// <summary>
        /// The area arm body — reached through <c>Activate</c>, or directly with no arbiter.
        ///
        /// <para>⭐⭐⭐ <c>E5</c> — 🔴 this method used to carry the gizmo lifecycle, the centroid
        /// arithmetic, the relative-point loop and the <c>SpawnEntityCommand</c> shape VERBATIM, and
        /// <c>IgApplication.ActivateAreaAuthoringTool</c> carried the same mechanism again with a
        /// geodetic centroid. ⇒ moved into <see cref="Hrot.ScenarioEditor.Tools.AreaAuthoringArm"/>
        /// (ruling 9, and the <c>U6</c> ruling *"nothing of it should be IG host only"*). ⭐ The only
        /// thing left here is this host's DIFFERENCE: the commit goes on the local bus.</para>
        ///
        /// <para>⚠ The <c>null</c>-manager pre-check stays: the arm itself tolerates a null manager
        /// (IG's rails need that), so returning <c>Unserviceable</c> is a CALLER rule this host keeps.
        /// </para>
        /// </summary>
        private static readonly System.Numerics.Quaternion FacingNorth = Hrot.ScenarioEditor.Gizmos.EntityPlacementGizmo.FacingNorth;

        public Hrot.ScenarioEditor.Tools.ToolActivationOutcome ArmAreaAuthoring()
            => ArmAreaAuthoring(TkbEntityTypes.TacGraphic_Area);

        /// <summary>
        /// ⭐ The arm, parameterised by the TKB type the shape is born as — <c>TacGraphic_Area</c> for a
        /// tactical area, <c>TerrainZone</c> for a zone (<c>B1</c>). 📄 design §2.1: <c>TkbType</c> is
        /// THE discriminator, so one authoring mechanism serves every drawn kind.
        /// </summary>
        public Hrot.ScenarioEditor.Tools.ToolActivationOutcome ArmAreaAuthoring(long tkbType)
        {
            if (_pendingLane is { } lane) { _pendingLane = null; return ArmLaneAuthoring(lane); }   // ⭐ CE-4624 — "Add lane": the same tool, a line, its own sink
            if (_globalGizmoManager == null)
                return Hrot.ScenarioEditor.Tools.ToolActivationOutcome.Unserviceable;

            var arm = _areaArm ??= new Hrot.ScenarioEditor.Tools.AreaAuthoringArm(_globalGizmoManager, tools: _tools);

            if (_activeSequenceId.HasValue)
            {
                _globalGizmoManager!.Unregister(_activeSequenceId.Value);
                _activeSequenceId = null;
            }

            // ⭐ Terrain authoring U-7 — a LINE / AREA terrain feature rides its spec in the style JSON: a line needs 2 points and is open, an area 3 and closed; the entity is born a TerrainFeature (and loses the area fill style)
            var (styleJson, terrainSpec) = Hrot.UI.Common.AddEntity.TerrainBirth.Split(_pendingStyleJson);
            // ⭐ CE-5008 (TE-5, R-4264) — the OBSTACLE ROW: a line whose commit makes N obstacle ENTITIES in one undo step, not a polyline entity
            if (tkbType == TkbEntityTypes.TerrainFeature && Hrot.UI.Common.AddEntity.ObstacleRowOptions.From(terrainSpec) is { } rowOptions)
            {
                var rowOutcome = arm.Arm(new Hrot.ScenarioEditor.Tools.AreaAuthoringRequest(
                    TkbType:    (Fdp.Core.TkbTypeId)(tkbType),
                    StyleJson:  "",
                    OnCommit:   cmd => CommitObstacleRow(cmd, rowOptions),
                    MinPoints:  2,
                    Closed:     false,
                    OnDisarmed: () => { _activeSequenceId = null; if (ReferenceEquals(_obstacleRow, rowOptions)) _obstacleRow = null; },
                    Repeat:     true));   // ⭐ TE-2 — the tool stays armed for the next row
                _activeSequenceId = arm.ActiveGizmoId;
                _terrainDraw = null; _obstacleRow = rowOptions;
                return rowOutcome;
            }
            _obstacleRow = null;
            var feature = tkbType == TkbEntityTypes.TerrainFeature ? Hrot.UI.Common.AddEntity.TerrainBirth.FeatureOf(terrainSpec) : null;
            var drawOptions = feature is null ? null : Hrot.UI.Common.AddEntity.TerrainDrawOptions.From(terrainSpec);
            if (drawOptions is not null)
            {
                drawOptions.ScatterRecipes = ScatterRecipes;
                // a scatter with no recipe chosen takes the first one the host offers
                if (drawOptions.IsScatter && drawOptions.Template.Length == 0 && ScatterRecipes.Count > 0) drawOptions.SetTemplate(ScatterRecipes[0].Id);
            }
            var outcome = arm.Arm(new Hrot.ScenarioEditor.Tools.AreaAuthoringRequest(
                TkbType:    (Fdp.Core.TkbTypeId)(tkbType),
                StyleJson:  feature is null ? _pendingStyleJson : styleJson ?? "",
                // ⭐ CE-6600 (found walking tutorial T12) — a drawn map graphic (an area, a minefield, a spawn area, a weather region) is NAMED at birth like a placed entity
                //   (NameNew: the TKB name, numbered downstream — "Minefield 1"). 📐 Born nameless, a minefield was in no list: Clear lane's Field offered only the trucks, the ORBAT
                //   did not show it, and no picker could find it. A terrain feature keeps its own name (TerrainBirth).
                OnCommit:   drawOptions is null ? cmd => { if (feature is null) NameNew(ref cmd); Request(cmd); } : cmd => { Request(cmd); if (Hrot.UI.Common.AddEntity.TerrainDrawGhost.Applies(drawOptions)) Ghost.Committed(drawOptions, cmd); },   // ⭐ CE-5011 B — the shape stays drawn until the bake takes it
                MinPoints:  feature is { Shape: Hrot.UI.Common.AddEntity.TerrainShape.Line } ? 2 : 3,
                Closed:     feature is not { Shape: Hrot.UI.Common.AddEntity.TerrainShape.Line },
                // ⭐ the commit reads what the drawing panel holds (kind, height / width, recipe, density, seed): ONE object, so the panel and the entity cannot disagree
                Born:       drawOptions is null ? null : drawOptions.Born,
                // ⭐ CE-4592 (P-5 2b, mockup B) — a ground area / ditch tints the height CHANGE it makes under the shape while it is drawn (the ONE effect the panel's hint reads)
                Underlay:   drawOptions is { IsGround: true } or { IsDitch: true } ? WithSnapHint((draw, pts) => Hrot.ScenarioEditor.Gizmos.GroundTintDraw.Draw(draw, drawOptions.EffectOf(pts, TerrainContext?.Invoke())), feature is { Shape: Hrot.UI.Common.AddEntity.TerrainShape.Line } ? drawOptions : null)   // ⭐ CE-5009 — a ditch / berm line's snap says so on the hint line too
                          : drawOptions is not null && Hrot.UI.Common.AddEntity.TerrainDrawGhost.Applies(drawOptions)
                              ? WithSnapHint(Ghost.UnderlayOf(drawOptions), feature is { Shape: Hrot.UI.Common.AddEntity.TerrainShape.Line } ? drawOptions : null) : null,   // ⭐ CE-5011 B (TE-10) — the drawing ghost: a thick line · a dot per tree · the area tinted
                // ⭐ Clears this adapter's mirror when the tool tears itself down — exactly what the
                //   prior inline `onRemove` did. ⛔ Dropping it would leave `_activeSequenceId` stale and
                //   make the next arm unregister a gizmo that is already gone.
                OnDisarmed: () => { _activeSequenceId = null; _snapHint.Reset(); if (ReferenceEquals(_terrainDraw, drawOptions)) _terrainDraw = null; },
                // ⭐ CE-5006 TE-2 (docs/DESIGN_Terrain_Editor_UX.md §5) — a terrain line / area stays armed after a finish, with what the panel holds and a NEW seed each time
                Repeat:     drawOptions is not null,
                OnRepeated: drawOptions is null ? null : drawOptions.Reroll,
                // ⭐ CE-5009 TE-6 (R-5033) — a terrain LINE snaps by default: road edges (+ an offset), house walls, the ends of placed lines; areas do not
                Snap:       feature is { Shape: Hrot.UI.Common.AddEntity.TerrainShape.Line } ? (p, reach) => SnapTerrain(drawOptions, p, reach) : null));

            _activeSequenceId = arm.ActiveGizmoId;
            _terrainDraw = drawOptions;   // ⭐ after the arm: arming first disarms the previous tool, whose OnDisarmed clears the field
            return outcome;
        }

        /// <summary>
        /// ⭐ CE-5008 (TE-5, R-4264, R-5041) — the obstacle row's commit: the drawn line (the anchor + its relative polyline) becomes N obstacle entities of the panel's type at the shared line places, every one in the same
        /// <see cref="Fdp.Toolkit.Terrain.PlacementGroup"/>, all sent inside ONE edit step (one undo). Each is named like any placed unit ("Concrete block 3").
        /// </summary>
        private void CommitObstacleRow(SpawnEntityCommand drawn, Hrot.UI.Common.AddEntity.ObstacleRowOptions row)
        {
            var polyline = drawn.InitialComponents?.OfType<EditablePolyline>().FirstOrDefault();
            if (polyline?.Points is not { Count: >= 2 } rel) return;
            var anchor = drawn.InitialTransform?.Position ?? System.Numerics.Vector3.Zero;
            var world = new System.Collections.Generic.List<System.Numerics.Vector2>(rel.Count);
            foreach (var p in rel) world.Add(new System.Numerics.Vector2(anchor.X + p.X, anchor.Y + p.Y));
            var commands = row.Commands(world, anchor.Z, Fdp.Toolkit.Terrain.PlacementGroup.NewId());
            for (int i = 0; i < commands.Count; i++) { var c = commands[i]; NameNew(ref c); commands[i] = c; }
            Hrot.UI.Common.AddEntity.ObstacleRowOptions.Place(_creation.World, commands, Request);
        }

        // ⭐ CE-5009 — ONE snap index per adapter, re-prepared cheaply on each query (a reference / version check; cold rebuild only when the terrain or the features moved)
        private readonly Hrot.UI.Common.AddEntity.TerrainSnap _terrainSnap = new();
        /// <summary>⭐ CE-5009 — the snap index (the draw panel's offset field writes <see cref="Hrot.UI.Common.AddEntity.TerrainSnap.RoadOffset"/>).</summary>
        public Hrot.UI.Common.AddEntity.TerrainSnap TerrainSnap => _terrainSnap;
        // ⭐ CE-5009 — the panel's options decide: Snap off ⇒ the click lands raw; the road offset re-indexes the road-edge lines (TerrainSnap.SnapWith)
        private Fdp.Toolkit.Vis2D.Gizmos.SnapHit SnapTerrain(Hrot.UI.Common.AddEntity.TerrainDrawOptions? options, System.Numerics.Vector2 p, float reach)
            => _terrainSnap.SnapWith(options, TerrainContext?.Invoke(), _creation.World, p, reach);

        private Action<Fdp.Toolkit.Diagnostics.Gizmos.IDebugDrawBuilder, IReadOnlyList<System.Numerics.Vector2>> WithSnapHint(Action<Fdp.Toolkit.Diagnostics.Gizmos.IDebugDrawBuilder, IReadOnlyList<System.Numerics.Vector2>> inner, Hrot.UI.Common.AddEntity.TerrainDrawOptions? lineOptions)
            => lineOptions is null ? inner : (draw, pts) => { inner(draw, pts); UpdateSnapHint(lineOptions); };

        // ⭐ CE-5009 — the snap kind on the tool's hint line, only when it changes (the tool's own hint comes back with no snap)
        private readonly Hrot.UI.Common.AddEntity.TerrainSnap.HintTracker _snapHint = new();
        private void UpdateSnapHint(Hrot.UI.Common.AddEntity.TerrainDrawOptions options)
        {
            var kind = _areaArm?.ActiveGizmo?.LastSnap.Kind ?? Fdp.Toolkit.Vis2D.Gizmos.SnapKind.None;
            if (_snapHint.Update(kind, options.RoadOffset, out var text)) _tools?.SetHint(text);
        }

        /// <inheritdoc/>
        public void StartZoneAuthoringMode(string styleOverrideJson = "")
        {
            _pendingStyleJson = styleOverrideJson;

            if (_tools != null)
            {
                _tools.Activate(Hrot.ScenarioEditor.Tools.ScenarioToolIds.PlaceZone);
                return;
            }

            ArmZoneAuthoring();
        }

        /// <summary>
        /// ⭐ <c>E5</c> — the zone arm. ⛔ Not a second mechanism: it is
        /// <see cref="ArmAreaAuthoring(long)"/> with <c>TkbEntityTypes.TerrainZone</c> (<c>B1</c>), which
        /// is what makes <c>E1</c>'s zone gizmo, <c>E2</c>'s "Load zone" menu item and <c>E3</c>'s zones
        /// view reachable from something an operator can actually create.
        /// </summary>
        public Hrot.ScenarioEditor.Tools.ToolActivationOutcome ArmZoneAuthoring()
            => ArmAreaAuthoring(TkbEntityTypes.TerrainZone);

        /// <remarks>
        /// Registers a <see cref="PointSequenceGizmo"/> requiring >= 2 points with
        /// <see cref="GlobalGizmoManager"/>. On completion, emits a
        /// <see cref="SpawnEntityCommand"/> carrying a <see cref="RoutePlan"/>.
        /// </remarks>
        public void StartRouteAuthoringMode()
        {
            // ⭐⭐⭐ UXI-07 step 4a — see StartPlacementMode.
            if (_tools != null)
            {
                _tools.Activate(Hrot.ScenarioEditor.Tools.ScenarioToolIds.PlaceRoute);
                return;
            }

            ArmRouteAuthoring();
        }

        /// <summary>The route arm body — reached through <c>Activate</c>, or directly with no arbiter.</summary>
        public Hrot.ScenarioEditor.Tools.ToolActivationOutcome ArmRouteAuthoring()
        {
            if (_globalGizmoManager == null)
                return Hrot.ScenarioEditor.Tools.ToolActivationOutcome.Unserviceable;

            if (_activeSequenceId.HasValue)
            {
                _globalGizmoManager!.Unregister(_activeSequenceId.Value);
                _activeSequenceId = null;
            }

            var routeId = GlobalGizmoManager.NewId();
            var gizmo = new PointSequenceGizmo(
                onFinish: points =>
                {
                    // ⭐ B-17 P2 — the gizmo's session refuses a finish under 2 points (reason shown, tool stays armed); it never gets here short.
                    var routePlan = new RoutePlan { IsLoop = false }.WithWaypoints(wps =>
                    {
                        for (int i = 0; i < points.Length; i++)
                        {
                            wps.Add(new RouteWaypoint
                            {
                                Position    = new System.Numerics.Vector3(points[i].X, points[i].Y, 0f),
                                TargetSpeed = 0f,
                            });
                        }
                    });

                    var anchor = routePlan.Waypoints.Count > 0
                        ? routePlan.Waypoints[0].Position
                        : default;

                    var cmd = new SpawnEntityCommand
                    {
                        NetworkId         = 0,
                        TkbType           = (Fdp.Core.TkbTypeId)(TkbEntityTypes.TacGraphic_Route),
                        OwnerNodeId       = (Fdp.Core.NodeId)(0),
                        InitType          = ReliableInitType.AllPeers,
                        RequestId         = System.Guid.NewGuid(),
                        InitialTransform  = new SimTransform { Position = anchor },
                        InitialComponents = new System.Collections.Generic.List<object> { routePlan },
                    };

                    // ⭐ CE-6632 (found walking tutorial T20) — a drawn ROUTE is named at birth like every other drawn graphic (CE-6600: "Route 1").
                    //   📐 Born nameless it read "#1003" in every list — the Checkpoint's Approach, a vehicle's Follow route, the ORBAT tree.
                    NameNew(ref cmd);
                    Request(cmd);
                },
                onRemove: () => { _globalGizmoManager!.Unregister(routeId); _activeSequenceId = null; _tools?.NotifyToolEnded(Hrot.ScenarioEditor.Tools.ScenarioToolIds.PlaceRoute); },   // ⭐ CE-6592 — the tool ends with its gizmo
                minPoints: 2, closed: false, noun: "a route");

            Hrot.ScenarioEditor.Tools.DrawingMenu.Attach(gizmo.Session, _tools);   // ⭐ B-17 P2 — right-click = the drawing menu
            _activeSequenceId = routeId;
            _globalGizmoManager!.Register(routeId, gizmo);
            return Hrot.ScenarioEditor.Tools.ToolActivationOutcome.Armed;
        }

        /// <summary>
        /// ⭐⭐⭐ <c>CE-259ax</c> — THE one tail, for every affordance (placement, area, zone, route): an AUTHOR calls
        /// <see cref="EntityCreation.RequestEntityCreation"/> (R-145). ⛔ No <c>SpawnEntityCommand</c> is published and no request is built here:
        /// the command is only the SHAPE the tools hand over. Owner 0 ⇒ the system picks (the default processor). The velocity rides in the
        /// component list; the transform is the affordance's own parameter.
        /// 📄 docs/DESIGN_Entity_Authoring_Surface.md §4, §9.
        /// </summary>
        public void Request(SpawnEntityCommand cmd)
        {
            var components = cmd.InitialComponents;
            if (cmd.InitialVelocity.HasValue)
                (components ??= new System.Collections.Generic.List<object>()).Add(cmd.InitialVelocity.Value);

            // ⭐ Edit framework F2 (CE-4278) — the creation is a journalled edit: Submit mints the id, the affordance sends the request under it, and the
            //   processing node's answer (Pending → Applied with the new id, or Refused with why) lands in the journal. A caller's own id (cmd.RequestId)
            //   is kept when it names one.
            void Send(System.Guid id) => _creation.RequestEntityCreation(
                tkbType:               cmd.TkbType,
                transform:             cmd.InitialTransform,
                initialComponents:     components,
                owner:                 cmd.OwnerNodeId,
                initType:              cmd.InitType,
                initialAttributesJson: cmd.InitialAttributesJson,
                isTransient:           cmd.IsTransient,
                disType:               cmd.DisType,
                requestId:             id,
                reliableInitTimeout:   cmd.ReliableInitTimeout,
                spawnHeight:           cmd.SpawnHeight,
                withMembers:           cmd.WithMembers);   // ⭐ CE-4953
            // ⭐⭐ CE-6556 — a caller's own id (every map tool mints one) goes THROUGH Submit: the gate, the journal and the undo bracket. ⛔ Was
            //   `if (cmd.RequestId != Empty) { Send(id); return; }` — so no placement, area, zone or route recorded an undo step (measured live:
            //   "Undo (nothing to undo)" after placing a platoon). ⭐ A threaded node submits on its presentation world (A): A's bracket is posted to the
            //   simulation world's recorder in order with the sim jobs (EditSteps, CE-4342), as every other UI-thread edit does.
            var world = _creation.World;
            var submitOn = Hrot.Common.Infrastructure.StagedPresentation.PresentationOf(world) ?? world;
            Fdp.Toolkit.Replication.Edits.Edits.Submit(submitOn, Fdp.Toolkit.Replication.Edits.EditOp.Create(Send, "Place an entity"), cmd.RequestId);
        }
    }
}

