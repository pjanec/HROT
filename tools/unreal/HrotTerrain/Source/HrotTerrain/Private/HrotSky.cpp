// see HrotSky.h
#include "HrotSky.h"

#include "Components/DirectionalLightComponent.h"
#include "Components/ExponentialHeightFogComponent.h"
#include "Components/SkyLightComponent.h"
#include "Components/VolumetricCloudComponent.h"
#include "Engine/DirectionalLight.h"
#include "Engine/ExponentialHeightFog.h"
#include "Engine/PostProcessVolume.h"
#include "Engine/SkyLight.h"
#include "Engine/World.h"
#include "EngineUtils.h"
#include "Materials/MaterialInstanceDynamic.h"

DEFINE_LOG_CATEGORY_STATIC(LogHrotSky, Log, All);

namespace
{
	// the look's balance (hrot_look.py step_sky set the sun at 9 lux and the sky light at 1): the sun a little lower and the sky light
	// stronger, so the shade keeps detail under auto-exposure (user 2026-12-12: "areas in sun are overburned and in shadow they are very dark")
	constexpr float SunLux = 6.5f;
	constexpr float MoonLux = 0.35f;
	// U-28 (2026-12-17): x4 - a foxhole's floor in the wall's shadow read as a pitch-black stamp (shade 16/255 vs sun 108/255, measured; a man's
	// shadow on grass as black); at x4 the shade keeps the soil's colour and detail and the sunlit ground is unchanged under auto-exposure
	// (user: "i am ok with dark shadow if it looks like a shadow, not like a pitch black hole")
	constexpr float SkyClear = 6.4f, SkyOvercastExtra = 3.2f;
	constexpr float BaseFogDensity = 0.0015f, BaseFogVisibilityM = 30000.f;
	const FName MoonTag(TEXT("HrotMoon"));
	constexpr float CoverClear = -0.7f, CoverOvercast = 0.45f;
	// the default density (0.008, measured) under a closed deck renders it black: thinned as the cover closes, so an overcast reads grey
	constexpr float DensityClear = 0.008f, DensityOvercast = 0.0025f;
	// auto-exposure may not lift a dark scene past this - a LUMINANCE in this project (cd/m2, not EV: measured 2026-12-12, 1.5 darkened noon
	// by ~2 stops and a negative value did nothing); the histogram's own floor (0.03) turned a moonlit night into day
	constexpr float MinExposureLuminance = 0.15f;
	constexpr float DayExposureBias = -0.6f, NightExposureBias = -3.0f;   // the look's day bias (hrot_look.py step_sky)

	float Smooth(float A, float B, float X) { const float T = FMath::Clamp((X - A) / (B - A), 0.f, 1.f); return T * T * (3.f - 2.f * T); }

	FRotator LightRotation(const FVector& Enu)   // HROT ENU -> Unreal (x, -y, z); a directional light points FROM the body
	{
		return (-FVector(Enu.X, -Enu.Y, Enu.Z)).Rotation();
	}
}

float UHrotSky::DirectCut(float CloudOctasAbove)
{
	const float C = FMath::Clamp(CloudOctasAbove / 8.f, 0.f, 1.f);
	return 1.f - 0.92f * FMath::Pow(C, 1.4f);
}

FVector UHrotSky::EnuDirection(float ElevationDeg, float AzimuthDeg)
{
	const float El = FMath::DegreesToRadians(ElevationDeg), Az = FMath::DegreesToRadians(AzimuthDeg);
	return FVector(FMath::Cos(El) * FMath::Sin(Az), FMath::Cos(El) * FMath::Cos(Az), FMath::Sin(El));
}

