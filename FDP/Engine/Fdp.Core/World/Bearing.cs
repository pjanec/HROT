using System;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Fdp.Core
{
    /// <summary>
    /// ⭐⭐ A WORLD COMPASS BEARING — degrees, 0 = north, 90 = east, clockwise (the <see cref="WorldRotation"/> convention).
    /// 📄 <c>docs/DESIGN_Scenario_Rules.md</c> §9.8.10 SR-143.
    /// <para>
    /// The unit and the reference are in the TYPE, not in a name suffix: a tool draws it as an arrow at its owner, the relocation walker
    /// adds the heading difference. Four bytes, a plain number in JSON, implicit both ways with <see cref="float"/> so arithmetic and
    /// comparisons keep compiling. ⛔ A RELATIVE angle (steering, an offset, an arc's half-width, a body yaw) stays a <see cref="float"/> —
    /// it does not turn with a macro.
    /// </para>
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [JsonConverter(typeof(BearingJsonConverter))]
    [DebuggerDisplay("{ToString(),nq}")]
    public struct Bearing : IEquatable<Bearing>
    {
        /// <summary>Compass degrees (not necessarily normalised — <see cref="Normalized"/> is).</summary>
        public float Degrees;

        public Bearing(float degrees) => Degrees = degrees;

        public static implicit operator float(Bearing b) => b.Degrees;
        public static implicit operator Bearing(float degrees) => new(degrees);

        /// <summary>The same bearing in [0, 360).</summary>
        public readonly Bearing Normalized => new(((Degrees % 360f) + 360f) % 360f);

        /// <summary>The level world rotation facing this bearing.</summary>
        public readonly WorldRotation ToRotation() => WorldRotation.FromHeadingDeg(Degrees);

        public readonly bool Equals(Bearing other) => Degrees == other.Degrees;
        public override readonly bool Equals(object? obj) => obj is Bearing b && Equals(b);
        public override readonly int GetHashCode() => Degrees.GetHashCode();

        /// <summary><c>045.0°</c> — normalised, one decimal, invariant culture.</summary>
        public override readonly string ToString()
            => Normalized.Degrees.ToString("000.0", CultureInfo.InvariantCulture) + "°";
    }

    /// <summary>Which way a plain <see cref="float"/> heading field counts degrees.</summary>
    public enum HeadingSense : byte
    {
        /// <summary>A compass bearing: 0 = north, clockwise (the <see cref="Bearing"/> convention).</summary>
        Clockwise,
        /// <summary>Counted ANTICLOCKWISE from the recipe as drawn (<c>TerrainFeature.HeadingDeg</c>: the placed yaw − 90°).</summary>
        Anticlockwise,
    }

    /// <summary>
    /// ⭐ CE-4855 — marks a plain <see cref="float"/> member as a WORLD-FRAME heading in degrees, so the one walker (<c>EntityRefRemap</c>) finds it BY CONSTRUCTION and a paste / macro placement
    /// that turns the content turns it too (<see cref="HeadingSense.Anticlockwise"/>: by minus the turn). ⛔ For a field whose data type cannot change (a recorded component's layout); a new field should be a <see cref="Bearing"/>.
    /// A RELATIVE angle (steering, an offset) is never marked.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, Inherited = true)]
    public sealed class HeadingDegreesAttribute : Attribute
    {
        public HeadingSense Sense { get; }
        public HeadingDegreesAttribute(HeadingSense sense = HeadingSense.Clockwise) => Sense = sense;
    }

    /// <summary>
    /// ⭐ CE-4855 — marks a list of <c>Vector2</c> as OFFSETS from the owning entity's position, in WORLD axes (not turned by the entity's rotation: <c>EditablePolyline.Points</c>, the vertices of a line / area).
    /// The one walker finds it by construction; a placement that turns the content turns each offset about the entity's origin (no translation — the entity's own position moves separately).
    /// </summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, Inherited = true)]
    public sealed class RelativeOffsetsAttribute : Attribute { }

    /// <summary><see cref="Bearing"/> as the bare number of degrees, exactly as the <see cref="float"/> field it replaces.</summary>
    public sealed class BearingJsonConverter : JsonConverter<Bearing>
    {
        public override Bearing Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            => JsonSerializer.Deserialize<float>(ref reader, options);

        public override void Write(Utf8JsonWriter writer, Bearing value, JsonSerializerOptions options)
            => JsonSerializer.Serialize(writer, value.Degrees, options);
    }
}
