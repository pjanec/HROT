using System;
using System.Linq;
using Fdp.Core;
using Fdp.Network.Cyclone.Systems;
using Fdp.Toolkit.Replication.Attributes;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Patching;
using Xunit;

namespace Hrot.SimHost.Tests;

/// <summary>
/// ⭐⭐⭐ <b><c>Q59-E</c> — the guard that makes deleting FDP's descriptor vocabulary SAFE.</b>
///
/// <para>📄 <c>docs/blueprints/Architect_Question_59_…md</c> §7 · §9.3.</para>
///
/// <para>🔴🔴 <b>THE RISK THIS FILE EXISTS TO CONTAIN.</b> Dirty-marking used to come from a compile-time
/// constant in the JSON routing table. It now comes from a map populated at RUNTIME from the network layer's
/// translators. ⇒ ⛔ <b>if that population ever fails to happen, entity renames stop republishing —
/// silently, with no exception</b>, which is <c>AX-015</c> all over again. ⭐ So the wiring is railed, not
/// trusted.</para>
///
/// <para>⭐⭐ <b>Two independent claims:</b> ① the wiring happens WITHOUT any host remembering to call it
/// *(the <c>CycloneEgressSystem</c> hook)*; ② every component the attribute vocabulary writes is COVERED by
/// some translator — 📌 the invariant that replaces the design's too-broad *"every translator must
/// declare <c>TargetComponentIds</c>"*.</para>
/// </summary>
public class TheDescriptorMapIsWiredTests
{
    // ══ ① the wiring cannot be forgotten ══════════════════════════════════════════

    /// <summary>
    /// ⭐⭐⭐ <b>Executing a <see cref="CycloneEgressSystem"/> populates the world's map — no host call.</b>
    ///
    /// <para>⭐⭐ This is the "assert on the CONSTRUCTED OBJECT" rail. ⛔ Asserting that some registrar's
    /// SOURCE contains a call is the weak form this codebase has been burned by; ⭐ this constructs the real
    /// system, Executes it against a real world, and reads the map back.</para>
    ///
    /// <para>📌 <b>Why <c>CycloneEgressSystem</c> and not a module or a host.</b> Measured
    /// <c>2026-08-26</c>: <c>CycloneNetworkModule</c> is <b>never instantiated in production</b>, and the
    /// translator lists are assembled in 4+ host-side places *(a main pack plus a gizmo pack per host)*. ⇒ the
    /// egress system is the ONE type that already has both the translators and the world.</para>
    /// </summary>
    [Fact]
    public void ExecutingTheEgressSystemPopulatesTheWorldsMap()
    {
        using var repo = new EntityRepository();
        Hrot.Map.Common.HrotSharedComponentRegistry.RegisterAll(repo);

        // ⭐ Before: nothing declared for this world.
        Assert.Empty(AttributeInterpreterProvider.GetDescriptorMap(repo)
            .GetDescriptorsForComponentId(GlobalComponentIds.EntityInfo).ToArray());

        var system = new CycloneEgressSystem(new Fdp.Interfaces.INetworkTranslator[]
        {
            new FakeDescriptorTranslator(
                (long)Hrot.NED.Descriptors.EDescriptorType.dtEntityInfo,
                GlobalComponentIds.EntityInfo),
        });

        system.Execute(repo, 0.016f);

        // ⭐⭐ After: the pairing arrived, without any host being asked to remember anything.
        Assert.Equal(
            new[] { (long)Hrot.NED.Descriptors.EDescriptorType.dtEntityInfo },
            AttributeInterpreterProvider.GetDescriptorMap(repo)
                .GetDescriptorsForComponentId(GlobalComponentIds.EntityInfo).ToArray());
    }

    /// <summary>
    /// ⭐⭐ <b>Several egress systems per world UNION their contributions.</b>
    ///
    /// <para>📐 Measured: a host registers a main translator pack AND a gizmo pack, at different points. ⇒ ⛔ a
    /// "set the map" API would have the second silently erase the first, so this pins the additive
    /// behaviour.</para>
    /// </summary>
    [Fact]
    public void SeveralEgressSystemsUnionTheirContributions()
    {
        using var repo = new EntityRepository();
        Hrot.Map.Common.HrotSharedComponentRegistry.RegisterAll(repo);

        new CycloneEgressSystem(new Fdp.Interfaces.INetworkTranslator[]
        {
            new FakeDescriptorTranslator(11L, GlobalComponentIds.EntityInfo),
        }).Execute(repo, 0.016f);

        new CycloneEgressSystem(new Fdp.Interfaces.INetworkTranslator[]
        {
            new FakeDescriptorTranslator(22L, GlobalComponentIds.EntityInfo),
        }).Execute(repo, 0.016f);

        Assert.Equal(
            new[] { 11L, 22L },
            AttributeInterpreterProvider.GetDescriptorMap(repo)
                .GetDescriptorsForComponentId(GlobalComponentIds.EntityInfo).ToArray());
    }

    // ══ ①c AX-022 — the property that makes multi-source contribution SAFE ════════

