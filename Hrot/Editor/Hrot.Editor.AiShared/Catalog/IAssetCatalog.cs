namespace Hrot.Editor.AiShared.Catalog;

public interface IAssetCatalog
{
    IReadOnlyList<IEditableAsset> All { get; }
    IEditableAsset? FindByAssetId(Guid assetId);
    IEditableAsset? FindByName(string name);
    IReadOnlyList<IEditableAsset> WhereDependsOn(Guid assetId);
    event Action<AssetKind>? Changed;

    /// <summary>⭐ CE-15026 — re-reads the lists of <paramref name="kind"/> whose source changes behind the catalog's back (the scenarios folder); nothing changed ⇒ nothing happens.</summary>
    void Refresh(AssetKind kind) { }
}
