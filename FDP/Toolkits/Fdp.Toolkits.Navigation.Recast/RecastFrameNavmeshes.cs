using System.Collections.Generic;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Navigation.Recast
{
    /// <summary>
    /// ⭐⭐ <c>CE-3620</c> (E2; 📄 docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.4b) — the navmesh of each moving building's TEMPLATE, baked
    /// from <see cref="FramePieces.NavWorld"/> (the template on a scratch world sized to it: 📐 ~0.2 s for `house-2f`) on the FIRST ask and kept for the process.
    /// ⭐ The bake runs SYNCHRONOUSLY inside the asking solver (a background module): a bake landing on its own task would make the path depend on the wall clock
    /// (the determinism rule), so the first request aboard a template waits for it once. A template with no walkable floor answers null (the straight walk).
    /// </summary>
    public sealed class RecastFrameNavmeshes : IFrameNavmeshes
    {
        private readonly Dictionary<FramePieces, INavmeshProvider?> _baked = new(ReferenceEqualityComparer.Instance);
        private readonly object _lock = new();

        /// <summary>The layers baked (default: men).</summary>
        public NavLayerMask Layers { get; init; } = NavLayerMask.Infantry;

        /// <summary>Templates baked so far (diagnostics, tests).</summary>
        public int Bakes { get; private set; }

        public INavmeshProvider? For(FramePieces pieces)
        {
            lock (_lock)
            {
                if (_baked.TryGetValue(pieces, out var mesh)) return mesh;
                mesh = new RecastNavmeshFactory { Layers = Layers, TileCache = null }.Build(pieces.NavWorld);
                _baked[pieces] = mesh;
                Bakes++;
                return mesh;
            }
        }
    }
}
