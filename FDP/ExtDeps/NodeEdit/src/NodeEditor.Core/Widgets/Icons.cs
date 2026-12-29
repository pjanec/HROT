using System.Numerics;

namespace NodeEditor.Core.Widgets;

/// <summary>
/// ⭐ U-2 (docs/UX/DESIGN_Colour_Icons.md §2–§3.1) — THE semantic key → <see cref="IconGlyph"/> map: the colour belongs to the icon's KEY, not to the call site (R-174), so every place that draws
/// "by command" gets the same glyph in the same colour. A static <c>switch</c> on the key (the C# compiler hashes it): no dictionary, no allocation on a lookup.
/// <para>The glyph strings are FontAwesome 6 Solid code points — the same ones as <c>Fdp.Presentation.Fonts.IconsFontAwesome6</c> (NodeEditor.Core cannot reference it; a rail in Hrot.Presentation.Tests
/// pins every entry to that file's constant). The mode keys fold in <c>MainToolbarTimeControlSection.ModeGlyph</c> (DAR §9a, R-3060).</para>
/// </summary>
public static class Icons
{
    /// <summary>What an unknown key draws: a question mark in the muted grey — visible, never a crash.</summary>
    public static readonly IconGlyph Unknown = new("\uf128", IconPalette.Muted);   // FA question

