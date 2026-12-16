using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Fdp.Core;
using Xunit;

namespace Hrot.Core.Tests
{
    /// <summary>
    /// ⭐ <c>R-1067</c> (CE-6557, docs/DESIGN_Unique_Dis_Entity_Types.md §4) — the Unreal IG cannot reference C#, so its DIS codes come from a header
    /// GENERATED from <see cref="DisCodes"/> (<c>tools/unreal/HrotTerrain/Source/HrotDps/Public/HrotDisCodes.g.h</c>): ONE source. This rail fails when the
    /// header and <see cref="DisCodes"/> differ; <c>HROT_GOLDEN_UPDATE=1</c> rewrites the header. 🔴 Red-proof: change a constant in DisCodes ⇒ red.
    /// </summary>
    public sealed class DisCodesUnrealHeaderTests
    {
        private const string HeaderPath = "tools/unreal/HrotTerrain/Source/HrotDps/Public/HrotDisCodes.g.h";

        /// <summary>The header text <see cref="DisCodes"/> renders to (nested class ⇒ namespace, const ⇒ constexpr).</summary>
        public static string Render()
        {
            var sb = new StringBuilder();
            sb.Append("// GENERATED from FDP/Engine/Fdp.Core/DisCodes.cs by Hrot.Core.Tests DisCodesUnrealHeaderTests (HROT_GOLDEN_UPDATE=1) — DO NOT EDIT.\n");
            sb.Append("// R-1067 (CE-6557): the ONE file of HROT DIS codes; the IG keys its kits / families on these names, never on a number.\n");
            sb.Append("#pragma once\n\n#include \"CoreMinimal.h\"\n\nnamespace HrotDisCodes\n{\n");
            foreach (var nested in typeof(DisCodes).GetNestedTypes(BindingFlags.Public).OrderBy(t => t.MetadataToken))
            {
                sb.Append("\tnamespace ").Append(nested.Name).Append("\n\t{\n");
                foreach (var f in nested.GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => f.IsLiteral).OrderBy(f => f.MetadataToken))
                {
                    string type = f.FieldType == typeof(ushort) ? "uint16" : "uint8";
                    sb.Append("\t\tconstexpr ").Append(type).Append(' ').Append(f.Name).Append(" = ")
                      .Append(Convert.ToString(f.GetRawConstantValue(), System.Globalization.CultureInfo.InvariantCulture)).Append(";\n");
                }
                sb.Append("\t}\n");
            }
            sb.Append("}\n");
            return sb.ToString();
        }

        [Fact]
        public void R1067_TheUnrealHeader_IsGeneratedFromDisCodes()
        {
            var root = new DirectoryInfo(AppContext.BaseDirectory);
            while (root != null && !File.Exists(Path.Combine(root.FullName, "HROT.sln"))) root = root.Parent;
            Assert.NotNull(root);
            string path = Path.Combine(root!.FullName, HeaderPath);
            string text = Render();
            if (Environment.GetEnvironmentVariable("HROT_GOLDEN_UPDATE") == "1") { File.WriteAllText(path, text); return; }
            Assert.True(File.Exists(path), "no header yet — run once with HROT_GOLDEN_UPDATE=1");
            Assert.Equal(text, File.ReadAllText(path).Replace("\r\n", "\n"));
        }
    }
}
