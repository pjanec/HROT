// U-21 — HROT's reshaped ground and craters on our Landscape (see HrotGroundChange.h)
#include "HrotGroundChange.h"
#include "Engine/World.h"
#include "Engine/Texture2D.h"
#include "EngineUtils.h"
#include "Landscape.h"
#include "LandscapeProxy.h"
#include "LandscapeComponent.h"
#include "RenderingThread.h"
#include "Components/DecalComponent.h"
#include "Kismet/GameplayStatics.h"
#include "Materials/MaterialInstanceDynamic.h"
#include "HrotRuntimeLibrary.h"
#include "Components/DynamicMeshComponent.h"
#include "DynamicMesh/DynamicMesh3.h"
#include "DynamicMesh/DynamicMeshAttributeSet.h"
#include "DynamicMesh/MeshNormals.h"

DEFINE_LOG_CATEGORY_STATIC(LogHrotGround, Log, All);

namespace HrotGround
{
	static const FName TexParam(TEXT("HrotGroundChange")), AreaParam(TEXT("HrotGcArea")), FieldParam(TEXT("HrotCraterField")), SizeParam(TEXT("HrotCfSize"));

	static uint32 Pack(float ChangeM, float Soil)
	{
		const FFloat16 R(ChangeM), G(Soil);
		return uint32(R.Encoded) | (uint32(G.Encoded) << 16);
	}
	static void Unpack(uint32 V, float& ChangeM, float& Soil)
	{
		FFloat16 R, G; R.Encoded = uint16(V & 0xFFFF); G.Encoded = uint16(V >> 16);
		ChangeM = R.GetFloat(); Soil = G.GetFloat();
	}
	/** HROT's Crater.TryOffset (m): the bowl a parabola from -Depth at the centre to +Rim at Radius, the rim falling linearly to 0 at 1.4 x Radius */
	static bool CraterOffset(const FHrotCraterIn& C, double X, double Y, float& Offset, float& Soil)
	{
		const double Dx = X - C.X, Dy = Y - C.Y, R2 = Dx * Dx + Dy * Dy;
		const double Outer = double(C.Radius) * UHrotGroundChange::RimOuterFactor;
		if (C.Radius <= 0.f || R2 >= Outer * Outer) return false;
		const double RR = double(C.Radius) * C.Radius;
		if (R2 < RR) { Offset = float(-C.Depth + (C.Depth + C.Rim) * (R2 / RR)); Soil = 1.f; return true; }
		const double R = FMath::Sqrt(R2), T = (R - C.Radius) / (Outer - C.Radius);
		Offset = float(C.Rim * (1.0 - T));
		Soil = float(1.0 - T);   // HROT's GroundSoil.At: 255 in the bowl, linear to 0 across the rim
		return true;
	}
	static FVector EnuToUnreal(double X, double Y, double Z, const FVector& O) { return FVector(X * 100.0, -Y * 100.0, Z * 100.0) + O; }
}

void UHrotGroundChange::Reset()
{
	{ TArray<FString> Keys; CellBowls.GetKeys(Keys); for (const FString& K : Keys) DropBowls(K); }
	PendingPatches.Reset(); PendingCells.Reset(); Patches.Reset(); Cells.Reset(); Dirty.Reset();
	BuriedRows.Reset(); bBuriedDirty = true;   // U-35: the cut cleared; the new world's buried parts set it again
	if (Tex && W > 0 && H > 0) Dirty.Add(FIntRect(0, 0, W, H));   // the texture back to zero on the next Tick (the landscape keeps referencing it)
}

int32 UHrotGroundChange::CraterCount() const
{
	int32 N = 0;
	for (const TPair<FString, TArray<FHrotCraterIn>>& C : Cells) N += C.Value.Num();
	return N;
}

