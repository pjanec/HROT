// CE-11084 — see HrotDpsThermal.h
#include "HrotDpsThermal.h"
#include "HrotDpsNative.h"
#include "HrotDpsSubsystem.h"
#include "HrotDpsWorld.h"
#include "Engine/Engine.h"
#include "Engine/World.h"
#include "EngineUtils.h"
#include "Components/PrimitiveComponent.h"
#include "Components/StaticMeshComponent.h"
#include "Components/InstancedStaticMeshComponent.h"
#include "Components/SkinnedMeshComponent.h"
#include "Engine/SkinnedAsset.h"
#include "Engine/StaticMesh.h"
#include "Materials/MaterialInterface.h"
#include "Materials/MaterialInstanceDynamic.h"
#include "UObject/SoftObjectPath.h"
#include "HAL/IConsoleManager.h"
#include "HAL/PlatformTime.h"
#include "HrotVehicle.h"
#include "HrotPersonAnimInstance.h"
#include "GameFramework/PlayerController.h"
#include "Camera/PlayerCameraManager.h"

DEFINE_LOG_CATEGORY_STATIC(LogHrotThermal, Log, All);

namespace HrotThermalEnc { constexpr float TempBase = -30.f, TempStep = 0.5f; constexpr int32 UnitStencil0 = 32; }

namespace
{
	FString Str(const char* S) { return UTF8_TO_TCHAR(S); }
	int32 GThermalForce = 0;
	FAutoConsoleVariableRef CVarThermal(TEXT("hrot.thermal"), GThermalForce, TEXT("CE-11084: 1 = the thermal picture whatever the device says (a check); 0 = by the bound device's sensor"));
}

bool UHrotDpsThermal::IsGearName(const FString& Name)
{
	// the kits' own words for running gear (CitySample "SM_Wheel_Front_L_…", the packs' "tire" / "track" / French "roue" / "chenille");
	// "Tracker" and "Soundtrack" are not gear
	const FString N = Name.ToLower();
	if (N.Contains(TEXT("tracker")) || N.Contains(TEXT("soundtrack")) || N.Contains(TEXT("no_wheel")) || N.Contains(TEXT("nowheel"))) return false;   // CitySample's body is "SM_vehCar_vehicle02_No_Wheel"
	static const TCHAR* Words[] = { TEXT("wheel"), TEXT("tire"), TEXT("tyre"), TEXT("track"), TEXT("roue"), TEXT("pneu"), TEXT("chenille"), TEXT("roadwheel"), TEXT("sprocket"), TEXT("bogie") };
	for (const TCHAR* W : Words) if (N.Contains(W)) return true;
	return false;
}

bool UHrotDpsThermal::IsGearPart(const UPrimitiveComponent* P)
{
	// a whole part (its own mesh) - never one material slot of a bigger mesh: the stencil is per component, so a hull with a "track" slot stays the hull
	const UStaticMeshComponent* M = Cast<UStaticMeshComponent>(P);
	const UStaticMesh* SM = M ? M->GetStaticMesh() : nullptr;
	if (!SM) return false;
	if (IsGearName(SM->GetName())) return true;
	const int32 N = M->GetNumMaterials();
	if (N == 0) return false;
	for (int32 I = 0; I < N; ++I) { const UMaterialInterface* Mat = M->GetMaterial(I); if (!Mat || !IsGearName(Mat->GetName())) return false; }
	return true;   // every slot is a tyre / track material: the part is running gear
}

bool UHrotDpsThermal::IsSkinPart(const UPrimitiveComponent* P)
{
	// a figure's face: its own component (MergeBodyParts leaves a face with its own rig separate; a crowd figure keeps all its parts) - CitySample "Face"
	if (!Cast<USkinnedMeshComponent>(P)) return false;
	const FString N = P->GetName();
	return N.StartsWith(TEXT("Face")) || N.Equals(TEXT("Head"), ESearchCase::IgnoreCase);
}

