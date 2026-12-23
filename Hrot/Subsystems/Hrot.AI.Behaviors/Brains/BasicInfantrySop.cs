using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Perception.Events;
using Hrot.Map.Definitions.Behavior;
using static Hrot.AI.Behaviors.Brains.TreeNodeIds;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-1410</c> (R-1042) — <c>BasicInfantrySop</c>, a soldier's standing orders (CE-2080), as a C#-built tree: node for node the
    /// retired <c>Assets/BTrees/Library/Sop/BasicInfantrySop.btree.json</c>, its ids, titles and comments kept. A reaction table: each row is
    /// condition(s) → React; the idle row is last.
    /// </summary>
    public static class BasicInfantrySop
    {
        /// <summary>The tree's tuning — the variables the asset's blackboard carried, with their defaults (its constructor, R-3002).</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct Blackboard
        {
            public SopSenseParams AirSense;
            public SopSenseParams HitSense;
            public SopSenseParams ThreatSense;
            public SopRoeParams HoldFire;
            public EngageAircraftParams AirDefence;
            public SopSenseParams NearMissSense;

            public Blackboard()
            {
                AirSense      = new SopSenseParams { Kind = SensorChange.AirThreat,   Seconds = 3f };
                HitSense      = new SopSenseParams { Kind = SensorChange.Hit,         Seconds = 3f };
                ThreatSense   = new SopSenseParams { Kind = SensorChange.FirstThreat, Seconds = 3f };
                HoldFire      = new SopRoeParams { Fire = RoeFire.HoldFire };
                AirDefence    = new EngageAircraftParams { ClearSeconds = 10f, MinElevationDeg = 80f };
                NearMissSense = new SopSenseParams { Kind = SensorChange.NearMiss,    Seconds = 3f };
            }
        }

        /// <summary>An SOP takes no params (CE-2132): its variables are baked tuning, and a payload with fields is refused.</summary>
        [BehaviorResolver(BehaviorNames.BasicInfantrySop)]
        public static unsafe void Resolve(string json, byte* memory, int capacity, EntityRepository world, Entity self)
            => BehaviorParams.RequireNoStoredFields(json, BehaviorNames.BasicInfantrySop, typeof(NoParams).FullName!);

        private const string FightFromCoverWhy =
            "CE-2331 (AQ98 A/B, R-2070): fights from cover (PeekAndFire, per the ROE) and ends after 8 s quiet in cover, so the task resumes.";

        [Behavior(BehaviorNames.BasicInfantrySop, Classes = new[] { "Infantry", "SecurityForce" } /* CE-6558 */, Params = typeof(NoParams))]
        [BTreeDefinition(BehaviorNames.BasicInfantrySop, AssetId = "a2080000-0000-0000-0000-000000000001", Curated = true, Group = "Library/Sop",
            ParamsType = typeof(Blackboard))]
        public static BTreeBuilder<Blackboard, BTreeContext> Build()
            => new BTreeBuilder<Blackboard, BTreeContext>()
            .Selector(rows => rows
                .Sequence(row => row
                    .Condition(FireFromSeatBehavior.EnemyInArc, Id("c3454000-0000-0000-0000-000000000002"))
                        .Label("On a firing seat, enemy in its arc")
                    .Condition(CoverFightConditions.NoTask, Id("c3454000-0000-0000-0000-000000000003"))
                        .Label("No task")
                    .Condition(CoverFightConditions.MayFire, Id("c3454000-0000-0000-0000-000000000004"))
                        .Label("May fire (ROE)")
                    .React(BehaviorNames.FireFromSeat, ReactionUrgency.Contact, Id("c3454000-0000-0000-0000-000000000005"))
                        .Label("React: FireFromSeat"),
                    Id("c3454000-0000-0000-0000-000000000001"))
                    .Label("Firing seat + enemy in its arc, no task → fire from the seat")
                    .Comment("CE-3454 (Motorcycle PF-3): a man in an open firing seat (a pillion, a mounted archer, a pickup-bed rifleman) engages on his own — above 'under command' and 'aboard', because neither his unit's plays nor the vehicle fire HIS weapon. An order (a drive-by's FireAtTarget) is a task, so it keeps the fire.")
                .Sequence(row => row
                    .Condition(PassengerUnderFireBehavior.UnderFireInACabin, Id("c3761000-0000-0000-0000-000000000002"))
                        .Label("In a cabin, the vehicle or he shot at (3 s)")
                    .React(BehaviorNames.PassengerUnderFire, ReactionUrgency.UnderFire, Id("c3761000-0000-0000-0000-000000000003"))
                        .Label("React: PassengerUnderFire"),
                    Id("c3761000-0000-0000-0000-000000000001"))
                    .Label("In a bus under fire → to the floor, out by the far door")
                    .Comment("CE-3761 (Fighting_Aboard §11e J): above 'under command' and 'aboard' — nobody waits for an order to get off a bus being shot to pieces. Only a vehicle with a cabin and doors: a truck's bed, a helicopter and an APC keep their squads' own dismount.")
                .Sequence(row => row
                    .Condition(FireFromSeatBehavior.FightFromDeck, Id("c1314800-0000-0000-0000-000000000002"))
                        .Label("Standing on a deck, an enemy seen or rounds close")
                    .Condition(FireFromSeatBehavior.NoTaskButAReaction, Id("c1314800-0000-0000-0000-000000000003"))
                        .Label("No task")
                    .Condition(CoverFightConditions.MayFire, Id("c1314800-0000-0000-0000-000000000004"))
                        .Label("May fire (ROE)")
                    .React(BehaviorNames.FireFromSeat, ReactionUrgency.Contact, Id("c1314800-0000-0000-0000-000000000005"))
                        .Label("React: FireFromSeat"),
                    Id("c1314800-0000-0000-0000-000000000001"))
                    .Label("Standing aboard + a fight → fight over the side")
                    .Comment("CE-13148 (Fighting_Aboard §11e K): a man on a boat's deck, in a landing craft's well or in a bus has no cover to run to — he crouches behind the side, fires over it and ducks. Above 'under command': his unit's plays cannot move him either while he rides.")
                .Condition(SopConditions.UnderCommand, Id("c2080000-0000-0000-0000-0000000000c1"))
                    .Label("Under command → his unit reacts for him")
                    .Comment("CE-2322 (AQ97 A, R-2062): true = the row wins and nothing is ordered — a man under a live commander gets his reactions from his unit (its SOP, its plays); with no commander (or his commander out of the fight) the rows below are his.")
                .Condition(SopConditions.Aboard, Id("c2080000-0000-0000-0000-0000000000c2"))
                    .Label("Aboard a vehicle → the vehicle decides")
                    .Comment("CE-2322 (AQ97, as built): a crewman in his seat or a passenger — his seat and the vehicle's behaviour decide, not his own rows.")
                .Sequence(row => row
                    .Condition(bb => bb.AirSense, SopConditions.SensedFresh, Id("c2080000-0000-0000-0000-0000000000a2"))
                        .Label("Air threat (fresh, 3 s)")
                    .Condition(bb => bb.AirDefence, AirDefenceNodes.CanEngageAir, Id("c2080000-0000-0000-0000-0000000000a3"))
                        .Label("Can engage aircraft")
                    .React(BehaviorNames.EngageAircraft, ReactionUrgency.UnderFire, Id("c2080000-0000-0000-0000-0000000000a4"))
                        .Label("React: EngageAircraft"),
                    Id("c2080000-0000-0000-0000-0000000000a1"))
                    .Label("Aircraft + an air-defence weapon → engage")
                    .Comment("CE-2191 (Air Ops §7f): a unit that carries or controls an air-defence weapon (a SAM launcher, a gun elevating ≥ 80°) stands and fires at the aircraft; every other unit falls through to its old rows.")
                .Sequence(row => row
                    .Condition(GroundFightConditions.NotInAGroundFight, Id("c7029000-0000-0000-0000-000000000023"))
                        .Label("Not in a ground fight (hit / near miss / contact within 10 s)")
                        .Comment("CE-13057 (R-4416, Trench Fighting §13.2): a man in a ground fight keeps fighting; a drone heard overhead does not pull him out of it. (A drone ATTACKING him is a later top row, CE-13057 ②.)")
                    .Condition(bb => bb.AirSense, SopConditions.SensedFresh, Id("c7029000-0000-0000-0000-000000000021"))
                        .Label("Air threat (fresh, 3 s)")
                    .React(BehaviorNames.ShelterFromAir, ReactionUrgency.UnderFire, Id("c7029000-0000-0000-0000-000000000022"))
                        .Label("React: ShelterFromAir"),
                    Id("c7029000-0000-0000-0000-000000000020"))
                    .Label("Drone → take cover")
                    .Comment("CE-7029 (City Battle R-1d): a LONE man under a drone takes overhead cover (else keeps moving) — the vehicle's own reaction (BasicVehicleSop's row). A man under command never gets here: his squad's SOP shelters him (SquadShelterFromAir).")
                .Sequence(row => row
                    .Condition(bb => bb.HitSense, SopConditions.SensedFresh, Id("c2080000-0000-0000-0000-000000000011"))
                        .Label("Hit (fresh, 3 s)")
                    .React(BehaviorNames.FightFromCover, ReactionUrgency.Hit, Id("c2080000-0000-0000-0000-000000000012"))
                        .Label("React: FightFromCover")
                        .Comment(FightFromCoverWhy + " Stand-in reaction — swap for your project's take-cover behaviour in the picker."),
                    Id("c2080000-0000-0000-0000-000000000010"))
                    .Label("Hit → fight from cover")
                .Sequence(row => row
                    .Condition(bb => bb.NearMissSense, SopConditions.SensedFresh, Id("c2080000-0000-0000-0000-000000000016"))
                        .Label("Near miss (fresh, 3 s)")
                    .React(BehaviorNames.FightFromCover, ReactionUrgency.UnderFire, Id("c2080000-0000-0000-0000-000000000017"))
                        .Label("React: FightFromCover")
                        .Comment(FightFromCoverWhy + " CE-2322 (AQ97 B): rounds passing near him are reason enough."),
                    Id("c2080000-0000-0000-0000-000000000015"))
                    .Label("Shot at (near miss) → fight from cover")
                .Sequence(row => row
                    .Condition(bb => bb.ThreatSense, SopConditions.SensedFresh, Id("c2080000-0000-0000-0000-000000000021"))
                        .Label("First threat (fresh, 3 s)")
                    .Condition(bb => bb.HoldFire, SopConditions.RoeFireAtMost, Id("c2080000-0000-0000-0000-000000000022"))
                        .Label("ROE ≤ HoldFire")
                    .React(BehaviorNames.FallBack, ReactionUrgency.Contact, Id("c2080000-0000-0000-0000-000000000023"))
                        .Label("React: FallBack"),
                    Id("c2080000-0000-0000-0000-000000000020"))
                    .Label("Contact + hold fire → withdraw")
                .Condition(CoverFightConditions.TaskRunsTheFight, Id("c3577000-0000-0000-0000-0000000000c1"))
                    .Label("The task already runs the fight → nothing to add")
                    .Comment("CE-3577 (CE-4975's shape, the vehicle SOP's row): true = the row wins and nothing is ordered — an attack order (PersonAttack: CombatPosture with the target named, assault on) already halts, takes cover and fires, so the contact row below could only pause it and lose the target. Read from the task's declared conduct, not a name list. Self-defence stays: the hit and near-miss rows are ABOVE this row; the hold-fire withdraw row too. Measured (backend, a lone rifleman on an attack): FightFromCover replaced the attack at 0.75 s and the target was not down in 120 s.")
                .Sequence(row => row
                    .Condition(bb => bb.ThreatSense, SopConditions.SensedFresh, Id("c2080000-0000-0000-0000-000000000031"))
                        .Label("First threat (fresh, 3 s)")
                    .React(BehaviorNames.FightFromCover, ReactionUrgency.Contact, Id("c2080000-0000-0000-0000-000000000032"))
                        .Label("React: FightFromCover")
                        .Comment(FightFromCoverWhy),
                    Id("c2080000-0000-0000-0000-000000000030"))
                    .Label("Contact → fight from cover")
                .Sequence(row => row
                    .Condition(CoverFightConditions.EnemyInSight, Id("c2331000-0000-0000-0000-000000000002"))
                        .Label("Enemy in sight (seen within 1 s)")
                    .Condition(CoverFightConditions.NoTask, Id("c2331000-0000-0000-0000-000000000003"))
                        .Label("No task")
                    .Condition(CoverFightConditions.MayFire, Id("c2331000-0000-0000-0000-000000000005"))
                        .Label("May fire (ROE)")
                        .Comment("CE-3306: FightFromCover fights, so it runs only where the ROE lets him fire; under Hold Fire the withdraw row decides (D5).")
                    .React(BehaviorNames.FightFromCover, ReactionUrgency.Contact, Id("c2331000-0000-0000-0000-000000000004"))
                        .Label("React: FightFromCover"),
                    Id("c2331000-0000-0000-0000-000000000001"))
                    .Label("Enemy in sight, no task → fight from cover")
                    .Comment("CE-2332 (AQ98 C, R-2070): a man nobody gave anything to do engages an enemy he sees from where he is — never Idle with an enemy in sight.")
                .Sequence(row => row
                    .Condition(CoverFightConditions.InAHoleKnowingAnEnemy, Id("c3586000-0000-0000-0000-000000000002"))
                        .Label("In a fighting position, an enemy known (seen or heard)")
                    .Condition(CoverFightConditions.NoTask, Id("c3586000-0000-0000-0000-000000000003"))
                        .Label("No task")
                    .Condition(CoverFightConditions.MayFire, Id("c3586000-0000-0000-0000-000000000005"))
                        .Label("May fire (ROE)")
                    .React(BehaviorNames.FightFromCover, ReactionUrgency.Contact, Id("c3586000-0000-0000-0000-000000000004"))
                        .Label("React: FightFromCover"),
                    Id("c3586000-0000-0000-0000-000000000001"))
                    .Label("In a fighting position, an enemy known, no task → fight from it")
                    .Comment("CE-3586: down in his hole he cannot see the enemy he saw or hears — knowing is enough; he fights from the hole (down below the lip, up over it to fire, CE-13010). Measured: the hide took his sight away, the fight ended at once, and he sat Idle under fire.")
                .DoWhenIdle(BehaviorNames.Idle, Id("c2080000-0000-0000-0000-000000000040"))
                    .Label("Idle: Idle")
                    .Comment("What the unit does with no order."),
                Id("c2080000-0000-0000-0000-000000000002"))
                .Label("Rows — first true wins")
                .Comment("A reaction table: each row is condition(s) → React; the idle row is last. Row order picks WHICH reaction; urgency decides whether it may interrupt what already runs (R-199).");
    }
}