    /// <summary>
    /// ⭐⭐⭐ <b><c>AX-022</c>'s load-bearing property: registration is IDEMPOTENT per (ordinal, component).</b>
    ///
    /// <para>⭐⭐ <c>AX-022</c> has <c>NedReplicationModule</c> publish its pairings into the same world map
    /// that <c>CycloneEgressSystem</c> feeds — so the SAME pair arrives from two sources, and on every tick
    /// the guard could in principle miss. ⇒ ⛔ if registration duplicated, a component would accumulate the
    /// same ordinal repeatedly and <c>SmartEgressUtil.MarkDirty</c> would be called N times for one change.
    /// ⭐ This pins the dedup, which is what makes contribution order and count irrelevant.</para>
    /// </summary>
    [Fact]
    public void RegisteringTheSamePairingTwiceIsIdempotent()
    {
        using var repo = new EntityRepository();
        Hrot.Map.Common.HrotSharedComponentRegistry.RegisterAll(repo);

        var map = AttributeInterpreterProvider.GetDescriptorMap(repo);

        for (int i = 0; i < 5; i++)
            map.RegisterFromTranslator(77L, new[] { GlobalComponentIds.EntityInfo });

        Assert.Equal(
            new[] { 77L },
            map.GetDescriptorsForComponentId(GlobalComponentIds.EntityInfo).ToArray());
    }

    /// <summary>
    /// ⭐⭐ <b>And two DIFFERENT ordinals on one component both survive — the multi-valued case.</b>
    ///
    /// <para>📐 Measured <c>2026-08-26</c>: real production data needs this — <c>SimTransform</c> is declared
    /// by <b>both</b> the BDC stack's world-position translator (removed since, R-4095) and <c>GeoSpatialEgressTranslator</c>. ⛔ A single-valued
    /// map would mark the wrong descriptor for one of them.</para>
    /// </summary>
    [Fact]
    public void TwoOrdinalsOnOneComponentBothSurvive()
    {
        using var repo = new EntityRepository();
        Hrot.Map.Common.HrotSharedComponentRegistry.RegisterAll(repo);

        var map = AttributeInterpreterProvider.GetDescriptorMap(repo);
        map.RegisterFromTranslator(2L,  new[] { GlobalComponentIds.SimTransform });
        map.RegisterFromTranslator(99L, new[] { GlobalComponentIds.SimTransform });
        map.RegisterFromTranslator(2L,  new[] { GlobalComponentIds.SimTransform });   // repeat

        Assert.Equal(
            new[] { 2L, 99L },
            map.GetDescriptorsForComponentId(GlobalComponentIds.SimTransform).ToArray());
    }

    /// <summary>
    /// ⭐⭐ <b><c>AX-022</c> — a <c>NedReplicationModule</c> tick against a real world is safe, and a
    /// participant-less module contributes nothing.</b>
    ///
    /// <para>⚠ <b>What this can and cannot prove, stated plainly.</b> With <c>participant: null</c> the
    /// module builds EMPTY translator packs, so its own ownership map is empty and there is nothing to
    /// publish — ⇒ this rail proves the tick is SAFE and correctly contributes nothing, ⛔ it does NOT prove
    /// a populated module publishes. ⭐ That needs a live DDS participant and is covered by the integration
    /// suite, not here.</para>
    /// </summary>
    [Fact]
    public void AParticipantLessReplicationModuleTicksSafelyAndContributesNothing()
    {
        using var repo = new EntityRepository();
        Hrot.Map.Common.HrotSharedComponentRegistry.RegisterAll(repo);

        var module = new Hrot.Network.Replication.NedReplicationModule(
            participant:          null,
            role:                 Fdp.Core.NodeRole.MuscleGround,
            entityMap:            new Fdp.Toolkit.Replication.Services.NetworkEntityMap(),
            eventBus:             new FdpEventBus(),
            localNodeId:          1,
            domainId:             0,
            tkbEntityTranslators: new System.Collections.Generic.List<Fdp.Interfaces.ITkbEntityTranslator>().AsReadOnly());

        var ex = Record.Exception(() => module.Tick(repo, 0.016f));

        Assert.Null(ex);
        Assert.Empty(AttributeInterpreterProvider.GetDescriptorMap(repo).CoveredComponentIds);
    }

    // ══ ② every written component is covered ══════════════════════════════════════

