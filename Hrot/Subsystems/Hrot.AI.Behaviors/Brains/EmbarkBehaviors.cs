using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐ <c>CE-1056</c> I-2d (📄 docs/DESIGN_Entity_Interactions.md §7.3) — <c>Embark</c>, a library behaviour (curated C# tree, R-258):
    /// walk to the vehicle and board it. One node, <see cref="EmbarkNodes.Embark"/>. Scope: any unit with a body (a UNIT is refused by
    /// the rules — its members board, R-272).
    /// </summary>
    public static class EmbarkBehavior
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct EmbarkBlackboard
        {
            public EmbarkNodeParams Board;
        }

        /// <summary>The authored contract in (the vehicle by network id), the node's params out (the vehicle on this node).</summary>
        [BehaviorResolver(BehaviorNames.Embark)]
        public static void Resolve(in EmbarkParamsJsonDto authored, ref EmbarkBlackboard block, EntityRepository world, Entity self)
            => block.Board = new EmbarkNodeParams { Vehicle = authored.Vehicle.Ref.Resolve(world), Speed = authored.Speed, Role = authored.Role };   // ⭐ CE-13165 — the seat role

        [Behavior(BehaviorNames.Embark, Classes = new[] { "Infantry", "SecurityForce", "Civilian" } /* CE-6558 */, Params = typeof(EmbarkParamsJsonDto), Fulfils = nameof(Hrot.AI.Behaviors.Orders.OrderKind.Embark), Categories = BehaviorCategory.Infantry | BehaviorCategory.Insurgent | BehaviorCategory.Civilian, Description = "Gets into a vehicle.")]   // ⭐ CE-2134 (moved off the DTO at the merge)
        [BTreeDefinition(BehaviorNames.Embark, Curated = true, Group = "Library/Weapons and vehicles", ParamsType = typeof(EmbarkBlackboard))]
        public static BTreeBuilder<EmbarkBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<EmbarkBlackboard, BTreeContext>()
                .Action(bb => bb.Board, EmbarkNodes.Embark);
    }

    /// <summary>
    /// ⭐ <c>CE-2176</c> (📄 docs/designs/weapons/DESIGN_Weapon_Systems.md §4b, W-B) — <c>ManWeapon</c>, a library behaviour: walk to a crew
    /// weapon system and board its GUNNER seat — manning is boarding (W-B), the same <see cref="EmbarkNodes.Embark"/> node with
    /// <c>Role = Gunner</c>. ⭐ The seat decides the controller (<c>WeaponSystems.ControllerOf</c>: the man in its Gunner seat), so a fire
    /// mission finds the weapon through him. A plain <c>Embark</c> takes a passenger seat (a two-man mortar's loader) and controls nothing.
    /// </summary>
    public static class ManWeaponBehavior
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct ManWeaponBlackboard
        {
            public EmbarkNodeParams Board;
        }

        [BehaviorResolver(BehaviorNames.ManWeapon)]
        public static void Resolve(in ManWeaponParamsJsonDto authored, ref ManWeaponBlackboard block, EntityRepository world, Entity self)
            => block.Board = new EmbarkNodeParams
            {
                Vehicle = authored.Weapon.Ref.Resolve(world), Speed = authored.Speed, Role = Fdp.Toolkit.Behavior.Components.SeatRole.Gunner,
            };

        [Behavior(BehaviorNames.ManWeapon, Classes = new[] { "Infantry", "SecurityForce" } /* CE-6558 */, Params = typeof(ManWeaponParamsJsonDto), Categories = BehaviorCategory.Infantry | BehaviorCategory.Insurgent, Description = "Takes a seat at a weapon and operates it.")]
        [BTreeDefinition(BehaviorNames.ManWeapon, Curated = true, Group = "Library/Weapons and vehicles", ParamsType = typeof(ManWeaponBlackboard))]
        public static BTreeBuilder<ManWeaponBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<ManWeaponBlackboard, BTreeContext>()
                .Action(bb => bb.Board, EmbarkNodes.Embark);
    }

    /// <summary>
    /// ⭐ <c>CE-1056</c> I-2d — <c>Disembark</c>, a library behaviour: leave the vehicle the unit is aboard (beside the hull, at its seat).
    /// One node, <see cref="EmbarkNodes.Disembark"/>; Success at once when not aboard. The squad <c>SquadDismount</c> gives it to each
    /// member aboard (DESIGN_Squad_Tactics §5a).
    /// </summary>
    public static class DisembarkBehavior
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct DisembarkBlackboard
        {
            public DisembarkNodeParams Leave;
        }

        /// <remarks>⭐ CE-1118 H-1 (Airborne Insertion §6.5 D-18) — the exit is authored (<c>{}</c> = step out, as before).</remarks>
        [BehaviorResolver(BehaviorNames.Disembark)]
        public static void Resolve(in DisembarkParamsJsonDto authored, ref DisembarkBlackboard block, EntityRepository world, Entity self)
            => block.Leave = new DisembarkNodeParams
            {
                Exit = authored.Exit, AnchorIndex = authored.AnchorIndex, Landing = authored.Landing,
            };

        [Behavior(BehaviorNames.Disembark, Classes = new[] { "Infantry", "SecurityForce", "Civilian" } /* CE-6558 */, Params = typeof(DisembarkParamsJsonDto), Categories = BehaviorCategory.Infantry | BehaviorCategory.Insurgent | BehaviorCategory.Civilian, Description = "Gets out of a vehicle.")]   // ⭐ CE-1118 — was NoParams (CE-2134)
        [BTreeDefinition(BehaviorNames.Disembark, Curated = true, Group = "Library/Weapons and vehicles", ParamsType = typeof(DisembarkBlackboard))]
        public static BTreeBuilder<DisembarkBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<DisembarkBlackboard, BTreeContext>()
                .Action(bb => bb.Leave, EmbarkNodes.Disembark);
    }
}

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐ <c>CE-2152</c> C-b (C6, R-2011; 📄 docs/DESIGN_Entity_Interactions.md §7.4.10) — <c>CarryCasualty</c>, a library behaviour (curated
    /// C# tree, R-258): walk to a man who is down, take him, bring him to a point, put him down. Three nodes in a sequence —
    /// <see cref="CarryNodes.PickUp"/>, the plain move (<see cref="CgfNodes.Action_WriteMoveToChannel"/>, slowed by the load through
    /// <c>CarryLoad</c>), <see cref="CarryNodes.PutDown"/>. Scope: a soldier type that declares the person carrier (<c>Gen.Carrier.Person</c>);
    /// the rules refuse a casualty who is not down.
    /// </summary>
    public static class CarryCasualtyBehavior
    {
        /// <summary>The arrival radius of the move to the drop point (m).</summary>
        public const float ArrivalRadius = 1.5f;

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        public struct CarryCasualtyBlackboard
        {
            /// <summary>⭐ CE-13328 (MD-3) — the optional treatment before the lift; Seconds 0 ⇒ the node succeeds at once.</summary>
            public TreatCasualtyNodes.TreatParams Treat;
            /// <summary>⭐ CE-13328 — the treatment's own state.</summary>
            public TreatCasualtyNodes.TreatState Treating;
            public PickUpNodeParams Take;
            public CgfNodes.MoveToLocationParams Bring;
            public PutDownNodeParams Leave;
        }

        /// <summary>The authored contract in (the casualty by network id), the nodes' params out.</summary>
        [BehaviorResolver(BehaviorNames.CarryCasualty)]
        public static void Resolve(in CarryCasualtyParamsJsonDto authored, ref CarryCasualtyBlackboard block, EntityRepository world, Entity self)
        {
            block.Take = new PickUpNodeParams
            {
                Casualty = authored.Casualty.Ref.Resolve(world),
                Mode = authored.Carry ? Fdp.Toolkit.Behavior.Components.CarryMode.Carried : Fdp.Toolkit.Behavior.Components.CarryMode.Dragged,
                Speed = authored.Speed,
            };
            // ⭐ An explicit speed (0 would never move: CarKinematicsSystem drives and arrives only with TargetSpeed > 0, :271 / :307);
            //   CarryLoad (C8) cuts the carrier's TOP speed by the mode, so the drag is slow without this node knowing.
            float speed = authored.Speed > 0f ? authored.Speed : CarryNodes.DefaultSpeed;
            block.Bring = new CgfNodes.MoveToLocationParams { X = authored.X, Y = authored.Y, ArrivalRadius = ArrivalRadius, Speed = speed };
            block.Leave = new PutDownNodeParams { Skip = authored.Keep ? (byte)1 : (byte)0 };   // ⭐ CE-2173 slice 3c
            // ⭐ CE-13328 (MD-3) — treat him first when the order asks for it; 0 (the default) leaves every other carry exactly as it was
            block.Treat = new TreatCasualtyNodes.TreatParams { Casualty = block.Take.Casualty, Seconds = authored.TreatSeconds };
            block.Treating = default;
        }

        [Behavior(BehaviorNames.CarryCasualty, Classes = new[] { "Infantry", "SecurityForce" } /* CE-6558 */, Params = typeof(CarryCasualtyParamsJsonDto), Categories = BehaviorCategory.Infantry | BehaviorCategory.Insurgent, Description = "Carries a casualty to safety.")]
        [BTreeDefinition(BehaviorNames.CarryCasualty, Curated = true, Group = "Library/Casualties and engineering", ParamsType = typeof(CarryCasualtyBlackboard))]
        public static BTreeBuilder<CarryCasualtyBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<CarryCasualtyBlackboard, BTreeContext>()
                .Sequence(seq => seq
                    .StatefulAction(bb => bb.Treat, bb => bb.Treating, TreatCasualtyNodes.TreatStep)   // ⭐ CE-13328 (MD-3) — treat BEFORE the lift
                    .Action(bb => bb.Take, CarryNodes.PickUp)
                    .Action(bb => bb.Bring, CgfNodes.Action_WriteMoveToChannel)
                    .Action(bb => bb.Leave, CarryNodes.PutDown));
    }

    /// <summary>
    /// ⭐ <c>CE-2173</c> slice 3 (B10; 📄 docs/designs/air-attack/DESIGN_Air_Operations.md §9) — <c>LoadCasualty</c>, a library behaviour
    /// (curated C# tree): seat the man this soldier carries in a vehicle (<see cref="CarryNodes.LoadCasualty"/>), then board it himself
    /// (<see cref="EmbarkNodes.Embark"/>). <c>SquadEmbark</c> gives it to a member who is carrying somebody.
    /// </summary>
    public static class LoadCasualtyBehavior
    {
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        public struct LoadCasualtyBlackboard
        {
            public LoadCasualtyNodeParams Load;
            public EmbarkNodeParams Board;
        }

        [BehaviorResolver(BehaviorNames.LoadCasualty)]
        public static void Resolve(in LoadCasualtyParamsJsonDto authored, ref LoadCasualtyBlackboard block, EntityRepository world, Entity self)
        {
            var vehicle = authored.Vehicle.Ref.Resolve(world);
            block.Load = new LoadCasualtyNodeParams { Vehicle = vehicle, Speed = authored.Speed };
            block.Board = new EmbarkNodeParams { Vehicle = vehicle, Speed = authored.Speed };
        }

        [Behavior(BehaviorNames.LoadCasualty, Classes = new[] { "Infantry", "SecurityForce" } /* CE-6558 */, Params = typeof(LoadCasualtyParamsJsonDto), Categories = BehaviorCategory.Infantry | BehaviorCategory.Insurgent, Description = "Loads a casualty into a vehicle.")]
        [BTreeDefinition(BehaviorNames.LoadCasualty, Curated = true, Group = "Library/Casualties and engineering", ParamsType = typeof(LoadCasualtyBlackboard))]
        public static BTreeBuilder<LoadCasualtyBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<LoadCasualtyBlackboard, BTreeContext>()
                .Sequence(seq => seq
                    .Action(bb => bb.Load, CarryNodes.LoadCasualty)
                    .Action(bb => bb.Board, EmbarkNodes.Embark));
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13318</c> (Living City S5 row 2, PD-3; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §23.4) — <c>StretcherToVehicle</c>, a library
    /// behaviour: a bearer walks to a man who is DOWN, takes him, carries him to the vehicle, seats him in it and boards it himself.
    /// <para>⭐ THREE EXISTING NODES, no new mechanism — <see cref="CarryNodes.PickUp"/> (<c>CarryCasualty</c>'s own first node), then
    /// <see cref="CarryNodes.LoadCasualty"/> and <see cref="EmbarkNodes.Embark"/> (exactly <c>LoadCasualty</c>'s pair).</para>
    /// <para>⚠ WHY IT EXISTS — measured: <c>LoadCasualty</c>'s node returns <i>Success at once</i> to a bearer carrying nobody, and
    /// <c>CarryCasualty</c> ends by putting the man DOWN at a point. So neither could be ordered to a stretcher party standing over a
    /// casualty at a landing site; this one can, and it is what the air ambulance's Pickup hold waits for.</para>
    /// </summary>
    public static class StretcherToVehicleBehavior
    {
        public struct StretcherToVehicleBlackboard
        {
            public PickUpNodeParams Take;
            public LoadCasualtyNodeParams Load;
            public EmbarkNodeParams Board;
        }

        [BehaviorResolver(BehaviorNames.StretcherToVehicle)]
        public static void Resolve(in StretcherToVehicleParamsJsonDto authored, ref StretcherToVehicleBlackboard block, EntityRepository world, Entity self)
        {
            var vehicle = authored.Vehicle.Ref.Resolve(world);
            block.Take = new PickUpNodeParams
            {
                Casualty = authored.Casualty.Ref.Resolve(world),
                // ⭐ a stretcher party CARRIES by default; Seated means DRAGGED (PickUpNodeParams), which is the wrong picture for a medical lift
                Mode = authored.Drag ? Fdp.Toolkit.Behavior.Components.CarryMode.Seated : Fdp.Toolkit.Behavior.Components.CarryMode.Carried,
                Speed = authored.Speed,
            };
            block.Load = new LoadCasualtyNodeParams { Vehicle = vehicle, Speed = authored.Speed };
            block.Board = new EmbarkNodeParams { Vehicle = vehicle, Speed = authored.Speed };
        }

        [Behavior(BehaviorNames.StretcherToVehicle, Classes = new[] { "Infantry", "SecurityForce", "Civilian" }, Params = typeof(StretcherToVehicleParamsJsonDto),
                  Categories = BehaviorCategory.Infantry | BehaviorCategory.Civilian, Description = "Picks a casualty up and loads him into a vehicle.")]
        [BTreeDefinition(BehaviorNames.StretcherToVehicle, Curated = true, Group = "Library/Casualties and engineering", ParamsType = typeof(StretcherToVehicleBlackboard))]
        public static BTreeBuilder<StretcherToVehicleBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<StretcherToVehicleBlackboard, BTreeContext>()
                .Sequence(seq => seq
                    .Action(bb => bb.Take, CarryNodes.PickUp)
                    .Action(bb => bb.Load, CarryNodes.LoadCasualty)
                    .Action(bb => bb.Board, EmbarkNodes.Embark));
    }
}
