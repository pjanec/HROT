using System.Collections.Concurrent;
using System.Collections.Generic;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐⭐ <c>CE-11133</c> rule 2 (asked by unreal-ig, 📄 NOTE_UiIntegration_To_Backend_Frame_Interiors_And_Aboard_For_The_IG.md; design
    /// docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.8a) — the LAYOUT of a moving building as a client builds it: the template's walls, floors,
    /// stairs and ladders as <see cref="BuildingRecord"/>s in the VEHICLE'S OWN FRAME (x forward, its origin), every piece included, each marked <c>Merged</c> when it IS the
    /// vehicle's hull (the template's <c>"merged"</c> / <c>"floorMerged"</c> / <c>"roofMerged"</c>: the vehicle's model draws it, a client must not). The ONE walker
    /// (<see cref="BuildingRecords"/>) over the template's local world (<see cref="FramePieces"/>) — never a second expansion. A pure function of the TYPE: the same result
    /// on every call and node, computed ONCE per template (frames are rigid) — a client publishes it per vehicle TYPE; what differs per vehicle (its door states, its
    /// riders) is the live state (<c>frame/&lt;id&gt;/&lt;DoorIndex&gt;</c> doors, <c>Aboard</c>). ⛔ Load-time only: it allocates on the first ask (R-2084).
    /// </summary>
    public static class FrameLayouts
    {
        private static readonly ConcurrentDictionary<FramePieces, IReadOnlyList<BuildingRecord>> Cache = new();

        /// <summary>The layout of <paramref name="pieces"/>' template (one record: the template is one building).</summary>
        public static IReadOnlyList<BuildingRecord> RecordsOf(FramePieces pieces)
            => Cache.GetOrAdd(pieces, p => new[] { BuildingRecords.Of(p.Local, p.Building) });

        /// <summary>The layout of template <paramref name="template"/> as <paramref name="assets"/> define it.</summary>
        public static IReadOnlyList<BuildingRecord> RecordsOf(TerrainAssets assets, string template) => RecordsOf(FramePieces.Of(assets, template));

        /// <summary>The layout a vehicle TYPE carries (its <see cref="DeckLayoutDto"/>), or empty when the type carries none.</summary>
        public static IReadOnlyList<BuildingRecord> RecordsOf(Fdp.Interfaces.ITkbDatabase tkb, TerrainAssets assets, long tkbType)
            => tkb.TryGetByType(tkbType, out var t) && t?.GetDescriptor<DeckLayoutDto>() is { Template: { Length: > 0 } template }
                ? RecordsOf(assets, template) : System.Array.Empty<BuildingRecord>();
    }
}
