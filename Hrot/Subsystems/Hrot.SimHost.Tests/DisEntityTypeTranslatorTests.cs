using System.Collections.Generic;
using System.Text.Json.Nodes;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Scenario;
using Fdp.Toolkit.Tkb;
using Hrot.SimHost.Serializers;

namespace Hrot.SimHost.Tests
{
    public sealed class DisEntityTypeTranslatorTests
    {
        private const string SubsystemType = "Test.Scenario";

        // ⭐⭐ R-1068 (CE-6557; user 2026-12-16: "remove DIS from scenarios … give one TKB type exactly one DIS") — a scenario stores the TKB type
        //   only; the entity's DIS comes from its type on spawn (NetworkSpawningSystem). These rails replace the old round-trip / fallback ones,
        //   which pinned the stored copy. 🔴 Red-proof: the old Extract (writes the array) ⇒ (a) red; the old Inject (SetDisType) ⇒ (b) red.

        /// <summary>(a) Saving an entity with a DIS type writes NO <c>DisEntityType</c> into the scenario.</summary>
        [Fact]
        public void R1068_ASavedScenario_StoresNoDisType()
        {
            using var repo = new EntityRepository();
            var entity = repo.CreateEntity();
            repo.SetDisType(entity, new DISEntityType { Kind = 3, Domain = 1, Country = 225, Category = DisCodes.LifeFormCategory.Army });

            var serializer = new ScenarioSerializerBuilder(SubsystemType).RegisterTranslator(new DisEntityTypeTranslator()).Build();
            var dom = serializer.Serialize(repo, new ScenarioHeader(SubsystemType));

            Assert.DoesNotContain(DisEntityTypeTranslator.Key, dom.ToJsonString());
            Assert.Empty(new DisEntityTypeTranslator().Extract(repo, entity, NullGuidResolver.Instance));
        }

        /// <summary>(b) A scenario saved BEFORE R-1068 still loads (the key stays claimed, the serializer throws on an unclaimed one) and its stored DIS
        /// is ignored — the entity keeps no DIS until its spawn stamps the type's.</summary>
        [Fact]
        public void R1068_AnOldScenariosStoredDis_IsClaimedAndIgnored()
        {
            var translator = new DisEntityTypeTranslator();
            Assert.Contains(DisEntityTypeTranslator.Key, translator.GetOutputDomKeys());

            using var repo = new EntityRepository();
            var entity = repo.CreateEntity();
            var stored = new JsonArray(3, 1, 225, 1, 0, 0, 0);
            translator.Inject(repo, entity, new Dictionary<string, object> { [DisEntityTypeTranslator.Key] = stored }, NullGuidResolver.Instance);
            Assert.Equal(0UL, repo.GetDisType(entity).Value);
        }

        /// <summary>(c) THE CHECK on the data: no committed scenario stores a DIS type (they were stripped when R-1068 landed; 245 entries in 30 files).</summary>
        [Fact]
        public void R1068_NoCommittedScenario_StoresADisType()
        {
            var dir = new System.IO.DirectoryInfo(System.AppContext.BaseDirectory);
            while (dir != null && !System.IO.File.Exists(System.IO.Path.Combine(dir.FullName, "HROT.sln"))) dir = dir.Parent;
            Assert.NotNull(dir);
            var scenarios = System.IO.Path.Combine(dir!.FullName, "scenarios");
            var offenders = new List<string>();
            foreach (var f in System.IO.Directory.EnumerateFiles(scenarios, "scenario.json", System.IO.SearchOption.AllDirectories))
                if (System.IO.File.ReadAllText(f).Contains("\"" + DisEntityTypeTranslator.Key + "\"")) offenders.Add(System.IO.Path.GetRelativePath(dir.FullName, f));
            Assert.True(offenders.Count == 0, "scenarios storing a DIS (R-1068: a scenario stores the TKB type only): " + string.Join(", ", offenders));
        }

        // ── Minimal stub IGuidResolver ─────────────────────────────────────────

        private sealed class NullGuidResolver : IGuidResolver
        {
            public static readonly NullGuidResolver Instance = new();
            public string Resolve(Entity e)       => e.ToString();
            public Entity Resolve(string guidStr) => Entity.Null;
        }
    }
}
