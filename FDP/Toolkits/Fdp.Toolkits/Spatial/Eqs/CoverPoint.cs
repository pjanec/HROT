using System.Runtime.InteropServices;

namespace Fdp.Toolkit.Spatial.Eqs
{
    /// <summary>
    /// Represents a single static cover node in the environment.
    /// Strictly unmanaged (32 bytes) so the generator can use stackalloc.
    ///
    /// <para>Since the 3D Cognitive Spatial Awareness promotion (P3D-204) the node carries a
    /// world-space altitude (<see cref="PositionZ"/>, Sim Z-up) so cover under a bridge and on
    /// the deck above can be disambiguated.</para>
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CoverPoint
    {
        // World-space ground-plane coordinates.
        public float PositionX;
        public float PositionY;

        // World-space altitude (Sim Z-up). 3D Cognitive Spatial Awareness promotion (P3D-204).
        public float PositionZ;

        // Normalized direction this cover faces (direction of protection).
        public float DirectionX;
        public float DirectionY;

        // Pre-annotated quality multiplier (1.0 = concrete, 0.5 = wood).
        public float Quality;

        // 0 = Prone, 1 = Crouch, 2 = Stand.
        public byte StanceHeight;

        /// <summary>⭐ Stage 7a — what the point is for (<see cref="CoverKind"/>): cover, or a window to fire from. A former padding
        /// byte, so the struct stays 28 bytes. 📄 docs/DESIGN_Building_Interiors.md §3l C4.</summary>
        public CoverKind Kind;

        // Explicit padding to maintain 4-byte alignment
        // (6 floats = 24 + 1-byte stance + 1-byte kind + 2 bytes padding).
        private ushort _pad1;

        /// <summary>⭐ <c>CE-3627</c> (C9; 📄 docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.12) — the framed entity (its network id) this point rides on;
        /// 0 = the world. ⭐ Appended, so the struct is 32 bytes; nothing stores or sends it (it lives in the cover query's own buffers).</summary>
        public int FrameId;
    }

    /// <summary>⭐ Stage 7a — what a <see cref="CoverPoint"/> is for. 📄 docs/DESIGN_Building_Interiors.md §3l C4.</summary>
    public enum CoverKind : byte
    {
        /// <summary>Behind a wall, a low wall or a window's sill — hidden from the side it faces.</summary>
        Cover = 0,
        /// <summary>Inside a window, facing out — a position to fire from, at <see cref="CoverPoint.StanceHeight"/>.</summary>
        WindowFiring = 1,
        /// <summary>⭐ <c>CE-13010</c> (MF-1 B-3, FP-2) — a FIGHTING POSITION: the floor of a foxhole or a trench bay, facing its lip
        /// (<see cref="Fdp.Toolkit.Terrain.FightingPositions"/>) — where a man fights from in a hole. 📄 docs/designs/modern-front/DESIGN_Fighting_Position.md.</summary>
        FightingPosition = 2,
        /// <summary>⭐ <c>CE-13043</c> (Trench Fighting §9.1 TF-1′) — a trench's BEND, on its boards, one answer per leg leaving it (<see cref="Fdp.Toolkit.Terrain.TrenchSections"/>).
        /// Never stored in the cover database: the trench templates generate it (<see cref="TrenchPointsGenerator"/>).</summary>
        TrenchCorner = 3,
        /// <summary>⭐ <c>CE-13043</c> — where three or more trench legs meet (a T or a cross).</summary>
        TrenchJunction = 4,
        /// <summary>⭐ <c>CE-13043</c> — a trench's dead end (one leg).</summary>
        TrenchEnd = 5,
        /// <summary>⭐ <c>CE-13043</c> (TF-2′) — a bunker's door on a trench: its leg heads INTO the bunker (the file hands over to the room drill there).</summary>
        BunkerDoor = 6,
    }
}
