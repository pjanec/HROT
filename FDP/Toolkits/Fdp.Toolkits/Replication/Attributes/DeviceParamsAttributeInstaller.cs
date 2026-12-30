using Fdp.Core;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Replication.Patching;

namespace Fdp.Toolkit.Replication.Attributes;

/// <summary>
/// ⭐ CE-6672 (docs/designs/devices/DESIGN_Simulated_Devices.md §3.10c P-3) — the binary arm of <see cref="AttributeIds.DeviceParams"/>: the managed
/// <see cref="DeviceParams"/> record is REPLACED whole (<c>RuleEdit</c>'s shape). Gate: <c>CanWriteManaged&lt;DeviceParams&gt;</c>; a device that has none yet — or one
/// never stamped — is written by the node that OWNS the device (then stamped). Not a device ⇒ refused with the reason. The restart is <c>DeviceTickSystem</c>'s.
/// </summary>
public sealed class DeviceParamsAttributeInstaller : IBinaryAttributeInstaller<EntityAttributeChange>
{
    public void Install(BinaryInterpreterBuilder<EntityAttributeChange> builder)
        => builder.RegisterHandler(AttributeIds.DeviceParams, static (ctx, r) =>
        {
            var repo = ctx.Repo;
            if (repo == null) return;
            var device = ctx.Entity;
            if (!repo.IsComponentTypeRegistered<DeviceInfo>() || !repo.HasComponent<DeviceInfo>(device)) { ctx.Refusal = "not a device"; return; }
            repo.RegisterManagedComponent<DeviceParams>();   // idempotent
            bool has = repo.HasManagedComponent<DeviceParams>(device);
            if (!has || !ctx.PatchContext.CanWriteManaged<DeviceParams>())
            {
                if (!Fdp.Toolkit.Replication.Extensions.AuthorityExtensions.HasAuthority(repo, device)) { ctx.Refusal = "this node may not write the device's params"; return; }
                if (!has) repo.SetManagedComponent(device, new DeviceParams());
                repo.SetAuthority(device, ManagedComponentType<DeviceParams>.ID, true);
            }
            var json = r.Value.StringValue;
            ctx.PatchContext.SetManagedComponent(new DeviceParams { Json = string.IsNullOrWhiteSpace(json) ? "{}" : json });
        });
}
