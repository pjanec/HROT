using System;
using Fdp.Core;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Motion
{
    /// <summary>
    /// ⭐ CE-2168 (docs/designs/motion-models/DESIGN_Motion_Domains.md MD-C) — ONE body's motion for one frame: what a motion model
    /// reads and writes. The model owns the body's position, velocity and Z (MD-G); its own state and parameters it reads through
    /// <see cref="World"/> by <see cref="Self"/>.
    /// </summary>
    public ref struct MotionFrame
    {
        public Entity Self;
        public EntityRepository World;
        public ref SimTransform Transform;
        public ref SimVelocity Velocity;
        /// <summary>⭐ Air Ops slice 2 — the terrain the body flies over (null ⇒ flat ground at 0): heights for a route, and the
        /// ground a landing sets down on.</summary>
        public Fdp.Toolkit.World.IWorldQuery? Terrain;
        /// <summary>⭐ <c>CE-13094</c> part 2 (NV-3, NV-5) — the water a surface body floats on: the terrain's water bodies (null ⇒ no water), the
        /// global sea state and the sim time (s) the wave term is evaluated at (<c>WaterSurface.HeightAt</c>). Set by <c>NavalMotionSystem</c>.</summary>
        public Fdp.Toolkit.Terrain.TerrainWorld? Water;
        public Fdp.Toolkit.Terrain.SeaState Sea;
        public double Time;
        /// <summary>⭐ <c>CE-5088</c> — this tick's vessel boxes (the one open-water detour's table); null ⇒ none. Set by <c>NavalMotionSystem</c>.</summary>
        public Fdp.Toolkit.Navigation.VesselBoxes? Vessels;

        /// <summary>The ground height under (x, y).</summary>
        public readonly float Ground(float x, float y) => Terrain?.GroundHeightAt(x, y) ?? 0f;

        /// <summary>
        /// ⭐⭐ <c>CE-14004</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §3 SA-R1) — THE SURFACE under (x, y) nearest
        /// <paramref name="zHint"/>: a MOVING BUILDING'S DECK (a carrier's flight deck, a ship's helipad), a roof, or the ground — whatever is
        /// highest at or below the hint. Asked by the LANDING, RESTING and TAKE-OFF paths, where "the ground" means "the thing I set down on".
        /// <para>⛔ <see cref="Ground"/> STAYS for cruise and terrain-following AGL: a flyer at 2 km does not care what is on a deck, and this
        /// costs more (R-2084 — nothing per-frame per-entity that need not be). The split is by QUESTION, not by caller.</para>
        /// <para>⭐ No plumbing: <c>WorldQuery.Of</c> already hands the model a <c>TerrainWorldQuery</c> whose <c>Doors</c> carry the frame
        /// poses, and its <see cref="Fdp.Toolkit.World.IWorldQuery.SurfaceZ"/> consults them.</para>
        /// </summary>
        public readonly float Surface(float x, float y, float zHint) => Terrain?.SurfaceZ(x, y, zHint) ?? 0f;

        public MotionFrame(EntityRepository world, Entity self, ref SimTransform transform, ref SimVelocity velocity)
        {
            World = world;
            Self = self;
            Transform = ref transform;
            Velocity = ref velocity;
            Terrain = null;
            Water = null;
            Sea = default;
            Time = 0d;
            Vessels = null;
        }
    }

    /// <summary>
    /// ⭐ CE-2168 (MD-C, MD-D) — how one <see cref="LocomotionClass"/> moves, under the SAME two commands every mover takes: the
    /// behaviour's <see cref="NavigationIntent"/> (autonomous) and a possessing operator's <see cref="ManualDrive"/> (manual).
    /// A new mover is a new model + a <see cref="MotionModelTable"/> row, never a branch in someone else's system.
    /// </summary>
    public interface IMotionModel
    {
        LocomotionClass Class { get; }

        /// <summary>Follow the behaviour's intent (a 3-D point, a speed); report arrival on the body's <c>NavigationStatus</c>.</summary>
        void Autonomous(ref MotionFrame frame, in NavigationIntent intent, float dt);

        /// <summary>Follow the operator's axes (<see cref="ManualDrive"/>).</summary>
        void Manual(ref MotionFrame frame, in ManualDrive drive, float dt);
    }

    /// <summary>
    /// ⭐ CE-2168 (MD-C, MD-H) — the class → model table. A domain's module only SCHEDULES its classes' models through it.
    /// v1 holds the air row (<see cref="LocomotionClass.Rotorcraft"/>); the ground classes still run <c>CarKinematicsSystem</c> (their
    /// two-model refactor is its own slice) and answer null; <see cref="LocomotionClass.FixedWing"/>, <see cref="LocomotionClass.Surface"/>
    /// and <see cref="LocomotionClass.Amphibious"/> FAIL LOUDLY until built.
    /// </summary>
    public static class MotionModelTable
    {
        private static readonly IMotionModel Rotorcraft = new RotorcraftModel();
        private static readonly IMotionModel FixedWing = new FixedWingModel();   // ⭐ Air Ops slice 4
        private static readonly IMotionModel Rope = new RopeSlideModel();          // ⭐ airborne insertion B-2
        private static readonly IMotionModel Parachute = new ParachuteModel();     // ⭐ airborne insertion B-2
        private static readonly IMotionModel Bird = new BirdFlightModel();         // ⭐ CE-4623 AB-2 (AR-2) — a bird, never an aircraft
        private static readonly IMotionModel Boat = new NavalMotionModel();        // ⭐ CE-13094 part 2 (NV-8) — a surface vessel
        private static readonly IMotionModel Submarine = new NavalMotionModel(LocomotionClass.Subsurface);   // ⭐ CE-19010 (US-1, F-1) — the same model, with its depth step

        private static readonly IMotionModel SeaAnimal = new SeaAnimalMotionModel();   // ⭐ CE-13481 — a dolphin, a shark

        /// <summary>The model of <paramref name="c"/>; null for a ground class (CarKinematics moves it in v1).</summary>
        /// <exception cref="NotSupportedException">a class whose model is not built yet.</exception>
        public static IMotionModel? Model(LocomotionClass c) => c switch
        {
            LocomotionClass.Rotorcraft => Rotorcraft,
            LocomotionClass.FixedWing => FixedWing,
            LocomotionClass.Rope => Rope,
            LocomotionClass.Parachute => Parachute,
            LocomotionClass.Bird => Bird,
            LocomotionClass.Surface => Boat,
            LocomotionClass.Subsurface => Submarine,
            LocomotionClass.SeaAnimal => SeaAnimal,
            // ⭐ CE-4623 AB-2 — a Quadruped is a GROUND body: CarKinematics moves it (its own preset, VehicleClass.Quadruped)
            // ⭐ CE-3856 (DESIGN_Vehicles_In_Water VW-10, A-1) — an AMPHIBIAN is a ground body too: CarKinematics moves it, afloat by HullFloat (A-2) — ⛔ never NavalMotionModel (two plans for one body)
            LocomotionClass.Pedestrian or LocomotionClass.Wheeled or LocomotionClass.Tracked or LocomotionClass.Quadruped or LocomotionClass.Amphibious or LocomotionClass.Unknown => null,
            _ => throw new NotSupportedException(
                $"no motion model for {c} yet (DESIGN_Motion_Domains.md MD-H: Amphibious is a table row until built)"),
        };
    }
}
