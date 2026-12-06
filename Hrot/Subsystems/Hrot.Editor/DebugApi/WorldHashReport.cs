using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;

namespace Hrot.Editor.DebugApi
{
    /// <summary>
    /// ⭐ CE-4746 B-4 (docs/designs/training/DESIGN_Training_Data_And_Rules.md §46, L-6) — THE world-hash report: <see cref="EntityRepository.ContentHash()"/> of a world with the clock and the entity count it was taken at, and —
    /// on request — one type's rows (which ENTITIES differ) and every type's folded hash (which TYPE differs). Extracted from <c>DebugApiService.GetWorldHash</c> (N-15 ②, CE-4477) so the debug API (<c>GET /world/hash</c>) and the
    /// scenario verifier (<c>VerifyResult.WorldHash</c>, which <c>stepped-hash.py --verify</c> compares) share ONE function — two copies of a hash walk would drift, and a compare of two hashes means nothing then.
    /// ⛔ The JSON of <c>/world/hash</c> is unchanged byte for byte.
    /// </summary>
    public static class WorldHashReport
    {
        /// <param name="world">The simulation's world (S, in a threaded node): call it on the thread that owns it.</param>
        /// <param name="byType">Add <c>types</c>: every component type's rows folded (order-free) — which TYPE differs between two runs.</param>
        /// <param name="rowsOf">Add <c>rows</c> for this component type name: entity index → row hash @ network id — which ENTITIES differ.</param>
        /// <param name="rowBytes">With <paramref name="rowsOf"/>: the row's raw bytes in hex too (a field, or only padding).</param>
        public static JsonObject Of(EntityRepository world, bool byType = false, string? rowsOf = null, bool rowBytes = false)
        {
            var o = new JsonObject
            {
                ["hash"] = world.ContentHash().ToString("X16"),
                ["simTime"] = (double)((ISimulationView)world).Time,
                ["tick"] = (long)((ISimulationView)world).Tick,
                ["entities"] = world.EntityCount,
            };
            if (rowsOf != null)
            {
                // ⭐ N-15 ② — WHICH entities differ in one type: entity index → row hash (+ its network id, to look it up)
                var rows = new JsonObject();
                world.ContentHash((entity, typeId, h) =>
                {
                    if (typeId < 0 || ComponentTypeRegistry.GetType(typeId)?.Name != rowsOf) return;
                    var e = new Entity(entity, world.GetMetadata(entity).Generation);
                    int net = world.HasComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>(e) ? (int)world.GetComponentRO<Fdp.Toolkit.Replication.Components.NetworkIdentity>(e).Value : 0;
                    string row = h.ToString("X16") + "@" + net.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    if (rowBytes) row += "@" + RowHex(world, e, typeId);   // ⭐ M-7 — which bytes differ between two runs: a field, or padding
                    rows[entity.ToString(System.Globalization.CultureInfo.InvariantCulture)] = row;
                });
                o["rows"] = rows;
            }
            if (!byType) return o;
            // ⭐ N-15 ② — which TYPE differs between two runs: every row's hash folded per component type (order-free), plus the entity rows
            var perType = new SortedDictionary<string, ulong>(StringComparer.Ordinal);
            world.ContentHash((entity, typeId, h) =>
            {
                string name = typeId < 0 ? "(entity)" : ComponentTypeRegistry.GetType(typeId)?.Name ?? typeId.ToString(System.Globalization.CultureInfo.InvariantCulture);
                perType[name] = unchecked((perType.TryGetValue(name, out var acc) ? acc : 0UL) + h * 0x9E3779B97F4A7C15UL);
            });
            var types = new JsonObject();
            foreach (var kv in perType) types[kv.Key] = kv.Value.ToString("X16");
            o["types"] = types;
            return o;
        }

        /// <summary>⭐ M-7 (CE-4486) — one row's raw bytes in hex (its managed size, padding included): two runs' rows compared byte by byte say whether a FIELD differs or only padding (history, not state).</summary>
        private static unsafe string RowHex(EntityRepository world, Entity e, int typeId)
        {
            var type = ComponentTypeRegistry.GetType(typeId);
            if (type == null || !type.IsValueType) return "";
            int size = (int)typeof(System.Runtime.CompilerServices.Unsafe).GetMethod(nameof(System.Runtime.CompilerServices.Unsafe.SizeOf))!
                .MakeGenericMethod(type).Invoke(null, null)!;
            byte* p = (byte*)world.GetComponentPointer(e, typeId);
            return Convert.ToHexString(new ReadOnlySpan<byte>(p, size));
        }
    }
}
