// CE-4651 (U-17) — a VEHICLE as HROT reports it: where the hull is (the actor), where its turret and gun point, how damaged it is, and
// when its main gun fires. A KIT (data asset) says which meshes make it and where its pivots are — built once from the vendor's parts
// (scripts/unreal/hrot_vehicle_kit.py: the Sherman's showcase map places every part); the actor turns two pivots, no animation system.
#pragma once

#include "CoreMinimal.h"
#include "Engine/DataAsset.h"
#include "GameFramework/Actor.h"
#include "HrotWeaponFx.h"
#include "HrotRiding.h"
#include "HrotVehicle.generated.h"

class UStaticMesh;
class USkeletalMesh;
class USkeletalMeshComponent;
class UStaticMeshComponent;
class UFXSystemComponent;

UENUM(BlueprintType)
enum class EHrotVehicleParent : uint8 { Hull, Turret, Gun, WingLeft, WingRight, MainRotor, TailRotor };   // U-19h: a helicopter's rotors spin

UENUM(BlueprintType)
enum class EHrotVehicleDamage : uint8
{
	Intact,
	Damaged,     // smoke from the engine deck
	Destroyed,   // burnt material on every part, fire then smoke, the turret knocked askew
};

USTRUCT(BlueprintType)
struct FHrotVehiclePart
{
	GENERATED_BODY()
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") TObjectPtr<UStaticMesh> Mesh;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") EHrotVehicleParent Parent = EHrotVehicleParent::Hull;
	/** relative to its parent's pivot (the hull = the actor: X forward, Z up, z 0 = the ground under the tracks) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") FTransform Transform;
	/** U-18k — material overrides by slot index (null = the mesh's own): one mesh, several liveries (the French pack's desert and green) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") TArray<TObjectPtr<UMaterialInterface>> Materials;
	/** CE-12010 (user: "rotate the gun to the direction of aiming"): a gun part aimed by the man in seat AimSeat (HROT's gunner seat; -1 = fixed).
	 *  It turns about AimPivot (the part MESH's own coordinates: the mount pin) - its barrel is the mesh +Y - within the limits, degrees from
	 *  its kit pose (yaw about the hull's Z, pitch up +) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") int32 AimSeat = -1;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") FVector AimPivot = FVector::ZeroVector;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") FVector2D AimYawLimits = FVector2D(-70.f, 70.f);
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") FVector2D AimPitchLimits = FVector2D(-45.f, 20.f);
	/** U-39 — the barrel's direction in the part MESH (the UH-60 door gun's: +Y; the Swift Boat's: -X / +X) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") FVector AimBarrel = FVector(0.f, 1.f, 0.f);
	/** U-39 — a HINGED part (a landing craft's bow ramp, a door): it turns by the vehicle's Open (0..1) x OpenAngle degrees about HingeAxis
	 *  (the hull's frame, right-handed: +Y lowers a bow ramp's top toward +X) through HingePivot (the part MESH's own coordinates: the hinge
	 *  pin); OpenAngle 0 = fixed. A hull part only. */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") float OpenAngle = 0.f;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") FVector HingePivot = FVector::ZeroVector;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") FVector HingeAxis = FVector(0.f, 1.f, 0.f);
	/** U-49 / CE-13145 (aero: "gear and wheels from FlightState.Airborne") - LANDING GEAR: hidden while the vehicle flies (retracted), shown on
	 *  the ground (the C-130's main tyres; a gear cut out of a merged model) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") bool bGear = false;
	/** U-68 — which of HROT's openings (VehicleLook.Openings, by OpeningId) turns this hinged part: the ambulance's two rear doors are 0 and 1 */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") int32 Opening = 0;
	/** U-68 — a GLOWING part (a beacon's lens): while its light kind is on it glows in GlowColour (M_HrotBeacon), flashing at FlashHz (0 = steady)
	 *  from FlashPhase (0..1 of a period: two lenses at 0 and 0.5 alternate); off, it shows its own material. None = an ordinary part */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") FName LightKind;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") FLinearColor GlowColour = FLinearColor(0.f, 0.2f, 1.f);
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") float FlashHz = 0.f;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") float FlashPhase = 0.f;
};

/** U-52b — a LIGHT inside the vehicle (user, the Cinderella: "There is no inner floor shown" - her garage is a closed box, unlit it drew black):
 *  a point light on the hull at At (hull space, cm), no shadows; lit always (a ship's deck lights) */
