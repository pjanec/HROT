// CE-4651 (U-18b) — the DPS WORLD: the station's entities as Unreal actors (SimNetGateway's DPS client guide, "How DPS works").
//
//   Entity (TRANSIENT_LOCAL)      ─┐
//   EntityState (pose, damage)    ─┼─► FEnt (one per EntityId) ──► actor: AHrotVehicle (a kit), a person stand-in, or a box
//   Session (rate, world epoch)   ─┘        │ the pose: HrotDpsMotion (dead reckoning on the SIM CLOCK, correction blend)
//
// ⭐ one instance per game / PIE world; Start() joins the station. A not-ALIVE Entity or EntityState sample = the entity is gone
// (§3.11); a new Session.WorldEpoch = drop everything (the next samples rebuild it).
// ⭐ Which model a type gets: KitsByType (the contract's type id) → KitsByDis (the DIS type, longest dotted prefix wins) →
// KitsByDomain → a plain box, so nothing the station sends is ever invisible.
// ⭐ U-18c — SHOTS AND BLASTS, drawn from what the station SENDS (the guide: "where DPS carries the result, Unreal draws what it
// receives"): Effect MuzzleFlash → a flash at the anchor's muzzle · Effect Explosion → UHrotExplosionFx by size class · Fire from a
// machine gun / autocannon → a tracer + the gun's sound (FireStreams: tracers are the client's rule, not on the wire) · Fire from a tank
// gun → the vehicle's own main-gun blast (its flash replaces the Effect's) · Articulation turret 0 → AHrotVehicle::SetAim.
// Detonation is counted only (its blast and mark arrive as Effect). What is drawn is counted per kind (EventCounts) for a test.
// ⭐ U-18f — VEHICLES AND AIR FIGHTING: a vehicle's machine-gun tracer and flash at ITS kit's gun (it follows the turret); helicopter
// rockets as missiles of their type's kind; the RPG TUBE on a soldier's shoulder while his ActiveSlot selects a rocket mount (TkbType's
// WeaponSuiteDto); VehicleLook (kill / burning = destroyed, smoking = damaged); a wreck fire off a vehicle = a ground fire; puffs tunable.
// ⭐ U-18e — THE FIREFIGHT: a soldier's shot (his flash at his rifle, the kick), impacts (HROT's puff by its effect type; the surface's
// sound and chips), hits on people (a flinch), rounds in flight (a rocket = the U-17g missile with its motor and trail; a grenade or a
// shell = a small body).
// ⭐ U-18d — PEOPLE: with a PersonKit, a Person entity is the kit's body driven by PersonState + PersonAim through HrotDpsPeople
// (stance and its timed transition, gait from speed, posture on the upper body, HROT's aim twist, death, hidden inside a vehicle);
// without one, the stand-in mesh. ⏳ not yet: seats and carrying in place, gestures beyond wave / throw, the head turn, VehicleLook, ground marks and wreck flame / smoke effects, rounds and animals
// (Domain Munition / Animal are counted, not drawn), the delayed mode for traffic.
// ⭐ U-18h — ANIMALS, TRAFFIC, FLAME (rules in HrotDpsLife, ports of HROT's / the gateway's): an Animal entity is an AHrotAnimal of its
// family's kind (the DIS category), its clip from Animal.Mode + speed; a FLOCK is one entity drawn as N birds at HROT's closed-form
// offsets. Traffic (Mover + MoverTracks, never in Entity) is a car kit per mover, played PlaybackDelay behind on the Hermite track. A
// FlameJet lights the shooter's flamethrower (a person's at his weapon's muzzle, pointed by his aim; anything else's on its body,
// pointed at the aim), PersonState.Burning burns the man, FireSpots are ground fires where HROT says, a BurnedArea mark a scorch.
#pragma once

#include "CoreMinimal.h"
#include "HrotCards.h"
#include "Subsystems/WorldSubsystem.h"
#include "HrotDpsMotion.h"
#include "HrotDpsPeople.h"
#include "HrotWeaponFx.h"
#include "HrotDpsLife.h"
#include "HrotVoiceLines.h"
#include "HrotBurstTracker.h"
#include "HrotAmbience.h"
#include "HrotFelledTrees.h"   // U-33: FHrotFelledIn (the torn-bay routing keeps each cell's raw list)
#include "HrotDpsWorld.generated.h"

class UHrotVehicleKit;
class UProceduralMeshComponent;
class UHrotPersonKit;
class UHrotMissileKind;
class UHrotAnimalKind;
class AHrotAnimal;
class AHrotGroundFire;
class AHrotLiquidStream;
class ADecalActor;
class UHrotFlamethrower;
class USkeletalMesh;
class UAnimationAsset;

UCLASS()
class HROTDPS_API UHrotDpsWorld : public UTickableWorldSubsystem
{
	GENERATED_BODY()

public:
	static UHrotDpsWorld* Get(const UObject* WorldContext);
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS", meta = (WorldContext = "WorldContext"))
	static UHrotDpsWorld* ForWorld(UObject* WorldContext) { return Get(WorldContext); }