    /// <summary>
    /// ⭐⭐⭐ <b>THE INVARIANT: every component the attribute vocabulary writes is covered by a translator.</b>
    ///
    /// <para>⭐⭐ This is what replaces the design's first, too-broad idea *("every <c>ShouldPublish</c>-gating
    /// translator must declare <c>TargetComponentIds</c>")*. 📐 Measured: most of those translators get their
    /// marks from domain systems calling <c>MarkDirty</c> with an explicit ordinal, so a blanket rule would be
    /// noise. ⇒ ⭐ the claim that MATTERS is this one — an attribute whose component nothing covers can be
    /// applied and will never be republished.</para>
    ///
    /// <para>⚠ Checked against the PRODUCTION pairings *(the ones <c>EntityInfoEgressTranslator</c> and
    /// <c>GeoSpatialEgressTranslator</c> declare)*, mirrored by <see cref="FakeDescriptorTranslator"/>, because
    /// constructing the real DDS translators needs a live participant.</para>
    /// </summary>
    [Fact]
    public void EveryComponentTheVocabularyWritesIsCoveredByATranslator()
    {
        using var repo = new EntityRepository();
        Hrot.Map.Common.HrotSharedComponentRegistry.RegisterAll(repo);
        FakeDescriptorTranslator.ContributeProductionPairings(repo);

        var map = AttributeInterpreterProvider.GetDescriptorMap(repo);

        // ⭐ CE-4024 — a brain-local component (CivilianState) is never republished, by design: it is not asked to be covered
        var uncovered = AttributeVocabulary.ReplicatedComponents
            .Where(t => map.GetDescriptorsForComponentId(
                            ComponentTypeRegistry.GetOrRegisterManaged(t)).IsEmpty)
            .Select(t => t.Name)
            .ToList();

        Assert.Empty(uncovered);
        Assert.Contains(typeof(Fdp.Toolkit.Creatures.Fear), AttributeVocabulary.WrittenComponents.Except(AttributeVocabulary.ReplicatedComponents));   // ⭐ CE-4628 — the fright attributes write the shared Fear (was CivilianState)
    }

    /// <summary>
    /// ⭐ CE-3420 (X-5) — the mirror above is only as true as the PRODUCTION translators: the ones that can be built without a live participant
    /// are built here and must declare the component the mirror pairs them with (📌 the mirror had lost CombatProficiency while production declared
    /// it, and WeaponPosture / PartDamage were declared by neither). 🔴 Mutation: drop a translator's TargetComponentIds ⇒ red.
    /// </summary>
    [Fact]
    public void CE3420_TheProductionTranslators_DeclareWhatTheMirrorPairs()
    {
        var map = new Fdp.Toolkit.Replication.Services.NetworkEntityMap();
        Assert.Contains(GlobalComponentIds.CombatProficiency, new Hrot.Map.Common.Replication.Egress.EntityCombatProficiencyEgressTranslator(null).TargetComponentIds);
        Assert.Contains(GlobalComponentIds.WeaponPosture, new Hrot.Map.Common.Replication.Egress.EntityWeaponPostureEgressTranslator(null, map).TargetComponentIds);
        Assert.Contains(GlobalComponentIds.PartDamage, new Hrot.Map.Common.Replication.Egress.EntityPartDamageEgressTranslator(null).TargetComponentIds);
        // ⭐ CE-13414 — the four the mirror had lost: production declares each (VehicleLights' translator declared nothing before)
        Assert.Contains(GlobalComponentIds.VehicleLights, new Hrot.Map.Common.Replication.Egress.EntityVehicleLightsEgressTranslator(null).TargetComponentIds);
        Assert.Contains(GlobalComponentIds.DroneBattery, new Hrot.Map.Common.Replication.Egress.EntityDroneBatteryEgressTranslator((CycloneDDS.Runtime.DdsParticipant?)null).TargetComponentIds);
        Assert.Contains(GlobalComponentIds.CargoRig, new Hrot.Map.Common.Replication.Egress.EntityCargoRigEgressTranslator((CycloneDDS.Runtime.DdsParticipant?)null).TargetComponentIds);
        Assert.Contains(GlobalComponentIds.TrafficDemand, new Hrot.Map.Common.Replication.Egress.EntityTrafficDemandEgressTranslator(null).TargetComponentIds);
    }

    /// <summary>
    /// ⭐⭐⭐ <b>And an EMPTY map is a legitimate state — the networkless host must still work.</b>
    ///
    /// <para>🔒 Standing constraint: the editor is *"a networkless, all-in-one in-process solution by
    /// design"*. ⇒ ⛔ an apply on a world with no translators must NOT throw and must simply mark nothing.
    /// ⚠ Railed because the obvious "guard against an empty map" instinct would break that host.</para>
    /// </summary>
    [Fact]
    public void AnApplyOnANetworklessWorldMarksNothingAndDoesNotThrow()
    {
        using var repo = new EntityRepository();
        Hrot.Map.Common.HrotSharedComponentRegistry.RegisterAll(repo);
        repo.RegisterComponent<EgressPublicationState>();
        // ⛔ deliberately NO translators contributed

        var e = repo.CreateEntity();
        repo.AddComponent(e, default(SimTransform));
        repo.SetAuthority<SimTransform>(e, true);

        var compiler = AttributeCompilerFactory.Build();
        compiler.Compile("{\"Heading\":90.0}", compiler.CreatePatchContext(repo, e));

        // ⭐ The write LANDED — a networkless host still applies attributes.
        Assert.NotEqual(default, repo.GetComponent<SimTransform>(e).Rotation);

        // ⭐⭐ And nothing was marked for republication, because there is nothing to republish.
        Assert.False(repo.HasManagedComponent<EgressPublicationState>(e));
    }

    // ══ ③ the ownership groups are bound — the same on every role ═══════════════════

