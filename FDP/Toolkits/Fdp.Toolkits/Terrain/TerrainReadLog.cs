using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Threading;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐ <c>CE-5120</c> (DESIGN_Terrain_Import_UTM §14) — which files OUTSIDE a terrain folder one reading of its world used (building templates, terrain
    /// recipes), by NAME and content: the navmesh bake's stamp keys exactly those, wherever each machine keeps them (a node's recipe folders are not the
    /// importer's). Recorded only between <see cref="Begin"/> and <see cref="End"/>; a lookup elsewhere costs one null check.
    /// </summary>
    public static class TerrainReadLog
    {
        private static readonly AsyncLocal<SortedDictionary<string, string>?> Current = new();

        public static void Begin() => Current.Value = new SortedDictionary<string, string>(StringComparer.Ordinal);

        /// <summary>The lines <c>name=content hash</c> since <see cref="Begin"/> (a name not found: <c>name=-</c>), in name order.</summary>
        public static IReadOnlyList<string> End()
        {
            var log = Current.Value;
            Current.Value = null;
            var lines = new List<string>();
            if (log != null) foreach (var (name, hash) in log) lines.Add(name + "=" + hash);
            return lines;
        }

        /// <summary>A lookup of <paramref name="name"/> answered by the file <paramref name="path"/> (null = none).</summary>
        public static void Record(string name, string? path)
        {
            if (Current.Value is not { } log) return;
            string hash = path == null ? "-" : Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();
            lock (log) log[name] = hash;
        }
    }
}
