using System.Collections.Generic;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Scenario;

namespace Hrot.SimHost.Serializers
{
    /// <summary>
    /// ⭐⭐ <c>R-1068</c> (CE-6557, docs/DESIGN_Unique_Dis_Entity_Types.md §8; user <c>2026-12-16</c>: <i>"remove DIS from scenarios … give one TKB type exactly one DIS"</i>) —
    /// a scenario does NOT store an entity's DIS type: the entity is its TKB type, and the type's DIS comes from the TKB on spawn
    /// (<c>NetworkSpawningSystem</c>, which reports any other). This translator is the RETIRED key's reader: it writes nothing, and it still
    /// claims <c>"DisEntityType"</c> so a scenario saved before R-1068 loads (the serializer throws on an unclaimed key) — the stored value is
    /// ignored. 📐 Measured before the change: 479 of 479 stored values equal their type's DIS, none differed.
    /// </summary>
    public sealed class DisEntityTypeTranslator : IEntityScenarioTranslator
    {
        /// <summary>The retired key (scenarios saved before R-1068 carry it).</summary>
        public const string Key = "DisEntityType";

        public bool IsExtractionSafe => true;

        public BitMask512 GetConsumedComponentsMask() => new BitMask512();

        public bool CanTranslate(EntityRepository repo, Entity entity) => repo.IsAlive(entity);

        /// <summary>Writes nothing: a scenario stores the TKB type only (R-1068).</summary>
        public Dictionary<string, object> Extract(EntityRepository repo, Entity entity, IGuidResolver guidResolver) => new();

        /// <summary>Ignores a stored DIS (a pre-R-1068 file): the entity takes its TKB type's on spawn.</summary>
        public void Inject(EntityRepository repo, Entity entity, Dictionary<string, object> scenarioData, IGuidResolver guidResolver) { }

        public IEnumerable<string> GetOutputDomKeys()
        {
            yield return Key;
        }
    }
}
