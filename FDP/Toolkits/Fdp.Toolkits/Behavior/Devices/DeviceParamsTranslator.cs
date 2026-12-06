using System.Collections.Generic;
using System.Text.Json.Nodes;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Scenario;

namespace Fdp.Toolkit.Behavior.Devices
{
    /// <summary>
    /// ⭐⭐ CE-4735 (user 2026-11-30: <i>"like behavior intent for brain behaviors, we could have device parameter intent for device behaviors. It has to be per
    /// concrete device"</i>) — a device PLACED in a scenario carries its own params on its entity: <c>"DeviceParams": {"zoom": 7}</c> (the params object of its
    /// behaviour, which its TKB type names). Loaded into <see cref="DeviceParams"/> (managed, so the auto-serializer cannot) and saved back, so a load followed by a
    /// save keeps them. ⛔ Never per type: one entity, one device. A device with no params (<c>"{}"</c>) saves no key. Validated strictly when the device tick starts
    /// the behaviour (the ONE place every device starts, on every host).
    /// </summary>
    public sealed class DeviceParamsTranslator : IEntityScenarioTranslator
    {
        public const string Key = "DeviceParams";

        public bool IsExtractionSafe => true;   // value data only

        public BitMask512 GetConsumedComponentsMask()
        {
            var mask = new BitMask512();
            int id = ComponentTypeRegistry.GetId(typeof(DeviceParams));
            mask.SetBit(id >= 0 ? id : GlobalComponentIds.DeviceParams);
            return mask;
        }

        public bool CanTranslate(EntityRepository repo, Entity entity)
            => repo.TryGetTable(typeof(DeviceParams), out _) && repo.HasManagedComponent<DeviceParams>(entity);

        public Dictionary<string, object> Extract(EntityRepository repo, Entity entity, IGuidResolver guidResolver)
        {
            var dp = ((ISimulationView)repo).GetManagedComponentRO<DeviceParams>(entity);
            var result = new Dictionary<string, object>();
            if (dp is null || string.IsNullOrWhiteSpace(dp.Json) || dp.Json.Trim() == "{}") return result;
            if (JsonNode.Parse(dp.Json) is JsonObject obj && obj.Count > 0) result[Key] = obj;
            return result;
        }

        public void Inject(EntityRepository repo, Entity entity, Dictionary<string, object> scenarioData, IGuidResolver guidResolver)
        {
            if (!scenarioData.TryGetValue(Key, out var raw) || raw is null) return;
            string? json = raw switch
            {
                JsonObject o => o.ToJsonString(),
                System.Text.Json.JsonElement e when e.ValueKind == System.Text.Json.JsonValueKind.Object => e.GetRawText(),
                string s => s,
                _ => null,
            };
            if (json is null) return;
            repo.RegisterManagedComponent<DeviceParams>();   // idempotent — a staging repo may not have it yet
            repo.SetManagedComponent(entity, new DeviceParams { Json = json });
        }

        public IEnumerable<string> GetOutputDomKeys() => new[] { Key };
    }
}
