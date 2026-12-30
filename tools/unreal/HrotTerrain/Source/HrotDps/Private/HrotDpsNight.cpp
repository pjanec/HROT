// U-71 (HANDOFF_Coordinator_To_Unreal_Ig_Living_City_Visuals row 3, CE-13336; R-5085: night is Unreal's picture, HROT builds none) — street lamps along
// HROT's own road net and windows lit by the hour. Nothing on the wire: HROT's roads file (Data/<terrain>/<terrain>.roads.json, copied from
// assets/terrain/<terrain>/roads.json) and the sun HROT already sends. PLAN_Living_City §10 NL-1 / NL-2's defaults (NOTE_Terrain_To_UnrealIg_Night_Lights_Are_Yours):
// a lamp every 30 m, alternating sides, just past the kerb, none on a narrow track; on while the sun is below -4 deg. The windows: a share of the panes
// glows (M_HrotGlass reads MPC_HrotNight.LitShare against a per-window hash) - rising in the evening (~55 %), few after midnight, some before dawn.
#include "HrotDpsWorld.h"
#include "HrotRuntimeLibrary.h"

#include "Components/InstancedStaticMeshComponent.h"
#include "Components/PointLightComponent.h"
#include "Camera/PlayerCameraManager.h"
#include "Dom/JsonObject.h"
#include "Engine/StaticMesh.h"
#include "Engine/World.h"
#include "GameFramework/PlayerController.h"
#include "Kismet/KismetMaterialLibrary.h"
#include "Materials/MaterialInstanceDynamic.h"
#include "Materials/MaterialParameterCollection.h"
#include "Misc/FileHelper.h"
#include "Misc/Paths.h"
#include "Serialization/JsonReader.h"
#include "Serialization/JsonSerializer.h"

DEFINE_LOG_CATEGORY_STATIC(LogHrotNight, Log, All);

namespace
{
	constexpr double LampSpacingM = 30.0, LampHeightM = 6.0, KerbM = 1.2, NarrowestRoadM = 5.0;
	constexpr int32 LampLights = 16;        // real lights: the nearest lamps only (the rest glow)
	constexpr float LampOnBelowDeg = -4.f;  // NL-1

	FVector2D Hermite(const FVector2D& P0, const FVector2D& T0, const FVector2D& P1, const FVector2D& T1, double S)
	{
		const double S2 = S * S, S3 = S2 * S;
		return P0 * (2 * S3 - 3 * S2 + 1) + T0 * (S3 - 2 * S2 + S) + P1 * (-2 * S3 + 3 * S2) + T1 * (S3 - S2);
	}
	FVector2D V2(const TSharedPtr<FJsonObject>& O, const TCHAR* F)
	{
		const TSharedPtr<FJsonObject>* P = nullptr;
		return O->TryGetObjectField(F, P) ? FVector2D((*P)->GetNumberField(TEXT("x")), (*P)->GetNumberField(TEXT("y"))) : FVector2D::ZeroVector;
	}
}

/** the share of the panes lit (NL-2): 0 by day, ~0.55 in the evening, ~0.12 after midnight rising to ~0.3 before dawn - by the sun HROT sends */
float UHrotDpsWorld::LitShare(float SunElDeg, float SunAzDeg)
{
	const float Dark = FMath::Clamp((-2.f - SunElDeg) / 6.f, 0.f, 1.f);   // 0 at -2 deg, all dark at -8 deg
	if (Dark <= 0.f) return 0.f;
	const float Az = FMath::Fmod(SunAzDeg + 360.f, 360.f);
	// the sun sets in the west (az > 180) and passes north (az ~ 0 / 360) at midnight: west of north = evening, east of north = small hours
	const float Share = Az >= 180.f ? 0.55f : FMath::Lerp(0.12f, 0.30f, FMath::Clamp((Az - 50.f) / 60.f, 0.f, 1.f));
	return Dark * Share;
}