bool UHrotGroundChange::FindLandscape(UWorld* World)
{
	if (Land.IsValid()) return true;
	bBound = false;
	ALandscapeProxy* Best = nullptr;
	// U-29: a level may hold two landscapes - the terrain at 1 m and HROT's coarse band round it: the ground changes on the FINEST
	for (TActorIterator<ALandscapeProxy> It(World); It; ++It)
	{
		ALandscapeProxy* P = *It;
		if (!Cast<ALandscape>(P) || P->LandscapeComponents.Num() == 0) continue;
		if (!Best || P->GetActorScale3D().X < Best->GetActorScale3D().X) Best = P;
	}
	if (!Best) for (TActorIterator<ALandscapeProxy> It(World); It; ++It) { Best = *It; break; }
	if (!Best || Best->LandscapeComponents.Num() == 0) return false;
	int32 X0 = MAX_int32, Y0 = MAX_int32, X1 = MIN_int32, Y1 = MIN_int32;
	for (ULandscapeComponent* C : Best->LandscapeComponents)
	{
		if (!C) continue;
		X0 = FMath::Min(X0, C->SectionBaseX); Y0 = FMath::Min(Y0, C->SectionBaseY);
		X1 = FMath::Max(X1, C->SectionBaseX + C->ComponentSizeQuads); Y1 = FMath::Max(Y1, C->SectionBaseY + C->ComponentSizeQuads);
	}
	Land = Best; LandXf = Best->GetActorTransform();
	MinX = X0; MinY = Y0; W = X1 - X0 + 1; H = Y1 - Y0 + 1;
	const FVector S = LandXf.GetScale3D();
	UE_LOG(LogHrotGround, Display, TEXT("ground change: landscape %s, %d x %d vertices, %.1f x %.1f cm apart"), *Best->GetName(), W, H, S.X, S.Y);
	if (S.X <= 0 || S.Y <= 0 || !LandXf.GetRotation().IsIdentity(1e-4))
		UE_LOG(LogHrotGround, Warning, TEXT("ground change: the landscape is turned or mirrored - the texture mapping assumes neither"));
	return true;
}

bool UHrotGroundChange::EnsureTexture()
{
	if (Tex) return true;
	if (!Land.IsValid() || W <= 0 || H <= 0) return false;
	Tex = UTexture2D::CreateTransient(W, H, PF_G16R16F, TEXT("HrotGroundChange"));
	if (!Tex) return false;
	Tex->SRGB = false; Tex->Filter = TF_Bilinear; Tex->AddressX = TA_Clamp; Tex->AddressY = TA_Clamp; Tex->NeverStream = true;
	Shadow.SetNumZeroed(W * H);
	{
		FTexture2DMipMap& Mip = Tex->GetPlatformData()->Mips[0];
		void* Data = Mip.BulkData.Lock(LOCK_READ_WRITE);
		FMemory::Memzero(Data, size_t(W) * H * 4);
		Mip.BulkData.Unlock();
	}
	Tex->UpdateResource();
	Field = UTexture2D::CreateTransient(W * 2, H, PF_FloatRGBA, TEXT("HrotCraterField"));
	if (Field)
	{
		Field->SRGB = false; Field->Filter = TF_Nearest; Field->AddressX = TA_Clamp; Field->AddressY = TA_Clamp; Field->NeverStream = true;
		FieldShadow.SetNumZeroed(W * 2 * H);
		FTexture2DMipMap& Mip = Field->GetPlatformData()->Mips[0];
		void* Data = Mip.BulkData.Lock(LOCK_READ_WRITE);
		FMemory::Memzero(Data, size_t(W) * 2 * H * sizeof(FFloat16Color));
		Mip.BulkData.Unlock();
		Field->UpdateResource();
	}
	// the area: texel centres on the vertices - the texture's edge half a vertex outside the first and the last
	// the landscape's parameter setters act only on its per-component dynamic instances, made at registration when bUseDynamicMaterialInstance
	// (LandscapeBlueprintSupport.cpp:49, Landscape.cpp:2498) - our looks are saved without it: switch it on and re-register (measured: without
	// this the texture held the right values and the ground was drawn unchanged)
	EnsureDynamicInstances();
	int32 Mids = 0;
	for (ULandscapeComponent* C : Land->LandscapeComponents) if (C) Mids += C->MaterialInstancesDynamic.Num();
	UE_LOG(LogHrotGround, Display, TEXT("ground change: %d dynamic material instances on %d components"), Mids, Land->LandscapeComponents.Num());
	const FVector A = LandXf.TransformPosition(FVector(MinX - 0.5, MinY - 0.5, 0)), B = LandXf.TransformPosition(FVector(MinX + W - 0.5, MinY + H - 0.5, 0));
	Land->SetLandscapeMaterialTextureParameterValue(HrotGround::TexParam, Tex);
	Land->SetLandscapeMaterialScalarParameterValue(TEXT("HrotGcTexelCm"), float(LandXf.GetScale3D().X));   // U-28b: the slope's finite difference, one vertex
	Land->SetLandscapeMaterialVectorParameterValue(HrotGround::AreaParam, FLinearColor(float(A.X), float(A.Y), float(B.X - A.X), float(B.Y - A.Y)));
	if (Field)
	{
		Land->SetLandscapeMaterialTextureParameterValue(HrotGround::FieldParam, Field);
		Land->SetLandscapeMaterialVectorParameterValue(HrotGround::SizeParam, FLinearColor(float(W), float(H), 0.f, 0.f));
	}
	bBound = true;
	UE_LOG(LogHrotGround, Display, TEXT("ground change: texture %d x %d (%.0f MB) bound to the landscape material"), W, H, double(W) * H * 4 / 1048576.0);
	return true;
}

