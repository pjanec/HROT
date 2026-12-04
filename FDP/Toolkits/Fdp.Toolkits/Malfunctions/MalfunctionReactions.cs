using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Fdp.Core;

namespace Fdp.Toolkit.Malfunctions
{
    /// <summary>⭐ CE-2510 — a reaction's verdict: still being judged, met (within the standard), missed (late, never, the run ended first, or the instructor repaired it first).</summary>
    public enum ReactionVerdict : byte { Pending = 0, Met = 1, Missed = 2 }

    /// <summary>
    /// ⭐ CE-2510 (docs/designs/training/DESIGN_Drone_Operator_Training.md §13.4; DESIGN_Malfunctions.md §3a, M-8) — how the trainee REACTED to ONE malfunction row (by its <see cref="RowId"/>):
    /// the verdict, when he reacted and how long after the clock started. ⭐ AS BUILT (40 B — the design's 16 B row could not hold the judge's own state): the clock's start
    /// (<see cref="Since"/>: the fault's start, or — link loss, gust — its end), the standard (<see cref="Within"/>), and what the rule compares against (<see cref="AnchorSeq"/> the
    /// command the drone last acted on, <see cref="AnchorX"/> / <see cref="AnchorY"/> where a gust found it). Written ONLY by the judge, in the entity's own tick.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct MalfunctionReaction
    {
        public ushort RowId;
        /// <summary>A <see cref="ReactionVerdict"/> as a byte (0 pending · 1 met · 2 missed) — what a check compares.</summary>
        public byte Met;
        public byte Reserved;
        /// <summary>Seconds from <see cref="Since"/> to the reaction (0 before one).</summary>
        public float Seconds;
        /// <summary>Sim time of the reaction (0: none yet).</summary>
        public double ReactedAt;
        /// <summary>Sim time the clock started (0: not yet — it starts when the fault ENDS for link loss and gust).</summary>
        public double Since;
        public uint AnchorSeq;
        public float AnchorX, AnchorY;
        /// <summary>The standard (s).</summary>
        public float Within;

        public readonly ReactionVerdict Verdict => (ReactionVerdict)Met;
    }

    [InlineArray(MalfunctionReactions.Capacity)]
    [System.Text.Json.Serialization.JsonConverter(typeof(MalfunctionReactionArrayJsonConverter))]
    public struct MalfunctionReactionArray { private MalfunctionReaction _element; }

    /// <summary>
    /// ⭐⭐ CE-2510 — the trainee's REACTIONS to an entity's malfunctions (M-8: what happened is <see cref="Malfunctions"/>, how he reacted is this). Present from CREATION on a type
    /// whose kinds a domain judges (<see cref="MalfunctionCatalog"/>, a <c>drone.*</c> kind), written ONLY by that domain's judge in the entity's own tick (<c>DroneReactions</c>),
    /// read by the measure (<c>MalfunctionReaction</c>, a declared tick-start read) and the debrief's cards. Unmanaged (320 B), recorded, the brain group, topic
    /// <c>dtMalfunctionReactions</c> 262.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.MalfunctionReactions)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct MalfunctionReactions
    {
        public const int Capacity = 8;
        public MalfunctionReactionArray Rows;

        /// <summary>The slot judging <paramref name="rowId"/>, or −1.</summary>
        public readonly int IndexOf(ushort rowId)
        {
            for (int i = 0; i < Capacity; i++) if (Rows[i].RowId == rowId) return i;
            return -1;
        }

        /// <summary>(met, judged): rows with a verdict or still pending — a pending one counts as judged and not met (a run that ended first is not met).</summary>
        public readonly (int Met, int Judged) Tally()
        {
            int met = 0, n = 0;
            for (int i = 0; i < Capacity; i++)
            {
                if (Rows[i].RowId == 0) continue;
                n++;
                if (Rows[i].Met == (byte)ReactionVerdict.Met) met++;
            }
            return (met, n);
        }
    }

    /// <summary>⭐ CE-2510 — <see cref="MalfunctionReactionArray"/> as a JSON array (a bare <c>[InlineArray]</c> serialises as <c>{}</c>), so a check reads <c>MalfunctionReactions.Rows.*.Met</c>.</summary>
    public sealed class MalfunctionReactionArrayJsonConverter : System.Text.Json.Serialization.JsonConverter<MalfunctionReactionArray>
    {
        public override MalfunctionReactionArray Read(ref System.Text.Json.Utf8JsonReader reader, Type typeToConvert, System.Text.Json.JsonSerializerOptions options)
        {
            var a = default(MalfunctionReactionArray);
            var rows = System.Text.Json.JsonSerializer.Deserialize<MalfunctionReaction[]>(ref reader, options) ?? Array.Empty<MalfunctionReaction>();
            for (int i = 0; i < rows.Length && i < MalfunctionReactions.Capacity; i++) a[i] = rows[i];
            return a;
        }

        public override void Write(System.Text.Json.Utf8JsonWriter writer, MalfunctionReactionArray value, System.Text.Json.JsonSerializerOptions options)
        {
            writer.WriteStartArray();
            for (int i = 0; i < MalfunctionReactions.Capacity; i++) System.Text.Json.JsonSerializer.Serialize(writer, value[i], options);
            writer.WriteEndArray();
        }
    }
}
