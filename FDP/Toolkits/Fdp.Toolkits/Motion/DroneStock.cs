using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Tkb.Attributes;

namespace Fdp.Toolkit.Tkb.Domain
{
    /// <summary>
    /// ⭐ <c>CE-13088</c> (📄 docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §14.10 DW-27; 🔒 user `2026-12-20`: <i>"the drones are expendables like ammo … just say how
    /// many drones of what types are available at the operator post or at launch platform"</i>) — a drone HQ / launcher type's STOCK: drone type ⇒ count (⭐ <c>CE-13109</c>:
    /// and a ship's boats — any TKB type ⇒ count, one stock for every carrier, B6). The live count is
    /// <see cref="Fdp.Toolkit.Motion.DroneStock"/> on the entity (a scenario may author it instead). At most <see cref="Fdp.Toolkit.Motion.DroneStock.Slots"/> drone types.
    /// </summary>
    [TkbDescriptor("Gen.DroneStock")]
    public record DroneStockDto
    {
        public List<DroneStockEntryDto> Entries { get; init; } = new();
    }

    /// <summary>One drone type and how many of it.</summary>
    public record DroneStockEntryDto
    {
        /// <summary>The drone's TKB type (e.g. 403 FPV, 407 recon, 408 bomber).</summary>
        public long Type { get; init; }
        public int Count { get; init; }
    }
}

namespace Fdp.Toolkit.Motion
{
    /// <summary>
    /// ⭐⭐ <c>CE-13088</c> (§14.10 DW-27) — a drone HQ's LIVE stock: up to <see cref="Slots"/> drone types and their counts. Falls when a strike group is created
    /// (<c>DroneStrikeGroups.Request</c>), rises when an unused drone lands back at the HQ. Unmanaged, recorded, the Brain group (dtDroneStock 274) — the HQ's brain is its one
    /// writer. ⛔ Never per-drone entities authored in a scenario: the counts are the scenario's.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [DataPolicy(DataPolicy.Default)]   // world state: recorded, saved (the counts are the scenario's — its design, CE-13088) — K-11
    [ComponentId(GlobalComponentIds.DroneStock)]
    public struct DroneStock
    {
        /// <summary>⭐ <c>CE-13109</c> (Water &amp; Boats §10.9 B6, R-4428) — 8: a ship's stock holds its boats too (a boat type is any TKB type). ⛔ Was 4.</summary>
        public const int Slots = 8;
        public long Type0, Type1, Type2, Type3;
        public ushort Count0, Count1, Count2, Count3;
        /// <summary>Diagnostic — drones launched from this stock, and drones that came back into it.</summary>
        public ushort Launched, Recovered;
        /// <summary>⭐ <c>CE-13109</c> — slots 4–7, APPENDED after the original fields (B6: extend, ⛔ never rename or reorder — the recorded layout of slots
        /// 0–3 keeps its offsets).</summary>
        public long Type4, Type5, Type6, Type7;
        public ushort Count4, Count5, Count6, Count7;

        public long TypeAt(int i) => i switch { 0 => Type0, 1 => Type1, 2 => Type2, 3 => Type3, 4 => Type4, 5 => Type5, 6 => Type6, _ => Type7 };
        public ushort CountAt(int i) => i switch { 0 => Count0, 1 => Count1, 2 => Count2, 3 => Count3, 4 => Count4, 5 => Count5, 6 => Count6, _ => Count7 };

        public void Set(int i, long type, ushort count)
        {
            switch (i)
            {
                case 0: Type0 = type; Count0 = count; break;
                case 1: Type1 = type; Count1 = count; break;
                case 2: Type2 = type; Count2 = count; break;
                case 3: Type3 = type; Count3 = count; break;
                case 4: Type4 = type; Count4 = count; break;
                case 5: Type5 = type; Count5 = count; break;
                case 6: Type6 = type; Count6 = count; break;
                default: Type7 = type; Count7 = count; break;
            }
        }
    }