void UHrotGroundChange::EnsureDynamicInstances()
{
	if (!Land.IsValid() || Land->bUseDynamicMaterialInstance) return;
	Land->bUseDynamicMaterialInstance = true;
	for (ULandscapeComponent* C : Land->LandscapeComponents) if (C) C->ReregisterComponent();
}

void UHrotGroundChange::UploadBuried()
{
	// U-35: a small float texture (MaxBuriedTriangles x 2, RGBA32F, nearest) read texel by texel by MF_HrotGroundCut's buried test
	if (!Land.IsValid()) return;
	TArray<FVector4f> Rows = BuriedRows;   // HROT's, then the test hook's (kept apart: a re-upload must not add them twice)
	for (const FTestBox& B : TestBoxes)   // the test hook's volumes, two triangles each, in the frame the rows use (Origin, set by Tick)
	{
		const FVector P0 = HrotGround::EnuToUnreal(B.X - B.SX * 0.5, B.Y - B.SY * 0.5, B.Z0, Origin), P2 = HrotGround::EnuToUnreal(B.X + B.SX * 0.5, B.Y + B.SY * 0.5, B.Z1, Origin);
		const float Z0 = float(P0.Z), Z1 = float(P2.Z);
		Rows.Add(FVector4f(float(P0.X), float(P0.Y), float(P2.X), float(P0.Y))); Rows.Add(FVector4f(float(P2.X), float(P2.Y), Z0, Z1));
		Rows.Add(FVector4f(float(P0.X), float(P0.Y), float(P2.X), float(P2.Y))); Rows.Add(FVector4f(float(P0.X), float(P2.Y), Z0, Z1));
	}
	const int32 N = FMath::Min(Rows.Num() / 2, MaxBuriedTriangles);
	if (Rows.Num() / 2 > MaxBuriedTriangles)
		UE_LOG(LogHrotGround, Warning, TEXT("buried: %d triangles, the cut holds %d - the rest are not cut"), Rows.Num() / 2, MaxBuriedTriangles);
	if (!BuriedTex)
	{
		if (N == 0) { bBuriedDirty = false; return; }   // nothing buried, nothing bound: the material's default is no cut
		BuriedTex = UTexture2D::CreateTransient(MaxBuriedTriangles, 2, PF_A32B32G32R32F, TEXT("HrotBuried"));
		if (!BuriedTex) return;
		BuriedTex->SRGB = false; BuriedTex->Filter = TF_Nearest; BuriedTex->AddressX = TA_Clamp; BuriedTex->AddressY = TA_Clamp; BuriedTex->NeverStream = true;
		FTexture2DMipMap& Mip = BuriedTex->GetPlatformData()->Mips[0];
		void* Data = Mip.BulkData.Lock(LOCK_READ_WRITE);
		FMemory::Memzero(Data, size_t(MaxBuriedTriangles) * 2 * sizeof(FVector4f));
		Mip.BulkData.Unlock();
		BuriedTex->UpdateResource();
	}
	FVector4f* Data = new FVector4f[MaxBuriedTriangles * 2];
	FMemory::Memzero(Data, sizeof(FVector4f) * MaxBuriedTriangles * 2);
	for (int32 I = 0; I < N; ++I) { Data[I] = Rows[I * 2]; Data[MaxBuriedTriangles + I] = Rows[I * 2 + 1]; }
	FUpdateTextureRegion2D* Region = new FUpdateTextureRegion2D(0, 0, 0, 0, MaxBuriedTriangles, 2);
	BuriedTex->UpdateTextureRegions(0, 1, Region, MaxBuriedTriangles * sizeof(FVector4f), sizeof(FVector4f), reinterpret_cast<uint8*>(Data),
		[](uint8* D, const FUpdateTextureRegion2D* R) { delete[] reinterpret_cast<FVector4f*>(D); delete R; });
	EnsureDynamicInstances();
	Land->SetLandscapeMaterialTextureParameterValue(TEXT("HrotBuried"), BuriedTex);
	Land->SetLandscapeMaterialVectorParameterValue(TEXT("HrotBuriedInfo"), FLinearColor(float(N), 0.f, 0.f, 0.f));
	bBuriedDirty = false;
	UE_LOG(LogHrotGround, Display, TEXT("buried: %d triangles cut from the landscape (first: %s | %s; texture %s)"), N,
		N ? *Rows[0].ToString() : TEXT("-"), N ? *Rows[1].ToString() : TEXT("-"), *BuriedTex->GetName());
}