	// ── what a type looks like (set before Start) ──
	/** the contract's type id (Entity.TypeId) → its vehicle kit */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") TMap<int64, TSoftObjectPtr<UHrotVehicleKit>> KitsByType;
	/** a weapon system's kit when it STANDS ON ITS OWN (no vehicle within 4 m): the M2 on its tripod, the ZU-23 on its carriage. On a vehicle the same type
	 *  keeps the drawn roof gun (GunOnCarrier) - an HMMWV's M2 is type 600 too */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") TMap<int64, TSoftObjectPtr<UHrotVehicleKit>> StandingKitsByType;
	/** a DIS type prefix "kind.domain.country.category.subcategory.specific.extra" (e.g. "1.1.222.1") → its kit; the longest match wins */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") TMap<FString, TSoftObjectPtr<UHrotVehicleKit>> KitsByDis;
	/** the contract's domain ("Ground", "Air", "Surface", "Subsurface", "Other") → the kit when nothing more specific matches */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") TMap<FString, TSoftObjectPtr<UHrotVehicleKit>> KitsByDomain;
	/** ⭐ the body every person gets (U-18d): its clips by role, driven from PersonState / PersonAim */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") TSoftObjectPtr<UHrotPersonKit> PersonKit;
	/** U-18i — CIVILIANS' bodies (City Sample crowd people): a civilian entity (DIS life form category 2) gets one by its id, a pedestrian
	 *  mover by its seed (the same person on every channel); empty = PersonKit */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") TArray<TSoftObjectPtr<UHrotPersonKit>> CivilianKits;
	/** U-32 — IRREGULARS' bodies (Fab Modern / Modular Insurgent): a soldier whose TYPE RECORD carries an outfit with no uniform top (HROT's own
	 *  rule, OutfitCatalog OF-11: an irregular's top is never a Uniform — the insurgent, the Middle-East and Afghan fighters, …) gets one by
	 *  its id; empty = PersonKit */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") TArray<TSoftObjectPtr<UHrotPersonKit>> IrregularKits;
	/** U-62: a person TYPE with its own body (TKB id -> kit), before the civilian / irregular / soldier choice: 1117 the firefighter (CE-3902) - a civilian by DIS,
	 *  so without this he got a crowd body */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") TMap<int64, TSoftObjectPtr<UHrotPersonKit>> PersonKitsByType;
	/** rounds in flight (U-18e): a munition type (Round.MunitionTypeId) → its missile kind; a round with a motor or a smoke trail and no
	 *  entry gets DefaultMissileKind; every other round is a small body of its MunitionLook size */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") TMap<int64, TSoftObjectPtr<UHrotMissileKind>> MissileKindsByType;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") TSoftObjectPtr<UHrotMissileKind> DefaultMissileKind;
	/** without a PersonKit: this mesh, playing this clip (looped) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") TSoftObjectPtr<USkeletalMesh> PersonMesh;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") TSoftObjectPtr<UAnimationAsset> PersonClip;
	/** the person mesh's yaw offset (deg): a UE character mesh faces +Y, the contract's body faces +x */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") float PersonMeshYaw = -90.f;
	/** U-18f — the impact puff, EXAGGERATED a little over HROT's (0.8 m, 0.35 s, sand-coloured: faithful but hard to see on sand —
	 *  user: "exaggerate a little bit to make it better visible"): its size and life factors, the shortest life, and its brightness */
	// ⚠ measured: ×1.6 and a darker 0.4 came out as faint bluish dots (a dark puff renders more transparent, not more visible)
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") float PuffSizeScale = 2.5f;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") float PuffLifeScale = 3.f;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") float PuffMinLife = 1.5f;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") float PuffBrightnessGround = 0.8f;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") float PuffBrightnessBuilding = 0.85f;
	/** U-26 — HROT's impact marks on buildings (Effect kind GroundMark — HROT's "Decal" — on a Building surface): a chipped hole laid on the wall, kept
	 *  the effect's own lifetime (HROT: a bullet mark 6 cm, 60 s); at most WallMarkCap, oldest first (HROT's DecalCap); WallMarkScale × HROT's size */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") int32 WallMarkCap = 256;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") float WallMarkScale = 1.4f;
	/** a bullet's chip in a wall: × HROT's mark size (6 cm ⇒ 13 cm across - the face spalled round the hole; the user, 2026-12-15: "bigger ... better visible") */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") float WallChipScale = 2.2f;
	UPROPERTY(VisibleAnywhere, BlueprintReadOnly, Category = "HROT|DPS") int32 WallMarksShown = 0;
	/** U-26 — the wall marks shown: (point, normal) pairs, world cm, oldest first (a camera script frames them) */
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") TArray<FVector> WallMarkPoses() const;
	/** a muzzle flash's size for the shot renderer per metre of Effect.Size (⚠ a first guess: rifle 1 ≈ 0.3 m, a tank kit's 8 ≈ 2.7 m) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") float FlashPerMetre = 3.f;
	/** U-18h — an animal FAMILY ("Cattle", "Sheep", "Horse", "Dog", "Cat", "Bird", "Poultry", "Pig", "Goat", "Rabbit") → its kind and
	 *  its size on that kind's body; an empty map gets the stand-ins from the Animal Variety Pack (DefaultAnimals) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") TMap<FString, TSoftObjectPtr<UHrotAnimalKind>> AnimalKinds;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") TMap<FString, float> AnimalScales;
	/** the most birds drawn per flock (HROT draws up to 400 boxes; each bird here is a skinned actor) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") int32 MaxFlockDrawn = 40;
	/** U-18h — traffic: the kits of SUMO cars by size (a mover's Length: < 5.5 m a car, < 8.5 m a van / truck, else a bus); a car's
	 *  kit picked by its id among CarKits (the same car on every channel) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") TArray<TSoftObjectPtr<UHrotVehicleKit>> CarKits;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") TArray<TSoftObjectPtr<UHrotVehicleKit>> VanKits;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") TSoftObjectPtr<UHrotVehicleKit> BusKit;
	/** the most traffic movers drawn at once (the nearest-to-nothing rule: the first ones seen); 0 = no limit */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") int32 MaxMovers = 0;
	/** U-18i — the most traffic bodies (cars, pedestrians) created in one frame; 0 = no limit */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") int32 MaxMoverSpawnsPerFrame = 16;
	/** U-18i — the traffic draw distance (cm) from the nearest view: farther movers are not spawned, moved nor animated; 0 = all */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") float TrafficDrawRadiusCm = 80000.f;
	/** where the contract's origin (Session's UTM origin) is in this level, cm */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") FVector OriginCm = FVector::ZeroVector;

	// ── run ──
	/** joins the station (restarts the DDS client, so this world gets the late-join history) */
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") bool Start(int32 Domain, const FString& Partition);
	/** U-19h: hides the components a kit names (its body's own gun) */
	static void HideKitComponents(AActor* A, const UHrotPersonKit* K);
	/** the default kit tables (animals, ground and AIR DIS kits, the domain fallbacks) where the job gave none; idempotent (a rail reads them) */
	void DefaultLife();
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") void Stop();
	/** TEST / tools (CE-12009): `Count` soldiers of the person kit seated in a vehicle's kit seats (SitOn, the seat's clip) - no HROT needed */
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") int32 TestSeatPeople(AActor* Vehicle, int32 Count);

	// ── read back (tests, a HUD) ──
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") double SimNow() const;
	/** T-093: a render job ended - the clock follows SimClock anchors again (a jump step held its epoch at the world's own time) */
	void EndJumpHold() { Clock.EndJumpHold(); }
	/** the sim time the poses were last computed for (the last world tick) — what ShownPosition belongs to */
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") double PlacedAt() const { return Placed; }
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") TArray<int32> EntityIds() const;
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") AActor* ActorOf(int32 EntityId) const;
	/** live 2026-12-11: a man HROT seats where the drawn vehicle has no seat for him (hidden inside it), on a vehicle with a drawn mounted gun -
	 *  the gun's world location (cm), so a possessed gunner looks from his gun, never from inside the stand-in's body */
	bool MountedGunOfSeated(int32 PersonId, FVector& OutGunCm) const;
	/** CE-11084: what the thermal view needs of an entity - its TKB type, its velocity (ENU m/s, the last EntityState), burning (PersonState) */
	bool ThermalFacts(int32 EntityId, int64& OutType, FVector3d& OutVelocity, bool& bOutBurning) const;
	/** U-19g: where an entity IS for a screen pick / mark (Unreal cm): a man's body centre (~1 m up), a vehicle's bounds centre, a body-less unit's anchor; false = not drawn / hidden */
	bool CentreOf(int32 EntityId, FVector& OutUnreal) const;
	/** U-19g: the entity's OWN body as a world box (Unreal cm): a man's skeletal meshes (feet -> head), a vehicle's mesh components (not attached actors, effects, a held rifle),
	 *  a body-less unit's card anchor +-40 cm; bOutMan = a person. false = not drawn / hidden */
	bool BodyBox(int32 EntityId, FBox& Out, bool& bOutMan) const;
	/** the box as text "minx miny minz maxx maxy maxz" (m, 1 decimal) - a scene check reads it */
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS|Test") FString BodyBoxText(int32 EntityId) const;
	/** test hook: a 0.5 m cube ACTOR attached to the entity's actor, UpM metres above it (an M2 mount, an antenna) - the body box and the brackets must ignore it; returns it */
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS|Test") AActor* AttachTestPart(int32 EntityId, float UpM);
	/** the entity's shown position in the CONTRACT's frame (metres, ENU) — what a test compares with the publisher's track */
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") FVector ShownPosition(int32 EntityId) const;
	/** one line: name, domain, type, what drew it, damage */
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") FString Describe(int32 EntityId) const;
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") int32 SpawnedTotal() const { return Spawned; }
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") int32 RemovedTotal() const { return Removed; }
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") int32 EpochResets() const { return Resets; }
	/** what the event topics drew, per kind ("flash", "tracer", "main gun", "explosion Rocket", "detonation", "turret", "not drawn: …") */
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") TMap<FString, int32> EventCounts() const { return Events; }
	/** a person's look this frame: "<role>=<clip> upper <role> weapon <0|1> hidden <0|1> rate <r> aim <twist>/<pitch>" */
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") FString PersonLook(int32 EntityId) const;
	/** U-18h — traffic movers known / drawn now, and one's shown position (contract frame, m) */
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") int32 MoversKnown() const { return Movers.Num(); }
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") int32 MoversDrawn() const;
	/** U-18h — what is burning now: "<jets> jets, <men> men, <spots> spots, <scorches> scorches" */
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") FString FireSummary() const;
	/** U-18h — the ids of entities drawn as animals, and of lit flame jets' shooters */
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") TArray<int32> AnimalIds() const;
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") TArray<int32> JetShooterIds() const;
	/** U-18i — riders seated on a mount now; pedestrian movers drawn now */
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") int32 RidersNow() const;
	/** U-18l — for a camera: the entity's pose for THIS frame (the same rule its actor is placed by — HROT's BeforeDraw, CE-1352), in
	 *  the contract's frame (metres, ENU), and its domain; false when there is none */
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") bool PoseNow(int32 EntityId, FVector& PositionM, FQuat& Rotation, int32& Domain) const;
	/** U-57 — the scenario's saved camera (HROT's Map Camera entity, TKB 7201: "the view the scenario opens in", R-260; NOTE_Ui_To_UnrealIg_Scenario_Initial_Camera):
	 *  its eye (metres, ENU) and view (body +X looks, +Z up), false while none has arrived */
	bool MapCameraNow(FVector& PositionM, FQuat& Rotation) const;
	/** seconds since the first entity arrived (-1 = none yet) - how long a camera waits for the scenario's saved camera */
	double SecondsSinceFirstEntity() const { return FirstEntityReal < 0.0 ? -1.0 : FPlatformTime::Seconds() - FirstEntityReal; }
	static constexpr int64 MapCameraType = 7201;   // HROT TkbEntityTypes.MapCamera
	/** the entity an actor draws (0 = none) — a pick under the cursor */
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") int32 EntityOfActor(const AActor* Actor) const;
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") FVector EnuMToUnreal(FVector PositionM) const { return FVector(PositionM.X, -PositionM.Y, PositionM.Z) * 100.0 + OriginCm; }
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") FVector UnrealToEnuM(FVector Location) const { const FVector L = (Location - OriginCm) / 100.0; return FVector(L.X, -L.Y, L.Z); }
	int32 DomainPerson() const; int32 DomainAir() const; int32 DomainAnimal() const;
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") int32 WalkersDrawn() const;
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") TArray<int32> RiderIds() const;

	// ── U-18p: round 7 (SimNetGateway DD-022 §3b-3d, §3g) — HrotDpsWorldClock.cpp ──
	/** report this world to the station as one to WAIT FOR on every load (ClientWorld.WaitForMe); false = a passive viewer */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") bool bWaitForMe = true;
	/** U-18r — load the level of the station's terrain (Session.Terrain, UHrotDpsSubsystem::LevelForTerrain); false = stay in this level */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") bool bFollowTerrain = true;
	/** the station's terrain now ("" before a Session) */
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") FString StationTerrain() const { return ShownTerrain; }
	/** U-20: HROT's building damage (DPS_BuildingDamage) drawn on the house tiles */
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") class UHrotBuildingDamage* Buildings();
	/** U-21: HROT's reshaped ground (DPS_HeightPatch) and craters (DPS_GroundDamage) drawn on the Landscape */
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") class UHrotGroundChange* Ground();
	/** CE-11110: the lone trees HROT felled (DPS_FelledTrees) - a stump and the tree laid along its fall */
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") class UHrotFelledTrees* Trees();
	/** U-21: the drawn ground's change at an Unreal location (cm) - a trace against the Landscape's collision adds it */
	float GroundChangeCmAt(const FVector& Unreal) const;
	/** U-46: the DRAWN ground under an Unreal point (cm): the landscape's collision plus the scenario's reshaping (a trench); false off the landscape */
	bool DrawnGroundCm(const FVector& Unreal, double& OutZ) const;
	/** U-18t — show a terrain by NAME without a station (a preview; the packaged client's -HrotIgTerrain=<name>): resolve it like a Session's
	 *  (mounting its package) and open its level unless it is this one. "" = done or already here, else why not */
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") FString ShowTerrain(const FString& Terrain);
	/** "anchored continuous|stepped|samples sim <t> scale <s> epoch <e> step <n> | offset <ms> rtt <ms> echoes <n>/<dropped> | steps <n> anchors <n>" */
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") FString DescribeClock() const;
	/** "none" or "<source> <mode> target <id> d <m> side <s> cut <n> at (x, y, z) fov <deg>" — the station's suggested view now */
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") FString DescribeView() const;
	/** what ClientWorld last said: "<epoch> Ready|Loading|Failed <step>" */
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") FString DescribeClientWorld() const { return WorldSaid; }

	// ── U-18y: entity labels (HROT's cards; HrotDpsCards.cpp, HrotCardLayer) ──
	/** the owner's numbering (SimNetGateway R-143 / DD-024): 1 = no labels, 2 = commanders (squad and above, with the NATO symbol) + every
	 *  aircraft, 3 = every unit. An aircraft's card is never cut by distance (R-144: rule A is the client's).
	 *  ⚠ until the gateway carries HROT's card gizmos (NOTE-2026-11-21-Unreal-Labels-Via-Gizmos G-1) the cards are a STAND-IN built here
	 *  from Entity data in HROT's shape — and DPS says nothing about commanders yet, so mode 2 shows the aircraft only */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") int32 LabelMode = 2;
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") void CycleLabels() { LabelMode = LabelMode % 3 + 1; }
	// U-18y (user 2026-11-22): the client draws its cards from entity data; HROT's own cards over gizmos (DD-024: UnitCards / UnitSymbols /
	// Labels) are OPTIONAL - subscribed only when this is set (-HrotIgWireCards)
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") bool bWireCards = false;
	/** "labels <mode>: <n> cards, <r> repaints, <b> rebuilds" */
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") FString DescribeLabels() const;
	UPROPERTY(Transient) TObjectPtr<class UHrotCardLayer> Cards;

	// ── U-18z: HROT's gizmos (GizmoView / GizmoFrame; HrotDpsGizmos.cpp) ──
	/** the layers asked of the station (HROT DebugTraceLayers names: Paths, Contacts, FireTraces, ...); empty = no view, no work */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") TArray<FString> GizmoLayers;
	/** the gizmo lines' look (compared in the scene): the material variant ("Post" = after TSR, the default; "" = M_HrotGizmoLine after DOF; "NoRaa") and the thinnest line in px */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") FString GizmoLineMaterial = TEXT("Post");
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") float GizmoLinePxFloor = 2.5f;
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") void SetGizmoLayers(const TArray<FString>& Layers);
	// ── U-19b: the squad's radio (HrotVoiceLines → UHrotVoicePlayer; docs/designs/IG/DESIGN_IG_Squad_Radio.md) ──
	/** a Synthetic report (a rail's / the debug API's) is not spoken when this is set (V-4: spoken by default) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|DPS") bool bSilentSynthetic = false;
	/** the net the listener is on: the unit of the man the camera follows - his EntityStatus.UnitId (T-068); without one, the nearest same-side IsUnit entity within 150 m (V-2); himself when he is one; 0 = none */
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") int32 ListenerNet() const;
	/** "gizmos asked [..], <n> layers shown, <p> primitives, <f> frames" */
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") FString DescribeGizmos() const;

	/** the station's suggested view (View) for THIS frame, dead-reckoned on the sim clock like an entity (Hermite-free LIVE mode) */
	struct FViewNow
	{
		bool bHas = false;           // a View instance with a source
		uint8 Source = 0, Mode = 0;  // ViewSource, ViewMode
		int32 TargetId = 0;          // bound to this unit (0 = none)
		float Distance = 0, Side = 1;
		uint32 CutSeq = 0;
		FVector3d P = FVector3d::ZeroVector;   // contract m
		FQuat4d Q = FQuat4d::Identity;         // body -> ENU, forward +x
		float FovDeg = 60;                     // VERTICAL (HROT's FovyDegrees)
	};
	FViewNow ViewNow() const;
	/** U-19e (F-3) — the director's fade and subtitle as the last View sample said (no client-side timing); bHas = the station sends a view */
	struct FOverlayNow { bool bHas = false; FString Subtitle; uint8 Pos = 0; float Alpha = 1, Fade = 0; };
	FOverlayNow OverlayNow() const;
	/** what the live HUD drew in director mode (probes for the scene) */
	void NoteOverlayDrawn(bool bSubtitle, bool bFade) { if (bSubtitle) ++OverlaySubtitlesDrawn; if (bFade) ++OverlayFadesDrawn; }
	UPROPERTY(VisibleAnywhere, BlueprintReadOnly, Category = "HROT|DPS") int32 OverlaySubtitlesDrawn = 0;
	UPROPERTY(VisibleAnywhere, BlueprintReadOnly, Category = "HROT|DPS") int32 OverlayFadesDrawn = 0;
	/** U-25: tracer streaks drawn in the last frame (a rail / a camera script waits for one), and every tracer round streaked so far */
	UPROPERTY(VisibleAnywhere, BlueprintReadOnly, Category = "HROT|DPS") int32 TracersThisFrame = 0;
	UPROPERTY(VisibleAnywhere, BlueprintReadOnly, Category = "HROT|DPS") int32 TracerRoundsSeen = 0;
	void FollowTerrain(uint32 NewEpoch, const FString& Terrain);
	FString WorldFail, PendingLevel, ShownTerrain, ShownBase, ShownOverlay;
	bool bLeaving = false;
	/** U-18q — the station's TimelineEpoch now (0 before an anchor) */
	int64 TimelineEpochNow() const { return Clock.GetTimelineEpoch(); }

	virtual bool DoesSupportWorldType(const EWorldType::Type T) const override { return T == EWorldType::Game || T == EWorldType::PIE; }
	virtual void Deinitialize() override;
	virtual void Tick(float DeltaTime) override;
	virtual TStatId GetStatId() const override { RETURN_QUICK_DECLARE_CYCLE_STAT(UHrotDpsWorld, STATGROUP_Tickables); }
	int32 PlacedActors = 0;   // U-19h ⑱: actors whose transform Place set this frame (the CSV profiler's HrotDps/PlacedActors)

