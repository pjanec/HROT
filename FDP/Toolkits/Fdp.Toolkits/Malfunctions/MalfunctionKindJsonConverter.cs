using System;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Fdp.Toolkit.Malfunctions
{
    /// <summary>
    /// ⭐ CE-2504 (DESIGN_Malfunctions.md §8b) — a stored kind (<c>BehaviorHash.FromName</c>) is written as its NAME (<c>"device.video-loss"</c>) wherever the JSON form is read by
    /// people or checks: the entity dump, a scenario check's <c>where</c>. A kind no code registered here is written as its number. Reads either form back (a name is hashed;
    /// 0 / "" = no kind). ⭐ Only the JSON form: the recorder copies the component as bytes, untouched.
    /// </summary>
    public sealed class MalfunctionKindJsonConverter : JsonConverter<int>
    {
        public override int Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Number) return reader.GetInt32();
            string? s = reader.GetString();
            if (string.IsNullOrEmpty(s)) return 0;
            return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) ? n : MalfunctionKinds.HashOf(s);
        }

        public override void Write(Utf8JsonWriter writer, int value, JsonSerializerOptions options)
        {
            if (value != 0 && MalfunctionKinds.TryGet(value, out var k)) writer.WriteStringValue(k.Name);
            else writer.WriteNumberValue(value);
        }
    }
}

namespace Fdp.Toolkit.Malfunctions
{
    /// <summary>
    /// ⭐ CE-2504 (§8b) — <see cref="MalfunctionRowArray"/> as a JSON ARRAY of its <see cref="Malfunctions.Capacity"/> rows (an empty row has <c>Kind</c> 0), so the dump shows them and
    /// a check reads <c>Malfunctions.Rows.*.State</c> with a <c>where</c> on the kind. ⚠ A bare <c>[InlineArray]</c> has no public field: without this it serialises as <c>{}</c>.
    /// </summary>
    public sealed class MalfunctionRowArrayJsonConverter : System.Text.Json.Serialization.JsonConverter<MalfunctionRowArray>
    {
        public override MalfunctionRowArray Read(ref System.Text.Json.Utf8JsonReader reader, Type typeToConvert, System.Text.Json.JsonSerializerOptions options)
        {
            var a = default(MalfunctionRowArray);
            var rows = System.Text.Json.JsonSerializer.Deserialize<MalfunctionRow[]>(ref reader, options) ?? Array.Empty<MalfunctionRow>();
            for (int i = 0; i < rows.Length && i < Malfunctions.Capacity; i++) a[i] = rows[i];
            return a;
        }

        public override void Write(System.Text.Json.Utf8JsonWriter writer, MalfunctionRowArray value, System.Text.Json.JsonSerializerOptions options)
        {
            writer.WriteStartArray();
            for (int i = 0; i < Malfunctions.Capacity; i++) System.Text.Json.JsonSerializer.Serialize(writer, value[i], options);
            writer.WriteEndArray();
        }
    }

    /// <summary>⭐ CE-2504 — <see cref="MalfunctionRequestRing"/> as a JSON array of its <see cref="MalfunctionControl.RingSize"/> requests (the dump of the request slot).</summary>
    public sealed class MalfunctionRequestRingJsonConverter : System.Text.Json.Serialization.JsonConverter<MalfunctionRequestRing>
    {
        public override MalfunctionRequestRing Read(ref System.Text.Json.Utf8JsonReader reader, Type typeToConvert, System.Text.Json.JsonSerializerOptions options)
        {
            var a = default(MalfunctionRequestRing);
            var rows = System.Text.Json.JsonSerializer.Deserialize<MalfunctionRequest[]>(ref reader, options) ?? Array.Empty<MalfunctionRequest>();
            for (int i = 0; i < rows.Length && i < MalfunctionControl.RingSize; i++) a[i] = rows[i];
            return a;
        }

        public override void Write(System.Text.Json.Utf8JsonWriter writer, MalfunctionRequestRing value, System.Text.Json.JsonSerializerOptions options)
        {
            writer.WriteStartArray();
            for (int i = 0; i < MalfunctionControl.RingSize; i++) System.Text.Json.JsonSerializer.Serialize(writer, value[i], options);
            writer.WriteEndArray();
        }
    }
}