    private static Fdp.Toolkit.Replication.Services.DescriptorOwnershipMap ModuleMapFor(Fdp.Core.NodeRole role)
        => new Hrot.Network.Replication.NedReplicationModule(
            participant:          null,
            role:                 role,
            entityMap:            new Fdp.Toolkit.Replication.Services.NetworkEntityMap(),
            eventBus:             new FdpEventBus(),
            localNodeId:          1,
            domainId:             0,
            tkbEntityTranslators: new System.Collections.Generic.List<Fdp.Interfaces.ITkbEntityTranslator>().AsReadOnly())
           .DescriptorOwnershipMap;

    /// <summary>
    /// ⭐⭐ <b>Every role binds the SAME groups with no violation</b> — so a grant of a descriptor means the same thing
    /// on the creator and on the target. 📄 <c>docs/DESIGN_Ownership_Groups_And_Grants.md</c> §2, step S1 (F-2: five
    /// descriptors used to declare no components, so granting them moved no claim).
    /// </summary>
    [Theory]
    [InlineData(Fdp.Core.NodeRole.Brain)]
    [InlineData(Fdp.Core.NodeRole.MuscleGround | Fdp.Core.NodeRole.Perception | Fdp.Core.NodeRole.NavigationSolver)]
    [InlineData(Fdp.Core.NodeRole.Map2D)]
    public void EveryRoleBindsTheSameOwnershipGroupsWithNoViolation(Fdp.Core.NodeRole role)
    {
        var map = ModuleMapFor(role);
        Assert.Empty(map.GroupBindingViolations);

        long D(Hrot.NED.Descriptors.EDescriptorType d) => (long)d;
        Assert.Equal(
            new[] { D(Hrot.NED.Descriptors.EDescriptorType.dtEntityDamage), D(Hrot.NED.Descriptors.EDescriptorType.dtEntityMission),
                    D(Hrot.NED.Descriptors.EDescriptorType.dtNavigationIntent), D(Hrot.NED.Descriptors.EDescriptorType.dtSensorConfig),
                    D(Hrot.NED.Descriptors.EDescriptorType.dtEqsSensorConfig),
                    D(Hrot.NED.Descriptors.EDescriptorType.dtBrainIntent),     // ⭐ CE-3048 — the AI intent moves with the Brain
                    D(Hrot.NED.Descriptors.EDescriptorType.dtStanceIntent),    // ⭐ CE-2121 — the body-stance request
                    D(Hrot.NED.Descriptors.EDescriptorType.dtWeaponTask),      // ⭐ WL-2b (CE-1049) — the turret's order
                    D(Hrot.NED.Descriptors.EDescriptorType.dtWeaponPosture),   // ⭐ WL-6 (W-13, R-272) — the weapon brain's posture
                    D(Hrot.NED.Descriptors.EDescriptorType.dtManualDrive),     // ⭐ CE-3173 S4e — an operator's motion axes
                    D(Hrot.NED.Descriptors.EDescriptorType.dtPossessedBy),     // ⭐ CE-3172 S4e — who holds the unit
                    D(Hrot.NED.Descriptors.EDescriptorType.dtWeaponAmmo),     // ⭐ CE-3174 — the ammunition per mount
                    D(Hrot.NED.Descriptors.EDescriptorType.dtPassengerBuffer),   // ⭐ CE-3110 I-2b — a vehicle's passenger list
                    D(Hrot.NED.Descriptors.EDescriptorType.dtWeaponSystemState),     // ⭐ Weapon systems WS-1 — a weapon's deploy state
                    D(Hrot.NED.Descriptors.EDescriptorType.dtPartDamage),            // ⭐ CE-3210 (HL-6) — the damage per body part, beside Health
                    D(Hrot.NED.Descriptors.EDescriptorType.dtScenarioClock),         // ⭐ CE-3216 S1-0 — the scenario clock (the World Environment)
                    D(Hrot.NED.Descriptors.EDescriptorType.dtWeather),               // ⭐ CE-3216 S1 — authored weather
                    D(Hrot.NED.Descriptors.EDescriptorType.dtOperatorUseStatus),     // ⭐ CE-1153 — the use verdict, for the HUD
                    D(Hrot.NED.Descriptors.EDescriptorType.dtEffectState),           // ⭐ CE-3219 — non-lethal effects
                    D(Hrot.NED.Descriptors.EDescriptorType.dtHostileAct),            // ⭐ CE-3238 — a man's hostile act
                    D(Hrot.NED.Descriptors.EDescriptorType.dtCustody),               // ⭐ CE-3256 — a man in custody
                    D(Hrot.NED.Descriptors.EDescriptorType.dtLean),                  // ⭐ CE-3257 — a man leaning
                    D(Hrot.NED.Descriptors.EDescriptorType.dtCombatProficiency),     // ⭐ CE-3259 — what a soldier CAN do
                    D(Hrot.NED.Descriptors.EDescriptorType.dtEngagementArea),        // ⭐ CE-3261 — a sector
                    D(Hrot.NED.Descriptors.EDescriptorType.dtUtterance),             // ⭐ CE-3264 — speech
                    D(Hrot.NED.Descriptors.EDescriptorType.dtDemeanour),            // ⭐ CE-3265 — mood
                    D(Hrot.NED.Descriptors.EDescriptorType.dtObjectiveStatus),     // ⭐ rules S1-a — an objective's status
                    D(Hrot.NED.Descriptors.EDescriptorType.dtExerciseResult),      // ⭐ rules S2-e — the exercise's phase and outcome
                    D(Hrot.NED.Descriptors.EDescriptorType.dtRuleLeaves),        // ⭐ rules V-3 — a trigger's when-leaves with their live values
                    D(Hrot.NED.Descriptors.EDescriptorType.dtBladeCut),          // ⭐ CE-4601 (B-4) — the dozer's blade-cut marker (terrain lane)
                    D(Hrot.NED.Descriptors.EDescriptorType.dtRadarEmission),     // ⭐ CE-4617 (B-1, RS-10) — a radar's emission
                    D(Hrot.NED.Descriptors.EDescriptorType.dtAnimalState),       // ⭐ CE-4623 AB-3 — an animal's state
                    D(Hrot.NED.Descriptors.EDescriptorType.dtFlockState),        // ⭐ CE-4623 AB-3 — a bird flock's state
                    D(Hrot.NED.Descriptors.EDescriptorType.dtMineClearing),      // ⭐ CE-4624 MS-T4 — a clearer's tool marker — added at the R-4286 merge: bound, never listed
                    D(Hrot.NED.Descriptors.EDescriptorType.dtRamOrder),          // ⭐ CE-4622 K-2 — a hull's ram order — the same
                    D(Hrot.NED.Descriptors.EDescriptorType.dtFormationController),   // ⭐ CE-9007 — a road column's lead
                    D(Hrot.NED.Descriptors.EDescriptorType.dtFormationFollower),   // ⭐ CE-9007 — a road column's explicit-leader slot
                    D(Hrot.NED.Descriptors.EDescriptorType.dtAirCombatSteer),    // ⭐ CE-10000 (AC-2) — a fighter's order to its motion node
                    D(Hrot.NED.Descriptors.EDescriptorType.dtAirArena),          // ⭐ CE-10000 (AC-10) — the air-combat arena
                    D(Hrot.NED.Descriptors.EDescriptorType.dtAggregateUnit),     // ⭐ CE-8001 — a stochastic unit's state
                    D(Hrot.NED.Descriptors.EDescriptorType.dtUnitSlotTable),     // ⭐ CE-8001 — its slot table
                    D(Hrot.NED.Descriptors.EDescriptorType.dtUnitHoldings),      // ⭐ CE-8001 — its holdings
                    D(Hrot.NED.Descriptors.EDescriptorType.dtFireState),         // ⭐ CE-4657 (thermal TD-16) — fire spots, beside Health — bound 2026-11-18, never listed
                    D(Hrot.NED.Descriptors.EDescriptorType.dtVehicleOpenings),   // ⭐ CE-4670 (VA-S2) — hatches, doors, ramps — the same
                    D(Hrot.NED.Descriptors.EDescriptorType.dtVehicleLights),     // ⭐ CE-4670 (VA-S3) — the lights — the same
                    D(Hrot.NED.Descriptors.EDescriptorType.dtBridgeCarried),
                    D(Hrot.NED.Descriptors.EDescriptorType.dtFireControl),
                    D(Hrot.NED.Descriptors.EDescriptorType.dtRemoteControl),     // ⭐ CE-2502 (256) — a ground station's command
                    D(Hrot.NED.Descriptors.EDescriptorType.dtDroneLink),         // ⭐ CE-2502 (257) — a drone's link + telemetry
                    D(Hrot.NED.Descriptors.EDescriptorType.dtMalfunctions),      // ⭐ CE-2505 (260)
                    D(Hrot.NED.Descriptors.EDescriptorType.dtAirframeCondition),
                    D(Hrot.NED.Descriptors.EDescriptorType.dtMalfunctionReactions),   // ⭐ CE-2510 (262) — the reactions to its malfunctions
                    D(Hrot.NED.Descriptors.EDescriptorType.dtLaserPointing),     // ⭐ CE-3538 (264) — a device's laser as its logic points it
                    D(Hrot.NED.Descriptors.EDescriptorType.dtDevicePose),
                    D(Hrot.NED.Descriptors.EDescriptorType.dtPlaceRequest),
                    D(Hrot.NED.Descriptors.EDescriptorType.dtLethalitySettings),
                    D(Hrot.NED.Descriptors.EDescriptorType.dtDroneHqLink),       // ⭐ CE-13088 (273) — which drone HQ a drone belongs to
                    D(Hrot.NED.Descriptors.EDescriptorType.dtDroneStock),        // ⭐ CE-13088 (274) — a drone HQ's live stock
                    D(Hrot.NED.Descriptors.EDescriptorType.dtAirWatch),
                    D(Hrot.NED.Descriptors.EDescriptorType.dtFibreOpticShare),
                    D(Hrot.NED.Descriptors.EDescriptorType.dtStowedAboard),
                    D(Hrot.NED.Descriptors.EDescriptorType.dtDisplaySlot), D(Hrot.NED.Descriptors.EDescriptorType.dtDiveOrder),
                    D(Hrot.NED.Descriptors.EDescriptorType.dtGameplaySettings),
                    D(Hrot.NED.Descriptors.EDescriptorType.dtPartner),
                    D(Hrot.NED.Descriptors.EDescriptorType.dtBayRequest),
                    D(Hrot.NED.Descriptors.EDescriptorType.dtTripLeg) },   // ⭐ CE-13445 Q1 (289) — the switch asked (the car's brain)   // ⭐ CE-13445 Q4 (287) — an open-lot bay asked (the asker's brain)
                      // ⭐ CE-13405 (286) — the partner of a talk (sorted by ordinal)   // ⭐ CE-6677 (285) — the scenario's gameplay settings (the respawn delay)   // ⭐ CE-19004 (281) — a place in a display formation   // ⭐ CE-13110 (278) — a stowed squad's ship   // ⭐ CE-6569 (277) — the scenario's fibre-optic share        // ⭐ CE-13030 (276) — a soldier's "watching the sky" mark    // ⭐ CE-6016 (268, devices §3.13h) — the scenario's lethality scales;     // ⭐ CE-6512 (267, training §48) — a brain's ask to put a body at a point;  // ⭐ CE-3538 (265) — where a device points (its operator's look);   // ⭐ CE-2509 (261) — an aircraft's physical condition (its brain decides, the muscle applies). CE-2505 (260) — an entity's malfunction registry; ⭐ CE-2502 (258) — a drone's battery   // SD-S4b (248) - a fire-control device's state: its brain writes it, the muscle that flies the round reads it;  ⭐ CE-4693 (BL-S3) — a bridge engineer's span and order (247, sorted by ordinal)
            map.DescriptorsOf(Fdp.Core.NodeRole.Brain).ToArray());
        Assert.Equal(
            new[] { D(Hrot.NED.Descriptors.EDescriptorType.dtWorldPos), D(Hrot.NED.Descriptors.EDescriptorType.dtNavigationStatus),
                    D(Hrot.NED.Descriptors.EDescriptorType.dtStanceStatus),     // ⭐ CE-2121 — the body's stance report
                    D(Hrot.NED.Descriptors.EDescriptorType.dtTurretPose),       // ⭐ WL-1b (CE-1049) — the turret part's pose
                    D(Hrot.NED.Descriptors.EDescriptorType.dtWeaponTaskStatus),   // ⭐ WL-2b — the muscle's report on it
                    D(Hrot.NED.Descriptors.EDescriptorType.dtHitMarks),           // ⭐ CE-3210 (HL-8) — where the rounds struck
                    D(Hrot.NED.Descriptors.EDescriptorType.dtDescent),            // ⭐ airborne insertion B-1 — a body coming down
                    D(Hrot.NED.Descriptors.EDescriptorType.dtLookState),          // ⭐ CE-3252 (LD-E) — where a person looks, the Muscle turns the head
                    D(Hrot.NED.Descriptors.EDescriptorType.dtSpawnLevel),         // ⭐ CE-3271 (Q94 D) — the birth level, resolved where the position is owned
                    D(Hrot.NED.Descriptors.EDescriptorType.dtUnderFire),          // ⭐ CE-1223 — when a man was last under fire (Muscle's stamp)
                    D(Hrot.NED.Descriptors.EDescriptorType.dtFighterPilotState),   // ⭐ CE-10000 (AC-2) — a fighter's g / GCAS / live threat
                    D(Hrot.NED.Descriptors.EDescriptorType.dtHeatSource),
                    D(Hrot.NED.Descriptors.EDescriptorType.dtGuidedFlight),      // SD-S4b (249) - the flight of a device's round, written by the muscle on the weapon;  ⭐ CE-4657 (thermal TD-6) — the heat drivers, written where it moves — bound 2026-11-18, never listed
                    D(Hrot.NED.Descriptors.EDescriptorType.dtTargetMechanism),   // ⭐ CE-11088 (250) — a pop-up target's changing state, written by the muscle
                    D(Hrot.NED.Descriptors.EDescriptorType.dtDroneBattery),      // ⭐ CE-13077 (258, R-4) — the battery is the muscle's now
                    D(Hrot.NED.Descriptors.EDescriptorType.dtFlightState),
                    D(Hrot.NED.Descriptors.EDescriptorType.dtLaserSpot),
                    D(Hrot.NED.Descriptors.EDescriptorType.dtFightingPosition), D(Hrot.NED.Descriptors.EDescriptorType.dtLinkTraversal),
                    D(Hrot.NED.Descriptors.EDescriptorType.dtRadioLink),
                    D(Hrot.NED.Descriptors.EDescriptorType.dtAboard),
                    D(Hrot.NED.Descriptors.EDescriptorType.dtCargoRig),
                    D(Hrot.NED.Descriptors.EDescriptorType.dtDisplaySmoke), D(Hrot.NED.Descriptors.EDescriptorType.dtHullState), D(Hrot.NED.Descriptors.EDescriptorType.dtLiquidStream),
                    D(Hrot.NED.Descriptors.EDescriptorType.dtBayGrant) },   // ⭐ CE-13445 Q4 (288) — the bay answer (the muscle)
                      // ⭐ CE-3909 (284) — a unit's flame / water stream (the muscle derives it)   // ⭐ CE-19001 (280)   // ⭐ CE-13161 (279) — a vehicle rigged for an airdrop   // ⭐ CE-3611 (275, C7) — a body in a moving building   // ⭐ CE-13077 (272) — a drone's radio, modelled by the node that moves it   // ⭐ CE-3725 (271, LT-8) — a body's crossing (the muscle)  // ⭐ CE-13010 (270, MF-1 B-3) — a man in a hole, the muscle → every node       // ⭐ CE-3538 (266) — where a device's laser lands, the muscle → its brain;     // ⭐ CE-2502 (259) — a flyer's Airborne flag, the muscle → every node (TargetMechanismSystem). ⛔ CE-3533 — no course here: it runs on the brain
            map.DescriptorsOf(Fdp.Core.NodeRole.MuscleGround).ToArray());
        Assert.Equal(
            new[] { D(Hrot.NED.Descriptors.EDescriptorType.dtEqsResult) },
            map.DescriptorsOf(Fdp.Core.NodeRole.Perception).ToArray());

        // ⭐ S3: the lists the creator's grant strategy hands out (NedOwnershipGroupBinding.GroupDescriptors) ARE
        //   this node's live binding — for every role, so the strategy and the nodes cannot disagree.
        foreach (var (groupRole, descriptors) in Hrot.Network.Replication.NedOwnershipGroupBinding.GroupDescriptors)
            Assert.Equal(map.DescriptorsOf(groupRole).ToArray(), descriptors.ToArray());

        // D-4: the anchors carry the never-sent members — BehaviorState rides dtNavigationIntent, FrustrationTicks
        // rides dtWorldPos, SensorContactList rides dtEqsResult.
        Assert.Contains(Fdp.Core.ComponentType<Fdp.Toolkit.Behavior.Components.BehaviorState>.ID,
            map.GetComponentIdsForDescriptor(D(Hrot.NED.Descriptors.EDescriptorType.dtNavigationIntent)).ToArray());
        Assert.Contains(GlobalComponentIds.FrustrationTicks,
            map.GetComponentIdsForDescriptor(D(Hrot.NED.Descriptors.EDescriptorType.dtWorldPos)).ToArray());
        Assert.Contains(Fdp.Toolkit.Perception.PerceptionApplicationComponentIds.SensorContactList,
            map.GetComponentIdsForDescriptor(D(Hrot.NED.Descriptors.EDescriptorType.dtEqsResult)).ToArray());
    }