private:
	struct FEnt
	{
		bool bHasEntity = false, bHasState = false;
		int64 TypeId = 0;
		uint8 Domain = 0, Damage = 0;
		FString Name, Dis, DrawnAs;
		FHrotDpsTrackPoint Track;
		float Bank = 0, MeshYaw = 0, MeshZ = 0;
		bool bGunSaid = false;   // GunOnCarrier logged its numbers once
		TArray<TWeakObjectPtr<class UStaticMeshComponent>> RackShells; int32 RackShown = -1; TSet<int32> RackDropped; int32 PutDownOtherId = 0;
		double NextMoanAt = 0; double ScreamedFor = 0; double TalkNextAt = 0;   // U-101 E
		double PanicSince = 0, NextScreamAt = 0;   // U-80: in panic since (sim s; 0 = not), his next scream
		TWeakObjectPtr<class UStaticMeshComponent> HeldBag;   // U-81: the handbag in his right hand (HROT HeldItem Bag)
		bool bWasArmed = false, bWasPistol = false; TWeakObjectPtr<class UStaticMeshComponent> DroppedGun; TWeakObjectPtr<class UStaticMesh> DropMesh; bool bRoundAlongFlight = false; FQuat RoundQ = FQuat::Identity; bool bRoundQ = false;   // U-97: an arrow / a bomb points along its flight   // U-97: the gun he holds (ours or the 9 mm - barrel +X), dropped when he dies   // U-79: his weapon, dropped beside him when he died   // U-76: the wounded man's voice - his next moan (sim s), the DownSince he screamed for   // U-75: the rounds HROT says it released (Round.ShooterId), one sample may repeat
		bool bHandItem = false;   // U-102: a hand weapon item (hidden while held)
		uint8 PropsState = 0;   // U-101 B: the outfit's own props - 0 shown, 1 the phone only, 2 hidden
		FVector SeatLocal = FVector::ZeroVector; int32 SeatLocalFor = 0;   // U-99: HROT's seat point for him (vehicle frame, cm), on that vehicle
		int32 CarryOtherId = 0;   // U-75: PersonState.CarryOtherId - a carried man's carrier, a carrier's casualty   // U-75: a bomber drone's grenades on its rack
		bool bNoDrawnSeat = false;   // a person HROT seats on a vehicle whose drawn model has no such seat: drawn as inside (UpdateRiding)
		bool bGunRoofDone = false; double GunRoofAboveCarrierCm = 0.0; bool bGunOnDrawnRoof = false;   // live 2026-12-11: the drawn roof under the gun, found once
		float StepPhase = 0;   // U-18n: the stride, a footstep at each whole number
		uint8 Side = 0;
		int32 ParentId = 0;   // Entity.ParentId: mounted on / part of another entity
		HrotCards::FStatusFacts Status;   // U-18y (DD-025): the gateway's EntityStatus (Status.bHas = one arrived); StatusKey = its hash
		uint32 StatusKey = 0;
		int32 UnitId = 0;       // U-19b / T-068: EntityStatus.UnitId - the unit (IsUnit commander) this man belongs to, 0 = none / not sent
		bool bIsUnit = false;   // U-18y: Entity.IsUnit — a body-less commander (DD-024): no stand-in body, its card at its position + 2 m
		// a person (U-18d)
		bool bHasPerson = false;
		double TiltLoggedAt = -1e9;   // the "arrives tilted" diagnostic: last log (real s)
		HrotDpsPeople::FIn Person;
		HrotDpsPeople::EGait LastGait = HrotDpsPeople::EGait::Idle;
		double LastYawDeg = 1e9; float YawRate = 0.f; bool bTurning = false; bool bAnimChecked = false;   // U-77: the body checked once for a pose it cannot animate   // U-76: his drawn heading's rate (deg/s, Unreal: + = to his right), smoothed
		int32 AimTargetId = 0;
		FVector3d AimPoint = FVector3d::ZeroVector;
		double AimTwist = 0, AimPitchNow = 0;   // eased, degrees
		FString Look;
		bool bFlinching = false, bKicking = false;
		FName LastRole;
		double ShotAt = -1, HitAt = -1;
		uint8 ActiveSlot = 0;                // PersonState.ActiveSlot: his selected weapon mount (U-18f)
		double RocketFiredAt = -1;           // real seconds of his last rocket / ATGM shot (the tube, when no type data says)
		uint8 StateDamage = 0, LookDamage = 0;   // EntityState.Damage and VehicleLook's verdict; the shown damage is the worse
		// a flyer (VehicleLook.Airborne, gateway T-079): its speed and climb on screen (m/s, smoothed) choose beat or glide (DESIGN_Dragon §8.2)
		bool bVehicleAirborne = false, bFlightPrev = false;
		FVector3d FlightPrevP = FVector3d::ZeroVector;
		float FlightSpeed = 0.f, FlightClimb = 0.f;
		bool bBurning = false;   // real seconds of his last shot (the kick) and of the last hit on him (the flinch)
		// T-083 (DD-035): a bridge layer's span - VehicleLook.BridgeLayer (0 NoSpan, 1 Carried, 2 Laying, 3 Recovering) and the span drawn on it
		uint8 BridgeLayer = 0;
		TWeakObjectPtr<class UStaticMeshComponent> Span;
		// T-084 (DD-035): a roadblock - its own size from Obstacle (m: length along the heading, width, height); drawn from it, not as a box of the domain
		bool bObstacle = false;
		FVector ObstacleSize = FVector::ZeroVector;
		uint8 ObstacleShownDamage = 255;
		// U-41 (DD-045): a PLACED LADDER's ends as HROT found them (Obstacle.LadderLinked / LadderFoot / LadderTop; never re-derived, R-157)
		// U-39 (HROT CE-13094): opening 0's motion (VehicleLook.Openings - the landing craft's RAMP): progress = lerp(1 - target, target,
		// clamp((t - ChangedAt) / Seconds)) (HROT's VehicleOpenings.Progress); drives the kit's hinged parts (AHrotVehicle::SetOpen)
		// U-42: a crossing's body kept on HROT's ground (the clip's lowest bone eased onto his feet point) - the leader mesh's own offset and the lift
		bool bLeaderBase = false; FVector LeaderBase = FVector::ZeroVector; float CrossDrop = 0.f;
		double SeatHipZ = TNumericLimits<double>::Lowest();
		// U-46: a climb OUT of a trench drawn at the trench wall, not along HROT's straight line - the actor's offset from HROT's pose (world cm),
		// and the lip measured once per crossing (keyed by its LinkStart): the anchor where he stands facing the wall, the lip, the drawn heights
		FVector CrossShift = FVector::ZeroVector;
		bool bLieShift = false;   // U-69: CrossShift holds a lying man's pelvis over HROT's point (cleared when he is no longer lying)
		double LipFor = -1.0; FVector LipAnchor = FVector::ZeroVector; FVector LipDir = FVector::ForwardVector; double LipTopZ = 0.0;
		FVector LastTrenchAt = FVector::ZeroVector;   // U-46: where the climb last drew his feet - held while the clip's pose still shows (the anim lags the actor)
		double LipEnd = -1.0;   // U-46: when the measured climb ends (sim s) - the 1.5 s after it are logged (live: "teleports few meters above and then falls")
		// U-46 c (user 2026-12-22: "there is not smooth transition but unnatural switch - can you blend the poses?"): the climb-out's blend IN (from where he
		// was drawn before the crossing) and OUT (from the crouch where the climb left him) - the actor glides with the pose crossfade, same alpha
		bool bLadderShift = false; double LadderShiftZ = 0.0;   // U-72: the ladder body lowered onto HROT feet (CrossShift.Z)
		bool bClimbBlendIn = false, bClimbBlendOut = false, bClimbDrawn = false; FVector ClimbBlendFrom = FVector::ZeroVector; float ClimbBlendAlpha = 0.f; double ClimbBlendStart = 0.0;
		float SwimPitch = 0.f;   // U-43: a swimmer's body tilted head-up (deg) - a soldier in kit swims head up, legs low   // U-43: where his hips were drawn on his last seat (world cm) - over a boat's side he starts from there
		bool bHasOpening0 = false; float Open0Target = 0.f, Open0Seconds = 0.f, Open0Shown = -1.f; double Open0ChangedAt = 0;
		// U-68: EVERY opening by HROT's OpeningId (the ambulance's two rear doors) - a kit part turns by its own (FHrotVehiclePart.Opening)
		struct FOpenIn { float Target = 0.f, Seconds = 0.f, Shown = -1.f; double ChangedAt = 0; };
		TMap<int32, FOpenIn> Opens;
		bool bSiren = false, bSirenShown = false, bBeacon = false; TWeakObjectPtr<class UAudioComponent> SirenAudio;   // U-73: DD-051 VehicleLook.Siren / EmergencyBeacon
		uint32 LightMask = 0, LightMaskShown = 0xFFFFFFFFu;   // U-68: VehicleLook.LightMask (bit i = the type's light group i)
		bool bLadderLinked = false;
		FVector3d LadderFoot = FVector3d::ZeroVector, LadderTop = FVector3d::ZeroVector;
		// U-18h — an animal: Animal's state, its flock's birds
		bool bAnimal = false, bHasAnimal = false, bDangerous = false, bAirborne = false;
		uint8 AnimalMode = 0, FlockMode = 0, Family = 0;
		int32 FlockCount = 0;
		uint32 FlockSeed = 0;
		TArray<TWeakObjectPtr<AHrotAnimal>> Birds;
		// U-18h — a lit flame jet (FlameJet), and a burning man (PersonState.Burning)
		bool bJet = false, bPersonBurning = false, bShownBurning = false;
		FVector3d JetAim = FVector3d::ZeroVector;   // contract m
		int32 JetTarget = 0;
		float JetRange = 0, JetIntensity = 0;
		TWeakObjectPtr<UHrotFlamethrower> JetComp;
		// U-66: a flame STREAM's landing (LiquidStream Kind Flame, active) - the jet ends there
		bool bFlameStream = false;
		FVector3d FlameStreamLanding = FVector3d::ZeroVector;   // contract m
		// U-18i — the body's kit (a soldier's or a civilian's), and a seat on a mount it RIDES (PersonState.SeatVehicleId / SeatIndex)
		TWeakObjectPtr<UHrotPersonKit> Kit;
		int32 SeatVehicleId = 0;
		uint8 SeatIndex = 255, RidingSeat = 255;
		// U-49 (DD-046): a man STANDING in a moving building (PersonState.AboardVehicleId / AboardLocal / AboardYaw) - drawn at the vehicle's pose x Local
		FString Layout;                                  // U-49: VehicleLook.Layout ("" = none)
		double DescentPhaseStart = 0;                    // U-49 (DD-047): sim s the phase began
		TWeakObjectPtr<UStaticMeshComponent> CanopyComp, FallenComp, SeatComp;
		uint8 CanopyShown = 255;                         // the canopy kind its components were made for
		bool bRopesOut = false; float RopeLength = 0;   // a helicopter's fast ropes (VehicleLook)
		TArray<FVector3d> RopeAnchors;                  // vehicle frame, m
		TArray<TWeakObjectPtr<UStaticMeshComponent>> RopeComps, CoilComps;
		// CE-11137 (DD-049): a vehicle's AIR DROP - its descent (as a man's; DescentPhaseStart above) and its rig, from VehicleLook
		uint8 CargoKind = 0, CargoPhase = 0, CargoFailed = 0; bool bCargoRigged = false, bCargoTouchedDown = false; float CargoOpenSeconds = 4.f;
		FBox CargoBox = FBox(ForceInit);                 // the vehicle's own box in its actor (cm), measured once before the platform is added
		TWeakObjectPtr<UStaticMeshComponent> PlatformComp, CargoCanopyComps[3], CargoFallenComps[3], SlingComps[4];
		// CE-11136 (DD-048): an air show's DISPLAY SMOKE - the state, and where this stretch of trail last left a puff (world cm)
		bool bDisplaySmoke = false, bSmokeHasLast = false; uint32 SmokeRgba = 0; double SmokeSince = -1; FVector SmokeLastU = FVector::ZeroVector; int64 SmokeEpoch = 0;
		TWeakObjectPtr<UProceduralMeshComponent> LayoutMesh; int32 LayoutBuilt = -1;
		int32 AboardVehicleId = 0;
		FVector3d AboardLocal = FVector3d::ZeroVector;   // contract m, the vehicle's frame (x forward, y left, z up from its origin)
		float AboardYaw = 0;                             // rad, CCW from the vehicle's +X
		bool bCarMirror = false;   // U-86: drawn mirrored for a car clip on the other side
		// U-89: the boarding table's row for the crossing he is on (null = no clip: drawn walking along HROT's path), its vehicle, and the
		// crossing it was resolved for (HROT's LinkStart; resolved once per crossing)
		const HrotDpsPeople::FBoardRow* Board = nullptr;
		int32 BoardVehicleId = 0;
		FVector BoardShift = FVector::ZeroVector;   // U-95: a borrowed row moved to HROT's seat point (the vehicle's frame, cm); 0 for a vehicle's own row
		double BoardFor = -1;
		double PoseCheckAt = 0;   // U-90: the next drawn-pose check (real s)
		float CarryTurnDeg = 0.f; // U-90: the carried man's walking turn this frame (about his pelvis, Place)
		double PunchAt = -1, PunchedAt = -1;   // U-82: a blow struck by him / at him (real s; -1 none)
		double ThrowAt = -1; bool bThrowing = false; bool bFlamerLook = false, bFlamerChecked = false;   // the flamethrower man by his mount category - looked up once   // CE-12016: a grenade / stone thrown (its Fire), drawn for the throw clip's length
		bool bRiding = false, bNoSeatCounted = false;
		TWeakObjectPtr<AActor> RidingOn;
		TWeakObjectPtr<class UAnimSequence> SeatPose;
		// a round in flight (U-18e)
		bool bRound = false, bLying = false;
		bool bStreaked = false;
		FVector3d Muzzle = FVector3d::ZeroVector;   // U-25: the Round's muzzle (ENU m) - a tracer's streak never reaches behind it
		int64 MunitionType = 0;
		// U-104 E: HROT's Appearance (DPS_Appearance): 0 unknown, 1 male, 2 female - the body is chosen by it
		uint8 Sex = 0; bool bHasAppearance = false; uint8 Redressed = 0;
		bool bFirstPlace = true; double LastTurnPlaceReal = 0, LastTurnLogReal = 0;   // U-104: the drawn turn's limiter (Place)
		bool bStanding = false, bStandingDecided = false; double FirstSeenReal = -1.0;   // a weapon system with a standing kit, no vehicle near it (decided 1 s after it first appears)
		bool bGun = false; int32 GunCarrier = 0;   // U-19h: a weapon system drawn as a gun - it sits on the vehicle it stands on (HROT sends no mount height)
		double LaunchedAt = 0;
		float BurnSeconds = 0;
		float TurretYaw = 0, GunPitch = 0;   // Unreal degrees (Articulation turret 0)
		float ArtLoggedYaw = 1e9f, ArtLoggedPitch = 1e9f;   // live 2026-12-12: a gun traverse as sent, logged on a 5 deg change
		double MainGunAt = -1;               // real seconds of its last main-gun shot (its flash stands for the Effect's)
		FHrotDpsPose Shown;
		FHrotDpsCorrection Blend;
		double BlendStart = -1;   // real seconds; < 0 = no correction running
		double SampleReal = -1;   // U-18p: real seconds of the last EntityState — older than the last timeline jump = no blend
		TWeakObjectPtr<AActor> Actor;
	};
	TMap<int32, FEnt> Ents;
	// U-18p — the clock's feed, the suggested view, ClientWorld
	struct FView
	{
		bool bHas = false;
		uint8 Source = 0, Mode = 0;
		int32 TargetId = 0;
		float Distance = 0, Side = 1, Fov = 60, FovRate = 0;
		float Fade = 0, SubAlpha = 1; uint8 SubPos = 0; FString Subtitle;   // U-19e: the director's fade and subtitle (P-8), as the last sample said
		uint32 CutSeq = 0;
		FHrotDpsTrackPoint Track;
		FHrotDpsCorrection Blend;
		double BlendStart = -1, SampleReal = -1;
	};
	FView View;
	double TimelineCut = -1;   // real seconds of the last timeline jump (a seek, a load): curves never blend across it
	double NextProbe = 0, NextWorldReport = 0;
	uint32 WorldSaidEpoch = 0; uint8 WorldSaidState = 0;
	FString WorldSaid;
	int32 Anchors = 0, Steps = 0, JumpSteps = 0, AckWanted = 0, ViewSamples = 0;
	void OnSimClock(const struct FHrotDpsSample& S);
	void OnClockEcho(const struct FHrotDpsSample& S);
	void OnClockStep(const struct FHrotDpsSample& S);
	void OnView(const struct FHrotDpsSample& S);
	void OnTimelineJump(double Real);
	void TickClock(double Real);
	void StartClock(class FHrotDpsClient& C, uint64 ClientId);
	void StopClock();
	TSharedPtr<class FHrotDpsProbeThread> Probe;
	uint64 MyClientId = 0;
	bool bLoggedStepped = false, bLoggedOffset = false;
	FHrotDpsPose ViewPoseAt(double Real) const;
	void TickCards();
	struct FGizmoPrim
	{
		uint8 Shape = 0; FColor Colour = FColor::White; float Width = 0; FString Text; TArray<FVector> Points;
		// HROT M18 draping (GizmoRenderer3D.cs): a shape whose points are all z = 0 lies on the ground. Done ONCE per gizmo frame (the points are kept
		// when the next frame resends the same shape on the same terrain), the camera-driven rebuilds only redo the ribbon widths
		bool bDraped = false, bGround = false; uint32 DrapeStamp = 0;
		TArray<FVector> Drape;   // Unreal world cm: the ground polyline (every 3 m), lifted; a closed shape repeats its first point
	};
	TMap<FString, TArray<FGizmoPrim>> GizmoLayersShown;
	/** U-18y — DD-024: the card-space primitives of each layer, and the cards they make (regrouped when a frame arrives, not per frame) */
	TMap<FString, TArray<HrotCards::FGizmoCardPrim>> GizmoCardPrims;
	struct FWireCard { TArray<HrotCards::FGizmoCardPrim> Prims; uint32 Key = 0; };
	TMap<int32, FWireCard> WireCards;
	bool bWireCardsDirty = false;
	int32 SentLabelMode = -1;
	void RegroupWireCards();
	double NextGizmoView = 0;
	bool bGizmoViewSent = false;
	int32 GizmoFrames = 0, GizmosDrawn = 0;   // GizmosDrawn: primitives drawn in the last frame
	void OnGizmoFrame(const struct FHrotDpsSample& S);
	void OnUtterance(const struct FHrotDpsSample& S);
	void OnReport(const struct FHrotDpsSample& S);
	void OnOrder(const struct FHrotDpsSample& S);
	/** hand a cue to the player: heard from entity `FromId` (the net it speaks on), at his head / unit anchor */
	/** Why: the HROT meaning shown in the sound log (U-19f); "{who}" in it becomes the speaker ("man 31" / "unit 9") */
	void SayCue(FVoiceCue Cue, int32 FromId, int32 ToId, bool bShout, const FString& Why = FString());
	FHrotCallsigns Callsigns;
	FHrotVoiceGate VoiceGate;   // §9.3 R-1 / R-2: a repeat of the same report / order stays silent (logged)
	/** a repeat the gate kept silent: counted and written to the sound log, so a flood (a flip-flop) stays visible */
	void SayRepeatSilenced(const FString& Why);
	// -- U-19c: bursts (DD-027): one held clip per burst, cut when the rounds stop --
	FHrotBurstTracker Bursts;
	// -- U-19d: ambience layers (-> UHrotAmbiencePlayer) and weather (-> the soundscape's RainAmount / WindAmount) --
	FHrotWeatherPick Weather;
	double NextWeatherAt = 0;
	bool bHandSaved = false;   // the soundscape's hand / console rain and wind, kept while weather rows rule
	float HandRain = 0.f, HandWind = 0.f;
	void OnAmbience(const struct FHrotDpsSample& S);
	void OnWeather(const struct FHrotDpsSample& S);
	void ApplyWeather();
