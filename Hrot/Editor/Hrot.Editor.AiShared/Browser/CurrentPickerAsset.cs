using System;
using System.Collections.Generic;
using Hrot.Editor.AiShared.Catalog;
using Hrot.Editor.AiShared.Documents;

namespace Hrot.Editor.AiShared.Browser;

/// <summary>
/// ⭐ CE-6694 (docs/DESIGN_Content_Layout.md §6b) — what the ACTIVE PERSPECTIVE is working on, for the Open picker to start on: the loaded scenario in <c>Scenario</c>, the document being edited in
/// <c>BTree</c> / <c>HSM</c> / <c>Blueprint</c>. The ONE rule every host asks (⛔ not <c>EditorSelectionStore.ActiveAsset</c>: it follows focus, not the perspective).
/// </summary>
/// <param name="Kind">The perspective's asset kind; null = a perspective with none.</param>
/// <param name="Asset">The current asset; null = nothing is open there (the picker then takes the newest recent of <paramref name="Kind"/>).</param>
public readonly record struct CurrentPickerAsset(AssetKind? Kind, IEditableAsset? Asset)
{
    public static AssetKind? KindOf(string? perspective) => perspective switch
    {
        "Scenario"  => AssetKind.Scenario,
        "BTree"     => AssetKind.BTree,
        "HSM"       => AssetKind.Hsm,
        "Blueprint" => AssetKind.Blueprint,
        _           => null,
    };

    /// <summary>The document of <paramref name="kind"/> being edited: the active one when it is of that kind, else the last open one of it.</summary>
    public static AiDocument? DocumentOf(AssetKind kind, AiDocumentManager? documents)
    {
        if (documents is null) return null;
        if (documents.Active is { } active && active.Kind == kind) return active;
        AiDocument? match = null;
        foreach (var doc in documents.OpenDocuments)
            if (doc.Kind == kind) match = doc;
        return match;
    }

    public static CurrentPickerAsset For(string? perspective, AiDocumentManager? documents, string? loadedScenario, IAssetCatalog catalog)
    {
        if (KindOf(perspective) is not { } kind) return default;
        if (kind != AssetKind.Scenario) return new CurrentPickerAsset(kind, DocumentOf(kind, documents)?.Asset);
        if (string.IsNullOrEmpty(loadedScenario)) return new CurrentPickerAsset(kind, null);
        foreach (var asset in catalog.All)
            if (asset.Kind == AssetKind.Scenario && string.Equals(asset.Name, loadedScenario, StringComparison.Ordinal))
                return new CurrentPickerAsset(kind, asset);
        return new CurrentPickerAsset(kind, null);
    }
}