    /// <summary>
    /// ⭐ <b>The binding still holds with the PRODUCTION translator pairings registered first</b> — mirrored, as above,
    /// because the real DDS translators need a live participant. A translator whose targets straddle groups (or a group
    /// and the creator's remainder) would show up here as a violation.
    /// </summary>
    [Fact]
    public void TheBindingHoldsOverTheProductionTranslatorPairings()
    {
        var map = new Fdp.Toolkit.Replication.Services.DescriptorOwnershipMap();
        long D(Hrot.NED.Descriptors.EDescriptorType d) => (long)d;
        map.RegisterFromTranslator(D(Hrot.NED.Descriptors.EDescriptorType.dtEntityMaster),
            new[] { GlobalComponentIds.NetworkIdentity, GlobalComponentIds.TkbIdentity });
        map.RegisterFromTranslator(D(Hrot.NED.Descriptors.EDescriptorType.dtEntityInfo), new[] { GlobalComponentIds.EntityInfo });
        map.RegisterFromTranslator(D(Hrot.NED.Descriptors.EDescriptorType.dtWorldPos),
            new[] { GlobalComponentIds.SimTransform, GlobalComponentIds.NetworkTransform, GlobalComponentIds.NetworkVelocity });
        map.RegisterFromTranslator(D(Hrot.NED.Descriptors.EDescriptorType.dtMapVisualOverlay), new[] { GlobalComponentIds.EditablePolyline });
        map.RegisterFromTranslator(D(Hrot.NED.Descriptors.EDescriptorType.dtMapRoute),
            new[] { (int)Hrot.Map.Definitions.HrotComponentIds.RoutePlan });
        map.RegisterFromTranslator(D(Hrot.NED.Descriptors.EDescriptorType.dtNavigationStatus),
            new[] { Fdp.Toolkit.Navigation.NavigationContractsComponentIds.NavigationStatus });
        map.RegisterFromTranslator(D(Hrot.NED.Descriptors.EDescriptorType.dtNavigationIntent),
            new[] { Fdp.Toolkit.Navigation.NavigationContractsComponentIds.NavigationIntent });
        map.RegisterMapping(D(Hrot.NED.Descriptors.EDescriptorType.dtWorldPos),
            GlobalComponentIds.SimTransform, GlobalComponentIds.SimVelocity, GlobalComponentIds.VehicleState,
            GlobalComponentIds.VehicleParams, GlobalComponentIds.NavState);

        Hrot.Network.Replication.NedOwnershipGroupBinding.Apply(map);

        Assert.Empty(map.GroupBindingViolations);
    }

