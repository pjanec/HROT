// see HrotLiquidStream.h
#include "HrotLiquidStream.h"

#include "Components/SceneComponent.h"
#include "Components/SplineMeshComponent.h"
#include "Engine/StaticMesh.h"
#include "Kismet/GameplayStatics.h"
#include "Materials/MaterialInstanceDynamic.h"
#include "Particles/ParticleSystem.h"
#include "Particles/ParticleSystemComponent.h"

DEFINE_LOG_CATEGORY_STATIC(LogHrotStream, Log, All);

namespace
{
	constexpr float NozzleRadiusCm = 3.f;    // the jet as it leaves a hose nozzle / a monitor
	constexpr float MaxRadiusCm = 150.f;     // HROT caps a stream's radius at about 1.5 m (DPS guide "Liquid stream")
	constexpr float CylinderHalfCm = 50.f;   // /Engine/BasicShapes/Cylinder: 100 cm tall (Z, centred), radius 50 cm
	const TCHAR* CylinderPath = TEXT("/Engine/BasicShapes/Cylinder.Cylinder");
	const TCHAR* MaterialPath = TEXT("/Game/Hrot/Fx/M_HrotLiquidStream.M_HrotLiquidStream");
	// U-71 (user 2026-12-30, fw-*: "the water stream is missing a splash particle effect where the stream hits the obstacle"): the steam is under Smoke/,
	// not Hit/ - the load failed silently and no puff was ever drawn
	const TCHAR* MistPath = TEXT("/Game/Realistic_Starter_VFX_Pack_Vol2/Particles/Smoke/P_Steam_A.P_Steam_A");
}

AHrotLiquidStream::AHrotLiquidStream()
{
	PrimaryActorTick.bCanEverTick = false;
	SetRootComponent(CreateDefaultSubobject<USceneComponent>(TEXT("Root")));
	RootComponent->SetMobility(EComponentMobility::Movable);
}

FVector AHrotLiquidStream::PointAt(float T) const
{
	return Origin + Velocity * T - FVector(0, 0, 0.5f * GravityCm * T * T);
}

void AHrotLiquidStream::SetArc(FVector OriginCm, FVector VelocityCmPerS, float FlightSeconds, float HalfAngleRad, float SplashRadiusCm, bool bSteam)
{
	Origin = OriginCm; Velocity = VelocityCmPerS; Flight = FMath::Max(FlightSeconds, 0.f);
	SetActorLocationAndRotation(Origin, FRotator::ZeroRotator);
	UStaticMesh* Cyl = LoadObject<UStaticMesh>(nullptr, CylinderPath);
	if (!Mi)
		if (UMaterialInterface* M = LoadObject<UMaterialInterface>(nullptr, MaterialPath)) Mi = UMaterialInstanceDynamic::Create(M, this);
		else UE_LOG(LogHrotStream, Warning, TEXT("stream: %s missing (run scripts/unreal/hrot_stream_assets.py)"), MaterialPath);
	while (Tube.Num() < Pieces && Cyl)
	{
		USplineMeshComponent* C = NewObject<USplineMeshComponent>(this);
		C->SetMobility(EComponentMobility::Movable);
		C->SetupAttachment(RootComponent);
		C->SetStaticMesh(Cyl);
		C->SetForwardAxis(ESplineMeshAxis::Z, false);
		C->SetBoundaryMin(-CylinderHalfCm, false); C->SetBoundaryMax(CylinderHalfCm, false);   // the whole cylinder along each piece
		C->SetCastShadow(false); C->SetCollisionEnabled(ECollisionEnabled::NoCollision);
		if (Mi) C->SetMaterial(0, Mi);
		C->RegisterComponent();
		Tube.Add(C);
	}
	const float Tan = FMath::Tan(FMath::Clamp(HalfAngleRad, 0.f, 0.6f));
	const float Dt = Flight / Pieces;
	float S = 0.f;   // arc length so far, cm
	auto Radius = [Tan](float Along) { return FMath::Min(NozzleRadiusCm + Along * Tan, MaxRadiusCm); };
	for (int32 I = 0; I < Tube.Num(); ++I)
	{
		const float T0 = Dt * I, T1 = Dt * (I + 1);
		const FVector P0 = PointAt(T0) - Origin, P1 = PointAt(T1) - Origin;
		const FVector D0 = (Velocity - FVector(0, 0, GravityCm * T0)) * Dt, D1 = (Velocity - FVector(0, 0, GravityCm * T1)) * Dt;
		const float R0 = Radius(S); S += (P1 - P0).Size(); const float R1 = Radius(S);
		USplineMeshComponent* C = Tube[I];
		C->SetStartAndEnd(P0, D0, P1, D1, false);
		C->SetStartScale(FVector2D(R0 / CylinderHalfCm), false); C->SetEndScale(FVector2D(R1 / CylinderHalfCm), false);
		C->UpdateMesh();
		C->SetVisibility(Flight > 0.f);
	}
	EndRadius = Radius(S);
	// where it lands: a mist (water on the ground / a wall) or steam (water on a fire)
	if (Puff) { Puff->DestroyComponent(); Puff = nullptr; }
	if (SplashRadiusCm > 0.f && Flight > 0.f)
		if (UParticleSystem* PS = LoadObject<UParticleSystem>(nullptr, MistPath))
		{
			const float K = FMath::Clamp(SplashRadiusCm / 100.f, 0.4f, 3.f) * (bSteam ? 1.5f : 1.f);
			Puff = UGameplayStatics::SpawnEmitterAttached(PS, RootComponent, NAME_None, PointAt(Flight) - Origin, FRotator::ZeroRotator, FVector(K),
				EAttachLocation::KeepRelativeOffset, false);
		}
	UE_LOG(LogHrotStream, Verbose, TEXT("stream: %.1f s, %.0f m long, end radius %.0f cm"), Flight, S / 100.f, EndRadius);
}
