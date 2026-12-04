using System;
using System.Collections.Generic;
using Fdp.Toolkit.Behavior;

namespace Fdp.Toolkit.Malfunctions
{
    /// <summary>
    /// ⭐ CE-2503 (DESIGN_Malfunctions.md §3a, M-6) — the kinds some CODE implements: a kind is a NAME (<c>drone.gps-loss</c>), stored as <see cref="BehaviorHash.FromName"/>
    /// (FNV-1a-32, 0 = none). ⭐ Registering the same name again is a no-op (the behaviours assembly hot-reloads); two DIFFERENT names on one hash THROW — a collision is a startup
    /// failure, never a silent mix-up. A TKB record naming a kind no code registered fails the load (<see cref="MalfunctionTkbTranslator"/>). Written at startup and on a reload
    /// (serial); read anywhere (under the lock — never on a per-frame path: the step reads the per-type catalogue, not this).
    /// </summary>
    public static class MalfunctionKinds
    {
        /// <summary>One registered kind: its name, whether it belongs to the generic device layer (<c>device.*</c>, a device type only), its label for people.</summary>
        public readonly record struct Kind(int Hash, string Name, bool DeviceLayer, string Label);

        private static readonly object Gate = new();
        private static readonly Dictionary<int, Kind> ByHash = new();

        /// <summary>Registers a kind the calling code implements; returns its hash.</summary>
        public static int Register(string name, string? label = null)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("a malfunction kind needs a name", nameof(name));
            int hash = BehaviorHash.FromName(name);
            lock (Gate)
            {
                if (ByHash.TryGetValue(hash, out var have))
                {
                    if (!string.Equals(have.Name, name, StringComparison.Ordinal))
                        throw new InvalidOperationException($"malfunction kind '{name}' collides with '{have.Name}' (both hash to {hash})");
                    return hash;   // the same name again: a reload, a second host
                }
                ByHash[hash] = new Kind(hash, name, name.StartsWith("device.", StringComparison.Ordinal), label ?? name);
            }
            return hash;
        }

        public static bool TryGet(int hash, out Kind kind) { lock (Gate) return ByHash.TryGetValue(hash, out kind); }

        /// <summary>The name of a stored kind, or its number when no code registered it here (an off-process reader resolves it from the TKB's names).</summary>
        public static string NameOf(int hash) => TryGet(hash, out var k) ? k.Name : hash.ToString(System.Globalization.CultureInfo.InvariantCulture);

        public static int HashOf(string name) => BehaviorHash.FromName(name);

        /// <summary>A test seam: forget one registration.</summary>
        internal static void ForgetForTests(string name) { lock (Gate) ByHash.Remove(BehaviorHash.FromName(name)); }
    }
}
