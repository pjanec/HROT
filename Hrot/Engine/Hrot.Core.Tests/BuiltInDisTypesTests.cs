using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Fdp.Core;
using Hrot.Core.Tkb;
using Hrot.Map.Common;
using Xunit;

namespace Hrot.Core.Tests
{
    /// <summary>
    /// ⭐⭐ <c>R-1067</c> / <c>R-1068</c> (CE-6557, docs/DESIGN_Unique_Dis_Entity_Types.md §4, §9) — THE CHECKS: no two built-in TKB types share a DIS
    /// (user <c>2026-12-16</c>: <i>"We can not duplicate DIS entity types for different look of entitied, EVER"</i>), every built-in physical type's DIS
    /// is its <see cref="BuiltInDisTypes"/> row (one table), and no production code branches on a DIS number outside <see cref="DisCodes"/>
    /// (<i>"the HROT specific DIS entity types (or their parts) constants must be centrailized in one file"</i>).
    /// </summary>
    public sealed class BuiltInDisTypesTests
    {
        /// <summary>🔴 Red-proof: give two rows of the table the same DIS ⇒ red, naming both types.</summary>
        [Fact]
        public void R1067_NoTwoBuiltInTkbTypes_ShareADis()
        {
            var shared = HrotEnvironment.CreateTkb().GetAll()
                .Where(t => t.DisType.Value != 0)
                .GroupBy(t => t.DisType.Value)
                .Where(g => g.Count() > 1)
                .Select(g => g.First().DisType + ": " + string.Join(", ", g.Select(t => (long)t.TkbType + " " + t.Name)))
                .ToList();
            Assert.True(shared.Count == 0, "built-in TKB types sharing a DIS (R-1067):\n" + string.Join("\n", shared));
        }

        /// <summary>Every built-in physical type (a unit's DIS is <see cref="UnitDis"/>'s, rule K2) takes its DIS from its table row, and every row is used —
        /// so the table is the ONE place a built-in type's DIS is written. 🔴 Red-proof: a catalogue writing its own literal ⇒ red.</summary>
        [Fact]
        public void R1067_EveryBuiltInPhysicalType_TakesItsDisFromTheTable()
        {
            var problems = new List<string>();
            var seen = new HashSet<long>();
            foreach (var t in HrotEnvironment.CreateTkb().GetAll())
            {
                if (t.DisType.Value == 0 || t.DisType.Kind == UnitDis.Kind) continue;
                long id = (long)t.TkbType;
                seen.Add(id);
                if (!BuiltInDisTypes.Has(id)) problems.Add($"{id} {t.Name}: no BuiltInDisTypes row (DIS {t.DisType})");
                else if (BuiltInDisTypes.Of(id).Value != t.DisType.Value) problems.Add($"{id} {t.Name}: DIS {t.DisType} but its row says {BuiltInDisTypes.Of(id)}");
            }
            foreach (var id in BuiltInDisTypes.All.Keys)
                if (!seen.Contains(id)) problems.Add($"{id}: a BuiltInDisTypes row no built-in type uses");
            Assert.True(problems.Count == 0, string.Join("\n", problems));
        }

        private static readonly Regex BranchOnANumber = new(@"\.(Kind|Domain|Country|Category|Subcategory|Specific|Extra)\s*(==|!=|>=|<=|<|>|is(\s+not)?)\s*\(?\s*[1-9]", RegexOptions.Compiled);
        private static readonly Regex LiteralDis = new(@"new\s+DISEntityType\s*\{[^}]*=\s*[1-9]", RegexOptions.Compiled);

        /// <summary>
        /// No production C# under <c>FDP/</c> or <c>Hrot/</c> compares a DIS field with a number, or builds a DIS from numbers, outside
        /// <c>DisCodes.cs</c> and <c>BuiltInDisTypes.cs</c>. A line counts as DIS when it mentions <c>dis</c> (any case) — the field names alone are shared
        /// with unrelated <c>Kind</c> enums. 🔴 Red-proof: <c>dis.Category == 50</c> in any production file ⇒ red, naming the line.
        /// </summary>
        [Fact]
        public void R1067_NoDisNumberLiteral_OutsideTheOneFile()
        {
            var root = new DirectoryInfo(System.AppContext.BaseDirectory);
            while (root != null && !File.Exists(Path.Combine(root.FullName, "HROT.sln"))) root = root.Parent;
            Assert.NotNull(root);
            var offenders = new List<string>();
            foreach (var top in new[] { "FDP", "Hrot" })
                foreach (var f in Directory.EnumerateFiles(Path.Combine(root!.FullName, top), "*.cs", SearchOption.AllDirectories))
                {
                    string rel = Path.GetRelativePath(root.FullName, f).Replace('\\', '/');
                    if (rel.Contains("Test") || rel.Contains("/ExtDeps/") || rel.Contains("/Examples/") || rel.Contains("/obj/") || rel.Contains("/bin/")
                        || rel.EndsWith("/DisCodes.cs") || rel.EndsWith("/BuiltInDisTypes.cs")) continue;
                    var lines = File.ReadAllLines(f);
                    for (int i = 0; i < lines.Length; i++)
                    {
                        string line = lines[i];
                        int comment = line.IndexOf("//", System.StringComparison.Ordinal);
                        string code = comment >= 0 ? line.Substring(0, comment) : line;
                        if (code.IndexOf("dis", System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                        if (BranchOnANumber.IsMatch(code) || LiteralDis.IsMatch(code)) offenders.Add($"{rel}:{i + 1}: {line.Trim()}");
                    }
                }
            Assert.True(offenders.Count == 0, "a DIS number outside DisCodes (R-1067 — name it there):\n" + string.Join("\n", offenders));
        }
    }
}
