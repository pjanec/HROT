// The visible sky from HROT's weather (DPS Weather, the global row): the sun and the moon where HROT puts them, the direct light cut by the
// cloud above, the sky light filling the shade, the cloud layer's cover and base, the haze from the visibility. 2026-12-12 (user: "do we support
// the time of day through the gateway which would move the sun ... and overcast and cloudy reducing the sun intensity?").
// ONE place both callers use: the live client (UHrotDpsWorld::OnWeather) and the look tools (a still at a given hour, by Python).
#pragma once

#include "CoreMinimal.h"
#include "Kismet/BlueprintFunctionLibrary.h"
#include "HrotSky.generated.h"

USTRUCT(BlueprintType)
struct HROTTERRAIN_API FHrotSkyIn
{
	GENERATED_BODY()
	/** degrees; azimuth clockwise from north (HROT / DPS Weather) */
	UPROPERTY(BlueprintReadWrite, Category = "HROT|Sky") float SunElevationDeg = 40.f;
	UPROPERTY(BlueprintReadWrite, Category = "HROT|Sky") float SunAzimuthDeg = 200.f;
	UPROPERTY(BlueprintReadWrite, Category = "HROT|Sky") float MoonElevationDeg = -30.f;
	UPROPERTY(BlueprintReadWrite, Category = "HROT|Sky") float MoonAzimuthDeg = 0.f;
	/** 0 new moon .. 1 full */
	UPROPERTY(BlueprintReadWrite, Category = "HROT|Sky") float MoonIllumination = 0.f;
	/** octas 0..8: the whole sky, and the part above the viewer (what cuts the direct light) */
	UPROPERTY(BlueprintReadWrite, Category = "HROT|Sky") float CloudOctasTotal = 0.f;
	UPROPERTY(BlueprintReadWrite, Category = "HROT|Sky") float CloudOctasAbove = 0.f;
	/** metres above the ground; 0 = not given */
	UPROPERTY(BlueprintReadWrite, Category = "HROT|Sky") float CloudBaseM = 0.f;
	/** metres; 0 = not given */
	UPROPERTY(BlueprintReadWrite, Category = "HROT|Sky") float VisibilityM = 0.f;
	UPROPERTY(BlueprintReadWrite, Category = "HROT|Sky") float FogTopM = 0.f;
	UPROPERTY(BlueprintReadWrite, Category = "HROT|Sky") float FogVisibilityM = 0.f;
};

UCLASS()
class HROTTERRAIN_API UHrotSky : public UBlueprintFunctionLibrary
{
	GENERATED_BODY()
public:
	/** poses the level's sun, sky light, clouds and fog by the weather; spawns a moon light once (transient). Cheap: call on every change. */
	UFUNCTION(BlueprintCallable, Category = "HROT|Sky", meta = (WorldContext = "WorldContext"))
	static void Apply(UObject* WorldContext, const FHrotSkyIn& In);

	/** the direct-light factor of the cloud above: 1 clear .. ~0.08 overcast (shared with the rails) */
	static float DirectCut(float CloudOctasAbove);
	/** HROT ENU (x east, y north, z up) of a body at elevation / azimuth (clockwise from north) */
	static FVector EnuDirection(float ElevationDeg, float AzimuthDeg);
};
