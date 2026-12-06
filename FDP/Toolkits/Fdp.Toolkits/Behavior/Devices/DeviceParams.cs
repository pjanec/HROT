using Fdp.Core;

namespace Fdp.Toolkit.Behavior.Devices
{
    /// <summary>
    /// ⭐⭐ CE-4735 (training stations §16 E-42 / E-45, §19 TST-14) — a device's PARAMETERS: the JSON its behaviour is started with (the device tick passes it
    /// instead of <c>"{}"</c>), validated STRICTLY against that behaviour's params DTO by the deploy server before the device is made. ⭐ A managed RECORD
    /// with an <c>init</c>-only field: set ONCE in the device's creation components (CLAUDE.md "NEW COMPONENTS"), so it is recorded at keyframes only; a change
    /// is a NEW record and a behaviour restart.
    /// </summary>
    [ComponentId(GlobalComponentIds.DeviceParams)]
    [DataPolicy(DataPolicy.NoScenario)]
    public sealed record DeviceParams
    {
        public string Json { get; init; } = "{}";
    }
}