    /// <summary>The glyph and colour of <paramref name="key"/>; false (and <see cref="Unknown"/>) when no such key.</summary>
    public static bool TryGet(string key, out IconGlyph icon)
    {
        switch (key)
        {
            case "mode/edit": icon = new("\uf304", IconPalette.Yellow); return true;   // Pen
            case "mode/preview": icon = new("\uf06e", IconPalette.Violet); return true;   // Eye — ⭐ CE-3394 / presets D9 (user 2026-11-07): the eye replaces ◐ (R-3061 SUPERSEDED)
            case "mode/live": icon = new("\uf111", IconPalette.Green); return true;   // Circle
            case "mode/review": icon = new("\uf1da", IconPalette.Amber); return true;   // ClockRotateLeft
            case "mode/replay": icon = new("\uf04b", IconPalette.Blue); return true;   // Play
            case "orbat/command": icon = new("\uf0e8", IconPalette.Teal); return true;   // Sitemap
            case "orbat/structure": icon = new("\uf1b3", IconPalette.Orange); return true;   // Cubes
            case "orbat/scenario": icon = new("\uf12e", IconPalette.Violet); return true;   // PuzzlePiece
            // ⭐ U-4 (CE-4334, UI Conventions §2) — the ICON of an ORBAT row, by what the row IS (a unit with subordinates · a part · a Scenario-view group; a macro instance reuses orbat/scenario, any other entity thing/entity)
            case "orbat/unit": icon = new("\uf0c0", IconPalette.Teal); return true;   // Users — a unit that takes subordinates
            case "orbat/part": icon = new("\uf013", IconPalette.Grey); return true;   // Gear — a part of a vehicle (sensor, weapon mount)
            case "orbat/group": icon = new("\uf07c", IconPalette.Amber); return true;   // FolderOpen — Saved / Transient
            // ⭐ CE-8611 (DESIGN_Stochastic_Unit_UI UI-13, agg-ui-visuals.svg ⑨) — a MAN by his role, a VEHICLE by its class, a DOWN one; a unit draws its NATO symbol instead
            // ⭐ CE-8615 (UI-9, mockup ⑤) — the Resolution › request rows
            case "resolution/menu": icon = new("\uf522", IconPalette.Violet); return true;     // Dice — the group
            // ⭐ SD-S5e (DESIGN_Simulated_Devices §3.10b, mockup devices-equip.svg 27-31) — a device by its KIND (Hrot.Look DeviceLooks.IconKey), the kit list, Equip
            case "device/binoculars": icon = new("\uf1e5", IconPalette.Teal); return true;     // Binoculars
            case "device/rangefinder": icon = new("\uf05b", IconPalette.Error); return true;   // Crosshairs — a laser device, red
            case "device/designator": icon = new("\uf140", IconPalette.Error); return true;    // Bullseye — a laser device, red
            case "device/dronecontroller": icon = new("\uf03d", IconPalette.Blue); return true;   // Video — the drone's camera
            case "device/console": icon = new("\uf26c", IconPalette.Grey); return true;       // Tv
            case "device/box": icon = new("\uf187", IconPalette.Grey); return true;           // BoxArchive
            case "device/kit": icon = new("\uf1b3", IconPalette.Orange); return true;         // Cubes — the Kit list
            case "device/equip": icon = new("\uf067", IconPalette.Green); return true;        // Plus — Equip
            case "resolution/split": icon = new("\uf126", IconPalette.Blue); return true;      // CodeBranch — make physical (split)
            case "resolution/fusion": icon = new("\uf247", IconPalette.Teal); return true;     // ObjectGroup — fusion
            case "resolution/merge": icon = new("\uf387", IconPalette.Violet); return true;    // CodeMerge — aggregate
            case "resolution/pin": icon = new("\uf08d", IconPalette.Amber); return true;       // Thumbtack — keep as it is
            case "resolution/unpin": icon = new("\uf00d", IconPalette.Grey); return true;      // Xmark — the policy decides
            case "tab/slots": icon = new("\uf0ae", IconPalette.Violet); return true;
            // ⭐ CE-2507 (DESIGN_Malfunctions.md MF-5, malfunctions-instructor.svg) — the instructor's Malfunctions tab, a kind by its NAME after the dot, the tab's actions and verdicts
            case "tab/malfunctions": icon = new("\uf071", IconPalette.Amber); return true;      // TriangleExclamation
            case "malfunction/power-loss": icon = new("\uf0e7", IconPalette.Orange); return true;   // Bolt
            case "malfunction/display-fault": icon = new("\uf26c", IconPalette.Violet); return true;  // Tv
            case "malfunction/input-fault": icon = new("\uf00d", IconPalette.Pink); return true;    // Xmark — presses refused (the subset has no Keyboard)
            case "malfunction/video-loss": icon = new("\uf03d", IconPalette.Blue); return true;     // Video
            // ⭐ CE-2509 / CE-2510 (drone §10.2, mockup drone-training.svg D3 / D6) — the drone kinds
            case "malfunction/link-loss": icon = new("\uf519", IconPalette.Teal); return true;     // TowerBroadcast — the radio
            case "malfunction/gps-loss": icon = new("\uf7bf", IconPalette.Amber); return true;     // Satellite
            case "malfunction/fast-drain": icon = new("\uf243", IconPalette.Orange); return true;  // BatteryQuarter
            case "malfunction/motor-failure": icon = new("\uf863", IconPalette.Error); return true; // Fan
            case "malfunction/wind-gust": icon = new("\uf72e", IconPalette.Blue); return true;     // Wind
            case "malfunction/start": icon = new("\uf04b", IconPalette.Blue); return true;          // Play
            case "malfunction/end": icon = new("\uf013", IconPalette.Violet); return true;          // Gear — Repaired (the subset has no Wrench)
            case "malfunction/applied": icon = new("\uf058", IconPalette.Green); return true;       // CircleCheck
            case "malfunction/refused": icon = new("\uf057", IconPalette.Error); return true;       // CircleXmark
            case "malfunction/pending": icon = new("\uf017", IconPalette.Pending); return true;     // Clock   // ListCheck — ⭐ CE-8612: a stochastic unit's Slots tab
            case "orbat/leader": icon = new("\uf521", IconPalette.Amber); return true;   // Crown — a commander / squad or team leader
            case "orbat/soldier": icon = new("\ue54e", IconPalette.Blue); return true;   // PersonRifle — every other man (a Friend: the side's blue)
            // ⭐ CE-4973 (HROT LC-47) — the same man on the other sides, in the side's colour (the picker tiles' frame: hostile red · neutral green)
            case "orbat/soldier-hostile": icon = new("\ue54e", IconPalette.Red); return true;
            case "orbat/soldier-neutral": icon = new("\ue54e", IconPalette.Green); return true;
            case "orbat/medic": icon = new("\uf479", IconPalette.Green); return true;   // KitMedical — the squad's medic
            case "orbat/vehicle": icon = new("\uf5b6", IconPalette.Teal); return true;   // VanShuttle — a combat vehicle or a carrier
            case "orbat/truck": icon = new("\uf0d1", IconPalette.Teal); return true;   // Truck — a utility vehicle
            case "orbat/aircraft": icon = new("\uf533", IconPalette.Teal); return true;   // Helicopter — anything in the air domain
            case "orbat/weapon": icon = new("\uf05b", IconPalette.Orange); return true;   // Crosshairs — a crew-served weapon (a mortar, a tripod)
            // ⭐ CE-4951 (LC-23, docs/UX/unit-role-visual.svg) — a man's ROLE in his squad (the Unit form's Role row): each in the colour of its meaning
            case "role/squad-leader": icon = new("\uf005", IconPalette.Amber); return true;    // Star
            case "role/team-leader": icon = new("\uf005", IconPalette.Grey); return true;      // Star — the lesser leader, the same star in grey
            case "role/commander": icon = new("\uf521", IconPalette.Amber); return true;       // Crown (as the ORBAT's leader key)
            case "role/rifleman": icon = new("\ue54e", IconPalette.Grey); return true;         // PersonRifle
            case "role/automatic-rifleman": icon = new("\uf05b", IconPalette.Orange); return true;   // Crosshairs
            case "role/machine-gunner": icon = new("\uf05b", IconPalette.Orange); return true;       // Crosshairs
            case "role/grenadier": icon = new("\uf06d", IconPalette.Orange); return true;      // Fire
            case "role/marksman": icon = new("\uf140", IconPalette.Blue); return true;         // Bullseye
            case "role/anti-tank": icon = new("\uf3ed", IconPalette.Violet); return true;      // ShieldHalved
            case "role/medic": icon = new("\uf21e", IconPalette.Red); return true;             // HeartPulse
            case "role/wingman": icon = new("\uf007", IconPalette.Grey); return true;          // User
            case "role/support": icon = new("\uf007", IconPalette.Grey); return true;          // User
            case "orbat/down": icon = new("\uf54c", IconPalette.Red); return true;   // Skull — dead or destroyed
            // ⭐ CE-4325 (E7, recording-marks-visual.svg) — a MARK (a checkpoint, blue flag) and a NOTE at a bare time (an AAR note, amber sticky note)
            case "mark/flag": icon = new("\uf024", IconPalette.Blue); return true;   // Flag
            case "mark/note": icon = new("\uf249", IconPalette.Amber); return true;   // NoteSticky
            // ⭐ CE-4330 ui half (recording-storage-visual.svg ①②) — the transfer segment and the Transfers list: an archive up (blue), an import down (teal), ready (green), stopped part-way (amber), slowed for a Live (amber clock), resume, delete
            case "storage/archive": icon = new("\uf093", IconPalette.Blue); return true;   // Upload
            case "storage/import": icon = new("\uf019", IconPalette.Teal); return true;   // Download
            case "storage/ready": icon = new("\uf058", IconPalette.Green); return true;   // CircleCheck
            case "storage/incomplete": icon = new("\uf071", IconPalette.Amber); return true;   // TriangleExclamation
            case "storage/giveway": icon = new("\uf017", IconPalette.Amber); return true;   // Clock
            case "storage/resume": icon = new("\uf021", IconPalette.Amber); return true;   // ArrowsRotate
            case "storage/delete": icon = new("\uf1f8", IconPalette.Red); return true;   // Trash
            case "storage/cancel": icon = new("\uf00d", IconPalette.Red); return true;   // Xmark
            // ⭐ CE-4330 (Recording Storage §8 ⑤) — where a recording is: the only copy on the nodes (amber — never removed by itself), the NAS, a disposable copy here
            case "storage/onnodes": icon = new("\uf0a0", IconPalette.Amber); return true;   // HardDrive
            case "storage/nas": icon = new("\uf233", IconPalette.Grey); return true;   // Server
            // ⭐ CE-3561 ui half — a recording that cannot be played (no node holds it, no NAS copy): a red cross, the row dimmed
            case "storage/unavailable": icon = new("\uf057", IconPalette.Error); return true;   // CircleXmark
            case "storage/cached": icon = new("\uf0a0", IconPalette.Green); return true;   // HardDrive
            case "storage/keep": icon = new("\uf0a0", IconPalette.Grey); return true;   // HardDrive — ⭐ CE-4330 ③: the close question's "Keep on the nodes"
            case "details/layout-stacked": icon = new("\uf5fd", IconPalette.Violet); return true;   // LayerGroup
            case "details/layout-tabs": icon = new("\uf0db", IconPalette.Blue); return true;   // TableColumns
            case "details/float": icon = new("\uf35d", IconPalette.Blue); return true;   // UpRightFromSquare
            case "details/pin": icon = new("\uf08d", IconPalette.Amber); return true;   // Thumbtack
            case "doc/blueprint": icon = new("\uf0e7", IconPalette.Amber); return true;   // Bolt
            case "doc/btree": icon = new("\uf0e8", IconPalette.Teal); return true;   // Sitemap
            case "doc/hsm": icon = new("\ue4e2", IconPalette.Violet); return true;   // CircleNodes
            case "doc/blackboard": icon = new("\uf5fd", IconPalette.Blue); return true;   // LayerGroup
            case "doc/utility": icon = new("\uf013", IconPalette.Grey); return true;   // Gear
            case "doc/scenario": icon = new("\uf542", IconPalette.Green); return true;   // DiagramProject
            case "doc/condition": icon = new("\uf059", IconPalette.Blue); return true;   // CircleQuestion
            case "doc/other": icon = new("\uf15b", IconPalette.Grey); return true;   // File
            case "bp/eqs-template": icon = new("\uf7c0", IconPalette.Teal); return true;   // SatelliteDish
            case "bp/cross-asset": icon = new("\uf0c1", IconPalette.Blue); return true;   // Link
            case "bp/condition": icon = new("\uf0e7", IconPalette.Amber); return true;   // Bolt
            case "bp/eqs-result": icon = new("\uf080", IconPalette.Orange); return true;   // ChartBar
            case "task/running": icon = new("\uf04b", IconPalette.Blue); return true;   // Play
            case "task/done": icon = new("\uf00c", IconPalette.Green); return true;   // Check
            case "task/failed": icon = new("\uf00d", IconPalette.Red); return true;   // Xmark
            case "task/skipped": icon = new("\uf051", IconPalette.Grey); return true;   // ForwardStep
            case "task/stopped": icon = new("\uf04d", IconPalette.Grey); return true;   // Stop
            case "form/error": icon = new("\uf057", IconPalette.Error); return true;   // CircleXmark
            case "form/pending": icon = new("\uf252", IconPalette.Pending); return true;   // HourglassHalf
            case "form/locked": icon = new("\uf023", IconPalette.Muted); return true;   // Lock
            case "form/reset": icon = new("\uf2ea", IconPalette.Info); return true;   // RotateLeft
            case "form/warning": icon = new("\uf071", IconPalette.Pending); return true;   // TriangleExclamation
            case "form/info": icon = new("\uf05a", IconPalette.Info); return true;   // CircleInfo
            case "form/pick": icon = new("\uf05b", IconPalette.Blue); return true;   // Crosshairs
            // ⭐ U-7 (Condition editor §8.2 ①, condition-expert-visual.svg) — the condition kinds, as the mockup draws them
            case "kind/all": icon = new("\uf0b0", IconPalette.Teal); return true;   // Filter — All of these
            case "kind/on-entity": icon = new("\uf05b", IconPalette.Blue); return true;   // Crosshairs — On one thing
            case "kind/property": icon = new("\uf0ae", IconPalette.Green); return true;   // ListCheck — A property
            case "kind/time": icon = new("\uf017", IconPalette.Amber); return true;   // Clock — Time
            case "kind/count": icon = new("\uf0c0", IconPalette.Orange); return true;   // Users — At least N of
            // ⭐ U-8 (Condition editor §8.2 ④) — a THING in an entity-link chip, by its kind; and the chip's map pick
            case "thing/objective": icon = new("\uf024", IconPalette.Amber); return true;   // Flag
            case "thing/trigger": icon = new("\uf0e7", IconPalette.Violet); return true;   // Bolt
            case "rule/phase": icon = new("\uf024", IconPalette.Violet); return true;   // Flag — ⭐ W-1 (P-8): an operation phase (a trigger marked as one), mission-plan-detail-visual.svg B
            case "thing/entity": icon = new("\uf1b2", IconPalette.Blue); return true;   // Cube
            case "form/map-pick": icon = new("\uf3c5", IconPalette.Teal); return true;   // LocationDot
            case "tab/unit": icon = new("\uf007", IconPalette.Blue); return true;   // User
            case "tab/crew": icon = new("\uf5b6", IconPalette.Orange); return true;   // VanShuttle
            case "tab/orders": icon = new("\uf4d7", IconPalette.Green); return true;   // Route
            case "tab/brain": icon = new("\uf5dc", IconPalette.Pink); return true;   // Brain
            case "tab/rules": icon = new("\uf24e", IconPalette.Amber); return true;   // ScaleBalanced
            case "tab/composition": icon = new("\uf12e", IconPalette.Violet); return true;   // PuzzlePiece
            case "tab/shape": icon = new("\uf5ee", IconPalette.Teal); return true;   // DrawPolygon
            case "tab/event": icon = new("\uf0e7", IconPalette.Amber); return true;   // Bolt
            case "tab/components": icon = new("\uf121", IconPalette.Grey); return true;   // Code
            case "tab/scenario": icon = new("\uf7a2", IconPalette.Blue); return true;   // EarthEurope
            case "tab/when": icon = new("\uf0b0", IconPalette.Blue); return true;   // Filter
            case "tab/do": icon = new("\uf04b", IconPalette.Green); return true;   // Play
            case "tab/settings": icon = new("\uf013", IconPalette.Grey); return true;   // Gear
            case "tab/results": icon = new("\uf11e", IconPalette.Amber); return true;   // FlagCheckered
            case "tab/overview": icon = new("\uf05a", IconPalette.Blue); return true;   // CircleInfo
            case "tab/status": icon = new("\uf05a", IconPalette.Blue); return true;   // CircleInfo
            case "tab/bindings": icon = new("\uf0c1", IconPalette.Blue); return true;   // Link
            case "tab/history": icon = new("\uf1da", IconPalette.Grey); return true;   // ClockRotateLeft
            case "section/health": icon = new("\uf0f1", IconPalette.Green); return true;   // Stethoscope
            case "section/time": icon = new("\uf017", IconPalette.Amber); return true;   // Clock
            case "section/terrain": icon = new("\uf6fc", IconPalette.Teal); return true;   // Mountain
            case "section/assets": icon = new("\uf468", IconPalette.Orange); return true;   // BoxesStacked
            case "section/checkpoint": icon = new("\uf024", IconPalette.Amber); return true;   // Flag
            case "section/episodes": icon = new("\uf008", IconPalette.Pink); return true;   // Film
            case "section/archive": icon = new("\uf187", IconPalette.Grey); return true;   // BoxArchive
            case "section/spawn": icon = new("\uf067", IconPalette.Green); return true;   // Plus
            case "section/params": icon = new("\uf1de", IconPalette.Blue); return true;   // Sliders
            case "section/training": icon = new("\uf19d", IconPalette.Blue); return true;   // GraduationCap — CE-6647, the Scenario tab's Training course section
            case "section/allocations": icon = new("\uf538", IconPalette.Violet); return true;   // Memory
            case "section/render": icon = new("\uf03e", IconPalette.Pink); return true;   // Image
            case "section/list": icon = new("\uf03a", IconPalette.Teal); return true;   // List
            case "section/search": icon = new("\uf002", IconPalette.Blue); return true;   // MagnifyingGlass
            case "section/selection": icon = new("\uf0ae", IconPalette.Blue); return true;   // ListCheck
            case "section/debug": icon = new("\uf188", IconPalette.Red); return true;   // Bug — ⭐ U-7 (CE-4338): the Brain tab's Debug section
            // ⭐ G-7 S5 follow-up (mockup ③ of better-merge-visual.svg) — the Review Source menu: the merged face, and a participant's ROLE (CGF robot blue · SimHost cube amber · IG map teal · Player gamepad green · any other node a server, grey)
            case "review/merged": icon = new("\uf0e8", IconPalette.Teal); return true;   // Sitemap
            case "node/cgf": icon = new("\uf544", IconPalette.Blue); return true;   // Robot
            case "node/simhost": icon = new("\uf1b2", IconPalette.Amber); return true;   // Cube
            case "node/ig": icon = new("\uf279", IconPalette.Teal); return true;   // Map
            case "node/player": icon = new("\uf11b", IconPalette.Green); return true;   // Gamepad
            case "node/other": icon = new("\uf233", IconPalette.Grey); return true;   // Server
            // ⭐ Terrain authoring (docs/UX/terrain-authoring-2-blocks.svg) — the six terrain groups of the Add Entity gallery and the rows of a placed block's menu
            // ⭐ CE-4967 (W-2) — the Add Entity gallery's tiles for what has nothing to photograph: the map graphics (the tools' own teal) and the abstract devices
            case "graphic/area": icon = new("\uf5ee", IconPalette.Teal); return true;   // DrawPolygon
            case "graphic/route": icon = new("\uf4d7", IconPalette.Teal); return true;   // Route
            case "graphic/zone": icon = new("\uf0ac", IconPalette.Teal); return true;   // Globe
            case "graphic/point": icon = new("\uf3c5", IconPalette.Teal); return true;   // LocationDot
            case "graphic/airarena": icon = new("\uf072", IconPalette.Teal); return true;   // Plane
            case "graphic/ladder": icon = new("\uf5c5", IconPalette.Orange); return true;   // LadderWater (a placed ladder: CE-3723)
            case "graphic/liftcar": icon = new("\ue16d", IconPalette.Teal); return true;   // Elevator (a lift car: CE-6621, moving rooms §7.13)
            case "graphic/traincar": icon = new("\uf238", IconPalette.Orange); return true;   // Train (a train car: CE-6621)
            case "graphic/fireline": icon = new("\uf06d", IconPalette.Red); return true;   // Fire
            case "gallery/device": icon = new("\uf2db", IconPalette.Blue); return true;   // Microchip
            case "terrain/block": icon = new("\uf64f", IconPalette.Orange); return true;   // City
            case "terrain/buildings": icon = new("\ue3af", IconPalette.Orange); return true;   // HouseChimney
            case "terrain/vegetation": icon = new("\uf1bb", IconPalette.Green); return true;   // Tree
            case "terrain/walls": icon = new("\uf7a4", IconPalette.Grey); return true;   // WallBrick
            case "terrain/clutter": icon = new("\uf793", IconPalette.Grey); return true;   // Dumpster
            case "terrain/water": icon = new("\uf773", IconPalette.Blue); return true;   // Water
            // ⭐ CE-4624 (minefields MS-U3, minefields-visuals.svg "the Minefield form") — the field's own glyph (FA land-mine-on, in the field red) and its lanes' header (road)
            case "minefield/field": icon = new("\ue51b", IconPalette.Red); return true;   // LandMineOn
            case "minefield/lanes": icon = new("\uf018", IconPalette.Grey); return true;   // Road
            case "terrain/reroll": icon = new("\uf522", IconPalette.Amber); return true;   // Dice
            case "terrain/rotate": icon = new("\uf2f1", IconPalette.Grey); return true;   // Rotate
            case "terrain/move": icon = new("\uf047", IconPalette.Grey); return true;   // UpDownLeftRight
            case "terrain/unpack": icon = new("\uf49e", IconPalette.Teal); return true;   // BoxOpen
            case "terrain/source": icon = new("\uf6fc", IconPalette.Green); return true;   // Mountain — the SOURCE chip of a terrain that keeps its block scenario
            case "terrain/edit": icon = new("\uf044", IconPalette.Blue); return true;   // PenToSquare — Edit terrain…
            case "terrain/delete": icon = new("\uf1f8", IconPalette.Red); return true;   // Trash
            // ⭐ Terrain authoring follow-up 2 — one icon per recipe (the wizard's "what was generated" rows, mockup 1) and per clutter type (the Clutter tiles, mockup 3)
            case "terrain/farm": icon = new("\uf722", IconPalette.Orange); return true;   // Tractor
            case "terrain/trees": icon = new("\ue4e5", IconPalette.Green); return true;   // Trees
            case "terrain/orchard": icon = new("\uf4d8", IconPalette.Green); return true;   // Seedling
            case "terrain/checkpoint": icon = new("\uf3ed", IconPalette.Orange); return true;   // ShieldHalved
            case "terrain/defence": icon = new("\uf132", IconPalette.Orange); return true;   // Shield
            case "terrain/roadblock": icon = new("\ue562", IconPalette.Orange); return true;   // RoadBarrier
            case "terrain/roads": icon = new("\uf018", IconPalette.Amber); return true;   // Road
            case "terrain/bridge": icon = new("\ue4c8", IconPalette.Blue); return true;   // Bridge
            case "terrain/runway": icon = new("\uf5b0", IconPalette.Blue); return true;   // PlaneDeparture
            case "terrain/remove-building": icon = new("\uf1f8", IconPalette.Red); return true;   // Trash
            case "picker/recent": icon = new("\uf1da", IconPalette.Amber); return true;   // ClockRotateLeft — CE-6694
            case "weather/preset": icon = new("\uf0d0", IconPalette.Blue); return true;   // WandMagicSparkles — CE-18107
            case "terrain/make-enterable": icon = new("\uf0d0", IconPalette.Green); return true;   // WandMagicSparkles
            case "terrain/add-door": icon = new("\uf52b", IconPalette.Teal); return true;   // DoorOpen
            // ⭐ CE-6641 (DESIGN_Building_Interiors §3j 5f, docs/UX/door-state-visual.svg) — a door's state rows (the map menu and the Details Door tab), in the doors layer's colours
            case "door/open": icon = new("\uf52b", IconPalette.Green); return true;     // DoorOpen
            case "door/close": icon = new("\uf52a", IconPalette.Grey); return true;     // DoorClosed
            case "door/lock": icon = new("\uf023", IconPalette.Violet); return true;    // Lock
            case "door/unlock": icon = new("\uf09c", IconPalette.Amber); return true;   // Unlock
            case "door/break": icon = new("\uf6e3", IconPalette.Red); return true;      // Hammer
            case "clutter/car": icon = new("\uf1b9", IconPalette.Grey); return true;   // Car
            case "clutter/barrel": icon = new("\uf613", IconPalette.Amber); return true;   // OilCan
            case "clutter/crate": icon = new("\uf466", IconPalette.Orange); return true;   // Box
            case "clutter/block": icon = new("\uf1b2", IconPalette.Grey); return true;   // Cube
            case "clutter/barrier": icon = new("\ue562", IconPalette.Grey); return true;   // RoadBarrier
            case "clutter/sandbags": icon = new("\ue52d", IconPalette.Amber); return true;   // Mound
            case "clutter/booth": icon = new("\uf54e", IconPalette.Orange); return true;   // Store
            case "clutter/log": icon = new("\uf1bb", IconPalette.Orange); return true;   // Tree — ⭐ CE-13046: a fallen trunk (the log clutter)
            // ⭐ CE-4592 / CE-4593 (P-5 2b, P-6; docs/UX/ground-shaping-and-ditches.svg C, D) — a ground shape / ditch's Details tab and its Effect rows
            case "earth/mound": icon = new("\ue52d", IconPalette.Orange); return true;   // Mound — a ground shape
            case "earth/dig": icon = new("\uf6e3", IconPalette.Orange); return true;   // Hammer — a ditch (the editor font carries no shovel; the canvas faces draw it)
            case "earth/kept": icon = new("\uf023", IconPalette.Grey); return true;   // Lock — kept out (islands)
            case "earth/layers": icon = new("\uf5fd", IconPalette.Violet); return true;   // LayerGroup — the draw order (the newest wins)
            case "earth/cover": icon = new("\uf3ed", IconPalette.Green); return true;   // ShieldHalved — cover points
            case "earth/vehicle": icon = new("\uf1b9", IconPalette.Red); return true;   // Car — closed to vehicles
            case "earth/infantry": icon = new("\ue54e", IconPalette.Green); return true;   // PersonRifle — infantry passes (the font carries no walking man)
            default: icon = Unknown; return false;
        }
    }

