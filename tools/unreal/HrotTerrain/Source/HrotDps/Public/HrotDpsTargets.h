// CE-11089 — MARKSMANSHIP on DPS (gateway T-091, DD-039; the DPS client guide "Marksmanship"): the shooting-range targets drawn from HROT's own face
// definition, the pop-ups raised and lowered by HROT's TargetState, the holes in the paper from HROT's TargetHoles (STATE: a late join, a restart
// or a seek gets them all). The client scores and decides nothing - a hole's zone and score are HROT's (R-161).
//
//   TkbType (type record) ── ScoringFaceDto / ArcheryTargetDto + BodyGeometryDto.Length ──► HrotTarget::FFace (per type)
//   Entity (domain Other: DIS 5, a cultural feature) of a type with a face ──► UHrotDpsWorld::SpawnIfReady ──► UHrotDpsTargets::Spawn
//        the actor:  Root (the prop's ground point) ─ Pivot (on the ground, in the face plane: a pop-up folds back about it)
//                                                      ├─ two posts (ground → the face's bottom)
//                                                      └─ Paper: a quad in the face plane, its texture a render target painted from the zones + holes
//   TargetState (Up / Exposure / DownReason) ──► the pivot's fold (animated on a change, at once for a joiner)
//   TargetHoles (the newest 64) ──► the paper repainted: a hole at (FaceXMm, FaceYMm), x = the SHOOTER's right, y = up, from the face centre
//
// The face plane is HROT's (marksmanship design §15, B2-1): vertical, through the prop's local +X at Length / 2 - Depth (the archery shorthand: through the
// origin), x = world cross(up, n) = the prop's ENU +Y = Unreal local -Y, y = up, the centre FaceCentreZ above the ground point.
#pragma once

#include "CoreMinimal.h"
#include "Subsystems/WorldSubsystem.h"
#include "Dom/JsonObject.h"
#include "HrotDpsTargets.generated.h"

class UProceduralMeshComponent;
class UTextureRenderTarget2D;
class UMaterialInstanceDynamic;

namespace HrotTarget
{
	enum class EShape : uint8 { Circle, Ellipse, Rect, Polygon };
	struct FZone { FString Name; EShape Shape = EShape::Circle; FVector2D Centre = FVector2D::ZeroVector, Size = FVector2D::ZeroVector; TArray<FVector2D> Points; int32 Score = 0; };
	/** a face in metres in its own plane; PlaneX = how far in FRONT of the prop's origin along its +X the plane lies */
	struct FFace { double CentreZ = 1, Width = 1, Height = 1, Depth = 0, PlaneX = 0; bool bNoShoot = false, bArchery = false; TArray<FZone> Zones; };
	struct FHole { int32 Seq = 0; float XMm = 0, YMm = 0; FString Zone; int32 Score = 0; };

	/** the face of a type record's descriptors ({type, data} items, keys any case): ScoringFaceDto wins over ArcheryTargetDto (HROT's TargetScoring.FaceOf) */
	HROTDPS_API bool ParseFace(const TArray<TSharedPtr<FJsonValue>>& Descriptors, FFace& Out);
	/** a zone's outline in face metres (x right, y up) - a circle / ellipse as Segments corners */
	HROTDPS_API TArray<FVector2D> Outline(const FZone& Z, int32 Segments = 48);
	/** face metres -> texture pixels of a Res.X x Res.Y paper (u to the shooter's right, v down) */
	HROTDPS_API FVector2D ToTexel(const FFace& F, const FVector2D& FaceM, const FIntPoint& Res);
	/** the paper's pixels: 512 across, the height by the face's aspect (64 .. 1024) */
	HROTDPS_API FIntPoint PaperSize(const FFace& F);
	/** how far a pop-up is folded down, 0 (up) .. 1 (down): from Was toward the new state over Seconds (eased) */
	HROTDPS_API float Fold(float Was, bool bUp, double SinceChange, double Seconds = 0.4);
}

UCLASS()
class HROTDPS_API UHrotDpsTargets : public UTickableWorldSubsystem
{
	GENERATED_BODY()
public:
	static UHrotDpsTargets* Get(const UObject* WorldContext);
	void Connect();
	void Reconnect() { Subs.Reset(); Connect(); }

	/** UHrotDpsWorld::OnTkbType hands every type record here; returns true when the type has a face (new or changed) */
	bool OnType(int64 TypeId, const TArray<TSharedPtr<FJsonValue>>& Descriptors);
	bool HasFace(int64 TypeId) const { return Faces.Contains(TypeId); }
	/** the target's actor at the prop's ground point (Unreal) - the world owns it like any entity actor */
	AActor* Spawn(int32 EntityId, int64 TypeId, const FTransform& At);

	// for scripts, the rail and the log
	UFUNCTION(BlueprintCallable, Category = "HROT|Targets", meta = (WorldContext = "WorldContext")) static UHrotDpsTargets* GetTargets(const UObject* WorldContext) { return Get(WorldContext); }
	UFUNCTION(BlueprintCallable, Category = "HROT|Targets") FString Describe(int32 EntityId) const;
	UFUNCTION(BlueprintCallable, Category = "HROT|Targets") TArray<int32> TargetIds() const;
	UFUNCTION(BlueprintCallable, Category = "HROT|Targets") int32 HoleCount(int32 EntityId) const;
	UFUNCTION(BlueprintCallable, Category = "HROT|Targets") float FoldOf(int32 EntityId) const;

	virtual void Tick(float DeltaTime) override;
	virtual TStatId GetStatId() const override { RETURN_QUICK_DECLARE_CYCLE_STAT(UHrotDpsTargets, STATGROUP_Tickables); }
	virtual bool DoesSupportWorldType(const EWorldType::Type T) const override { return T == EWorldType::Game || T == EWorldType::PIE; }
	virtual void Deinitialize() override;

private:
	struct FTarget
	{
		TWeakObjectPtr<AActor> Actor;
		int64 Type = 0;
		TWeakObjectPtr<USceneComponent> Pivot;
		TWeakObjectPtr<UTextureRenderTarget2D> Paper;
		bool bState = false, bPopUp = false, bUp = true;
		float FoldFrom = 0.f, FoldShown = 0.f;
		double ChangedAt = -1;   // platform seconds of the last up / down change (-1 = none: shown at once)
		uint32 Exposure = 0; uint8 DownReason = 0;
		TArray<HrotTarget::FHole> Holes;
		bool bDirty = true;
	};
	TArray<TPair<FString, int32>> Subs;
	TMap<int64, HrotTarget::FFace> Faces;
	TMap<int32, FTarget> Targets;
	/** keeps the render targets and material instances alive (FTarget holds weak pointers) */
	UPROPERTY() TArray<TObjectPtr<UObject>> Keep;
	void Paint(FTarget& T);
	void ApplyFold(FTarget& T);
};
