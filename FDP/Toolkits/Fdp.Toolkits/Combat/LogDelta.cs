namespace Fdp.Toolkit.Combat
{
    /// <summary>
    /// ⭐ CE-3518 (DESIGN_Threaded_Simulation_Presentation §13.2a) — what a side-table log hands the presentation world: the records that changed since
    /// the reader's last revision, as VALUE copies (the sim keeps writing its own), and the revision they bring the reader up to. Immutable once built;
    /// <c>Merge</c> on the presentation side upserts them by sequence number.
    /// </summary>
    public sealed class LogDelta<R>
    {
        public long UpTo { get; }
        public R[] Records { get; }
        public LogDelta(long upTo, R[] records) { UpTo = upTo; Records = records; }
    }
}