    /// <summary>
    /// ⭐ <b>No component sits in two descriptors that can have different owners</b> (a group's and the creator's, or two
    /// groups'). The creator's yield clears the claim of every component of a granted descriptor; if one of them also
    /// belonged to a descriptor the creator keeps, the record recompute (S5, R-159) would read that kept descriptor as
    /// unclaimed and stop its publication. 📄 <c>docs/DESIGN_Ownership_Groups_And_Grants.md</c> §5.6 S5, Q79 P4.
    /// </summary>
    [Theory]
    [InlineData(Fdp.Core.NodeRole.Brain)]
    [InlineData(Fdp.Core.NodeRole.MuscleGround | Fdp.Core.NodeRole.Perception | Fdp.Core.NodeRole.NavigationSolver)]
    [InlineData(Fdp.Core.NodeRole.Map2D)]
    public void NoComponentIsSharedByDescriptorsWithDifferentOwners(Fdp.Core.NodeRole role)
    {
        var map = ModuleMapFor(role);
        var boxOf = new System.Collections.Generic.Dictionary<long, Fdp.Core.NodeRole>();
        foreach (long d in map.RegisteredDescriptors) boxOf[d] = Fdp.Core.NodeRole.None;
        foreach (var (groupRole, _) in Hrot.Network.Replication.NedOwnershipGroupBinding.GroupDescriptors)
            foreach (long d in map.DescriptorsOf(groupRole)) boxOf[d] = groupRole;

        var shared = new System.Collections.Generic.List<string>();
        foreach (long d in map.RegisteredDescriptors)
            foreach (int c in map.GetComponentIdsForDescriptor(d))
                foreach (int other in map.RegisteredDescriptors)
                    if (other != d && boxOf[other] != boxOf[d] && map.GetComponentIdsForDescriptor(other).ToArray().Contains(c))
                        shared.Add($"component {c}: descriptor {d} ({boxOf[d]}) and {other} ({boxOf[other]})");
        Assert.Empty(shared);
    }

