using System.Runtime.InteropServices;
using Fdp.Core;

namespace Fdp.Toolkit.Traffic
{
    /// <summary>⭐ <c>CE-13445</c> Q1–Q3 — where a <see cref="TripLeg"/> is.</summary>
    public enum TripLegState : byte
    {
        /// <summary>On OUR car, written by its brain: "at the road, become a plain SUMO car to <see cref="TripLeg.End"/>".</summary>
        Asked = 0,
        /// <summary>The traffic node's record: SUMO is driving the car; it is made ours again at its end.</summary>
        WithSumo = 1,
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13445</c> Q1–Q3 (📄 docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §8.4 Q1–Q3; §8.2 C-2: "car is SUMO as long as it drives on the road network") — ONE component, two roles:
    /// ① on our car, the brain's request to switch (the brain group, <c>dtTripLeg</c> 289): where the trip ends and who takes the car back; ② on the traffic node's record entity (no network id,
    /// recorded), the same fields plus what the muscle needs to hand it back — the car's id, type, paint and last pose. ⛔ Q2's limit: nothing of the trip's MEANING (why, what next) — that is the
    /// planner's, on the brain.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.TripLeg)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct TripLeg
    {
        public TripLegState State;
        /// <summary>Where the trip ends (terrain-local); SUMO drives to the road point of its entrance (<c>VehicleEntrances.Of</c>).</summary>
        public WorldPoint End;
        /// <summary>The network id of the brain entity that takes the car back (its planner); 0 = none.</summary>
        public int Taker;
        // ── the record only (State = WithSumo) ──
        /// <summary>The car's network id — its SUMO name.</summary>
        public int Car;
        public long Type;
        /// <summary>The car's <c>EntityAppearance.ColorRgba</c> when it left us.</summary>
        public uint Paint;
        /// <summary>Its last pose in SUMO (terrain-local) and whether SUMO has shown it yet.</summary>
        public float LastX, LastY, LastZ, LastYaw;
        public byte Seen;
    }
}
