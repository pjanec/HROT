using System;
using System.Numerics;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>⭐ <c>CE-13406</c> (docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §11, PB-3; PL-1 "one vocabulary") — the kind of an activity spot: SumoSharp's
    /// <c>PedPoiKind</c> names in its order, with HROT's refinements APPENDED.</summary>
    public enum SpotKind
    {
        BuildingEntrance,
        Venue,
        DwellSpot,
        TransitStop,
        ParkingAccess,
        ParkingLot,
        Park,
        /// <summary>A bench: a <c>DwellSpot</c> tagged <c>amenity=bench</c>.</summary>
        Bench,
    }

    /// <summary>⭐ <c>CE-13406</c> — what a terrain point of interest is.</summary>
    public static class ActivitySpots
    {
        private const string BenchTag = "amenity=bench";

        /// <summary>Its <see cref="SpotKind"/>; null when its kind is not one (a helipad).</summary>
        public static SpotKind? KindOf(TerrainPoi poi)
        {
            if (!Enum.TryParse<SpotKind>(poi.Kind, out var kind)) return null;
            return kind == SpotKind.DwellSpot && poi.Tag == BenchTag ? SpotKind.Bench : kind;
        }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13406</c> (PB-3) — THE one rule for where people sit on a bench, shared by the seat search, the 3-D map and (by the same numbers) the image
    /// generator: places <see cref="SpacingM"/> apart along the bench, centred on its point; the FRONT point <see cref="FrontM"/> ahead of each is where a person
    /// stands to sit down. A bench whose <see cref="TerrainPoi.Facing"/> is not given has no places.
    /// </summary>
    public static class BenchSeats
    {
        public const float SpacingM = 0.6f, FrontM = 0.7f;
        public const int DefaultCapacity = 3;

        /// <summary>How many places it has: 0 when it is not a bench, or it does not say which way it faces.</summary>
        public static int Count(TerrainPoi poi)
            => ActivitySpots.KindOf(poi) != SpotKind.Bench || poi.Facing is not { } f || f.LengthSquared() < 1e-6f ? 0 : Math.Max(0, poi.Capacity ?? DefaultCapacity);

        /// <summary>The <paramref name="index"/>-th place (0 … <see cref="Count"/> − 1).</summary>
        public static Vector2 Place(TerrainPoi poi, int index)
        {
            var facing = Vector2.Normalize(poi.Facing!.Value);
            var along = new Vector2(-facing.Y, facing.X);
            return poi.At + along * ((index - (Count(poi) - 1) * 0.5f) * SpacingM);
        }

        /// <summary>Where a person stands before sitting down on that place.</summary>
        public static Vector2 Front(TerrainPoi poi, int index) => Place(poi, index) + Vector2.Normalize(poi.Facing!.Value) * FrontM;
    }
}
