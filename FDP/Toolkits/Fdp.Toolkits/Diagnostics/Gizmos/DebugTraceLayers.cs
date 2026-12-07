namespace Fdp.Toolkit.Diagnostics.Gizmos
{
    /// <summary>
    /// ⭐ <c>CE-3117</c> — the map layer bits of the debug-trace gizmos, toggled by <c>LayerControlDto</c> (bits 0–3 are Entities,
    /// Perception, AiHelpers, FireTraces). 📄 docs/DESIGN_Terrain_Combat_Tuning.md §5a.
    /// </summary>
    public static class DebugTraceLayers
    {
        public const byte FireTraces = 3;
        public const byte Doors      = 4;
        public const byte Paths      = 5;
        public const byte Blast      = 6;
        public const byte Hearing    = 7;
        /// <summary>⭐ <c>CE-3124</c> — the loaded terrain's road network (<c>RoadNetworkGizmo</c>).</summary>
        public const byte Roads      = 8;
        /// <summary>⭐ Stage 7a (<c>CE-3134</c>) — the terrain's cover points and window firing positions (<c>CoverPointsGizmo</c>).</summary>
        public const byte Cover      = 9;
        /// <summary>⭐ <c>CE-3133</c> — the baked navmesh's polygons (<c>NavmeshGizmo</c>).</summary>
        public const byte Navmesh    = 10;
        /// <summary>⭐ CE-1033 S5b — the entity CARDS: frame in the side colour, name, health bar (docs/DESIGN_Map_3D_Mode.md §3.6).</summary>
        public const byte Labels     = EntityCards.LabelsLayer;   // ⭐ CE-4582 — defined once, in the card API (11)
        /// <summary>⭐ CE-1065 — per-unit annotations nobody needs on every unit all the time: the heading arrow and its degree label
        /// (<c>EntityRotationGizmo</c>) and the stance label (<c>StanceGizmo</c>). Off by default.</summary>
        public const byte UnitDetails = 12;
        /// <summary>⭐ CE-1065 — the spatial hash's tiles (<c>SpatialGridGizmo</c>): hundreds of long lines over the whole map. Off by
        /// default; before, only the Entities layer could hide it.</summary>
        public const byte SpatialGrid = 13;
        /// <summary>⭐ <c>CE-1225</c> (docs/DESIGN_Command_Display.md §8 S-1) — every SECTOR: the units' sector areas, the NoFire areas and
        /// the arcs (<c>SectorAreasGizmo</c>, <c>SectorArcGizmo</c>). Off by default; before, only the Entities layer could hide them.</summary>
        public const byte Sectors = 14;
        /// <summary>⭐ <c>CE-1227</c> (docs/DESIGN_Terrain_World.md §10; the "Terrain (2-D)" row of DESIGN_Terrain_Combat_Tuning.md §5e FL-1) —
        /// the 2-D map's terrain plan, drawn by <c>TerrainLayer2D</c>. On by default; before, it rode on the Entities layer (0), so
        /// unticking Entities hid the city.</summary>
        public const byte Terrain2D = 15;

        // ⭐⭐ CE-1203 (docs/DESIGN_Terrain_Combat_Tuning.md §5e FL-1, R-1011) — one checkbox per KIND of drawing; before, every one of these
        //   rode on the Entities layer (0) and only that one box could hide them. Contiguous after Terrain2D, below the always-on range.
        /// <summary>Rounds and grenades in flight or lying (<c>ProjectilePresentationGizmo</c>, <c>LightweightRoundGizmo</c>).</summary>
        public const byte Rounds = 16;
        /// <summary>Leader → member lines, <c>E#R#</c>, phase, shared contacts; the commander's reported picture (<c>SquadGizmo</c>,
        /// <c>CommandPictureGizmo</c>, <c>CommandPictureAbsentGizmo</c>, <c>HillAttackGizmo</c>).</summary>
        public const byte SquadCommand = 17;
        /// <summary>Busy channels and peek-and-fire slots (<c>ActionStatusGizmo</c>, <c>PeekAndFireGizmo</c>).</summary>
        public const byte Actions = 18;
        /// <summary>Each utility decision's winner and margin (<c>UtilityDecisionGizmo</c>).</summary>
        public const byte Utility = 19;
        /// <summary>EQS candidate points and verdicts (<c>EqsSensorGizmo</c>).</summary>
        public const byte Eqs = 20;
        /// <summary>Route entities: waypoints joined by lines (<c>RouteGizmo</c>).</summary>
        public const byte Routes = 21;
        /// <summary>Tactical-graphic areas and drawn overlays (<c>TacticalAreaGizmo</c>, <c>MapOverlayGizmo</c>); their pick segments stay on 0.</summary>
        public const byte TacticalGraphics = 22;
        /// <summary>Terrain zones and their load state (<c>TerrainZoneGizmo</c>); its pick segments stay on 0.</summary>
        public const byte TerrainZones = 23;
        /// <summary>SUMO lanes, lights, pedestrians and non-entity cars (<c>TrafficRoadGizmo</c>).</summary>
        public const byte Traffic = 24;
        /// <summary>Contact lines and heard rings (<c>LineOfSightGizmo</c>, family Contacts) — split from Perception (1), which keeps the
        /// vision cones.</summary>
        public const byte Contacts = 25;
        /// <summary>⭐ CE-1169 (People Display §5 U8) — the exercise-control layer "Concealed (ExCon)": items carried in a HIDDEN station,
        /// outlined for the instructor (<c>ConcealedItemGizmo</c>). Off by default — drawing them for everyone would defeat per-observer
        /// identification (Civilians AW-13 / AW-15).</summary>
        public const byte Concealed = 26;
        /// <summary>⭐ <c>CE-1288</c> (docs/DESIGN_Map_3D_Mode.md §6ac) — the 2-D map's helper grid, drawn by <c>GridMapLayer</c>.
        /// The last toggled bit (<c>LayerControlDto.FirstUntoggledLayer</c> moved from 27 to 28 for it). On by default.</summary>
        public const byte Grid = 27;
        /// <summary>⭐ <c>CE-1309</c> (docs/DESIGN_People_Display.md §7e U20) — the MIND-STATE bar on the card: a soldier's stress with his
        /// breaking point, a civilian's fear (<c>MindStateGizmo</c>). The last toggled bit (<c>LayerControlDto.FirstUntoggledLayer</c> 28 → 29).
        /// Off by default.</summary>
        public const byte MindState = 28;
        /// <summary>⭐ <c>CE-4582</c> (docs/DESIGN_Map_3D_Mode.md §6am D-5) — not a drawing layer but a SWITCH carried as one: Units ▸ <i>Hide
        /// labels behind terrain</i>. On (the default) ⇒ the 3-D map depth-tests the cards and place labels; off ⇒ on top (M13). The last toggled
        /// bit (<c>LayerControlDto.FirstUntoggledLayer</c> 29 → 30).</summary>
        public const byte HideLabelsBehindTerrain = 29;
        /// <summary>⭐ <c>CE-8605</c> (docs/UX/DESIGN_Unit_Symbols.md O-1, R-8602) — the UNITS' cards (squad, platoon, company), split from the men's
        /// (<see cref="Labels"/>, now "Men's cards"). Defined once, in the card API (<c>EntityCards.UnitCardsLayer</c>). On by default
        /// (<c>LayerControlDto.FirstUntoggledLayer</c> 30 → 31).</summary>
        public const byte UnitCards = EntityCards.UnitCardsLayer;

        /// <summary>⭐ <c>CE-8610</c> (docs/UX/DESIGN_Unit_Symbols.md P-2, R-8602) — the units' NATO symbols: with the unit cards on, each card's left cell;
        /// past the cards' zoom or with them off, the symbol alone at the unit's point, one echelon per zoom (P-3). On by default
        /// (<c>LayerControlDto.FirstUntoggledLayer</c> 31 → 32).</summary>
        public const byte UnitSymbols = EntityCards.UnitSymbolsLayer;

        /// <summary>⭐ <c>CE-8613</c> (docs/designs/aggregate-units/DESIGN_Stochastic_Unit_UI.md UI-8, mockup ④) — Tactical Map Layers ▸ AI ▸ Detection levels:
        /// a stochastic observer's line to each target it is detecting, with its level meter. OFF by default (<c>LayerControlDto.FirstUntoggledLayer</c> 32 → 33).</summary>
        public const byte DetectionLevels = EntityCards.DetectionLevelsLayer;
        /// <summary>⭐ <c>CE-6504</c> — Tactical Map Layers ▸ Map ▸ <i>Road nodes</i>: the road network's node spheres (<c>RoadNetworkGizmo</c>), split from
        /// <see cref="Roads"/> (the lane bands and centre lines). OFF by default — an imported road has a node every few metres of every bend, so in 3-D they
        /// read as blue beads along every road (user, 2026-11-26). Drawn only while Roads is on too. (<c>LayerControlDto.FirstUntoggledLayer</c> 33 → 34.)</summary>
        public const byte RoadNodes = 33;
        /// <summary>⭐ <c>U-3</c> (docs/designs/training/DESIGN_Marksmanship_Training.md §5d, U3-1) — Tactical Map Layers ▸ Fire ▸ <i>Training aim</i>: <c>AimedShotGizmo</c>'s trace, hole and bore line on a target's face. ON by default;
        /// hidden from a live trainee by <c>AimGate</c> over the user's toggle (T-38). (<c>LayerControlDto.FirstUntoggledLayer</c> 34 → 35.)</summary>
        public const byte TrainingAim = 34;
        /// <summary>⭐ <c>CE-6515</c> S-1 (docs/DESIGN_Map2D_Relief_Background.md RB-11) — Tactical Map Layers ▸ Map ▸ <i>Relief</i>: the 2-D map's ground tint and shading
        /// (<c>ReliefLayer2D</c>). On by default. (<c>LayerControlDto.FirstUntoggledLayer</c> 35 → 36.)</summary>
        public const byte Relief = 35;
        /// <summary>⭐ <c>CE-6515</c> S-1 (RB-11) — Tactical Map Layers ▸ Map ▸ <i>Contours</i>: the relief's contour lines (and, from S-3, their labels); off leaves the shading.
        /// On by default. (<c>LayerControlDto.FirstUntoggledLayer</c> 36 → 37.)</summary>
        public const byte Contours = 36;
        /// <summary>⭐ CE-1160 — the SELECTION ring (<c>SelectionHighlightGizmo</c>): above every bit a layer toggle owns
        /// (<c>LayerControlDto.FirstUntoggledLayer</c>), so it is always drawn. ⭐ <c>CE-1225</c> (§8 S-4): moved from 14 to the TOP bit, so the
        /// toggles stay one range from 0 and a new toggle never lands on it. 🔒 User, 2026-10-16: <i>"I need the entity selection and right
        /// click work always independently of what i pick in the debug layers menu."</i> It used to sit on layer 0 with the entity symbols,
        /// and turning <c>Entities</c> off hid it.</summary>
        public const byte Selection = 255;
        /// <summary>⭐ <c>CE-1382</c> (docs/DESIGN_Director_Timeline_Editor.md §11t "CE-1382 / CE-1383 as built") — an ACTIVE TOOL's drawing: its handles,
        /// previews, crosshair and pick boxes. Above every bit a layer toggle owns (<c>LayerControlDto.FirstUntoggledLayer</c>), so it is always drawn on
        /// screen and never in a film (<c>LayerControlSets.FilmLayers</c> stops below the untoggled range). Not emitted by the tools: the two gizmo
        /// arbiters (<c>GlobalGizmoManager</c>, <c>DataDrivenGizmoSystem</c>) move what a tool drew on the default layer here, once, after its
        /// <c>UpdateAndDraw</c> — so no tool can forget it. Drawn and picked above the entity symbols (layer 0) it used to share.</summary>
        public const byte ToolHandles = 254;
        /// <summary>⭐⭐ Simulated devices S1d-2 (docs/designs/devices/DESIGN_Simulated_Devices.md §3.6 D-3f / R2-10 / R3-13) — a DEVICE's HUD: what its
        /// type's <c>[GizmoProjector(Hud = true)]</c> projector draws, scoped by a <c>HudScope</c> and drawn only by a view bound to that device. Above every
        /// bit a layer toggle owns (<c>LayerControlDto.FirstUntoggledLayer</c>), so neither the node's nor the viewer's layer mask can hide it (it is the
        /// device's own display, not a debug toggle) and no film draws it (<c>LayerControlSets.FilmLayers</c> stops below the untoggled range).</summary>
        public const byte DeviceHud = 253;
    }
}

namespace Fdp.Toolkit.Diagnostics.Gizmos
{
    /// <summary>⭐ <c>CE-3117</c> — the sim time a debug trace is aged against (R-143: sim time only). Restored with the world on a
    /// replay seek, so a trace's age is the same live and replayed.</summary>
    public static class DebugTraceClock
    {
        public static double Now(Fdp.Core.EntityRepository repo) =>
            repo.HasSingleton<Fdp.Core.GlobalTime>() ? repo.GetSingleton<Fdp.Core.GlobalTime>().TotalTime : 0d;

        /// <summary>1 at age 0, falling to 0 at <paramref name="shown"/>; negative when the trace is not shown.</summary>
        public static float Fade(double age, double shown) => age < 0d || age > shown ? -1f : (float)(1d - age / shown);
    }
}