uint8 UHrotDpsThermal::StencilOfTemp(float C)
{
	using namespace HrotThermalEnc;
	return uint8(FMath::Clamp(UnitStencil0 + FMath::RoundToInt((C - TempBase) / TempStep), UnitStencil0, 255));
}

bool UHrotDpsThermal::Forced() { return GThermalForce != 0; }

UHrotDpsThermal* UHrotDpsThermal::Get(const UObject* WorldContext)
{
	const UWorld* W = WorldContext ? WorldContext->GetWorld() : nullptr;
	return W ? W->GetSubsystem<UHrotDpsThermal>() : nullptr;
}

void UHrotDpsThermal::Connect()
{
	if (Subs.Num()) return;
	UHrotDpsSubsystem* Dps = GEngine ? GEngine->GetEngineSubsystem<UHrotDpsSubsystem>() : nullptr;
	if (!Dps || !Dps->IsRunning()) return;
	FHrotDpsClient& C = Dps->Client();
	// the thermal-only topics get a FRESH reader (U-18r): their TransientLocal history (the model, the types, the forcing - sent once) reaches THIS
	// world's handlers - measured live 2026-12-01: the terrain's second world never saw ThermalModel. Weather / Session / FireSpots are the
	// world's topics, refreshed by UHrotDpsWorld::Start (which reconnects us in the same frame)
	auto Sub = [this, &C](const TCHAR* Topic, TFunction<void(const FHrotDpsSample&)> Fn)
	{
		const FString T(Topic);
		if (T == TEXT("DPS_ThermalModel") || T == TEXT("DPS_ThermalType") || T == TEXT("DPS_ThermalForcing") || T == TEXT("DPS_HeatDrivers")) C.Refresh(T);
		Subs.Add({ Topic, C.Subscribe(Topic, MoveTemp(Fn)) });
	};

	Sub(TEXT("DPS_ThermalModel"), [this](const FHrotDpsSample& S)
	{
		if (!S.bValid) return;
		const auto& D = *static_cast<const SimNetGateway_Protocol_DdsPlayer_ThermalModel*>(S.Data);
		HrotThermal::FModel M;
		M.ModelVersion = Str(D.ModelVersion);
		M.bValid = M.ModelVersion == HrotThermal::ModelVersionId;
#define HROT_THERMAL_COPY(N) M.N = double(D.N);
		HROT_THERMAL_CONSTANTS(HROT_THERMAL_COPY)
#undef HROT_THERMAL_COPY
		M.Extensions = D.Extensions;
		for (uint32 I = 0; I < D.Classes._length; ++I)
		{
			const auto& X = D.Classes._buffer[I];
			M.Classes.Add({ int32(X.Id), Str(X.Name), X.Absorption, X.InertiaHours, X.Emissivity, X.Pin });
		}
		for (uint32 I = 0; I < D.Materials._length; ++I) M.Materials.Add(Str(D.Materials._buffer[I].Name), D.Materials._buffer[I].ClassId);
		for (uint32 I = 0; I < D.Surfaces._length; ++I) M.Surfaces.Add(Str(D.Surfaces._buffer[I].Name), D.Surfaces._buffer[I].ClassId);
		UE_LOG(LogHrotThermal, Display, TEXT("thermal model '%s' (%s): %d classes, %d materials, %d surfaces"), *M.ModelVersion, M.bValid ? TEXT("ours") : TEXT("UNKNOWN - no thermal"),
			M.Classes.Num(), M.Materials.Num(), M.Surfaces.Num());
		Model = MoveTemp(M);
	});
	Sub(TEXT("DPS_ThermalType"), [this](const FHrotDpsSample& S)
	{
		if (!S.bValid) return;
		const auto& D = *static_cast<const SimNetGateway_Protocol_DdsPlayer_ThermalType*>(S.Data);
		HrotThermal::FType T; T.bHasPowerPlant = D.HasPowerPlant; T.IdleHeat = D.IdleHeat; T.RunningHeat = D.RunningHeat; T.WarmRatePerSecond = D.WarmRatePerSecond;
		T.CoolRatePerSecond = D.CoolRatePerSecond; T.ReferenceSpeed = D.ReferenceSpeed; T.HotEnd = uint8(D.HotEnd); T.PowerClass = uint8(D.PowerClass);
		Types.Add(D.TypeId, T);
	});
	Sub(TEXT("DPS_ThermalForcing"), [this](const FHrotDpsSample& S)
	{
		const auto& D = *static_cast<const SimNetGateway_Protocol_DdsPlayer_ThermalForcing*>(S.Data);
		if (!S.bValid) { if (!S.bAlive) Forcing.Remove(D.Id); return; }
		HrotThermal::FForcing F; F.DayNumber = D.DayNumber; F.MeanWm2 = D.MeanWm2; F.AmpWm2 = D.AmpWm2; F.PeakSolarHour = D.PeakSolarHour; F.SolarOffsetHours = D.SolarOffsetHours; F.DniWm2 = D.DniWm2;
		Forcing.Add(D.Id, F);
	});
	Sub(TEXT("DPS_HeatDrivers"), [this](const FHrotDpsSample& S)
	{
		const auto& D = *static_cast<const SimNetGateway_Protocol_DdsPlayer_HeatDrivers*>(S.Data);
		if (!S.bValid) { if (!S.bAlive) Drivers.Remove(D.EntityId); return; }
		HrotThermal::FDrivers R; R.SourceState = uint8(D.SourceState); R.Since = D.Since; R.MotionSince = D.MotionSince; R.DiedAt = D.DiedAt;
		const SimNetGateway_Protocol_DdsPlayer_HeatMount* Ms[4] = { &D.Mount0, &D.Mount1, &D.Mount2, &D.Mount3 };
		for (int32 K = 0; K < 4; ++K) { R.Mount[K].HeatAtLastShot = Ms[K]->HeatAtLastShot; R.Mount[K].LastShotAt = Ms[K]->LastShotAt; R.Mount[K].CoolPerSecond = Ms[K]->CoolPerSecond; }
		Drivers.Add(D.EntityId, R);
	});
	Sub(TEXT("DPS_Weather"), [this](const FHrotDpsSample& S)
	{
		const auto& D = *static_cast<const SimNetGateway_Protocol_DdsPlayer_Weather*>(S.Data);
		if (!S.bValid) { if (!S.bAlive) Areas.Remove(D.Id); return; }
		FArea& A = Areas.FindOrAdd(D.Id);
		A.bGlobal = D.Outline._length < 3;
		HrotThermal::FWeather& W = A.W;
		W.AirTemperatureC = D.AirTemperatureC; W.SunElevationDeg = D.SunElevationDeg; W.SunAzimuthDeg = D.SunAzimuthDeg; W.CloudOctasTotal = D.CloudOctasTotal;
		W.CloudOctasAbove = D.CloudOctasAbove; W.DiurnalPhase = D.DiurnalPhase; W.ThermalWindSpeedMps = D.ThermalWindSpeedMps; W.WindSpeedMps = D.WindSpeedMps;
		W.PrecipitationMmPerHour = D.PrecipitationMmPerHour; W.Precipitation = uint8(D.Precipitation);
	});
	Sub(TEXT("DPS_Session"), [this](const FHrotDpsSample& S)
	{
		if (!S.bValid) return;
		const int64 T = static_cast<const SimNetGateway_Protocol_DdsPlayer_Session*>(S.Data)->ScenarioStartUtcTicks;
		if (T != StartTicks) UE_LOG(LogHrotThermal, Display, TEXT("scenario UTC anchor %lld ticks"), T);
		StartTicks = T;
	});
	Sub(TEXT("DPS_FireSpots"), [this](const FHrotDpsSample& S)
	{
		const auto& D = *static_cast<const SimNetGateway_Protocol_DdsPlayer_FireSpots*>(S.Data);
		if (!S.bValid || !S.bAlive) { Fires.Remove(D.EntityId); return; }
		TArray<HrotThermal::FFireSpot>& L = Fires.FindOrAdd(D.EntityId);
		L.Reset();
		for (uint32 I = 0; I < D.Spots._length; ++I) L.Add({ D.Spots._buffer[I].Since, D.Spots._buffer[I].Seconds, D.Spots._buffer[I].Intensity });
	});
}

