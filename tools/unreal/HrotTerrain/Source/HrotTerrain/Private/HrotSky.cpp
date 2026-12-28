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
#include "Engine/StaticMesh.h"
#include "Engine/StaticMeshActor.h"
#include "Components/StaticMeshComponent.h"
#include "HAL/IConsoleManager.h"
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
	// U-64 (user 2026-12-28: "could we have some moon and celestial bodies at night? can we add some ambient light at night so it is never pitch
	// black where absolutely nothing can be seen?"): a moonless night was BLACK - the sky light re-lights the scene from the captured sky, which is
	// black once the sun is down, and the night exposure bias darkens what is left. ⇒ a night FLOOR (a soft overhead fill, no shadow, no
	// highlight: airglow / starlight, look only) and a STAR dome; the moon lights the scene as before when HROT puts it above the horizon
	const FName FillTag(TEXT("HrotNightFill"));
	const FName StarsTag(TEXT("HrotStars"));
	TAutoConsoleVariable<float> CVarNightFill(TEXT("hrot.sky.NightFill"), 0.6f, TEXT("U-64: the night floor light, lux (look only; 0 = off)"));
	TAutoConsoleVariable<float> CVarNightBias(TEXT("hrot.sky.NightBias"), -1.5f, TEXT("U-64: the auto-exposure bias at full night (day -0.6)"));
	TAutoConsoleVariable<float> CVarStars(TEXT("hrot.sky.Stars"), 10.f, TEXT("U-64: the stars' brightness at full night (0 = none)"));
	constexpr float CoverClear = -0.7f, CoverOvercast = 0.45f;
	// the default density (0.008, measured) under a closed deck renders it black: thinned as the cover closes, so an overcast reads grey
	constexpr float DensityClear = 0.008f, DensityOvercast = 0.0025f;
	// auto-exposure may not lift a dark scene past this - a LUMINANCE in this project (cd/m2, not EV: measured 2026-12-12, 1.5 darkened noon
	// by ~2 stops and a negative value did nothing); the histogram's own floor (0.03) turned a moonlit night into day
	constexpr float MinExposureLuminance = 0.15f;
	constexpr float DayExposureBias = -0.6f;   // the look's day bias (hrot_look.py step_sky); the night's is hrot.sky.NightBias (U-64: was -3, black)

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
		if (It->ActorHasTag(MoonTag)) Moon = *It; else if (!It->ActorHasTag(FillTag) && !Sun) Sun = *It;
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
	// U-64: the night floor - in as the sun's own light goes out (it fades from +2 to -3 deg), full from 4 deg down
	// (measured 2026-12-28: a floor that came in only by -10 left the twilight at -6 DARKER than the moonless night)
	const float Night = 1.f - Smooth(-4.f, 2.f, In.SunElevationDeg);
	ADirectionalLight* Fill = nullptr;
	for (TActorIterator<ADirectionalLight> It(World); It; ++It) if (It->ActorHasTag(FillTag)) Fill = *It;
	if (!Fill && Night > 0.f)
	{
		FActorSpawnParameters P; P.ObjectFlags |= RF_Transient;
		Fill = World->SpawnActor<ADirectionalLight>(ADirectionalLight::StaticClass(), FTransform::Identity, P);
		if (Fill)
		{
			Fill->Tags.Add(FillTag);
			UDirectionalLightComponent* L = Cast<UDirectionalLightComponent>(Fill->GetLightComponent());
			L->SetMobility(EComponentMobility::Movable);
			L->SetCastShadows(false); L->SetAtmosphereSunLight(false);
			L->SpecularScale = 0.f; L->VolumetricScatteringIntensity = 0.f;   // no glint on the sea, no shaft in the fog: it is not a body
			L->SetLightColor(FLinearColor(0.55f, 0.65f, 1.0f));
			Fill->SetActorRotation(LightRotation(EnuDirection(72.f, 150.f)));   // nearly overhead, a little tilt so walls are not flat
		}
	}
	if (Fill) Cast<UDirectionalLightComponent>(Fill->GetLightComponent())->SetIntensity(FMath::Max(0.f, CVarNightFill.GetValueOnGameThread()) * Night);

	// U-64: the stars - an additive dome (/Engine/EngineSky/SM_SkySphere, M_HrotStars by hrot_sky_assets.py), out by day, dimmed by the cloud cover
	const float StarsOn = FMath::Max(0.f, CVarStars.GetValueOnGameThread()) * (1.f - Smooth(-12.f, -6.f, In.SunElevationDeg)) * (1.f - 0.9f * Cover);
	AStaticMeshActor* Dome = nullptr;
	for (TActorIterator<AStaticMeshActor> It(World); It; ++It) if (It->ActorHasTag(StarsTag)) Dome = *It;
	if (!Dome && StarsOn > 0.f)
	{
		UStaticMesh* Sphere = LoadObject<UStaticMesh>(nullptr, TEXT("/Engine/EngineSky/SM_SkySphere.SM_SkySphere"));
		UMaterialInterface* M = LoadObject<UMaterialInterface>(nullptr, TEXT("/Game/Hrot/Sky/M_HrotStars.M_HrotStars"));
		if (Sphere && M)
		{
			FActorSpawnParameters P; P.ObjectFlags |= RF_Transient;
			Dome = World->SpawnActor<AStaticMeshActor>(AStaticMeshActor::StaticClass(), FTransform::Identity, P);
			if (Dome)
			{
				Dome->Tags.Add(StarsTag);
				UStaticMeshComponent* C = Dome->GetStaticMeshComponent();
				C->SetMobility(EComponentMobility::Movable);
				C->SetStaticMesh(Sphere);
				C->SetMaterial(0, UMaterialInstanceDynamic::Create(M, C));
				C->SetCastShadow(false); C->SetCollisionEnabled(ECollisionEnabled::NoCollision); C->bVisibleInRayTracing = false;
				C->SetTranslucentSortPriority(-100);
				const float R = FMath::Max(1.f, Sphere->GetBounds().SphereRadius);
				Dome->SetActorScale3D(FVector(1.0e7f / R));   // 100 km: beyond the 20 km archipelago, inside the infinite far plane
			}
		}
		else UE_LOG(LogHrotSky, Warning, TEXT("sky: no stars - %s missing (run scripts/unreal/hrot_sky_assets.py)"), Sphere ? TEXT("M_HrotStars") : TEXT("SM_SkySphere"));
	}
	if (Dome)
	{
		UStaticMeshComponent* C = Dome->GetStaticMeshComponent();
		C->SetVisibility(StarsOn > 0.f);
		if (UMaterialInstanceDynamic* Mi = Cast<UMaterialInstanceDynamic>(C->GetMaterial(0))) Mi->SetScalarParameterValue(TEXT("HrotStars"), StarsOn);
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
			It->Settings.AutoExposureBias = FMath::Lerp(DayExposureBias, CVarNightBias.GetValueOnGameThread(), 1.f - Smooth(-12.f, 0.f, In.SunElevationDeg));
		}

	float Vis = In.VisibilityM > 0.f ? In.VisibilityM : 0.f;
	if (In.FogTopM > 0.f && In.FogVisibilityM > 0.f) Vis = Vis > 0.f ? FMath::Min(Vis, In.FogVisibilityM) : In.FogVisibilityM;
	const float Density = Vis > 0.f ? FMath::Clamp(BaseFogDensity * BaseFogVisibilityM / Vis, BaseFogDensity, 0.08f) : BaseFogDensity;
	for (TActorIterator<AExponentialHeightFog> It(World); It; ++It)
		It->GetComponent()->SetFogDensity(Density);

	UE_LOG(LogHrotSky, Verbose, TEXT("sky: sun %.1f/%.1f deg, moon %.1f/%.1f (%.2f), cloud %.1f above / %.1f total, cut %.2f, fog %.4f"),
		In.SunElevationDeg, In.SunAzimuthDeg, In.MoonElevationDeg, In.MoonAzimuthDeg, In.MoonIllumination, In.CloudOctasAbove, In.CloudOctasTotal, Cut, Density);
}

