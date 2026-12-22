using System.Runtime.InteropServices;
using Fdp.Core;

namespace Hrot.Map.Definitions.Tkb
{
    /// <summary>
    /// Runtime visual data applied to spawned entities from the TKB.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    [ComponentId(GlobalComponentIds.VisualData)]
    [DataPolicy(DataPolicy.NoScenario)]   // ⭐⭐ CE-168 (user 2026-12-21: "In scenario, we certainly doesn't want to save derived data"; R-136; DESIGN_Entity_State_Sourcing §3) —
                                          //   TKB-derived (symbol, model, colour — an authored colour is EntityAppearance): never saved, and ignored in an old file on load. Still recorded and snapshotted. ⛔ was: Default (CE-3299 D7)
    public struct VisualData
    {
        /// <summary>
        /// MIL-STD-2525 symbol code (e.g., "SFGPUCIZ-------").
        /// </summary>
        public FixedString32 SymbolCode;

        /// <summary>
        /// Path to 3D model file (relative to models directory).
        /// </summary>
        public FixedString64 ModelPath;

        /// <summary>
        /// Base color in hex format (#RRGGBB or #RRGGBBAA).
        /// </summary>
        public FixedString32 ColorHex;

        /// <summary>
        /// Optional explicit name of the 2-D map shape to render from the
        /// entity shape library.  When empty, the renderer selects a shape
        /// automatically based on <c>DISEntityType</c>.
        /// </summary>
        public FixedString32 MapShapeName;
    }
}
