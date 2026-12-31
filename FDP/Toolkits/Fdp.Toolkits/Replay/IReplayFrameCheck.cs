using Fdp.Core;

namespace Fdp.Toolkit.Replay
{
    /// <summary>
    /// ⭐ <c>CE-3935</c> — a check run on EVERY recorded frame a replay applies. 📐 The replay ticks at its own rate and applies every frame due
    /// at its clock — several in one tick when the recording is denser (a headless live run records ~156 frames / s) or the replay runs faster
    /// than 1× — so a check run once per tick saw only the last of them: a data breakpoint whose condition held for one frame in between never
    /// fired. ⇒ <see cref="PlaybackTickSystem"/> calls this around each frame it steps; a hit stops the stepping on that frame.
    /// </summary>
    public interface IReplayFrameCheck
    {
        /// <summary>Whether a check is armed at all — when not, the playback steps as before (cheap).</summary>
        bool Armed { get; }

        /// <summary>Before a frame is applied: remember what a "changed" condition compares with.</summary>
        void BeforeFrame(EntityRepository world);

        /// <summary>After a frame is applied: <see langword="true"/> = it hit — stop on this frame.</summary>
        bool AfterFrame(EntityRepository world);
    }
}