FIntRect UHrotGroundChange::RectOf(double X0, double Y0, double X1, double Y1) const
{
	const FVector A = LandXf.InverseTransformPosition(HrotGround::EnuToUnreal(X0, Y0, 0, Origin));
	const FVector B = LandXf.InverseTransformPosition(HrotGround::EnuToUnreal(X1, Y1, 0, Origin));
	const int32 I0 = FMath::Max(0, FMath::FloorToInt32(FMath::Min(A.X, B.X)) - MinX - 1), I1 = FMath::Min(W, FMath::CeilToInt32(FMath::Max(A.X, B.X)) - MinX + 2);
	const int32 J0 = FMath::Max(0, FMath::FloorToInt32(FMath::Min(A.Y, B.Y)) - MinY - 1), J1 = FMath::Min(H, FMath::CeilToInt32(FMath::Max(A.Y, B.Y)) - MinY + 2);
	return (I1 > I0 && J1 > J0) ? FIntRect(I0, J0, I1, J1) : FIntRect();
}

FVector UHrotGroundChange::TexelWorld(int32 I, int32 J) const { return LandXf.TransformPosition(FVector(MinX + I, MinY + J, 0)); }

FIntRect UHrotGroundChange::Union(const FIntRect& A, const FIntRect& B)
{
	if (A.IsEmpty()) return B;
	if (B.IsEmpty()) return A;
	return FIntRect(FMath::Min(A.Min.X, B.Min.X), FMath::Min(A.Min.Y, B.Min.Y), FMath::Max(A.Max.X, B.Max.X), FMath::Max(A.Max.Y, B.Max.Y));
}

void UHrotGroundChange::Want(const FVector& U, float BaseCm, float& OutChangeM, float& OutSoil, bool bCraters) const
{
	const double X = (U.X - Origin.X) / 100.0, Y = -(U.Y - Origin.Y) / 100.0;
	float Change = 0.f, Soil = 0.f;
	// the patch: HROT's resolved ground (the merged heights) - any patch holding the point (overlapping tiles carry the same merged ground)
	for (const TPair<FString, FHrotHeightPatchIn>& KV : Patches)
	{
		const FHrotHeightPatchIn& P = KV.Value;
		if (P.Columns <= 0 || P.Rows <= 0 || P.Cell <= 0.f) continue;
		const double Fx = (X - P.OriginX) / P.Cell, Fy = (Y - P.OriginY) / P.Cell;
		if (Fx < -0.01 || Fy < -0.01 || Fx > P.Columns - 1 + 0.01 || Fy > P.Rows - 1 + 0.01) continue;
		const int32 C0 = FMath::Clamp(FMath::FloorToInt32(Fx), 0, P.Columns - 1), R0 = FMath::Clamp(FMath::FloorToInt32(Fy), 0, P.Rows - 1);
		const int32 C1 = FMath::Min(C0 + 1, P.Columns - 1), R1 = FMath::Min(R0 + 1, P.Rows - 1);
		const float Tx = float(FMath::Clamp(Fx - C0, 0.0, 1.0)), Ty = float(FMath::Clamp(Fy - R0, 0.0, 1.0));
		auto Hh = [&](int32 C, int32 R) { return P.Heights[R * P.Columns + C]; };
		auto Ss = [&](int32 C, int32 R) { return P.Soil.IsValidIndex(R * P.Columns + C) ? P.Soil[R * P.Columns + C] / 255.f : 0.f; };
		const float Hm = FMath::Lerp(FMath::Lerp(Hh(C0, R0), Hh(C1, R0), Tx), FMath::Lerp(Hh(C0, R1), Hh(C1, R1), Tx), Ty);
		const float Sm = FMath::Lerp(FMath::Lerp(Ss(C0, R0), Ss(C1, R0), Tx), FMath::Lerp(Ss(C0, R1), Ss(C1, R1), Tx), Ty);
		Change = float((double(Hm) * 100.0 + Origin.Z - BaseCm) / 100.0);
		Soil = FMath::Max(Soil, Sm);
		break;
	}
	// the craters: HROT's CraterTable.Offset - the MINIMUM offset of the discs holding the point; soil the max (added on top of a patch: U-21)
	bool bAny = false; float Min = 0.f;
	for (const TPair<FString, TArray<FHrotCraterIn>>& KV : Cells)
		for (const FHrotCraterIn& C : KV.Value)
		{
			float O = 0.f, S = 0.f;
			if (!HrotGround::CraterOffset(C, X, Y, O, S)) continue;
			Min = bAny ? FMath::Min(Min, O) : O; bAny = true;
			Soil = FMath::Max(Soil, S);
		}
	OutChangeM = Change + (bAny && bCraters ? Min : 0.f);
	OutSoil = Soil;
}

