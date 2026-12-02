using System.Collections.Generic;
using System.ComponentModel;
using Fdp.Toolkit.Tkb.Attributes;
using StructEdit.Core.Attributes;

namespace Fdp.Toolkit.Tkb.Domain
{
    /// <summary>The shape of a <see cref="ScoringZoneDto"/> on the face plane.</summary>
    public enum ZoneShape
    {
        /// <summary>A circle: <see cref="ScoringZoneDto.SizeX"/> is its radius.</summary>
        Circle,
        /// <summary>An axis-aligned ellipse: <see cref="ScoringZoneDto.SizeX"/> / <see cref="ScoringZoneDto.SizeY"/> are its half-axes.</summary>
        Ellipse,
        /// <summary>An axis-aligned rectangle: <see cref="ScoringZoneDto.SizeX"/> / <see cref="ScoringZoneDto.SizeY"/> are its half-width / half-height.</summary>
        Rect,
        /// <summary>A polygon: <see cref="ScoringZoneDto.Points"/> (x, y pairs, about the zone's centre).</summary>
        Polygon,
    }

    /// <summary>⭐ B-2 (CE-4798; DESIGN_Marksmanship_Training §15) — one scoring zone of a <see cref="ScoringFaceDto"/>, in the face's own plane (x = right as the shooter facing it sees, y = up, metres, from the face centre).</summary>
    public record ScoringZoneDto
    {
        [Description("The zone's name (the shot row's `zone`).")]
        public string Name { get; init; } = "";

        public ZoneShape Shape { get; init; }

        [EditUnit("m")] public float CentreX { get; init; }
        [EditUnit("m")] public float CentreY { get; init; }

        [EditUnit("m")]
        [Description("Circle: the radius. Ellipse: the x half-axis. Rect: the half-width.")]
        public float SizeX { get; init; }

        [EditUnit("m")]
        [Description("Ellipse: the y half-axis. Rect: the half-height. (Circle: unused.)")]
        public float SizeY { get; init; }

        [Description("Polygon: the corners as x, y, x, y … (metres, about the zone's centre).")]
        public List<float> Points { get; init; } = new();

        [Description("What a round in the zone scores (a no-shoot zone: -1).")]
        public int Score { get; init; }

        [Description("A zone that must be hit: on a NoShoot face it is the one that must stay at 0 hits.")]
        public bool Required { get; init; }
    }

    /// <summary>
    /// ⭐ B-2 (CE-4798; docs/designs/training/DESIGN_Marksmanship_Training.md §15) — a prop type that is a SCORING FACE: a plane <see cref="Depth"/> behind the front of the prop's body
    /// (its local +X at <c>BodyGeometry.Length / 2</c>), <see cref="FaceCentreZ"/> up, <see cref="Width"/> × <see cref="Height"/>, carrying <see cref="Zones"/> (inner first; the first that the bullet's EDGE
    /// touches scores). Read by <c>TargetScoring</c>, the ONE rule; <see cref="ArcheryTargetDto"/> survives as the authored shorthand that becomes ten circles.
    /// </summary>
    [TkbDescriptor("Body.ScoringFace")]
    public record ScoringFaceDto
    {
        [EditUnit("m")] [Description("The face centre, metres above the prop's ground point.")]
        public float FaceCentreZ { get; init; } = 1.0f;

        [EditUnit("m")] public float Width { get; init; } = 1.0f;
        [EditUnit("m")] public float Height { get; init; } = 1.0f;

        [EditUnit("m")] [Description("How far behind the front of the prop's body the face lies.")]
        public float Depth { get; init; }

        [Description("A no-shoot face: every zone scores against the shooter (-1) and is Required (0 hits).")]
        public bool NoShoot { get; init; }

        [Description("The zones, inner first: the first one the bullet touches wins.")]
        public List<ScoringZoneDto> Zones { get; init; } = new();
    }
}
