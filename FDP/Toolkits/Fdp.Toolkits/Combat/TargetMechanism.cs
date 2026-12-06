using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Fdp.Core;

namespace Fdp.Toolkit.Combat
{
    /// <summary>The exposure times of a <see cref="TargetMechanism"/> (up to 8 seconds, from the mechanism's start).</summary>
    [InlineArray(TargetMechanism.MaxExposures)]
    public struct ExposureTimes
    {
        private float _element;
    }

    /// <summary>
    /// ⭐⭐ B-4 (CE-4802; docs/designs/training/DESIGN_Marksmanship_Training.md §17, B4-1) — a target's MECHANISM: authored on the target in the scenario (so it SAVES with it) and RECORDED (a review restores the pose state).
    /// <see cref="Kind"/> <see cref="PopUp"/>: up to <see cref="MaxExposures"/> exposures, exposure i rises at <c>Rise[i]</c> sim seconds after the mechanism's first tick and stays up <c>Hold[i]</c> s, or falls when a round strikes it
    /// (<see cref="FallsWhenHit"/>); a pop-up that is DOWN is hidden (<c>PhysicalPresence.IsHidden</c>: no round hits it, no AI sees it). Written by <c>TargetMechanismSystem</c>; the course (later) writes the same schedule fields.
    /// <para>Authored: <c>"TargetMechanism": {"Kind": 1, "FallsWhenHit": 1, "Count": 2, "Rise": [3, 10], "Hold": [5, 5]}</c>.</para>
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.TargetMechanism)]
    [DataPolicy(DataPolicy.Default)]
    public struct TargetMechanism
    {
        public const int MaxExposures = 8;
        public const byte Static = 0, PopUp = 1;
        public const byte NoReason = 0, DownByHit = 1, DownByTimeout = 2;

        /// <summary><see cref="Static"/> (never hidden by it) or <see cref="PopUp"/>.</summary>
        public byte Kind;
        /// <summary>1 = up (a PopUp that is 0 is hidden). Starts down.</summary>
        public byte Up;
        /// <summary>1 = a strike by any round brings it down.</summary>
        public byte FallsWhenHit;
        /// <summary>How many exposures are authored (≤ 8).</summary>
        public byte Count;
        /// <summary>Why it last went down: <see cref="DownByHit"/> or <see cref="DownByTimeout"/>.</summary>
        public byte DownReason;
        /// <summary>1 once the system has taken its time origin.</summary>
        public byte Armed;
        public byte Reserved1, Reserved2;
        /// <summary>Exposures begun so far (the next to rise is <c>Rise[Exposure]</c>; the current one's hold is <c>Hold[Exposure − 1]</c>).</summary>
        public uint Exposure;
        /// <summary>Sim time the current exposure rose.</summary>
        public double UpSince;
        /// <summary>Sim time of the mechanism's first tick: <c>Rise[i]</c> counts from here (the run's start).</summary>
        public double Origin;
        public ExposureTimes Rise;
        public ExposureTimes Hold;
        /// <summary>⭐ CE-3533 (§26 D-8) — sim time the current exposure went DOWN (0 while up / never down). A node that learns of a fire LATE (the brain on a split: the 81 fire can arrive after the 250
        /// fall its own round caused) judges "was the face up when he fired" from <c>UpSince</c> and this, never from the state it holds now.</summary>
        public double DownAt;
    }
}
