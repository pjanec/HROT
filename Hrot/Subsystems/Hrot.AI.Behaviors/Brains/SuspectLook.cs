using System;
using System.Collections.Generic;
using Fdp.Core;
using Hrot.Core.Tkb;
using Hrot.Look.People;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-13396</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md, E18) — WHAT A WITNESS CAN SAY of a man: sex, age, his top and its plain colour, what is on his head. One number, 0 = nothing.
    /// Two men may share it. ⭐ From <see cref="PersonLook"/>, the same clothes every viewer draws; a pure function of his id, type and side at first sight, so it is remembered per thread.
    /// </summary>
    public static class SuspectLook
    {
        public enum PlainColour : byte { Black, Grey, White, Red, Brown, Yellow, Green, Blue, Purple, Pink }

        [ThreadStatic] private static Dictionary<ulong, uint>? t_looks;
        [ThreadStatic] private static EntityRepository? t_looksFor;

        /// <summary>The description of <paramref name="man"/>, 0 when he is no person (or nothing is known of his type).</summary>
        public static uint Of(EntityRepository world, Entity man)
        {
            if (man.IsNull || !world.IsAlive(man) || !world.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>()) return 0;
            if (!ReferenceEquals(t_looksFor, world) || t_looks == null) { t_looks = new Dictionary<ulong, uint>(); t_looksFor = world; }
            if (t_looks.TryGetValue(man.PackedValue, out uint known)) return known;
            uint look = Compute(world, man);
            t_looks[man.PackedValue] = look;
            return look;
        }

        private static uint Compute(EntityRepository world, Entity man)
        {
            var tkb = world.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>();
            if (PersonLook.Of(world, man, tkb) is not { } a) return 0;
            var o = a.Outfit;
            return Pack(o.Woman, o.Child, o.Suit, o.TopKind, PlainOf(o.Top.R, o.Top.G, o.Top.B), o.HeadKind);
        }

        public static uint Pack(bool woman, bool child, bool suit, OutfitTop top, PlainColour colour, OutfitHead head)
            => 1u | (woman ? 2u : 0u) | (child ? 4u : 0u) | (suit ? 8u : 0u) | ((uint)top & 15u) << 4 | (uint)colour << 8 | ((uint)head & 15u) << 12;

        /// <summary>The plain word for a colour: what somebody would say on the phone.</summary>
        public static PlainColour PlainOf(byte r, byte g, byte b)
        {
            int max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), span = max - min;
            if (max < 60) return PlainColour.Black;
            if (span < 28) return max > 190 ? PlainColour.White : PlainColour.Grey;
            float hue = max == r ? (g - b) / (float)span : max == g ? 2f + (b - r) / (float)span : 4f + (r - g) / (float)span;
            hue = hue * 60f + (hue < 0f ? 360f : 0f);
            if (hue < 18f || hue >= 345f) return max > 200 && min > 120 ? PlainColour.Pink : PlainColour.Red;
            if (hue < 45f) return PlainColour.Brown;
            if (hue < 70f) return PlainColour.Yellow;
            if (hue < 170f) return PlainColour.Green;
            if (hue < 255f) return PlainColour.Blue;
            return hue < 300f ? PlainColour.Purple : PlainColour.Pink;
        }

        /// <summary>In words, for a log or a panel.</summary>
        public static string Words(uint look)
        {
            if (look == 0) return "nobody could say";
            string who = (look & 4u) != 0 ? "a child" : (look & 2u) != 0 ? "a woman" : "a man";
            var head = (OutfitHead)(look >> 12 & 15u);
            return $"{who}, {((PlainColour)(look >> 8 & 15u)).ToString().ToLowerInvariant()} {((look & 8u) != 0 ? "suit" : ((OutfitTop)(look >> 4 & 15u)).ToString().ToLowerInvariant())}"
                 + (head == OutfitHead.None ? "" : $", {head.ToString().ToLowerInvariant()}");
        }
    }
}
