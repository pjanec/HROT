using System;
using CarKinem.Core;
using Fdp.Core;

namespace Fdp.Toolkit.Navigation
{
    /// <summary>
    /// ⭐ Which navmesh layer a path request plans on — the ONE rule every request site uses (the bridge's two, the Muscle replan,
    /// the EQS context).
    /// <para>📄 <c>docs/designs/navig-2/Navigation_Design_v2_0.md</c> §8.2/§8.3: each layer is a separate bake for one KIND of mover
    /// (<c>RecastNavmeshBaker</c>: infantry 0.3 m radius / 0.4 m step / 60°, vehicle 1.8 m / 0.1 m / 20°), and a request names
    /// exactly one. The entity's TKB data is MAPPED onto one of those fixed layers — layers are never made per entity.</para>
    /// <para>🔒 <c>CE-3112</c> (user, 2026-10-08: <i>"Approved, go with class mapping"</i>): the kind is the TKB's locomotion class,
    /// already on the entity as <see cref="VehicleParams.Class"/> (copied from <c>VehicleParametersDto</c> by the kinematics
    /// translator): <see cref="VehicleClass.Pedestrian"/> ⇒ Infantry, any other class ⇒ Vehicle. ⛔ SUPERSEDED (<c>CE-3025</c>):
    /// "a <see cref="VehicleState"/> entity is a vehicle" — SimHost infantry carries <see cref="VehicleState"/> too (CarKinem moves
    /// it), so every soldier planned on the 1.8 m vehicle mesh and no doorway admitted it (found by the <c>bt-doors</c> live run).
    /// The kind is a CLASS, not a size: a soldier opens doors and climbs stairs, a vehicle does neither, whatever its width.</para>
    /// </summary>
    public static class NavLayerSelection
    {
        /// <summary>
        /// ① an explicit mask on the order (the hook for a runtime change — a prone crawl, a cave); ② the entity's
        /// <see cref="NavAgentProfile.PreferredLayerMask"/> when something set one (no production writer — CE-3112);
        /// ③ the locomotion class in <see cref="VehicleParams"/>: Pedestrian ⇒ Infantry, else Vehicle; ④ with no
        /// <see cref="VehicleParams"/>: Vehicle for a bare <see cref="VehicleState"/> (a harness vehicle), else Infantry.
        /// </summary>
        /// <summary>⭐ CE-4369 — a MODIFIER bit on a request's layer mask (not a layer: no mesh carries it): the mover is tracked, so the
        /// woods are priced for it rather than closed. Every provider tests layers by bit, so the extra bit selects nothing else.</summary>
        public const uint TrackedModifier = 1u << 8;

        /// <summary>
        /// ⭐ <c>CE-4621</c> MC-2a (MV-5) — modifier bits 9…12: the mover TYPE's authored forest factor, quantised to fifteenths (0 = not authored ⇒ the
        /// class rule above). The provider prices a woods polygon at 1 / factor for such a mover — the SAME per-type table the integrator reads, so a
        /// bike may route through a wood it can drive through. Like <see cref="TrackedModifier"/>, no mesh carries these bits.
        /// </summary>
        public const int WoodsFactorShift = 9;
        public const uint WoodsFactorMask = 0xFu << WoodsFactorShift;

        /// <summary>The quantised forest factor (1…15) of <paramref name="forestFactor"/>, 0 when not authored.</summary>
        /// <summary>
        /// ⭐ <c>CE-4623</c> AB-6 — a MODIFIER bit (13): the mover JUMPS low barriers, so its query filter includes the navmesh's off-mesh jump links
        /// (<see cref="NavPolyFlags.Jump"/>); every other filter excludes them. Set only for a Quadruped whose temperament <c>Jumps</c>.
        /// </summary>
        public const uint JumpModifier = 1u << 13;

        /// <summary>
        /// ⭐ <c>CE-13037</c> (V-2; DESIGN_Earthworks_V_Trench VT-3 / VT-4) — a MODIFIER bit (19, above the side bits 14…18): the mover is ALLOWED TO CLIMB — its filter includes the navmesh's off-mesh CLIMB links over earthwork edges
        /// (<see cref="NavPolyFlags.Climb"/>); every other filter excludes them, so a soldier stays on the boards inside a trench. Set by whoever orders a climb out / a jump in (behaviors, CE-13040); the link's time and exposure are the muscle's.
        /// </summary>
        public const uint ClimbModifier = 1u << 19;

        /// <summary>
        /// ⭐ <c>CE-3721</c> (DESIGN_Link_Traversal LT-4, LT-12) — a MODIFIER bit (20): the mover may take LADDERS — its filter includes the off-mesh ladder links
        /// (<see cref="NavPolyFlags.Ladder"/>). Every PERSON carries it (<see cref="For"/>): a ladder is meant to be used; an animal and a vehicle never do.
        /// </summary>
        public const uint LadderModifier = 1u << 20;