void UHrotDpsThermal::Deinitialize()
{
	Untag();
	if (GEngine)
		if (UHrotDpsSubsystem* Dps = GEngine->GetEngineSubsystem<UHrotDpsSubsystem>())
			for (const TPair<FString, int32>& S : Subs) Dps->Client().Unsubscribe(S.Key, S.Value);
	Subs.Reset();
	Super::Deinitialize();
}

FString UHrotDpsThermal::Missing() const
{
	if (Model.ModelVersion.IsEmpty()) return TEXT("no ThermalModel from HROT");
	if (!Model.bValid) return FString::Printf(TEXT("model '%s' is not ours (%s)"), *Model.ModelVersion, HrotThermal::ModelVersionId);
	if (StartTicks == 0) return TEXT("no scenario UTC anchor (Session.ScenarioStartUtcTicks 0)");
	if (Areas.Num() == 0) return TEXT("no Weather");
	if (Forcing.Num() == 0) return TEXT("no ThermalForcing");
	return FString();
}

UMaterialInstanceDynamic* UHrotDpsThermal::Want(bool bWant)
{
	Connect();
	const bool bCan = Missing().IsEmpty();
	if (bWant && !bCan && !bLoggedMissing) { bLoggedMissing = true; UE_LOG(LogHrotThermal, Warning, TEXT("no thermal picture: %s"), *Missing()); }
	const bool bNow = bWant && bCan;
	if (bNow == bOn) return bOn ? Mid.Get() : nullptr;
	bOn = bNow;
	IConsoleVariable* CD = IConsoleManager::Get().FindConsoleVariable(TEXT("r.CustomDepth"));
	if (bOn)
	{
		bLoggedMissing = false;
		if (!Mid)
			if (UMaterialInterface* M = Cast<UMaterialInterface>(FSoftObjectPath(TEXT("/Game/Hrot/Fx/Thermal/M_HrotThermal.M_HrotThermal")).TryLoad()))
				Mid = UMaterialInstanceDynamic::Create(M, this);
		if (!Mid) { UE_LOG(LogHrotThermal, Warning, TEXT("no M_HrotThermal - run scripts/unreal/hrot_thermal_material.py")); bOn = false; return nullptr; }
		if (CD) { SavedCustomDepth = CD->GetInt(); if (SavedCustomDepth != 3) CD->Set(3, ECVF_SetByCode); }   // custom depth WITH stencil, only while thermal is on
		TagStatic();
		Update();
		UE_LOG(LogHrotThermal, Display, TEXT("thermal picture on: %s"), *Describe());
	}
	else
	{
		Untag();
		if (CD && SavedCustomDepth >= 0 && SavedCustomDepth != 3) CD->Set(SavedCustomDepth, ECVF_SetByCode);
		UE_LOG(LogHrotThermal, Display, TEXT("thermal picture off"));
	}
	return bOn ? Mid.Get() : nullptr;
}

