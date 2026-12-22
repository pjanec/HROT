using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Hrot.Core.Tkb;
using Hrot.Map.Common;
using Xunit;

namespace Hrot.Core.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-6559</c> — ONE file holds the TKB type ids: <see cref="TkbEntityTypes"/>. 🔒 User, <c>2026-12-17</c>: <i>"why the constants symbolic for
    /// TKB are living in 5 different files? Does it make sense? Shouldn't it be one file for easier maintenance?"</i>
    /// <para>⭐ A computed BLOCK (the voice lines, <c>VoiceTkbCatalog.ClipOf</c>) is named by its first id (<see cref="TkbEntityTypes.Voice_First"/>), not per line.</para>
    /// <para>⚠ The ONE exception, by layering: an FDP record type (<c>AreaEffectClouds</c>, <c>TreeDamage</c>, <c>Minefield</c> … — a
    /// <c>public const long TkbType</c> on the record's class) keeps its id beside its record, because FDP sits BELOW Hrot.Core and cannot see this
    /// file. The rail reads those ids by reflection so they still count as named.</para>
    /// </summary>
    public sealed class TkbEntityTypesTests
    {
        private static HashSet<long> TkbEntityTypesIds() => typeof(TkbEntityTypes).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(long)).Select(f => (long)f.GetRawConstantValue()!).ToHashSet();

        /// <summary>⭐ CE-3609 — a moving building's door entities are created by the toolkit with the ONE door type (it cannot see <c>TkbEntityTypes</c>).</summary>
        [Xunit.Fact]
        public void CE3609_TheFrameDoorType_IsTheDoorType() => Xunit.Assert.Equal(TkbEntityTypes.Door, Fdp.Toolkit.Terrain.FrameDoors.DoorTkbType);

        /// <summary>The FDP record types' own ids (<c>public const long TkbType</c>), the stated exception.</summary>
        private static Dictionary<long, string> FdpRecordIds()
            => typeof(Fdp.Toolkit.Terrain.TreeDamage).Assembly.GetTypes()
                .Select(t => (t, f: t.GetField("TkbType", BindingFlags.Public | BindingFlags.Static)))
                .Where(x => x.f is { IsLiteral: true } && x.f.FieldType == typeof(long))
                .ToDictionary(x => (long)x.f!.GetRawConstantValue()!, x => x.t.FullName!);

        /// <summary>🔴 Red-proof: delete one constant from <see cref="TkbEntityTypes"/> ⇒ its type is listed.</summary>
        [Fact]
        public void CE6559_EveryBuiltInTkbType_IsNamedInTkbEntityTypes()
        {
            var named = TkbEntityTypesIds();
            var fdp = FdpRecordIds();
            Assert.Equal(TkbEntityTypes.Voice_First, VoiceTkbCatalog.Base);   // the voice block is named by its first id (lines computed: VoiceTkbCatalog.ClipOf)
            var unnamed = HrotEnvironment.CreateTkb().GetAll()
                .Where(t => !named.Contains((long)t.TkbType) && !fdp.ContainsKey((long)t.TkbType) && !VoiceTkbCatalog.All.ContainsKey((long)t.TkbType))
                .Select(t => (long)t.TkbType + " " + t.Name).OrderBy(s => s, StringComparer.Ordinal).ToList();
            Assert.True(unnamed.Count == 0, $"{unnamed.Count} built-in TKB types have no constant in TkbEntityTypes (CE-6559):\n  " + string.Join("\n  ", unnamed));
        }

        /// <summary>⭐ CE-6559 — no other class of Hrot.Core declares a built-in type's id (the catalogues used to: MunitionTkbCatalog 69, UrbanCombatTkbCatalog 33,
        /// CivilianTkbCatalog 19, FunTkbCatalog 1, EffectTkbCatalog 24, SoundTkbCatalog 64, MapCameraTkb 1). 🔴 Red-proof: put <c>public const long TkbStone = 6030;</c> back into a catalogue ⇒ red.</summary>
        [Fact]
        public void CE6559_NoOtherHrotCoreClass_DeclaresATkbTypeId()
        {
            var fdp = FdpRecordIds();   // the stated exception: an FDP record's id, and a Hrot.Core *Tkb.Type re-exporting it (TreeDamageTkb.Type = TreeDamages.TkbType)
            var ids = HrotEnvironment.CreateTkb().GetAll().Select(t => (long)t.TkbType).Where(id => !fdp.ContainsKey(id)).ToHashSet();
            var stray = typeof(BuiltInDisTypes).Assembly.GetTypes()
                .Where(t => t != typeof(TkbEntityTypes))
                .SelectMany(t => t.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly)
                    // a field named Tkb* (int or long), or a LONG constant of a *Tkb* class (EffectTkbCatalog.MuzzleFlashSmall …) — ⚠ long only there: an int
                    //   such as UrbanCombatTkbCatalog.FlameShotsPerMinute (600) is not an id though it equals one
                    .Where(f => f.IsLiteral && (f.FieldType == typeof(long) || f.FieldType == typeof(int))
                        && (f.Name.StartsWith("Tkb", StringComparison.Ordinal) || (f.FieldType == typeof(long) && t.Name.Contains("Tkb", StringComparison.Ordinal))))
                    .Where(f => !(t == typeof(VoiceTkbCatalog) && f.Name == nameof(VoiceTkbCatalog.Base)))   // reads TkbEntityTypes.Voice_First
                    .Where(f => ids.Contains(Convert.ToInt64(f.GetRawConstantValue())))
                    .Select(f => t.FullName + "." + f.Name))
                .ToList();
            Assert.True(stray.Count == 0, "TKB type ids declared outside TkbEntityTypes (CE-6559):\n  " + string.Join("\n  ", stray));
        }
    }
}