        /// <summary>
        /// ⭐⭐ <c>CE-3824</c> (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §1 R3) — a MODIFIER bit (21): the move MAY SWIM — its filter opens the shore band's water areas
        /// (shallow, wade, swim) and the shore links (<see cref="NavPolyFlags.Shore"/>); every other filter keeps them closed, so a mission-plan platoon takes the bridge and an EQS / placement /
        /// cover point is never in the water. ⭐ The permission itself is <see cref="NavigationIntent.MaySwim"/> (written by the brain, replicated) and <see cref="PathfindingRequestEvent.MaySwim"/>;
        /// a C# node ORDERS a swim / ford, or an embark onto a vessel in the water, by putting this bit on its move's layer mask (the <see cref="ClimbModifier"/> precedent) — the brain turns it into
        /// the intent's bit; the solver puts it back on its query mask. Like the other modifiers, no mesh carries it.
        /// </summary>
        public const uint WaterModifier = 1u << 21;

        /// <summary>
        /// ⭐⭐ <c>CE-3842</c> (📄 docs/designs/naval/DESIGN_Vehicles_In_Water.md VW-5) — bits 22…24: a VEHICLE's water band (<see cref="WaterCrossing.BandOf"/>: 0 none, 1…6 the deepest ford band its
        /// fording depth reaches, 7 it floats), set by <see cref="For"/> from its <see cref="Fdp.Toolkit.Motion.Locomotion"/> (⛔ not from <see cref="VehicleParams"/>, absent where a split cluster builds the
        /// request — CE-3730). The ORDER stays <see cref="WaterModifier"/>; the filter opens the vehicle layer's water by both (<see cref="WaterCrossing.Opens"/>). Like the other modifiers, no mesh carries them.
        /// </summary>
        public const int BandShift = 22;
        public const uint BandMask = 0x7u << BandShift;

        /// <summary>⭐ CE-3842 — the band bits of <paramref name="band"/> (0…7).</summary>
        public static uint BandBits(int band) => band <= 0 ? 0u : (uint)Math.Min(band, WaterCrossing.Floats) << BandShift;

        /// <summary>⭐ CE-3842 — the water band a mask carries (0 = none).</summary>
        public static int BandOf(uint mask) => (int)((mask & BandMask) >> BandShift);

        /// <summary>⭐ <c>CE-3824</c> — does <paramref name="mask"/> open the water (<see cref="WaterModifier"/>)?</summary>
        public static bool MaySwim(uint mask) => (mask & WaterModifier) != 0;

        /// <summary>⭐ <c>CE-3721</c> — the off-mesh link families <paramref name="mask"/> opens (<see cref="NavPolyFlags"/> Jump / Climb / Ladder bits).</summary>
        public static int LinkFlagsOf(uint mask)
            => ((mask & JumpModifier) != 0 ? NavPolyFlags.Jump : 0) | ((mask & ClimbModifier) != 0 ? NavPolyFlags.Climb : 0) | ((mask & LadderModifier) != 0 ? NavPolyFlags.Ladder | NavPolyFlags.Lift : 0);   // ⭐ CE-3615 — a man takes a lift as he takes a ladder

        public static uint WoodsFactorBits(float forestFactor)
            => forestFactor <= 0f ? 0u : (uint)Math.Clamp((int)MathF.Round(forestFactor * 15f, MidpointRounding.AwayFromZero), 1, 15) << WoodsFactorShift;

        /// <summary>The woods cost a mask's factor bits ask for (1 / factor), or 0 when the mask carries none.</summary>
        public static float WoodsCostOf(uint layerMask)
        {
            uint q = (layerMask & WoodsFactorMask) >> WoodsFactorShift;
            return q == 0 ? 0f : 15f / q;
        }

        /// <summary>
        /// ⭐ <c>CE-4624</c> MS-T3 (DESIGN_Minefields.md MR-4, KR-9, KR-13; lane decision R-5047) — the mover's SIDE + 1 (0 = no knowledge applied) in bits 14…18 of the mask: the
        /// mask already travels everywhere a route is asked (the request, the wire, <c>RouteQuery.LayerMask</c>, the solver, the EQS path costs, the danger solve), so the side reaches
        /// the navmesh filter with no new parameter. Like the other modifiers, no mesh carries these bits.
        /// </summary>
        public const int SideShift = 14;
        public const uint SideMask = 0x1Fu << SideShift;

        /// <summary>The side bits of <paramref name="force"/> (a <c>ForceId</c>; &lt; 0 ⇒ none).</summary>
        public static uint SideBits(int force) => force < 0 || force > 30 ? 0u : (uint)(force + 1) << SideShift;

        /// <summary>The side + 1 a mask carries (0 = none).</summary>
        public static byte SidePlus1Of(uint layerMask) => (byte)((layerMask & SideMask) >> SideShift);

