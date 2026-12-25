using System.Diagnostics;
using System.Threading;

namespace Fdp.Core
{
    /// <summary>
    /// ⭐ <c>CE-5103</c> — when the LAST world-boundary load of this process started, and how much of the time since was a terrain import. The load chain calls
    /// <see cref="Start"/>; the import adds itself (<see cref="AddImport"/>). A scenario's load row times the LOAD from here, not the host's boot, and never the import
    /// (R-5079). Process-wide: one world is loaded at a time.
    /// </summary>
    public static class LoadClock
    {
        private static long _startedAt, _importTicks;

        public static void Start()
        {
            Interlocked.Exchange(ref _importTicks, 0);
            Interlocked.Exchange(ref _startedAt, Stopwatch.GetTimestamp());
        }

        /// <summary>A terrain import of <paramref name="ticks"/> (<see cref="Stopwatch"/> ticks) ran; counted when it ran after the load started.</summary>
        public static void AddImport(long ticks) => Interlocked.Add(ref _importTicks, ticks);

        /// <summary>Seconds since the last boundary load started, or null when this process has started none.</summary>
        public static double? SecondsSinceStart
        {
            get
            {
                long at = Interlocked.Read(ref _startedAt);
                return at == 0 ? null : Stopwatch.GetElapsedTime(at).TotalSeconds;
            }
        }

        public static double ImportSecondsSinceStart => Interlocked.Read(ref _importTicks) / (double)Stopwatch.Frequency;
    }
}