    // ══ ③ a declared pairing actually reaches the registrars (CE-4086) ══════════════════════════════════

    /// <summary>
    /// ⭐⭐ <c>CE-4086</c> — <b>every translator's own <c>TargetComponentIds</c> is what the INTERFACE answers.</b> Every registrar reads
    /// <see cref="Fdp.Interfaces.IDescriptorTranslator.TargetComponentIds"/>; a subclass of a base that implements the interface, declaring a plain
    /// property of that name, only HIDES the interface's empty default. 📐 That is how <c>GeoSpatialEgressTranslator</c>'s
    /// <c>dtWorldPos → SimTransform</c> never reached any map, so no node's ghost gate held a replica for its first pose (a Player drew units at
    /// (0,0,0) for ~40 ticks). 🔴 Mutation: <c>override</c> → a plain property on it (and the base's member removed) ⇒ red.
    /// </summary>
    [Fact]
    public void EveryTranslatorsDeclaredTargetComponentIds_IsWhatTheInterfaceAnswers()
    {
        var iface = typeof(Fdp.Interfaces.IDescriptorTranslator);
        var hidden = new[] { typeof(Hrot.Map.Common.Replication.Egress.GeoSpatialEgressTranslator).Assembly,
                             typeof(Fdp.Network.Cyclone.Translators.CycloneTranslator<,>).Assembly,
                             typeof(Hrot.Network.Replication.NedReplicationModule).Assembly }
            .Distinct()
            .SelectMany(a => { try { return a.GetTypes(); } catch (System.Reflection.ReflectionTypeLoadException e) { return e.Types.Where(x => x != null).Select(x => x!).ToArray(); } })
            .Where(t => !t.IsAbstract && !t.IsInterface && !t.ContainsGenericParameters && iface.IsAssignableFrom(t))
            .Where(t =>
            {
                var own = t.GetProperty(nameof(Fdp.Interfaces.IDescriptorTranslator.TargetComponentIds),
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly);
                if (own == null) return false;
                var map = t.GetInterfaceMap(iface);
                int k = System.Array.FindIndex(map.InterfaceMethods, m => m.Name == "get_TargetComponentIds");
                var target = map.TargetMethods[k];
                return target != own.GetMethod && target.GetBaseDefinition() != own.GetMethod.GetBaseDefinition();
            })
            .Select(t => t.FullName)
            .ToList();

        Assert.Empty(hidden);
    }

    /// <summary>⭐ <c>CE-4086</c> — the concrete pairing that was lost: the pose egress, read THROUGH THE INTERFACE, covers <c>SimTransform</c>.</summary>
    [Fact]
    public void ThePoseEgress_ThroughTheInterface_CoversSimTransform()
    {
        Fdp.Interfaces.IDescriptorTranslator t = new Hrot.Map.Common.Replication.Egress.GeoSpatialEgressTranslator(
            null!, new Fdp.Toolkit.Replication.Services.NetworkEntityMap(), 1);
        Assert.Contains(GlobalComponentIds.SimTransform, t.TargetComponentIds);

        var map = new Fdp.Toolkit.Replication.Services.DescriptorOwnershipMap();
        map.RegisterFromTranslator(t.DescriptorOrdinal, t.TargetComponentIds);
        Assert.Contains(GlobalComponentIds.SimTransform, map.CoveredComponentIds);
    }
}