void UHrotDpsThermal::TagStatic()
{
	if (bTagged) return;
	bTagged = true;
	int32 N[4] = {};
	const int32 Road = Model.ClassOfSurface(TEXT("road")), Water = Model.ClassOfSurface(TEXT("water")), Forest = Model.ClassOfSurface(TEXT("forest")), Building = Model.ClassOfMaterial(TEXT("concrete"));
	for (TObjectIterator<UStaticMeshComponent> It; It; ++It)
	{
		UStaticMeshComponent* C = *It;
		if (!C || C->GetWorld() != GetWorld() || !C->GetStaticMesh()) continue;
		const FString P = C->GetStaticMesh()->GetPathName();
		int32 Class = -1, Kind = -1;
		if (P.Contains(TEXT("/Hrot/Buildings/"))) { Class = Building; Kind = 0; }
		else if (P.Contains(TEXT("/Hrot/Water/"))) { Class = Water; Kind = 1; }
		else if (P.Contains(TEXT("/Hrot/Roads/")) || P.Contains(TEXT("/Hrot/Bridges/"))) { Class = Road; Kind = 2; }
		else if (C->IsA<UInstancedStaticMeshComponent>() && P.Contains(TEXT("Tree"), ESearchCase::IgnoreCase)) { Class = Forest; Kind = 3; }
		if (Class < 0) continue;
		C->SetRenderCustomDepth(true); C->SetCustomDepthStencilValue(1 + Class);
		Tagged.Add(C, uint8(1 + Class)); ++N[Kind];
	}
	UE_LOG(LogHrotThermal, Display, TEXT("tagged %d building, %d water, %d road / bridge, %d tree meshes (the landscape untagged = 'open')"), N[0], N[1], N[2], N[3]);
}