void UHrotGroundChange::Recompute(const FIntRect& R)
{
	if (R.IsEmpty() || !Land.IsValid()) return;
	const bool bAnything = Patches.Num() > 0 || Cells.Num() > 0;
	for (int32 J = R.Min.Y; J < R.Max.Y; ++J)
		for (int32 I = R.Min.X; I < R.Max.X; ++I)
		{
			float Change = 0.f, Soil = 0.f;
			if (bAnything)
			{
				const FVector U = TexelWorld(I, J);
				const TOptional<float> Base = Land->GetHeightAtLocation(U);
				if (Base.IsSet()) Want(U, Base.GetValue(), Change, Soil, false);
			}
			Shadow[J * W + I] = HrotGround::Pack(Change, Soil);
		}
	const int32 Rw = R.Width(), Rh = R.Height();
	uint32* Data = new uint32[size_t(Rw) * Rh];
	for (int32 J = 0; J < Rh; ++J) FMemory::Memcpy(Data + size_t(J) * Rw, Shadow.GetData() + size_t(R.Min.Y + J) * W + R.Min.X, size_t(Rw) * 4);
	FUpdateTextureRegion2D* Region = new FUpdateTextureRegion2D(R.Min.X, R.Min.Y, 0, 0, Rw, Rh);
	Tex->UpdateTextureRegions(0, 1, Region, Rw * 4, 4, reinterpret_cast<uint8*>(Data),
		[](uint8* D, const FUpdateTextureRegion2D* Rg) { delete[] reinterpret_cast<uint32*>(D); delete Rg; });
	Written += Rw * Rh;
	RecomputeField(R);
}

void UHrotGroundChange::RecomputeField(const FIntRect& R)
{
	// per vertex: the two craters (nearest edge first) whose cut disc reaches the vertex's square (half a cell each way) - the pixel shader
	// finds its nearest vertex and tests the pixel against those two discs exactly
	if (!Field || R.IsEmpty()) return;
	const FVector Cell = LandXf.GetScale3D();
	const double HalfCm = 0.5 * FMath::Max(Cell.X, Cell.Y);
	struct FK { double X, Y, Out; };
	TArray<FK> Ks;
	for (const TPair<FString, TArray<FHrotCraterIn>>& KV : Cells)
		for (const FHrotCraterIn& C : KV.Value)
			// cut inside HROT's crater RADIUS only (the bowl below ground level): the raised rim beyond it is drawn by the bowl mesh standing on the
			// uncut landscape, its soil thinning out raggedly (M_HrotCraterSoil) - no hard disc edge on the grass
			if (C.Radius > 0.f) { const FVector U = HrotGround::EnuToUnreal(C.X, C.Y, 0, Origin); Ks.Add({ U.X, U.Y, double(C.Radius) * 100.0 }); }
	for (int32 J = R.Min.Y; J < R.Max.Y; ++J)
		for (int32 I = R.Min.X; I < R.Max.X; ++I)
		{
			const FVector V = TexelWorld(I, J);
			int32 Best[2] = { INDEX_NONE, INDEX_NONE }; double Gap[2] = { 1e30, 1e30 };
			for (int32 K = 0; K < Ks.Num(); ++K)
			{
				const double Dx = Ks[K].X - V.X, Dy = Ks[K].Y - V.Y;
				if (FMath::Abs(Dx) > Ks[K].Out + HalfCm || FMath::Abs(Dy) > Ks[K].Out + HalfCm) continue;
				const double G = FMath::Sqrt(Dx * Dx + Dy * Dy) - Ks[K].Out;
				if (G < Gap[0]) { Best[1] = Best[0]; Gap[1] = Gap[0]; Best[0] = K; Gap[0] = G; }
				else if (G < Gap[1]) { Best[1] = K; Gap[1] = G; }
			}
			for (int32 S = 0; S < 2; ++S)
			{
				FFloat16Color& Out = FieldShadow[J * W * 2 + I * 2 + S];
				if (Best[S] == INDEX_NONE) { Out = FFloat16Color(FLinearColor(0, 0, 0, 0)); continue; }
				const FK& K = Ks[Best[S]];
				Out = FFloat16Color(FLinearColor(float((K.X - V.X) / 100.0), float((K.Y - V.Y) / 100.0), float(K.Out / 100.0), 1.f));
			}
		}
	const int32 Rw = R.Width() * 2, Rh = R.Height();
	FFloat16Color* Data = new FFloat16Color[size_t(Rw) * Rh];
	for (int32 J = 0; J < Rh; ++J) FMemory::Memcpy(Data + size_t(J) * Rw, FieldShadow.GetData() + size_t(R.Min.Y + J) * W * 2 + R.Min.X * 2, size_t(Rw) * sizeof(FFloat16Color));
	FUpdateTextureRegion2D* Region = new FUpdateTextureRegion2D(R.Min.X * 2, R.Min.Y, 0, 0, Rw, Rh);
	Field->UpdateTextureRegions(0, 1, Region, Rw * sizeof(FFloat16Color), sizeof(FFloat16Color), reinterpret_cast<uint8*>(Data),
		[](uint8* D, const FUpdateTextureRegion2D* Rg) { delete[] reinterpret_cast<FFloat16Color*>(D); delete Rg; });
}

