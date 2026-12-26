using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using Fdp.Toolkit.Orchestration;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐ Buildings programme Stage 1 — the side files a terrain world may reference (📄 docs/DESIGN_Building_Interiors.md
    /// §3a, §3c M2): building TEMPLATES (<c>&lt;name&gt;.building.json</c>) and the MATERIAL library.
    /// <para>Lookup, as designed: the terrain's own <c>buildings/</c> folder first, then the shared
    /// <c>assets/buildings/</c> — ⭐ UI-1: the one beside the terrain's <c>assets/terrain</c> (<see cref="RecipesSibling"/>), then
    /// the NAS's <c>assets/buildings/</c> (<c>CE-4089</c>, <see cref="ContentLayout.BuildingAssets"/>); materials = the shared library (embedded data) overlaid by the terrain folder's own
    /// <c>materials.json</c>.</para>
    /// </summary>
    public sealed class TerrainAssets
    {
        public const string BuildingsFolderName = "buildings";
        public const string TemplateSuffix = ".building.json";
        public const string MaterialsFileName = "materials.json";
        /// <summary>⭐ <c>CE-4391</c> S-1 — a terrain folder's own overrides of the breach table (UTM §8.2 B-6), as <c>materials.json</c> is for materials.</summary>
        public const string BreachesFileName = "breaches.json";
        /// <summary>⭐ <c>CE-11116</c> — a terrain folder's own overrides of the solid-collapse table (<c>solids.json</c>), as <c>breaches.json</c> is for breaches.</summary>
        public const string SolidsFileName = "solids.json";

        /// <summary>No side files: the shared materials, no templates.</summary>
        public static TerrainAssets None { get; } = new();

        /// <summary>⭐ <c>CE-4089</c> — where the shared building templates live: the NAS's <c>assets/buildings</c> (nothing under the exe folder).</summary>
        public static string DefaultSharedBuildingsRoot => ContentLayout.BuildingAssets(ContentLayout.NasRoot);

        /// <summary>⭐ CE-4393 (UTM §12.1 N-1a) — the terrain folder these assets come from (null for <see cref="None"/>): a load finds the
        /// navmesh tiles the importer baked there (<c>navtiles/</c>).</summary>
        public string? Folder { get; init; }

        public TerrainMaterialLibrary Materials { get; init; } = TerrainMaterialLibrary.Shared;

        /// <summary>⭐ <c>CE-4391</c> S-1 — the breach table: the shared one overlaid by the terrain folder's <c>breaches.json</c>.</summary>
        public BreachTable Breaches { get; init; } = BreachTable.Shared;

        /// <summary>⭐ <c>CE-11116</c> — the solid-collapse table: the shared one overlaid by the terrain folder's <c>solids.json</c>.</summary>
        public SolidCollapseTable Solids { get; init; } = SolidCollapseTable.Shared;

        /// <summary>Template name → its JSON text, or null when not found.</summary>
        public Func<string, string?>? Templates { get; init; }

        /// <summary>⭐ CE-4427 R-7 — the FILE a building template resolves to (null when none), for a cache that must notice an edit; set by <see cref="ForFolder"/>.</summary>
        public Func<string, string?>? TemplatePath { get; init; }

        /// <summary>⭐ CE-1034 H1 — reads a side file of the terrain folder by bare name (the height grid), or null when it is not there.</summary>
        public Func<string, string?>? ReadFile { get; init; }

        /// <summary>⭐ CE-4365 — opens a BINARY side file of the terrain folder by bare name (the height store, <c>.heights</c>), or null.</summary>
        public Func<string, Stream?>? OpenFile { get; init; }

        /// <summary>The assets of the terrain folder <paramref name="terrainFolder"/>.</summary>
        public static TerrainAssets ForFolder(string terrainFolder, string? sharedBuildingsRoot = null)
        {
            if (string.IsNullOrWhiteSpace(terrainFolder)) throw new ArgumentException("A terrain folder is required.", nameof(terrainFolder));
            string shared = sharedBuildingsRoot ?? DefaultSharedBuildingsRoot;
            // ⭐⭐ CE-14022 (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §40) — IN A CHECKOUT THE EDITED TEMPLATE WINS OVER A STAGED COPY.
            //   📐 A scenario run stages shared assets into the NAS root, and DefaultSharedBuildingsRoot resolves THAT — so after one run an edited
            //   `assets/buildings/x.building.json` was shadowed by a stale untracked copy and a correct rail failed for no visible reason.
            //   ⭐ ContentLayout.TryFindSourceTree() answers null in PRODUCTION (it wants the marker AND assets/), so this changes nothing there;
            //   ⛔ and an explicitly passed sharedBuildingsRoot still wins, because a caller that named a root meant it.
            string? sourceShared = sharedBuildingsRoot is null && ContentLayout.TryFindSourceTree() is { } sourceTree
                ? ContentLayout.BuildingAssets(sourceTree) : null;
            string? FindTemplate(string name)
            {
                if (name.IndexOfAny(new[] { '/', '\\' }) >= 0 || name.Contains(".."))
                    throw new ArgumentException($"Building template name '{name}' may not contain a path.");
                foreach (var dir in new[] { Path.Combine(terrainFolder, BuildingsFolderName), RecipesSibling(terrainFolder), sourceShared, shared })
                {
                    if (dir is null) continue;   // ⭐ CE-14022 — no source tree (production): the NAS root as before
                    var path = Path.Combine(dir, name + TemplateSuffix);
                    if (File.Exists(path)) { TerrainReadLog.Record(name + TemplateSuffix, path); return path; }   // ⭐ CE-5120
                }
                TerrainReadLog.Record(name + TemplateSuffix, null);
                return null;
            }
            string materialsPath = Path.Combine(terrainFolder, MaterialsFileName);
            return new TerrainAssets
            {
                Folder = terrainFolder,
                Materials = File.Exists(materialsPath)
                    ? TerrainMaterialLibrary.Shared.WithOverrides(File.ReadAllText(materialsPath), materialsPath)
                    : TerrainMaterialLibrary.Shared,
                Breaches = File.Exists(Path.Combine(terrainFolder, BreachesFileName))
                    ? BreachTable.Shared.WithOverrides(File.ReadAllText(Path.Combine(terrainFolder, BreachesFileName)), Path.Combine(terrainFolder, BreachesFileName))
                    : BreachTable.Shared,
                Solids = File.Exists(Path.Combine(terrainFolder, SolidsFileName))
                    ? SolidCollapseTable.Shared.WithOverrides(File.ReadAllText(Path.Combine(terrainFolder, SolidsFileName)), Path.Combine(terrainFolder, SolidsFileName))
                    : SolidCollapseTable.Shared,
                ReadFile = name =>
                {
                    if (name.IndexOfAny(new[] { '/', '\\' }) >= 0 || name.Contains(".."))
                        throw new ArgumentException($"Terrain side file name '{name}' may not contain a path.");
                    var path = Path.Combine(terrainFolder, name);
                    return File.Exists(path) ? File.ReadAllText(path) : null;
                },
                OpenFile = name =>
                {
                    if (name.IndexOfAny(new[] { '/', '\\' }) >= 0 || name.Contains(".."))
                        throw new ArgumentException($"Terrain side file name '{name}' may not contain a path.");
                    var path = Path.Combine(terrainFolder, name);
                    return File.Exists(path) ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20) : null;
                },
                TemplatePath = FindTemplate,
                Templates = name => FindTemplate(name) is { } path ? File.ReadAllText(path) : null,
            };
        }

        /// <summary>
        /// ⭐ UI-1 (platoon demos hand-off) — the shared <c>buildings</c> folder of the <c>assets</c> tree a terrain lives in:
        /// <c>assets/terrain/&lt;name&gt;/</c> → <c>assets/buildings/</c> (<c>CE-4089</c>: was <c>Recipes/Terrain</c> → <c>Recipes/Buildings</c>).
        /// On the NAS it IS <see cref="DefaultSharedBuildingsRoot"/>; in the SOURCE tree (the unit suites read it) it is the folder the dev seed
        /// copies from, so a terrain finds the shared templates wherever it is read from. ⚠ The name is historical (it was the Recipes sibling).
        /// </summary>
        public static string RecipesSibling(string terrainFolder)
        {
            var terrains = Path.GetDirectoryName(Path.GetFullPath(terrainFolder).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            var recipes = terrains == null ? null : Path.GetDirectoryName(terrains);
            return recipes == null ? Path.Combine(terrainFolder, BuildingsFolderName) : Path.Combine(recipes, ContentLayout.BuildingsDirectoryName);
        }

        /// <summary>⭐ T-3 part 2 — these assets plus in-memory templates (a block's generated houses, before they are written into the overlay folder); an inline name wins.</summary>
        public TerrainAssets WithInlineTemplates(System.Collections.Generic.IReadOnlyDictionary<string, string> inline)
        {
            if (inline.Count == 0) return this;
            var outer = Templates;
            return new TerrainAssets
            {
                Folder = Folder, Materials = Materials, Breaches = Breaches, Solids = Solids, ReadFile = ReadFile, OpenFile = OpenFile, TemplatePath = TemplatePath,
                Templates = name => inline.TryGetValue(name, out var t) ? t : outer?.Invoke(name),
            };
        }

        /// <summary>The template <paramref name="name"/> as JSON; throws naming <paramref name="where"/> when absent or invalid.</summary>
        internal JsonObject LoadTemplate(string name, string where)
        {
            string? text = Templates?.Invoke(name);
            if (text == null)
                throw new ArgumentException($"Terrain world {where}: building template '{name}' was not found " +
                    $"('{BuildingsFolderName}/{name}{TemplateSuffix}' in the terrain folder, then the shared assets/buildings).");
            try
            {
                return JsonNode.Parse(text) as JsonObject
                    ?? throw new ArgumentException($"Terrain world {where}: building template '{name}' is not a JSON object.");
            }
            catch (JsonException ex)
            {
                throw new ArgumentException($"Terrain world {where}: building template '{name}' is not valid JSON: {ex.Message}", ex);
            }
        }
    }
}