USTRUCT(BlueprintType)
struct FHrotVehicleLight
{
	GENERATED_BODY()
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") FVector At = FVector::ZeroVector;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") float Intensity = 5000.f;   // candela (Unreal's point light units)
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") float Radius = 2500.f;   // attenuation radius, cm
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") FLinearColor Colour = FLinearColor(1.f, 0.95f, 0.85f);
	/** U-68 — a light switched by HROT: lit only while its light KIND is on (AHrotVehicle::SetLightKindOn; the emergency beacon = "Beacon"),
	 *  flashing at FlashHz from FlashPhase (as FHrotVehiclePart). None = lit always (the U-52b deck light) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") FName LightKind;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") float FlashHz = 0.f;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") float FlashPhase = 0.f;
};

UCLASS(BlueprintType)
class HROTTERRAIN_API UHrotVehicleKit : public UPrimaryDataAsset
{
	GENERATED_BODY()
public:
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") TArray<FHrotVehiclePart> Parts;
	/** the turret ring centre, relative to the hull; the turret yaws about its Z */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") FTransform TurretPivot;
	/** the gun's trunnion, relative to the turret pivot; the gun pitches about its Y */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") FTransform GunPivot;
	/** the muzzle, in the gun pivot's space (X = the bore) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") FVector Muzzle = FVector::ZeroVector;
	/** the main gun's flash, in rifle flashes (UHrotShotRenderer::AddFlash) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") float FlashSize = 8.f;
	/** how long the main gun's flash lasts, seconds (a rifle's: 0.06) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") float FlashLife = 0.15f;
	/** where a damaged vehicle smokes from / a destroyed one burns (hull space: the engine deck) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") FVector EngineDeck = FVector::ZeroVector;
	/** CE-11136: where an air show's DISPLAY SMOKE leaves the aircraft (hull space, cm: the MB-339's tail cone); zero = the hull's rear, mid-height */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") FVector SmokeNozzle = FVector::ZeroVector;
	/** the damage effects' size for this vehicle (1 = a tank; ⚠ measured: a tank-sized fire hid a whole car) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") float DamageFxScale = 1.f;
	/** ⭐ a FLAMETHROWER (U-17f): the helicopter's, the dragon's mouth — at FlameMount (hull space, X = the stream), FlameSize */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") bool bFlamethrower = false;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") FTransform FlameMount;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") float FlameSize = 1.f;
	/** ⭐ WINGS that beat (U-17i, the dragon: its wings cut out of the static mesh): each wing's parts ride on its pivot (hull space, at
	 *  the shoulder); flying, a wing rolls about the hull's X axis by ±FlapAmplitude degrees, FlapRate beats a second (both up together) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") FTransform WingLeftPivot;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") FTransform WingRightPivot;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") float FlapAmplitude = 30.f;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") float FlapRate = 0.8f;
	/** the body's rise and fall with the beat (cm, on top of HROT's steady altitude): highest when the wings are lowest (the
	 *  downstroke lifts) — U-17i, user: "synchronized up/down motion on top of HROT steady altitude" */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") float FlapBob = 0.f;
	/** the wings at speed (HROT DESIGN_Dragon §8.2: GLIDE, no beat, above 10 m/s unless climbing): held at this angle (degrees, the beat's sign:
	 *  positive lowers the wing); the beat and the glide blend over 1 s */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") float GlideAngle = 0.f;
	/** a CREATURE (the dragon): dies without a wreck - no burnt colour, no fire or smoke; its wings lie still (DESIGN_Dragon §8.2) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") bool bCreature = false;
	/** U-19h (user: "the helicopter rotor is not moving when the helicopter is hovering or flying"): parts parented MainRotor / TailRotor turn about
	 *  their pivot's Z while flying (deg/s - well under the real rate, which would strobe at the frame rate); a faint disc of RotorRadius shows the blur */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") FTransform MainRotorPivot;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") FTransform TailRotorPivot;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") float MainRotorRate = 0.f;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") float TailRotorRate = 0.f;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") float RotorRadius = 0.f;
	/** ⭐ a SKINNED body (U-17l: the motorcycle — one skeletal mesh, its wheels and fork are bones), shown in its rest pose on Lift,
	 *  beside or instead of the static parts; `SkinnedTransform` places it (hull space) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") TObjectPtr<USkeletalMesh> SkinnedBody;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") FTransform SkinnedTransform;
	/** ⭐ where riders sit (U-17j: the dragon's driver and passenger), UHrotRiding::SitOn */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") TArray<FHrotSeat> Seats;
	/** U-98 (live 2027-01-01, lc-showcase-armed-response: "rendered 1 meter below they should normally sit"): the BODY these seats were fitted on
	 *  (its kit's YawOffset / ZOffset); another body sits turned and offset by the difference. None = the US soldier (the horses' fitting, U-75) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") TSoftObjectPtr<class UHrotPersonKit> SeatsFittedOn;
	/** U-18i — where a PAINT colour goes: the material slot of the body paint and its colour parameter (the City Sample cars:
	 *  veh_carPaint / BaseColor, measured); a kit without that slot is not repainted */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") FName PaintSlot = TEXT("veh_carPaint");
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") FName PaintParam = TEXT("BaseColor");
	/** the material a paint colour is set on (null = the slot's own) — ⚠ measured: the City Sample paint takes its colour from a palette
	 *  texture while its static switch "Paint Variation" is on, so BaseColor did nothing; this is a child with that switch off (hrot_car_paint.py) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") TObjectPtr<UMaterialInterface> PaintMaterial;
	/** U-52b — lights inside (a garage, a hold); none for most kits */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") TArray<FHrotVehicleLight> Lights;
};