void UHrotGroundChange::Tick(UWorld* World, const FVector& OriginCm)
{
	if (!World || (PendingPatches.Num() == 0 && PendingCells.Num() == 0 && Dirty.Num() == 0 && !bBuriedDirty)) return;
	if (!FindLandscape(World)) return;   // keep what arrived until there is a landscape
	if (bBuriedDirty) UploadBuried();   // U-35
	if (PendingPatches.Num() == 0 && PendingCells.Num() == 0 && Dirty.Num() == 0) return;
	if (!Origin.Equals(OriginCm, 0.01) && (Patches.Num() || Cells.Num()))   // the frame moved: everything held lands elsewhere
	{
		for (const TPair<FString, FHrotHeightPatchIn>& P : Patches) Dirty.Add(RectOf(P.Value.OriginX, P.Value.OriginY, P.Value.OriginX + P.Value.Cell * (P.Value.Columns - 1), P.Value.OriginY + P.Value.Cell * (P.Value.Rows - 1)));
		for (const TPair<FString, TArray<FHrotCraterIn>>& C : Cells) for (const FHrotCraterIn& K : C.Value) { const double O = K.Radius * RimOuterFactor; Dirty.Add(RectOf(K.X - O, K.Y - O, K.X + O, K.Y + O)); }
	}
	const bool bMoved = !Origin.Equals(OriginCm, 0.01);
	Origin = OriginCm;
	if (bMoved) for (const TPair<FString, TArray<FHrotCraterIn>>& C : Cells) BowlCell(World, C.Key);
	auto PatchRect = [this](const FHrotHeightPatchIn& P) { return RectOf(P.OriginX, P.OriginY, P.OriginX + P.Cell * (P.Columns - 1), P.OriginY + P.Cell * (P.Rows - 1)); };
	auto CellRect = [this](const TArray<FHrotCraterIn>& Cs) { FIntRect R; for (const FHrotCraterIn& K : Cs) { const double O = K.Radius * RimOuterFactor; R = Union(R, RectOf(K.X - O, K.Y - O, K.X + O, K.Y + O)); } return R; };
	for (FHrotHeightPatchIn& In : PendingPatches)
	{
		FIntRect R;
		if (const FHrotHeightPatchIn* Old = Patches.Find(In.Id)) R = PatchRect(*Old);
		if (In.bAlive && In.Columns > 0 && In.Rows > 0 && In.Heights.Num() >= In.Columns * In.Rows) { R = Union(R, PatchRect(In)); const FString Id = In.Id; Patches.Add(Id, MoveTemp(In)); }
		else Patches.Remove(In.Id);
		if (!R.IsEmpty()) Dirty.Add(R);
	}
	PendingPatches.Reset();
	for (FCellIn& In : PendingCells)
	{
		FIntRect R;
		if (const TArray<FHrotCraterIn>* Old = Cells.Find(In.Cell)) R = CellRect(*Old);
		if (In.Craters.Num()) { R = Union(R, CellRect(In.Craters)); Cells.Add(In.Cell, MoveTemp(In.Craters)); }
		else Cells.Remove(In.Cell);
		if (!R.IsEmpty()) Dirty.Add(R);
		BowlCell(World, In.Cell);
	}
	PendingCells.Reset();
	if (Dirty.Num() == 0) return;
	if (!Tex && Patches.Num() == 0 && Cells.Num() == 0) { Dirty.Reset(); return; }   // nothing to draw, nothing drawn
	if (!EnsureTexture()) return;
	TSet<ULandscapeComponent*> Touched;
	for (const FIntRect& R : Dirty)
	{
		Recompute(R);
		for (ULandscapeComponent* C : Land->LandscapeComponents)
			if (C && C->SectionBaseX - MinX < R.Max.X && C->SectionBaseX + C->ComponentSizeQuads - MinX >= R.Min.X
			      && C->SectionBaseY - MinY < R.Max.Y && C->SectionBaseY + C->ComponentSizeQuads - MinY >= R.Min.Y) Touched.Add(C);
	}
	UE_LOG(LogHrotGround, Display, TEXT("ground change: %d rectangles redrawn (%d patches, %d craters held), %d components' grass flushed"),
		Dirty.Num(), Patches.Num(), CraterCount(), Touched.Num());
	Dirty.Reset();
	if (Touched.Num()) Land->FlushGrassComponents(&Touched, true);   // grass off the dug soil (re-generated in the editor only: LandscapeProxy.h:1163)
}