void UHrotDpsWorld::BuildLamps()
{
	if (AActor* Old = LampHolder.Get()) Old->Destroy();
	LampHolder = nullptr; LampHeads.Reset(); LampPool.Reset(); LampsTerrain = ShownTerrain;
	UWorld* W = GetWorld();
	if (!W || ShownTerrain.IsEmpty()) return;
	const FString Path = FPaths::Combine(FPaths::ProjectDir(), TEXT("Data"), ShownTerrain, ShownTerrain + TEXT(".roads.json"));
	FString Text;
	if (!FFileHelper::LoadFileToString(Text, *Path)) { UE_LOG(LogHrotNight, Display, TEXT("night: no roads file %s - no street lamps"), *Path); return; }
	TSharedPtr<FJsonObject> Root;
	if (!FJsonSerializer::Deserialize(TJsonReaderFactory<>::Create(Text), Root) || !Root.IsValid()) return;
	const TArray<TSharedPtr<FJsonValue>>* Segs = nullptr;
	if (!Root->TryGetArrayField(TEXT("segments"), Segs)) return;
	static UStaticMesh* Cyl = HrotLoadRooted<UStaticMesh>(TEXT("/Engine/BasicShapes/Cylinder.Cylinder"));
	static UStaticMesh* Ball = HrotLoadRooted<UStaticMesh>(TEXT("/Engine/BasicShapes/Sphere.Sphere"));
	static UMaterialInterface* Glow = HrotLoadRooted<UMaterialInterface>(TEXT("/Game/Hrot/Fx/M_HrotBeacon.M_HrotBeacon"));
	if (!Cyl || !Ball) return;
	FActorSpawnParameters Sp; Sp.Name = MakeUniqueObjectName(W, AActor::StaticClass(), TEXT("HrotStreetLamps")); Sp.ObjectFlags |= RF_Transient;
	AActor* H = W->SpawnActor<AActor>(AActor::StaticClass(), FTransform::Identity, Sp);
	if (!H) return;
	USceneComponent* RootC = NewObject<USceneComponent>(H, TEXT("Root")); H->SetRootComponent(RootC); RootC->RegisterComponent();
	auto Ism = [&](UStaticMesh* M, const TCHAR* Name) { UInstancedStaticMeshComponent* C = NewObject<UInstancedStaticMeshComponent>(H, Name); C->SetStaticMesh(M);
		C->SetMobility(EComponentMobility::Movable); C->SetCollisionEnabled(ECollisionEnabled::NoCollision); C->SetupAttachment(RootC); C->RegisterComponent(); return C; };
	UInstancedStaticMeshComponent* Posts = Ism(Cyl, TEXT("Posts"));
	UInstancedStaticMeshComponent* Heads = Ism(Ball, TEXT("Heads"));
	Heads->SetCastShadow(false);
	if (Glow) { UMaterialInstanceDynamic* M = UMaterialInstanceDynamic::Create(Glow, H); M->SetVectorParameterValue(TEXT("Colour"), FLinearColor(1.f, 0.72f, 0.42f)); M->SetScalarParameterValue(TEXT("Glow"), 0.f); Heads->SetMaterial(0, M); LampGlow = M; }
	FCollisionQueryParams Q(SCENE_QUERY_STAT(HrotLamp), false);
	int32 LampSide = 0;
	for (const TSharedPtr<FJsonValue>& V : *Segs)
	{
		const TSharedPtr<FJsonObject> S = V->AsObject();
		const TSharedPtr<FJsonObject>* Cp = nullptr;
		if (!S.IsValid() || !S->TryGetObjectField(TEXT("controlPoints"), Cp)) continue;
		const double Width = S->GetNumberField(TEXT("laneWidth")) * FMath::Max(1.0, S->GetNumberField(TEXT("laneCount")));
		if (Width < NarrowestRoadM) continue;   // NL-1: none on a track
		const FVector2D P0 = V2(*Cp, TEXT("p0")), T0 = V2(*Cp, TEXT("t0")), P1 = V2(*Cp, TEXT("p1")), T1 = V2(*Cp, TEXT("t1"));
		// arc length by 64 steps, then a lamp every LampSpacingM along it
		FVector2D Prev = P0; double Len = 0, Next = LampSpacingM * 0.5;
		for (int32 K = 1; K <= 64; ++K)
		{
			const FVector2D P = Hermite(P0, T0, P1, T1, K / 64.0);
			const double D = FVector2D::Distance(P, Prev);
			while (D > 0 && Len + D >= Next)
			{
				const FVector2D At = FMath::Lerp(Prev, P, (Next - Len) / D), Dir = (P - Prev).GetSafeNormal();
				const FVector2D Off = FVector2D(-Dir.Y, Dir.X) * ((LampSide++ % 2) ? 1.0 : -1.0) * (Width * 0.5 + KerbM);   // alternating sides, past the kerb
				const FVector Flat = FVector((At + Off).X, -(At + Off).Y, 0.0) * 100.0 + FVector(OriginCm.X, OriginCm.Y, 0.0);
				FHitResult Hit;
				if (W->LineTraceSingleByObjectType(Hit, Flat + FVector(0, 0, OriginCm.Z + 100000.0), Flat - FVector(0, 0, 100000.0 - OriginCm.Z), FCollisionObjectQueryParams(ECC_WorldStatic), Q))
				{
					const FVector Foot = Hit.ImpactPoint;
					Posts->AddInstance(FTransform(FRotator::ZeroRotator, Foot + FVector(0, 0, LampHeightM * 50.0), FVector(0.14, 0.14, LampHeightM)));
					const FVector Head = Foot + FVector(0, 0, LampHeightM * 100.0);
					Heads->AddInstance(FTransform(FRotator::ZeroRotator, Head, FVector(0.45, 0.45, 0.3)));
					LampHeads.Add(Head);
				}
				Next += LampSpacingM;
			}
			Len += D; Prev = P;
		}
	}
	for (int32 I = 0; I < LampLights; ++I)
	{
		UPointLightComponent* L = NewObject<UPointLightComponent>(H);
		L->SetupAttachment(RootC); L->SetMobility(EComponentMobility::Movable);
		L->SetIntensityUnits(ELightUnits::Candelas); L->SetIntensity(600.f); L->SetAttenuationRadius(1800.f);   // seen at night 2026-12-30: 900 cd / 22 m read as floodlights L->SetLightColor(FLinearColor(1.f, 0.78f, 0.52f));
		L->SetCastShadows(false); L->SetVisibility(false); L->RegisterComponent();
		LampPool.Add(L);
	}
	LampHolder = H;
	if (LampHeads.Num() == 0 && Segs->Num() > 0 && ++LampTries < 30) LampsTerrain.Reset();   // the level's ground not up yet: try again next second
	else LampTries = 0;
	UE_LOG(LogHrotNight, Display, TEXT("night: %d street lamps along %s's roads (%d real lights for the nearest)"), LampHeads.Num(), *ShownTerrain, LampLights);
}