void UHrotDpsThermal::Untag()
{
	for (const TPair<TWeakObjectPtr<UPrimitiveComponent>, uint8>& T : Tagged)
		if (UPrimitiveComponent* C = T.Key.Get()) { C->SetRenderCustomDepth(false); C->SetCustomDepthStencilValue(0); }
	Tagged.Reset();
	bTagged = false;
}

void UHrotDpsThermal::TagUnits()
{
	UHrotDpsWorld* W = UHrotDpsWorld::Get(this);
	if (!W) return;
	const double Now = W->SimNow();
	UnitC.Reset(); HotBoxes.Reset(); BarrelParts = GearParts = SkinParts = 0;
	static const TArray<HrotThermal::FFireSpot> NoFire;
	for (int32 Id : W->EntityIds())
	{
		AActor* A = W->ActorOf(Id);
		if (!A) continue;
		int64 Type = 0; FVector3d V = FVector3d::ZeroVector; bool bBurning = false;
		if (!W->ThermalFacts(Id, Type, V, bBurning)) continue;
		float C = Scene.AirC;   // a unit with no ThermalType: the air
		float BarrelC = C, HotC = C, GearC = C, SkinC = C;
		const HrotThermal::FType* T = Types.Find(Type);
		const HrotThermal::FDrivers* D = Drivers.Find(Id);
		if (T)
		{
			const HrotThermal::FDrivers NoDrivers;
			const TArray<HrotThermal::FFireSpot>* F = Fires.Find(Id);
			const HrotThermal::FUnitC U = HrotThermal::Unit(Model, *T, D ? *D : NoDrivers, float(FVector2d(V.X, V.Y).Size()), Now, F ? *F : NoFire, Scene);
			UnitC.Add(Id, U);
			C = U.Body; BarrelC = U.Barrel; HotC = U.HotEnd;
			// gateway T-090: the parts model v1 carries beyond body / hot end / barrel, each only when its bit is set (else a wheel reads as its hull, a face as its clothing)
			GearC = (Model.Extensions & HrotThermal::ExtRunningGear) ? U.Gear : U.Body;
			SkinC = (Model.Extensions & HrotThermal::ExtExposedSkin) ? U.Skin : U.Body;
		}
		else GearC = SkinC = C;
		if (bBurning) C = BarrelC = HotC = GearC = SkinC = float(Model.FireC);
		const uint8 St = StencilOfTemp(C), StBarrel = StencilOfTemp(BarrelC), StGear = StencilOfTemp(GearC), StSkin = StencilOfTemp(SkinC);
		// the barrel (HROT: BarrelHeat x 120 K above the body): a vehicle kit's gun parts (under its Gun), a man's weapon in the hand
		const AHrotVehicle* Veh = Cast<AHrotVehicle>(A);
		const USceneComponent* GunRoot = Veh ? Veh->Gun.Get() : nullptr;
		const UHrotPersonState* Person = A->FindComponentByClass<UHrotPersonState>();
		const UMeshComponent* Weapon = Person ? Person->GetWeaponComponent() : nullptr;
		TArray<UPrimitiveComponent*> Prims; A->GetComponents(Prims, true);
		bool bFaceTagged = false;
		TArray<AActor*> Att; A->GetAttachedActors(Att, true, true);
		for (AActor* X : Att) { TArray<UPrimitiveComponent*> More; X->GetComponents(More, true); Prims.Append(More); }
		if (Person && !bLoggedFigure)   // once: what a figure is made of (the face as its own part, or merged into the body)
		{
			bLoggedFigure = true; FString L;
			for (UPrimitiveComponent* P : Prims) if (const USkinnedMeshComponent* K = Cast<USkinnedMeshComponent>(P))
				L += FString::Printf(TEXT(" %s(%s%s)"), *K->GetName(), K->GetSkinnedAsset() ? *K->GetSkinnedAsset()->GetName() : TEXT("-"), K->IsVisible() ? TEXT("") : TEXT(" hidden"));
			UE_LOG(LogHrotThermal, Display, TEXT("figure %d skinned parts:%s"), Id, *L);
		}
		for (UPrimitiveComponent* P : Prims)
		{
			if (!P || !P->IsVisible()) continue;
			const bool bBarrel = (Weapon && P == Weapon) || (GunRoot && P->IsAttachedTo(GunRoot));
			// running gear: a vehicle's wheel / track part (HROT: wheels, struts, skids at GearC); exposed skin: a figure's face (HROT: the head at SkinC) -
			// a helmet / hood in front of it wins by depth, so only what the outfit leaves bare reads warm
			const bool bGear = !bBarrel && Veh && IsGearPart(P);
			const bool bSkin = !bBarrel && Person && IsSkinPart(P);
			const uint8 S = bBarrel ? StBarrel : bGear ? StGear : bSkin ? StSkin : St;
			if (bBarrel) ++BarrelParts;
			if (bGear) ++GearParts;
			if (bSkin) { ++SkinParts; bFaceTagged = true; }
			uint8* Was = Tagged.Find(P);
			if (Was && *Was == S) continue;
			if (!Was) P->SetRenderCustomDepth(true);
			P->SetCustomDepthStencilValue(S);
			Tagged.Add(P, S);
		}
		// exposed skin on a MERGED figure (a soldier: MergeBodyParts folds the face into one mesh - measured live 2026-12-03, "Base"): a box over the face in
		// front of the head bone, below the helmet line, that repaints only this figure's body pixels; a crowd figure's own Face part is tagged above
		if (Person && SkinC > C + 0.25f && !bFaceTagged)
			for (UPrimitiveComponent* P : Prims)
			{
				const USkinnedMeshComponent* K = Cast<USkinnedMeshComponent>(P);
				if (!K || !K->IsVisible() || K->GetBoneIndex(TEXT("head")) == INDEX_NONE) continue;
				const FVector Head = K->GetBoneLocation(TEXT("head"));
				const FQuat Q = FRotator(0.0, A->GetActorRotation().Yaw, 0.0).Quaternion();
				FHotBox B;
				B.Axis[0] = Q.GetAxisX(); B.Axis[1] = Q.GetAxisY(); B.Axis[2] = Q.GetAxisZ();
				B.Centre = Head + B.Axis[0] * FaceBox.X + B.Axis[2] * FaceBox.Z;   // in front of the head bone, up toward the brow
				B.Half[0] = FaceHalf.X; B.Half[1] = FaceHalf.Y; B.Half[2] = FaceHalf.Z;
				B.C = SkinC; B.Stencil = St;
				HotBoxes.Add(B); ++SkinParts;
				break;
			}
		// the hot end (HROT: a slab over the hull's front / rear third, SourceHeat x 60 K above the hull): the hull's parts only (not the turret, not the gun)
		if (Veh && T && T->bHasPowerPlant && (T->HotEnd == 1 || T->HotEnd == 2) && HotC > C + 0.25f)
		{
			const USceneComponent* TurretRoot = Veh->Turret.Get();
			const FTransform ActorT = A->GetActorTransform();
			FBox Local(ForceInit);
			for (UPrimitiveComponent* P : Prims)
				if (P && P->IsVisible() && P->GetOwner() == A && !(GunRoot && P->IsAttachedTo(GunRoot)) && !(TurretRoot && P->IsAttachedTo(TurretRoot)) && !IsGearPart(P))
					Local += P->CalcBounds(P->GetComponentTransform().GetRelativeTransform(ActorT)).GetBox();
			if (Local.IsValid)
			{
				const double L = Local.Max.X - Local.Min.X;
				const double X0 = T->HotEnd == 1 ? Local.Max.X - L / 3.0 : Local.Min.X, X1 = T->HotEnd == 1 ? Local.Max.X : Local.Min.X + L / 3.0;   // HotEnd: 1 front, 2 rear
				FHotBox B;
				B.Centre = ActorT.TransformPosition(FVector((X0 + X1) * 0.5, Local.GetCenter().Y, Local.GetCenter().Z));
				const FQuat Q = ActorT.GetRotation();
				B.Axis[0] = Q.GetAxisX(); B.Axis[1] = Q.GetAxisY(); B.Axis[2] = Q.GetAxisZ();
				const FVector Sc = ActorT.GetScale3D().GetAbs();
				B.Half[0] = (X1 - X0) * 0.5 * Sc.X * 1.03; B.Half[1] = Local.GetExtent().Y * Sc.Y * 1.03; B.Half[2] = Local.GetExtent().Z * Sc.Z * 1.03;
				B.C = HotC; B.Stencil = St;   // only the hull's own pixels take it (a wheel or the gun inside the slab keeps its own)
				HotBoxes.Add(B);
			}
		}
	}
}

