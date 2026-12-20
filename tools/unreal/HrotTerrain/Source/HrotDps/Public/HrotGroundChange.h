// U-21 (DRAFT_Unreal_Image_Generator.md "U-21 Reshaped ground and dug soil"; gateway DD-036): HROT's reshaped ground (DPS_HeightPatch) and its
// craters (DPS_GroundDamage) drawn on OUR Landscape. The Landscape cannot be re-shaped outside the editor, so its MATERIAL moves it: one runtime
// texture, one texel per landscape vertex - R = the change of height (m), G = the dug soil (0..1). M_HrotGround (hrot_look.py) adds R to the
// vertex Z (World Position Offset), lerps the surface to soil by G and keeps grass off it.
//
//   DPS ──► UHrotDpsWorld::OnHeightPatch / OnGroundDamage ──► Queue* ──► Tick: each dirty rectangle recomputed from ALL held sources
//   (patch height, else the landscape's own; + the craters' offsets, HROT's Crater.TryOffset; soil = the max, HROT's GroundSoil.At) ──► upload.
// The client decides nothing: the heights, the soil and the crater rule are HROT's.
#pragma once

#include "CoreMinimal.h"
#include "UObject/Object.h"
#include "HrotGroundChange.generated.h"

class ALandscapeProxy;
class UTexture2D;

/** one HeightPatch as HROT sent it (a copy) - its posts in the HROT frame (m, x east, y north) */
struct FHrotHeightPatchIn
{
	FString Id; bool bAlive = false;
	double OriginX = 0, OriginY = 0; float Cell = 1; int32 Columns = 0, Rows = 0;
	TArray<float> Heights; TArray<uint8> Soil;
};
/** one crater (HROT's Crater: a bowl of Depth at Centre rising to Rim at Radius, back to the ground at 1.4 x Radius) */
struct FHrotCraterIn { double X = 0, Y = 0, Z = 0; float Radius = 0, Depth = 0, Rim = 0; };

UCLASS()
class HROTDPS_API UHrotGroundChange : public UObject
{
	GENERATED_BODY()
public:
	/** HROT's Crater.RimOuterFactor */
	static constexpr float RimOuterFactor = 1.4f;

	void QueuePatch(FHrotHeightPatchIn&& In) { PendingPatches.Add(MoveTemp(In)); }
	/** a GroundDamage cell: its whole crater list (empty / !bAlive = the cell has none any more) */
	void QueueCell(const FString& Cell, TArray<FHrotCraterIn>&& Craters) { PendingCells.Add({ Cell, MoveTemp(Craters) }); }
	/** a new world: every change forgotten, the ground drawn as the terrain */
	void Reset();
	/** U-35 — the BURIED volumes (DESIGN_Buried_Buildings_And_Moving_Rooms §8): two rows per triangle of a volume's footprint, Unreal world cm -
	 *  (ax, ay, bx, by), (cx, cy, floor z, ceiling z). The ground material (MF_HrotGroundCut) drops every landscape pixel inside one; the earth
	 *  above the ceiling stays. Replaces the whole set (an empty set clears the cut); uploaded on the next Tick, once there is a landscape */
	void SetBuried(TArray<FVector4f>&& Rows) { BuriedRows = MoveTemp(Rows); bBuriedDirty = true; }
	UFUNCTION(BlueprintCallable, Category = "HROT|Ground") int32 BuriedTriangles() const { return BuriedRows.Num() / 2; }
	/** U-35 test hook (as TestCrater): an axis-aligned volume centred on HROT (X, Y), SizeX x SizeY m, floor..ceiling (HROT z, m), cut beside
	 *  HROT's own volumes - for a look at the cut where stage A's rooms never meet the ground (they keep 1 m of earth) */
	UFUNCTION(BlueprintCallable, Category = "HROT|Ground") void TestBuried(double X, double Y, double SizeX, double SizeY, double FloorZ, double CeilingZ)
	{ TestBoxes.Add({ X, Y, SizeX, SizeY, FloorZ, CeilingZ }); bBuriedDirty = true; }
	static constexpr int32 MaxBuriedTriangles = 256;   // the cut's loop bound (BURIED_HLSL in hrot_shotfx_assets.py)
	/** applies what arrived; OriginCm = the DPS world's origin (HROT frame -> Unreal) */
	void Tick(UWorld* World, const FVector& OriginCm);

	/** the drawn ground's change at an Unreal location (cm, + up): what a ground trace against the Landscape's collision must add */
	float ChangeCmAt(const FVector& Unreal) const;