float UHrotGroundChange::ChangeCmAt(const FVector& U) const
{
	if (!Land.IsValid() || (Patches.Num() == 0 && Cells.Num() == 0)) return 0.f;
	const TOptional<float> Base = Land->GetHeightAtLocation(U);
	if (!Base.IsSet()) return 0.f;
	float Change = 0.f, Soil = 0.f;
	Want(U, Base.GetValue(), Change, Soil);
	return Change * 100.f;
}

FVector2D UHrotGroundChange::SampleAt(double X, double Y) const
{
	if (!Tex || W <= 0) return FVector2D::ZeroVector;
	const FVector L = LandXf.InverseTransformPosition(HrotGround::EnuToUnreal(X, Y, 0, Origin));
	const int32 I = FMath::RoundToInt32(L.X) - MinX, J = FMath::RoundToInt32(L.Y) - MinY;
	if (I < 0 || J < 0 || I >= W || J >= H) return FVector2D::ZeroVector;
	float C = 0.f, S = 0.f; HrotGround::Unpack(Shadow[J * W + I], C, S);
	return FVector2D(C, S);
}

void UHrotGroundChange::TestCrater(double X, double Y, float Radius, float Depth, float Rim)
{
	static int32 N = 0;
	FHrotCraterIn C; C.X = X; C.Y = Y; C.Radius = Radius; C.Depth = Depth; C.Rim = Rim;
	QueueCell(FString::Printf(TEXT("test:%d"), N++), TArray<FHrotCraterIn>{ C });
}

void UHrotGroundChange::TestPatch(const FString& Id, double X, double Y, float Size, float Change, int32 Soil)
{
	// a flat patch at (the landscape's height at its centre + Change), 1 m posts - the shape HROT sends, for a lab without HROT
	FHrotHeightPatchIn P; P.Id = Id; P.bAlive = true; P.Cell = 1.f;
	P.Columns = P.Rows = FMath::Clamp(FMath::RoundToInt32(Size) + 1, 2, 64);
	P.OriginX = X - (P.Columns - 1) * 0.5; P.OriginY = Y - (P.Rows - 1) * 0.5;
	float Base = 0.f;
	if (Land.IsValid()) { const TOptional<float> B = Land->GetHeightAtLocation(HrotGround::EnuToUnreal(X, Y, 0, Origin)); if (B.IsSet()) Base = float((B.GetValue() - Origin.Z) / 100.0); }
	P.Heights.Init(Base + Change, P.Columns * P.Rows); P.Soil.Init(uint8(FMath::Clamp(Soil, 0, 255)), P.Columns * P.Rows);
	QueuePatch(MoveTemp(P));
}

void UHrotGroundChange::DropBowls(const FString& Cell)
{
	if (TArray<TWeakObjectPtr<AActor>>* Old = CellBowls.Find(Cell))
		for (TWeakObjectPtr<AActor>& A : *Old) if (AActor* X = A.Get()) X->Destroy();
	CellBowls.Remove(Cell);
}