UCLASS()
class HROTTERRAIN_API AHrotVehicle : public AActor
{
	GENERATED_BODY()

public:
	AHrotVehicle();

	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") TObjectPtr<UHrotVehicleKit> Kit;
	/** the DIS (kind.domain.country.category ...) of the entity this body draws, "" for a traffic mover: the soundscape's engine voice reads it (U-19h 21) */
	UPROPERTY(BlueprintReadWrite, Category = "HROT|Vehicle") FString Dis;

	// ---- the STATE (HROT's): write the fields, then ApplyState — or call the setters --------------------------------------------
	/** the turret's yaw relative to the hull, degrees (+ = to the left, Unreal's yaw) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") float TurretYaw = 0.f;
	/** the gun's elevation, degrees (+ = up) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") float GunPitch = 0.f;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") EHrotVehicleDamage Damage = EHrotVehicleDamage::Intact;
	/** the kit's flamethrower streams (HROT's state; a destroyed vehicle never fires) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") bool bFlaming = false;
	UFUNCTION(BlueprintCallable, Category = "HROT|Vehicle") void SetFlaming(bool bNewFlaming);
	/** U-19g: somebody is aboard (a host that knows its crews - the DPS world - writes it every frame; true = as always for a host that does not).
	 *  The soundscape gives an EMPTY, parked ground vehicle no engine voice */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") bool bCrewed = true;
	/** flying: the kit's wings beat (the actor ticks only then) */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") bool bFlying = false;
	/** U-18i — the body's paint (HROT's: a traffic car's street colour); bPainted false = the kit's own */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") bool bPainted = false;
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") FLinearColor Paint = FLinearColor::White;
	/** sets the paint and applies it (a dynamic instance of the paint slot's material on every part that has the slot); returns the parts repainted */
	UFUNCTION(BlueprintCallable, Category = "HROT|Vehicle") int32 SetPaint(FLinearColor NewPaint);
	/** U-22 — WEAR 0..1 on the paint (an abandoned car in the country: dust, dirt, matte, edges worn to primer and metal) — the City car paint's own
	 *  dynamic parameters (measured: Dust Amt, Min / Max Roughness, ClearcoatIntensity, Primer / Metal Threshold); applied with the paint, 0 = as made */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") float Wear = 0.f;
	/** U-39 — how far the kit's hinged parts are open, 0 (closed, as modelled) .. 1 (OpenAngle): a landing craft's ramp lowered */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "HROT|Vehicle") float Open = 0.f;
	UFUNCTION(BlueprintCallable, Category = "HROT|Vehicle") void SetOpen(float NewOpen);
	/** U-68 — one opening's progress 0..1 (HROT's OpeningId; 0 is Open) — a part turns by its own Opening's */
	UFUNCTION(BlueprintCallable, Category = "HROT|Vehicle") void SetOpening(int32 OpeningId, float Progress);
	UFUNCTION(BlueprintCallable, Category = "HROT|Vehicle") float GetOpening(int32 OpeningId) const;
	/** U-68 — a light kind on or off (HROT's light group of that kind, VehicleLook.LightMask): the kit's lights and glowing parts of that kind;
	 *  a flashing one makes the actor tick while lit. Returns true when it changed */
	UFUNCTION(BlueprintCallable, Category = "HROT|Vehicle") bool SetLightKindOn(FName Kind, bool bOn);
	UFUNCTION(BlueprintCallable, Category = "HROT|Vehicle") bool IsLightKindOn(FName Kind) const { return LightKindsOn.Contains(Kind); }
	/** the kit's light kinds (its lights' and glowing parts'), so a host knows which HROT groups it can show */
	UFUNCTION(BlueprintCallable, Category = "HROT|Vehicle") TArray<FName> KitLightKinds() const;
	UFUNCTION(BlueprintCallable, Category = "HROT|Vehicle") void SetFlying(bool bNewFlying);
	/** flying (HROT's VehicleLook.Airborne) and gliding (at speed, not climbing): applied only when either changes */
	UFUNCTION(BlueprintCallable, Category = "HROT|Vehicle") void SetFlight(bool bNewFlying, bool bNewGliding);
	/** the kit's flamethrower (null when the kit has none) - a host aims it; SetFlaming lights it */
	class UHrotFlamethrower* GetFlame() const { return Flame; }
	virtual void Tick(float DeltaTime) override;

	UFUNCTION(BlueprintCallable, Category = "HROT|Vehicle") void ApplyState();
	UFUNCTION(BlueprintCallable, Category = "HROT|Vehicle") void SetAim(float Yaw, float Pitch);
	UFUNCTION(BlueprintCallable, Category = "HROT|Vehicle") void SetDamage(EHrotVehicleDamage NewDamage);
	/** the main gun fires: a big muzzle flash (instanced, UHrotShotRenderer), a flash of light, a puff of smoke (budgeted) */
	UFUNCTION(BlueprintCallable, Category = "HROT|Vehicle") void FireMainGun();
	UFUNCTION(BlueprintCallable, Category = "HROT|Vehicle") FTransform MuzzleTransform() const;
	/** one round from the kit's gun (its Muzzle) with a weapon's look: a helicopter's minigun, a turret's heavy MG (U-17h) —
	 *  HROT's shot events, as a soldier's (UHrotWeaponFx::FireShotAt) */
	UFUNCTION(BlueprintCallable, Category = "HROT|Vehicle")
	void FireGun(const FHrotShotFx& Fx, const TArray<FVector>& Hits, const TArray<FVector>& HitNormals);
	/** (re)builds the part components from the kit */
	UFUNCTION(BlueprintCallable, Category = "HROT|Vehicle") void Build();

	virtual void OnConstruction(const FTransform& Transform) override;
	virtual void BeginPlay() override;

	UPROPERTY(VisibleAnywhere, Category = "HROT|Vehicle") TObjectPtr<USceneComponent> Hull;
	/** ⭐ everything the vehicle IS rides on Lift (parts, turret, wings, flamethrower, riders) — Lift moves for the wing beat's bob,
	 *  the actor (HROT's transform) never does */
	UPROPERTY(VisibleAnywhere, Category = "HROT|Vehicle") TObjectPtr<USceneComponent> Lift;
	UPROPERTY(VisibleAnywhere, Category = "HROT|Vehicle") TObjectPtr<USceneComponent> Turret;
	UPROPERTY(VisibleAnywhere, Category = "HROT|Vehicle") TObjectPtr<USceneComponent> MainRotor;
	UPROPERTY(VisibleAnywhere, Category = "HROT|Vehicle") TObjectPtr<USceneComponent> TailRotor;
	UPROPERTY(Transient) TObjectPtr<UStaticMeshComponent> RotorDisc;
	/** CE-12010: turn the gun part(s) aimed from seat `Seat` toward a world point (clamped to their limits); true if one exists */
	UFUNCTION(BlueprintCallable, Category = "HROT|Vehicle") bool AimSeatGun(int32 Seat, FVector WorldTarget);
	TArray<int32> PartOfComp;   // PartComps[i] is Kit->Parts[PartOfComp[i]]
	float RotorAngle = 0.f;
	UPROPERTY(VisibleAnywhere, Category = "HROT|Vehicle") TObjectPtr<USceneComponent> Gun;
	UPROPERTY(VisibleAnywhere, Category = "HROT|Vehicle") TObjectPtr<USceneComponent> WingLeft;
	UPROPERTY(VisibleAnywhere, Category = "HROT|Vehicle") TObjectPtr<USceneComponent> WingRight;