    /// <summary>⭐ <c>CE-13088</c> — the stock's rules, pure (no allocation).</summary>
    public static class DroneStocks
    {
        /// <summary>The slot holding <paramref name="type"/>, or −1.</summary>
        public static int SlotOf(in DroneStock s, long type)
        {
            if (type == 0) return -1;
            for (int i = 0; i < DroneStock.Slots; i++) if (s.TypeAt(i) == type) return i;
            return -1;
        }

        /// <summary>How many <paramref name="type"/> drones the stock holds.</summary>
        public static int CountOf(in DroneStock s, long type) { int i = SlotOf(in s, type); return i < 0 ? 0 : s.CountAt(i); }

        /// <summary>Takes <paramref name="n"/> drones of <paramref name="type"/> — false (unchanged) when it holds fewer.</summary>
        public static bool TryTake(ref DroneStock s, long type, int n)
        {
            int i = SlotOf(in s, type);
            if (n <= 0 || i < 0 || s.CountAt(i) < n) return false;
            s.Set(i, type, (ushort)(s.CountAt(i) - n));
            s.Launched = (ushort)Math.Min(ushort.MaxValue, s.Launched + n);
            return true;
        }

        /// <summary>Puts a drone of <paramref name="type"/> back (its slot, else a free one) — false when the stock has no room for a new type.</summary>
        public static bool Put(ref DroneStock s, long type, bool recovered)
        {
            int i = SlotOf(in s, type);
            if (i < 0) for (int k = 0; k < DroneStock.Slots && i < 0; k++) if (s.TypeAt(k) == 0) i = k;
            if (i < 0 || type == 0) return false;
            s.Set(i, type, (ushort)Math.Min(ushort.MaxValue, s.CountAt(i) + 1));
            if (recovered) s.Recovered = (ushort)Math.Min(ushort.MaxValue, s.Recovered + 1);
            return true;
        }

        /// <summary>The live stock a type starts with.</summary>
        public static DroneStock From(Fdp.Toolkit.Tkb.Domain.DroneStockDto dto)
        {
            var s = default(DroneStock);
            int slot = 0;
            for (int k = 0; k < dto.Entries.Count && slot < DroneStock.Slots; k++)
            {
                var e = dto.Entries[k];
                if (e.Type == 0 || e.Count <= 0) continue;
                s.Set(slot++, e.Type, (ushort)Math.Min(ushort.MaxValue, e.Count));
            }
            return s;
        }

        /// <summary>The drone HQ's stock, or none.</summary>
        public static bool TryRead(EntityRepository w, Entity hq, out DroneStock stock)
        {
            stock = default;
            if (hq.IsNull || !w.IsAlive(hq) || !w.IsComponentTypeRegistered<DroneStock>() || !w.HasComponent<DroneStock>(hq)) return false;
            stock = w.GetComponentRO<DroneStock>(hq);
            return true;
        }
    }

    /// <summary>⭐ <c>CE-13088</c> — projects <c>Gen.DroneStock</c> onto the live <see cref="DroneStock"/> (a scenario's authored stock is kept).</summary>
    public sealed class DroneStockTkbTranslator : ITkbEntityTranslator
    {
        public IEnumerable<Type> GetConsumedDescriptors() { yield return typeof(Fdp.Toolkit.Tkb.Domain.DroneStockDto); }
        public IEnumerable<Type> GetProducedComponents() { yield return typeof(DroneStock); }

        public void Inject(EntityRepository repo, Entity entity, TkbTemplate template)
        {
            var dto = template.GetDescriptor<Fdp.Toolkit.Tkb.Domain.DroneStockDto>();
            if (dto == null || !repo.IsComponentTypeRegistered<DroneStock>() || repo.HasComponent<DroneStock>(entity)) return;
            repo.AddComponent(entity, DroneStocks.From(dto));
        }
    }
}
