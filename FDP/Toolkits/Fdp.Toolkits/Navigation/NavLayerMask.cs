using System;

namespace Fdp.Toolkit.Navigation
{
    /// <summary>
    /// Bit-flag enum identifying which agent-traversal layers are active.
    /// Used by <see cref="Fake.FakeNavLayer.Layer"/> and navmesh layer-mask queries.
    /// </summary>
    [Flags]
    public enum NavLayerMask : uint
    {
        None     = 0u,
        Infantry = 1u,
        Vehicle  = 2u,
        Naval    = 4u,
        Air      = 8u,
        /// <summary>⭐ <c>CE-13128</c> (SR-6, DESIGN_Water_And_Boats §9g NB-3) — the SHIPS' layer: water at least <see cref="NavalClasses.ShipDraughtM"/> deep, kept
        /// clear of the bank by half a ship's beam; <see cref="Naval"/> is the small craft's. Bits 5…7 stay free for layers (8 and up are modifier bits).</summary>
        Ship     = 16u,
        // ⭐ Every DEFINED layer — not 0xFFFFFFFF: an IDL enumerator must fit a signed 32-bit value, and Cyclone DDS 11's idlc rejects
        //   @value(4294967295) (CycloneDDS.NET 0.4 fails the build). Only compared by identity (FakeNavmeshProvider), never masked.
        All      = Infantry | Vehicle | Naval | Air | Ship,
    }
}