public:
	/** "<rain> <wind>" the weather rows give at the camera now, or "none" when no row exists (the soundscape keeps its hand / console values) */
	UFUNCTION(BlueprintCallable, Category = "HROT|DPS") FString DescribeWeather() const;
private:
	/** true = this round's own sound is handled by the burst logic (started the burst's clip, or covered by it); false = play it per round */
	bool BurstSound(uint32 BurstId, int32 Rounds, int32 Index, const TCHAR* Stem, const FVector& At, class USoundAttenuation* Att, class USoundConcurrency* Con);
	void SendGizmoView(double Real);
	void DrawGizmos();
	/** U-18z: the gizmo lines live in OUR line batcher, rebuilt when a frame arrives (a one-frame DrawDebug from a subsystem's tick was
	 *  flushed before it was drawn: measured "6 drawn", nothing on screen); the texts are text-only cards */
	struct FGizmoText { FVector At; FString Text; FColor Colour; uint32 Key = 0; };
	TArray<FGizmoText> GizmoTexts;
	bool bGizmosDirty = false;
	/** the camera the lines' widths were built for (px -> cm depends on distance and FOV): rebuilt when it moves > 10 % of the nearest line's distance, or the FOV / viewport changes > 15 % */
	FVector GizmoBuiltFwd = FVector::ForwardVector;   // the ribbons face the camera: rebuilt when it turns > 2 deg
	// U-44 (user: "a wake behind a moving floating object in the water? ship, soldier"): the foam behind a moving boat or swimmer - look only
	struct FWake { TWeakObjectPtr<class UProceduralMeshComponent> Mesh; TWeakObjectPtr<class UMaterialInstanceDynamic> Mid; float Strength = 0.f; float HalfLenCm = -1.f; double StillZ = TNumericLimits<double>::Lowest(); };
	TMap<int32, FWake> Wakes;
	TWeakObjectPtr<AActor> WakeHolder;
	void TickWakes(double SimNow, float Dt);
	bool IsBoat(const FEnt& E) const;
	TWeakObjectPtr<class UProceduralMeshComponent> GizmoMesh;   // the thick anti-aliased lines: one camera-facing ribbon quad per segment (M_HrotGizmoLine)
	TArray<FVector> GizVerts, GizNormals; TArray<int32> GizTris; TArray<FVector2D> GizUv; TArray<FColor> GizCols;   // reused, never shrunk (R-2084)
	int32 GizSectionVerts = -1;
	FString GizBuiltMaterial; float GizBuiltFloor = 0;
	FVector GizmoBuiltLoc = FVector::ZeroVector; float GizmoBuiltTanHalfFov = 0, GizmoBuiltW = 0, GizmoNearestCm = 1e9f;
	TWeakObjectPtr<class ULineBatchComponent> GizmoLines;
	// U-18h — traffic (Mover / MoverTracks: never an Entity)
	struct FMover
	{
		bool bInfo = false;
		uint8 Kind = 0;
		float Length = 0, Width = 0;
		uint32 Colour = 0, Seed = 0;
		int64 TypeId = 0;   // U-92: the mover's TKB type - it picks the kit, as for an entity
		TArray<HrotDpsLife::FKnot> Knots;
		TWeakObjectPtr<AActor> Actor;
		bool bSkipped = false;
	};
	TMap<int32, FMover> Movers;
	/** U-18i — pedestrian movers drawn as people: a person entry per mover id (ApplyPerson drives the body by its speed) */
	TMap<int32, FEnt> Walkers;
	double NewestBatchSim = -1e300, NewestBatchAt = 0;
	// U-18h — fires and scorches by their holder (FireSpots / GroundMarks keyed by EntityId; the holder need not be drawn)
	struct FSpot { FVector3d P; float Radius = 0, Intensity = 0, Seconds = 0; double Since = 0; TWeakObjectPtr<AHrotGroundFire> Fire; float ShownStrength = -1; };
	TMap<int32, TArray<FSpot>> Spots;
	void FireDetail();   // U-71: the fires' detail by distance, within FireBudget emitters
	static constexpr int32 FireBudget = 500;
	double NextFireDetail = 0;
	TArray<TPair<double, class AHrotGroundFire*>> FireOrder;
	// U-71 (CE-13336, HrotDpsNight.cpp): street lamps along HROT's roads, windows lit by the hour - by the sun HROT sends
	void TickNight();
	void BuildLamps();
	static float LitShare(float SunElDeg, float SunAzDeg);
	TWeakObjectPtr<AActor> LampHolder; TWeakObjectPtr<class UMaterialInstanceDynamic> LampGlow;
	TArray<FVector> LampHeads; TArray<TWeakObjectPtr<class UPointLightComponent>> LampPool; TArray<TPair<double, int32>> NearLamps;
	FString LampsTerrain; int32 LampTries = 0; double NextNight = 0; bool bHaveSun = false, bLampsOn = false; float NightSunEl = 45.f, NightSunAz = 180.f;
	// U-66 (CE-11139, DD-050) — a hose's water / a flamethrower's fuel: ONE arc per thrower (LiquidStream keyed by EntityId), as HROT traced it.
	// Water is drawn as the arc (AHrotLiquidStream); flame by the thrower's flamethrower look aimed at the stream's landing (drawn once)
	struct FLiquid { bool bActive = false, bWater = false, bSteam = false, bDirty = true; FVector3d Origin, Velocity, Landing; float Flight = 0, Half = 0, Splash = 0;
		uint8 LandedOn = 0; TWeakObjectPtr<AHrotLiquidStream> Arc; double NextSpray = 0; };
	TMap<int32, FLiquid> Liquids;
	TMap<int32, TArray<TWeakObjectPtr<ADecalActor>>> Scorches;
	// T-083 (DD-035): a laid bridge per span entity, its deck and ramps from Deck (ground-relative corners laid on OUR terrain)
	TMap<int32, TWeakObjectPtr<AActor>> Decks;
	FHrotDpsClock Clock;
	uint32 Epoch = 0;
	bool bEpoch = false;
	TArray<TPair<FString, int32>> Subs;
	int32 Spawned = 0, Removed = 0, Resets = 0;
	double Placed = 0;
	/** the real time this frame's bodies were placed at (Tick); PoseNow answers at it, so a camera on a unit sees it exactly where it is drawn */
	double PlacedReal = -1.0;
	TMap<FString, int32> Events;
	struct FRoundLook { float Length = 0, Diameter = 0; bool bSmokeTrail = false, bTracer = false; uint8 Shape = 0; };   // U-97: MunitionLook.Shape
	TMap<int64, FString> TypeNames;   // U-97: every TkbType record's name (a munition's picks its model: "smoke", "stun", "GBU", "JDAM", "IED" ...)
	UStaticMesh* RoundModelOf(const FEnt& E, bool& bAlongFlight);
	UPROPERTY(Transient) TMap<FString, TObjectPtr<UStaticMesh>> RoundMeshes;   // U-97: held (a loaded-and-unheld mesh is collected)
	TMap<int64, FRoundLook> RoundLooks;   // MunitionLook, by munition type
	TMap<int64, TArray<FString>> MountCategories;
	TSet<int64> HandWeaponTypes;   // U-102: weapon ITEM types whose mount looks like a hand weapon
	TMap<int64, TArray<FVector>> TypeSeats;   // U-102: each type's seat points (CarrierDefDto.Seats) in the kit frame (cm, +y right)
	TMap<int64, TArray<FString>> MountWeaponTypes;   // U-97: each mount's WeaponMountDto.WeaponType, by the same index
	UPROPERTY(Transient) TMap<FString, TObjectPtr<UStaticMesh>> GunMeshes;   // U-97: the guns drawn (held: a loaded-and-unheld mesh is collected)
	const HrotDpsPeople::FGunLook* GunLookOf(const FEnt& E) const;
	UAnimSequence* CrowdClip(const class USkeletalMeshComponent* Leader, FName Role, int32 Id, float& OutWalkSpeed);   // U-101 A
	TMap<FString, TArray<TObjectPtr<UAnimSequence>>> CrowdClips;   // U-101 A: by build|role (kept alive: the world's UPROPERTY map below holds them)
	UPROPERTY(Transient) TArray<TObjectPtr<UAnimSequence>> CrowdClipsHeld;
	UStaticMesh* GunMeshOf(const HrotDpsPeople::FGunLook& G);
	/** a placed charge item (every mount grenade-like, a "charge" / IED weapon type) - drawn as the device on the ground */
	bool IsPlacedCharge(int64 TypeId) const;
	static bool NoLeftHand();
	TSet<FString> ReportedMountCats;
	TMap<int64, int32> BombRack;   // U-75: a type's drop-rack rounds (WeaponSuiteDto: a bomb mount's ammunition)
	/** TkbType Body.Geometry (BodyGeometryDto): a CENTRE-OF-GRAVITY type's lowest ground contact, cm along body z (< 0) — its feet are there, so the
	 *  kit (feet at its origin) is drawn at position + rotate(orientation, (0, 0, drop)). HROT note Dragon_Height_Answer (ui 1d35c4fcb) */
	TMap<int64, float> RestDropCm;
	TMap<int64, TMap<int32, int32>> DoorSlots;   // U-95: a type's opening id -> its door slot (FL 0, FR 1, RL 2, RR 3), by the opening's NAME (VehicleOpeningsDto)
	TMap<int64, TArray<TSoftObjectPtr<UHrotVehicleKit>>> KitChoicesByType;   // U-95: a traffic type's kits (the same boarding class), one per car by its id
	/** U-32 — the TKB types that are IRREGULAR (their OutfitDto's top options name no "Uniform"), from DPS_TkbType */
	TSet<int64> IrregularTypes;
	/** U-30 live (CE-13041) — DPS_TerrainPart by label (HROT's PartsOf, the list the offline look level draws: hrot_parts_mesh.py); drawn as ONE
	 *  procedural mesh, rebuilt a moment after the last change. A part with no material (a house: the level has it) or ground-relative is not drawn */
	/** U-67: bGroundRel = a bridge's slab / ramp (DD-036 "as Deck"): each point's Z is its height ABOVE THE GROUND under it; Structure = the bridge it belongs to */
	struct FPartIn { uint8 Kind = 0; TArray<FVector3d> Points; float Height = 0.f, BaseZ = 0.f; FString Material, Template, Structure; bool bGroundRel = false; };
	/** U-34 — a BUNKER (backend CE-13045): its room part (template "bunker"), with its roof "dugout-roof/<key>" and approach "<key>/boards/approach",
	 *  dressed with the Megascans trench kit on the parts actor (a log-earth roof's logs, the corrugated tunnel at the door, sandbags) */
	void DressBunker(AActor* A, const FString& Key, const FPartIn& Room);
	TMap<FString, FPartIn> TerrainParts;
	/** U-37 — DPS_BuildingPanels (gateway DD-044, HROT CE-3708): a scenario building AS HROT BUILDS IT - its wall panels with their openings, its
	 *  floors and stairs - by sample key (`<terrain>/<label>`, or `…#k` for a chunk; every chunk is self-contained: its opening and vertex runs index
	 *  its own lists). A label that has one is drawn from its walls, never as the TerrainPart's solid block (tunnels, the side dugout, the post) */
	struct FPanelIn { FVector2d A, B; float Base = 0, Top = 0, Thickness = 0; FString Material; int32 OpeningsFirst = 0, OpeningsCount = 0; bool bMerged = false; };   // U-49: Merged = the vehicle model draws it
	struct FOpeningIn { uint8 Kind = 0; float At = 0, Width = 0, Sill = 0, Head = 0; bool bGlazed = false; };
	struct FWalkIn { uint8 Kind = 0; int32 VerticesFirst = 0, VerticesCount = 0, TrianglesFirst = 0, TrianglesCount = 0; bool bMerged = false; };
	struct FLadderIn { FVector3d Foot = FVector3d::ZeroVector; double TopZ = 0, FacingX = 0, FacingY = 0; };   // U-41 (DD-045): BuildingPanels.Ladders
	struct FBuildingIn { FString Label; TArray<FPanelIn> Panels; TArray<FOpeningIn> Openings; TArray<FWalkIn> Walkables; TArray<FVector3d> Vertices; TArray<int32> Triangles; TArray<FLadderIn> Ladders; };
	TMap<FString, FBuildingIn> BuildingPanels;
	double PartsChangedAt = -1.0;
	TWeakObjectPtr<AActor> PartsActor;
	/** U-33 — a TORN net bay: HROT says it with a DPS_FelledTrees entry at the centre of one of the bay's three net parts (NOTE_UiIntegration_To_
	 *  UnrealIg_Trench_Boards_Roofs_And_Nets, "not a fallen tree"). Each cell's raw list is kept, so a tear that came before its net is matched
	 *  once the net arrives; TornBays = the "<key>/<bay>" of every torn bay */
	TMap<FString, TArray<FHrotFelledIn>> FelledRaw;
	TMap<FString, int32> FelledTreeCount;
	TSet<FString> TornBays;
	void ApplyFelledCell(const FString& Cell);
	FString NetBayAt(double Xm, double Ym) const;
	/** U-18f — an automatic weapon's tracer STREAM (HROT's FireStreams): who fired (his gun's muzzle NOW starts the dashes), where it ran
	 *  to (Unreal cm; zero = along the shot), the shot's line as fallback, and when (sim s) */
	/** Carry: 0 = the origin stays where it was fired (a person's / a kit gun's is re-read from its drawn muzzle anyway), 1 = Local (cm) in the
	 *  shooter's ACTOR frame (a mounted gun's drawn tip), 2 = LocalM (m) in the shooter's HROT body frame at the shot (HROT's own muzzle point) -
	 *  live 2026-12-22 (user: a possessed jet's cannon tracers "drawn somewhat from the behind of the aircraft"): a jet leaves a fixed origin
	 *  ~90 m behind in the stream's 0.35 s */
	struct FStream { int32 Shooter = 0; FVector Origin, Along, Toward; double Born = 0; uint8 Carry = 0; FVector Local = FVector::ZeroVector; FVector3d LocalM = FVector3d::ZeroVector; };
	TArray<FStream> Streams;
	void DrawStreams(double SimNow);   // TkbType: a type's weapon mounts' categories, lower case ("smallarms", "rocket" …)
	/** U-25: HROT's tracer streak (Hrot.Look RoundLook.TracerOf) behind a tracer round in flight, this frame */
	void DrawTracerRound(FEnt& E, double SimNow);
	UPROPERTY(Transient) FHrotShotFx MgFx;
	UPROPERTY(Transient) FHrotShotFx RifleFx;
	UPROPERTY(Transient) TArray<TObjectPtr<UObject>> Preloaded;

	void OnSession(const struct FHrotDpsSample& S);
	void OnEntity(const struct FHrotDpsSample& S);
	void OnState(const struct FHrotDpsSample& S);
	void OnStatus(const struct FHrotDpsSample& S);   // DD-025 EntityStatus
	void OnArticulation(const struct FHrotDpsSample& S);
	void OnFire(const struct FHrotDpsSample& S);
	void OnStrike(const struct FHrotDpsSample& S);   // U-82
	void OnDetonation(const struct FHrotDpsSample& S);
	void OnEffect(const struct FHrotDpsSample& S);
	void OnPersonState(const struct FHrotDpsSample& S);
	void OnPersonAim(const struct FHrotDpsSample& S);
	void OnImpact(const struct FHrotDpsSample& S);
	void OnManDowned(const struct FHrotDpsSample& S);
	void OnRound(const struct FHrotDpsSample& S);
	void OnMunitionLook(const struct FHrotDpsSample& S);
	AActor* SpawnRound(FEnt& E, const FTransform& At);
	void OnVehicleLook(const struct FHrotDpsSample& S);
	void OnTkbType(const struct FHrotDpsSample& S);
	void OnAnimal(const struct FHrotDpsSample& S);
	void OnFlameJet(const struct FHrotDpsSample& S);
	void OnLiquidStream(const struct FHrotDpsSample& S);
	void TickLiquids();
	void OnFireSpots(const struct FHrotDpsSample& S);
	void OnGroundMarks(const struct FHrotDpsSample& S);
	void OnDeck(const struct FHrotDpsSample& S);
	/** T-083: the span on a bridge layer (118 / 119) as VehicleLook.BridgeLayer says - on its back, raised over its front while laying or
	 *  recovering (HROT sends no progress in v1), gone once laid (the laid span is the Deck) */
	void ApplyBridgeLayer(FEnt& E);
	/** T-084: a roadblock (sandbag wall, concrete block, jersey barrier, barrel, crate, wreck, booth) from its Obstacle size */
	void OnObstacle(const struct FHrotDpsSample& S);
	AActor* SpawnObstacle(int32 Id, FEnt& E, const FTransform& At);
	/** its damage: Damaged sags it, Destroyed (a dozer's breach) leaves a low spill that fades */
	void ApplyObstacleDamage(FEnt& E);
	void OnMover(const struct FHrotDpsSample& S);
	void OnMoverTracks(const struct FHrotDpsSample& S);
	void PreloadPeopleAndSounds();
	bool IsCrowdKit(const UHrotPersonKit* K) const;
	/** how many times each body Blueprint is built at join to collect its random outfit parts (U-19h 15) */
	static constexpr int32 PreloadRounds = 6;
	AActor* SpawnAnimal(FEnt& E, const FTransform& At);
	void ApplyAnimal(FEnt& E, double SimNow);
	void ApplyFlame(FEnt& E);
	/** a flyer's wings / rotors: flying from VehicleLook.Airborne, gliding at speed (> 10 m/s, not climbing > 1 m/s) */
	void ApplyFlight(FEnt& E, float Dt);
	void TickSpots(double SimNow);
	/** U-26 — the wall marks drawn (a Plane each, M_HrotHole), oldest first */
	struct FWallMark { TWeakObjectPtr<UStaticMeshComponent> Comp; double Born = 0, Until = 0; };
	TArray<FWallMark> WallMarks;
	TWeakObjectPtr<AActor> WallMarkHolder;
	void AddWallMark(FVector At, FVector N, float SizeM, double Born, float Life);
	void TickWallMarks(double SimNow);
	void TickMovers(double Real);
	void ClearLife();
	UHrotPersonKit* KitOfPerson(int32 Id, const FEnt& E) const;
	/** U-104 E: a body kit's sex (0 unknown, 1 male, 2 female): "Female" in its name, else its body mesh's City Sample prefix (m_ / f_) - its own or
	 *  its BodyClass blueprint's; cached */
	uint8 KitSex(const UHrotPersonKit* K) const;
	mutable TMap<const UHrotPersonKit*, uint8> KitSexes;
	/** U-104: how fast a person's drawn body may turn toward HROT's heading (deg/s) - a heading jump is shown as a short turn */
	double MaxPersonTurnDegPerSec = 300.0;
	void OnAppearance(const struct FHrotDpsSample& S);
	void UpdateRiding(FEnt& E);
	/** U-19g: the ONE owner of "is somebody aboard": a person entity whose seat (PersonState.SeatVehicleId) or ParentId is a vehicle crews it; written to
	 *  AHrotVehicle::bCrewed each frame (the soundscape reads it - it never scans riders itself) */
	void UpdateCrews();
	TSet<int32> CrewScratch;   // reused: no allocation in the steady state
	void ApplyDamage(FEnt& E);
	void ShowRack(FEnt& E);   // U-75: a bomber drone's grenades left on its rack (EntityStatus.AmmoShare)
	void VoiceWounded(FEnt& E, double SimNow);
	void VoicePanic(FEnt& E, double SimNow);   // U-80
	void VoiceTalk(FEnt& E, double Real);   // U-101 E: small talk / a phone call, now and then: a panicking civilian - the crowd bed's count, his screams
	int32 PanicNear = 0;   // U-76: a wounded man's moans (HROT: incapacitated), the IG's own schedule
	void ApplyLights(FEnt& E);   // U-68: VehicleLook.LightMask -> the kit's light kinds (the beacon)
	/** U-68: per type, light group i's kind ("Beacon" ...) - filled from DPS_TkbType once the gateway sends a type's groups (⏳ not on the wire yet) */
	TMap<int64, TArray<FName>> LightGroupKinds;
	bool HoldsTube(const FEnt& E, double Real) const;
	AActor* SpawnPerson(FEnt& E, const FTransform& At);
	void ApplyPerson(FEnt& E, double SimNow, double Dt);
	void Count(const FString& Kind) { ++Events.FindOrAdd(Kind); }
	void Forget(int32 Id);
	void Clear();
	void SpawnIfReady(int32 Id, FEnt& E);
	UHrotVehicleKit* KitFor(int32 Id, const FEnt& E) const;
	void ResolveBoarding(FEnt& E, const UHrotPersonKit* K);   // U-89
	bool PlaceBoarding(FEnt& E);                              // U-89: true = placed
	bool CivilSpeaker(int32 Id);                              // U-90: no soldiers' voice for police / ambulance / fire
	TMap<int32, double> TakeoverAt;   // U-92: when an entity appeared under a drawn mover's id (real s)
	TSet<int32> TakenOverIds;   // U-92: ids of drawn SUMO movers - an entity under one is a takeover (logged only; both are drawn by KitFor)
	// U-91: the PERSON LAB (HrotDpsLab.cpp) - scripted people in Ents, drawn by the live path, measured and pictured; -HrotIgLab=<job.json>
	struct FLabStep
	{
		double At = 0; float Speed = 0; uint8 Stance = 0, Held = 0, Gesture = 0, Injury = 0, Carry = 0; FString With;
		uint8 Posture = 0;   // U-104: HROT's WeaponPosture (0 at ease, 1 ready, 2 aimed)
		float TurnDegPerSec = 0;   // U-104: HROT turning him on the spot (deg/s, + = to his left, ENU) - the turn clips
		// U-95: a door crossing (PersonState.LinkKind 9 / 10, LinkOpeningId, LinkSide, LinkVehicleId, LinkFrom / LinkTo, LinkDuration), as HROT sends it;
		// its ends in the VEHICLE's frame (m, x forward, +y left, z up from its ground) - the type's door point and seat point
		uint8 Link = 0, LinkOpening = 255, LinkSide = 0; FString LinkVehicle; FVector3d LinkFrom = FVector3d::ZeroVector, LinkTo = FVector3d::ZeroVector; float LinkDuration = 0;
		// U-96: seated in a lab vehicle (PersonState.SeatVehicleId / SeatIndex, as HROT sends it): {"seatIn": "<vehicle name>", "seat": N}
		FString SeatIn; uint8 Seat = 255;
		uint8 HeldLook = 0;   // U-97: PersonState.HeldLook (the pistol's pose)
	};
	struct FLabRow
	{
		FString Name, Kit, Dis; int32 Id = 0; int64 TypeId = 0; FVector3d P = FVector3d::ZeroVector; double Heading = 0; TArray<FLabStep> Steps;
		int32 Checks = 0, TPose = 0, Tilted = 0; float MaxTilt = 0, MaxCarryGapCm = 0; TSet<FString> Clips; FVector Pelvis = FVector::ZeroVector;
		bool bVehicle = false; uint32 LightMask = 0; bool bRound = false; FVector3d RoundV = FVector3d::ZeroVector;   // U-97: a round in flight (its munition type = TypeId)   // U-95: a parked vehicle (its kit routed to its lab type, its door names as HROT's type would send them)
		int32 LinkStep = -1;     // the step whose crossing was started (its LinkStart)
		TSet<FString> Boardings; // the boarding rows it played
		bool bAnimal = false;   // U-104: an animal row ("animal": true) - drawn by its DIS's family, walking at its step's speed
		uint8 Sex = 0; bool bSex = false;   // U-104 E: HROT's Appearance sex for a person row ("sex": "male" / "female")
	};
	struct FLabPicture { double At = 0; FString Name; FVector3d Eye, Look; };
	bool LabTick(double Real);
	void LabRecord(const FEnt& E, const FString& Clip, bool bT, bool bTilt, float Tilt, const FVector& Pelvis);
	void LabPicture(const FLabPicture& P);
	void LabReport();
	double LabGroundM(double X, double Y) const;
	int32 LabState = 0;   // 0 not read, -1 no lab, 1 running, 2 done
	double LabT0 = 0, LabLast = 0, LabSeconds = 20, LabTime = 0;
	int32 LabFrames = 0, LabWarmFrames = 90;   // the lab's time runs on frames, after a warm-up
	bool bLabMarkers = false;
	FString LabOut, LabShots;
	TArray<FLabRow> LabRows;
	TArray<FLabPicture> LabPictures;
	int32 LabPictureNext = 0, LabPendingFrame = 0;
	FString LabPendingName;   // a captured picture waiting to be written (the render thread draws it a frame later)
	UPROPERTY() TObjectPtr<class UTextureRenderTarget2D> LabTarget;
	UPROPERTY() TObjectPtr<class ASceneCapture2D> LabCapture;
	TMap<int32, bool> CivilSpeakers;
	void PoseCheck(FEnt& E, AActor* A, class UHrotPersonState* St, const UHrotPersonKit* K, const UAnimSequence* Base, const HrotDpsPeople::FLook& L, double Real);   // U-90
	void Place(FEnt& E, double Real);
	double FirstEntityReal = -1.0;   // U-57: when the first entity arrived
	FHrotDpsPose PoseAt(const FEnt& E, double Real) const;
	void GunOnCarrier(FEnt& E, FTransform& T);
	void OnBuildingDamage(const FHrotDpsSample& S);
	void OnSolidCollapse(const FHrotDpsSample& S);   // T-101
	void OnDoorState(const FHrotDpsSample& S);   // DD-041
	void OnHeightPatch(const FHrotDpsSample& S);   // U-21 (DD-036)
	void OnBuildingPanels(const FHrotDpsSample& S);   // U-37 (DD-044): a scenario building's walls, openings, floors and stairs
	void OnTerrainPart(const FHrotDpsSample& S);   // U-30 live (CE-13041): a terrain's derived parts - trench boards, thin roofs, nets
	void TickParts(double Real);
	/** U-49 (DD-046 ①②): each vehicle's LAYOUT (VehicleLook.Layout = a BuildingPanels key `<terrain>/frame/<template>`) drawn UNDER its actor -
	 *  only the pieces NOT merged (the model draws the rest): the C-130's cargo floor, stair and flight deck; rebuilt when its panels change */
	void TickLayouts();
	/** U-49 (DD-047): the airborne look - a man's canopy (opening / collapse by HROT's formulas, his body frame), the fallen sheet, the ejection
	 *  seat; a helicopter's fast ropes (vehicle pose x anchor straight down to the surface, at most RopeLength, the spare coiled at the foot) */
	void TickDescent(double Real);
	void TickCargo(FEnt& E, AActor* A, double Now);   // CE-11137: the platform, the three canopies, the slings
	void TickDisplaySmoke(double Real);                // CE-11136: the trail
	UStaticMeshComponent* DescentPart(AActor* Owner, TWeakObjectPtr<UStaticMeshComponent>& Slot, const TCHAR* Mesh, bool bAbsolute);
	int32 LayoutVersion = 0;
	void OnGroundDamage(const FHrotDpsSample& S);   // U-21 (craters)
	void OnFelledTrees(const FHrotDpsSample& S);   // CE-11110
	/** CE-12006: new people built per frame (a person's construction dresses him, 25-60 ms); 0 = no limit */
	UPROPERTY(EditAnywhere, Category = "HROT|DPS") int32 MaxPersonSpawnsPerFrame = 2;
	int32 PersonSpawnsThisFrame = 0;
	TSet<int32> DeferredSpawns;
	TMap<int32, FEnt> TestRiders;
	/** DD-033 (gateway T-078): a burning house (BuildingDamage.FireSince / FireSeconds) - its fire spots and, past the fire, its char */
	struct FHouseFire { double Since = 0; float Seconds = 0; int32 SpotsKey = 0; bool bCharred = false; };
	TMap<FString, FHouseFire> HouseFires;
	void HouseFire(const FString& Key, double Since, float Seconds);
	void TickHouseFires(double SimNow);
	/** DD-033: a smoke / tear-gas cloud (DPS_Cloud): a cylinder that drifts, drawn as puffs */
	struct FCloud { uint8 Kind = 0; double SimTime = 0, BornAt = 0; FVector3d Centre = FVector3d::ZeroVector; FVector3f Drift = FVector3f::ZeroVector; float Radius = 0, Height = 0, Sight = 1, Seconds = 0; double Carry = 0; };
	TMap<int32, FCloud> Clouds;
	void OnCloud(const FHrotDpsSample& S);
	void TickClouds(double SimNow, float Dt);
	/** U-40 (DD-045): HROT's sea state at the camera -> the water material's three wave trains (MPC_HrotWaves), each frame; the phase is folded
	 *  here in double (HrotWaves::GpuTrains), so the GPU never sees a large time */
	void TickWaves(double SimNow);
	/** U-39: each kit vehicle's hinged parts (a ramp) follow its opening 0 (VehicleLook.Openings) */
	void TickOpenings(double SimNow);
	/** CE-19033: which way a burst on the water leans - away from the side of the nearest ship it is beside (zero: none near) */
	FVector2D AwayFromHull(const FVector& At) const;
	FString WavesShown;
	bool NearestMountedGunTip(const FVector& Around, AActor* Prefer, FVector& OutTip, FVector& OutDir) const;
	UPROPERTY(Transient) TObjectPtr<class UHrotBuildingDamage> BuildingDamage;
	UPROPERTY(Transient) TObjectPtr<class UHrotGroundChange> GroundChange;   // U-21
	UPROPERTY(Transient) TObjectPtr<class UHrotFelledTrees> FelledTrees;   // CE-11110
	/** U-19h (live: rockets / missiles from the Apache, the aircraft, SAMs and ATGMs showed no rocket and no trail; 23 fired, 0 rounds drawn):
	 *  a rocket / missile Fire with no Round entity from that shooter within FlyOutGrace s flies a stand-in missile (its kind's body, motor
	 *  and smoke trail) from the muzzle to the target (else along the shot) - drawn from the Fire sample like the tracers; a real Round cancels it */
	struct FFlyOut { int32 Shooter = 0, Target = 0; int64 Munition = 0; uint8 Category = 0; FVector From = FVector::ZeroVector, Dir = FVector::ForwardVector;
	                 double Born = 0, EndAt = 0; TWeakObjectPtr<class AHrotMissile> M; };
	TArray<FFlyOut> FlyOuts;
	int32 RoundsSeen = 0;
	void TickFlyOuts(double Real);
	static float FlyOutSpeedMps(uint8 Category);
};