void UHrotDpsWorld::TickNight()
{
	const double Real = FPlatformTime::Seconds();
	if (Real < NextNight) return;
	NextNight = Real + 1.0;
	UWorld* W = GetWorld();
	if (!W || ShownTerrain.IsEmpty() || !bHaveSun) return;
	if (LampsTerrain != ShownTerrain) BuildLamps();
	static UMaterialParameterCollection* Mpc = HrotLoadRooted<UMaterialParameterCollection>(TEXT("/Game/Hrot/Fx/MPC_HrotNight.MPC_HrotNight"));
	const float Share = LitShare(NightSunEl, NightSunAz);
	if (Mpc) UKismetMaterialLibrary::SetScalarParameterValue(W, Mpc, TEXT("LitShare"), Share);
	const bool bOn = NightSunEl < LampOnBelowDeg;
	if (bOn != bLampsOn) { bLampsOn = bOn; UE_LOG(LogHrotNight, Display, TEXT("night: street lamps %s (sun %.1f deg), windows lit %.0f %%"), bOn ? TEXT("on") : TEXT("off"), NightSunEl, Share * 100.f); }
	if (UMaterialInstanceDynamic* M = LampGlow.Get()) M->SetScalarParameterValue(TEXT("Glow"), bOn ? 1.f : 0.f);
	// the real lights: the nearest lamps to the camera
	const APlayerController* PC = W->GetFirstPlayerController();
	if (!PC || !PC->PlayerCameraManager || LampPool.Num() == 0) return;
	const FVector Cam = PC->PlayerCameraManager->GetCameraLocation();
	NearLamps.Reset();
	for (int32 I = 0; I < LampHeads.Num(); ++I) NearLamps.Add(TPair<double, int32>(FVector::DistSquared(Cam, LampHeads[I]), I));
	NearLamps.Sort([](const TPair<double, int32>& A, const TPair<double, int32>& B) { return A.Key < B.Key; });
	for (int32 I = 0; I < LampPool.Num(); ++I)
		if (UPointLightComponent* L = LampPool[I].Get())
		{
			const bool bUse = bOn && NearLamps.IsValidIndex(I);
			if (bUse) L->SetWorldLocation(LampHeads[NearLamps[I].Value] - FVector(0, 0, 30.0));
			L->SetVisibility(bUse);
		}
}
