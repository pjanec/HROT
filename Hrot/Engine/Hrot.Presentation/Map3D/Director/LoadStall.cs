using System;
using System.Globalization;

namespace Hrot.UI.Common.Map3D.Director
{
    /// <summary>
    /// ⭐ <c>CE-11023</c> — the ONE load-stall rule: a load fails only when nothing it reports (the cluster's load progress, the entity count, the 3-D map's build) has
    /// changed for <see cref="Seconds"/>. Used by the director's load and, through <see cref="LoadWait"/>, by every ready wait of the debug API and the cluster verify.
    /// Time is the caller's clock in seconds. Allocation-free.
    /// </summary>
    public sealed class LoadStall
    {
        public const double Seconds = 30d;

        private string? _progress;
        private int _count = int.MinValue;
        private bool _built;
        private double _at;

        /// <summary>A new load starts: the next report is its first.</summary>
        public void Reset() { _progress = null; _count = int.MinValue; _built = false; }

        /// <summary>The progress text last seen.</summary>
        public string? Seen => _progress;

        public bool Stalled(double now, string? progress, int count, bool built = true)
        {
            if (!string.Equals(progress, _progress, StringComparison.Ordinal) || count != _count || built != _built)
            {
                _progress = progress; _count = count; _built = built; _at = now;
                return false;
            }
            return now - _at > Seconds;
        }
    }

    /// <summary>
    /// ⭐ <c>CE-5135</c> — a ready wait that follows the load: it gives up when the load stalls (<see cref="LoadStall"/>) or after <see cref="CeilingSeconds"/>, never on a
    /// fixed time while the load advances. A host that reports nothing gives up after <see cref="LoadStall.Seconds"/>, as the old fixed wait did.
    /// </summary>
    public sealed class LoadWait
    {
        /// <summary>The most any load may take: a first-use import of a 40 km terrain runs ten minutes.</summary>
        public const double CeilingSeconds = 30d * 60d;

        private readonly LoadStall _stall = new();

        /// <summary><c>null</c> to go on waiting, else why to give up. <paramref name="elapsed"/> = seconds since the wait began.</summary>
        public string? GiveUp(double elapsed, string? progress, int count)
        {
            if (elapsed > CeilingSeconds)
                return string.Create(CultureInfo.InvariantCulture, $"the load is still not done after {CeilingSeconds / 60d:0} min{At()}");
            return _stall.Stalled(elapsed, progress, count)
                ? string.Create(CultureInfo.InvariantCulture, $"the load made no progress for {LoadStall.Seconds:0} s{At()}")
                : null;
        }

        private string At() => _stall.Seen is { Length: > 0 } s ? $" (at: {s})" : "";
    }
}