private:
	UPROPERTY(Transient) TArray<TObjectPtr<UStaticMeshComponent>> PartComps;
	UPROPERTY(Transient) TArray<TObjectPtr<class UPointLightComponent>> LightComps;   // U-52b: the kit's Lights
	UPROPERTY(Transient) TObjectPtr<USkeletalMeshComponent> SkinnedComp;
	UPROPERTY(Transient) TArray<TObjectPtr<UFXSystemComponent>> DamageFx;
	UPROPERTY(Transient) TObjectPtr<class UHrotFlamethrower> Flame;
	EHrotVehicleDamage Shown = EHrotVehicleDamage::Intact;
	TMap<int32, float> Openings;   // U-68: opening id -> progress (0 mirrors Open)
	TSet<FName> LightKindsOn;      // U-68
	UPROPERTY(Transient) TArray<TObjectPtr<class UMaterialInstanceDynamic>> GlowMids;   // per PartComps index (null = not a glowing part)
	TArray<int32> LightOfComp;     // LightComps[i] is Kit->Lights[LightOfComp[i]]
	double FlashClock = 0.0;
	bool bFlashing = false;        // a lit light kind flashes: the actor ticks
	void ApplyLights();            // U-68: lights and glowing parts by LightKindsOn and the flash phase
	float FlapClock = 0.f;
	bool bGliding = false;
	float GlideBlend = 0.f;   // 0 = beating, 1 = gliding
	void ApplyWings(float Angle);
	void ClearDamageFx();
};
