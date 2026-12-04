using System.Collections.Generic;
using Fdp.Toolkit.Tkb.Attributes;

namespace Fdp.Toolkit.Tkb.Domain
{
    /// <summary>
    /// ⭐ CE-2503 (docs/designs/malfunctions/DESIGN_Malfunctions.md §4, M-5) — <c>Gen.Malfunctions</c>: the malfunctions a TYPE has. Only a DEVICE type or a BRAIN-hosted type may
    /// carry it (the load refuses any other); every kind is LISTED (no generic switch); a scenario may narrow these numbers, never widen them.
    /// </summary>
    [TkbDescriptor("Gen.Malfunctions")]
    public record MalfunctionsDto
    {
        public List<MalfunctionSupportDto> Kinds { get; init; } = new();
    }

    /// <summary>One kind a type has, with its per-type numbers (§4). <see cref="DurationMax"/> 0 = until something ends it.</summary>
    public record MalfunctionSupportDto
    {
        /// <summary>The kind's name, e.g. <c>drone.gps-loss</c> — a kind some code registered (<c>MalfunctionKinds</c>).</summary>
        public string Kind { get; init; } = "";
        public float SeverityMin { get; init; } = 1f;
        public float SeverityMax { get; init; } = 1f;
        public float DurationMin { get; init; }
        public float DurationMax { get; init; }
        /// <summary>The outcome that is the standard when the trainee ENDS it (<c>Cleared</c> / <c>Isolated</c>); empty = judged by reaction, or not judged.</summary>
        public string Expected { get; init; } = "";
        public float WithinSeconds { get; init; }
        public string Label { get; init; } = "";
    }
}