    /// <summary>The glyph and colour of <paramref name="key"/>, or <see cref="Unknown"/>.</summary>
    public static IconGlyph Get(string key) { TryGet(key, out var icon); return icon; }

    /// <summary>Every key the map answers (for rails and for sheets).</summary>
    public static readonly string[] Keys =
    {
        "mode/edit",
        "mode/preview",
        "mode/live",
        "mode/review",
        "mode/replay",
        "orbat/command",
        "orbat/structure",
        "orbat/scenario",
        "orbat/unit",
        "orbat/part",
        "orbat/group",
        "tab/slots",
        "tab/malfunctions", "malfunction/power-loss", "malfunction/display-fault", "malfunction/input-fault", "malfunction/video-loss",
        "malfunction/start", "malfunction/end", "malfunction/applied", "malfunction/refused", "malfunction/pending",
        "resolution/menu",
        "device/binoculars",
        "device/rangefinder",
        "device/designator",
        "device/dronecontroller",
        "device/console",
        "device/box",
        "device/kit",
        "device/equip",
        "resolution/split",
        "resolution/fusion",
        "resolution/merge",
        "resolution/pin",
        "resolution/unpin",
        "orbat/leader",
        "orbat/soldier",
        "orbat/soldier-hostile",
        "orbat/soldier-neutral",
        "orbat/medic",
        "orbat/vehicle",
        "orbat/truck",
        "orbat/aircraft",
        "orbat/weapon",
        "role/squad-leader",
        "role/team-leader",
        "role/commander",
        "role/rifleman",
        "role/automatic-rifleman",
        "role/machine-gunner",
        "role/grenadier",
        "role/marksman",
        "role/anti-tank",
        "role/medic",
        "role/wingman",
        "role/support",
        "orbat/down",
        "details/layout-stacked",
        "details/layout-tabs",
        "details/float",
        "details/pin",
        "doc/blueprint",
        "doc/btree",
        "doc/hsm",
        "doc/blackboard",
        "doc/utility",
        "doc/scenario",
        "doc/condition",
        "doc/other",
        "bp/eqs-template",
        "bp/cross-asset",
        "bp/condition",
        "bp/eqs-result",
        "task/running",
        "task/done",
        "task/failed",
        "task/skipped",
        "task/stopped",
        "form/error",
        "form/pending",
        "form/locked",
        "form/reset",
        "form/warning",
        "form/info",
        "form/pick",
        "kind/all",
        "kind/on-entity",
        "kind/property",
        "kind/time",
        "kind/count",
        "thing/objective",
        "thing/trigger",
        "thing/entity",
        "form/map-pick",
        "tab/unit",
        "tab/crew",
        "tab/orders",
        "tab/brain",
        "tab/rules",
        "tab/composition",
        "tab/shape",
        "tab/event",
        "tab/components",
        "tab/scenario",
        "tab/when",
        "tab/do",
        "tab/settings",
        "tab/results",
        "tab/overview",
        "tab/status",
        "tab/bindings",
        "tab/history",
        "section/health",
        "section/time",
        "section/terrain",
        "section/assets",
        "section/checkpoint",
        "section/episodes",
        "section/archive",
        "section/spawn",
        "section/params",
        "section/training",
        "section/allocations",
        "section/render",
        "section/list",
        "section/search",
        "section/selection",
        "section/debug",
        "review/merged",
        "node/cgf",
        "node/simhost",
        "node/ig",
        "node/player",
        "node/other",
        "terrain/block",
        "terrain/buildings",
        "terrain/vegetation",
        "terrain/walls",
        "terrain/clutter",
        "terrain/water",
        "minefield/field",
        "minefield/lanes",
        "terrain/reroll",
        "terrain/rotate",
        "terrain/move",
        "terrain/unpack",
        "terrain/source",
        "terrain/edit",
        "terrain/delete",
        "terrain/farm",
        "terrain/trees",
        "terrain/orchard",
        "terrain/checkpoint",
        "terrain/defence",
        "terrain/roadblock",
        "terrain/roads",
        "terrain/bridge",
        "terrain/runway",
        "terrain/remove-building",
        "terrain/make-enterable", "weather/preset", "picker/recent",
        "terrain/add-door",
        "clutter/car",
        "clutter/barrel",
        "clutter/crate",
        "clutter/block",
        "clutter/barrier",
        "clutter/sandbags",
        "clutter/booth",
        "clutter/log",
        "earth/mound",
        "earth/dig",
        "earth/kept",
        "earth/layers",
        "earth/cover",
        "earth/vehicle",
        "earth/infantry"
    };
}
