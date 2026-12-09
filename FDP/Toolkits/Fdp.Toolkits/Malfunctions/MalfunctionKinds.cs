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

        /// <summary>
        /// ⭐ CE-2504 (§5) — the GENERIC DEVICE kinds: the device layer itself implements them, so they are known wherever a device can be (any device type may list them
        /// in its <c>Gen.Malfunctions</c>). Their LIFECYCLE (start · expire · repair · the verdicts) is <see cref="MalfunctionStep"/>'s; their EFFECTS on the press reader,
        /// the HUD and the view are MF-2's (CE-2506) — until then a device carries the row and nothing else changes.
        /// </summary>
        public static readonly IReadOnlyList<(string Name, string Label)> DeviceKinds = new[]
        {
            ("device.power-loss", "Power loss"), ("device.display-fault", "Display fault"), ("device.input-fault", "Input fault"), ("device.video-loss", "Video loss"),
        };

        /// <summary>
        /// ⭐ CE-2509 (drone §10.2, MF-3) — the DRONE kinds: the drone's own code implements them (<see cref="DroneMalfunctions"/> — its pilot, its battery, its airframe
        /// condition). A drone type lists the ones it has in its <c>Gen.Malfunctions</c>.
        /// </summary>
        public static readonly IReadOnlyList<(string Name, string Label)> DroneKinds = new[]
        {
            ("drone.link-loss", "Link loss"), ("drone.gps-loss", "GPS loss"), ("drone.fast-drain", "Fast battery drain"), ("drone.motor-failure", "Motor failure"),
            ("drone.wind-gust", "Wind gust"),
        };

        /// <summary>
        /// ⭐ CE-4644 (docs/designs/weapons/DESIGN_Weapon_Malfunctions.md WS-1) — the WEAPON DEVICE kinds: the weapon device's own logic implements them (<see cref="WeaponMalfunctions"/> — the rifle
        /// refuses the trigger while one stands, the trainee's drill ends it). ⛔ Not <c>device.*</c>: a weapon device lists it in its <c>Gen.Malfunctions</c> like any kind; it is no generic device kind.
        /// </summary>
        public static readonly IReadOnlyList<(string Name, string Label)> WeaponKinds = new[]
        {
            ("weapon.stoppage", "Stoppage"),
        };

        static MalfunctionKinds()
        {
            foreach (var (name, label) in DeviceKinds) Register(name, label);
            foreach (var (name, label) in DroneKinds) Register(name, label);
            foreach (var (name, label) in WeaponKinds) Register(name, label);
        }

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
