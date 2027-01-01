// CE-11089 (gateway DD-039, R-164; the DPS client guide "Marks on bodies") — BLOOD WHERE HE WAS HIT: HROT's HitMarks (the ring of the last 24 marks
// on a person: body part, a point INSIDE the part's box (-0.5 .. 0.5 per axis, the part's frame), the face entered, the kind) drawn on OUR skeleton.
// The client decides nothing: the part, the point and the kind are HROT's; we only place them on our bones.
//
//   DPS_HitMarks (state, key EntityId) ──► FBody (the marks by Seq) ──► the person's skinned mesh: each mark a DECAL projected into the body along the hit (or a shaft) ATTACHED TO
//   its part's bone at the place HrotMark::Place computes, so it moves with the arm and falls with the body.
//
// CE-11113 (gateway DD-039 section 10, T-099) — BULLET HOLES ON VEHICLES: a vehicle's / weapon system's / aircraft's mark carries a point in METRES in
// the frame it moves with (Frame: Body = the vehicle's own frame, origin at its position on the ground; Turret = the turret's at zero traverse, origin on
// its pivot on the ground plane; Gun = the gun's at zero traverse and elevation, origin on the trunnion). HROT's point lies on HROT's box, not on our
// mesh: it is SNAPPED to our nearest surface by a ray through it (the round's own direction when its Detonation was seen, else from outside the vehicle
// toward its centre) and the hole (a small mesh: vehicles receive no decals, U-21) is attached to the part it lands on, so a turret's hole turns with it.
//
// HROT's part frame (FDP Physics/BodyParts, PersonBody.Tables.g.cs; Map 3D §6y HM-1/HM-2 draws the same): a LIMB's box runs along the limb — its local
// +X from the joint toward the next one (hip → knee, shoulder → elbow), its Y the body's left, its Z the body's front; the TORSO and HEAD boxes are in
// the body frame (x forward, y left, z up). A point on a face lies at ±0.5 on that axis — the mark is put just proud of the surface there.
// Our figure: the UE mannequin bones (pelvis, neck_01, head, thigh_l, calf_l, foot_l, upperarm_l, lowerarm_l, hand_l and _r); the body's left is
// thigh_r → thigh_l, its up pelvis → neck_01, its front up × left - so a prone or a dead man is marked on the right side too.
#pragma once

#include "CoreMinimal.h"
#include "Subsystems/WorldSubsystem.h"
#include "HrotDpsHitMarks.generated.h"

struct FHitResult;
class USkinnedMeshComponent;
class UStaticMeshComponent;
class UMaterialInstanceDynamic;
class UMaterialInterface;

namespace HrotMark
{
	/** U-97: the arrow model (HROT's Arrow / Bolt marks stand out of the surface as it); null when not in the project */
	HROTDPS_API class UStaticMesh* ArrowMesh();
	inline constexpr double ArrowLengthCm = 75.0;

	/** the gateway's BodyPart (the DPS contract's enum order) */
	enum class EPart : uint8 { Unknown, Head, Torso, UpperArmL, ForearmL, UpperArmR, ForearmR, ThighL, ShinL, ThighR, ShinR };
	/** the gateway's HitMarkKind */
	enum class EKind : uint8 { Unknown, Bullet, Fragment, Burn, Penetration, Arrow, Bolt };

	/** the joints a mark is placed by, in one space (cm) */
	struct FJoints
	{
		FVector Pelvis, Neck, Head, ThighL, ThighR, CalfL, CalfR, FootL, FootR, UpperArmL, UpperArmR, LowerArmL, LowerArmR, HandL, HandR;
	};
	/** the bones of FJoints, in its order (the UE mannequin names) */
	HROTDPS_API const TArray<FName>& JointBones();
	/** the bone a part's mark is attached to (it moves with it) */
	HROTDPS_API FName BoneOf(EPart Part);

	/** where a mark lies: Point on the part's surface (cm, the joints' space), Normal outward from the part */
	struct FPlace { FVector Point = FVector::ZeroVector, Normal = FVector::UpVector; bool bOk = false; };
	/** HROT's part-local point (-0.5 .. 0.5) on our figure: the torso and head by all three coordinates (the body frame); a limb along it by x and
	 *  round it on the side of Face (HROT's Facing in the body frame: 0 Front, 1 Side = the limb's outer side, 2 Rear, 3 Top, 4 Bottom).
	 *  Scale = our figure's size against HROT's 1.8 m reference (1 = the same) */
	HROTDPS_API FPlace Place(EPart Part, const FVector& Local, uint8 Face, const FJoints& J, double Scale = 1.0);

	/** what a mark looks like (Map 3D §6y HM-2): its diameter (cm; a shaft's length for an arrow / bolt), its colour; Fresh = one of the newest three */
	struct FMarkLook { double SizeCm = 9; FLinearColor Colour; bool bShaft = false; };
	HROTDPS_API FMarkLook LookOf(EKind Kind, bool bFresh);

