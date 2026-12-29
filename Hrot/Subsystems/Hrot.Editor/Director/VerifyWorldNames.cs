using System.Collections.Generic;
using Fdp.Core;
using Fdp.Toolkit.Replication.Components;

namespace Hrot.Editor.Director
{
    /// <summary>
    /// ⭐ <c>CE-4045</c> H1a (docs/DESIGN_Scenario_Regression.md §10-1) — how a verify world names its units, for ANY world: the editor's
    /// (<see cref="EditorVerifyWorld"/>) and a recording's playback (<see cref="RecordedRunWorld"/>). ⛔ One implementation, so a live and a
    /// recorded snapshot name the same unit the same way by construction.
    /// </summary>
    internal static class VerifyWorldNames
    {
        /// <summary>Every unit with a name and a network id (<see cref="IVerifyWorld.Named"/>).</summary>
        public static IReadOnlyList<(int Id, string Name)> Named(EntityRepository? w)
        {
            var list = new List<(int, string)>();
            if (w is null || !w.IsComponentTypeRegistered<NetworkIdentity>()) return list;
            foreach (var e in w.Query().With<EntityInfo>().With<NetworkIdentity>().Build())
            {
                int net = w.GetComponentRO<NetworkIdentity>(e).Value;
                var name = Hrot.UI.Common.Map3D.Director.WorldUnits.NameOf(w, e, net);   // ⭐ CE-6613 — the ONE name (an editor-made rule by its title)
                if (name.Length > 0) list.Add((net, name));
            }
            return list;
        }

        /// <summary>⭐ CE-13151 — every unit of a TKB type, named or not (<see cref="IVerifyWorld.OfType"/>).</summary>
        public static IReadOnlyList<int> OfType(EntityRepository? w, long type)
        {
            var list = new List<int>();
            if (w is null || !w.IsComponentTypeRegistered<NetworkIdentity>() || !w.IsComponentTypeRegistered<TkbIdentity>()) return list;
            foreach (var e in w.Query().With<TkbIdentity>().With<NetworkIdentity>().Build())
                if ((long)w.GetComponentRO<TkbIdentity>(e).TkbType == type) list.Add(w.GetComponentRO<NetworkIdentity>(e).Value);
            return list;
        }

        /// <summary>⭐ <c>CE-13290</c> — the network id of the entity whose <c>RefKey</c> is <paramref name="key"/> (<see cref="IVerifyWorld.KeyedUnit"/>; a duplicate: the first match, SR-188).</summary>
        public static int? Keyed(EntityRepository? w, string key)
        {
            if (w is null || !w.IsComponentTypeRegistered<Fdp.Toolkit.Scenario.RefKey>() || !w.IsComponentTypeRegistered<NetworkIdentity>()) return null;
            foreach (var e in w.Query().With<Fdp.Toolkit.Scenario.RefKey>().With<NetworkIdentity>().Build())
                if (w.GetComponentRO<Fdp.Toolkit.Scenario.RefKey>(e).Value.ToString() == key) return w.GetComponentRO<NetworkIdentity>(e).Value;
            return null;
        }

        /// <summary>The name of the unit at entity index <paramref name="index"/> (<see cref="IVerifyWorld.NameOfEntityIndex"/>).</summary>
        public static string? NameOfEntityIndex(EntityRepository? w, int index)
        {
            if (w is null || index < 0 || index > w.MaxEntityIndex) return null;
            var e = w.GetEntityByIndex(index);
            if (!w.IsAlive(e) || !w.HasComponent<EntityInfo>(e)) return null;
            var name = w.GetComponentRO<EntityInfo>(e).Name.ToString();
            return name.Length > 0 ? name : null;
        }
    }
}