void UHrotSky::Apply(UObject* WorldContext, const FHrotSkyIn& In)
{
	UWorld* World = WorldContext ? WorldContext->GetWorld() : nullptr;
	if (!World) return;
	const float Cut = DirectCut(In.CloudOctasAbove);
	const float Cover = FMath::Clamp((In.CloudOctasTotal > 0 ? In.CloudOctasTotal : In.CloudOctasAbove) / 8.f, 0.f, 1.f);

	ADirectionalLight* Sun = nullptr; ADirectionalLight* Moon = nullptr;
	for (TActorIterator<ADirectionalLight> It(World); It; ++It)
		if (It->ActorHasTag(MoonTag)) Moon = *It; else if (!Sun) Sun = *It;
	if (Sun)
	{
		UDirectionalLightComponent* L = Cast<UDirectionalLightComponent>(Sun->GetLightComponent());
		Sun->SetActorRotation(LightRotation(EnuDirection(In.SunElevationDeg, In.SunAzimuthDeg)));
		// the atmosphere reddens and dims a low sun by itself; below the horizon it fades out over the last few degrees
		// the cloud layer SHADOWS the ground (a deck lit from above stays grey, not black): the intensity is cut only a little on top of it
		L->bCastCloudShadows = true; L->CloudShadowStrength = 1.f; L->CloudShadowOnAtmosphereStrength = 0.6f; L->CloudShadowOnSurfaceStrength = 1.f;
		L->SetIntensity(SunLux * FMath::Lerp(1.f, Cut, 0.35f) * Smooth(-3.f, 2.f, In.SunElevationDeg));
		L->MarkRenderStateDirty();
		L->SetAtmosphereSunLightIndex(0);
	}
	if (!Moon && In.MoonIllumination > 0.f && In.MoonElevationDeg > -3.f)
	{
		FActorSpawnParameters P; P.ObjectFlags |= RF_Transient;
		Moon = World->SpawnActor<ADirectionalLight>(ADirectionalLight::StaticClass(), FTransform::Identity, P);
		if (Moon)
		{
			Moon->Tags.Add(MoonTag);
			UDirectionalLightComponent* L = Cast<UDirectionalLightComponent>(Moon->GetLightComponent());
			L->SetMobility(EComponentMobility::Movable);
			L->SetAtmosphereSunLight(true); L->SetAtmosphereSunLightIndex(1);
			L->SetLightColor(FLinearColor(0.70f, 0.80f, 1.0f));
		}
	}
	if (Moon)
	{
		UDirectionalLightComponent* L = Cast<UDirectionalLightComponent>(Moon->GetLightComponent());
		Moon->SetActorRotation(LightRotation(EnuDirection(In.MoonElevationDeg, In.MoonAzimuthDeg)));
		// moonlight matters only once the sun is down
		L->SetIntensity(MoonLux * In.MoonIllumination * Cut * Smooth(-3.f, 2.f, In.MoonElevationDeg) * (1.f - Smooth(-6.f, 0.f, In.SunElevationDeg)));
	}
	for (TActorIterator<ASkyLight> It(World); It; ++It)   // the fill: an overcast sky lights the shade relatively more
		It->GetLightComponent()->SetIntensity(SkyClear + SkyOvercastExtra * Cover);

	for (TActorIterator<AActor> It(World); It; ++It)
		if (UVolumetricCloudComponent* C = It->FindComponentByClass<UVolumetricCloudComponent>())
		{
			if (In.CloudBaseM > 0.f) C->SetLayerBottomAltitude(FMath::Clamp(In.CloudBaseM / 1000.f, 0.3f, 8.f));
			if (UMaterialInterface* M = C->GetMaterial())
			{
				UMaterialInstanceDynamic* Mi = Cast<UMaterialInstanceDynamic>(M);
				TArray<FMaterialParameterInfo> Infos; TArray<FGuid> Ids;
				M->GetAllScalarParameterInfo(Infos, Ids);
				static bool bLogged = false;
				if (!bLogged)
				{
					bLogged = true;
					FString Names; for (const FMaterialParameterInfo& I : Infos) Names += I.Name.ToString() + TEXT(" ");
					UE_LOG(LogHrotSky, Display, TEXT("sky: cloud material %s, scalars: %s"), *M->GetName(), *Names);
				}
				for (const FMaterialParameterInfo& I : Infos)
					if (I.Name.ToString().Contains(TEXT("Density")))
					{
						if (!Mi) { Mi = UMaterialInstanceDynamic::Create(M, C); C->SetMaterial(Mi); }
						Mi->SetScalarParameterValue(I.Name, FMath::Lerp(DensityClear, DensityOvercast, Cover));
					}
					else if (I.Name.ToString().Contains(TEXT("Cover")))
					{
						if (!Mi) { Mi = UMaterialInstanceDynamic::Create(M, C); C->SetMaterial(Mi); }
						// m_SimpleVolumetricCloud's Cloud_GlobalCoverage is an OFFSET (the look's scattered sky = -0.2, measured): a few clouds .. a deck
						Mi->SetScalarParameterValue(I.Name, FMath::Lerp(CoverClear, CoverOvercast, Cover));
					}
			}
		}

	for (TActorIterator<APostProcessVolume> It(World); It; ++It)
		if (It->bUnbound)
		{
			It->Settings.bOverride_AutoExposureMinBrightness = true;
			It->Settings.AutoExposureMinBrightness = MinExposureLuminance;
			// night reads as night: auto-exposure would lift a moonlit scene to daylight, so the bias falls through twilight (sun 0 .. -12 deg)
			It->Settings.bOverride_AutoExposureBias = true;
			It->Settings.AutoExposureBias = FMath::Lerp(DayExposureBias, NightExposureBias, 1.f - Smooth(-12.f, 0.f, In.SunElevationDeg));
		}

	float Vis = In.VisibilityM > 0.f ? In.VisibilityM : 0.f;
	if (In.FogTopM > 0.f && In.FogVisibilityM > 0.f) Vis = Vis > 0.f ? FMath::Min(Vis, In.FogVisibilityM) : In.FogVisibilityM;
	const float Density = Vis > 0.f ? FMath::Clamp(BaseFogDensity * BaseFogVisibilityM / Vis, BaseFogDensity, 0.08f) : BaseFogDensity;
	for (TActorIterator<AExponentialHeightFog> It(World); It; ++It)
		It->GetComponent()->SetFogDensity(Density);

	UE_LOG(LogHrotSky, Verbose, TEXT("sky: sun %.1f/%.1f deg, moon %.1f/%.1f (%.2f), cloud %.1f above / %.1f total, cut %.2f, fog %.4f"),
		In.SunElevationDeg, In.SunAzimuthDeg, In.MoonElevationDeg, In.MoonAzimuthDeg, In.MoonIllumination, In.CloudOctasAbove, In.CloudOctasTotal, Cut, Density);
}