void UHrotGroundChange::BowlCell(UWorld* World, const FString& Cell)
{
	// each crater of the cell: a polar mesh of HROT's profile (Want: the patch's ground + the deepest crater at the point, so overlapping craters
	// share one surface) out to the outer disc - exactly where the ground material cuts the landscape - and a skirt 3 % beyond, 3 cm under the
	// ground, so no crack shows at the cut. Needs the landscape (its height); the cell is rebuilt when it arrives again or the frame moves
	DropBowls(Cell);
	const TArray<FHrotCraterIn>* Cs = Cells.Find(Cell);
	static UMaterialInterface* Mat = HrotLoadRooted<UMaterialInterface>(TEXT("/Game/Hrot/Fx/M_HrotCraterSoil.M_HrotCraterSoil"));
	if (!Cs || !World || !FindLandscape(World)) return;
	TArray<TWeakObjectPtr<AActor>>& Out = CellBowls.Add(Cell);
	for (const FHrotCraterIn& K : *Cs)
	{
		if (K.Radius <= 0.f) continue;
		const double OuterCm = double(K.Radius) * RimOuterFactor * 100.0;
		const FVector C = HrotGround::EnuToUnreal(K.X, K.Y, 0, Origin);
		const int32 Rings = 14, Segs = FMath::Clamp(int32(OuterCm / 8.0), 24, 72);
		UE::Geometry::FDynamicMesh3 M; M.EnableAttributes(); M.Attributes()->SetNumUVLayers(2);
		UE::Geometry::FDynamicMeshUVOverlay* U0 = M.Attributes()->GetUVLayer(0); UE::Geometry::FDynamicMeshUVOverlay* U1 = M.Attributes()->GetUVLayer(1);
		TArray<int32> V, E0, E1;
		auto Add = [&](double Rcm, double A, double DropCm)
		{
			const FVector P = C + FVector(Rcm * FMath::Cos(A), Rcm * FMath::Sin(A), 0);
			const TOptional<float> Base = Land->GetHeightAtLocation(P);
			float Change = 0.f, Soil = 0.f;
			const float Bz = Base.IsSet() ? Base.GetValue() : float(C.Z);
			if (Base.IsSet()) Want(P, Bz, Change, Soil, true);
			V.Add(M.AppendVertex(FVector3d(P.X - C.X, P.Y - C.Y, Bz + Change * 100.0 - DropCm - C.Z)));   // relative to the actor (at the origin's height)
			E0.Add(U0->AppendElement(FVector2f(float(P.X / 350.0), float(P.Y / 350.0))));
			E1.Add(U1->AppendElement(FVector2f(float(FMath::Min(Rcm / OuterCm, 1.0)), 0.f)));
		};
		Add(0, 0, 0);   // the centre
		for (int32 Ring = 1; Ring <= Rings + 1; ++Ring)
			for (int32 Sg = 0; Sg < Segs; ++Sg)
				Add(Ring <= Rings ? OuterCm * Ring / Rings : OuterCm * 1.03, 2.0 * PI * Sg / Segs, Ring <= Rings ? 0.0 : 3.0);
		auto Tri = [&](int32 A, int32 B, int32 Cc)
		{
			const int32 T = M.AppendTriangle(V[A], V[B], V[Cc]);
			if (T >= 0) { U0->SetTriangle(T, UE::Geometry::FIndex3i(E0[A], E0[B], E0[Cc])); U1->SetTriangle(T, UE::Geometry::FIndex3i(E1[A], E1[B], E1[Cc])); }
		};
		auto Idx = [&](int32 Ring, int32 Sg) { return 1 + (Ring - 1) * Segs + (Sg % Segs); };
		for (int32 Sg = 0; Sg < Segs; ++Sg) Tri(0, Idx(1, Sg), Idx(1, Sg + 1));
		for (int32 Ring = 1; Ring <= Rings; ++Ring)
			for (int32 Sg = 0; Sg < Segs; ++Sg) { Tri(Idx(Ring, Sg), Idx(Ring + 1, Sg), Idx(Ring + 1, Sg + 1)); Tri(Idx(Ring, Sg), Idx(Ring + 1, Sg + 1), Idx(Ring, Sg + 1)); }
		double Nz = 0; for (int32 T : M.TriangleIndicesItr()) Nz += M.GetTriNormal(T).Z;
		if (Nz < 0) M.ReverseOrientation();   // facing UP, measured (the Unreal frame's handedness decides the winding)
		UE::Geometry::FMeshNormals::InitializeOverlayToPerVertexNormals(M.Attributes()->PrimaryNormals(), false);
		FActorSpawnParameters SP; SP.ObjectFlags |= RF_Transient;
		AActor* A = World->SpawnActor<AActor>(AActor::StaticClass(), FTransform(C), SP);
		if (!A) continue;
		UDynamicMeshComponent* Dc = NewObject<UDynamicMeshComponent>(A, TEXT("HrotCraterBowl"));
		A->SetRootComponent(Dc);
		Dc->SetMobility(EComponentMobility::Movable);
		Dc->RegisterComponent();
		Dc->SetWorldTransform(FTransform(C));
		Dc->SetMesh(MoveTemp(M));
		if (Mat) Dc->SetMaterial(0, Mat);
		Dc->SetCollisionEnabled(ECollisionEnabled::NoCollision);
		Dc->bReceivesDecals = false;
		Out.Add(A);
		UE_LOG(LogHrotGround, Display, TEXT("ground change: crater bowl at (%.1f, %.1f) m - radius %.2f m, depth %.2f m, rim %.2f m, outer %.2f m"), K.X, K.Y, K.Radius, K.Depth, K.Rim, OuterCm / 100.0);
	}
	UE_LOG(LogHrotGround, Display, TEXT("ground change: cell %s - %d crater bowl(s), cut out of the landscape"), *Cell, Out.Num());
}