void UHrotDpsThermal::Update()
{
	UHrotDpsWorld* W = UHrotDpsWorld::Get(this);
	if (!W || !Mid) return;
	// the camera's weather area (DD-028): the global row (a regional pick by the camera is the world's FHrotWeatherPick - first cut: the global one)
	const FArea* Area = nullptr; int32 AreaId = 0;
	for (const TPair<int32, FArea>& It : Areas) if (It.Value.bGlobal || !Area) { Area = &It.Value; AreaId = It.Key; if (It.Value.bGlobal) break; }
	const HrotThermal::FForcing* F = Forcing.Find(AreaId);
	if (!F) for (const TPair<int32, HrotThermal::FForcing>& It : Forcing) { F = &It.Value; break; }
	if (!Area || !F) return;
	const double Now = W->SimNow();
	Scene = HrotThermal::Classes(Model, Area->W, *F, StartTicks, Now);
	TagUnits();
	auto Vec = [this](const TCHAR* Prefix, const float* Arr)
	{
		for (int32 K = 0; K < 4; ++K)
			Mid->SetVectorParameterValue(FName(*FString::Printf(TEXT("%s%d"), Prefix, K)),
				FLinearColor(Arr[FMath::Min(4 * K, HrotThermal::ClassCount - 1)], Arr[FMath::Min(4 * K + 1, HrotThermal::ClassCount - 1)], Arr[FMath::Min(4 * K + 2, HrotThermal::ClassCount - 1)], Arr[FMath::Min(4 * K + 3, HrotThermal::ClassCount - 1)]));
	};
	Vec(TEXT("Flat"), Scene.FlatC); Vec(TEXT("Gain"), Scene.SunGainC); Vec(TEXT("Eps"), Scene.Emissivity);
	const FVector3f S = Area->W.SunDirectionEnu();
	Mid->SetVectorParameterValue(TEXT("Sun"), FLinearColor(S.X, -S.Y, S.Z, Scene.SinEl));   // ENU -> Unreal (x, -y, z)
	// our gain (R-146): the window from the sky-ish cold to well above the air; the landscape's class is HROT's "open" surface
	const float Lo = Scene.AirC - 15.f, Hi = Scene.AirC + 25.f;
	Mid->SetVectorParameterValue(TEXT("Sky"), FLinearColor(Scene.SkyC, Lo, Hi, float(Model.ClassOfSurface(TEXT("open")))));
	// the hot ends: the 16 nearest the camera, camera-relative (the shader's world position is camera-relative)
	FVector Cam = FVector::ZeroVector;
	if (APlayerController* PC = GetWorld()->GetFirstPlayerController(); PC && PC->PlayerCameraManager) Cam = PC->PlayerCameraManager->GetCameraLocation();
	for (FHotBox& B : HotBoxes) B.Dist = FVector::DistSquared(B.Centre, Cam);
	HotBoxes.Sort([](const FHotBox& X, const FHotBox& Y) { return X.Dist < Y.Dist; });
	for (int32 I = 0; I < 16; ++I)
	{
		const bool bHas = HotBoxes.IsValidIndex(I);
		const FHotBox* B = bHas ? &HotBoxes[I] : nullptr;
		const FVector C = bHas ? B->Centre - Cam : FVector::ZeroVector;
		Mid->SetVectorParameterValue(FName(*FString::Printf(TEXT("Hb%d"), 4 * I)), FLinearColor(float(C.X), float(C.Y), float(C.Z), bHas ? B->C : -2000.f));
		for (int32 K = 0; K < 3; ++K)
		{
			const FVector Ax = bHas ? B->Axis[K] / FMath::Max(1.0, B->Half[K]) : FVector::ZeroVector;
			Mid->SetVectorParameterValue(FName(*FString::Printf(TEXT("Hb%d"), 4 * I + 1 + K)), FLinearColor(float(Ax.X), float(Ax.Y), float(Ax.Z), K == 0 && bHas ? float(B->Stencil) : 0.f));   // axis 0's w: the hull stencil the box repaints
		}
	}
	Mid->SetVectorParameterValue(TEXT("Enc"), FLinearColor(HrotThermalEnc::TempBase, HrotThermalEnc::TempStep, float(HrotThermalEnc::UnitStencil0), 0.f));
	if (FPlatformTime::Seconds() - LastLog > 10.0) { LastLog = FPlatformTime::Seconds(); UE_LOG(LogHrotThermal, Display, TEXT("%s"), *Describe()); }
}

FString UHrotDpsThermal::Describe() const
{
	FString U;
	int32 K = 0;
	for (const TPair<int32, HrotThermal::FUnitC>& It : UnitC) if (K++ < 8) U += FString::Printf(TEXT(" %d %.1f/%.1f/%.1f/%.1f/%.1f"), It.Key, It.Value.Body, It.Value.HotEnd, It.Value.Barrel, It.Value.Gear, It.Value.Skin);   // body/hot end/barrel/gear/skin
	return FString::Printf(TEXT("thermal %s: air %.1f sky %.1f open %.1f road %.1f water %.1f hull %.1f; %d units (%d with a type), %d hot ends, %d barrel parts, %d gear parts, %d skin parts (extensions %u):%s"), bOn ? TEXT("on") : TEXT("off"),
		Scene.AirC, Scene.SkyC, Scene.ApparentC[9], Scene.ApparentC[0], Scene.ApparentC[11], Scene.HullC(), UnitC.Num(), Types.Num(), HotBoxes.Num(), BarrelParts, GearParts, SkinParts, Model.Extensions, *U);
}

void UHrotDpsThermal::Tick(float)
{
	if (Subs.Num() == 0) Connect();
	if (bOn) Update();
}
