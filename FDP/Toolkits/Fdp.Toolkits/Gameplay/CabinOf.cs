using Fdp.Core;

namespace Hrot.Common;

/// <summary>
/// ⭐⭐ CE-4750 (training stations §18 E-51, §19 TST-9) — the CABIN a vehicle serves for the run: stamped by the deploy server in the vehicle's creation components
/// when the first request for that cabin spawns it. The ONE way the vehicle is found again (a query for <c>CabinOf {cabin}</c>, never a session table), so a
/// failover server finds it too. Unmanaged, recorded.
/// </summary>
[ComponentId(GlobalComponentIds.CabinOf)]
[DataPolicy(DataPolicy.NoScenario)]
public struct CabinOf
{
    public FixedString32 Cabin;
}

/// <summary>
/// ⭐⭐ CE-4750 (training stations §19 TST-10, §21 E-67) — a cabin POSITION's man: seated in his vehicle seat and NOT possessed as a body, so the station that
/// controls him is named here. <c>DeviceOperators</c> gives that station the Operated row of the device his seat operates (control without a body). Stamped
/// by the deploy server at creation. Unmanaged, recorded.
/// </summary>
[ComponentId(GlobalComponentIds.CabinPosition)]
[DataPolicy(DataPolicy.NoScenario)]
public struct CabinPosition
{
    public StationId Station;
}