        /// <summary>⭐ CE-3743 (unreal-ig's NOTE_UnrealIg_To_Backend_Swim_Order_Unreachable) — is a path request's mask a PERSON's? <see cref="For"/> marks it with <see cref="LadderModifier"/>
        /// only for a Pedestrian on the infantry mesh (by the ONE locomotion rule, CE-3730) — the answer every reader of a request uses (the water splice too);
        /// ⛔ never <c>NavAgentProfile.MobilityProfile</c>, which nothing in production writes.</summary>
        public static bool IsPerson(uint mask) => (mask & LadderModifier) != 0;

        /// <summary>The layer mask of <paramref name="entity"/>'s route requests — ⭐ CE-4624 with its SIDE (so its routes are priced by what its side knows of minefields).</summary>
        public static NavLayerMask For(EntityRepository repo, Entity entity, uint explicitMask)
        {
            var mask = (uint)ForMover(repo, entity, explicitMask);
            // ⭐ CE-3721 (LT-4) — every PERSON walking the infantry mesh may take ladders, whatever his move asks for (an animal or a vehicle never; a
            //   person sent on the vehicle layer by an explicit order keeps that order as it is — a ladder is an infantry link)
            //   ⭐ CE-3730 — "a person" by the ONE locomotion rule (Locomotions.Of: the type's Locomotion, then VehicleParams) — 📐 on a split cluster the path request is built
            //   on a node with no VehicleParams on the body, so the old VehicleParams-only test gave no ladder permission there: a man walked to a ladder's foot and stopped
            if ((mask & (uint)NavLayerMask.Infantry) != 0 && Fdp.Toolkit.Motion.Locomotions.Of(repo, entity) == Fdp.Toolkit.Tkb.Domain.LocomotionClass.Pedestrian)
                mask |= LadderModifier;
            // ⭐⭐ CE-3842 (DESIGN_Vehicles_In_Water VW-5) — a VEHICLE's water band, from its Locomotion (stamped on every node; VehicleParams may be absent here — CE-3730), beside the ladder and
            //   side bits; ⛔ not inside ForMover's VehicleParams branch. An EXPLICIT mask is kept as it is (the ladder rule's precedent: an order names its own layers).
            if (explicitMask == 0 && (mask & (uint)NavLayerMask.Vehicle) != 0 && (mask & BandMask) == 0)
                mask |= BandBits(WaterCrossing.BandOf(Fdp.Toolkit.Motion.Locomotions.FordingDepthM(repo, entity),
                                                      floats: Fdp.Toolkit.Motion.Locomotions.Of(repo, entity) == Fdp.Toolkit.Tkb.Domain.LocomotionClass.Amphibious));
            if ((mask & SideMask) == 0 && repo.IsComponentTypeRegistered<EntityInfo>() && repo.HasComponent<EntityInfo>(entity))
                mask |= SideBits((int)repo.GetComponentRO<EntityInfo>(entity).ForceId);
            return (NavLayerMask)mask;
        }

        private static NavLayerMask ForMover(EntityRepository repo, Entity entity, uint explicitMask)
        {
            if (explicitMask != 0) return (NavLayerMask)explicitMask;
            if (repo.HasComponent<NavAgentProfile>(entity))
            {
                uint preferred = repo.GetComponent<NavAgentProfile>(entity).PreferredLayerMask;
                if (preferred != 0) return (NavLayerMask)preferred;
            }
            if (repo.HasComponent<VehicleParams>(entity))
            {
                var vp = repo.GetComponent<VehicleParams>(entity);
                var cls = vp.Class;
                if (cls == VehicleClass.Pedestrian) return NavLayerMask.Infantry;
                // ⭐ CE-4623 AB-2 (L-A6) — an ANIMAL walks where a man walks (fields, woods, through gaps) and never prefers the road: the
                //   infantry layer. ⛔ Not the vehicle layer (woods closed, roads preferred). A dedicated animal layer is filed for later.
                if (cls == VehicleClass.Quadruped)
                    return Fdp.Toolkit.Animals.AnimalFear.TemperamentOf(repo, entity) is { Jumps: true }
                        ? (NavLayerMask)((uint)NavLayerMask.Infantry | JumpModifier) : NavLayerMask.Infantry;   // ⭐ AB-6 — a jumper may use the jump links
                uint woods = WoodsFactorBits(vp.OffRoadForest);   // ⭐ CE-4621 MC-2a — the type's own forest factor prices the woods
                // ⭐ CE-4369 (R-4190 Q-T1 / Q-T2) — a TRACKED vehicle plans on the vehicle layer with the tracked modifier: woods open to
                //   it at a high cost, closed to a wheeled one (the provider's per-mover filter). The ONE locomotion rule decides.
                return Fdp.Toolkit.Motion.Locomotions.Of(repo, entity) == Fdp.Toolkit.Tkb.Domain.LocomotionClass.Tracked
                    ? (NavLayerMask)((uint)NavLayerMask.Vehicle | TrackedModifier | woods) : (NavLayerMask)((uint)NavLayerMask.Vehicle | woods);
            }
            return repo.HasComponent<VehicleState>(entity) ? NavLayerMask.Vehicle : NavLayerMask.Infantry;
        }
    }
}