	/** what a bullet hole is drawn as, by the material OUR mesh has where it landed (the user, 2026-12-15: a different hole in tin, glass, a wall) */
	enum class ESurface : uint8 { Other, Glass, Brick, Plaster, Concrete, Wood };
	HROTDPS_API ESurface SurfaceOf(const FString& MaterialName);
	/** the name of the material at a trace's hit (its face's section; else the component's first) */
	HROTDPS_API FString HitMaterialName(const FHitResult& Hit);
}

UCLASS()
class HROTDPS_API UHrotDpsHitMarks : public UTickableWorldSubsystem
{
	GENERATED_BODY()
public:
	static UHrotDpsHitMarks* Get(const UObject* WorldContext);
	void Connect();
	void Reconnect() { Subs.Reset(); Connect(); }

	// for scripts, the rail and the log
	UFUNCTION(BlueprintCallable, Category = "HROT|HitMarks", meta = (WorldContext = "WorldContext")) static UHrotDpsHitMarks* GetHitMarks(const UObject* WorldContext) { return Get(WorldContext); }
	/** "N marks (M drawn on <bone set>): seq part kind at (x y z) ..." */
	UFUNCTION(BlueprintCallable, Category = "HROT|HitMarks") FString Describe(int32 EntityId) const;
	UFUNCTION(BlueprintCallable, Category = "HROT|HitMarks") TArray<int32> MarkedIds() const;
	UFUNCTION(BlueprintCallable, Category = "HROT|HitMarks") int32 DrawnCount(int32 EntityId) const;
	/** CE-11113: a vehicle's drawn holes as (point, outward normal) pairs, world cm - a camera can be put in front of each */
	UFUNCTION(BlueprintCallable, Category = "HROT|HitMarks") TArray<FVector> HolePoses(int32 EntityId) const;

	virtual void Tick(float DeltaTime) override;
	virtual TStatId GetStatId() const override { RETURN_QUICK_DECLARE_CYCLE_STAT(UHrotDpsHitMarks, STATGROUP_Tickables); }
	virtual bool DoesSupportWorldType(const EWorldType::Type T) const override { return T == EWorldType::Game || T == EWorldType::PIE; }
	virtual void Deinitialize() override;

private:
	struct FMark { int32 Seq = 0; HrotMark::EPart Part = HrotMark::EPart::Unknown; FVector Local = FVector::ZeroVector; uint8 Face = 0; HrotMark::EKind Kind = HrotMark::EKind::Unknown;
		uint8 Frame = 0; FVector Metres = FVector::ZeroVector;   // CE-11113: Frame 1 Body / 2 Turret / 3 Gun, the point in it (HROT axes: x forward, y left, z up)
		FVector Dir = FVector::ZeroVector; };   // T-100 / CE-11119: the round's travel, unit, in the same frame (0 = unknown)
	struct FDrawn { TWeakObjectPtr<USceneComponent> Comp;   // a decal (a spot) or a mesh (a shaft)
		 bool bFresh = false; };
	struct FBody
	{
		TArray<FMark> Marks;
		TMap<int32, FDrawn> Drawn;   // by Seq
		TWeakObjectPtr<AActor> On;   // the actor the drawn marks hang on (a new actor for the same entity draws them again)
		bool bDirty = true;
		bool bLoggedNoBones = false;
	};
	TArray<TPair<FString, int32>> Subs;
	TMap<int32, FBody> Bodies;
	void Apply(int32 EntityId, FBody& B);
	/** CE-11113: a vehicle's marks - holes snapped to our mesh */
	void ApplyVehicle(int32 EntityId, FBody& B, AActor* A);
public:
	/** T-100: the entity's drawn surfaces that a hole can be put on - its own components and those of the actors attached to it (a parked car is
	 *  the traffic-kit vehicle as a child actor of the obstacle) */
	static void SurfacesOf(AActor* A, TArray<UPrimitiveComponent*>& Out);
	/** T-100 (the client guide, HitMarks): the first surface of Prims met by a ray from 0.5 m before At against Dir, along Dir, up to 1 m (world cm, Dir unit) */
	static bool ProjectAlong(const TArray<UPrimitiveComponent*>& Prims, const FVector& At, const FVector& Dir, FHitResult& Out);
private:
	/** the direction (UE, unit) of the latest rounds that struck each entity (Detonation.TargetId): the ray a new hole is snapped along */
	struct FShot { FVector Along = FVector::ZeroVector; double At = 0; };
	TMap<int32, FShot> LastShot;
	/** marks drawn on vehicles and those that found no surface (for Describe and the log) */
	int32 Unplaced = 0;
	void Clear(FBody& B);
};
