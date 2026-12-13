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

DEFINE_LOG_CATEGORY_STATIC(LogHrotGround, Log, All);

namespace HrotGround
{
	static const FName TexParam(TEXT("HrotGroundChange")), AreaParam(TEXT("HrotGcArea"));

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
	{ TArray<FString> Keys; CellDecals.GetKeys(Keys); for (const FString& K : Keys) DropDecals(K); }
	PendingPatches.Reset(); PendingCells.Reset(); Patches.Reset(); Cells.Reset(); Dirty.Reset();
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
	for (TActorIterator<ALandscapeProxy> It(World); It; ++It) { Best = *It; if (Cast<ALandscape>(Best)) break; }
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
	// the area: texel centres on the vertices - the texture's edge half a vertex outside the first and the last
	// the landscape's parameter setters act only on its per-component dynamic instances, made at registration when bUseDynamicMaterialInstance
	// (LandscapeBlueprintSupport.cpp:49, Landscape.cpp:2498) - our looks are saved without it: switch it on and re-register (measured: without
	// this the texture held the right values and the ground was drawn unchanged)
	if (!Land->bUseDynamicMaterialInstance)
	{
		Land->bUseDynamicMaterialInstance = true;
		for (ULandscapeComponent* C : Land->LandscapeComponents) if (C) C->ReregisterComponent();
	}
	int32 Mids = 0;
	for (ULandscapeComponent* C : Land->LandscapeComponents) if (C) Mids += C->MaterialInstancesDynamic.Num();
	UE_LOG(LogHrotGround, Display, TEXT("ground change: %d dynamic material instances on %d components"), Mids, Land->LandscapeComponents.Num());
	const FVector A = LandXf.TransformPosition(FVector(MinX - 0.5, MinY - 0.5, 0)), B = LandXf.TransformPosition(FVector(MinX + W - 0.5, MinY + H - 0.5, 0));
	Land->SetLandscapeMaterialTextureParameterValue(HrotGround::TexParam, Tex);
	Land->SetLandscapeMaterialVectorParameterValue(HrotGround::AreaParam, FLinearColor(float(A.X), float(A.Y), float(B.X - A.X), float(B.Y - A.Y)));
	bBound = true;
	UE_LOG(LogHrotGround, Display, TEXT("ground change: texture %d x %d (%.0f MB) bound to the landscape material"), W, H, double(W) * H * 4 / 1048576.0);
	return true;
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

void UHrotGroundChange::Want(const FVector& U, float BaseCm, float& OutChangeM, float& OutSoil) const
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
	OutChangeM = Change + (bAny ? Min : 0.f);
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
				if (Base.IsSet()) Want(U, Base.GetValue(), Change, Soil);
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
}

void UHrotGroundChange::Tick(UWorld* World, const FVector& OriginCm)
{
	if (!World || (PendingPatches.Num() == 0 && PendingCells.Num() == 0 && Dirty.Num() == 0)) return;
	if (!FindLandscape(World)) return;   // keep what arrived until there is a landscape
	if (!Origin.Equals(OriginCm, 0.01) && (Patches.Num() || Cells.Num()))   // the frame moved: everything held lands elsewhere
	{
		for (const TPair<FString, FHrotHeightPatchIn>& P : Patches) Dirty.Add(RectOf(P.Value.OriginX, P.Value.OriginY, P.Value.OriginX + P.Value.Cell * (P.Value.Columns - 1), P.Value.OriginY + P.Value.Cell * (P.Value.Rows - 1)));
		for (const TPair<FString, TArray<FHrotCraterIn>>& C : Cells) for (const FHrotCraterIn& K : C.Value) { const double O = K.Radius * RimOuterFactor; Dirty.Add(RectOf(K.X - O, K.Y - O, K.X + O, K.Y + O)); }
	}
	const bool bMoved = !Origin.Equals(OriginCm, 0.01);
	Origin = OriginCm;
	if (bMoved) for (const TPair<FString, TArray<FHrotCraterIn>>& C : Cells) DecalCell(World, C.Key);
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
		DecalCell(World, In.Cell);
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

void UHrotGroundChange::DropDecals(const FString& Cell)
{
	if (TArray<TWeakObjectPtr<UDecalComponent>>* Old = CellDecals.Find(Cell))
		for (TWeakObjectPtr<UDecalComponent>& D : *Old) if (UDecalComponent* C = D.Get()) { if (AActor* A = C->GetOwner()) A->Destroy(); else C->DestroyComponent(); }
	CellDecals.Remove(Cell);
}

void UHrotGroundChange::DecalCell(UWorld* World, const FString& Cell)
{
	// ⭐ measured: a Mk-82's crater on basic-desert (landscape vertices 10 m apart) moved ONE vertex - a broad dent, no bowl to see.
	// The decal draws the bowl (soil, darker to the centre, the rim lit by a normal from HROT's own profile) at any resolution;
	// the vertex offset still carries the depth where the grid is fine enough.
	DropDecals(Cell);
	const TArray<FHrotCraterIn>* Cs = Cells.Find(Cell);
	static UMaterialInterface* Mat = HrotLoadRooted<UMaterialInterface>(TEXT("/Game/Hrot/Fx/M_HrotCrater.M_HrotCrater"));
	if (!Cs || !Mat || !World) return;
	TArray<TWeakObjectPtr<UDecalComponent>>& Out = CellDecals.Add(Cell);
	for (const FHrotCraterIn& K : *Cs)
	{
		if (K.Radius <= 0.f) continue;
		const float Outer = K.Radius * RimOuterFactor * 100.f, Tall = (K.Depth + K.Rim + 3.f) * 100.f;
		const FVector At = FVector(K.X * 100.0, -K.Y * 100.0, K.Z * 100.0) + Origin;
		UDecalComponent* D = UGameplayStatics::SpawnDecalAtLocation(World, Mat, FVector(Tall, Outer, Outer), At, FRotator(-90.f, 0.f, 0.f), 0.f);
		if (!D) continue;
		UMaterialInstanceDynamic* Mi = D->CreateDynamicMaterialInstance();
		if (Mi)
		{
			Mi->SetScalarParameterValue(TEXT("DepthRatio"), K.Depth / K.Radius);
			Mi->SetScalarParameterValue(TEXT("RimRatio"), K.Rim / K.Radius);
			Mi->SetScalarParameterValue(TEXT("Tiles"), FMath::Max(1.f, 2.f * Outer / 350.f));   // the soil texture at about 3.5 m
			// nothing above the rim (a man standing in the crater: his boots, not his body) - the ground before the crater + the rim + 30 cm
			const TOptional<float> Base = Land.IsValid() ? Land->GetHeightAtLocation(At) : TOptional<float>();
			Mi->SetScalarParameterValue(TEXT("TopZ"), (Base.IsSet() ? Base.GetValue() : At.Z) + (K.Rim + 0.3f) * 100.f);
		}
		D->SetFadeScreenSize(0.f);
		Out.Add(D);
	}
	UE_LOG(LogHrotGround, Display, TEXT("ground change: cell %s - %d crater decal(s)"), *Cell, Out.Num());
}