	/** TEST / tools: a crater as if HROT had sent it (HROT frame, m) in its own cell "test:<n>" */
	UFUNCTION(BlueprintCallable, Category = "HROT|Ground") void TestCrater(double X, double Y, float Radius, float Depth, float Rim);
	/** TEST / tools: a flat patch Size x Size m at (X, Y) of height change Change m (from the landscape at its centre), soil Soil 0..255 */
	UFUNCTION(BlueprintCallable, Category = "HROT|Ground") void TestPatch(const FString& Id, double X, double Y, float Size, float Change, int32 Soil);
	UFUNCTION(BlueprintCallable, Category = "HROT|Ground") int32 PatchCount() const { return Patches.Num(); }
	UFUNCTION(BlueprintCallable, Category = "HROT|Ground") int32 CraterCount() const;
	/** texels written so far (a rail / log reads it) */
	UFUNCTION(BlueprintCallable, Category = "HROT|Ground") int32 TexelsWritten() const { return Written; }
	/** the change (m) and soil (0..1) at an HROT point as the texture holds it - for checks */
	UFUNCTION(BlueprintCallable, Category = "HROT|Ground") FVector2D SampleAt(double X, double Y) const;

private:
	struct FCellIn { FString Cell; TArray<FHrotCraterIn> Craters; };
	TArray<FHrotHeightPatchIn> PendingPatches; TArray<FCellIn> PendingCells;
	TMap<FString, FHrotHeightPatchIn> Patches;
	TMap<FString, TArray<FHrotCraterIn>> Cells;
	TArray<FIntRect> Dirty;   // texel rectangles, max exclusive

	// the landscape grid: texel (i, j) = landscape vertex (MinX + i, MinY + j)
	TWeakObjectPtr<ALandscapeProxy> Land;
	FTransform LandXf; int32 MinX = 0, MinY = 0, W = 0, H = 0;
	FVector Origin = FVector::ZeroVector;   // the DPS OriginCm the rects were computed with
	UPROPERTY(Transient) TObjectPtr<UTexture2D> Tex;
	TArray<uint32> Shadow;   // the texture's contents (two halves per texel) - SampleAt reads it; uploads copy from it
	int32 Written = 0;
	bool bBound = false;

	// ⭐ 2026-12-15 (the user: a crater "looks like a cover on top of a hole ... a soldier looks like wading in the mud"): the crater is CUT out
	// of the landscape and a BOWL MESH of HROT's profile drawn under the cut - at any vertex spacing (the green maps' vertices are 4 m apart,
	// a grenade's crater 1.2 m across). SUPERSEDES the crater decal (M_HrotCrater), which only painted a bowl on the uncut ground.
	//   the cut: MF_HrotGroundCut in the ground material reads the crater FIELD - per landscape vertex, two slots (dx, dy, outer radius m) of
	//   the craters whose outer disc reaches the vertex's square - and discards the landscape's pixels inside a crater's outer disc
	UPROPERTY(Transient) TObjectPtr<UTexture2D> Field;
	TArray<FFloat16Color> FieldShadow;   // 2W x H
	void RecomputeField(const FIntRect& R);
	//   the bowl: one dynamic mesh per crater (its outer edge on the ground, a skirt tucked under the cut), rebuilt when its cell changes
	TMap<FString, TArray<TWeakObjectPtr<AActor>>> CellBowls;
	void BowlCell(UWorld* World, const FString& Cell);
	void DropBowls(const FString& Cell);

	TArray<FVector4f> BuriedRows; bool bBuriedDirty = false;
	struct FTestBox { double X, Y, SX, SY, Z0, Z1; };
	TArray<FTestBox> TestBoxes;
	UPROPERTY(Transient) TObjectPtr<UTexture2D> BuriedTex;
	void UploadBuried();
	/** the landscape's parameter setters act only on its per-component dynamic instances (see EnsureTexture) */
	void EnsureDynamicInstances();
	bool FindLandscape(UWorld* World);
	bool EnsureTexture();
	/** the texel rectangle an HROT-frame box covers (clipped; empty when off the landscape) */
	FIntRect RectOf(double MinXm, double MinYm, double MaxXm, double MaxYm) const;
	FVector TexelWorld(int32 I, int32 J) const;
	void Recompute(const FIntRect& R);
	/** the change (m) and soil (0..1) the held sources ask for at a world location; bCraters = false: the patches' height only (the landscape's
	 *  texture - a crater is drawn by its bowl mesh under the cut), the soil always with the craters' (no grass in a crater) */
	void Want(const FVector& Unreal, float BaseCm, float& OutChangeM, float& OutSoil, bool bCraters = true) const;
	static FIntRect Union(const FIntRect& A, const FIntRect& B);
};