// U-64: a sky without HROT - stills and tuning (the live client is driven by HROT's weather; a later weather row overrides this)
//   hrot.sky.Test <sun elevation> <moon elevation> <moon lit 0..1> [cloud octas] [sun azimuth] [moon azimuth]
static FAutoConsoleCommandWithWorldAndArgs GHrotSkyTest(TEXT("hrot.sky.Test"), TEXT("U-64: pose the sky: sunEl moonEl moonLit [octas] [sunAz] [moonAz]"),
	FConsoleCommandWithWorldAndArgsDelegate::CreateLambda([](const TArray<FString>& A, UWorld* World)
	{
		FHrotSkyIn In;
		auto F = [&A](int32 I, float D) { return A.IsValidIndex(I) ? FCString::Atof(*A[I]) : D; };
		In.SunElevationDeg = F(0, 40.f); In.MoonElevationDeg = F(1, -30.f); In.MoonIllumination = F(2, 0.f);
		In.CloudOctasTotal = In.CloudOctasAbove = F(3, 2.f); In.SunAzimuthDeg = F(4, 270.f); In.MoonAzimuthDeg = F(5, 120.f);
		In.CloudBaseM = 1500.f; In.VisibilityM = 20000.f;
		UHrotSky::Apply(World, In);
		UE_LOG(LogHrotSky, Display, TEXT("sky test: sun %.1f/%.1f, moon %.1f/%.1f lit %.2f, cloud %.1f/8, fill %.2f lux, bias %.2f, stars %.1f"),
			In.SunElevationDeg, In.SunAzimuthDeg, In.MoonElevationDeg, In.MoonAzimuthDeg, In.MoonIllumination, In.CloudOctasTotal,
			CVarNightFill.GetValueOnGameThread(), CVarNightBias.GetValueOnGameThread(), CVarStars.GetValueOnGameThread());
	}));
