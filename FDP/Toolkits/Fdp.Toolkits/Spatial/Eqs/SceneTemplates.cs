namespace Fdp.Toolkit.Spatial.Eqs
{
    // ⭐⭐ CE-13322 (📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §9.1, PLAN_Living_City SP-3, R-4456) — the scene plan's PLACES as EQS
    //   templates. The context every one reads: slot 1 (entity or ContextPoint1) = the SCENE (the burning room for the engine stand) · SearchRadius = the OUTER
    //   ring · KeepOutRadius = the HAZARD (SceneHazard) · slot 2 = the preferred place (the responders' station; a vehicle's role) · slot 0 = the asking vehicle
    //   (its hull is what must fit) · EqsContextPoints = the casualty lane. The planner turns the answers into marker entities (IR-37).

    /// <summary>⭐ THE RENDEZVOUS POINT: a road point 50 m or more outside the outer ring, toward the responders' station (slot 2), upwind, with room for three vehicles.</summary>
    [EqsTemplate(AssetId)]
    public static class FindRendezvous
    {
        public const string AssetId = "5d0a4c1e-7b36-4f0e-9c52-0f6a1e133221";
        public const uint BlueprintId = 0x330F2B83u;

        public static EqsQueryTemplate Build(IEqsTemplateBuilder b) => new EqsQueryTemplate
        {
            BlueprintId   = BlueprintId,
            Generator     = new RoadPointsGenerator { BeyondMetres = 50f, DepthMetres = 150f, HullLengths = 3f },
            FilterCheap   = new IEqsTest[] { new HazardTest() },
            ScoreCheap    = new IEqsTest[]
            {
                new DotProductTest { PivotSlot = 1, ReferenceSlot = 2, PreferredDot = 1f, Weight = 1f },
                new UpwindScoreTest { Weight = 0.5f },
                new DistanceScoreTest { FromSlot = 1, ScaleMetres = 500f, Weight = 0.5f },
            },
            MaxCandidates = 128,
        };
    }

    /// <summary>⭐ THE CASUALTY CLEARING STATION: open ground inside the outer ring, outside the hazard and every fire, a road within 30 m, nobody on it; near the
    /// casualties, upwind.</summary>
    [EqsTemplate(AssetId)]
    public static class FindCasualtyClearingStation
    {
        public const string AssetId = "5d0a4c1e-7b36-4f0e-9c52-0f6a1e133222";
        public const uint BlueprintId = 0x340F2D16u;

        public static EqsQueryTemplate Build(IEqsTemplateBuilder b) => new EqsQueryTemplate
        {
            BlueprintId     = BlueprintId,
            Generator       = new DonutGenerator { AnchorSlot = 1, Rings = 6, PointsPerRing = 24, InnerFraction = 0.1f },
            FilterCheap     = new IEqsTest[] { new HazardTest() },
            FilterExpensive = new IEqsTest[] { new OpenGroundTest { ClearMetres = 5f }, new PeopleClearTest(), new RoadNearTest { WithinMetres = 30f } },
            ScoreCheap      = new IEqsTest[] { new NearCasualtiesScoreTest(), new UpwindScoreTest { Weight = 0.5f } },
            MaxCandidates   = 144,
        };
    }

    /// <summary>⭐ A VEHICLE'S STAND: a road point inside the outer ring, outside the hazard, its hull fitting along the road, nobody under it, off the casualty
    /// lane; nearest the role's place (slot 2: the loading point for an ambulance, its cordon crossing for a police car).</summary>
    [EqsTemplate(AssetId)]
    public static class FindVehicleStand
    {
        public const string AssetId = "5d0a4c1e-7b36-4f0e-9c52-0f6a1e133223";
        public const uint BlueprintId = 0x350F2EA9u;

        public static EqsQueryTemplate Build(IEqsTemplateBuilder b) => new EqsQueryTemplate
        {
            BlueprintId     = BlueprintId,
            Generator       = new RoadPointsGenerator { HullLengths = 1f },
            FilterCheap     = new IEqsTest[] { new HazardTest() },
            FilterExpensive = new IEqsTest[] { new PeopleClearTest { CoverHull = true }, new OffLaneTest() },
            ScoreCheap      = new IEqsTest[] { new DistanceScoreTest { FromSlot = 2, ScaleMetres = 200f } },
            MaxCandidates   = 128,
        };
    }

    /// <summary>⭐ THE FIRE ENGINE'S STAND: a vehicle's stand from which the ROOF MONITOR's water lands inside the burning room (slot 1 = the fire);
    /// <see cref="EqsSensor.SearchRadius"/> = the monitor's reach.</summary>
    [EqsTemplate(AssetId)]
    public static class FindEngineStand
    {
        public const string AssetId = "5d0a4c1e-7b36-4f0e-9c52-0f6a1e133224";
        public const uint BlueprintId = 0x360F303Cu;

        /// <summary>The height the monitor's water leaves at.</summary>
        /// <remarks>
        /// ⭐⭐ <c>CE-13350</c> (R-4459 / R-4460) — the stream SPEED is gone from here. It was <c>32f</c>, a DRIFTED SECOND COPY of the catalogue's
        /// <c>MunitionTkbCatalog.MonitorStreamMps</c> (<b>24.3</b> m/s), and its only user was the <c>StreamLandsInsideTest</c> filter this row drops.
        /// ⇒ ⭐ the duplicate resolved itself by deleting the copy, not by syncing two numbers (CLAUDE.md: one implementation per concept).
        /// </remarks>
        public const float MonitorHeightM = 2.8f;

        public static EqsQueryTemplate Build(IEqsTemplateBuilder b) => new EqsQueryTemplate
        {
            BlueprintId     = BlueprintId,
            Generator       = new RoadPointsGenerator { HullLengths = 1f },
            FilterCheap     = new IEqsTest[] { new HazardTest() },
            // ⭐⭐ CE-13350 (R-4460) — the StreamLandsInsideTest FILTER is GONE. It demanded the stream land INSIDE the burning room, and on living-town
            //   that left NO legal stand at all (backend measured it, DECISIONS_Backend CE-13322). 🔒 The user: "spraying water on the house should
            //   somehow suppress the fire, no matter where the water actually lands" ⇒ water on the outside now douses at half strength
            //   (FireDousing.ExteriorShare), so a stand no longer has to thread a window.
            // ⭐ HazardTest STAYS at 15 m (SP-4, R-4459: "is 2 meters from the big fire safe?" → "yes, keep 15 m").
            FilterExpensive = new IEqsTest[] { new PeopleClearTest { CoverHull = true }, new OffLaneTest() },
            ScoreCheap      = new IEqsTest[] { new DistanceScoreTest { FromSlot = 1 } },
            MaxCandidates   = 64,
        };
    }
    /// <summary>
    /// ⭐⭐ <c>CE-13316</c> (IR-26 / SD-13; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §24) — A PATROL'S NEXT ROAD POINT: a point on the
    /// road network inside the car's district (slot 1 = his station), scored AWAY from where he is now so a patrol works its district instead of circling one
    /// corner of it. ⭐ The same <see cref="RoadPointsGenerator"/> the rendezvous uses — ⛔ no second road generator.
    /// </summary>
    [EqsTemplate(AssetId)]
    public static class FindPatrolRoadPoint
    {
        public const string AssetId = "5d0a4c1e-7b36-4f0e-9c52-0f6a1e133231";
        public const uint BlueprintId = 0x360F3012u;

        public static EqsQueryTemplate Build(IEqsTemplateBuilder b) => new EqsQueryTemplate
        {
            BlueprintId   = BlueprintId,
            Generator     = new RoadPointsGenerator { BeyondMetres = 0f, DepthMetres = 400f, HullLengths = 1f },
            // ⭐ far from the car itself (slot 0): the next leg is somewhere else in the district, never the kerb he is standing on
            //   ⛔ CE-13487 — PreferFar was never set, so NEAREST won: a patrol hopped 40 m to and fro beside the car it had stopped (lc-showcase-traffic-stop, the user, live: "they keep circling in ovals"). 800 m: across the widest district
            ScoreCheap    = new IEqsTest[] { new DistanceScoreTest { FromSlot = 0, PreferFar = true, ScaleMetres = 800f, Weight = 1f } },
            MaxCandidates = 128,
        };
    }

}
