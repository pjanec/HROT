using System;
using System.Collections.Generic;
using System.Linq;
using Hrot.Editor.AiShared.Catalog;
using NodeEditor.UI.Dialogs;

namespace Hrot.Editor.AiShared.Browser;

/// <summary>
/// ⭐⭐ <b><c>CE-049</c> (Axis-C <b>E2</b>) — the <see cref="SaveAsRequest"/> builder, shared.</b>
/// 📄 <c>docs/DESIGN_Cgf_Asset_Picker_Shell_Slice.md</c> §3 ③ *(the as-built adds this type — see §8)*.
///
/// <para>⚠⚠ <b>NOT in the design's item list, and here is the argument for adding it.</b> Item ③ says CGF
/// must pass a <b>real</b> <c>openSaveAsDialog</c> to <c>ScenarioMenuCommands.Register</c>. 📐 Measured:
/// the editor's dialog is built by a ~35-line local function *(<c>BuildSaveAsRequest</c>)* plus a
/// <c>FolderOf</c> helper, both closed over the catalog and the base-folder resolver. ⇒ ⛔ giving CGF a
/// real dialog by re-typing that body would create the <b>third</b> copy of a create/save-path helper in
/// the very batch whose item ② exists to collapse the second. ⭐ So it moved here instead.</para>
///
/// <para>⭐ <b>The <c>New</c>, <c>Save-As</c> and <c>Save Scenario As</c> flows all use this one builder</b>
/// — that was already true inside the editor *(one local function, three call sites)*; this only widens the
/// scope from one assembly to both hosts.</para>
/// </summary>
public static class AssetSaveAsRequests
{
    /// <summary>
    /// ⭐ The base-folder resolver both hosts use: the kind's Assets root, or <c>null</c> for a kind that
    /// has none. ⚠ <c>Scenario</c> is exactly that case — it is NAS/orchestrator-backed and
    /// <see cref="AssetRoots"/> throws for it, so the <c>catch</c> is the intended path and not a swallow.
    /// </summary>
    public static string? DefaultBaseFolderFor(AssetKind kind)
    {
        try { return AssetRoots.AssetsFor(kind); }
        catch (ArgumentOutOfRangeException) { return null; }
    }

    /// <summary>The directory part of an asset's relative path for the given kind; <c>""</c> at the root.</summary>
    public static string FolderOf(IEditableAsset asset, AssetKind kind, Func<AssetKind, string?> baseFolderFor)
    {
        // ⭐ CE-6663 — a catalog entry that says where it is filed (a scenario's category) is believed: its Name is a leaf
        if (asset is ICategorizedAsset { Category: { Length: > 0 } category }) return category;
        var rel = AssetRelPath.RelPath(asset, baseFolderFor(kind));
        int lastSlash = rel.LastIndexOf('/');
        return lastSlash >= 0 ? rel.Substring(0, lastSlash) : "";
    }

    /// <summary>
    /// Builds the Save-As browser request for one kind: the folder tree, that folder's existing assets,
    /// folder creation, the name-collision probe and name validation.
    /// </summary>
    /// <param name="folderPicker">
    /// ⚠ Passed in rather than built here because the CALLER decides which folders are offered — the New
    /// flow seeds it from the kind's known subfolders, and a Save-As of an open document seeds it from
    /// that document's own folder.
    /// </param>
    public static SaveAsRequest Build(
        IAssetCatalog             catalog,
        AssetKind                 kind,
        string                    title,
        string                    initialName,
        string                    initialDestination,
        string                    confirmLabel,
        FolderPickerState         folderPicker,
        Func<AssetKind, string?>? baseFolderFor = null)
    {
        if (catalog      is null) throw new ArgumentNullException(nameof(catalog));
        if (folderPicker is null) throw new ArgumentNullException(nameof(folderPicker));

        var baseFolder = baseFolderFor ?? DefaultBaseFolderFor;

        return new SaveAsRequest
        {
            Title              = title,
            InitialName        = initialName,
            InitialDestination = initialDestination,
            ConfirmLabel       = confirmLabel,
            GetFolderTree = () => AssetFolderDerivation.ToCategoryNode(folderPicker.FolderPaths.ToList()),
            GetFolderContents = folder => catalog.All
                .Where(a => a.Kind == kind && FolderOf(a, kind, baseFolder) == folder)
                .Select(a => new SaveAsContentItem(a.Name, AssetKindIcons.GetIconKey(kind)))
                .ToList(),
            OnCreateFolder = (parent, newName) => folderPicker.AddFolder(parent, newName),
            NameExists = (name, dest) => catalog.All.Any(a =>
                a.Kind == kind &&
                FolderOf(a, kind, baseFolder) == dest &&
                a.Name == name),
            ValidateName = name => string.IsNullOrWhiteSpace(name)
                ? "Name must not be empty."
                : null,
        };
    }

    /// <summary>
    /// ⭐ CE-6592 ② (ui; found walking tutorials T9 / T12) — THE <i>Save Scenario As</i> request, for both hosts (the editor and a CGF node built it apart, each with an empty
    /// destination ⇒ the dialog opened at the library ROOT for a scenario opened from <c>tutorials/</c>): the loaded scenario's own FOLDER as the destination and its leaf as
    /// the name (<see cref="SplitScenarioName"/>), the folder tree seeded from the known scenario subfolders.
    /// </summary>
    public static SaveAsRequest ForScenario(IAssetCatalog catalog, string? loadedScenarioName, string title = "Save Scenario As", string confirmLabel = "Save")
    {
        var (folder, leaf) = SplitScenarioName(loadedScenarioName);
        // ⭐ CE-6663 — a scenario opened by its LEAF (Open scenario…, the recent list) is filed in the folder the catalog says (its category): without it the dialog opened at the root and
        //   claimed a root copy "already exists" (walking tutorial T48)
        if (folder.Length == 0 && leaf.Length > 0)
            folder = catalog.All.Where(a => a.Kind == AssetKind.Scenario && a.Name == leaf).OfType<ICategorizedAsset>().Select(a => a.Category).FirstOrDefault(c => !string.IsNullOrEmpty(c)) ?? "";
        var picker = new FolderPickerState(AssetFolderDerivation.KnownSubfolders(catalog.All, AssetKind.Scenario, DefaultBaseFolderFor));
        return Build(catalog, AssetKind.Scenario, title, leaf, folder, confirmLabel, picker);
    }

    /// <summary>⭐ CE-6592 ② — a scenario name split at its last <c>/</c>: <c>"tutorials/tut-9"</c> ⇒ (<c>"tutorials"</c>, <c>"tut-9"</c>); a root name ⇒ (<c>""</c>, name); null ⇒ (<c>""</c>, <c>""</c>).</summary>
    public static (string Folder, string Leaf) SplitScenarioName(string? name)
    {
        name = (name ?? "").Trim('/');
        int slash = name.LastIndexOf('/');
        return slash >= 0 ? (name.Substring(0, slash), name.Substring(slash + 1)) : ("", name);
    }
}
