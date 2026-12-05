using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;

namespace Fdp.Toolkit.Navigation
{
    /// <summary>
    /// ⭐⭐ <c>CE-6512</c> (docs/designs/training/DESIGN_Training_Data_And_Rules.md §48 LR-1) — a BRAIN's ask to PUT a live body at <see cref="Pos"/> facing <see cref="Yaw"/>: the lane reset between two
    /// training courses. The position is the MUSCLE's (<c>SimTransform</c>), so the brain cannot write it — it writes this REQUEST and the owner applies it
    /// (<c>CarKinem.Systems.PlaceRequestSystem</c>), exactly as <see cref="ManualDrive"/> carries an operator's axes. Applied ONCE per <see cref="Seq"/> (a newer value wins); a repeated sample does nothing.
    /// Unmanaged, recorded; Brain group, replicated (<c>dtPlaceRequest</c>).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.PlaceRequest)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct PlaceRequest
    {
        /// <summary>Where the body is put (world m; Z = the ground there).</summary>
        public WorldPoint Pos;

        /// <summary>The facing: the ABSOLUTE world yaw (radians, X-forward, Z-up) — as <see cref="ManualDrive.Yaw"/>.</summary>
        public float Yaw;

        /// <summary>The request's number: the node that moves the body applies a request whose <c>Seq</c> it has not applied yet. The writer takes the next one.</summary>
        public uint Seq;
    }
}
