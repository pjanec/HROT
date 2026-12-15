// CE-11110 / gateway DD-042 (T-098, R-174): the terrain's lone trees HROT felled, drawn - the user: "trees crossed over by tank disappear in hrot
// but they keep staying in unreal" · "or we should keep showing at least the stump".
//
//   DPS_FelledTrees (one instance per 64 m cell, its WHOLE list) ──► UHrotDpsWorld::OnFelledTrees ──► QueueCell ──► Tick:
//   each felled trunk is matched to OUR tree instance within 0.25 m (the same terrain export placed both; no tree near ⇒ ignored, counted),
//   the standing instance is hidden, a STUMP drawn where it stood and the tree itself laid along FallYaw from the stump - over FallSeconds when
//   the fall is fresh, at once when old / a late join / HasFall false (then a direction hashed from the key, so every client agrees).
//   A disposed cell (a seek back before the felling) or a trunk gone from its list ⇒ the tree stands again.
// The client decides nothing about WHICH tree fell or which way: those are HROT's (TreeDamage.FelledAt / FallYaw). The lying tree is only drawn.
#pragma once

#include "CoreMinimal.h"
#include "UObject/Object.h"
#include "HrotFelledTrees.generated.h"

class UHierarchicalInstancedStaticMeshComponent;
class UStaticMeshComponent;

/** one felled trunk as HROT sent it: its centre in cm (terrain-local, x east, y north), when (sim s) and which way the crown fell (rad, ENU ccw from east) */
struct FHrotFelledIn { int32 X = 0, Y = 0; double FelledAt = 0; float FallYaw = 0; bool bHasFall = false; };

UCLASS()
class HROTDPS_API UHrotFelledTrees : public UObject
{
	GENERATED_BODY()
public:
	/** a fall seen within this many sim seconds of it is animated; an older one is laid at once */
	static constexpr double FreshSeconds = 4.0;
	static constexpr float FallSeconds = 1.6f;
	/** the trunk keys match our instance within this (DD-042 P-2) */
	static constexpr double MatchCm = 25.0;

	/** a cell's whole list; empty / disposed = none felled there any more */
	void QueueCell(const FString& Cell, TArray<FHrotFelledIn>&& Trees) { Pending.Add({ Cell, MoveTemp(Trees) }); }
	/** a new world: every tree stands again */
	void Reset(UWorld* World);
	/** GroundCm: the drawn ground's change (cm, + up) at an Unreal point - craters (U-21); the stump stands on it */
	void Tick(UWorld* World, const FVector& OriginCm, double SimNow, TFunction<float(const FVector&)> GroundCm);

	UFUNCTION(BlueprintCallable, Category = "HROT|Trees") int32 FelledCount() const { return Felled.Num(); }
	UFUNCTION(BlueprintCallable, Category = "HROT|Trees") int32 UnmatchedCount() const { return Unmatched; }
	UFUNCTION(BlueprintCallable, Category = "HROT|Trees") int32 TreeInstanceCount() const { return Instances.Num(); }
	/** TEST / tools: fell the tree nearest an HROT point (m) as if HROT had sent it, in its own cell "test:<n>"; Yaw rad ENU; returns false when no tree is near */
	UFUNCTION(BlueprintCallable, Category = "HROT|Trees") bool TestFell(double X, double Y, float Yaw, bool bFresh);
	/** TEST / tools: the HROT point (m) of the n-th tree instance (for a check to pick real trees) */
	UFUNCTION(BlueprintCallable, Category = "HROT|Trees") FVector2D TreeAt(int32 N) const;

private:
	struct FCellIn { FString Cell; TArray<FHrotFelledIn> Trees; };
	struct FInst { TWeakObjectPtr<UHierarchicalInstancedStaticMeshComponent> Hism; int32 Index = -1; FTransform Xf; };
	struct FFelled
	{
		FString Cell; int32 Inst = -1;   // into Instances
		double FelledAt = 0; float YawDeg = 0; float DropCm = 0; bool bAnimate = false; bool bDown = false;
		TWeakObjectPtr<UStaticMeshComponent> Stump, Lying;
	};
	TArray<FCellIn> Pending;
	TMap<FString, TArray<FHrotFelledIn>> Lists;   // cell -> its list as last applied
	TMap<int64, FFelled> Felled;
	int32 Unmatched = 0, TestCells = 0;

	// our tree instances (the look's Trees_<i> actors), indexed once per level on a 4 m grid of their Unreal XY
	TArray<FInst> Instances;
	TMap<FIntPoint, TArray<int32>> Grid;
	TWeakObjectPtr<UWorld> IndexedWorld;
	TWeakObjectPtr<AActor> Owner;   // holds the stumps and the lying trees
	FVector Origin = FVector::ZeroVector;
	double Now = 0, NextGroundCheck = 0;
	TFunction<float(const FVector&)> GroundCm;

	void Index(UWorld* World);
	int32 Nearest(const FVector& U, double MaxCm) const;
	void Fell(UWorld* World, int64 Key, const FString& Cell, const FHrotFelledIn& T);
	void Stand(int64 Key);
	void PlaceStump(FFelled& F);
	void Pose(FFelled& F, float Alpha);
};
