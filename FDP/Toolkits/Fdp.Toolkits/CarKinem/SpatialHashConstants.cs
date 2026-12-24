namespace CarKinem.Spatial
{
    /// <summary>
    /// Compile-time parameters for <see cref="Systems.SpatialHashSystem"/> and <see cref="SpatialHashGrid"/>.
    /// See CODE-STANDARDS.md §1 (No magic numbers in production code).
    /// </summary>
    public static class SpatialHashConstants
    {
        /// <summary>Grid cell count along X axis. Width × CellSizeMeters = X coverage.</summary>
        public const int GridWidth  = 300;
        /// <summary>Grid cell count along Y axis. Height × CellSizeMeters = Y coverage.</summary>
        public const int GridHeight = 300;
        /// <summary>
        /// ⭐ CE-5099 (R-5076, spike Z7) — the cells per side both spatial grids ALLOCATE (the collider and the perception grid): a terrain uses as
        /// many as it needs at <see cref="CellSizeMeters"/> and coarsens only past this (5 m up to ~10 km, ~20 m at 40 km). 16 MB per grid.
        /// </summary>
        public const int MaxGridSide = 2048;
        /// <summary>Cell edge length in meters.</summary>
        public const float CellSizeMeters = 5.0f;
        /// <summary>
        /// World-space X origin (bottom-left corner).
        /// Grid covers [OriginX, OriginX + GridWidth × CellSizeMeters] in X.
        /// Value: −GridWidth/2 × CellSizeMeters = −375 m, centring the grid on world origin.
        /// </summary>
        public const float OriginX = -750f;
        /// <summary>See <see cref="OriginX"/>. Grid covers [OriginY, OriginY + GridHeight × CellSizeMeters] in Y.</summary>
        public const float OriginY = -750f;
        /// <summary>Maximum entity capacity of the spatial hash (linked-list slot count).</summary>
        public const int MaxEntities = 100_000;

        /// <summary>⭐ CE-10006 (R-10029) — at most this many AIRCRAFT beyond the collider grid are still met by rounds (a show's jets,
        /// an A-10 striking from beyond the map edge); more are dropped as before (warned).</summary>
        public const int MaxAirOutside = 64;
    }
}
