namespace Fdp.Toolkit.Navigation
{
    /// <summary>
    /// ⭐⭐ <c>CE-13128</c> (SR-6; 📄 docs/designs/naval/DESIGN_Water_And_Boats.md §9g NB-3 / NB-4) — the boats' DRAUGHT CLASSES: each is one navmesh layer baked
    /// from the water where it is at least the class's draught deep, eroded from the bank by half the class's widest beam; a hull plans on the SHALLOWEST class
    /// its draught fits (<see cref="LayerFor"/>). The ONE table the bake (<c>RecastNavmeshFactory</c>) and the planner (the naval motion node) read.
    /// <para>⚠ Deviation from SR-6's "1.0 m small craft": the Swift draws 1.25 m and the landing craft 1.45 m — on a 1 m layer they would plan through water
    /// their own bow check refuses (aground on their own path). The small class is 1.5 m.</para>
    /// </summary>
    public static class NavalClasses
    {
        /// <summary>The small craft's class (<see cref="NavLayerMask.Naval"/>): speedboats, patrol boats, landing craft — water at least this deep (m).</summary>
        public const float SmallCraftDraughtM = 1.5f;
        /// <summary>Half the widest small craft's beam (the landing craft, 4.9 m): the small craft's layer keeps this far from the bank (m).</summary>
        public const float SmallCraftClearanceM = 2.5f;
        /// <summary>The ships' class (<see cref="NavLayerMask.Ship"/>): water at least this deep (m).</summary>
        public const float ShipDraughtM = 4.0f;
        /// <summary>⭐ CE-5115 — water a hull needs under its draught before an authored leg is warned about (m).</summary>
        public const float UnderKeelM = 0.3f;
        /// <summary>Half a ship's beam (a ~60 m patrol / support ship, ~12 m): the ships' layer keeps this far from the bank (m).</summary>
        public const float ShipClearanceM = 6.0f;
        /// <summary>⭐ CE-3870 (📄 docs/designs/naval/DESIGN_Vehicles_In_Water.md VW-12) — an AMPHIBIAN's class on the open-water route: at least its float depth (the AAV7's 1.1 m).</summary>
        public const float AmphibianDraughtM = WaterCrossing.FloatDepthM;
        /// <summary>⭐ CE-3870 (VW-12) — half the AAV7's beam (m): the open-water route keeps this far from the shallows.</summary>
        public const float AmphibianClearanceM = 1.7f;
        /// <summary>
        /// ⭐ CE-13127 — the step a boat's layer crosses where two water bodies meet at different levels (m): every body's water is flat at ITS level, so a
        /// river split into reaches steps down by its fall over each (📐 the Vltava at Štěchovice: 0.78 m and 1.08 m) — a boat goes on; a dam (metres) stops it.
        /// </summary>
        public const float BodyStepM = 1.5f;

        /// <summary>The layer a hull drawing <paramref name="draughtM"/> plans on: the small craft's when it fits, else the ships'.</summary>
        public static NavLayerMask LayerFor(float draughtM) => draughtM <= SmallCraftDraughtM ? NavLayerMask.Naval : NavLayerMask.Ship;

        /// <summary>The draught a class's layer was baked for (m).</summary>
        public static float DraughtOf(NavLayerMask layer) => layer == NavLayerMask.Ship ? ShipDraughtM : SmallCraftDraughtM;
    }
}
