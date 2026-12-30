// U-66 (CE-11139, gateway DD-050): a hose's WATER stream drawn as HROT traced it - one ballistic arc, P(t) = Origin + Velocity t - 1/2 g t^2,
// t in [0, FlightSeconds], never further (HROT already stopped it at the ground, the wall or the sill). A tube of bent cylinders through the arc,
// widening by tan(HalfAngle) per metre (a rod: capped at 1.5 m like HROT's), foam running along it (M_HrotLiquidStream, hrot_stream_assets.py),
// and a mist / steam puff where it lands. Look only. The FLAME stream is the flamethrower's own look (HrotFire.h), aimed at the same landing.
#pragma once

#include "CoreMinimal.h"
#include "GameFramework/Actor.h"
#include "HrotLiquidStream.generated.h"

class USplineMeshComponent;
class UParticleSystemComponent;
class UMaterialInstanceDynamic;

UCLASS()
class HROTTERRAIN_API AHrotLiquidStream : public AActor
{
	GENERATED_BODY()

public:
	AHrotLiquidStream();

	static constexpr int32 Pieces = 20;
	static constexpr float GravityCm = 981.f;

	/** the arc in Unreal space (cm, cm/s); SplashRadiusCm > 0 puts a puff at the end (bSteam: water on a fire) */
	UFUNCTION(BlueprintCallable, Category = "HROT|Stream")
	void SetArc(FVector OriginCm, FVector VelocityCmPerS, float FlightSeconds, float HalfAngleRad, float SplashRadiusCm, bool bSteam);
	/** the arc's point at t seconds (a test reads it) */
	UFUNCTION(BlueprintCallable, Category = "HROT|Stream")
	FVector PointAt(float T) const;
	/** the drawn tube's radius at the end, cm */
	UFUNCTION(BlueprintCallable, Category = "HROT|Stream")
	float EndRadiusCm() const { return EndRadius; }

private:
	UPROPERTY(Transient) TArray<TObjectPtr<USplineMeshComponent>> Tube;
	UPROPERTY(Transient) TObjectPtr<UParticleSystemComponent> Puff;
	UPROPERTY(Transient) TObjectPtr<UMaterialInstanceDynamic> Mi;
	FVector Origin = FVector::ZeroVector, Velocity = FVector::ZeroVector;
	float Flight = 0.f, EndRadius = 0.f;
};
