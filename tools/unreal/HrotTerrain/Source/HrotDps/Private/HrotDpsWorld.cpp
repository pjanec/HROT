// CE-4651 (U-18b) — see HrotDpsWorld.h
#include "HrotDpsWorld.h"
#include "ProfilingDebugging/CsvProfiler.h"
#include "HrotDpsStation.h"
#include "HrotDpsThermal.h"
#include "HrotDpsTargets.h"
#include "HrotDpsHitMarks.h"
#include "HrotDpsTrafficKit.h"
#include "HrotDpsDrone.h"
#include "HrotDpsNative.h"
#include "HrotDpsSubsystem.h"
#include "HrotVehicle.h"
#include "HrotShotRenderer.h"
#include "HrotSoundscape.h"
#include "Components/AudioComponent.h"
#include "HrotVoicePlayer.h"
#include "HrotSoundLog.h"
#include "HrotAmbience.h"
#include "HrotDpsCameraPawn.h"
#include "HrotExplosionFx.h"
#include "HrotMissile.h"
#include "HrotLiquidStream.h"
#include "HrotBuildingDamage.h"
#include "HrotGroundChange.h"
#include "CompGeom/PolygonTriangulation.h"
#include "HrotFelledTrees.h"
#include "LandscapeProxy.h"
#include "HrotSky.h"
#include "NiagaraComponent.h"
#include "NiagaraFunctionLibrary.h"
#include "NiagaraDataInterfaceArrayFunctionLibrary.h"
#include "HrotFire.h"
#include "HrotAnimal.h"
#include "HrotRiding.h"
#include "HrotPeopleLod.h"
#include "HrotLadder.h"
#include "HrotWeaponFx.h"
#include "HrotWaves.h"
#include "Kismet/KismetMaterialLibrary.h"
#include "Materials/MaterialParameterCollection.h"
#include "Engine/DecalActor.h"
#include "ProceduralMeshComponent.h"
#include "Algo/Reverse.h"
#include "Materials/MaterialInstanceDynamic.h"
#include "Components/DecalComponent.h"
#include "Components/ChildActorComponent.h"
#include "Engine/StaticMesh.h"
#include "Engine/BlueprintGeneratedClass.h"
#include "Engine/InheritableComponentHandler.h"
#include "Engine/SimpleConstructionScript.h"
#include "Engine/SCS_Node.h"
#include "Components/SkinnedMeshComponent.h"
#include "GameFramework/Character.h"
#include "Animation/AnimSequence.h"
#if WITH_EDITOR
#include "SkinnedAssetCompiler.h"
#endif
#include "Dom/JsonObject.h"
#include "Serialization/JsonReader.h"
#include "Serialization/JsonSerializer.h"
#include "HrotPersonKit.h"
#include "HrotPersonAnimInstance.h"
#include "HrotRuntimeLibrary.h"
#include "GameFramework/Pawn.h"
#include "GameFramework/CharacterMovementComponent.h"
#include "Animation/AnimSequence.h"
#include "Engine/Engine.h"
#include "Engine/World.h"
#include "Engine/StaticMesh.h"
#include "StaticMeshResources.h"
#include "Engine/StaticMeshActor.h"
#include "Animation/SkeletalMeshActor.h"
#include "Animation/AnimationAsset.h"
#include "Components/StaticMeshComponent.h"
#include "Components/InstancedStaticMeshComponent.h"
#include "Engine/StaticMeshActor.h"
#include "Components/SkeletalMeshComponent.h"
#include "Engine/SkeletalMesh.h"
#if WITH_EDITOR
#include "StaticMeshCompiler.h"
#endif
#include "HAL/PlatformTime.h"
#include "Kismet/GameplayStatics.h"
#include "HrotCardLayer.h"
#include "Misc/PackageName.h"

DEFINE_LOG_CATEGORY_STATIC(LogHrotDpsWorld, Log, All);

FString UHrotDpsWorld::ShowTerrain(const FString& Terrain)
{
	UHrotDpsSubsystem* Dps = GEngine ? GEngine->GetEngineSubsystem<UHrotDpsSubsystem>() : nullptr;
	if (!Dps) return TEXT("no DPS subsystem");
	FString Why;
	const FString Level = Dps->ResolveTerrain(Terrain, Why);
	if (Level.IsEmpty()) { UE_LOG(LogHrotDpsWorld, Warning, TEXT("DPS world: cannot show terrain '%s': %s"), *Terrain, *Why); return Why; }
	ShownTerrain = Terrain;
	if (Level == UWorld::RemovePIEPrefix(GetWorld()->GetOutermost()->GetName())) return FString();
	PendingLevel = Level;
	UE_LOG(LogHrotDpsWorld, Display, TEXT("DPS world: showing terrain '%s' -> %s"), *Terrain, *Level);
	return FString();
}

void UHrotDpsWorld::FollowTerrain(uint32 NewEpoch, const FString& Terrain)
{
	// U-18r — the world the station presents is its TERRAIN: show it in the level that draws it, or say why we cannot (ClientWorld Failed)
	UHrotDpsSubsystem* Dps = GEngine ? GEngine->GetEngineSubsystem<UHrotDpsSubsystem>() : nullptr;
	WorldFail.Reset();
	ShownTerrain = Terrain;
	if (!Dps || !bFollowTerrain || Terrain.IsEmpty()) { if (Dps) Dps->EndTravel(); return; }
	const FString Here = UWorld::RemovePIEPrefix(GetWorld()->GetOutermost()->GetName());
	FString Why;
	const FString Level = Dps->ResolveTerrainVersion(Terrain, ShownBase, ShownOverlay, Why);   // U-18t: mounts the terrain's package; U-18x: by version
	if (Level.IsEmpty())
	{
		WorldFail = Why;
		UE_LOG(LogHrotDpsWorld, Warning, TEXT("DPS world: %s"), *WorldFail);
		Dps->EndTravel();
		return;
	}
	if (Level == Here) { Dps->EndTravel(); return; }
	Dps->BeginTravel(NewEpoch, Level, FString::Printf(TEXT("level %s for terrain %s"), *FPackageName::GetShortName(Level), *Terrain), bWaitForMe);
	bLeaving = true;
	PendingLevel = Level;
	UE_LOG(LogHrotDpsWorld, Display, TEXT("DPS world: epoch %u terrain '%s' -> level %s (here %s)"), NewEpoch, *Terrain, *Level, *Here);
}

namespace
{
	using FSession = SimNetGateway_Protocol_DdsPlayer_Session;
	using FEntity = SimNetGateway_Protocol_DdsPlayer_Entity;
	using FState = SimNetGateway_Protocol_DdsPlayer_EntityState;
	using FEntityStatusSample = SimNetGateway_Protocol_DdsPlayer_EntityStatus;
	using FArt = SimNetGateway_Protocol_DdsPlayer_Articulation;
	using FFire = SimNetGateway_Protocol_DdsPlayer_Fire;
	using FStrike = SimNetGateway_Protocol_DdsPlayer_Strike;   // U-82: a blow (gateway DD-052, T-120)
	using FDet = SimNetGateway_Protocol_DdsPlayer_Detonation;
	using FEffect = SimNetGateway_Protocol_DdsPlayer_Effect;
	using FPerson = SimNetGateway_Protocol_DdsPlayer_PersonState;
	using FPersonAim = SimNetGateway_Protocol_DdsPlayer_PersonAim;
	using FImpact = SimNetGateway_Protocol_DdsPlayer_Impact;
	using FManDowned = SimNetGateway_Protocol_DdsPlayer_ManDowned;
	using FRound = SimNetGateway_Protocol_DdsPlayer_Round;
	using FMunitionLook = SimNetGateway_Protocol_DdsPlayer_MunitionLook;
	using FVehicleLook = SimNetGateway_Protocol_DdsPlayer_VehicleLook;
	using FAppearance = SimNetGateway_Protocol_DdsPlayer_Appearance;
	using FTkbType = SimNetGateway_Protocol_DdsPlayer_TkbType;
	using FAnimalS = SimNetGateway_Protocol_DdsPlayer_Animal;
	using FFlameJet = SimNetGateway_Protocol_DdsPlayer_FlameJet;
	using FLiquidS = SimNetGateway_Protocol_DdsPlayer_LiquidStream;
	using FFireSpots = SimNetGateway_Protocol_DdsPlayer_FireSpots;
	using FGroundMarks = SimNetGateway_Protocol_DdsPlayer_GroundMarks;
	using FDeckS = SimNetGateway_Protocol_DdsPlayer_Deck;
	using FObstacleS = SimNetGateway_Protocol_DdsPlayer_Obstacle;
	using FMoverS = SimNetGateway_Protocol_DdsPlayer_Mover;
	using FMoverTracks = SimNetGateway_Protocol_DdsPlayer_MoverTracks;
	/** a contract direction (ENU) → Unreal (no scale) */
	FVector Dir(const SimNetGateway_Protocol_DdsPlayer_Vec3f& V) { return FVector(V.X, -V.Y, V.Z).GetSafeNormal(); }

	const TCHAR* DomainName(uint8 D)
	{
		switch (D)
		{
		case SimNetGateway_Protocol_DdsPlayer_DomainPerson: return TEXT("Person");
		case SimNetGateway_Protocol_DdsPlayer_DomainGround: return TEXT("Ground");
		case SimNetGateway_Protocol_DdsPlayer_DomainAir: return TEXT("Air");
		case SimNetGateway_Protocol_DdsPlayer_DomainSurface: return TEXT("Surface");
		case SimNetGateway_Protocol_DdsPlayer_DomainSubsurface: return TEXT("Subsurface");
		case SimNetGateway_Protocol_DdsPlayer_DomainMunition: return TEXT("Munition");
		case SimNetGateway_Protocol_DdsPlayer_DomainAnimal: return TEXT("Animal");
		default: return TEXT("Other");
		}
	}
	FVector3d V3(const SimNetGateway_Protocol_DdsPlayer_Vec3d& V) { return FVector3d(V.X, V.Y, V.Z); }
	FVector3d V3(const SimNetGateway_Protocol_DdsPlayer_Vec3f& V) { return FVector3d(V.X, V.Y, V.Z); }
	double RealNow() { return FPlatformTime::Seconds(); }
}

UHrotDpsWorld* UHrotDpsWorld::Get(const UObject* WorldContext)
{
	const UWorld* W = GEngine ? GEngine->GetWorldFromContextObject(WorldContext, EGetWorldErrorMode::ReturnNull) : nullptr;
	return W ? W->GetSubsystem<UHrotDpsWorld>() : nullptr;
}

void UHrotDpsWorld::HideKitComponents(AActor* A, const UHrotPersonKit* K)
{
	if (!A || !K) return;
	for (UActorComponent* C : A->GetComponents())
		if (USceneComponent* SC = Cast<USceneComponent>(C); SC && K->HideComponents.Contains(SC->GetFName())) { SC->SetVisibility(false, true); SC->SetHiddenInGame(true, true); }
}

bool UHrotDpsWorld::IsCrowdKit(const UHrotPersonKit* K) const
{
	for (const TSoftObjectPtr<UHrotPersonKit>& C : CivilianKits) if (C.Get() == K) return true;
	return false;
}

// U-19h: ONE-SHOT at join - everything SpawnPerson / the soundscape would load on first use (measured live: 19.8 s "Waiting for skinned assets" when the people first
// appear; 1-3 s FlushAsyncLoading hitches at the first rifle / body / dirt sound), so the wait happens here, not mid-play.
void UHrotDpsWorld::PreloadPeopleAndSounds()
{
	const double T0 = FPlatformTime::Seconds();
	int32 Kits = 0;
	TArray<USkinnedAsset*> Skinned;
	TArray<UClass*> Classes;
	auto Add = [this](UObject* O) { if (O) Preloaded.Add(O); };
	auto Kit = [&](const TSoftObjectPtr<UHrotPersonKit>& Soft)
	{
		UHrotPersonKit* K = Soft.LoadSynchronous();
		if (!K) return;
		++Kits; Add(K);   // its hard references (body mesh, rifle, launcher, materials, every clip) load with it
		if (K->BodyMesh) Skinned.AddUnique(K->BodyMesh);
		for (const TPair<FName, TObjectPtr<UAnimSequence>>& C : K->Clips) Add(C.Value);
		if (UClass* Cls = K->BodyClass.LoadSynchronous())
		{
			Add(Cls); Classes.AddUnique(Cls);
			// the body Blueprint's own skinned meshes: the native ones (a Character's mesh) and every Blueprint component template up its class chain
			if (const ACharacter* Ch = Cast<ACharacter>(Cls->GetDefaultObject())) if (Ch->GetMesh() && Ch->GetMesh()->GetSkinnedAsset()) Skinned.AddUnique(Ch->GetMesh()->GetSkinnedAsset());
			for (UClass* C = Cls; C; C = C->GetSuperClass())
				if (const UBlueprintGeneratedClass* BP = Cast<UBlueprintGeneratedClass>(C))
					if (BP->SimpleConstructionScript)
						for (const USCS_Node* N : BP->SimpleConstructionScript->GetAllNodes())
							if (const USkinnedMeshComponent* SM = Cast<USkinnedMeshComponent>(N ? N->ComponentTemplate.Get() : nullptr))
								if (SM->GetSkinnedAsset()) Skinned.AddUnique(SM->GetSkinnedAsset());
		}
	};
	Kit(PersonKit);
	for (const TSoftObjectPtr<UHrotPersonKit>& K : CivilianKits) Kit(K);
	for (const TSoftObjectPtr<UHrotPersonKit>& K : IrregularKits) Kit(K);   // U-32
	for (const auto& K : PersonKitsByType) Kit(K.Value);   // U-62
	// ⭐ the crowd Blueprints pick their OUTFIT parts at construction (random per construction: GEN_VARIABLE components), parts the class's templates do not name: build each
	// body a few times, hidden and far below the map, collect every skinned mesh the construction made, then destroy it (measured live: 14.7 s still waited for the parts)
	const int32 BeforeBuilt = Skinned.Num();
	int32 Built = 0, LastRoundNew = 0;
	if (UWorld* W = GetWorld())
		for (UClass* Cls : Classes)
			for (int32 Round = 0; Round < PreloadRounds; ++Round)
			{
				const int32 Was = Skinned.Num();
				const FTransform Below(FRotator::ZeroRotator, FVector(0, 0, -5000000.0));
				AActor* A = W->SpawnActorDeferred<AActor>(Cls, Below, nullptr, nullptr, ESpawnActorCollisionHandlingMethod::AlwaysSpawn);
				if (!A) continue;
				if (APawn* Pawn = Cast<APawn>(A)) { Pawn->AutoPossessAI = EAutoPossessAI::Disabled; Pawn->AutoPossessPlayer = EAutoReceiveInput::Disabled; }
				A->SetActorHiddenInGame(true);
				A->FinishSpawning(Below);
				TArray<USkinnedMeshComponent*> Comps; A->GetComponents(Comps);
				for (USkinnedMeshComponent* C : Comps) if (C->GetSkinnedAsset()) Skinned.AddUnique(C->GetSkinnedAsset());
				A->Destroy();
				++Built;
				if (Round == PreloadRounds - 1) LastRoundNew += Skinned.Num() - Was;
			}
	// ⭐ the soldier body: merge its parts ONCE here (the cache keys on the combination of parts), so no spawn pays for it
	{
		const double M0 = FPlatformTime::Seconds();
		int32 Merged = 0, Mats = 0;
		FString Slots;
		UWorld* W = GetWorld();
		for (UClass* Cls : Classes)
		{
			UHrotPersonKit* Owner = nullptr;
			if (PersonKit.Get() && PersonKit->BodyClass.Get() == Cls) Owner = PersonKit.Get();
			if (!Owner || !W) continue;   // the crowd's bodies are not merged
			const FTransform Below(FRotator::ZeroRotator, FVector(0, 0, -5000000.0));
			AActor* A = W->SpawnActorDeferred<AActor>(Cls, Below, nullptr, nullptr, ESpawnActorCollisionHandlingMethod::AlwaysSpawn);
			if (!A) continue;
			if (APawn* Pawn = Cast<APawn>(A)) { Pawn->AutoPossessAI = EAutoPossessAI::Disabled; Pawn->AutoPossessPlayer = EAutoReceiveInput::Disabled; }
			A->FinishSpawning(Below);
			HideKitComponents(A, Owner);
			UHrotPersonState* St = UHrotRuntimeLibrary::AddPersonState(A);
			Merged += St->MergeBodyParts();
			if (USkeletalMeshComponent* L = St->FindLeader())
			{
				if (USkinnedAsset* MS = L->GetSkinnedAsset()) { Add(MS); Skinned.AddUnique(MS); Mats = MS->GetMaterials().Num(); }
				for (const FName& N : L->GetMaterialSlotNames()) Slots += N.ToString() + TEXT(" ");
			}
			A->Destroy();
		}
		UE_LOG(LogTemp, Display, TEXT("HROT preload: soldier body merged: %d parts into one mesh with %d material slots in %.2f s (slots: %s)"), Merged, Mats, FPlatformTime::Seconds() - M0, *Slots);
	}
	for (USkinnedAsset* S : Skinned) Add(S);
#if WITH_EDITOR
	// the editor builds each character mesh on its first draw (a 20 s wait with the people on screen): finish them now
	if (Skinned.Num()) FSkinnedAssetCompilingManager::Get().FinishCompilation(Skinned);
#endif
	const double T1 = FPlatformTime::Seconds();
	UE_LOG(LogTemp, Display, TEXT("HROT preload: %d bodies built (%d rounds per class), %d outfit / face meshes found beyond the kits' own (the last round added %d: 0 = the parts are covered)"), Built, PreloadRounds, Skinned.Num() - BeforeBuilt, LastRoundNew);
	int32 Sounds = 0;
	if (UHrotSoundscape* Snd = UHrotSoundscape::Get(this)) Sounds = Snd->PreloadAll();
	Sounds += UHrotBuildingDamage::Preload();   // U-20: crack textures, damage materials, debris meshes, glass sounds
	// live 2026-11-25 (Stechovice, the CSV profiler): 57 s of 103 s in frames over 200 ms was FlushAsyncLoading - the effects loaded by path on
	// their FIRST use (a rocket, an explosion, a fire, a burnt wreck) stalled the game for seconds. Load every one of them here, up front, and hold it
	static const TCHAR* const Effects[] = {
		TEXT("/Game/Realistic_Starter_VFX_Pack_Vol2/Particles/Explosion/P_Explosion_Big_A.P_Explosion_Big_A"),
		TEXT("/Game/Realistic_Starter_VFX_Pack_Vol2/Particles/Explosion/P_Explosion_Big_B.P_Explosion_Big_B"),
		TEXT("/Game/Realistic_Starter_VFX_Pack_Vol2/Particles/Fire/P_Fire_Big.P_Fire_Big"),
		TEXT("/Game/Realistic_Starter_VFX_Pack_Vol2/Particles/Fire/P_Fire_Wall.P_Fire_Wall"),
		TEXT("/Game/Realistic_Starter_VFX_Pack_Vol2/Particles/Fire/P_flamethrower.P_flamethrower"),
		TEXT("/Game/Realistic_Starter_VFX_Pack_Vol2/Particles/Smoke/P_Smoke_A.P_Smoke_A"),
		TEXT("/Game/Realistic_Starter_VFX_Pack_Vol2/Particles/Sparks/P_Embers_A.P_Embers_A"),
		TEXT("/Game/Effects/Particles/Weapons/NS_WeaponFire.NS_WeaponFire"),
		TEXT("/Game/Effects/Particles/Weapons/NS_WeaponFire_Tracer.NS_WeaponFire_Tracer"),
		TEXT("/Game/Effects/Particles/Weapons/NS_WeaponFire_ShellEject.NS_WeaponFire_ShellEject"),
		TEXT("/Game/Effects/Particles/Impacts/NS_ImpactConcrete.NS_ImpactConcrete"),
		TEXT("/Game/Hrot/Fx/M_HrotScorch.M_HrotScorch"),
		TEXT("/Game/Hrot/Fx/M_HrotBurnt.M_HrotBurnt"),
		TEXT("/Game/Hrot/Weapons/SM_HrotRoofMg.SM_HrotRoofMg"),
		TEXT("/Engine/BasicShapes/Sphere.Sphere"),
		TEXT("/Engine/BasicShapes/Cube.Cube"),
		TEXT("/Game/Hrot/Fx/Labels/M_HrotCard.M_HrotCard") };
	int32 Fx = 0;
	for (const TCHAR* Path : Effects)
		if (UObject* O = StaticLoadObject(UObject::StaticClass(), nullptr, Path, nullptr, LOAD_NoWarn | LOAD_Quiet)) { Preloaded.Add(O); ++Fx; }
	UE_LOG(LogTemp, Display, TEXT("HROT preload: %d / %d effects loaded up front"), Fx, int32(UE_ARRAY_COUNT(Effects)));
	UE_LOG(LogTemp, Display, TEXT("HROT preload: %d person kits, %d skinned assets (%d assets held) in %.2f s; %d sounds in %.2f s"),
		Kits, Skinned.Num(), Preloaded.Num(), T1 - T0, Sounds, FPlatformTime::Seconds() - T1);
}

bool UHrotDpsWorld::Start(int32 Domain, const FString& Partition)
{
	Stop();
	UHrotDpsSubsystem* Dps = GEngine->GetEngineSubsystem<UHrotDpsSubsystem>();
	// ⚠ measured (U-18b): loading a kit on its first spawn stalled the editor ~9 s inside the poll — load the whole table up front
	Preloaded.Reset();
	DefaultLife();
	for (const auto& K : AnimalKinds) if (UObject* O = K.Value.LoadSynchronous()) Preloaded.Add(O);
	for (const auto& K : CarKits) if (UObject* O = K.LoadSynchronous()) Preloaded.Add(O);
	for (const auto& K : VanKits) if (UObject* O = K.LoadSynchronous()) Preloaded.Add(O);
	if (UObject* O = BusKit.LoadSynchronous()) Preloaded.Add(O);
	for (const auto& K : KitsByType) if (UObject* O = K.Value.LoadSynchronous()) Preloaded.Add(O);
	for (const auto& K : KitsByDis) if (UObject* O = K.Value.LoadSynchronous()) Preloaded.Add(O);
	for (const auto& K : KitsByDomain) if (UObject* O = K.Value.LoadSynchronous()) Preloaded.Add(O);
	if (UObject* O = PersonMesh.LoadSynchronous()) Preloaded.Add(O);
	if (UObject* O = PersonClip.LoadSynchronous()) Preloaded.Add(O);
	if (UObject* O = PersonKit.LoadSynchronous()) Preloaded.Add(O);
	if (UObject* O = DefaultMissileKind.LoadSynchronous()) Preloaded.Add(O);
	for (const auto& K : MissileKindsByType) if (UObject* O = K.Value.LoadSynchronous()) Preloaded.Add(O);
	PreloadPeopleAndSounds();
	MgFx = UHrotWeaponFx::HeavyMgFx(); RifleFx = UHrotWeaponFx::LyraRifleFx();
	Events.Reset();
	// U-18r: on the same station, KEEP the participant (a restart deletes our ClientWorld writer: the station would read us as gone and stop
	// waiting mid-load); each topic's reader is made fresh instead, so its late-join history reaches THESE handlers
	const bool bSame = Dps->IsRunning() && Dps->Client().GetDomain() == uint32(Domain) && Dps->Client().GetPartition() == Partition;
	if (!bSame)
	{
		Dps->Stop();
		if (!Dps->Start(Domain, Partition)) return false;
	}
	FHrotDpsClient& C = Dps->Client();
	auto Sub = [this, &C](const TCHAR* Topic, void (UHrotDpsWorld::*Fn)(const FHrotDpsSample&))
	{
		C.Refresh(Topic);
		Subs.Add({ Topic, C.Subscribe(Topic, [this, Fn](const FHrotDpsSample& S) { (this->*Fn)(S); }) });
	};
	Sub(TEXT("DPS_Session"), &UHrotDpsWorld::OnSession);
	Sub(TEXT("DPS_Entity"), &UHrotDpsWorld::OnEntity);
	Sub(TEXT("DPS_EntityState"), &UHrotDpsWorld::OnState);
	Sub(TEXT("DPS_EntityStatus"), &UHrotDpsWorld::OnStatus);   // U-18y (DD-025): the cards' bars and info
	Sub(TEXT("DPS_Articulation"), &UHrotDpsWorld::OnArticulation);
	Sub(TEXT("DPS_Fire"), &UHrotDpsWorld::OnFire);
	Sub(TEXT("DPS_Strike"), &UHrotDpsWorld::OnStrike);   // U-82
	Sub(TEXT("DPS_Detonation"), &UHrotDpsWorld::OnDetonation);
	Sub(TEXT("DPS_Effect"), &UHrotDpsWorld::OnEffect);
	Sub(TEXT("DPS_PersonState"), &UHrotDpsWorld::OnPersonState);
	Sub(TEXT("DPS_PersonAim"), &UHrotDpsWorld::OnPersonAim);
	Sub(TEXT("DPS_Impact"), &UHrotDpsWorld::OnImpact);
	Sub(TEXT("DPS_ManDowned"), &UHrotDpsWorld::OnManDowned);
	Sub(TEXT("DPS_MunitionLook"), &UHrotDpsWorld::OnMunitionLook);
	Sub(TEXT("DPS_Round"), &UHrotDpsWorld::OnRound);
	Sub(TEXT("DPS_VehicleLook"), &UHrotDpsWorld::OnVehicleLook);
	Sub(TEXT("DPS_Appearance"), &UHrotDpsWorld::OnAppearance);   // U-104 E: the body by HROT's sex
	Sub(TEXT("DPS_TkbType"), &UHrotDpsWorld::OnTkbType);
	Sub(TEXT("DPS_Animal"), &UHrotDpsWorld::OnAnimal);
	Sub(TEXT("DPS_FlameJet"), &UHrotDpsWorld::OnFlameJet);
	Sub(TEXT("DPS_LiquidStream"), &UHrotDpsWorld::OnLiquidStream);   // U-66
	Sub(TEXT("DPS_FireSpots"), &UHrotDpsWorld::OnFireSpots);
	Sub(TEXT("DPS_GroundMarks"), &UHrotDpsWorld::OnGroundMarks);
	Sub(TEXT("DPS_Deck"), &UHrotDpsWorld::OnDeck);   // T-083
	Sub(TEXT("DPS_Obstacle"), &UHrotDpsWorld::OnObstacle);   // T-084: roadblocks
	Sub(TEXT("DPS_Mover"), &UHrotDpsWorld::OnMover);
	Sub(TEXT("DPS_MoverTracks"), &UHrotDpsWorld::OnMoverTracks);
	// U-18p — round 7: the station's clock and steps, its suggested view; the echo goes to the probe thread's own reader
	Sub(TEXT("DPS_SimClock"), &UHrotDpsWorld::OnSimClock);
	Sub(TEXT("DPS_ClockStep"), &UHrotDpsWorld::OnClockStep);
	Sub(TEXT("DPS_View"), &UHrotDpsWorld::OnView);
	Sub(TEXT("DPS_GizmoFrame"), &UHrotDpsWorld::OnGizmoFrame);   // U-18z
	Sub(TEXT("DPS_Utterance"), &UHrotDpsWorld::OnUtterance);   // U-19b: the squad's radio (DD-026)
	Sub(TEXT("DPS_Report"), &UHrotDpsWorld::OnReport);
	Sub(TEXT("DPS_Order"), &UHrotDpsWorld::OnOrder);
	Sub(TEXT("DPS_Ambience"), &UHrotDpsWorld::OnAmbience);   // U-19d (DD-028): the war layers
	Sub(TEXT("DPS_Weather"), &UHrotDpsWorld::OnWeather);
	Sub(TEXT("DPS_BuildingDamage"), &UHrotDpsWorld::OnBuildingDamage);   // U-20
	Sub(TEXT("DPS_SolidCollapse"), &UHrotDpsWorld::OnSolidCollapse);     // T-101: garages, sheds
	Sub(TEXT("DPS_DoorState"), &UHrotDpsWorld::OnDoorState);   // DD-041
	Sub(TEXT("DPS_BuildingPanels"), &UHrotDpsWorld::OnBuildingPanels);   // U-37 (DD-044): scenario buildings from their walls
	Sub(TEXT("DPS_TerrainPart"), &UHrotDpsWorld::OnTerrainPart);   // U-30 live (CE-13041): trench boards, thin roofs, nets
	Sub(TEXT("DPS_HeightPatch"), &UHrotDpsWorld::OnHeightPatch);   // U-21 (DD-036): the scenario's reshaped ground + dug soil
	Sub(TEXT("DPS_GroundDamage"), &UHrotDpsWorld::OnGroundDamage);   // U-21: the craters
	Sub(TEXT("DPS_FelledTrees"), &UHrotDpsWorld::OnFelledTrees);   // CE-11110 (DD-042): the lone trees HROT felled
	Sub(TEXT("DPS_Cloud"), &UHrotDpsWorld::OnCloud);   // DD-033: smoke and gas clouds
	StartClock(C, Dps->GetClientId());
	// U-18m — the player station's readers on this fresh client (the old client's went with it)
	if (UHrotDpsStation* St = UHrotDpsStation::Get(this)) St->Reconnect();
	if (UHrotDpsThermal* Th = UHrotDpsThermal::Get(this)) Th->Reconnect();   // CE-11084
	if (UHrotDpsTargets* Tg = UHrotDpsTargets::Get(this)) Tg->Reconnect();   // CE-11089
	if (UHrotDpsHitMarks* Hm = UHrotDpsHitMarks::Get(this)) Hm->Reconnect();   // CE-11089: blood where he was hit
	UE_LOG(LogHrotDpsWorld, Display, TEXT("DPS world: joined domain %d partition '%s'"), Domain, *Partition);
	return true;
}

void UHrotDpsWorld::Stop()
{
	if (GEngine)
		if (UHrotDpsSubsystem* Dps = GEngine->GetEngineSubsystem<UHrotDpsSubsystem>())
			for (const TPair<FString, int32>& S : Subs) Dps->Client().Unsubscribe(S.Key, S.Value);
	Subs.Reset();
	StopClock();   // U-18p: the probe thread ends before the client's participant can go
	Clear();
}

void UHrotDpsWorld::Deinitialize()
{
	const bool bOwned = Subs.Num() > 0;
	Stop();
	if (Cards) Cards->Clear();
	if (bOwned && GEngine) if (UHrotDpsSubsystem* Dps = GEngine->GetEngineSubsystem<UHrotDpsSubsystem>()) if (!Dps->IsTraveling()) Dps->Stop();   // U-18r: kept across a level load
	Super::Deinitialize();
}

void UHrotDpsWorld::Clear()
{
	TArray<int32> Ids; Ents.GetKeys(Ids);
	for (int32 Id : Ids) Forget(Id);
	ClearLife();
	Clock.Reset();
	bEpoch = false;
}

void UHrotDpsWorld::Forget(int32 Id)
{
	FEnt E;
	if (!Ents.RemoveAndCopyValue(Id, E)) return;
	if (AActor* A = E.Actor.Get())
	{
		// T-084: a roadblock that went while damaged was breached (a dozer's push drains it to zero, then HROT removes it): its spill stays a few
		// seconds, flattened. Whether HROT always shows the destroyed state before the dispose is asked (NOTE_UnrealIg_To_UiIntegration_Roadblocks_Needs.md #1)
		if (E.bObstacle && E.StateDamage >= SimNetGateway_Protocol_DdsPlayer_PartConditionDamaged)
		{
			E.StateDamage = SimNetGateway_Protocol_DdsPlayer_PartConditionDestroyed;
			ApplyObstacleDamage(E);
			A->SetLifeSpan(8.f);
			Count(TEXT("roadblock breached"));
			UE_LOG(LogHrotDpsWorld, Display, TEXT("roadblock %d breached (%s)"), Id, *E.DrawnAs);
		}
		else { A->Destroy(); if (E.bObstacle) Count(TEXT("roadblock removed")); }
		++Removed;
	}
	for (TWeakObjectPtr<AHrotAnimal>& B : E.Birds) if (AHrotAnimal* X = B.Get()) X->Destroy();
}

// ── samples ──

void UHrotDpsWorld::OnSession(const FHrotDpsSample& S)
{
	if (!S.bValid) return;
	const FSession& D = *static_cast<const FSession*>(S.Data);
	if (!bEpoch || D.WorldEpoch != Epoch || ShownTerrain != UTF8_TO_TCHAR(D.Terrain) || ShownBase != UTF8_TO_TCHAR(D.TerrainBaseHash) || ShownOverlay != UTF8_TO_TCHAR(D.TerrainOverlayHash))
	{
		// U-18r: a new world; U-18x: or a changed terrain / version (the gateway re-sends Session for it)
		ShownBase = UTF8_TO_TCHAR(D.TerrainBaseHash); ShownOverlay = UTF8_TO_TCHAR(D.TerrainOverlayHash);
		FollowTerrain(D.WorldEpoch, UTF8_TO_TCHAR(D.Terrain));
	}
	if (bEpoch && D.WorldEpoch != Epoch)   // §3.11: a new world — drop everything; the next samples rebuild it
	{
		UE_LOG(LogHrotDpsWorld, Display, TEXT("DPS world: epoch %u -> %u, %d entities dropped"), Epoch, D.WorldEpoch, Ents.Num());
		Clear();
		if (BuildingDamage) BuildingDamage->ResetDoors();   // DD-041: the doors start again from the terrain
		if (GroundChange) GroundChange->Reset();   // U-21: the ground back to the terrain's; the new world's patches and craters re-arrive
		if (FelledTrees) FelledTrees->Reset(GetWorld());   // CE-11110: every tree stands again; the new world's cells re-arrive
		++Resets;
	}
	Epoch = D.WorldEpoch; bEpoch = true;
	const double R = RealNow();
	Clock.OnSample(D.SimTime, R);
	Clock.OnRate(D.Mode == SimNetGateway_Protocol_DdsPlayer_SessionModePaused ? 0.0 : D.TimeScale, R);
}

void UHrotDpsWorld::OnEntity(const FHrotDpsSample& S)
{
	const FEntity& D = *static_cast<const FEntity*>(S.Data);
	if (!S.bAlive || !S.bValid) { if (!S.bAlive) Forget(D.EntityId); return; }
	if (FirstEntityReal < 0.0) FirstEntityReal = RealNow();
	FEnt& E = Ents.FindOrAdd(D.EntityId);
	const bool bChanged = E.bHasEntity && (E.TypeId != D.TypeId || E.Domain != uint8(D.Domain));
	E.bHasEntity = true;
	E.TypeId = D.TypeId;
	E.Domain = uint8(D.Domain);
	E.Name = UTF8_TO_TCHAR(D.Name);
	E.Side = D.Side;
	E.bIsUnit = D.IsUnit;   // U-18y (DD-024)
	E.ParentId = D.ParentId;
	E.Dis = FString::Printf(TEXT("%u.%u.%u.%u.%u.%u.%u"), D.Dis.Kind, D.Dis.Domain, D.Dis.Country, D.Dis.Category, D.Dis.Subcategory,
		D.Dis.Specific, D.Dis.Extra);
	if (bChanged && E.Actor.IsValid()) { E.Actor->Destroy(); E.Actor.Reset(); ++Removed; }   // another type: another model
	SpawnIfReady(D.EntityId, E);
}

// U-75: a bomber drone's rack shows the grenades HROT says it still carries - AmmoShare (EntityStatus) of the rack's count; with no status
// yet it shows the full rack (HROT launches it loaded); the dropped grenade itself is HROT's round (DPS_Round), drawn as any round
void UHrotDpsWorld::ShowRack(FEnt& E)
{
	if (E.RackShells.Num() == 0) return;
	// HROT's share when it knows one; a drone's is NOT known (UnitCardFacts.AmmoShare: NaN, sent as -1 - measured 2026-12-30: read as 0, the rack
	// looked empty while it carried three 81 mm bombs) - then the rack less the rounds HROT says this drone released
	const int32 N = E.RackShells.Num();
	const int32 Left = (E.Status.bHas && E.Status.AmmoShare >= 0.f) ? FMath::Clamp(FMath::RoundToInt(E.Status.AmmoShare * N), 0, N) : FMath::Max(0, N - E.RackDropped.Num());
	if (Left == E.RackShown) return;
	if (E.RackShown >= 0) UE_LOG(LogHrotDpsWorld, Display, TEXT("bomber drone %s: %d of %d grenades on its rack"), *E.Name, Left, E.RackShells.Num());
	E.RackShown = Left;
	for (int32 i = 0; i < E.RackShells.Num(); ++i)
		if (UStaticMeshComponent* C = E.RackShells[i].Get()) C->SetVisibility(i < Left);
	Count(TEXT("drawn: bomber rack"));
}

void UHrotDpsWorld::OnStatus(const FHrotDpsSample& S)
{
	const FEntityStatusSample& D = *static_cast<const FEntityStatusSample*>(S.Data);
	if (!S.bAlive)   // disposed with its entity: the card falls back to the coarse damage
	{
		if (FEnt* Gone = Ents.Find(D.EntityId)) { Gone->Status = HrotCards::FStatusFacts(); Gone->StatusKey = 0; }
		return;
	}
	if (!S.bValid) return;
	FEnt& E = Ents.FindOrAdd(D.EntityId);
	HrotCards::FStatusFacts& F = E.Status;
	F.bHas = true;
	F.Symbol = UTF8_TO_TCHAR(D.Symbol); F.Behaviour = UTF8_TO_TCHAR(D.Behaviour); F.Task = UTF8_TO_TCHAR(D.Task);
	F.HealthCurrent = D.HealthCurrent; F.HealthMax = D.HealthMax; F.AmmoShare = D.AmmoShare; F.MindFill = D.MindFill; F.MindBreak = D.MindBreak;
	F.StrengthPresent = D.StrengthPresent; F.StrengthAuthorized = D.StrengthAuthorized;
	F.MindBand = HrotCards::EMindBand(uint8(D.MindBand));
	E.UnitId = D.UnitId;   // T-068
	E.StatusKey = F.Hash();
	ShowRack(E);   // U-75: a bomber drone's grenades still on its rack
}

void UHrotDpsWorld::OnState(const FHrotDpsSample& S)
{
	const FState& D = *static_cast<const FState*>(S.Data);
	if (!S.bAlive || !S.bValid) { if (!S.bAlive) Forget(D.EntityId); return; }
	const double R = RealNow();
	Clock.OnSample(D.SimTime, R);
	FEnt& E = Ents.FindOrAdd(D.EntityId);
	FHrotDpsTrackPoint K;
	K.T = D.SimTime;
	K.P = V3(D.Position);
	K.Q = FQuat4d(D.Orientation.X, D.Orientation.Y, D.Orientation.Z, D.Orientation.W).GetNormalized();
	K.V = V3(D.LinearVelocity); K.A = V3(D.LinearAcceleration);
	K.W = V3(D.AngularVelocity); K.WDot = V3(D.AngularAcceleration);
	// a correction: blend from where the OLD curve puts it NOW. ⚠ measured (U-18b): blending from the last DRAWN pose (one frame old,
	// or older after a stall) pulled every entity back by a frame of travel — 0.6 m at 12 m/s, 5 m after a 1 s stall
	// U-18p: never across a timeline jump (a seek, a load: TimelineEpoch) — the old curve belongs to another time
	if (E.bHasState && E.SampleReal >= TimelineCut) { E.Blend = HrotDpsMotion::Correction(PoseAt(E, R), HrotDpsMotion::Extrapolate(K, Clock.Now(R))); E.BlendStart = R; }
	else { E.BlendStart = -1; E.Shown = HrotDpsMotion::Extrapolate(K, Clock.Now(R)); }
	E.SampleReal = R;
	E.Track = K;
	{   // U-71: -HrotIgTrace=<entity id> logs every EntityState sample of that entity as it arrives (the wire's own numbers) - to tell HROT's data from ours
		static int32 TraceId = [] { int32 Id = 0; FParse::Value(FCommandLine::Get(), TEXT("HrotIgTrace="), Id); return Id; }();
		if (TraceId != 0 && D.EntityId == TraceId)
		{
			const FRotator Rt = FQuat(K.Q).Rotator();
			UE_LOG(LogHrotDpsWorld, Display, TEXT("TRACE %d t %.3f P (%.2f %.2f %.2f) V (%.2f %.2f %.2f) A (%.2f %.2f %.2f) ypr (%.1f %.1f %.1f) W (%.3f %.3f %.3f) WDot (%.3f %.3f %.3f) bank %.3f"),
				D.EntityId, K.T, K.P.X, K.P.Y, K.P.Z, K.V.X, K.V.Y, K.V.Z, K.A.X, K.A.Y, K.A.Z, Rt.Yaw, Rt.Pitch, Rt.Roll, K.W.X, K.W.Y, K.W.Z, K.WDot.X, K.WDot.Y, K.WDot.Z, double(D.Bank));
		}
	}
	// DIAGNOSTIC ONLY (never corrects the orientation: the client shows HROT's data as sent): a PERSON that ARRIVES tilted - from the wire's quaternion, before any client transform
	if ((E.bHasPerson || E.Domain == SimNetGateway_Protocol_DdsPlayer_DomainPerson) && R - E.TiltLoggedAt >= 10.0)
	{
		const FVector3d Fwd = K.Q.RotateVector(FVector3d(1, 0, 0)), Left = K.Q.RotateVector(FVector3d(0, 1, 0));
		const double Pitch = FMath::RadiansToDegrees(FMath::Asin(FMath::Clamp(Fwd.Z, -1.0, 1.0))), Roll = FMath::RadiansToDegrees(FMath::Asin(FMath::Clamp(Left.Z, -1.0, 1.0)));
		if (FMath::Abs(Pitch) > 20.0 || FMath::Abs(Roll) > 20.0)
		{
			E.TiltLoggedAt = R;
			UE_LOG(LogTemp, Display, TEXT("HROT person %d arrives tilted: pitch %.0f roll %.0f yaw %.0f, z %.2f m, speed %.2f, stance %d, role %s"), D.EntityId, Pitch, Roll,
				FMath::RadiansToDegrees(FMath::Atan2(Fwd.Y, Fwd.X)), K.P.Z, K.V.Size(), int32(E.Person.Stance), *E.Look);
		}
	}
	E.Bank = D.Bank;
	E.bHasState = true;
	E.StateDamage = uint8(D.Damage);
	ApplyDamage(E);
	if (E.bObstacle) ApplyObstacleDamage(E);
	SpawnIfReady(D.EntityId, E);
}

// ── shots, hits and blasts (U-18c, U-18e) ──

namespace
{
	// HROT's effect types (Effect.EffectType, the vocabulary "hrot/1": Hrot.Core EffectTkbCatalog) — what a client must tell apart
	enum : int32
	{
		EffMuzzleSmall = 7101, EffMuzzleMedium = 7102, EffMuzzleLarge = 7103,
		EffExplosionSmall = 7111, EffExplosionMedium = 7112, EffExplosionLarge = 7113, EffExplosionHuge = 7114,   // Small (0.8 m) = an IMPACT PUFF
		EffImpactPuffMedium = 7115, EffImpactPuffLarge = 7116,                                                     // an inert round's dust
		EffBackblast = 7161, EffGunBlast = 7162, EffMissileLaunchFlash = 7173,
	};
	enum class EBlastLook : uint8 { Puff, Dust, Grenade, TankHE, Mortar };
	/** an Explosion effect → what it looks like: by HROT's type when the vocabulary is known, else by its size (m across) */
	EBlastLook BlastLookOf(int32 Type, float Size)
	{
		switch (Type)
		{
		case EffExplosionSmall: case EffImpactPuffMedium: case EffImpactPuffLarge: return EBlastLook::Puff;
		case EffBackblast: case EffGunBlast: return EBlastLook::Dust;
		case EffExplosionMedium: return EBlastLook::Grenade;
		case EffExplosionLarge: return EBlastLook::TankHE;
		case EffExplosionHuge: return EBlastLook::Mortar;
		default: return Size <= 3.f ? EBlastLook::Puff : Size <= 8.f ? EBlastLook::Grenade : Size <= 15.f ? EBlastLook::TankHE : EBlastLook::Mortar;
		}
	}
	/** a person's rifle muzzle, else none */
	bool MuzzleOfPerson(AActor* A, FTransform& Out)
	{
		const UHrotPersonState* St = A ? A->FindComponentByClass<UHrotPersonState>() : nullptr;
		UMeshComponent* W = St ? St->GetWeaponComponent() : nullptr;
		if (!W) return false;
		if (W->DoesSocketExist(TEXT("Muzzle"))) { Out = W->GetSocketTransform(TEXT("Muzzle")); return true; }
		// U-104 (user 2027-01-02: "the new weapons ... they are missing the muzzle flash effect. Only the illumination is present"): U-97's guns are static
		// meshes with no Muzzle socket - the flash fell back to HROT's point (inside the body: its light showed, its cards did not). Their barrel is
		// +X (gun_obj_fix.py), their longest axis: the shared guess (UHrotWeaponFx::MuzzleTransform) finds its end
		if (W->IsA<UStaticMeshComponent>()) { Out = UHrotWeaponFx::MuzzleTransform(W, TEXT("Muzzle")); return true; }
		return false;
	}
}

void UHrotDpsWorld::OnArticulation(const FHrotDpsSample& S)
{
	const FArt& D = *static_cast<const FArt*>(S.Data);
	if (!S.bValid || D.PartKind != SimNetGateway_Protocol_DdsPlayer_ArticulationKindTurret || D.Index != 0) return;   // the kits have one turret
	FEnt* E = Ents.Find(D.EntityId);
	if (!E) return;
	// Azimuth: rad, counter-clockwise from the hull's forward -> Unreal yaw (clockwise from above); Elevation: rad, up -> Unreal pitch
	E->TurretYaw = -FMath::RadiansToDegrees(D.Azimuth);
	E->GunPitch = FMath::RadiansToDegrees(D.Elevation);
	if (AHrotVehicle* V = Cast<AHrotVehicle>(E->Actor.Get())) { V->SetAim(E->TurretYaw, E->GunPitch); Count(TEXT("turret")); }
	else if (E->bGun && (FMath::Abs(E->TurretYaw - E->ArtLoggedYaw) > 5.f || FMath::Abs(E->GunPitch - E->ArtLoggedPitch) > 5.f))
	{
		// live 2026-12-12 (the RWS held its world heading while the HMMWV drove, and did not follow the console's lay): HROT's traverse as sent
		E->ArtLoggedYaw = E->TurretYaw; E->ArtLoggedPitch = E->GunPitch;
		const FEnt* C = E->GunCarrier ? Ents.Find(E->GunCarrier) : nullptr;
		const AActor* CA = C ? C->Actor.Get() : nullptr;
		UE_LOG(LogHrotDpsWorld, Display, TEXT("gun %d traverse: azimuth %.1f deg (ccw from the hull), elevation %.1f deg; carrier %d heading %.1f deg (Unreal yaw)"),
			D.EntityId, -E->TurretYaw, E->GunPitch, E->GunCarrier, CA ? CA->GetActorRotation().Yaw : 0.0);
	}
}

static void CrackNear(UObject* Ctx, const FVector& From, const FFire& D)
{
	// U-18n — a supersonic round passing near the view cracks where it passes (within 8 m of it, not at the shooter's own position)
	UHrotShotRenderer* R = UHrotShotRenderer::Get(Ctx);
	UHrotSoundscape* Snd = UHrotSoundscape::Get(Ctx);
	if (!R || !Snd) return;
	const FVector Along = Dir(D.Velocity);
	if (Along.IsNearlyZero()) return;
	const FVector V = R->ViewLocation();
	const double T = FVector::DotProduct(V - From, Along);
	if (T < 1500.0 || T > 150000.0) return;
	const FVector PassAt = From + Along * T;   // (not `Near`: HrotCamera::Near is visible in a unity build)
	if (FVector::DistSquared(PassAt, V) > FMath::Square(800.0)) return;
	const double Speed = FVector3d(D.Velocity.X, D.Velocity.Y, D.Velocity.Z).Size();
	if (Speed < 340.0) return;
	R->PlaySound(Snd->Pick(Speed > 850.0 ? TEXT("crack/sniper") : TEXT("crack/bullet")), PassAt, Snd->Falloff(3.f, 40.f));
}

bool UHrotDpsWorld::BurstSound(uint32 Id, int32 Rounds, int32 Index, const TCHAR* Stem, const FVector& At, USoundAttenuation* Att, USoundConcurrency* Con)
{
	UHrotSoundscape* Snd = UHrotSoundscape::Get(this);
	UHrotShotRenderer* R = UHrotShotRenderer::Get(GetWorld());
	if (!Snd || !R || Id == 0) return false;
	const FHrotBurstTracker::FResult Res = Bursts.OnRound(Id, Rounds, Index, RealNow(), [&](int32 N) { return Snd->Has(FString::Printf(TEXT("%sb%d"), Stem, N)); });
	if (Res.Act == FHrotBurstTracker::EAct::Covered) { Count(TEXT("burst covered")); return true; }
	if (Res.Act != FHrotBurstTracker::EAct::Start) return false;
	const FString Set = FString::Printf(TEXT("%sb%d"), Stem, Res.ClipRounds);
	Bursts.SetHandle(Id, R->PlaySoundHeld(Snd->Pick(Set), At, Att, Con));
	Count(FString::Printf(TEXT("burst clip %s"), *Set));
	return true;
}

// CE-12010 (user: "the stream should originate from the minigun on the side where the weapon mount is"): the roof MG cut from the VBL
// (/Game/Hrot/Weapons/SM_HrotRoofMg) is every drawn mounted gun - a UH-60's door guns (kit parts), a technical's gun (a weapon-system actor).
// A shot whose shooter has no gun of its own on screen (HROT's M134 station entity: its Origin is HROT's station, ~1 m from our model's gun)
// starts at the TIP of the nearest such gun within 5 m. The tip: measured in the mesh (its thin +Y end, hrot gunbox measurement 2026-11-24)
bool UHrotDpsWorld::NearestMountedGunTip(const FVector& Around, AActor* Prefer, FVector& OutTip, FVector& OutDir) const
{
	static const FVector TipLocal(-44.1, 66.6, 211.9);
	static UStaticMesh* Mg = HrotLoadRooted<UStaticMesh>(TEXT("/Game/Hrot/Weapons/SM_HrotRoofMg.SM_HrotRoofMg"));
	if (!Mg) return false;
	double Best = 500.0 * 500.0; bool bFound = false;
	auto Try = [&](AActor* A)
	{
		if (!A) return;
		TArray<UStaticMeshComponent*> Cs; A->GetComponents(Cs);
		for (const UStaticMeshComponent* C : Cs)
			if (C && C->GetStaticMesh() == Mg)
			{
				const FTransform X = C->GetComponentTransform();
				const FVector Tip = X.TransformPosition(TipLocal);
				const double D2 = FVector::DistSquared(Tip, Around);
				if (D2 < Best) { Best = D2; OutTip = Tip; OutDir = X.TransformVectorNoScale(FVector(0, 1, 0)).GetSafeNormal(); bFound = true; }
			}
	};
	Try(Prefer);
	if (!bFound)
		for (const TPair<int32, FEnt>& It : Ents)
			if (AHrotVehicle* V = Cast<AHrotVehicle>(It.Value.Actor.Get()))
				if (FVector::DistSquared(V->GetActorLocation(), Around) < 1500.0 * 1500.0) Try(V);
	return bFound;
}

// U-82 (user 2026-12-31: street fight - "Punching", "Getting Hit by punch"): HROT's StrikeNotification as the gateway's Strike (DD-052) - the punch on
// the striker, the hit reaction on the target, from now; a knockdown that follows is KnockedDownUntil (U-78) and wins over the reaction
void UHrotDpsWorld::OnStrike(const FHrotDpsSample& S)
{
	if (!S.bValid) return;
	const FStrike& D = *static_cast<const FStrike*>(S.Data);
	const double Real = RealNow();
	Clock.OnSample(D.SimTime, Real);
	if (FEnt* A = D.StrikerId ? Ents.Find(D.StrikerId) : nullptr) if (A->bHasPerson) A->PunchAt = Real;
	if (FEnt* T = D.TargetId ? Ents.Find(D.TargetId) : nullptr) if (T->bHasPerson) T->PunchedAt = Real;
	Count(FString::Printf(TEXT("strike: weapon %d"), int32(D.Weapon)));
	// U-102 (user, live lc-showcase-street-fight: "i think i could not see any fight" - no punch was drawn, and nothing said whether a blow came)
	static int32 Told = 0;
	if (++Told <= 40) UE_LOG(LogHrotDpsWorld, Display, TEXT("strike: %d hits %d (weapon %d) at sim %.2f"), D.StrikerId, D.TargetId, int32(D.Weapon), D.SimTime);
}

void UHrotDpsWorld::OnFire(const FHrotDpsSample& S)
{
	if (!S.bValid) return;
	const FFire& D = *static_cast<const FFire*>(S.Data);
	const double Real = RealNow();
	Clock.OnSample(D.SimTime, Real);
	if (UHrotAmbiencePlayer* Amb = UHrotAmbiencePlayer::Get(this)) Amb->NoteShot();   // U-19d (A-5): simulated fire is heard, the baked-in battle beds go 6 dB down
	UHrotShotRenderer* R = UHrotShotRenderer::Get(GetWorld());
	FEnt* Shooter = Ents.Find(D.ShooterId);
	const bool bPerson = Shooter && Shooter->bHasPerson;
	if (bPerson) Shooter->ShotAt = Real;   // the kick on his upper body (ApplyPerson); his flash comes as an Effect, at his rifle
	if (bPerson)   // live 2026-11-25: a player's RPG drew as a rifle with no launch - say once per man, weapon slot and category what HROT sent
	{
		static TSet<int64> Said;
		const int64 Key = (int64(D.ShooterId) << 16) | (int64(D.WeaponSlot) << 8) | int64(D.WeaponCategory);
		if (!Said.Contains(Key))
		{
			Said.Add(Key);
			const TArray<FString>* M = MountCategories.Find(Shooter->TypeId);
			UE_LOG(LogHrotDpsWorld, Display, TEXT("person fire: %s (%d) slot %d category %d munition %lld; held slot %d = %s; type %lld mounts [%s]"),
				*Shooter->Name, D.ShooterId, int32(D.WeaponSlot), int32(D.WeaponCategory), (long long)D.MunitionTypeId, int32(Shooter->ActiveSlot),
				M && M->IsValidIndex(Shooter->ActiveSlot) ? *(*M)[Shooter->ActiveSlot] : TEXT("?"), (long long)Shooter->TypeId, M ? *FString::Join(*M, TEXT(",")) : TEXT("none"));
		}
	}
	FVector From = HrotDpsMotion::ToUnreal(FVector3d(D.Origin.X, D.Origin.Y, D.Origin.Z), OriginCm);
	FTransform Muzzle;
	if (bPerson && MuzzleOfPerson(Shooter->Actor.Get(), Muzzle)) From = Muzzle.GetLocation();   // the round leaves HIS rifle on screen
	AHrotVehicle* ShooterVehicle = Shooter ? Cast<AHrotVehicle>(Shooter->Actor.Get()) : nullptr;
	const bool bKitGun = ShooterVehicle && ShooterVehicle->Kit && !ShooterVehicle->Kit->Muzzle.IsNearlyZero();
	if (bPerson && (D.WeaponCategory == SimNetGateway_Protocol_DdsPlayer_WeaponCategoryRocket || D.WeaponCategory == SimNetGateway_Protocol_DdsPlayer_WeaponCategoryAtgm))
		Shooter->RocketFiredAt = Real;
	// CE-12016 (HROT's ThrowArms, CE-1195: the throw is drawn from its shot): a person's grenade / stone Fire throws - soldier or civilian, standing or riding
	if (bPerson && D.WeaponCategory == SimNetGateway_Protocol_DdsPlayer_WeaponCategoryGrenade)
	{
		// U-85: an UNARMED man's throw (a stone) is the pick-and-throw clip's second half, timed in sim time (People); a soldier's grenade keeps its clip
		if (Shooter->Person.Held != HrotDpsPeople::HeldWeapon && Shooter->Kit.IsValid() && Shooter->Kit->Clip(TEXT("Gesture.PickThrow"))) Shooter->Person.ThrownAt = D.SimTime;
		else Shooter->ThrowAt = Real;
	}
	switch (D.WeaponCategory)
	{
	case SimNetGateway_Protocol_DdsPlayer_WeaponCategoryTankGun:
	case SimNetGateway_Protocol_DdsPlayer_WeaponCategoryHowitzer:
		if (AHrotVehicle* V = Shooter ? Cast<AHrotVehicle>(Shooter->Actor.Get()) : nullptr)
		{
			V->FireMainGun();   // the kit's tuned flash, blast and smoke at its own muzzle (the turret follows Articulation)
			if (UHrotSoundscape* Snd = UHrotSoundscape::Get(this))   // U-18n: the main gun's report (the library's howitzer)
				if (R) R->PlaySound(Snd->Pick(D.WeaponCategory == SimNetGateway_Protocol_DdsPlayer_WeaponCategoryTankGun ? TEXT("wpn/tank_gun") : TEXT("wpn/howitzer")),
				                    V->Kit && !V->Kit->Muzzle.IsNearlyZero() ? V->MuzzleTransform().GetLocation() : From, Snd->Falloff(30.f, 6000.f));
			Shooter->MainGunAt = Real;
			Count(TEXT("main gun"));
		}
		else Count(TEXT("not drawn: main gun without a vehicle"));
		return;
	case SimNetGateway_Protocol_DdsPlayer_WeaponCategoryMachineGun:
	case SimNetGateway_Protocol_DdsPlayer_WeaponCategoryAutocannon:
		if (R)
		{
			// HROT's FireStreams: every shot of a machine gun or autocannon shows tracer dashes running out from the muzzle toward the aim,
			// up to 500 m - here the shot renderer's one streak per shot (its speed and look); the dash spacing is not ported yet
			FStream St;
			if (bKitGun) { From = ShooterVehicle->MuzzleTransform().GetLocation(); Count(TEXT("tracer from a vehicle gun")); }   // U-18f
			else if (!bPerson)   // CE-12010: a door gun / a technical's gun - its drawn muzzle
			{
				FVector Tip, Along;
				AActor* ShooterActor = Shooter ? Shooter->Actor.Get() : nullptr;
				if (NearestMountedGunTip(From, ShooterActor, Tip, Along))
				{
					From = Tip; Count(TEXT("tracer from a mounted gun"));
					if (ShooterActor) { St.Carry = 1; St.Local = ShooterActor->GetActorTransform().InverseTransformPosition(Tip); }   // the tip rides its carrier
				}
				else if (Shooter && Shooter->bHasState)
				{
					// HROT's muzzle point in the shooter's body frame AT THE SHOT (the track run back or on to the shot's time), drawn on its pose now
					const FHrotDpsTrackPoint& K = Shooter->Track;
					const double Dt = D.SimTime - K.T;
					FHrotDpsPose AtShot;
					if (Dt >= 0.0) AtShot = HrotDpsMotion::Extrapolate(K, D.SimTime);
					else { AtShot.P = K.P + K.V * Dt + K.A * (0.5 * Dt * Dt); AtShot.Q = K.Q; }   // a newer sample than the shot: back along its curve
					St.Carry = 2; St.LocalM = AtShot.Q.Inverse().RotateVector(FVector3d(D.Origin.X, D.Origin.Y, D.Origin.Z) - AtShot.P);
					Count(TEXT("tracer from a moving shooter's muzzle point"));
				}
			}
			// HROT's FireStreams (U-18f): a STREAM of dashes toward the target (its chest when a person), else along the shot for 300 m
			St.Shooter = D.ShooterId; St.Origin = From; St.Along = Dir(D.Velocity); St.Born = D.SimTime; St.Toward = FVector::ZeroVector;
			if (const FEnt* T = D.TargetId ? Ents.Find(D.TargetId) : nullptr)
				if (T->bHasState) St.Toward = HrotDpsMotion::ToUnreal(T->Shown.P + FVector3d(0, 0, T->bHasPerson ? 1.0 : 0.0), OriginCm);
			Streams.Add(St);
			UHrotSoundscape* Snd = UHrotSoundscape::Get(this);   // U-18n: the round of its gun, a crack where it passes the view
			USoundBase* Round = Snd ? Snd->Pick(D.WeaponCategory == SimNetGateway_Protocol_DdsPlayer_WeaponCategoryAutocannon ? TEXT("wpn/autocannon_round") :
			                                    bKitGun ? TEXT("wpn/mg_heavy_round") : TEXT("wpn/mg_round")) : nullptr;
			const bool bBurst = Snd && D.WeaponCategory != SimNetGateway_Protocol_DdsPlayer_WeaponCategoryAutocannon &&
				BurstSound(D.BurstId, D.BurstRounds, D.BurstIndex, bKitGun ? TEXT("wpn/mg_heavy_") : TEXT("wpn/mg_"), From, Snd->Falloff(12.f, 2500.f), MgFx.SoundConcurrency);
			if (bBurst) {}   // U-19c: the burst's one clip stands for this round's sound
			else if (Round) R->PlaySound(Round, From, Snd->Falloff(12.f, 2500.f), MgFx.SoundConcurrency);
			else R->PlaySound(MgFx.Sound, From, MgFx.SoundAttenuation, MgFx.SoundConcurrency, MgFx.SoundVolume, MgFx.SoundPitch);
			CrackNear(this, From, D);
		}
		Count(TEXT("tracer"));
		return;
	case SimNetGateway_Protocol_DdsPlayer_WeaponCategorySmallArms:
		// no stream for small arms (HROT's FireStreams covers machine guns and autocannons only); a rifle's TRACER is a real round (U-25: DrawTracerRound)
		if (R)
		{
			UHrotSoundscape* Snd = UHrotSoundscape::Get(this);   // U-18n: the pack's rifle shots (the east's side an AK), a crack where it passes
			USoundBase* Shot = Snd ? Snd->Pick(Shooter && Shooter->Side == 2 ? TEXT("wpn/rifle_east") : TEXT("wpn/rifle")) : nullptr;
			const bool bBurst = Snd && BurstSound(D.BurstId, D.BurstRounds, D.BurstIndex, Shooter && Shooter->Side == 2 ? TEXT("wpn/rifle_east_") : TEXT("wpn/rifle_"),
				From, Snd->Falloff(10.f, 1500.f), RifleFx.SoundConcurrency);   // U-19c
			if (bBurst) {}
			else if (Shot) R->PlaySound(Shot, From, Snd->Falloff(10.f, 1500.f), RifleFx.SoundConcurrency);
			else R->PlaySound(RifleFx.Sound, From, RifleFx.SoundAttenuation, RifleFx.SoundConcurrency, RifleFx.SoundVolume, RifleFx.SoundPitch);
			CrackNear(this, From, D);
		}
		Count(TEXT("rifle shot"));
		return;
	case SimNetGateway_Protocol_DdsPlayer_WeaponCategoryRocket:
	case SimNetGateway_Protocol_DdsPlayer_WeaponCategoryAtgm:
	case SimNetGateway_Protocol_DdsPlayer_WeaponCategorySam:
	case SimNetGateway_Protocol_DdsPlayer_WeaponCategoryAirToAir:
		UE_LOG(LogHrotDpsWorld, Display, TEXT("rocket / missile fire by %d (%s): category %d, munition type %lld"), D.ShooterId, Shooter ? *Shooter->Name : TEXT("?"),
			int32(D.WeaponCategory), (long long)D.MunitionTypeId);
		{
			FFlyOut F; F.Shooter = D.ShooterId; F.Target = D.TargetId; F.Munition = D.MunitionTypeId; F.Category = uint8(D.WeaponCategory);
			F.From = From; F.Born = Real;
			const FVector V = HrotDpsMotion::ToUnreal(FVector3d(D.Velocity.X, D.Velocity.Y, D.Velocity.Z), FVector::ZeroVector);
			F.Dir = V.IsNearlyZero() ? (Shooter && Shooter->Actor.IsValid() ? Shooter->Actor->GetActorForwardVector() : FVector::ForwardVector) : V.GetSafeNormal();
			FlyOuts.Add(F);
		}
		if (UHrotSoundscape* Snd = UHrotSoundscape::Get(this))   // U-18n: the launch (the round itself is an entity, drawn as such)
			if (R)
			{
				// a guided missile (ATGM: Javelin, Kornet; SAM: Igla, Stinger; air-to-air) has its own launch - the motor's long whoosh
				// (wpn/missile_launch, DESIGN_IG_Squad_Radio §6); an unguided rocket (RPG) keeps the rocket's
				const bool bMissile = D.WeaponCategory != SimNetGateway_Protocol_DdsPlayer_WeaponCategoryRocket;
				USoundBase* L = Snd->Pick(bMissile ? TEXT("wpn/missile_launch") : TEXT("wpn/rocket_launch"));
				if (!L && bMissile) L = Snd->Pick(TEXT("wpn/rocket_launch"));
				R->PlaySound(L ? L : Snd->Pick(TEXT("wpn/rpg")), From, Snd->Falloff(10.f, 2000.f));
			}
		Count(TEXT("rocket launch"));
		return;
	default:
		Count(TEXT("fire of another category"));   // rockets, missiles, grenades: their rounds are entities (Round), drawn as such
	}
}

void UHrotDpsWorld::OnDetonation(const FHrotDpsSample& S)
{
	if (!S.bValid) return;
	const FDet& D = *static_cast<const FDet*>(S.Data);
	const double Real = RealNow();
	Clock.OnSample(D.SimTime, Real);
	Count(TEXT("detonation"));   // its blast and ground mark arrive as Effect
	// a hit ON a person: he flinches (unless the same hit took him down — his PersonState says so and wins)
	if (FEnt* T = D.TargetId ? Ents.Find(D.TargetId) : nullptr)
		if (T->bHasPerson)
		{
			T->HitAt = Real; Count(TEXT("hit on a person"));
			if (UHrotSoundscape* Snd = UHrotSoundscape::Get(this))   // U-18n
				if (UHrotShotRenderer* R = UHrotShotRenderer::Get(GetWorld()))
					if (AActor* A = T->Actor.Get()) R->PlaySound(Snd->Pick(TEXT("hit/body")), A->GetActorLocation() + FVector(0, 0, 120), Snd->Falloff(2.f, 60.f));
		}
}

void UHrotDpsWorld::OnImpact(const FHrotDpsSample& S)
{
	if (!S.bValid) return;
	const FImpact& D = *static_cast<const FImpact*>(S.Data);
	Clock.OnSample(D.SimTime, RealNow());
	UHrotShotRenderer* R = UHrotShotRenderer::Get(GetWorld());
	const FVector AtHrot = HrotDpsMotion::ToUnreal(FVector3d(D.Position.X, D.Position.Y, D.Position.Z), OriginCm);
	FVector N = FVector(D.Normal.X, -D.Normal.Y, D.Normal.Z);
	if (N.IsNearlyZero()) N = FVector::UpVector;
	FVector At = AtHrot;
	// T-100: a round that marked a parked car names it - the point goes onto OUR car's mesh (the guide: from 0.5 m before it against the travel,
	// the opposite of the normal standing in for it, up to 1 m along); no surface met: HROT's point
	if (D.TargetId != 0)
		if (AActor* On = ActorOf(D.TargetId))
		{
			TArray<UPrimitiveComponent*> Prims; UHrotDpsHitMarks::SurfacesOf(On, Prims);
			FHitResult H;
			if (UHrotDpsHitMarks::ProjectAlong(Prims, AtHrot, -N.GetSafeNormal(), H)) { At = H.ImpactPoint; N = H.ImpactNormal; Count(TEXT("impact on a parked car: projected")); }
			else Count(TEXT("impact on a parked car: no surface, at HROT's point"));
		}
	// the puff comes as an Effect (HROT's one rule); the impact adds what only the surface knows: its sound and, near the view, the
	// chips / dust of Lyra's impact system (the shot renderer's budget)
	// U-45: a round into WATER - its splash comes as the Effect; no stone chips and no hard hit sound (the library has no water hit yet)
	if (D.Surface == SimNetGateway_Protocol_DdsPlayer_EffectSurfaceWater) { Count(TEXT("impact on water")); return; }
	if (R)
	{
		// U-18n: the surface's own hit (metal, armour, stone, wood, glass, flesh) from the IG's library, else Lyra's default
		UHrotSoundscape* Snd = UHrotSoundscape::Get(this);
		USoundBase* Hit = Snd ? Snd->ImpactFor(D.Material[0] ? UTF8_TO_TCHAR(D.Material) : TEXT("")) : nullptr;
		R->PlaySound(Hit ? Hit : RifleFx.ImpactSound.Get(), At, Hit ? Snd->Falloff(2.f, 150.f) : RifleFx.ImpactAttenuation.Get(), RifleFx.ImpactConcurrency);
		if (RifleFx.Impact && FVector::Dist(At, R->ViewLocation()) < R->ImpactRange && R->TakeBudget(UHrotShotRenderer::EExtra::Impact))
			if (UNiagaraComponent* C = UNiagaraFunctionLibrary::SpawnSystemAtLocation(GetWorld(), RifleFx.Impact, At, FRotator::ZeroRotator, FVector::OneVector,
			                                                                        false, false, ENCPoolMethod::AutoRelease))
			{
				TArray<FVector> P{ At }, Nn{ N };
				UNiagaraDataInterfaceArrayFunctionLibrary::SetNiagaraArrayVector(C, TEXT("User.ImpactPositions"), P);
				UNiagaraDataInterfaceArrayFunctionLibrary::SetNiagaraArrayVector(C, TEXT("User.ImpactNormals"), Nn);
				C->SetVariableInt(TEXT("User.NumberOfHits"), 1);
				C->SetVariableVec3(TEXT("User.MuzzlePosition"), At + N * 1000.0);
				C->Activate(true);
			}
	}
	Count(FString::Printf(TEXT("impact %s"), D.Material[0] ? UTF8_TO_TCHAR(D.Material) : TEXT("(no material)")));
}

// ── U-19b: the squad's radio ───────────────────────────────────────────────────────────────────────────────────────────────────────
int32 UHrotDpsWorld::ListenerNet() const
{
	const AHrotDpsCamera* Pawn = Cast<AHrotDpsCamera>(UGameplayStatics::GetPlayerPawn(GetWorld(), 0));
	const int32 Id = Pawn ? Pawn->FollowedId() : 0;
	const FEnt* F = Id ? Ents.Find(Id) : nullptr;
	if (!F) return 0;
	if (F->bIsUnit) return Id;   // he IS a unit (a commander): his own net
	if (F->UnitId != 0) return F->UnitId;   // T-068: HROT names his unit
	if (!F->bHasState) return 0;
	const FVector Me = HrotDpsMotion::ToUnreal(F->Shown, OriginCm).GetLocation();
	int32 Best = 0; double BestD = FMath::Square(15000.0);   // 150 m
	for (const TPair<int32, FEnt>& KV : Ents)
	{
		const FEnt& U = KV.Value;
		if (!U.bIsUnit || !U.bHasState || U.Side != F->Side) continue;
		const double D = FVector::DistSquared(Me, HrotDpsMotion::ToUnreal(U.Shown, OriginCm).GetLocation());
		if (D < BestD || (D == BestD && Best != 0 && KV.Key < Best)) { BestD = D; Best = KV.Key; }
	}
	return Best;
}

void UHrotDpsWorld::SayCue(FVoiceCue Cue, int32 FromId, int32 ToId, bool bShout, const FString& Why)
{
	if (Cue.IsEmpty()) return;
	UHrotVoicePlayer* P = UHrotVoicePlayer::Get(this);
	const FEnt* E = Ents.Find(FromId);
	if (!P || !E) { Count(TEXT("voice: speaker not known")); return; }
	FVector At;
	if (E->Actor.IsValid()) At = E->Actor->GetActorLocation() + (E->bHasPerson ? FVector(0, 0, 160) : FVector::ZeroVector);   // a man's head
	else if (E->bHasState) At = HrotDpsMotion::ToUnreal(E->Shown, OriginCm).GetLocation() + FVector(0, 0, 160);   // a body-less unit: its anchor
	else { Count(TEXT("voice: speaker not placed")); return; }
	Cue.ToId = ToId;
	Cue.Why = Why.Replace(TEXT("{who}"), *FString::Printf(TEXT("%s %d"), E->bHasPerson || E->Domain == SimNetGateway_Protocol_DdsPlayer_DomainPerson ? TEXT("man") : TEXT("unit"), FromId));   // U-19f: the sound log's words
	if (Cue.bRadio) { Cue.Callsign = Callsigns.For(FromId); Cue.ToCallsign = Callsigns.ForAddressee(ToId); }   // §9: radio procedure, a voice per callsign
	const bool bEar = FHrotVoiceSched::IsEarpiece(Cue, FromId, ListenerNet());
	Count(FString::Printf(TEXT("voice %s%s"), *Cue.Set, bEar ? TEXT(" (earpiece)") : TEXT("")));
	P->Play(Cue, bShout ? 0 : FromId, FromId, At, bEar);
}

void UHrotDpsWorld::OnUtterance(const FHrotDpsSample& S)
{
	if (!S.bValid) return;
	const auto& D = *static_cast<const SimNetGateway_Protocol_DdsPlayer_Utterance*>(S.Data);
	Clock.OnSample(D.SimTime, RealNow());
	// U-75 (user 2026-12-30: "dog barking sounds, we were missing them - the attacking dog, the hunting dog chasing its prey" · "hen, cow moo and
	// pigs"): HROT voices its animals itself - Bark (AnimalBehavior: the guard dog at every re-aim while it warns, when it goes in to bite; the
	// hunting dog as it chases what it flushed), AnimalCall (a calm animal on AnimalCalls' schedule, a few per herd), AnimalAlarm (as it bolts).
	// Played at the animal, as far as HROT hears it (AnimalCalls: call 300 m, alarm 600 m, bark 800 m); an animal HROT voices is tagged
	// HrotVoiced and the soundscape's own random calls leave it alone (one schedule, HROT's)
	const FString Kind = UTF8_TO_TCHAR(D.Kind);
	const bool bBark = Kind.Equals(TEXT("Bark"), ESearchCase::IgnoreCase), bCall = Kind.Equals(TEXT("AnimalCall"), ESearchCase::IgnoreCase),
		bAlarm = Kind.Equals(TEXT("AnimalAlarm"), ESearchCase::IgnoreCase);
	if (bBark || bCall || bAlarm)
	{
		const FEnt* E = Ents.Find(D.SpeakerId);
		AActor* Beast = E ? E->Actor.Get() : nullptr;
		UHrotSoundscape* Sc = UHrotSoundscape::Get(this);
		if (!Beast || !Sc) { Count(TEXT("animal call: not drawn")); return; }
		Beast->Tags.AddUnique(TEXT("HrotVoiced"));
		using HrotDpsLife::EFamily;
		const EFamily F = EFamily(E->Family);
		const float Speed = float(FVector2d(E->Track.V.X, E->Track.V.Y).Size());
		const float R = FMath::FRand();
		const TCHAR* Set = nullptr;
		switch (F)
		{
		case EFamily::Dog: Set = E->bDangerous ? TEXT("animal/dog_attack") : (bBark && Speed > 2.5f) ? TEXT("animal/dog_barks") : TEXT("animal/dog_bark"); break;
		case EFamily::Cattle: Set = bAlarm ? TEXT("animal/cow_alarm") : TEXT("animal/cow"); break;
		case EFamily::Pig: Set = bAlarm ? TEXT("animal/pig") : R < 0.6f ? TEXT("animal/pig_b") : R < 0.9f ? TEXT("animal/pig") : TEXT("animal/pig_c"); break;
		case EFamily::Poultry: Set = R < 0.06f ? TEXT("animal/rooster") : R < 0.7f ? TEXT("animal/hen") : TEXT("animal/chicken"); break;
		case EFamily::Horse: Set = R < 0.5f ? TEXT("animal/horse_snort") : TEXT("animal/horse_snort_b"); break;
		case EFamily::Sheep: case EFamily::Goat: Set = TEXT("animal/sheep"); break;
		default: break;
		}
		USoundBase* Snd = Set ? Sc->Pick(Set) : nullptr;
		if (!Snd) { Count(FString::Printf(TEXT("animal call: no sound (%s %s)"), HrotDpsLife::FamilyName(F), *Kind)); return; }
		const float Reach = bBark ? 800.f : bAlarm ? 600.f : 300.f;
		UGameplayStatics::SpawnSoundAttached(Snd, Beast->GetRootComponent(), NAME_None, FVector(0, 0, 60), EAttachLocation::KeepRelativeOffset, true,
			Sc->AnimalVolume, FMath::FRandRange(0.94f, 1.06f), 0.f, Sc->Falloff(5.f, Reach));
		Count(FString::Printf(TEXT("animal call: %s"), Set));
		return;
	}
	// U-104 (live 2027-01-02: "police when arresting robber (he surrenders) is not calling anything - should be some shouts"): the police's commands,
	// asked of HROT as Utterance kinds (NOTE_UnrealIg_To_Coordinator_Police_Shouts) - played at the officer in his body's voice (hrot_police_lines.ps1)
	static const TCHAR* const PoliceKinds[] = { TEXT("Police"), TEXT("HandsUp"), TEXT("GetDown"), TEXT("DropIt"), TEXT("UnderArrest"), TEXT("StepBack") };
	for (const TCHAR* P : PoliceKinds)
		if (Kind.Equals(P, ESearchCase::IgnoreCase))
		{
			const FEnt* E = Ents.Find(D.SpeakerId);
			AActor* Who = E ? E->Actor.Get() : nullptr;
			UHrotSoundscape* Sc = UHrotSoundscape::Get(this);
			if (!Who || !Sc) { Count(TEXT("police shout: not drawn")); return; }
			const bool bFemale = E->Sex == 2 || (E->Sex == 0 && E->Kit.IsValid() && KitSex(E->Kit.Get()) == 2);
			USoundBase* Snd = Sc->Pick(FString::Printf(TEXT("police/%s_%s"), *Kind.ToLower(), bFemale ? TEXT("f") : TEXT("m")));
			if (!Snd) { Count(TEXT("police shout: no line")); return; }
			UGameplayStatics::SpawnSoundAttached(Snd, Who->GetRootComponent(), NAME_None, FVector(0, 0, 160), EAttachLocation::KeepRelativeOffset, true,
				1.f, FMath::FRandRange(0.97f, 1.03f), 0.f, Sc->Falloff(3.f, 50.f));
			Count(FString::Printf(TEXT("police shout: %s"), P));
			UE_LOG(LogHrotDpsWorld, Display, TEXT("police shout: %d (%s) %s"), D.SpeakerId, *E->Name, P);
			return;
		}
	const FVoiceCue Cue = HrotVoiceLines::ForUtterance(UTF8_TO_TCHAR(D.Kind));
	if (Cue.IsEmpty()) { Count(TEXT("voice: no line (utterance)")); return; }
	SayCue(Cue, D.SpeakerId, 0, true, FString::Printf(TEXT("{who} Utterance %s"), *FString(UTF8_TO_TCHAR(D.Kind))));
}

void UHrotDpsWorld::OnReport(const FHrotDpsSample& S)
{
	if (!S.bValid) return;
	const auto& D = *static_cast<const SimNetGateway_Protocol_DdsPlayer_Report*>(S.Data);
	Clock.OnSample(D.SimTime, RealNow());
	if (D.Synthetic && bSilentSynthetic) { Count(TEXT("voice: synthetic report silenced")); return; }
	HrotVoiceLines::FReportFields R;
	R.Kind = int32(D.Kind); R.Sub = D.Sub; R.Count = D.Count; R.Activity = int32(D.Activity); R.Strength = int32(D.Strength); R.Wia = D.Wia; R.Kia = D.Kia;
	R.Size = int32(D.Size); R.Equipment = D.Equipment; R.Ammo = int32(D.Ammo);
	const FVoiceCue Cue = HrotVoiceLines::ForReport(R);
	if (Cue.IsEmpty()) { Count(TEXT("voice: no line (report)")); return; }
	if (CivilSpeaker(D.FromId)) { Count(TEXT("voice: civil speaker, no military line (report)")); return; }   // U-90
	static const TCHAR* const KindNames[] = { TEXT("None"), TEXT("Contact"), TEXT("Spot"), TEXT("Sitrep"), TEXT("Lace"), TEXT("Progress"), TEXT("Request") };
	const int32 K = int32(D.Kind);
	FString GKey, GSig; double GHold = 0;   // §9.3 R-1: HROT's sim time, so a replay gates the same way
	HrotVoiceLines::ReportGate(R, GKey, GSig, GHold);
	if (!VoiceGate.Allow(D.FromId, GKey, GSig, D.SimTime, GHold))
	{
		SayRepeatSilenced(FString::Printf(TEXT("Report %s from unit %d (the same as %.0f s ago or less)"), K >= 0 && K < 7 ? KindNames[K] : TEXT("?"), D.FromId, GHold));
		return;
	}
	SayCue(Cue, D.FromId, D.ToId, false, FString::Printf(TEXT("Report %s from {who}%s"), K >= 0 && K < 7 ? KindNames[K] : TEXT("?"), D.ToId ? *FString::Printf(TEXT(" to %d"), D.ToId) : TEXT("")));
}

void UHrotDpsWorld::OnOrder(const FHrotDpsSample& S)
{
	if (!S.bValid) return;
	const auto& D = *static_cast<const SimNetGateway_Protocol_DdsPlayer_Order*>(S.Data);
	Clock.OnSample(D.SimTime, RealNow());
	const FString Name = UTF8_TO_TCHAR(D.Name);
	const FVoiceCue Cue = HrotVoiceLines::ForOrder(Name);
	if (Cue.IsEmpty()) { Count(TEXT("voice: no line (order)")); FHrotSoundLog::Get().Add(EHrotSndChannel::Radio, TEXT("(none)"), FString::Printf(TEXT("Order %s unit %d -> %d: no line for this order"), *Name, D.FromId, D.ToId), -1.f); return; }
	// §9.3 R-2: the same order family to the same receiver within OrderHold is not news (HROT re-orders; a flip-flop is logged, not hidden)
	if (!VoiceGate.Allow(D.FromId, FString::Printf(TEXT("order>%d"), D.ToId), HrotVoiceLines::OrderFamily(Name), D.SimTime, HrotVoiceLines::OrderHold))
	{
		SayRepeatSilenced(FString::Printf(TEXT("Order %s unit %d -> %d (the same order family as within %.0f s)"), *Name, D.FromId, D.ToId, HrotVoiceLines::OrderHold));
		return;
	}
	if (CivilSpeaker(D.FromId ? D.FromId : D.ToId)) { Count(TEXT("voice: civil speaker, no military line (order)")); return; }   // U-90
	SayCue(Cue, D.FromId, D.ToId, false, FString::Printf(TEXT("Order %s {who} -> %d"), *Name, D.ToId));
}

// U-90 (user 2027-01-01, lc-showcase-square: "voices keep talking 'advancing on the enemy', 'push forward' - military voices in civil scenario"): the
// voice bank is a soldiers' one - a CIVIL speaker (police, ambulance, fire: HROT's civilian types, DIS country 0 / kind 3 category 130+) gets none of
// it. A speaker the IG does not know (a unit drawn as no entity) keeps the voice. Decided once per speaker, logged with its DIS
bool UHrotDpsWorld::CivilSpeaker(int32 Id)
{
	if (const bool* B = CivilSpeakers.Find(Id)) return *B;
	const FEnt* E = Id ? Ents.Find(Id) : nullptr;
	if (!E || E->Dis.IsEmpty()) return false;
	auto Civil = [](const FString& Dis)
	{
		TArray<FString> F; Dis.ParseIntoArray(F, TEXT("."));
		return F.Num() >= 3 && (F[2] == TEXT("0") || (F[0] == TEXT("3") && F.Num() >= 4 && FCString::Atoi(*F[3]) >= 130));
	};
	bool bCivil = Civil(E->Dis);
	FString Why = TEXT("its DIS");
	// ⚠ live 2027-01-01: the responder UNITS ("Fire post strike 1", "Market police post strike 1") are aggregates, DIS 11.1.225.1.2.1.0 - an aggregate's
	// DIS says nothing civil (HROT: told in NOTE_UnrealIg_To_Coordinator_Lc_Showcase_Square_Live_Findings) ⇒ an aggregate is civil when a MEMBER is
	if (!bCivil && E->Dis.StartsWith(TEXT("11.")))
		for (const TPair<int32, FEnt>& M : Ents)
			if (M.Value.ParentId == Id && Civil(M.Value.Dis)) { bCivil = true; Why = FString::Printf(TEXT("member %d (%s) DIS %s"), M.Key, *M.Value.Name, *M.Value.Dis); break; }
	CivilSpeakers.Add(Id, bCivil);
	UE_LOG(LogHrotDpsWorld, Display, TEXT("voice: speaker %d (%s) DIS %s - %s (%s)"), Id, *E->Name, *E->Dis, bCivil ? TEXT("CIVIL, no military lines") : TEXT("military voice"), *Why);
	return bCivil;
}

void UHrotDpsWorld::SayRepeatSilenced(const FString& Why)
{
	Count(TEXT("voice: repeat silenced"));
	FHrotSoundLog::Get().Add(EHrotSndChannel::Radio, TEXT("(silenced)"), TEXT("repeat silenced: ") + Why, -1.f);
}

// -- U-19d: ambience and weather --------------------------------------------------------------------------------------------------------
void UHrotDpsWorld::OnAmbience(const FHrotDpsSample& S)
{
	const auto& D = *static_cast<const SimNetGateway_Protocol_DdsPlayer_Ambience*>(S.Data);
	UHrotAmbiencePlayer* P = UHrotAmbiencePlayer::Get(this);
	if (!P) return;
	if (!S.bAlive || !S.bValid) { P->RemoveRow(D.Id); Count(TEXT("ambience row ended")); return; }   // disposed: its loop fades (HROT honours UntilSim by disposing)
	FHrotAmbienceMix::FRow R;
	R.Id = D.Id; R.Kind = UTF8_TO_TCHAR(D.Kind); R.Intensity = D.Intensity;
	R.bHasPosition = D.HasPosition;
	if (D.HasPosition) { R.PositionCm = HrotDpsMotion::ToUnreal(FVector3d(D.Position.X, D.Position.Y, D.Position.Z), OriginCm); R.RadiusCm = D.Radius * 100.f; }
	P->SetRow(R);
	Count(TEXT("ambience row"));
}

void UHrotDpsWorld::OnWeather(const FHrotDpsSample& S)
{
	const auto& D = *static_cast<const SimNetGateway_Protocol_DdsPlayer_Weather*>(S.Data);
	if (!S.bAlive || !S.bValid) { Weather.Remove(D.Id); Count(TEXT("weather row ended")); ApplyWeather(); return; }
	FHrotWeatherPick::FRow R;
	R.Id = D.Id; R.FeatherM = D.FeatherM; R.WindSpeedMps = D.WindSpeedMps; R.PrecipMmPerHour = D.PrecipitationMmPerHour;
	R.WaveHeightM = D.WaveHeightM; R.WavePeriodS = D.WavePeriodS; R.WaveFromDeg = D.WaveFromDeg;   // U-40 (DD-045)
	const auto K = D.Precipitation;
	R.bRain = K == SimNetGateway_Protocol_DdsPlayer_PrecipitationKindDrizzle || K == SimNetGateway_Protocol_DdsPlayer_PrecipitationKindRain ||
		K == SimNetGateway_Protocol_DdsPlayer_PrecipitationKindSleet || K == SimNetGateway_Protocol_DdsPlayer_PrecipitationKindHail;
	for (uint32 I = 0; I < D.Outline._length; ++I) R.Outline.Add(FVector2D(D.Outline._buffer[I].X, D.Outline._buffer[I].Y));
	Weather.Set(R);
	Count(R.Outline.Num() >= 3 ? TEXT("weather region") : TEXT("weather global"));
	if (R.Outline.Num() < 3)   // the visible sky: the global row (one sun, one sky for the scene - the thermal view's first cut too)
	{
		FHrotSkyIn Sky;
		Sky.SunElevationDeg = D.SunElevationDeg; Sky.SunAzimuthDeg = D.SunAzimuthDeg;
		NightSunEl = D.SunElevationDeg; NightSunAz = D.SunAzimuthDeg; bHaveSun = true;   // U-71: the night look's sun
		Sky.MoonElevationDeg = D.MoonElevationDeg; Sky.MoonAzimuthDeg = D.MoonAzimuthDeg; Sky.MoonIllumination = D.MoonIllumination;
		Sky.CloudOctasTotal = D.CloudOctasTotal; Sky.CloudOctasAbove = D.CloudOctasAbove; Sky.CloudBaseM = D.CloudBaseM;
		Sky.VisibilityM = D.VisibilityM; Sky.FogTopM = D.FogTopM; Sky.FogVisibilityM = D.FogVisibilityM;
		UHrotSky::Apply(this, Sky);
		static double LoggedAt = -1e9;   // one line a minute of sim, so a log shows the sky HROT asked for
		if (FMath::Abs(SimNow() - LoggedAt) > 60.0)
		{
			LoggedAt = SimNow();
			UE_LOG(LogHrotDpsWorld, Display, TEXT("sky: sun %.1f deg up at %.1f deg, moon %.1f up (%.2f lit), cloud %.1f/8 above, %.1f/8 total, base %.0f m, visibility %.0f m"),
				D.SunElevationDeg, D.SunAzimuthDeg, D.MoonElevationDeg, D.MoonIllumination, D.CloudOctasAbove, D.CloudOctasTotal, D.CloudBaseM, D.VisibilityM);
		}
	}
	ApplyWeather();
}

void UHrotDpsWorld::ApplyWeather()
{
	UHrotSoundscape* Snd = UHrotSoundscape::Get(this);
	UHrotShotRenderer* R = UHrotShotRenderer::Get(GetWorld());
	if (!Snd) return;
	if (Weather.Num() == 0)   // no row (any more): the soundscape's own hand / console values are back
	{
		if (bHandSaved) { Snd->RainAmount = HandRain; Snd->WindAmount = HandWind; bHandSaved = false; }
		return;
	}
	if (!bHandSaved) { HandRain = Snd->RainAmount; HandWind = Snd->WindAmount; bHandSaved = true; }
	const FVector Cam = R ? R->ViewLocation() : OriginCm;
	const FVector E = UnrealToEnuM(Cam);
	const FHrotWeatherPick::FOut O = Weather.At(FVector2D(E.X, E.Y));
	Snd->RainAmount = O.Rain; Snd->WindAmount = O.Wind;
}

FString UHrotDpsWorld::DescribeWeather() const
{
	UHrotShotRenderer* R = UHrotShotRenderer::Get(GetWorld());
	if (Weather.Num() == 0) return TEXT("none");
	const FVector E = UnrealToEnuM(R ? R->ViewLocation() : OriginCm);
	const FHrotWeatherPick::FOut O = Weather.At(FVector2D(E.X, E.Y));
	return FString::Printf(TEXT("%.2f %.2f"), O.Rain, O.Wind);
}

void UHrotDpsWorld::OnManDowned(const FHrotDpsSample& S)
{
	if (!S.bValid) return;
	Clock.OnSample(static_cast<const FManDowned*>(S.Data)->SimTime, RealNow());
	Count(TEXT("man downed"));   // the fall itself is his PersonState (Injury) — this event is for a HUD / a log
}

FVector2D UHrotDpsWorld::AwayFromHull(const FVector& At) const
{
	// CE-19033: the nearest large boat whose hull is within 25 m of the point - the column leans to the side of her the burst is on
	const AHrotVehicle* Best = nullptr; double BestD = 2500.0;
	for (const TPair<int32, FEnt>& It : Ents)
	{
		const AHrotVehicle* V = Cast<AHrotVehicle>(It.Value.Actor.Get());
		if (!V || !IsBoat(It.Value)) continue;
		FVector O, X; V->GetActorBounds(true, O, X);
		if (FMath::Max(X.X, X.Y) < 1000.0) continue;   // a ship, not a boat (the ram boat itself, gone or not)
		const FVector L = V->GetActorTransform().InverseTransformPosition(At);
		const FVector Ext = V->GetActorTransform().InverseTransformVector(X).GetAbs();
		const double Dx = FMath::Max(0.0, FMath::Abs(L.X) - Ext.X), Dy = FMath::Max(0.0, FMath::Abs(L.Y) - Ext.Y * 0.5);
		const double Dist = FMath::Sqrt(Dx * Dx + Dy * Dy);
		if (Dist < BestD) { BestD = Dist; Best = V; }
	}
	if (!Best) return FVector2D::ZeroVector;
	const FVector Right = Best->GetActorRightVector();
	const double Side = FVector::DotProduct(At - Best->GetActorLocation(), Right) >= 0 ? 1.0 : -1.0;
	return FVector2D(Right.X * Side, Right.Y * Side);
}

void UHrotDpsWorld::OnEffect(const FHrotDpsSample& S)
{
	if (!S.bValid) return;
	const FEffect& D = *static_cast<const FEffect*>(S.Data);
	const double Real = RealNow();
	Clock.OnSample(D.SimTime, Real);
	const FVector At = HrotDpsMotion::ToUnreal(FVector3d(D.Position.X, D.Position.Y, D.Position.Z), OriginCm);
	UHrotShotRenderer* R = UHrotShotRenderer::Get(GetWorld());
	FEnt* Anchor = D.AnchorId ? Ents.Find(D.AnchorId) : nullptr;
	switch (D.Kind)
	{
	case SimNetGateway_Protocol_DdsPlayer_EffectKindMuzzleFlash:
	{
		AHrotVehicle* V = Anchor ? Cast<AHrotVehicle>(Anchor->Actor.Get()) : nullptr;
		if (V && Anchor->MainGunAt >= 0 && Real - Anchor->MainGunAt < 0.5) { Count(TEXT("flash (the main gun's own)")); return; }
		if (!R) return;
		// at the anchor's muzzle: a vehicle kit's gun, a person's rifle; else where the producer says, facing its rotation
		FQuat4d Q(D.Rotation.X, D.Rotation.Y, D.Rotation.Z, D.Rotation.W);
		if (Q.SizeSquared() < 0.5) Q = FQuat4d::Identity;
		FTransform M(HrotDpsMotion::ToUnreal(Q.GetNormalized()), At);
		if (V && V->Kit && !V->Kit->Muzzle.IsNearlyZero()) M = V->MuzzleTransform();   // a kit with no gun (the Apache): where the producer says
		else if (!(Anchor && Anchor->bHasPerson))   // CE-12010: a door gun / a technical's gun - the flash at its drawn muzzle, facing along the barrel
		{
			FVector Tip, Along;
			if (NearestMountedGunTip(At, Anchor ? Anchor->Actor.Get() : nullptr, Tip, Along)) M = FTransform(Along.Rotation(), Tip);
		}
		else if (Anchor && Anchor->bHasPerson && MuzzleOfPerson(Anchor->Actor.Get(), M)) Count(TEXT("flash at a rifle"));
		R->AddFlash(M, FMath::Clamp(D.Size * FlashPerMetre, 0.5f, 12.f));
		Count(TEXT("flash"));
		return;
	}
	case SimNetGateway_Protocol_DdsPlayer_EffectKindExplosion:
	{
		const EBlastLook Look = BlastLookOf(D.EffectType, D.Size);
		const bool bOnMetal = D.Surface == SimNetGateway_Protocol_DdsPlayer_EffectSurfaceVehicle;
		// U-45: on WATER (HROT's surface) a splash instead of dust; a larger blast keeps its own fire and sound above it
		// CE-19033: a LARGE blast on the water (a sea drone's charge, a shell) is white water, not the ground's dirt and fire: a column leaning
		// away from a hull beside it; the explosion keeps only its flash and its sound (no fireball, no scorch)
		if (D.Surface == SimNetGateway_Protocol_DdsPlayer_EffectSurfaceWater && R && (Look == EBlastLook::Mortar || Look == EBlastLook::TankHE))
		{
			R->AddWaterBurst(At, D.Size, AwayFromHull(At));
			UHrotExplosionFx::ExplodeWith(GetWorld(), At, FVector::UpVector, Look == EBlastLook::TankHE ? EHrotBlast::TankHE : EHrotBlast::Mortar, nullptr, 1.f, false);
			Count(TEXT("water burst"));
			return;
		}
		if (D.Surface == SimNetGateway_Protocol_DdsPlayer_EffectSurfaceWater && R)
		{
			R->AddSplash(At, D.Size * (Look == EBlastLook::Puff ? PuffSizeScale : 1.f));
			Count(TEXT("splash"));
			if (Look == EBlastLook::Puff || Look == EBlastLook::Dust) return;
		}
		if (Look == EBlastLook::Puff || Look == EBlastLook::Dust)
		{
			if (!R) return;
			if (Look == EBlastLook::Dust && Anchor && Anchor->MainGunAt >= 0 && Real - Anchor->MainGunAt < 0.5) { Count(TEXT("dust (the main gun's own)")); return; }
			if (Look == EBlastLook::Puff && bOnMetal)   // a round on a vehicle: a spark, not dust
			{
				R->AddFlash(FTransform(At), 0.6f, 0.05f);
				Count(TEXT("spark on a vehicle"));
				return;
			}
			// HROT's puff: Size m across, the effect's own lifetime (a dust cloud lingers longer than a bullet's puff)
			const float Cm = D.Size * 100.f * (Look == EBlastLook::Puff ? PuffSizeScale : 1.f);
			const float Life = Look == EBlastLook::Dust ? FMath::Max(D.LifetimeSeconds, 2.f) : FMath::Max(D.LifetimeSeconds * PuffLifeScale, PuffMinLife);
			const float Bright = D.Surface == SimNetGateway_Protocol_DdsPlayer_EffectSurfaceBuilding ? PuffBrightnessBuilding : PuffBrightnessGround;
			R->AddPuff(At + FVector(0, 0, Cm * 0.2f), Cm * 0.35f, Cm, Life, Bright);
			Count(Look == EBlastLook::Dust ? TEXT("dust cloud") : TEXT("impact puff"));
			return;
		}
		const EHrotBlast Kind = Look == EBlastLook::Grenade ? EHrotBlast::Grenade : Look == EBlastLook::TankHE ? EHrotBlast::TankHE : EHrotBlast::Mortar;
		UHrotExplosionFx::Explode(GetWorld(), At, FVector::UpVector, Kind);
		Count(FString::Printf(TEXT("explosion %s"), *StaticEnum<EHrotBlast>()->GetNameStringByValue(int64(Kind))));
		return;
	}
	case SimNetGateway_Protocol_DdsPlayer_EffectKindGroundMark:
	{
		// U-26: HROT's mark (its "Decal") turned onto the face the round struck (Rotation's +Z). On a building: a hole in the wall. On the ground:
		// not drawn (the ground's own marks are its craters, U-21); on a vehicle HROT sends HitMarks instead (U-23)
		if (D.Surface != SimNetGateway_Protocol_DdsPlayer_EffectSurfaceBuilding) { Count(TEXT("not drawn: ground mark")); return; }
		FQuat4d Q(D.Rotation.X, D.Rotation.Y, D.Rotation.Z, D.Rotation.W);
		if (Q.SizeSquared() < 0.5) Q = FQuat4d::Identity;
		const FVector3d Nh = Q.GetNormalized().RotateVector(FVector3d(0, 0, 1));
		AddWallMark(At, FVector(Nh.X, -Nh.Y, Nh.Z), D.Size, D.SimTime, D.LifetimeSeconds);
		return;
	}
	case SimNetGateway_Protocol_DdsPlayer_EffectKindWreckFlame:
	case SimNetGateway_Protocol_DdsPlayer_EffectKindWreckSmoke:
	{
		// on a vehicle: its own destroyed look (fire, then smoke); anywhere else: a ground fire for the effect's lifetime (U-18f)
		if (Anchor && Cast<AHrotVehicle>(Anchor->Actor.Get())) { Anchor->LookDamage = 2; ApplyDamage(*Anchor); Count(TEXT("wreck fire on a vehicle")); return; }
		if (D.Kind == SimNetGateway_Protocol_DdsPlayer_EffectKindWreckSmoke)
		{
			if (R) R->AddPuff(At + FVector(0, 0, 200), D.Size * 50.f, D.Size * 200.f, FMath::Max(D.LifetimeSeconds, 5.f), 0.25f);
			Count(TEXT("wreck smoke"));
			return;
		}
		FActorSpawnParameters P;
		P.SpawnCollisionHandlingOverride = ESpawnActorCollisionHandlingMethod::AlwaysSpawn;
		if (AHrotGroundFire* F = GetWorld()->SpawnActor<AHrotGroundFire>(At, FRotator::ZeroRotator, P))
		{
			F->Radius = FMath::Max(D.Size * 50.f, 100.f);
			F->SetLifeSpan(D.LifetimeSeconds > 0 ? D.LifetimeSeconds : 30.f);
		}
		Count(TEXT("ground fire"));
		return;
	}
	default: Count(TEXT("not drawn: effect of another kind"));
	}
}

// ── rounds in flight (U-18e) ──

void UHrotDpsWorld::OnRound(const FHrotDpsSample& S)
{
	const FRound& D = *static_cast<const FRound*>(S.Data);
	if (!S.bValid) return;   // gone with its Entity / EntityState
	FEnt& E = Ents.FindOrAdd(D.EntityId);
	E.bRound = true;
	E.MunitionType = D.MunitionTypeId;
	E.Muzzle = FVector3d(D.Muzzle.X, D.Muzzle.Y, D.Muzzle.Z);
	E.LaunchedAt = D.LaunchedAt; E.BurnSeconds = D.BurnSeconds; E.bLying = D.Lying;
	if (++RoundsSeen <= 20) UE_LOG(LogHrotDpsWorld, Display, TEXT("Round %d arrived: munition %lld shooter %d burn %.1f"), D.EntityId, (long long)D.MunitionTypeId, D.ShooterId, D.BurnSeconds);
	if (FEnt* Bomber = Ents.Find(D.ShooterId); Bomber && Bomber->RackShells.Num() > 0) { Bomber->RackDropped.Add(D.EntityId); ShowRack(*Bomber); }   // U-75: one off its rack
	for (int32 I = 0; I < FlyOuts.Num(); ++I)   // HROT's own round: no stand-in for that shot
		if (FlyOuts[I].Shooter == D.ShooterId && FlyOuts[I].Munition == D.MunitionTypeId && !FlyOuts[I].M.IsValid() && FlyOuts[I].EndAt == 0) { FlyOuts.RemoveAt(I); break; }
	SpawnIfReady(D.EntityId, E);
}

void UHrotDpsWorld::OnMunitionLook(const FHrotDpsSample& S)
{
	if (!S.bValid) return;
	const FMunitionLook& D = *static_cast<const FMunitionLook*>(S.Data);
	FRoundLook& L = RoundLooks.FindOrAdd(D.MunitionTypeId);
	L.Length = D.Length; L.Diameter = D.Diameter; L.bSmokeTrail = D.SmokeTrail; L.Shape = uint8(D.Shape);
	if (D.Tracer && !L.bTracer) UE_LOG(LogHrotDpsWorld, Display, TEXT("munition type %lld is a TRACER round (its rounds draw HROT's streak)"), (long long)D.MunitionTypeId);
	L.bTracer = D.Tracer;
}

UStaticMesh* UHrotDpsWorld::RoundModelOf(const FEnt& E, bool& bAlongFlight)
{
	// U-97: the name first (the wire's shape cannot tell a smoke grenade from a fragmentation one, or a GBU-12 from a Mk 82), then the shape.
	// Shape numbers: DPS MunitionShape (Unknown 0, Grenade 1, Bomb 2, Shell 3, Rocket 4, Missile 5, Bullet 6, Axe 7, Spear 8, Star 9, Arrow 10, Bag 11)
	enum : uint8 { Grenade = 1, Bomb = 2, Arrow = 10, Bag = 11, Any = 255 };
	struct FModel { const TCHAR* Name; const TCHAR* Keys[3]; uint8 Shape; bool bAlong; };
	static const FModel Models[] = {   // checked in order
		{ TEXT("Gbu12"), { TEXT("GBU-12"), TEXT("GBU12"), TEXT("PAVEWAY") }, Any, true },
		{ TEXT("Mk82Jdam"), { TEXT("JDAM"), TEXT("GBU-38"), TEXT("GBU38") }, Any, true },
		{ TEXT("Mk82"), { TEXT("MK82"), TEXT("MK 82"), TEXT("MK-82") }, Any, true },
		{ TEXT("SmokeGrenade"), { TEXT("SMOKE"), TEXT("TEAR"), nullptr }, Grenade, false },
		{ TEXT("Flashbang"), { TEXT("STUN"), TEXT("FLASH"), nullptr }, Grenade, false },
		{ TEXT("Ied"), { TEXT("IED"), nullptr, nullptr }, Any, false },
		{ TEXT("C4"), { TEXT("C4"), TEXT("EXPLOSIVECHARGE"), TEXT("EXPLOSIVE CHARGE") }, Any, false },
	};
	const FRoundLook* L = RoundLooks.Find(E.MunitionType);
	const uint8 Shape = L ? L->Shape : 0;
	const FString* NameP = TypeNames.Find(E.MunitionType);
	const FString Name = NameP ? NameP->ToUpper().Replace(TEXT("_"), TEXT(" ")) : FString();
	const FString Flat = Name.Replace(TEXT(" "), TEXT(""));
	const TCHAR* Pick = nullptr;
	for (const FModel& M : Models)
	{
		if (Pick || Name.IsEmpty() || (M.Shape != Any && M.Shape != Shape)) continue;
		for (const TCHAR* K : M.Keys)
			if (K && (Name.Contains(K) || Flat.Contains(FString(K).Replace(TEXT(" "), TEXT(""))))) { Pick = M.Name; bAlongFlight = M.bAlong; break; }
	}
	if (!Pick) switch (Shape)
	{
	case Grenade: Pick = TEXT("GrenadeF1"); break;
	case Bomb: Pick = TEXT("Mk82"); bAlongFlight = true; break;
	case Arrow: Pick = TEXT("Arrow"); bAlongFlight = true; break;
	default: break;
	}
	static TSet<int64> Told;
	if (!Told.Contains(E.MunitionType))
	{
		Told.Add(E.MunitionType);
		UE_LOG(LogHrotDpsWorld, Display, TEXT("munition type %lld (%s): shape %d -> %s"), (long long)E.MunitionType, NameP ? **NameP : TEXT("no TkbType name"), int32(Shape), Pick ? Pick : TEXT("the plain body"));
	}
	if (!Pick) return nullptr;
	if (const TObjectPtr<UStaticMesh>* M = RoundMeshes.Find(Pick)) return M->Get();
	UStaticMesh* M = LoadObject<UStaticMesh>(nullptr, *FString::Printf(TEXT("/Game/Hrot/Munitions/%s/SM_%s_Gun.SM_%s_Gun"), Pick, Pick, Pick), nullptr, LOAD_NoWarn | LOAD_Quiet);
	RoundMeshes.Add(Pick, M);
	return M;
}

AActor* UHrotDpsWorld::SpawnRound(FEnt& E, const FTransform& At)
{
	const FRoundLook* L = RoundLooks.Find(E.MunitionType);
	const bool bMissile = E.BurnSeconds > 0 || (L && L->bSmokeTrail);
	// U-19h (live: the Apache's rockets showed no rocket and no trail): what each round is drawn as, and why
	UE_LOG(LogHrotDpsWorld, Display, TEXT("round %s: munition type %lld, burn %.1f s, look %s (smoke trail %d) -> %s"), *E.Name, (long long)E.MunitionType, E.BurnSeconds,
		L ? TEXT("known") : TEXT("unknown"), L ? int32(L->bSmokeTrail) : -1, bMissile ? TEXT("missile") : TEXT("body"));
	UHrotMissileKind* Kind = nullptr;
	if (bMissile)
	{
		if (const TSoftObjectPtr<UHrotMissileKind>* K = MissileKindsByType.Find(E.MunitionType)) Kind = K->LoadSynchronous();
		if (!Kind) Kind = DefaultMissileKind.LoadSynchronous();
	}
	if (Kind)   // ⭐ a rocket / missile: the U-17g missile — its body, the motor while it burns, the smoke trail as it moves
	{
		AHrotMissile* M = AHrotMissile::SpawnMissile(GetWorld(), Kind, At);
		M->bMotor = true;
		M->Launch();   // the backblast at its tail
		E.DrawnAs = FString::Printf(TEXT("missile %s"), *Kind->GetName());
		Count(TEXT("round: missile"));
		return M;
	}
	FActorSpawnParameters P;
	P.SpawnCollisionHandlingOverride = ESpawnActorCollisionHandlingMethod::AlwaysSpawn;
	// U-97 (user: "ammo/throwable/explosives" - "now you are rendering some weird disc for arrow in flight"): its model, by the type's name, else by its
	// MunitionLook shape; at HROT's length when it gives one
	bool bAlong = false;
	if (UStaticMesh* Model = RoundModelOf(E, bAlong))
	{
		AStaticMeshActor* B = GetWorld()->SpawnActor<AStaticMeshActor>(At.GetLocation(), At.Rotator(), P);
		B->SetMobility(EComponentMobility::Movable);
		B->GetStaticMeshComponent()->SetStaticMesh(Model);
		B->GetStaticMeshComponent()->SetCollisionEnabled(ECollisionEnabled::NoCollision);
		const FVector Ext = Model->GetBoundingBox().GetSize();
		const double Longest = FMath::Max3(Ext.X, Ext.Y, Ext.Z);
		const double Scale = L && L->Length > 0 && Longest > 1.0 ? FMath::Clamp(L->Length * 100.0 / Longest, 0.25, 4.0) : 1.0;
		B->SetActorScale3D(FVector(Scale));
		E.bRoundAlongFlight = bAlong; E.bRoundQ = false;
		E.DrawnAs = FString::Printf(TEXT("round %s"), *Model->GetName());
		Count(FString::Printf(TEXT("round: %s"), *Model->GetName()));
		return B;
	}
	// a grenade, a shell: a small body of its own size (MunitionLook), at least 6 cm so it is seen
	AStaticMeshActor* B = GetWorld()->SpawnActor<AStaticMeshActor>(At.GetLocation(), At.Rotator(), P);
	B->SetMobility(EComponentMobility::Movable);
	B->GetStaticMeshComponent()->SetStaticMesh(LoadObject<UStaticMesh>(nullptr, TEXT("/Engine/BasicShapes/Sphere.Sphere")));
	B->GetStaticMeshComponent()->SetCollisionEnabled(ECollisionEnabled::NoCollision);
	const float D = FMath::Max(L && L->Diameter > 0 ? L->Diameter * 100.f : 6.f, 6.f), Len = FMath::Max(L && L->Length > 0 ? L->Length * 100.f : D, D);
	B->GetStaticMeshComponent()->SetRelativeScale3D(FVector(Len, D, D) / 100.f);
	E.DrawnAs = TEXT("round");
	Count(L && L->bTracer ? TEXT("round: tracer") : TEXT("round: body"));
	return B;
}

// ── the vehicle look, type data, the launcher (U-18f) ──

void UHrotDpsWorld::ApplyDamage(FEnt& E)
{
	// the worse of EntityState.Damage and VehicleLook (a kill or a fire = destroyed: fire, then smoke; smoking = damaged)
	const uint8 Want = FMath::Min<uint8>(FMath::Max(E.StateDamage, E.LookDamage), 2);
	if (Want == E.Damage) return;
	UE_LOG(LogHrotDpsWorld, Display, TEXT("damage: %s %s -> %d (EntityState.Damage %d, VehicleLook %d)"), *E.Name, *E.DrawnAs, int32(Want), int32(E.StateDamage), int32(E.LookDamage));   // U-90: as received
	E.Damage = Want;
	if (AHrotVehicle* V = Cast<AHrotVehicle>(E.Actor.Get())) V->SetDamage(EHrotVehicleDamage(Want));
	Count(Want == 2 ? TEXT("vehicle destroyed / burning") : Want == 1 ? TEXT("vehicle damaged / smoking") : TEXT("vehicle intact"));
}

void UHrotDpsWorld::OnVehicleLook(const FHrotDpsSample& S)
{
	const FVehicleLook& D = *static_cast<const FVehicleLook*>(S.Data);
	if (!S.bValid) return;
	FEnt& E = Ents.FindOrAdd(D.EntityId);
	const bool bKilled = D.KillKind != SimNetGateway_Protocol_DdsPlayer_KillKindNone;
	bool bPartHurt = false;
	for (uint32 I = 0; I < D.Parts._length; ++I) bPartHurt |= D.Parts._buffer[I].State != SimNetGateway_Protocol_DdsPlayer_PartConditionIntact;
	E.LookDamage = (bKilled || D.Burning) ? 2 : (D.Smoking || bPartHurt) ? 1 : 0;
	if (D.Burning && !E.bBurning) Count(TEXT("burning started"));
	E.bBurning = D.Burning;
	if (D.Airborne != E.bVehicleAirborne) Count(D.Airborne ? TEXT("vehicle took off") : TEXT("vehicle landed"));
	E.bVehicleAirborne = D.Airborne;   // gateway T-079 (HROT's Airborne.Of): the dragon's wings, a helicopter's rotors
	const uint8 Bl = uint8(D.BridgeLayer);   // gateway T-083 (HROT's BridgeLayerLook.Of)
	if (Bl != E.BridgeLayer)
	{
		static const TCHAR* Names[] = { TEXT("no span"), TEXT("carried"), TEXT("laying"), TEXT("recovering") };
		UE_LOG(LogHrotDpsWorld, Display, TEXT("bridge layer %d (%s): span %s"), D.EntityId, *E.Name, Names[FMath::Min<int32>(Bl, 3)]);
		Count(FString(TEXT("bridge layer ")) + Names[FMath::Min<int32>(Bl, 3)]);
	}
	E.BridgeLayer = Bl;
	{   // U-49 (DD-047 ⑤): the helicopter's fast ropes
		if (D.RopesOut != E.bRopesOut) { Count(D.RopesOut ? TEXT("ropes out") : TEXT("ropes in")); UE_LOG(LogHrotDpsWorld, Display, TEXT("vehicle %d (%s): ropes %s, %u anchors, %.1f m"), D.EntityId, *E.Name, D.RopesOut ? TEXT("out") : TEXT("in"), D.RopeAnchors._length, D.RopeLength); }
		E.bRopesOut = D.RopesOut; E.RopeLength = D.RopeLength;
		E.RopeAnchors.Reset();
		for (uint32 I = 0; I < D.RopeAnchors._length; ++I) E.RopeAnchors.Add(FVector3d(D.RopeAnchors._buffer[I].X, D.RopeAnchors._buffer[I].Y, D.RopeAnchors._buffer[I].Z));
	}
	{   // CE-11136 (DD-048): the display smoke - on / colour / since; a new Since or colour while on continues the trail from where it is
		if (D.DisplaySmokeOn != E.bDisplaySmoke || D.DisplaySmokeRgba != E.SmokeRgba)
		{
			Count(D.DisplaySmokeOn ? TEXT("display smoke on") : TEXT("display smoke off"));
			UE_LOG(LogHrotDpsWorld, Display, TEXT("vehicle %d (%s): display smoke %s #%08X since %.2f"), D.EntityId, *E.Name, D.DisplaySmokeOn ? TEXT("on") : TEXT("off"), D.DisplaySmokeRgba, D.DisplaySmokeSince);
		}
		if (!D.DisplaySmokeOn) E.bSmokeHasLast = false;
		E.bDisplaySmoke = D.DisplaySmokeOn; E.SmokeRgba = D.DisplaySmokeRgba; E.SmokeSince = D.DisplaySmokeSince;
	}
	{   // CE-11137 (DD-049): an air-dropped vehicle's descent and rig
		const uint8 K = uint8(D.DescentKind), Ph = uint8(D.DescentPhase);
		if (K != E.CargoKind || Ph != E.CargoPhase || D.CargoRigged != E.bCargoRigged)
		{
			Count(K == SimNetGateway_Protocol_DdsPlayer_DescentKindCargoDrop ? TEXT("cargo drop phase") : TEXT("cargo drop over"));
			UE_LOG(LogHrotDpsWorld, Display, TEXT("vehicle %d (%s): descent kind %d phase %d start %.2f open %.1f s, rigged %d, failed %d, touched down %d"), D.EntityId, *E.Name,
				int32(K), int32(Ph), D.DescentPhaseStart, D.CanopyOpenSeconds, int32(D.CargoRigged), int32(D.CargoFailedCanopies), int32(D.CargoTouchedDown));
		}
		E.CargoKind = K; E.CargoPhase = Ph; E.CargoOpenSeconds = D.CanopyOpenSeconds; E.CargoFailed = FMath::Min<uint8>(D.CargoFailedCanopies, 3);
		E.bCargoRigged = D.CargoRigged; E.bCargoTouchedDown = D.CargoTouchedDown;
		if (K != 0) E.DescentPhaseStart = D.DescentPhaseStart;   // a vehicle has no PersonState: this is its only writer
	}
	{   // U-49 (DD-046 ①): the key of its layout's BuildingPanels; TickLayouts draws it under the actor
		const FString L = UTF8_TO_TCHAR(D.Layout);
		if (L != E.Layout) { E.Layout = L; E.LayoutBuilt = -1; if (!L.IsEmpty()) UE_LOG(LogHrotDpsWorld, Display, TEXT("vehicle %d (%s): layout %s"), D.EntityId, *E.Name, *L); }
	}
	// U-71 (user 2026-12-30: "all craft with ramp start with ramp down and raising the ramp to closed state"): a ramp that HROT has never moved comes
	// as Closed with ChangedAt 0 (its Since) - in an edit session the sim clock stands at ~0, so the lerp from the OTHER end drew it down and raised it
	// when play began. HROT's own Progress says whether a change is in flight: settled (Progress == Target) ⇒ shown at its target, no animation
	auto SettledAt = [](const SimNetGateway_Protocol_DdsPlayer_OpeningLook& O) { return (O.ChangedAt <= 0.0 || FMath::Abs(O.Progress - O.TargetProgress) < 1e-3f) ? -1e9 : O.ChangedAt; };   // the contract: ChangedAt 0 = "already there"
	// U-39: the kit's hinged parts follow the vehicle's FIRST opening - 0 (the landing craft's bow ramp) or, when it has no 0, the lowest id
	// (U-49: the C-130's rear ramp is its opening 1, "ramp_rear"); a kit with no hinged part ignores it
	int32 First = -1;
	for (uint32 I = 0; I < D.Openings._length; ++I)
		if (First < 0 || D.Openings._buffer[I].OpeningId < D.Openings._buffer[First].OpeningId) First = int32(I);
	if (First >= 0)
		{
			const auto& O = D.Openings._buffer[First];
			if (!E.bHasOpening0 || O.TargetProgress != E.Open0Target) Count(O.TargetProgress > 0.5f ? TEXT("opening 0: lowering") : TEXT("opening 0: raising"));
			E.bHasOpening0 = true; E.Open0Target = O.TargetProgress; E.Open0ChangedAt = SettledAt(O); E.Open0Seconds = O.Seconds;
		}
	for (uint32 I = 0; I < D.Openings._length; ++I)   // U-68: every opening by its id (the ambulance's rear doors: one per leaf)
	{
		const auto& O = D.Openings._buffer[I];
		FEnt::FOpenIn& Q = E.Opens.FindOrAdd(O.OpeningId);
		if (Q.Target != O.TargetProgress && O.OpeningId != 0) UE_LOG(LogHrotDpsWorld, Display, TEXT("vehicle %d (%s): opening %d -> %.2f over %.1f s"), D.EntityId, *E.Name, O.OpeningId, O.TargetProgress, O.Seconds);
		Q.Target = O.TargetProgress; Q.ChangedAt = SettledAt(O); Q.Seconds = O.Seconds;
	}
	if (D.LightMask != E.LightMask) UE_LOG(LogHrotDpsWorld, Display, TEXT("vehicle %d (%s): lights mask %08X"), D.EntityId, *E.Name, D.LightMask);
	E.LightMask = D.LightMask;   // U-68: ApplyLights turns it into the kit's light kinds (the beacon)
	if (D.Siren != E.bSiren || D.EmergencyBeacon != E.bBeacon)   // U-73 (DD-051 P-2): HROT's beacon (also in LightMask) and siren, as sent
		UE_LOG(LogHrotDpsWorld, Display, TEXT("vehicle %d (%s): beacon %d siren %d"), D.EntityId, *E.Name, int32(D.EmergencyBeacon), int32(D.Siren));
	E.bSiren = D.Siren; E.bBeacon = D.EmergencyBeacon;
	ApplyLights(E);
	ApplyBridgeLayer(E);
	ApplyDamage(E);
}

void UHrotDpsWorld::ApplyBridgeLayer(FEnt& E)
{
	AActor* A = E.Actor.Get();
	UStaticMeshComponent* C = E.Span.Get();
	if (E.BridgeLayer == 0 || !A) { if (C) C->SetVisibility(false); return; }
	if (!C)
	{
		UStaticMesh* Cube = HrotLoadRooted<UStaticMesh>(TEXT("/Engine/BasicShapes/Cube.Cube"));
		if (!Cube) return;
		C = NewObject<UStaticMeshComponent>(A);
		C->SetStaticMesh(Cube);
		C->SetCollisionEnabled(ECollisionEnabled::NoCollision);
		C->SetCastShadow(true);
		if (UMaterialInterface* Base = HrotLoadRooted<UMaterialInterface>(TEXT("/Engine/BasicShapes/BasicShapeMaterial.BasicShapeMaterial")))
		{
			UMaterialInstanceDynamic* M = UMaterialInstanceDynamic::Create(Base, C);
			M->SetVectorParameterValue(TEXT("Color"), FLinearColor(0.20f, 0.22f, 0.16f));   // olive steel
			C->SetMaterial(0, M);
		}
		C->SetupAttachment(A->GetRootComponent());
		C->RegisterComponent();
		E.Span = C;
	}
	// the folded span on board: the Wolverine's two 13 m halves stacked (~13 x 4 m), the ribbon transporter's bay (~6.7 x 3 m); its size from
	// the vehicle's own bounds, so a stand-in model gets a span that fits it
	FVector Org, Ext; A->GetActorBounds(true, Org, Ext, false);
	const bool bRibbon = E.TypeId == 119;
	const float Len = bRibbon ? 670.f : 1300.f, Wid = bRibbon ? 300.f : 400.f, Thick = bRibbon ? 90.f : 60.f;
	const FVector Local = A->GetActorTransform().InverseTransformPosition(Org);
	const float Top = Local.Z + Ext.Z;   // the roof, in the actor's frame (Ext is world-axis; the vehicle stands upright)
	C->SetVisibility(true);
	C->SetRelativeScale3D(FVector(Len, Wid, Thick) / 100.f);
	if (E.BridgeLayer == 1)   // carried: flat on the back
		C->SetRelativeLocationAndRotation(FVector(Local.X, Local.Y, Top + Thick * 0.5f), FRotator::ZeroRotator);
	else   // laying / recovering: raised over the front (no progress on the wire: one launch pose for the whole state)
	{
		const float Pitch = 35.f;
		const FVector Pivot(Local.X + Ext.X * 0.8f, Local.Y, Top);
		const FVector Mid = Pivot + FRotator(Pitch, 0.f, 0.f).RotateVector(FVector(Len * 0.5f, 0.f, Thick * 0.5f));   // out and up over the bow
		C->SetRelativeLocationAndRotation(Mid, FRotator(Pitch, 0.f, 0.f));
	}
}

void UHrotDpsWorld::OnTkbType(const FHrotDpsSample& S)
{
	const FTkbType& D = *static_cast<const FTkbType*>(S.Data);
	if (!S.bValid || !D.Json) return;
	// HROT's own serialization ({tkbType, name, descriptors: [{type, partId, data}]}, PascalCase, enums as names) — only what is used:
	// the weapon mounts' categories, so PersonState.ActiveSlot says which weapon a man holds. Keys read case-insensitively (HROT adds
	// fields over time; read only what you use — the guide)
	TSharedPtr<FJsonObject> Root;
	const TSharedRef<TJsonReader<>> Reader = TJsonReaderFactory<>::Create(UTF8_TO_TCHAR(D.Json));
	if (!FJsonSerializer::Deserialize(Reader, Root) || !Root.IsValid()) { Count(TEXT("tkb type: unreadable")); return; }
	auto Field = [](const TSharedPtr<FJsonObject>& O, const TCHAR* Name) -> TSharedPtr<FJsonValue>
	{
		for (const auto& It : O->Values) if (FCString::Stricmp(*It.Key, Name) == 0) return It.Value;   // UE 5.8: the keys are TSharedString
		return nullptr;
	};
	static const TCHAR* Categories[] = { TEXT("unknown"), TEXT("smallarms"), TEXT("machinegun"), TEXT("autocannon"), TEXT("tankgun"), TEXT("atgm"),
		TEXT("mortar"), TEXT("grenade"), TEXT("bomb"), TEXT("rocket"), TEXT("howitzer"), TEXT("sam") };
	TArray<FString> Mounts, WeaponTypes;
	BombRack.Remove(D.TypeId);   // U-75: counted afresh from this record
	DoorSlots.Remove(D.TypeId);  // U-95: likewise
	bool bOutfit = false, bUniformTop = false;   // U-32: an outfit whose top options name no "Uniform" = an irregular
	const TSharedPtr<FJsonValue> Ds = Field(Root, TEXT("descriptors"));
	// CE-11089 (DD-039): a shooting-range target's face (ScoringFaceDto / ArcheryTargetDto) - its entities, waiting as "domain Other", are drawn now
	if (UHrotDpsTargets* Tg = UHrotDpsTargets::Get(this); Tg && Ds.IsValid() && Ds->Type == EJson::Array && Tg->OnType(D.TypeId, Ds->AsArray()))
		for (TPair<int32, FEnt>& It : Ents) if (It.Value.TypeId == D.TypeId && !It.Value.Actor.IsValid()) SpawnIfReady(It.Key, It.Value);
	if (Ds.IsValid() && Ds->Type == EJson::Array)
		for (const TSharedPtr<FJsonValue>& V : Ds->AsArray())
		{
			const TSharedPtr<FJsonObject> O = V->AsObject();
			const TSharedPtr<FJsonValue> T = O.IsValid() ? Field(O, TEXT("type")) : nullptr;
			if (T.IsValid() && T->AsString() == TEXT("VehicleOpeningsDto"))
			{
				// U-95: which opening is which DOOR - its name (DoorName: FrontLeft 1, FrontRight 2, RearLeft 3, RearRight 4; as a name or a number), so a
				// kit's doors follow HROT's openings whatever their ids (the traffic cars' are 1-4, the CivilianCar's 0-3)
				const TSharedPtr<FJsonValue> Data = Field(O, TEXT("data"));
				const TSharedPtr<FJsonObject> G = Data.IsValid() && Data->Type == EJson::Object ? Data->AsObject() : nullptr;
				const TSharedPtr<FJsonValue> Os = G.IsValid() ? Field(G, TEXT("openings")) : nullptr;
				static const TCHAR* Names[] = { TEXT("FrontLeft"), TEXT("FrontRight"), TEXT("RearLeft"), TEXT("RearRight") };
				if (Os.IsValid() && Os->Type == EJson::Array)
					for (const TSharedPtr<FJsonValue>& Ov : Os->AsArray())
					{
						const TSharedPtr<FJsonObject> Oo = Ov->Type == EJson::Object ? Ov->AsObject() : nullptr;
						const TSharedPtr<FJsonValue> IdV = Oo.IsValid() ? Field(Oo, TEXT("id")) : nullptr;
						const TSharedPtr<FJsonValue> NV = Oo.IsValid() ? Field(Oo, TEXT("name")) : nullptr;
						if (!IdV.IsValid() || IdV->Type != EJson::Number || !NV.IsValid()) continue;
						int32 Slot = -1;
						if (NV->Type == EJson::Number) Slot = int32(NV->AsNumber()) - 1;
						else if (NV->Type == EJson::String) for (int32 K = 0; K < 4; ++K) if (NV->AsString() == Names[K]) Slot = K;
						if (Slot >= 0 && Slot < 4) DoorSlots.FindOrAdd(D.TypeId).Add(int32(IdV->AsNumber()), Slot);
					}
				if (const TMap<int32, int32>* M = DoorSlots.Find(D.TypeId))
					UE_LOG(LogHrotDpsWorld, Display, TEXT("type %lld (%s): %d named doors"), D.TypeId, *FString(UTF8_TO_TCHAR(D.Name ? D.Name : "")), M->Num());
				continue;
			}
			if (T.IsValid() && T->AsString() == TEXT("BodyGeometryDto"))
			{
				// where the position IS (ReferencePoint: GroundCentre = on the ground, CentreOfGravity = the feet are the GroundContacts below it);
				// HROT's rule is BodyGeometry.RestingHeight: the lowest contact's z
				const TSharedPtr<FJsonValue> Data = Field(O, TEXT("data"));
				const TSharedPtr<FJsonObject> G = Data.IsValid() && Data->Type == EJson::Object ? Data->AsObject() : nullptr;
				const TSharedPtr<FJsonValue> Ref = G.IsValid() ? Field(G, TEXT("referencePoint")) : nullptr;
				const bool bCg = Ref.IsValid() && (Ref->Type == EJson::String ? Ref->AsString() == TEXT("CentreOfGravity") : Ref->Type == EJson::Number && int32(Ref->AsNumber()) == 1);
				const TSharedPtr<FJsonValue> Cs = G.IsValid() ? Field(G, TEXT("groundContacts")) : nullptr;
				double Lowest = 0; bool bAny = false;
				if (bCg && Cs.IsValid() && Cs->Type == EJson::Array)
					for (const TSharedPtr<FJsonValue>& C : Cs->AsArray())
						if (const TSharedPtr<FJsonValue> Z = C->Type == EJson::Object ? Field(C->AsObject(), TEXT("z")) : nullptr; Z.IsValid() && Z->Type == EJson::Number)
						{ Lowest = bAny ? FMath::Min(Lowest, Z->AsNumber()) : Z->AsNumber(); bAny = true; }
				if (bAny && Lowest < 0)
				{
					RestDropCm.Add(D.TypeId, float(Lowest * 100.0));
					UE_LOG(LogHrotDpsWorld, Display, TEXT("type %lld (%s): centre of gravity, feet %.2f m below"), D.TypeId, *FString(UTF8_TO_TCHAR(D.Name ? D.Name : "")), -Lowest);
					Count(TEXT("tkb type: CG body"));
				}
				else RestDropCm.Remove(D.TypeId);
				continue;
			}
			if (T.IsValid() && T->AsString() == TEXT("OutfitDto"))
			{
				// U-32 — HROT's wardrobe (OutfitDto.Top.Options[].Kind): OF-11 says an irregular's top is never a "Uniform"
				const TSharedPtr<FJsonValue> Data = Field(O, TEXT("data"));
				const TSharedPtr<FJsonValue> Top = Data.IsValid() && Data->Type == EJson::Object ? Field(Data->AsObject(), TEXT("top")) : nullptr;
				const TSharedPtr<FJsonValue> Opts = Top.IsValid() && Top->Type == EJson::Object ? Field(Top->AsObject(), TEXT("options")) : nullptr;
				if (Opts.IsValid() && Opts->Type == EJson::Array)
					for (const TSharedPtr<FJsonValue>& Op : Opts->AsArray())
						if (const TSharedPtr<FJsonValue> K = Op->Type == EJson::Object ? Field(Op->AsObject(), TEXT("kind")) : nullptr; K.IsValid() && K->Type == EJson::String)
						{ bOutfit = true; if (K->AsString() == TEXT("Uniform")) bUniformTop = true; }
				continue;
			}
			if (T.IsValid() && T->AsString() == TEXT("VehicleLightsDto"))
			{
				// U-73 (gateway DD-051 P-4, T-117): HROT's EFFECTIVE light groups (the class's merged with the type's), in Id order, Kind by name; bit i of LightMask = the i-th of them.
				// HROT's EmergencyBeacon is the kits' "Beacon" (U-68); every other kind keeps HROT's name
				const TSharedPtr<FJsonValue> Data = Field(O, TEXT("data"));
				const TSharedPtr<FJsonValue> Ls = Data.IsValid() && Data->Type == EJson::Object ? Field(Data->AsObject(), TEXT("lights")) : nullptr;
				TArray<FName> Kinds;
				if (Ls.IsValid() && Ls->Type == EJson::Array)
					for (const TSharedPtr<FJsonValue>& Lg : Ls->AsArray())
					{
						const TSharedPtr<FJsonObject> G = Lg->Type == EJson::Object ? Lg->AsObject() : nullptr;
						const TSharedPtr<FJsonValue> Id = G.IsValid() ? Field(G, TEXT("id")) : nullptr, Kd = G.IsValid() ? Field(G, TEXT("kind")) : nullptr;
						if (!Id.IsValid() || Id->Type != EJson::Number || !Kd.IsValid() || Kd->Type != EJson::String) continue;
						// ⚠ measured live (lc-beacon): the police car's groups are Id 1, 2, 3, 4, 9 and HROT lit bit 4 for its beacon - the bit is the group's
						// PLACE in the id-ordered list (HROT LightRuleSystem.MaskOf: mask |= 1u << i over the list; VehicleLightsCatalog "in id order = the bit
						// order of OnMask"), NOT its Id as the DPS guide says (noted to the gateway)
						if (Kinds.Num() >= 32) break;
						Kinds.Add(Kd->AsString() == TEXT("EmergencyBeacon") ? FName(TEXT("Beacon")) : FName(*Kd->AsString()));
					}
				FString Txt; for (int32 I = 0; I < Kinds.Num(); ++I) if (!Kinds[I].IsNone()) Txt += FString::Printf(TEXT(" %d=%s"), I, *Kinds[I].ToString());
				UE_LOG(LogHrotDpsWorld, Display, TEXT("type %lld (%s): light groups%s"), D.TypeId, *FString(UTF8_TO_TCHAR(D.Name ? D.Name : "")), *Txt);
				Count(TEXT("tkb type: light groups"));
				LightGroupKinds.Add(D.TypeId, Kinds);
				for (TPair<int32, FEnt>& It : Ents) if (It.Value.TypeId == D.TypeId) { It.Value.LightMaskShown = 0xFFFFFFFFu; ApplyLights(It.Value); }
				continue;
			}
			// U-102 (user, live lc-showcase-shoplifter: the officer on the prisoner's seat, and in the review "sometimes there was prisoner, sometimes the
			// policeman driver sitting on the rear seat - seems like client has its own memory"): the type's own seat points (CarrierDefDto.Seats,
			// HROT's frame m: x forward, y LEFT) - a seat index is drawn on the kit seat NEAREST its point, from the type alone (the same after a seek)
			if (T.IsValid() && T->AsString() == TEXT("CarrierDefDto"))
			{
				const TSharedPtr<FJsonValue> Data = Field(O, TEXT("data"));
				const TSharedPtr<FJsonValue> Ss = Data.IsValid() && Data->Type == EJson::Object ? Field(Data->AsObject(), TEXT("seats")) : nullptr;
				TArray<FVector>& Pts = TypeSeats.FindOrAdd(D.TypeId); Pts.Reset();
				if (Ss.IsValid() && Ss->Type == EJson::Array)
					for (const TSharedPtr<FJsonValue>& Sv : Ss->AsArray())
					{
						const TSharedPtr<FJsonObject> So = Sv->AsObject();
						auto Num = [&](const TCHAR* K) { const TSharedPtr<FJsonValue> V = So.IsValid() ? Field(So, K) : nullptr; return V.IsValid() && V->Type == EJson::Number ? V->AsNumber() : 0.0; };
						Pts.Add(FVector(Num(TEXT("x")) * 100.0, -Num(TEXT("y")) * 100.0, Num(TEXT("z")) * 100.0));   // the kit's frame: cm, +y RIGHT
					}
				continue;
			}
			if (!T.IsValid() || T->AsString() != TEXT("WeaponSuiteDto")) continue;
			const TSharedPtr<FJsonValue> Data = Field(O, TEXT("data"));
			const TSharedPtr<FJsonValue> Ms = Data.IsValid() && Data->Type == EJson::Object ? Field(Data->AsObject(), TEXT("mounts")) : nullptr;
			if (!Ms.IsValid() || Ms->Type != EJson::Array) continue;
			for (const TSharedPtr<FJsonValue>& M : Ms->AsArray())
			{
				const TSharedPtr<FJsonValue> C = M->Type == EJson::Object ? Field(M->AsObject(), TEXT("category")) : nullptr;
				FString Cat = TEXT("unknown");
				if (C.IsValid() && C->Type == EJson::String) Cat = C->AsString().ToLower();
				else if (C.IsValid() && C->Type == EJson::Number) { const int32 N = int32(C->AsNumber()); if (N >= 0 && N < UE_ARRAY_COUNT(Categories)) Cat = Categories[N]; }
				Mounts.Add(Cat);
				const TSharedPtr<FJsonValue> Wt = Field(M->AsObject(), TEXT("weaponType"));   // U-97: HROT's name for the weapon ("M4_Carbine", "PKM_LMG")
				WeaponTypes.Add(Wt.IsValid() && Wt->Type == EJson::String ? Wt->AsString() : FString());
				// U-102 (user, live lc-showcase-street-robbery: "the robber was showing a machine gun floating above his head while he was holding a pistol"):
				// a weapon ITEM (the "Pistol (pick-up)" type: a gunner seat for whoever holds it) says its look on its mount - a hand weapon is drawn as one
				if (const TSharedPtr<FJsonValue> Ap = Field(M->AsObject(), TEXT("appearance")); Ap.IsValid() && Ap->Type == EJson::Object)
					if (const TSharedPtr<FJsonValue> Lk = Field(Ap->AsObject(), TEXT("look")); Lk.IsValid() && Lk->Type == EJson::String)
					{
						static const TCHAR* const Hand[] = { TEXT("Pistol"), TEXT("Rifle"), TEXT("Carbine"), TEXT("Shotgun"), TEXT("Smg"), TEXT("Sniper") };
						for (const TCHAR* H : Hand) if (Lk->AsString().Equals(H, ESearchCase::IgnoreCase)) HandWeaponTypes.Add(D.TypeId);
					}
				if (Cat == TEXT("bomb"))   // U-75: the drop rack's rounds
					if (const TSharedPtr<FJsonValue> Am = Field(M->AsObject(), TEXT("ammunition")); Am.IsValid() && Am->Type == EJson::Number)
						BombRack.Add(D.TypeId, BombRack.FindRef(D.TypeId) + int32(Am->AsNumber()));
			}
		}
	MountCategories.Add(D.TypeId, Mounts);
	MountWeaponTypes.Add(D.TypeId, WeaponTypes);
	TypeNames.Add(D.TypeId, FString(UTF8_TO_TCHAR(D.Name ? D.Name : "")));
	// U-32 — an irregular type: its soldiers get an insurgent body; one already drawn with another body (spawned before this record came) is re-spawned
	const bool bIrregular = bOutfit && !bUniformTop;
	const bool bWas = IrregularTypes.Contains(D.TypeId);
	if (bIrregular) IrregularTypes.Add(D.TypeId); else IrregularTypes.Remove(D.TypeId);
	if (bIrregular != bWas)
	{
		if (bIrregular) Count(TEXT("tkb type: irregular"));
		for (TPair<int32, FEnt>& It : Ents)
			if (It.Value.TypeId == D.TypeId && It.Value.Domain == SimNetGateway_Protocol_DdsPlayer_DomainPerson && It.Value.Actor.IsValid() && It.Value.Kit.Get() != KitOfPerson(It.Key, It.Value))
			{
				It.Value.Actor->Destroy(); It.Value.Actor = nullptr; It.Value.Kit = nullptr;
				SpawnIfReady(It.Key, It.Value);
				Count(TEXT("person re-dressed (irregular)"));
			}
	}
	Count(TEXT("tkb type"));
}

void UHrotDpsWorld::DrawStreams(double SimNow)
{
	// HROT's FireStreams.Dashes, ported 1:1 (Hrot.Look/Effects/FireStreams.cs): for Window s after the shot, dashes DashLength long every
	// Spacing, from the gun's muzzle NOW toward where it aimed, the head running out at Speed, reach ≤ MaxLength, fading 1 → 0
	constexpr double Window = 0.35, Spacing = 500, DashLength = 180, Speed = 90000, MaxLength = 50000, Along = 30000;   // cm
	UHrotShotRenderer* R = UHrotShotRenderer::Get(GetWorld());
	for (int32 I = Streams.Num() - 1; I >= 0; --I)
	{
		const FStream& S = Streams[I];
		const double Since = SimNow - S.Born;
		if (Since > Window) { Streams.RemoveAtSwap(I); continue; }
		if (Since < 0 || !R) continue;
		FVector Muzzle = S.Origin, Forward = S.Along;
		if (const FEnt* E = Ents.Find(S.Shooter))   // a turning turret carries its stream with it
		{
			FTransform M;
			if (AHrotVehicle* V = Cast<AHrotVehicle>(E->Actor.Get()); V && V->Kit && !V->Kit->Muzzle.IsNearlyZero()) { M = V->MuzzleTransform(); Muzzle = M.GetLocation(); }
			else if (E->bHasPerson && MuzzleOfPerson(E->Actor.Get(), M)) Muzzle = M.GetLocation();
			else if (S.Carry == 1 && E->Actor.IsValid()) Muzzle = E->Actor->GetActorTransform().TransformPosition(S.Local);
			else if (S.Carry == 2) Muzzle = HrotDpsMotion::ToUnreal(E->Shown.P + E->Shown.Q.RotateVector(S.LocalM), OriginCm);
		}
		const FVector Line = S.Toward.IsZero() ? FVector::ZeroVector : S.Toward - Muzzle;
		double Reach = Line.Size();
		const FVector D = Reach > 50 ? Line / Reach : Forward;
		Reach = Reach > 50 ? FMath::Min(Reach, MaxLength) : Along;
		const double Front = FMath::Min(Reach, Since * Speed + Spacing);
		const double Phase = FMath::Fmod(Since * Speed, Spacing);
		const float Strength = float(1.0 - Since / Window);
		for (double Dd = Phase; Dd < Front; Dd += Spacing)
			R->AddDash(Muzzle + D * Dd, Muzzle + D * FMath::Min(Dd + DashLength, Front), Strength);
	}
}

UAnimSequence* UHrotDpsWorld::CrowdClip(const USkeletalMeshComponent* Leader, FName Role, int32 Id, float& OutWalkSpeed)
{
	// the build from the leader mesh's own name: [m|f]_tal_[nrw|unw|ovw]_… -> the pack's set MTN / MTU / MTO / FTN / FTU / FTO
	if (!Leader || !Leader->GetSkinnedAsset()) return nullptr;
	const FString Mesh = Leader->GetSkinnedAsset()->GetName();
	{   // U-101 B diagnostic: the outfit's own props (a cup, a bag) - what they are and where they hang, once per actor
		static TSet<const AActor*> Said;
		if (const AActor* Ow = Leader->GetOwner(); Ow && !Said.Contains(Ow) && Said.Num() < 12)
		{
			Said.Add(Ow);
			TInlineComponentArray<UPrimitiveComponent*> Cs(Ow);
			for (const UPrimitiveComponent* C : Cs)
				if (const UStaticMeshComponent* Sm = Cast<UStaticMeshComponent>(C); Sm && Sm->GetStaticMesh())
					UE_LOG(LogHrotDpsWorld, Display, TEXT("crowd prop: %s %s on %s socket %s visible %d"), *Ow->GetName(), *Sm->GetStaticMesh()->GetName(),
						Sm->GetAttachParent() ? *Sm->GetAttachParent()->GetName() : TEXT("-"), *Sm->GetAttachSocketName().ToString(), int32(Sm->IsVisible()));
		}
	}
	if (Mesh.Len() < 10 || Mesh.Mid(1, 5) != TEXT("_tal_")) return nullptr;
	const TCHAR Sex = FChar::ToUpper(Mesh[0]);
	const FString Build = Mesh.Mid(6, 3);
	const TCHAR W = Build == TEXT("nrw") ? TEXT('N') : Build == TEXT("unw") ? TEXT('U') : Build == TEXT("ovw") ? TEXT('O') : 0;
	if ((Sex != TEXT('M') && Sex != TEXT('F')) || !W) return nullptr;
	const FString Set = FString::Printf(TEXT("%cT%c"), Sex, W);
	static const TMap<FName, TArray<const TCHAR*>> Names = {   // both sexes' names (they differ), tried in order; missing ones are skipped
		{ TEXT("Unarmed.Stand.Idle"), { TEXT("N_Idle"), TEXT("N_Idle_B"), TEXT("N_Idle_C"), TEXT("N_Idle_D"), TEXT("N_Idle_E"), TEXT("N_Idle_Base"), TEXT("N_Idle_VarA"), TEXT("N_Idle_VarB"), TEXT("N_Idle_VarC"), TEXT("N_Idle_VarD") } },
		{ TEXT("Unarmed.Stand.Walk"), { TEXT("N_Walk_F"), TEXT("N_Walk_F_VarA"), TEXT("N_Walk_F_VarB"), TEXT("N_Walk_F_VarE"), TEXT("N_Walk_F_VarF") } },
		{ TEXT("Phone"), { TEXT("Phone_Talk_A"), TEXT("CellPhoneIdle_1") } },
		{ TEXT("Phone.1"), { TEXT("Phone_Talk_A"), TEXT("CellPhoneIdle_1") } } };
	const TArray<const TCHAR*>* Want = Names.Find(Role);
	if (!Want) return nullptr;
	const FString Key = Set + TEXT("|") + Role.ToString();
	TArray<TObjectPtr<UAnimSequence>>* Got = CrowdClips.Find(Key);
	if (!Got)
	{
		Got = &CrowdClips.Add(Key);
		for (const TCHAR* N : *Want)
			for (int32 Dir = 0; Dir < 2; ++Dir)   // the build's set, then the Loco folder itself (MTN's walks)
			{
				const FString Sub = Dir == 0 ? Set + TEXT("_Set/") : FString();
				const FString Path = FString::Printf(TEXT("/Game/CitySampleCrowd/Character/Anims/Loco/%s%s_%s.%s_%s"), *Sub, *Set, N, *Set, N);
				if (UAnimSequence* A = LoadObject<UAnimSequence>(nullptr, *Path, nullptr, LOAD_NoWarn | LOAD_Quiet)) { Got->AddUnique(A); CrowdClipsHeld.AddUnique(A); break; }
			}
		UE_LOG(LogHrotDpsWorld, Display, TEXT("crowd clips: %s %s - %d of the pack's own"), *Set, *Role.ToString(), Got->Num());
	}
	if (Got->Num() == 0) return nullptr;
	UAnimSequence* Clip = (*Got)[Id % Got->Num()];   // by his id: a crowd is not in step
	if (Role == FName(TEXT("Unarmed.Stand.Walk")))
	{
		// its natural speed from its own root travel over one loop (m/s); in place ⇒ a walker's 1.3 m/s
		FTransform R0, R1;
		Clip->GetBoneTransform(R0, FSkeletonPoseBoneIndex(0), FAnimExtractContext(0.0), false);
		Clip->GetBoneTransform(R1, FSkeletonPoseBoneIndex(0), FAnimExtractContext(double(Clip->GetPlayLength())), false);
		const double D = FVector::Dist2D(R0.GetTranslation(), R1.GetTranslation()) / 100.0;
		OutWalkSpeed = D > 0.3 ? float(D / FMath::Max(0.1f, Clip->GetPlayLength())) : 1.3f;
	}
	return Clip;
}

const HrotDpsPeople::FGunLook* UHrotDpsWorld::GunLookOf(const FEnt& E) const
{
	// U-97: the selected mount's name; with the slot out of range, his first named small-arm mount (as the armed test above takes "any he has")
	const TArray<FString>* W = MountWeaponTypes.Find(E.TypeId);
	if (!W) return nullptr;
	if (W->IsValidIndex(E.ActiveSlot)) return HrotDpsPeople::GunLookFor((*W)[E.ActiveSlot]);
	for (const FString& N : *W) if (const HrotDpsPeople::FGunLook* G = HrotDpsPeople::GunLookFor(N)) return G;
	return nullptr;
}

bool UHrotDpsWorld::NoLeftHand() { static const bool b = FParse::Param(FCommandLine::Get(), TEXT("HrotIgNoLeftHand")); return b; }   // U-104 G: the lab's before / after

bool UHrotDpsWorld::IsPlacedCharge(int64 TypeId) const
{
	// every mount a throw / charge and one of them a CHARGE by HROT's name ("explosive_charge", an IED) - not a grenadier's hand grenades
	const TArray<FString>* Cats = MountCategories.Find(TypeId);
	const TArray<FString>* WTs = MountWeaponTypes.Find(TypeId);
	if (!Cats || !WTs || Cats->Num() == 0) return false;
	for (const FString& C : *Cats) if (C != TEXT("grenade")) return false;
	for (const FString& W : *WTs) if (W.Contains(TEXT("charge"), ESearchCase::IgnoreCase) || W.Contains(TEXT("ied"), ESearchCase::IgnoreCase)) return true;
	return false;
}

UStaticMesh* UHrotDpsWorld::GunMeshOf(const HrotDpsPeople::FGunLook& G)
{
	// loaded once and held (a mesh loaded on demand and held by nothing is collected - the U-77 trap)
	if (const TObjectPtr<UStaticMesh>* M = GunMeshes.Find(G.Name)) return M->Get();
	UStaticMesh* M = LoadObject<UStaticMesh>(nullptr, G.Mesh, nullptr, LOAD_NoWarn | LOAD_Quiet);
	if (!M) UE_LOG(LogHrotDpsWorld, Warning, TEXT("gun %s: no model at %s - the kit's own weapon is drawn"), G.Name, G.Mesh);
	GunMeshes.Add(G.Name, M);
	return M;
}

bool UHrotDpsWorld::HoldsTube(const FEnt& E, double Real) const
{
	// the mount his ActiveSlot selects is a rocket or an ATGM (the type's WeaponSuiteDto) — or, with no type data, he fired one just now
	if (const TArray<FString>* M = MountCategories.Find(E.TypeId))
		if (M->IsValidIndex(E.ActiveSlot)) return (*M)[E.ActiveSlot] == TEXT("rocket") || (*M)[E.ActiveSlot] == TEXT("atgm");
	return E.RocketFiredAt >= 0 && Real - E.RocketFiredAt < 1.5;
}

// ── people (U-18d) ──

void UHrotDpsWorld::OnPersonState(const FHrotDpsSample& S)
{
	const FPerson& D = *static_cast<const FPerson*>(S.Data);
	if (!S.bValid) return;   // a person that is gone goes with its Entity / EntityState
	Clock.OnSample(D.SimTime, RealNow());
	FEnt& E = Ents.FindOrAdd(D.EntityId);
	HrotDpsPeople::FIn& P = E.Person;
	P.Stance = uint8(D.Stance); P.TargetStance = uint8(D.TargetStance); P.StanceFrom = uint8(D.StanceFrom);
	P.StanceChangedAt = D.StanceChangedAt; P.StanceSeconds = D.StanceSeconds;
	if (uint8(D.Injury) == HrotDpsPeople::InjuryIncapacitated && P.Injury != HrotDpsPeople::InjuryIncapacitated)   // U-69: when he went down; U-70: how
	{
		P.DownSince = FMath::Max(D.SimTime, 1e-3);   // ⚠ > 0 IS "down": a man authored down at the start (sim 0) read as not down (measured 2026-12-30)
		P.bDownMoving = E.Person.Speed > 0.5f;   // walking or faster
		P.bDownProne = uint8(D.Stance) == HrotDpsPeople::Prone;   // ⚠ was inside the comment above (never set): a man down from prone lay face UP
		P.bDownCasualty = uint8(D.CivilianMode) == HrotDpsPeople::CivCasualty;
		UE_LOG(LogHrotDpsWorld, Display, TEXT("person %d down: moving %d (%.1f m/s) prone %d casualty %d"), D.EntityId, int32(P.bDownMoving), E.Person.Speed, int32(P.bDownProne), int32(P.bDownCasualty));
	}
	// U-76 (user 2026-12-30: "when character is laying on back wounded and it dies, it goes into face down pose which turns him wildly"): dying where
	// he LIES, he stays on the side he lies on - face down (he fell forward or from prone) or on his back
	if (uint8(D.Injury) == HrotDpsPeople::InjuryDead && P.Injury == HrotDpsPeople::InjuryIncapacitated && P.DownSince > 0)
		P.DeadLying = (P.bDownMoving || P.bDownProne) ? HrotDpsPeople::LyingFaceDown : HrotDpsPeople::LyingFaceUp;
	else if (uint8(D.Injury) != HrotDpsPeople::InjuryDead) P.DeadLying = 0;
	if (uint8(D.Injury) == HrotDpsPeople::InjuryDead && P.Injury != HrotDpsPeople::InjuryDead) P.DeadAt = FMath::Max(D.SimTime, 1e-3);   // U-79
	else if (uint8(D.Injury) != HrotDpsPeople::InjuryDead) P.DeadAt = 0;
	if (uint8(D.Injury) != HrotDpsPeople::InjuryIncapacitated) P.DownSince = 0;
	if (uint8(D.CarryMode) != P.CarryMode) UE_LOG(LogHrotDpsWorld, Display, TEXT("person %d: carry mode %d (other %d)"), D.EntityId, int32(D.CarryMode), D.CarryOtherId);
	{   // U-81: the pistol comes into his hand - a draw from then (not on his first sample: authored with it drawn, he does not draw it)
		const bool bPistolNow = uint8(D.Held) == HrotDpsPeople::HeldWeapon && uint8(D.HeldLook) == HrotDpsPeople::HeldLookPistol;
		const bool bPistolWas = P.Held == HrotDpsPeople::HeldWeapon && P.HeldLook == HrotDpsPeople::HeldLookPistol;
		if (bPistolNow && !bPistolWas && P.EntityId != 0) { P.DrawAt = D.SimTime; Count(TEXT("pistol: drawn")); }
		else if (!bPistolNow) P.DrawAt = 0;
	}
	P.CarryMode = uint8(D.CarryMode); P.EntityId = D.EntityId;   // U-69
	{   // U-75: who carries whom - since when; a casualty no longer Carried is laid down (the clip's second part)
		const uint8 Role = uint8(D.CarryRole);
		if (Role != P.CarryRole)
		{
			UE_LOG(LogHrotDpsWorld, Display, TEXT("person %d: carry role %d -> %d (other %d)"), D.EntityId, int32(P.CarryRole), int32(Role), D.CarryOtherId);
			// put down: BOTH men play the matched Tender Placement pair from now (U-75 b); the casualty stays drawn on his carrier for it
			if ((P.CarryRole == HrotDpsPeople::CarryRoleCarried || P.CarryRole == HrotDpsPeople::CarryRoleCarrying) && Role != P.CarryRole)
			{ P.PutDownAt = D.SimTime; P.PutDownRole = P.CarryRole; E.PutDownOtherId = E.CarryOtherId; }
			if (Role == HrotDpsPeople::CarryRoleCarried || Role == HrotDpsPeople::CarryRoleCarrying) P.PutDownAt = 0;
			P.CarrySince = D.SimTime;
			Count(FString::Printf(TEXT("carry role %d"), int32(Role)));
		}
		P.CarryRole = Role; E.CarryOtherId = D.CarryOtherId;
	}
	P.CivilianMode = uint8(D.CivilianMode);   // U-70
	P.Fear = D.Fear; P.Anger = D.Anger;   // U-83
	if (uint8(D.Held) == HrotDpsPeople::HeldThrowable && P.Held != HrotDpsPeople::HeldThrowable && P.EntityId != 0) P.StoneAt = D.SimTime;   // U-85: picked a stone up
	P.Posture = uint8(D.Posture); P.Held = uint8(D.Held); P.Injury = uint8(D.Injury); P.Gesture = uint8(D.Gesture);
	P.HeldLook = uint8(D.HeldLook);   // U-77
	{   // U-86: the use action and since when it runs; its target a vehicle (an entity with no person)
		const uint8 Act = uint8(D.Action), AS = uint8(D.ActionState);
		if (AS == HrotDpsPeople::ActionRunning && (Act != P.Action || P.ActionState != HrotDpsPeople::ActionRunning)) P.ActionSince = D.SimTime;
		P.Action = Act; P.ActionState = AS;
		const FEnt* T = D.ActionTargetId ? Ents.Find(D.ActionTargetId) : nullptr;
		P.bActionOnVehicle = T && !T->bHasPerson; P.ActionTargetId = D.ActionTargetId;
		if (AS == HrotDpsPeople::ActionRunning && P.bActionOnVehicle && (Act == HrotDpsPeople::ActionEmbark || Act == HrotDpsPeople::ActionDisembark))
			Count(Act == HrotDpsPeople::ActionEmbark ? TEXT("car: getting in") : TEXT("car: getting out"));
	}
	{   // U-78: knocked down - when it began (the first sample that says so); a new knockdown (a later time while down) keeps its start
		const double Until = D.KnockedDownUntil;
		if (Until > D.SimTime && !(P.KnockedDownUntil > D.SimTime)) { P.KnockAt = D.SimTime; Count(TEXT("knocked down")); UE_LOG(LogHrotDpsWorld, Display, TEXT("person %d knocked down for %.1f s"), D.EntityId, Until - D.SimTime); }
		P.KnockedDownUntil = Until;
	}
	P.bInSeat = D.SeatVehicleId != 0 && P.CarryRole != HrotDpsPeople::CarryRoleCarried; P.bSeatExposed = D.SeatExposed && !E.bNoDrawnSeat;   // U-75: a carried man is in arms, not inside   // live 2026-12-11: no drawn seat for him ⇒ inside (UpdateRiding)
	if (D.Swimming != P.bSwimming) { Count(D.Swimming ? TEXT("swimming: in") : TEXT("swimming: out")); UE_LOG(LogHrotDpsWorld, Display, TEXT("swimming: person %d %s"), D.EntityId, D.Swimming ? TEXT("in the water") : TEXT("out of it")); }
	P.bSwimming = D.Swimming;   // U-43 (DD-045 §10)
	if (uint8(D.DescentKind) != P.DescentKind || uint8(D.DescentPhase) != P.DescentPhase)   // U-49 (DD-047): on change only
	{
		static const TCHAR* Kinds[] = { TEXT("none"), TEXT("fast rope"), TEXT("static line"), TEXT("free fall"), TEXT("ejection") };
		Count(FString::Printf(TEXT("descent: %s phase %d"), Kinds[FMath::Min<int32>(int32(D.DescentKind), 4)], int32(D.DescentPhase)));
		UE_LOG(LogHrotDpsWorld, Display, TEXT("descent: person %d kind %d phase %d canopy %d start %.2f anchor %d/%d open %.2f s"), D.EntityId, int32(D.DescentKind),
			int32(D.DescentPhase), int32(D.Canopy), D.DescentPhaseStart, D.DescentAnchorId, int32(D.DescentAnchorIndex), D.CanopyOpenSeconds);
	}
	P.DescentKind = uint8(D.DescentKind); P.DescentPhase = uint8(D.DescentPhase); P.Canopy = uint8(D.Canopy); P.CanopyOpenSeconds = D.CanopyOpenSeconds;
	E.DescentPhaseStart = D.DescentPhaseStart;
	{   // U-42 (DD-045): his crossing - the guide: take the FIRST LinkStart of a crossing (it may differ by float rounding between samples)
		const uint8 K = uint8(D.LinkKind);
		const FVector3d From(D.LinkFrom.X, D.LinkFrom.Y, D.LinkFrom.Z), To(D.LinkTo.X, D.LinkTo.Y, D.LinkTo.Z);
		const bool bSame = K == P.LinkKind && From.Equals(P.LinkFrom, 1e-3) && To.Equals(P.LinkTo, 1e-3) && FMath::IsNearlyEqual(D.LinkDuration, P.LinkDuration, 1e-3f);
		if (!bSame || K == 0) { P.LinkStart = D.LinkStart; if (K != 0) Count(K == HrotDpsPeople::LinkLadder ? TEXT("crossing: ladder") : TEXT("crossing: climb")); }
		if (!bSame)   // one line per crossing (its start and its end): what HROT sent - the IG draws from exactly this
			UE_LOG(LogHrotDpsWorld, Display, TEXT("crossing: person %d kind %d from (%.2f, %.2f, %.2f) to (%.2f, %.2f, %.2f) start %.2f duration %.2f, stance %d target %d"),
				D.EntityId, int32(K), From.X, From.Y, From.Z, To.X, To.Y, To.Z, D.LinkStart, D.LinkDuration, int32(D.Stance), int32(D.TargetStance));
		P.LinkKind = K; P.LinkFrom = From; P.LinkTo = To; P.LinkDuration = D.LinkDuration;
		if (!bSame && (K == HrotDpsPeople::LinkEnterVehicle || K == HrotDpsPeople::LinkExitVehicle))   // U-89: a boarding crossing's door and side, as sent
			UE_LOG(LogHrotDpsWorld, Display, TEXT("boarding: person %d %s door %d side %d vehicle %d (seat vehicle %d, action target %d)"), D.EntityId,
				K == HrotDpsPeople::LinkEnterVehicle ? TEXT("in") : TEXT("out"), int32(D.LinkOpeningId), int32(D.LinkSide), D.LinkVehicleId, D.SeatVehicleId, D.ActionTargetId);
		P.LinkOpeningId = D.LinkOpeningId; P.LinkSide = uint8(D.LinkSide);   // U-89 (DD-053)
		P.LinkVehicleId = D.LinkVehicleId;   // U-89 b (DD-053 §9, T-124)
	}
	E.ActiveSlot = D.ActiveSlot;
	E.bPersonBurning = D.Burning;
	if (E.SeatVehicleId != D.SeatVehicleId || E.SeatIndex != D.SeatIndex)   // the drive check (2026-11-23): who sits where, on change only
		UE_LOG(LogHrotDpsWorld, Display, TEXT("seat: person %d -> vehicle %d seat %d role %d exposed %d"), D.EntityId, D.SeatVehicleId, int32(D.SeatIndex), int32(D.SeatRole), D.SeatExposed ? 1 : 0);
	E.SeatVehicleId = D.SeatVehicleId; E.SeatIndex = D.SeatIndex;
	if (E.AboardVehicleId != D.AboardVehicleId)   // U-49: on change only
	{
		Count(D.AboardVehicleId ? TEXT("aboard: on") : TEXT("aboard: off"));
		UE_LOG(LogHrotDpsWorld, Display, TEXT("aboard: person %d -> vehicle %d at (%.2f, %.2f, %.2f)"), D.EntityId, D.AboardVehicleId, D.AboardLocal.X, D.AboardLocal.Y, D.AboardLocal.Z);
	}
	E.AboardVehicleId = D.AboardVehicleId; E.AboardLocal = FVector3d(D.AboardLocal.X, D.AboardLocal.Y, D.AboardLocal.Z); E.AboardYaw = D.AboardYaw;
	E.bHasPerson = true;
}

void UHrotDpsWorld::OnPersonAim(const FHrotDpsSample& S)
{
	const FPersonAim& D = *static_cast<const FPersonAim*>(S.Data);
	if (!S.bValid) return;
	FEnt& E = Ents.FindOrAdd(D.EntityId);
	E.AimTargetId = D.AimTargetId;
	E.AimPoint = FVector3d(D.AimPoint.X, D.AimPoint.Y, D.AimPoint.Z);
}

AActor* UHrotDpsWorld::SpawnPerson(FEnt& E, const FTransform& At)
{
	UHrotPersonKit* K = E.Kit.IsValid() ? E.Kit.Get() : PersonKit.Get();
	if (!K) return nullptr;
	E.Kit = K;
	UWorld* W = GetWorld();
	AActor* A = nullptr;
	// the kit's measured offsets: the actor goes at feet − ZOffset, turned so the mesh (+Y forward, turned YawOffset on its actor) faces
	// the heading — kept on the entity, applied by Place every frame
	E.MeshYaw = -90.f - K->YawOffset;
	E.MeshZ = -K->ZOffset;
	FTransform T = At;
	T.SetRotation(T.GetRotation() * FQuat(FVector::UpVector, FMath::DegreesToRadians(E.MeshYaw)));
	T.AddToTranslation(FVector(0, 0, E.MeshZ));
	if (UClass* Cls = K->BodyClass.LoadSynchronous())
	{
		A = W->SpawnActorDeferred<AActor>(Cls, T, nullptr, nullptr, ESpawnActorCollisionHandlingMethod::AlwaysSpawn);
		if (APawn* Pawn = Cast<APawn>(A)) { Pawn->AutoPossessAI = EAutoPossessAI::Disabled; Pawn->AutoPossessPlayer = EAutoReceiveInput::Disabled; }
		A->FinishSpawning(T);
	}
	else if (K->BodyMesh)
	{
		ASkeletalMeshActor* M = W->SpawnActor<ASkeletalMeshActor>(T.GetLocation(), T.Rotator());
		M->GetSkeletalMeshComponent()->SetSkeletalMeshAsset(K->BodyMesh);
		A = M;
	}
	if (!A) return nullptr;
	// HROT moves the person: a Character's own movement must not (it falls), nor an AI controller possess it (hrot_person.hold_still)
	for (UActorComponent* C : A->GetComponents())
	{
		if (UCharacterMovementComponent* CM = Cast<UCharacterMovementComponent>(C)) { CM->GravityScale = 0.f; CM->SetComponentTickEnabled(false); CM->Deactivate(); }
	}
	HideKitComponents(A, K);
	UHrotPersonState* St = UHrotRuntimeLibrary::AddPersonState(A);
	St->AimTurnRate = 0.f;   // the aim is eased here, on SIM time (HROT's 0.12 s), not by the anim instance's own rate
	St->WeaponSocket = K->WeaponSocket;
	St->WeaponOffset = K->WeaponOffset;
	if (const TObjectPtr<UMaterialInterface>* Mat = K->SideSlots.Num() ? K->SideMaterials.Find(E.Side == 2 ? TEXT("B") : TEXT("A")) : nullptr)
	{
		for (const FName& Slot : K->SideSlots) St->MaterialOverrides.Add(Slot, *Mat);
		St->ApplyMaterials();
	}
	// U-19h: a soldier's body (16 skinned parts) is ONE merged mesh (made once at the preload, cached): one skinned proxy, one transform update a frame.
	// A crowd body picks its outfit per spawn (its parts differ), so it is not merged.
	if (!IsCrowdKit(K)) St->MergeBodyParts();
	E.DrawnAs = FString::Printf(TEXT("person %s"), *K->GetName());
	E.Actor = A;   // ApplyPerson reads it
	ApplyPerson(E, Clock.Now(RealNow()), 0.0);
	St->ApplyAnimation();
	// ⚠ measured LIVE (U-18i): 299 pedestrians + 1078 cars ran at ~1 fps — the DPS people had none of U-16's savings. ⇒ the body's parts
	// merged into one skinned mesh (U-16d: 15 skinning passes a person → 1) and the person handed to the distance tiers (UHrotPeopleLod,
	// U-16: every frame near, 30 Hz mid, 15 Hz far, staggered)
	// ⚠ measured LIVE (U-18i): MergeBodyParts on 300 pedestrians spawned together froze the editor for one 320 s frame — the merge is
	// NOT done here (U-16d's merge was measured on soldiers placed once; ⏳ a merged body per KIT, made once, is the cheap form)
	if (UHrotPeopleLod* Lod = UHrotPeopleLod::Get(this)) Lod->Add(St);
	return A;
}

namespace
{
	/** U-71: the body's OWN copy of a clip named for another skeleton (a kit's seat pose is the USSoldier's): the kit's clip of that name, else the
	 *  same name beside the kit's clips (its Anims_<body> folder); the clip itself when it already fits the body or no copy exists (logged once) */
	UAnimSequence* OwnSeatClip(const UHrotPersonKit* K, UAnimSequence* Pose)
	{
		if (!K || !Pose) return Pose;
		const USkeleton* Body = K->BodyMesh ? K->BodyMesh->GetSkeleton() : nullptr;
		if (!Body || Pose->GetSkeleton() == Body) return Pose;
		static TMap<TPair<const UHrotPersonKit*, const UAnimSequence*>, TWeakObjectPtr<UAnimSequence>> Memo;
		const TPair<const UHrotPersonKit*, const UAnimSequence*> Key(K, Pose);
		if (const TWeakObjectPtr<UAnimSequence>* M = Memo.Find(Key)) return M->IsValid() ? M->Get() : Pose;
		UAnimSequence* Own = nullptr;
		for (const TPair<FName, TObjectPtr<UAnimSequence>>& C : K->Clips) if (C.Value && C.Value->GetFName() == Pose->GetFName()) { Own = C.Value; break; }
		if (!Own)
			for (const TPair<FName, TObjectPtr<UAnimSequence>>& C : K->Clips)
				if (C.Value && C.Value->GetSkeleton() == Body)
				{
					const FString Dir = FPackageName::GetLongPackagePath(C.Value->GetPackage()->GetName());
					Own = LoadObject<UAnimSequence>(nullptr, *FString::Printf(TEXT("%s/%s.%s"), *Dir, *Pose->GetName(), *Pose->GetName()), nullptr, LOAD_NoWarn | LOAD_Quiet);
					if (Own && Own->GetSkeleton() != Body) Own = nullptr;
					break;
				}
		if (!Own) UE_LOG(LogHrotDpsWorld, Warning, TEXT("person kit %s: no own copy of the seat clip %s - played on a foreign skeleton"), *K->GetName(), *Pose->GetName());
		Memo.Add(Key, Own);
		return Own ? Own : Pose;
	}
}

// U-76 (user 2026-12-30: the wounded moaning sounds, CC0, cut into single moans - sound_cut.py --set wounded): HROT says nothing for a wounded man
// (no pain utterance: Fdp.Toolkits Civilians/Speech.cs UtteranceKind), so the IG voices HROT's STATE - INCAPACITATED and alive: one scream as he goes
// down, then a moan (sometimes a cough) every 4-12 s, at random per man; silent once dead or back up. Heard to ~60 m
void UHrotDpsWorld::VoiceWounded(FEnt& E, double SimNow)
{
	const HrotDpsPeople::FIn& P = E.Person;
	AActor* A = E.Actor.Get();
	if (!A || P.Injury != HrotDpsPeople::InjuryIncapacitated || P.DownSince <= 0) { E.NextMoanAt = 0; return; }
	UHrotSoundscape* Sc = UHrotSoundscape::Get(this);
	if (!Sc) return;
	const TCHAR* Set = nullptr;
	if (E.ScreamedFor != P.DownSince && SimNow - P.DownSince < 1.0)
	{
		E.ScreamedFor = P.DownSince; Set = TEXT("pain/scream");
		E.NextMoanAt = SimNow + FMath::FRandRange(4.f, 8.f);
	}
	else if (E.NextMoanAt <= 0) { E.NextMoanAt = SimNow + FMath::FRandRange(2.f, 8.f); return; }   // first seen already down: start later, not in step
	else if (SimNow >= E.NextMoanAt)
	{
		const float R = FMath::FRand();
		Set = R < 0.15f ? TEXT("pain/cough") : R < 0.55f ? TEXT("pain/moan") : R < 0.9f ? TEXT("pain/moan_b") : TEXT("pain/moan_c");
		E.NextMoanAt = SimNow + FMath::FRandRange(4.f, 12.f);
	}
	if (!Set) return;
	USoundBase* Snd = Sc->Pick(Set);
	if (!Snd) { Count(FString::Printf(TEXT("pain: no sound (%s)"), Set)); return; }
	UGameplayStatics::SpawnSoundAttached(Snd, A->GetRootComponent(), NAME_None, FVector(0, 0, 30), EAttachLocation::KeepRelativeOffset, true,
		1.f, FMath::FRandRange(0.95f, 1.05f), 0.f, Sc->Falloff(3.f, 60.f));
	Count(FString::Printf(TEXT("pain: %s"), Set));
}

// U-80 (user 2026-12-30: "panic sounds for crowd after incident" - the crowd's bed, and single screams): HROT's civilian in PANIC (CivilianMode Panic, or
// his panic run) - counted for the soundscape's crowd bed while within 80 m of the view; one in three (by id: the screams are a woman's voice, the body's
// sex is not known here) screams as the panic starts and now and then while it lasts (every 10-25 s, 1 in 3). Heard to ~120 m
void UHrotDpsWorld::VoiceTalk(FEnt& E, double Real)
{
	// U-101 E (user: "can you prepare some small talk sentences, man/woman voice, played from time to time when close to the talkers? same for
	// telephoning person"): a person on the phone (HeldItem Phone / Gesture PhoneCall) or in a talking group (CivilianMode Gather - the Talk clips)
	// says a line now and then (scripts/unreal/hrot_small_talk.ps1: the Windows voices, talk/phone_|chat_ m|f), heard within ~20 m of the view
	const HrotDpsPeople::FIn& In = E.Person;
	const bool bPhone = In.Held == HrotDpsPeople::HeldPhone || In.Gesture == HrotDpsPeople::GesturePhoneCall;
	// U-104: HROT's own talk (Gesture Talking / SittingTalking: his turn) is small talk too; a gathered group without it still chats
	const bool bChat = (In.CivilianMode == HrotDpsPeople::CivGather && In.Gesture == 0) || In.Gesture == HrotDpsPeople::GestureTalking || In.Gesture == HrotDpsPeople::GestureSittingTalking;
	if ((!bPhone && !bChat) || In.Injury != 0) { E.TalkNextAt = 0; return; }
	if (E.TalkNextAt == 0) { E.TalkNextAt = Real + FMath::FRandRange(0.5, 5.0); return; }   // not all at once
	if (Real < E.TalkNextAt) return;
	AActor* A = E.Actor.Get();
	UHrotSoundscape* Sc = UHrotSoundscape::Get(this);
	const UHrotShotRenderer* R = UHrotShotRenderer::Get(GetWorld());
	if (!A || !Sc || !R || A->IsHidden() || FVector::DistSquared(A->GetActorLocation(), R->ViewLocation()) > FMath::Square(2500.0)) { E.TalkNextAt = Real + 2.0; return; }
	// the voice by the body: a crowd mesh names its sex (m_ / f_), a kit its (…Female…); else a man's
	bool bFemale = E.Kit.IsValid() && E.Kit->GetName().Contains(TEXT("Female"));
	if (const UHrotPersonState* St = A->FindComponentByClass<UHrotPersonState>())
		if (const USkeletalMeshComponent* L = St->FindLeader(); L && L->GetSkinnedAsset() && L->GetSkinnedAsset()->GetName().StartsWith(TEXT("f_"))) bFemale = true;
	USoundBase* Snd = Sc->Pick(FString::Printf(TEXT("talk/%s_%s"), bPhone ? TEXT("phone") : TEXT("chat"), bFemale ? TEXT("f") : TEXT("m")));
	if (!Snd) { E.TalkNextAt = Real + 30.0; return; }
	UGameplayStatics::SpawnSoundAttached(Snd, A->GetRootComponent(), NAME_None, FVector(0, 0, 160), EAttachLocation::KeepRelativeOffset, true,
		0.9f, FMath::FRandRange(0.96f, 1.04f), 0.f, Sc->Falloff(2.f, 18.f));
	Count(bPhone ? TEXT("voice: phone line") : TEXT("voice: small talk"));
	static int32 Said = 0;
	if (++Said <= 12) UE_LOG(LogHrotDpsWorld, Display, TEXT("voice: %s says %s (%s)"), *E.Name, *Snd->GetName(), bPhone ? TEXT("on the phone") : TEXT("small talk"));
	E.TalkNextAt = Real + Snd->GetDuration() + FMath::FRandRange(bPhone ? 1.5 : 3.0, bPhone ? 5.0 : 9.0);
}

void UHrotDpsWorld::VoicePanic(FEnt& E, double SimNow)
{
	const HrotDpsPeople::FIn& P = E.Person;
	const bool bPanic = (P.CivilianMode == 3 || P.Gesture == HrotDpsPeople::GesturePanicRun) && P.Injury != HrotDpsPeople::InjuryDead && P.Injury != HrotDpsPeople::InjuryIncapacitated;
	AActor* A = E.Actor.Get();
	if (!bPanic || !A) { E.PanicSince = 0; return; }
	if (UHrotShotRenderer* R = UHrotShotRenderer::Get(GetWorld()))
		if (FVector::Dist(R->ViewLocation(), A->GetActorLocation()) < 8000.f) ++PanicNear;
	const bool bScreamer = FMath::Abs(P.EntityId) % 3 == 1;
	bool bScream = false;
	if (E.PanicSince <= 0) { E.PanicSince = SimNow; bScream = bScreamer && FMath::FRand() < 0.8f; E.NextScreamAt = SimNow + FMath::FRandRange(10.f, 25.f); }
	else if (bScreamer && SimNow >= E.NextScreamAt) { E.NextScreamAt = SimNow + FMath::FRandRange(10.f, 25.f); bScream = FMath::FRand() < 0.34f; }
	if (!bScream) return;
	UHrotSoundscape* Sc = UHrotSoundscape::Get(this);
	USoundBase* Snd = Sc ? Sc->Pick(FMath::FRand() < 0.85f ? TEXT("panic/scream_f") : TEXT("panic/scream_f_b")) : nullptr;
	if (!Snd) { Count(TEXT("panic: no scream sound")); return; }
	UGameplayStatics::SpawnSoundAttached(Snd, A->GetRootComponent(), NAME_None, FVector(0, 0, 160), EAttachLocation::KeepRelativeOffset, true,
		1.f, FMath::FRandRange(0.94f, 1.08f), 0.f, Sc->Falloff(5.f, 120.f));
	Count(TEXT("panic: scream"));
}

void UHrotDpsWorld::ApplyPerson(FEnt& E, double SimNow, double Dt)
{
	UHrotPersonKit* K = E.Kit.IsValid() ? E.Kit.Get() : PersonKit.Get();
	AActor* A = E.Actor.Get();
	UHrotPersonState* St = A ? A->FindComponentByClass<UHrotPersonState>() : nullptr;
	if (!K || !St) return;
	// U-104 E: a crowd kit's sex is known only once a body is DRESSED (City Sample's construction script puts the m_ / f_ mesh on - measured: not in the
	// blueprint's components) - learned from the first dressed body; a person of the other sex is dressed again, once, now the kit is known
	if (const uint8* Known = KitSexes.Find(K); Known && *Known == 0)
		if (const USkeletalMeshComponent* Ld = St->FindLeader(); Ld && Ld->GetSkinnedAsset())
		{
			const FString N = Ld->GetSkinnedAsset()->GetName();
			const uint8 Learnt = N.StartsWith(TEXT("f_")) ? 2 : N.StartsWith(TEXT("m_")) ? 1 : 0;
			if (Learnt)
			{
				KitSexes.Add(K, Learnt);
				UE_LOG(LogHrotDpsWorld, Display, TEXT("body kit %s: %s (learnt from %s)"), *K->GetName(), Learnt == 2 ? TEXT("female") : TEXT("male"), *N);
				if (E.Sex != 0 && E.Sex != Learnt && E.Redressed < 4)   // (each try learns one more kit)
				{
					++E.Redressed;
					UE_LOG(LogHrotDpsWorld, Display, TEXT("appearance: %s is %s - dressed again"), *E.Name, E.Sex == 2 ? TEXT("a woman") : TEXT("a man"));
					const int32 Id = EntityOfActor(A);
					A->Destroy(); E.Actor = nullptr; DeferredSpawns.Add(Id);
					return;
				}
			}
		}
	// U-77 (2026-12-31, the police drawn in their T-pose live while posed in the lab): a SHOWN body whose leader cannot animate - told once per person
	if (!A->IsHidden() && !E.bAnimChecked)
	{
		E.bAnimChecked = true;
		if (const USkeletalMeshComponent* L = St->FindLeader())
			if (!L->GetAnimInstance() || !L->GetAnimInstance()->IsA<UHrotPersonAnimInstance>() || !L->IsComponentTickEnabled() || L->bNoSkeletonUpdate || L->bPauseAnims)
				UE_LOG(LogHrotDpsWorld, Warning, TEXT("person %d (%s): the body cannot animate - anim %s, tick %d, no-skeleton-update %d, paused %d, mesh %s"),
					int32(EntityOfActor(A)), *K->GetName(), L->GetAnimInstance() ? *L->GetAnimInstance()->GetClass()->GetName() : TEXT("none"),
					int32(L->IsComponentTickEnabled()), int32(L->bNoSkeletonUpdate), int32(L->bPauseAnims), L->GetSkinnedAsset() ? *L->GetSkinnedAsset()->GetName() : TEXT("none"));
	}
	HrotDpsPeople::FIn In = E.Person;
	if (In.Gesture == HrotDpsPeople::GestureTreating)   // U-84: who lies at his knees - HROT's state of the casualty decides CPR
	{
		const FVector At = A->GetActorLocation();
		for (const TPair<int32, FEnt>& O : Ents)
			if (&O.Value != &E && O.Value.Person.Injury == HrotDpsPeople::InjuryIncapacitated)
				if (const AActor* C = O.Value.Actor.Get(); C && FVector::DistSquared2D(C->GetActorLocation(), At) < FMath::Square(160.f)) { In.bCprNear = true; break; }
	}
	In.Now = SimNow;
	VoiceWounded(E, SimNow);
	VoicePanic(E, SimNow);   // U-80
	VoiceTalk(E, RealNow());   // U-101 E
	// ⚠ measured LIVE (U-18g): HROT's WeaponPosture.HeldItem is the CIVILIANS' (CE-3234: a phone, binoculars, a stone; only HeldItems.Set
	// writes it) — a soldier's stays None while HROT's map draws his rifle from his MOUNTS (BlockFigureWeapons: the active mount's look).
	// ⇒ None + his type has a weapon on the selected mount (TkbType's WeaponSuiteDto) = the weapon in his hands
	if (In.Held == HrotDpsPeople::HeldNone)
		if (const TArray<FString>* M = MountCategories.Find(E.TypeId))
		{
			// a FIREARM in his hands - a throw ("grenade": the civilians' only mount, CE-3234's stone) is not one (live 2026-11-22: every civilian
			// carried a rifle; the wire said Held None, his type's one mount was Grenade). The selected mount if it is one, else any he has
			// live 2027-01-02 (lc-showcase-window-rescue: "firefighters have a rifle"): their one mount is a WaterCannon ("Fire_Hose") - a firearm is now
			// only a category that IS one; any other is logged once and held as nothing
			auto Firearm = [this](const FString& C)
			{
				if (C == TEXT("smallarms") || C == TEXT("machinegun") || C == TEXT("atgm") || C == TEXT("rocket")) return true;
				if (C != TEXT("unknown") && C != TEXT("grenade") && !ReportedMountCats.Contains(C))
				{ const_cast<UHrotDpsWorld*>(this)->ReportedMountCats.Add(C); UE_LOG(LogHrotDpsWorld, Display, TEXT("a person's mount category '%s' is no firearm: nothing in his hands"), *C); }
				return false;
			};
			const int32 Slot = M->IsValidIndex(E.ActiveSlot) ? E.ActiveSlot : 0;
			bool bArmed = M->IsValidIndex(Slot) && Firearm((*M)[Slot]);
			for (int32 I = 0; I < M->Num() && !bArmed; ++I) bArmed = Firearm((*M)[I]);
			if (bArmed) In.Held = HrotDpsPeople::HeldWeapon;
		}
	In.Speed = float(FVector2D(E.Track.V.X, E.Track.V.Y).Size());
	// ⚠ U-90 (live 2027-01-01, "casualty carried still wrongly oriented"): the speed lived only on this COPY - Place's carry turn (C->Person.Speed > 0.3)
	// and the down-while-moving read (P.bDownMoving) saw 0 for ever, so U-84's walking turn never happened. Stored on the entity too
	E.Person.Speed = In.Speed;
	In.LastGait = E.LastGait;
	{   // U-76: how fast HROT turns him (the drawn pose's heading), smoothed over ~0.25 s - the turn-on-the-spot clips are looped while he turns
		// U-104: the DRAWN heading (Place turns him at most MaxPersonTurnDegPerSec toward HROT's) - the turn clips play while he visibly turns
		const double Yaw = A ? A->GetActorRotation().Yaw : HrotDpsMotion::ToUnreal(E.Shown.Q).Rotator().Yaw;
		if (E.LastYawDeg < 1e8 && Dt > 1e-4)
		{
			const float Raw = float(FMath::FindDeltaAngleDegrees(E.LastYawDeg, Yaw) / Dt);
			E.YawRate += (Raw - E.YawRate) * float(FMath::Min(1.0, Dt / 0.25));
		}
		E.LastYawDeg = Yaw;
	}
	In.YawRate = E.YawRate; In.bLastTurning = E.bTurning;
	ResolveBoarding(E, K);   // U-89: the boarding table's row for his door, once per crossing
	if (E.Board) { In.BoardRole = FName(E.Board->Role); In.BoardRate = E.Board->Length / FMath::Max(0.1f, In.LinkDuration); }
	const HrotDpsPeople::FLook L = HrotDpsPeople::Look(In);
	E.LastGait = L.Gait; E.bTurning = L.TurnRate != 0.f;
	// U-18n — his boots: a step per stride while he walks or runs on his feet (not prone, not riding, not inside), near the view only
	if (L.Gait != HrotDpsPeople::EGait::Idle && !L.bHidden && !E.bRiding && L.Stance != HrotDpsPeople::Prone && Dt > 0)
	{
		const bool bRun = L.Gait == HrotDpsPeople::EGait::Run;
		E.StepPhase += float(Dt) * (bRun ? 2.7f : 1.8f * FMath::Clamp(In.Speed / 1.4f, 0.7f, 1.4f));
		if (E.StepPhase >= 1.f)
		{
			E.StepPhase -= FMath::FloorToFloat(E.StepPhase);
			if (UHrotSoundscape* Snd = UHrotSoundscape::Get(this))
				if (AActor* Body = E.Actor.Get()) Snd->Step(Body->GetActorLocation(), bRun, L.Stance == HrotDpsPeople::Crouched ? 0.5f : 1.f);
		}
	}

	// the body clip: the role, or its fallback chain when the kit has none
	FName Role = L.Base;
	UAnimSequence* Base = K->Clip(Role);
	{   // U-19h: never a loop (Death.Stand <-> Dying), the chain ends at the first clip the kit has
		TArray<FName, TInlineAllocator<8>> Tried;
		while (!Base && !Role.IsNone() && !Tried.Contains(Role)) { Tried.Add(Role); Role = HrotDpsPeople::Fallback(Role); if (!Role.IsNone()) Base = K->Clip(Role); }
	}
	// U-18i — a RIDER: his body sits (the seat's clip, U-17j), his upper body still readies and aims (firing from the saddle)
	// U-71 (user 2026-12-30, the mortar crew, the war-party horse rider, the motorcycle riders lying on their backs, legs up): the seat's clip is the
	// KIT's (a USSoldier clip - every vehicle kit names Anims_USSoldier/RTG_Driving), and a body on another skeleton (the Sketchfab / Mixamo bodies,
	// U-68) played it through foreign bone axes. Each body has its own retargeted copy under the same name - play that one
	if (E.bRiding && E.SeatPose.IsValid()) { Base = OwnSeatClip(K, E.SeatPose.Get()); if (Base == E.SeatPose.Get()) Base = UHrotRiding::OwnClip(A, Base); Role = TEXT("Seat.Riding"); }
	// U-101 A (user, live lc-showcase-city-life: the crowd's idle "still tilted, claw like fingers, bent feet … dont they come from unreal sample, so why
	// cant we play them as they were meant to be?"): a City Sample crowd body plays its OWN build's clips for the plain roles - idle, walk, phone
	float CrowdWalkSpeed = 0.f;
	if (!E.bRiding)
		if (UAnimSequence* Own = CrowdClip(St->FindLeader(), Role, FMath::Abs(E.Person.EntityId), CrowdWalkSpeed)) Base = Own;
	// a hit on him (U-18e): the flinch plays once over the body, unless he is going down (his Injury wins) or prone
	const double Real = RealNow();
	if (St->BaseAnim != Base)   // the live hunt for the lying civilians (2026-11-22): every change of a person's body clip, on change only
		UE_LOG(LogTemp, Display, TEXT("HROT person %d body clip -> %s (role %s, stance %d, held %d, injury %d)"), int32(EntityOfActor(A)), Base ? *Base->GetName() : TEXT("none"),
			*Role.ToString(), int32(L.Stance), int32(In.Held), int32(In.Injury));
	St->BaseAnim = Base;
	St->bBaseLoops = L.bLoops;
	PoseCheck(E, A, St, K, Base, L, Real);   // U-90: a shown body drawn in its T-pose or tilted - logged with what drew it
	St->BlendTime = L.BlendTime;
	// the ACTION layer (additive, on top of the pose, held at its time since the event): the flinch of a hit on him wins over the kick
	// of his own shot. ⚠ measured (U-18e): both clips are ADDITIVE (MM_HitReact_* local-space, MM_Rifle_Fire mesh-space) — played as
	// the body clip an additive collapses the pose, so neither replaces the body. No flinch while he is going down, prone or hidden.
	UAnimSequence* Hit = K->Clip(TEXT("Hit.Front"));
	UAnimSequence* Kick = L.bWeapon ? K->Clip(TEXT("Action.Fire")) : nullptr;
	const bool bFlinch = Hit && E.HitAt >= 0 && Real - E.HitAt < Hit->GetPlayLength() && L.bLoops && L.Stance != HrotDpsPeople::Prone && !L.bHidden;
	const bool bKick = !bFlinch && Kick && E.ShotAt >= 0 && Real - E.ShotAt < Kick->GetPlayLength();
	// what STARTED on screen this frame, counted once (a flinch lasts 0.8 s: a sampled look can miss it; a test reads these)
	if (bFlinch && !E.bFlinching) Count(TEXT("drawn: flinch"));
	if (bKick && !E.bKicking) Count(TEXT("drawn: kick"));
	if (Role != E.LastRole) { Count(FString::Printf(TEXT("drawn: %s"), *Role.ToString())); E.LastRole = Role; }
	E.bFlinching = bFlinch; E.bKicking = bKick;
	if (bFlinch) { St->ActionAnim = Hit; St->ActionTime = float(Real - E.HitAt); }
	else if (bKick) { St->ActionAnim = Kick; St->ActionTime = float(Real - E.ShotAt); }
	else if (St->ActionAnim) { St->ActionAnim = nullptr; St->ActionTime = -1.f; }
	// the play rate: a once-clip of a transition over its stated seconds; a gait by the speed over the clip's own; frozen while paused
	float Rate = 1.f;
	if (E.bRiding) Rate = 1.f;
	else if (L.bCrossing && !L.bLoops && Base && E.Person.LinkDuration > 0) Rate = float(Base->GetPlayLength()) / E.Person.LinkDuration;   // U-42: a climb over its crossing
	else if (L.bCrossing)   // U-42: a ladder - the climbing loop (Mixamo's, one hand-over-hand cycle ~0.8 m) slowed to HROT's 0.5 m/s rise; down = reversed (the guide)
		Rate = (E.Person.LinkTo.Z < E.Person.LinkFrom.Z ? -1.f : 1.f) * (Base ? float(Base->GetPlayLength()) * 0.5f / 0.8f : 1.f);
	else if (L.bTransition && !L.bLoops && Base && E.Person.StanceSeconds > 0) Rate = float(Base->GetPlayLength()) / E.Person.StanceSeconds;
	else if (L.TurnRate != 0.f)   // U-76: one ~1 s step cycle per TurnClipDegPerSec of HROT's turn, in a sane band
		Rate = FMath::Clamp(FMath::Abs(L.TurnRate) / HrotDpsPeople::TurnClipDegPerSec, 0.6f, 1.8f);
	else if (L.Gait != HrotDpsPeople::EGait::Idle && L.bLoops)
	{
		// U-79: a standing UNARMED walk (the civilians', the pistol-lowered walk) has its own clip and speed
		const bool bUnarmedWalk = L.Stance == HrotDpsPeople::Standing && L.Gait == HrotDpsPeople::EGait::Walk && K->UnarmedWalkSpeed > 0.f
			&& (L.Base == FName(TEXT("Unarmed.Stand.Walk")) || L.Base == FName(TEXT("Pistol.Stand.Walk")) || L.Base == FName(TEXT("Bag.Walk")));   // U-83: the bag walk too
		const float Native = CrowdWalkSpeed > 0.f ? CrowdWalkSpeed   // U-101 A: the crowd's own walk, at its own root speed
		                   : L.Stance == HrotDpsPeople::Prone ? K->CrawlSpeed : L.Stance == HrotDpsPeople::Crouched ? K->CrouchSpeed
		                   : L.Gait == HrotDpsPeople::EGait::Run ? K->RunSpeed : bUnarmedWalk ? K->UnarmedWalkSpeed : K->WalkSpeed;
		Rate = HrotDpsPeople::GaitRate(In.Speed, Native);
	}
	St->PlayRate = Rate * float(Clock.GetScale());
	St->UpperAnim = L.Upper.IsNone() ? nullptr : K->Clip(L.Upper);

	const bool bTube = L.bWeapon && K->Launcher && HoldsTube(E, Real);   // U-18f: the RPG on his shoulder
	// U-79 (user: "just the dropped rifle would be good to show nearby"): the weapon he held goes down with him - lying flat beside his hand on the
	// ground (a picture: HROT keeps no dropped weapon); a component of his actor, so it goes with the body
	if (In.Injury != HrotDpsPeople::InjuryDead) { E.bWasArmed = L.bWeapon; E.bWasPistol = L.bPistol && K->Pistol; if (UStaticMeshComponent* G = E.DroppedGun.Get()) { G->DestroyComponent(); E.DroppedGun = nullptr; } }
	else if (E.bWasArmed && !E.DroppedGun.IsValid() && In.DeadAt > 0 && SimNow - In.DeadAt > 0.6)
		if (AActor* Body = E.Actor.Get())
		{
			static UStaticMesh* RifleSM = HrotLoadRooted<UStaticMesh>(TEXT("/Game/Weapons/Rifle/Mesh/SM_Rifle.SM_Rifle"));   // rooted: a plain static dangles
			UStaticMesh* GunSM = E.DropMesh.IsValid() ? E.DropMesh.Get() : E.bWasPistol ? K->Pistol.Get() : RifleSM;
			const bool bBarrelX = E.DropMesh.IsValid();   // U-97: ours and the 9 mm lie barrel +X; the Lyra rifle +Y
			USkeletalMeshComponent* Skin = Body->FindComponentByClass<USkeletalMeshComponent>();
			if (GunSM && Skin)
			{
				FVector Hand = Skin->DoesSocketExist(K->WeaponSocket) ? Skin->GetSocketLocation(K->WeaponSocket) : Body->GetActorLocation();
				Hand.Z = Body->GetActorLocation().Z - E.MeshZ + (E.bWasPistol ? 1.5 : 3.0);   // on the ground under his hand (U-98 live: the US soldier actor stands MeshZ 90 cm above his feet - the gun floated)
				const float Yaw = Body->GetActorRotation().Yaw + float((FMath::Abs(E.Person.EntityId) * 37) % 120 - 60);
				UStaticMeshComponent* G = NewObject<UStaticMeshComponent>(Body);
				G->SetStaticMesh(GunSM); G->SetMobility(EComponentMobility::Movable); G->SetCollisionEnabled(ECollisionEnabled::NoCollision);
				G->SetupAttachment(Body->GetRootComponent()); G->RegisterComponent();
				// on its side: about its own barrel (the rifle's Y, the 9mm's X)
				G->SetWorldLocationAndRotation(Hand, E.bWasPistol || bBarrelX ? FRotator(0.f, Yaw, 90.f) : FRotator(90.f, Yaw, 0.f));
				E.DroppedGun = G; Count(TEXT("drawn: weapon dropped by the dead"));
			}
		}
	// U-81 (user 2026-12-31: "woman's handbag that a thief could be stealing in a crime scene ... render carried in hand"): HROT's HeldItem Bag
	// (CE-13381: a mugging's bag, a shopper's) - one of three bags by his id, hanging straight down from his right hand, its handle in the hand
	{
		UStaticMeshComponent* Bag = E.HeldBag.Get();
		const bool bBag = In.Held == HrotDpsPeople::HeldBag && In.Injury != HrotDpsPeople::InjuryDead && In.Injury != HrotDpsPeople::InjuryIncapacitated;
		USkeletalMeshComponent* Skin = bBag ? St->FindLeader() : nullptr;
		if (!bBag || !Skin) { if (Bag) { Bag->DestroyComponent(); E.HeldBag = nullptr; } }
		else
		{
			struct FBagLook { const TCHAR* Path; float HandleCm; };
			static const FBagLook Bags[] = {   // the handle's height above the bag's bottom (its origin), measured on the converted models
				{ TEXT("/Game/Hrot/Props/BagHobo/SM_BagHobo_Bag.SM_BagHobo_Bag"), 47.f },
				{ TEXT("/Game/Hrot/Props/BagBurberry/SM_BagBurberry_Bag.SM_BagBurberry_Bag"), 17.f },
				{ TEXT("/Game/Hrot/Props/BagGucci/SM_BagGucci_Bag.SM_BagGucci_Bag"), 31.f } };
			static UStaticMesh* const Meshes[] = { HrotLoadRooted<UStaticMesh>(Bags[0].Path), HrotLoadRooted<UStaticMesh>(Bags[1].Path), HrotLoadRooted<UStaticMesh>(Bags[2].Path) };
			const int32 Pick = int32(uint32(FMath::Abs(E.Person.EntityId)) % 3);
			const FName Hand = Skin->DoesSocketExist(K->WeaponSocket) ? K->WeaponSocket : FName(TEXT("hand_r"));
			if (!Bag && Meshes[Pick])
			{
				Bag = NewObject<UStaticMeshComponent>(Skin->GetOwner());
				Bag->SetStaticMesh(Meshes[Pick]); Bag->SetMobility(EComponentMobility::Movable); Bag->SetCollisionEnabled(ECollisionEnabled::NoCollision);
				Bag->SetupAttachment(Skin, Hand); Bag->SetUsingAbsoluteRotation(true); Bag->RegisterComponent();
				E.HeldBag = Bag; Count(TEXT("drawn: bag in the hand"));
			}
			if (Bag)   // it hangs: upright, facing his way, the handle at the hand
			{
				const FRotator Face(0.f, Skin->GetOwner()->GetActorRotation().Yaw, 0.f);
				Bag->SetWorldRotation(Face);
				Bag->SetWorldLocation(Skin->GetSocketLocation(Hand) - FVector(0, 0, Bags[Pick].HandleCm));
			}
		}
	}
	// U-101 B (user: "some civilians having 2 bags (or 2 different items) in the same hand"): the crowd outfits carry their own props on the hand
	// sockets (measured: phoneA on weapon_l, cupB / purseB on weapon_r) - hidden while HROT puts something in his hands (a phone call keeps the
	// outfit's phone, the rest hidden); shown again when his hands are free
	{
		// live 2027-01-02 (lc-showcase-weapon-in-view): a surrendering woman held her purse up over her head - a gesture that needs both hands
		// (hands up, cuffed, treating, a sign, a throw, surrender) hides the props too
		const bool bHandsBusy = In.Gesture == HrotDpsPeople::GestureHandsUp || In.Gesture == HrotDpsPeople::GestureCuffed || In.Gesture == HrotDpsPeople::GestureTreating
			|| In.Gesture == 3 /* HoldSign */ || In.Gesture == 5 /* Throwing */ || In.CivilianMode == HrotDpsPeople::CivSurrender;
		const uint8 Want = In.Held == HrotDpsPeople::HeldNone && !L.bWeapon && !bHandsBusy ? 0 : (In.Held == HrotDpsPeople::HeldPhone ? 1 : 2);
		if (Want != E.PropsState)
		{
			E.PropsState = Want;
			TInlineComponentArray<UStaticMeshComponent*> Cs(A);
			for (UStaticMeshComponent* C : Cs)
			{
				if (!C || C == E.HeldBag.Get() || C == E.DroppedGun.Get() || !C->GetAttachSocketName().ToString().StartsWith(TEXT("weapon_"))) continue;
				if (St->Weapon && C->GetStaticMesh() == St->Weapon) continue;
				const bool bPhone = C->GetStaticMesh() && C->GetStaticMesh()->GetName().StartsWith(TEXT("phone"));
				C->SetHiddenInGame(Want == 2 || (Want == 1 && !bPhone));
			}
		}
	}
	const bool bPistol = !bTube && L.bWeapon && L.bPistol && K->Pistol;   // U-77: HeldLook Pistol - the kit's pistol in the hand
	// U-97: the gun HROT names for his active mount (WeaponMountDto.WeaponType), in the kit weapon's place - a long gun where the rifle is held, a
	// pistol where the 9 mm is; a name with no model, or a pistol name in a rifle pose (or back), keeps the kit's own
	const HrotDpsPeople::FGunLook* Gun = !bTube && L.bWeapon ? GunLookOf(E) : nullptr;
	if (Gun && Gun->bPistol != bPistol) Gun = nullptr;
	UStaticMesh* GunMesh = Gun ? GunMeshOf(*Gun) : nullptr;
	if (!GunMesh) Gun = nullptr;
	UStreamableRenderAsset* Weapon = bTube ? static_cast<UStreamableRenderAsset*>(K->Launcher.Get()) : GunMesh ? static_cast<UStreamableRenderAsset*>(GunMesh)
		: bPistol ? static_cast<UStreamableRenderAsset*>(K->Pistol.Get()) : L.bWeapon ? K->Rifle.Get() : nullptr;
	if (L.bWeapon && !bTube) E.DropMesh = GunMesh ? GunMesh : bPistol ? K->Pistol.Get() : nullptr;   // U-79 / U-97: the one he drops
	// U-104 G: the left hand onto the gun - a long gun whenever held, a pistol only AIMED (lowered it is one-handed); never while his body belongs to
	// something else (a door, a ladder, a rope, a seat, a carry)
	St->bLeftHandOnGun = L.bWeapon && !bTube && !L.bBoarding && !L.bCrossing && !L.bDescent && !E.bRiding && !In.bInSeat && In.CarryRole == 0
		&& (!bPistol || In.Posture == HrotDpsPeople::Aimed) && !NoLeftHand();
	if (St->Weapon != Weapon)
	{
		St->Weapon = Weapon;
		St->WeaponOffset = bTube ? K->LauncherOffset : Gun ? HrotDpsPeople::GunToKitWeapon(*Gun) * (bPistol ? K->PistolOffset : K->WeaponOffset)
			: bPistol ? K->PistolOffset : K->WeaponOffset;
		if (Gun) Count(FString::Printf(TEXT("drawn: gun %s"), Gun->Name));
		if (bPistol) Count(TEXT("drawn: pistol in the hand"));
		St->ApplyWeapon();
		if (bTube) Count(TEXT("drawn: tube on the shoulder"));
	}
	if (bTube && L.Stance != HrotDpsPeople::Prone) St->UpperAnim = K->Clip(TEXT("Upper.Aimed"));   // the tube is held in the aimed pose (the lab's)
	// CE-12016: the throw after a grenade / stone Fire, over its clip's length - standing: the whole body; riding / crouched: the upper body over his pose
	if (E.ThrowAt >= 0)
	{
		UAnimSequence* Throw = K->Clip(TEXT("Gesture.Throw"));
		const double Since = Real - E.ThrowAt;
		if (Throw && Since < Throw->GetPlayLength())
		{
			if (E.bRiding || L.Stance != HrotDpsPeople::Standing) St->UpperAnim = Throw;
			else { St->BaseAnim = Throw; St->bBaseLoops = false; }
			if (!E.bThrowing) Count(TEXT("drawn: throw"));
			E.bThrowing = true;
		}
		else { E.ThrowAt = -1; E.bThrowing = false; }
	}
	// U-82: a blow - the striker's punch, the target's hit reaction, each over its clip once (standing: the whole body; else the upper body);
	// a man knocked down by it plays the fall instead (U-78)
	for (int32 Side = 0; Side < 2; ++Side)
	{
		double& At = Side == 0 ? E.PunchAt : E.PunchedAt;
		if (At < 0) continue;
		UAnimSequence* Clip = Side == 0 ? K->Clip(TEXT("Gesture.Punch")) : nullptr;
		if (Side == 1)   // U-86: two hit reactions, by his id (the user's second "Reaction")
		{
			Clip = (E.Person.EntityId & 1) ? K->Clip(TEXT("Hit.Punch.1")) : nullptr;
			if (!Clip) Clip = K->Clip(TEXT("Hit.Punch"));
		}
		const bool bDown = E.Person.KnockedDownUntil > SimNow || E.Person.Injury >= HrotDpsPeople::InjuryIncapacitated;
		if (!Clip || bDown || Real - At >= Clip->GetPlayLength()) { At = -1; continue; }
		if (E.bRiding || L.Stance != HrotDpsPeople::Standing) St->UpperAnim = Clip;
		else { St->BaseAnim = Clip; St->bBaseLoops = false; }
	}
	if (L.bCrossing && E.Person.LinkKind == HrotDpsPeople::LinkLadder)   // U-42: on a ladder he faces the rungs - from the LOWER stand point toward the HIGHER one
	{
		const bool bUp = E.Person.LinkTo.Z >= E.Person.LinkFrom.Z;
		const FVector3d Lo = bUp ? E.Person.LinkFrom : E.Person.LinkTo, Hi = bUp ? E.Person.LinkTo : E.Person.LinkFrom;
		const double Dx = Hi.X - Lo.X, Dy = Hi.Y - Lo.Y;
		if (Dx * Dx + Dy * Dy > 1e-4)   // ⚠ measured live (user: "his back facing the ladder"): a bare Unreal yaw skipped the contract mapping and the model's own
		{                                // facing - the heading goes the SAME way Place() turns him: a contract orientation, ToUnreal, then MeshYaw
			FQuat R = HrotDpsMotion::ToUnreal(FQuat4d(FVector3d::UnitZ(), FMath::Atan2(Dy, Dx)));
			if (E.MeshYaw != 0) R = R * FQuat(FVector::UpVector, FMath::DegreesToRadians(E.MeshYaw));
			A->SetActorRotation(R);
		}
	}
	// U-42 (user: "the guy is meant to be crawling on the ground surface on top of the trench ... should not draw himself upright"): a CLIMB plays
	// its clip on HROT's own timeline - out: the push up on the lip while HROT raises him (the first 70%, DPS guide), the roll over the rim on the
	// surface (the last 30%); the clip's upright first half-second is never shown; in: the lowering from the lip - and the body is kept on
	// HROT's ground: the clip's LOWEST bone eased onto his feet point (Mixamo's climbs are authored hanging on a ledge: their hips stay at
	// standing height while the body lies forward - measured live, he floated ~1 m over the grass)
	const bool bClimb = L.bCrossing && E.Person.LinkKind == HrotDpsPeople::LinkClimb && Base;
	// U-46 (user 2026-12-22, phased stills: "when climbing he is not animated at all (frozen posture) and just gets dragged along the trench wall up -
	// then weirdly rotates and then weirdly gets dragged prone horizontally" → "play step out of a trench.fbx ... it ends just before the crawling
	// over the lip, where it could blend into the prone posture on the top and keep crawling forward (1 meter max from the side of the trench)"):
	// a climb OUT is drawn AT THE WALL, not along HROT's straight From→To line - he stands short of the drawn lip facing it and the clip plays at
	// its own pace over HROT's first 70 % (hands on the lip, a knee up, leaning over it), raised only by what the wall is taller than the clip's
	// ~95 cm ledge; then the prone crawl from where his hips are to HROT's end point. HROT's timing and end point are kept; only the path is drawn
	// ⭐ U-46 b (user 2026-12-22, the TRENCH LAB - "final-phase-of-climb-up-over-rim-to-crouch.fbx is even better - ends up in crouch which looks realistic"
	// → "ok looks good"): the clip tuned in /Game/Maps/TrenchLab (LS_TrenchOut) - authored on a 2.45 m wall, so its ROOT sits 2.45 m under the top and 7 cm
	// past the lip: its hands start on the rim, it ends crouched on the ground for ANY trench depth. HROT's crossing time plays it (the first 85 %); the
	// last 15 % slides the crouch to HROT's end point until HROT takes the clip's own path (NOTE CE-12036). The older step-out + crawl stays the fallback
	const bool bClimbOut = bClimb && E.Person.LinkTo.Z > E.Person.LinkFrom.Z;
	// U-46 c: the climb-out's crossfades are DRIVEN here (UHrotPersonState::BaseBlendForced): the weight runs on the real clock (eased), and the actor glides
	// by the weight the pose on screen was last given (the anim instance updates on its own rate - measured: every ~3 frames - and HROT's idle → walk right
	// after the climb restarted a self-run crossfade, dropping the crouch: the walking body drawn 2 m underground). Returns the shown weight
	static constexpr float ClimbBlendInSeconds = 0.35f, ClimbBlendOutSeconds = 0.5f;
	auto DriveClimbBlend = [&](float Seconds) -> float
	{
		const float Clock = FMath::Clamp(float((Real - E.ClimbBlendStart) / Seconds), 0.f, 1.f);
		St->BaseBlendForced = FMath::SmoothStep(0.f, 1.f, Clock);
		float Shown = 1.f;
		if (USkeletalMeshComponent* Lv = St->FindLeader())
			if (const UHrotPersonAnimInstance* Ai = Cast<UHrotPersonAnimInstance>(Lv->GetAnimInstance()))
				Shown = Ai->BaseAnim == St->BaseAnim ? Ai->BaseBlendAlpha : 0.f;
		E.ClimbBlendAlpha = FMath::Clamp(FMath::Max(E.ClimbBlendAlpha, Shown), 0.f, 1.f);
		if (USkeletalMeshComponent* Lv = St->FindLeader())   // what each blend frame draws (the pelvis is the last evaluated pose)
			if (Lv->GetBoneIndex(TEXT("pelvis")) != INDEX_NONE)
				UE_LOG(LogHrotDpsWorld, Display, TEXT("climb blend %s: person %d weight %.2f shown %.2f, actor z %.0f, pelvis %.0f cm over the actor's feet, clip %s"), E.bClimbBlendIn ? TEXT("in") : TEXT("out"),
					int32(EntityOfActor(A)), St->BaseBlendForced, E.ClimbBlendAlpha, A->GetActorLocation().Z, Lv->GetBoneLocation(TEXT("pelvis"), EBoneSpaces::WorldSpace).Z - (A->GetActorLocation().Z - E.MeshZ),
					St->BaseAnim ? *St->BaseAnim->GetName() : TEXT("-"));
		if (Clock >= 1.f && E.ClimbBlendAlpha >= 1.f) { St->BaseBlendForced = -1.f; St->BaseBlendFrom = nullptr; }
		return E.ClimbBlendAlpha;
	};
	// U-72 (user 2026-12-30: "the ladder climbing visually ends more than 1 m ABOVE the ladder end ... showing the soldier floating 1 m above the ladder
	// end ... it would look way better if the final phase of the climb started around 1.5 m lower"). 📐 measured live (lt-ladder-roof, "ladder drawn"):
	// HROT's feet reach the roof's 8.2 m and no higher - the float was ours: Mixamo's ladder loop is authored ON the rungs, its lower foot 102-148 cm
	// over the clip's origin (sampled from the clip: 125 on average), and nothing lowered it, so the whole climb was drawn ~1.25 m high. ⇒ on the rungs
	// the body is lowered by that; UP, the last LadderRimRiseM of the rise and HROT's dismount play the rim-to-crouch clip the user approved for the
	// trench (U-46 b: its root 2.45 m under the top, its feet starting 0.75-1.2 m over the root = ~1.5 m under the top, ending crouched on it)
	static constexpr double LadderFootCm = 125.0, LadderRimRiseM = 1.45, RimRootUnderTopCm = 245.0;
	const bool bLadder = L.bCrossing && E.Person.LinkKind == HrotDpsPeople::LinkLadder && Base;
	const bool bLadderUp = bLadder && E.Person.LinkTo.Z > E.Person.LinkFrom.Z;
	UAnimSequence* LadderRim = bLadderUp ? K->Clip(TEXT("Cross.RimCrouch")) : nullptr;
	float LadderRimFrom = 2.f;   // the crossing's share at which the rim clip starts (HROT's ladder path: 1 s mount, the rungs, 1 s dismount - LinkTraversals.At)
	if (LadderRim && E.Person.LinkDuration > 0)
	{
		const double Rise = E.Person.LinkTo.Z - E.Person.LinkFrom.Z, M = FMath::Min(0.45, 1.0 / E.Person.LinkDuration);
		LadderRimFrom = float(M + FMath::Clamp(1.0 - LadderRimRiseM / FMath::Max(Rise, 1e-3), 0.0, 1.0) * (1.0 - 2.0 * M));
	}
	const bool bLadderRim = LadderRim && L.CrossProgress >= LadderRimFrom;
	UAnimSequence* RimCrouch = bClimbOut ? K->Clip(TEXT("Cross.RimCrouch")) : nullptr;
	UAnimSequence* TrenchOut = bClimbOut ? (RimCrouch ? RimCrouch : K->Clip(TEXT("Cross.TrenchOut"))) : nullptr;
	bool bTrenchCrawl = false; FVector TrenchAt = FVector::ZeroVector;
	if (TrenchOut)
	{
		if (E.LipFor != E.Person.LinkStart)   // the lip, once per crossing: walk From→To on the DRAWN ground until it reaches the top
		{
			const FVector Fu = HrotDpsMotion::ToUnreal(FVector3d(E.Person.LinkFrom), OriginCm), Tu = HrotDpsMotion::ToUnreal(FVector3d(E.Person.LinkTo), OriginCm);
			FVector D = Tu - Fu; D.Z = 0; const double Span = D.Size(); D = Span > 1.0 ? D / Span : FVector::ForwardVector;
			double TopZ = Tu.Z; DrawnGroundCm(Tu, TopZ);
			double LipS = Span;
			for (double S = 0; S <= Span; S += 5.0) { double Z; if (DrawnGroundCm(Fu + D * S, Z) && Z >= TopZ - 3.0) { LipS = S; break; } }
			// ⚠ live 2026-12-22 (the first try drew him 1.4 m under the floor): a V trench's walls and boards are their OWN meshes over a landscape
			// cut deep below them - the drawn ground under the trench is not its floor. ⇒ the floor is HROT's (From), the top the ground beside it;
			// the walk above only finds where the ground reaches the top (the lip)
			FVector Lip = Fu + D * LipS; Lip.Z = Fu.Z;
			E.LipFor = E.Person.LinkStart; E.LipAnchor = Lip; E.LipDir = D; E.LipTopZ = TopZ; E.LipEnd = E.Person.LinkStart + E.Person.LinkDuration;
			if (TrenchOut == RimCrouch)   // U-46 c: fade in from where he was drawn (standing on the floor) - live: "suddenly teleports close to the wall"
			{ E.bClimbBlendIn = true; E.bClimbBlendOut = false; E.ClimbBlendFrom = A->GetActorLocation(); E.ClimbBlendAlpha = 0.f; E.ClimbBlendStart = Real; St->BaseBlendFrom = nullptr; }
			UE_LOG(LogHrotDpsWorld, Display, TEXT("trench climb-out: person %d lip %.0f cm along (of %.0f), wall %.0f cm, top z %.0f, clip %s"), int32(EntityOfActor(A)), LipS, Span, TopZ - Fu.Z, TopZ, *TrenchOut->GetName());
		}
		const float P = L.CrossProgress, Len = float(TrenchOut->GetPlayLength());
		if (TrenchOut == RimCrouch)
		{
			// ⚠ live 2026-12-22 (user: "he suddenly teleports to deep inside the trench wall (just backpack visible)"; measured: his hips stayed 7 cm past the lip
			// all climb): the person's clips play IN PLACE - their hips' horizontal motion is not drawn (HROT moves the body) - so anchoring the clip's root
			// at the lip hung him in the wall. ⭐ HROT's own position is now the clip's hip path (CE-12036, LinkTraversals.At) ⇒ his hips go where HROT has
			// him; only the HEIGHT is the clip's, its root 2.45 m under the top (authored on a 2.45 m wall). The clip over HROT's whole crossing (2.87 s = 2.87 s)
			static constexpr double RimAboveRootCm = 245.0;
			if (St->BaseAnim != TrenchOut) Count(TEXT("drawn: trench climb-out (rim to crouch)"));
			// U-46 c: blended in - SUPERSEDES "no blend in" (his standing pose drawn at the clip's anchor was underground): the actor now glides from his
			// standing place to the anchor by the crossfade's own weight (below), so the standing pose stays on the floor while it fades
			St->BlendTime = 0.f;   // the weight is driven (DriveClimbBlend) while it fades in
			St->BaseAnim = TrenchOut; St->bBaseLoops = false; St->PlayRate = 1.f;
			St->BaseTimeForced = P * Len * 0.999f;
			const FVector Hrot = HrotDpsMotion::ToUnreal(E.Shown.P, OriginCm);
			TrenchAt = FVector(Hrot.X, Hrot.Y, E.LipTopZ - RimAboveRootCm);
		}
		else if (P < 0.7f)
		{
			if (St->BaseAnim != TrenchOut) Count(TEXT("drawn: trench climb-out"));
			St->BaseAnim = TrenchOut; St->bBaseLoops = false; St->BlendTime = 0.15f; St->PlayRate = 1.f;
			St->BaseTimeForced = (P / 0.7f) * Len * 0.999f;
			const FVector Stand = E.LipAnchor - E.LipDir * 85.0;   // short of the lip, facing it (the step-out clip's reach)
			const double Lift = FMath::Max(0.0, E.LipTopZ - Stand.Z - 95.0) * FMath::SmoothStep(0.4f, 1.f, P / 0.7f);
			TrenchAt = Stand + FVector(0, 0, Lift);
		}
		else
		{
			UAnimSequence* Crawl = K->Clip(TEXT("Rifle.Prone.Walk")) ? K->Clip(TEXT("Rifle.Prone.Walk")) : K->Clip(TEXT("Unarmed.Prone.Walk"));
			if (Crawl) { if (St->BaseAnim != Crawl) Count(TEXT("drawn: crawl over the rim")); St->BaseAnim = Crawl; St->bBaseLoops = true; St->BlendTime = 0.3f; St->BaseTimeForced = -1.f; St->PlayRate = 1.f; }
			bTrenchCrawl = true;
			const FVector Tu = HrotDpsMotion::ToUnreal(FVector3d(E.Person.LinkTo), OriginCm);
			const FVector From = E.LipAnchor - E.LipDir * 5.0;   // where his hips are at the step-out clip's end
			TrenchAt = FMath::Lerp(FVector(From.X, From.Y, 0), FVector(Tu.X, Tu.Y, 0), double((P - 0.7f) / 0.3f));
			double Z = E.LipTopZ;   // short of the lip the drawn ground is the cut under the trench mesh: the top's height there
			if (FVector::DotProduct(TrenchAt - E.LipAnchor, E.LipDir) > 0.0) DrawnGroundCm(TrenchAt, Z);
			TrenchAt.Z = Z;
		}
		// facing the wall (the ladder's mapping: a contract heading, ToUnreal, then the model's own facing)
		const double Dx = E.Person.LinkTo.X - E.Person.LinkFrom.X, Dy = E.Person.LinkTo.Y - E.Person.LinkFrom.Y;
		if (Dx * Dx + Dy * Dy > 1e-4)
		{
			FQuat R = HrotDpsMotion::ToUnreal(FQuat4d(FVector3d::UnitZ(), FMath::Atan2(Dy, Dx)));
			if (E.MeshYaw != 0) R = R * FQuat(FVector::UpVector, FMath::DegreesToRadians(E.MeshYaw));
			A->SetActorRotation(R);
		}
		FVector BaseAt = HrotDpsMotion::ToUnreal(E.Shown.P, OriginCm); BaseAt.Z += E.MeshZ;
		// ⚠ live 2026-12-22 (user: "90% of the climb up time immersed in the wall"): TrenchAt is his FEET; the actor stands MeshZ above them (a
		// Character Blueprint's origin is its capsule's centre) - placing the ACTOR there drew the whole climb ~0.9 m low
		E.LastTrenchAt = TrenchAt;
		E.CrossShift = TrenchAt + FVector(0, 0, E.MeshZ) - BaseAt;   // the crawl's lowest-bone drop (below) still goes on top; on the stand it eases to 0
		if (TrenchOut == RimCrouch)
		{
			E.bClimbDrawn = true;
			if (E.bClimbBlendIn)
			{
				const float Al = DriveClimbBlend(ClimbBlendInSeconds);
				E.CrossShift = FMath::Lerp(E.ClimbBlendFrom, BaseAt + E.CrossShift, double(Al)) - BaseAt;
				if (Al >= 1.f) E.bClimbBlendIn = false;
			}
		}
		A->SetActorLocation(BaseAt + E.CrossShift + FVector(0, 0, E.CrossDrop));
	}
	else
	{
		E.CrossShift = FVector::ZeroVector;
		// ⚠ live 2026-12-22 (user: "when the climbing animation ends, he teleports few meters above and then falls back down"; measured: the hips 2.74 m over his
		// feet for ~0.1 s): the next pose BLENDED in from the climb clip, whose root sat 2.45 m under the top, at HROT's point. The first fix (no blend, then a
		// hold while the pelvis was high) left an unnatural switch (user 2026-12-22: "immediately switch to standing upright pose ... can you blend the poses?")
		// ⭐ U-46 c (SUPERSEDES the hold): the crouch fades into his next pose over 0.5 s while the actor glides from where the climb drew him to HROT's point
		// by the same weight - the fading crouch stays on the top, the coming pose arrives at his feet (the faded clip holds its last frame, the anim instance)
		if (E.bClimbDrawn && !bLadderRim)   // U-72: (the ladder rim clip keeps it set while drawn)
		{
			E.bClimbDrawn = false; E.bClimbBlendIn = false; E.bClimbBlendOut = true; E.ClimbBlendFrom = E.LastTrenchAt + FVector(0, 0, E.MeshZ); E.ClimbBlendAlpha = 0.f;
			E.ClimbBlendStart = Real;
			UAnimSequence* Clip = K->Clip(TEXT("Cross.RimCrouch"));
			St->BaseBlendFrom = Clip; St->BaseBlendFromTime = Clip ? float(Clip->GetPlayLength()) * 0.999f : 0.f;   // the crouch it ended in
		}
		if (E.bClimbBlendOut)
		{
			FVector BaseAt = HrotDpsMotion::ToUnreal(E.Shown.P, OriginCm); BaseAt.Z += E.MeshZ;
			const float Al = DriveClimbBlend(ClimbBlendOutSeconds);
			E.CrossShift = Al >= 1.f ? FVector::ZeroVector : FMath::Lerp(E.ClimbBlendFrom, BaseAt, double(Al)) - BaseAt;
			A->SetActorLocation(BaseAt + E.CrossShift);
			if (Al >= 1.f) E.bClimbBlendOut = false;
		}
		if (E.LipEnd >= 0.0 && SimNow >= E.LipEnd - 0.05 && SimNow < E.LipEnd + 1.5)   // U-46: what the end of a climb-out draws
		{
			USkeletalMeshComponent* Lv = St->FindLeader();
			const double Hz = HrotDpsMotion::ToUnreal(E.Shown.P, OriginCm).Z;
			UE_LOG(LogHrotDpsWorld, Display, TEXT("climb end: person %d sim %+.3f s after: HROT z %.0f, actor z %.0f (MeshZ %.0f, drop %.0f), hips %.0f cm over HROT's z, clip %s, crossing %d kind %d"),
				int32(EntityOfActor(A)), SimNow - E.LipEnd, Hz, A->GetActorLocation().Z, E.MeshZ, E.CrossDrop,
				Lv && Lv->GetBoneIndex(TEXT("pelvis")) != INDEX_NONE ? Lv->GetBoneLocation(TEXT("pelvis"), EBoneSpaces::WorldSpace).Z - Hz : -1.0,
				St->BaseAnim ? *St->BaseAnim->GetName() : TEXT("-"), int32(L.bCrossing), int32(E.Person.LinkKind));
		}
	}
	if (bLadder)   // U-72: the ladder drawn on HROT's feet (see LadderFootCm), up its last LadderRimRiseM the rim-to-crouch clip
	{
		FVector BaseAt = HrotDpsMotion::ToUnreal(E.Shown.P, OriginCm); BaseAt.Z += E.MeshZ;
		double WantZ = -LadderFootCm;
		if (bLadderRim)
		{
			if (St->BaseAnim != LadderRim) Count(TEXT("drawn: ladder top (rim to crouch)"));
			const float Len = float(LadderRim->GetPlayLength());
			St->BaseAnim = LadderRim; St->bBaseLoops = false; St->PlayRate = 1.f; St->BlendTime = 0.3f;
			St->BaseTimeForced = FMath::Clamp((L.CrossProgress - LadderRimFrom) / FMath::Max(1e-3f, 1.f - LadderRimFrom), 0.f, 1.f) * Len * 0.999f;
			const double TopZ = HrotDpsMotion::ToUnreal(FVector3d(E.Person.LinkTo), OriginCm).Z;
			WantZ = TopZ - RimRootUnderTopCm - (BaseAt.Z - E.MeshZ);
			E.bClimbDrawn = true;   // the trench's 0.5 s blend from the crouch into his next pose takes over when the crossing ends
		}
		// eased: the two anchors differ by ~25 cm at the switch, and the mount starts on the ground
		// (its own field: the trench block above zeroes CrossShift every frame it is not climbing out)
		E.LadderShiftZ = E.bLadderShift ? (Dt > 0 ? FMath::FInterpTo(E.LadderShiftZ, WantZ, float(Dt), 8.f) : WantZ) : FMath::Max(WantZ, -40.0);
		E.bLadderShift = true;
		E.CrossShift = FVector(0, 0, E.LadderShiftZ);
		E.LastTrenchAt = BaseAt + E.CrossShift - FVector(0, 0, E.MeshZ);
		A->SetActorLocation(BaseAt + E.CrossShift);
	}
	else if (E.bLadderShift) { E.bLadderShift = false; if (!E.bClimbBlendOut) E.CrossShift = FVector::ZeroVector; }
	if (bClimb && !TrenchOut)
	{
		const float P = L.CrossProgress, Len = float(Base->GetPlayLength());
		const bool bOut = E.Person.LinkTo.Z > E.Person.LinkFrom.Z;
		// ⚠ measured live (the second try): past ~40 % the climb-out clip stands him up and steps him forward bent over - a stand-up from a
		// ledge, never a crawl. ⇒ OUT: only its LOW part (hands on the lip, pulling) over HROT's rise, then his own PRONE CRAWL over the roll
		// onto the surface (the last 30 %) - flat on the ground, the low crawl-out VT-17 / the user ask for
		// ⚠ measured live (the third try): with the crawl only over HROT's last 30 % (0.75 s) it was never seen - the V trench's wall SLOPES, so he
		// crawls up it on his belly from 30 % on; before that only the lowest frames of the climb clip (a crouch, hands on the lip)
		UAnimSequence* Crawl = bOut && P >= 0.3f ? (K->Clip(TEXT("Rifle.Prone.Walk")) ? K->Clip(TEXT("Rifle.Prone.Walk")) : K->Clip(TEXT("Unarmed.Prone.Walk"))) : nullptr;
		if (Crawl)
		{
			if (St->BaseAnim != Crawl) Count(TEXT("drawn: crawl over the rim"));
			St->BaseAnim = Crawl; St->bBaseLoops = true; St->BlendTime = 0.3f; St->BaseTimeForced = -1.f; St->PlayRate = 1.f;
		}
		else
		{
			const float T = bOut ? 0.33f + FMath::Min(P / 0.3f, 1.f) * 0.04f : 0.06f + P * 0.5f;   // fractions of the clip: out = the crouch on the lip (sheet: 0.79 s of 2.27)
			St->BaseTimeForced = T * Len;
			St->PlayRate = 1.f;
		}
	}
	// U-43 (live 2026-12-21, the first boat pictures: three men drawn STRIDING on the water beside the hull): OVER A BOAT'S SIDE (HROT CE-3735,
	// LinkKind OverSide, ~1.5 s down) is drawn as the trench climb-in - the climbing-down clip on HROT's timeline, his back to the water, FACING the
	// hull (From is the boat, To his point in the water) - lowered from the seat he was drawn on into the water (below)
	// ⭐ CE-3737: UP the side is the same crossing with a seat already given (HROT seats him first) - the pull-up clip (Cross.ClimbOut, hands on the
	// gunwale, ~3 s), from chest deep up to the seat, facing the hull (To is his seat)
	const bool bOver = L.bCrossing && E.Person.LinkKind == HrotDpsPeople::LinkOverSide && Base;
	const bool bOverUp = bOver && E.SeatVehicleId != 0;
	UAnimSequence* Up = bOverUp ? K->Clip(TEXT("Cross.ClimbOut")) : nullptr;
	if (Up) { if (St->BaseAnim != Up) Count(TEXT("drawn: aboard over the side")); St->BaseAnim = Up; St->bBaseLoops = false; }
	if (bOver)
	{
		UAnimSequence* Clip = Up ? Up : Base;
		St->BaseTimeForced = (Up ? L.CrossProgress * 0.72f : 0.06f + L.CrossProgress * 0.5f) * float(Clip->GetPlayLength());
		St->PlayRate = 1.f;
		const double Sg = bOverUp ? -1.0 : 1.0;   // face the boat end: From when going down, To when going up
		const double Dx = Sg * (E.Person.LinkFrom.X - E.Person.LinkTo.X), Dy = Sg * (E.Person.LinkFrom.Y - E.Person.LinkTo.Y);
		if (Dx * Dx + Dy * Dy > 1e-4)
		{
			FQuat R = HrotDpsMotion::ToUnreal(FQuat4d(FVector3d::UnitZ(), FMath::Atan2(Dy, Dx)));
			if (E.MeshYaw != 0) R = R * FQuat(FVector::UpVector, FMath::DegreesToRadians(E.MeshYaw));
			A->SetActorRotation(R);
		}
	}
	else if (L.bReverse && St->BaseAnim && E.Person.DownSince > 0)   // U-70: played backwards once from when he went down, then held at its start
		St->BaseTimeForced = FMath::Max(0.f, float(St->BaseAnim->GetPlayLength() - (SimNow - E.Person.DownSince)));
	else if (L.WinFrom >= 0.f && St->BaseAnim)   // U-75: a window of the clip, looped or once (the carried casualty, the carrier standing)
	{
		const float Len = float(St->BaseAnim->GetPlayLength());
		const float To = L.WinTo > L.WinFrom ? FMath::Min(L.WinTo, Len) : Len, From = FMath::Min(L.WinFrom, To);
		const float D = FMath::Max(0.f, float(SimNow - L.WinT0)) * L.WinRate;   // U-89: a boarding clip stretched to HROT's crossing
		St->BaseTimeForced = (L.bWinLoop && To - From > 0.05f) ? From + FMath::Fmod(D, To - From) : FMath::Min(From + D, To * 0.999f);
	}
	else if (!bClimb && !bLadderRim) St->BaseTimeForced = -1.f;
	// ⚠ measured live: moving the LEADER mesh alone left the body in the air - the soldier's outfit parts copy its pose but keep their own
	// place - so the drop goes onto the whole actor, in Place() (E.CrossDrop), measured here from the posed bones
	const bool bSwim = L.bSwimming;
	// U-69: a LYING wounded man (the user's Mixamo set): those clips are authored with the body well off the clip's origin - sideways and up
	// (measured in the lab: ~2 m off, ~0.5 m in the air) - so his PELVIS is put over HROT's point and his lowest bone on HROT's ground
	// (or the stretcher's deck: HROT's z), eased like a climb's drop
	const bool bLie = (L.Base.ToString().StartsWith(TEXT("Wounded.")) && L.Base != FName(TEXT("Wounded.Walk")))
		|| L.Base == FName(TEXT("Fall.Trip")) || L.Base == FName(TEXT("Transition.LieDown"));   // U-70: the Mixamo falls are offset the same way
	const bool bKneel = L.Base == FName(TEXT("Medic.Treat")) || L.Base == FName(TEXT("Medic.Treat.1"));   // U-71: the second treatment clip kneels too   // U-69: the kneeling medic - only his lowest bone onto the ground (measured: the doctor's kneel ~15 cm up)
	if (!bLie && E.bLieShift) { E.CrossShift = FVector::ZeroVector; E.bLieShift = false; }
	// U-72 (user 2026-12-30: "the ladder climbing visually ends more than 1 m ABOVE the ladder end"): what a ladder draws against HROT's feet, 4 lines a second
	if (L.bCrossing && E.Person.LinkKind == HrotDpsPeople::LinkLadder)
	{
		static double LastLadderLog = -1.0;
		USkeletalMeshComponent* Lv = St->FindLeader();
		if (Lv && Lv->GetBoneIndex(TEXT("foot_l")) != INDEX_NONE && FPlatformTime::Seconds() - LastLadderLog > 0.25)
		{
			LastLadderLog = FPlatformTime::Seconds();
			const double Z = HrotDpsMotion::ToUnreal(E.Shown.P, OriginCm).Z;
			auto LUp = [&](const TCHAR* B) { return Lv->GetBoneIndex(B) != INDEX_NONE ? Lv->GetBoneLocation(B, EBoneSpaces::WorldSpace).Z - Z : -999.0; };
			UE_LOG(LogHrotDpsWorld, Display, TEXT("ladder drawn: person %d progress %.2f HROT z %.0f, over it: foot_l %.0f foot_r %.0f pelvis %.0f hand_l %.0f head %.0f cm; actor z %.0f MeshZ %.0f; clip %s forced %.2f s"), int32(EntityOfActor(A)),
				L.CrossProgress, Z, LUp(TEXT("foot_l")), LUp(TEXT("foot_r")), LUp(TEXT("pelvis")), LUp(TEXT("hand_l")), LUp(TEXT("head")), A->GetActorLocation().Z, E.MeshZ,
				St->BaseAnim ? *St->BaseAnim->GetName() : TEXT("-"), St->BaseTimeForced);
		}
	}
	if (USkeletalMeshComponent* Lead = (bClimb || bOver || bSwim || bLie || bKneel || E.CrossDrop != 0.f) ? St->FindLeader() : nullptr)   // only around a climb / a swim (no per-frame churn otherwise)
	{
		float Want = 0.f;
		if (bSwim && Lead->GetBoneIndex(TEXT("head")) != INDEX_NONE)   // U-43 (the DPS guide): his HEAD at the entity's z - the water's surface, waves included
		{
			const double Surface = HrotDpsMotion::ToUnreal(E.Shown.P, OriginCm).Z;
			// ⚠ live 2026-12-21 (the first boat pictures: swimmers lay ON the water like rocks): the stroke clip is horizontal, so the head on the line
			// left the whole back out - a swimmer's back is under it: head ≤ the line, the chest (spine_03) 10 cm below; treading (upright) keeps the head 6 cm above
			// ⚠ live 2026-12-21 (user: "the swimming soldier is shown like a floating corpse"): face down and flat, with the chest held under, only a still back and
			// helmet showed - a soldier in kit swims HEAD UP: the stroke is drawn tilted 25 deg head-up (SwimPitch, Place) with the head 12 cm above the line
			const bool bStroke = St->BaseAnim && K->Clip(TEXT("Swim.Move")) == St->BaseAnim;
			E.SwimPitch = Dt > 0 ? FMath::FInterpTo(E.SwimPitch, bStroke ? 25.f : 0.f, float(Dt), 3.f) : (bStroke ? 25.f : 0.f);
			const double Over = Lead->GetBoneLocation(TEXT("head"), EBoneSpaces::WorldSpace).Z - Surface - (bStroke ? 12.0 : 6.0);
			Want = FMath::Clamp(float(E.CrossDrop - Over), -220.f, 30.f);
		}
		if (bOver)   // U-43: his lowest bone from the seat's floor (his hips seated 12 cm over the cushion) down to chest deep in the water, eased
		{
			const double Surface = HrotDpsMotion::ToUnreal(E.Shown.P, OriginCm).Z;
			const double Seat = E.SeatHipZ > TNumericLimits<double>::Lowest() ? E.SeatHipZ - 12.0 : Surface + 40.0;
			const float P = FMath::SmoothStep(0.f, 1.f, L.CrossProgress);
			const double Goal = bOverUp ? FMath::Lerp(Surface - 120.0, Seat, double(P)) : FMath::Lerp(Seat, Surface - 120.0, double(P));
			double Low = TNumericLimits<double>::Max();
			static const FName Bones[] = { TEXT("foot_l"), TEXT("foot_r"), TEXT("calf_l"), TEXT("calf_r"), TEXT("pelvis") };
			for (const FName& B : Bones) if (Lead->GetBoneIndex(B) != INDEX_NONE) Low = FMath::Min(Low, Lead->GetBoneLocation(B, EBoneSpaces::WorldSpace).Z);
			if (Low < TNumericLimits<double>::Max()) Want = FMath::Clamp(float(E.CrossDrop - (Low - Goal - 8.0)), -220.f, 200.f);
		}
		if (bLie || bKneel)
		{
			const FVector At = HrotDpsMotion::ToUnreal(E.Shown.P, OriginCm);
			static const FName Pelvis[] = { TEXT("pelvis"), TEXT("Hips") };
			if (bLie) for (const FName& B : Pelvis)
				if (Lead->GetBoneIndex(B) != INDEX_NONE)
				{
					const FVector Pv = Lead->GetBoneLocation(B, EBoneSpaces::WorldSpace);
					const FVector WantShift = E.CrossShift - FVector(Pv.X - At.X, Pv.Y - At.Y, 0.0);
					E.CrossShift = Dt > 0 ? FMath::VInterpTo(E.CrossShift, WantShift, float(Dt), 6.f) : WantShift;
					E.bLieShift = true;
					break;
				}
			double Low = TNumericLimits<double>::Max();
			static const FName Bones[] = { TEXT("hand_l"), TEXT("hand_r"), TEXT("foot_l"), TEXT("foot_r"), TEXT("calf_l"), TEXT("calf_r"), TEXT("pelvis"), TEXT("spine_03"), TEXT("head"),
				TEXT("LeftHand"), TEXT("RightHand"), TEXT("LeftFoot"), TEXT("RightFoot"), TEXT("LeftLeg"), TEXT("RightLeg"), TEXT("Hips"), TEXT("Spine2"), TEXT("Head") };
			for (const FName& B : Bones) if (Lead->GetBoneIndex(B) != INDEX_NONE) Low = FMath::Min(Low, Lead->GetBoneLocation(B, EBoneSpaces::WorldSpace).Z);
			if (Low < TNumericLimits<double>::Max()) Want = FMath::Clamp(float(E.CrossDrop - (Low - At.Z - 8.0)), -150.f, 150.f);   // 8 cm: a limb's half thickness
		}
		else if (TrenchOut && !bTrenchCrawl) Want = 0.f;   // U-46: the clip on his stand - the shift carries the height
		else if (bClimb)
		{
			const double Ground = TrenchOut ? TrenchAt.Z : HrotDpsMotion::ToUnreal(E.Shown.P, OriginCm).Z;   // U-46: the crawl on the drawn top
			double Low = TNumericLimits<double>::Max();
			static const FName Bones[] = { TEXT("hand_l"), TEXT("hand_r"), TEXT("foot_l"), TEXT("foot_r"), TEXT("calf_l"), TEXT("calf_r"), TEXT("pelvis"), TEXT("spine_03"), TEXT("head") };
			for (const FName& B : Bones) if (Lead->GetBoneIndex(B) != INDEX_NONE) Low = FMath::Min(Low, Lead->GetBoneLocation(B, EBoneSpaces::WorldSpace).Z);
			if (Low < TNumericLimits<double>::Max()) Want = FMath::Clamp(float(E.CrossDrop - (Low - Ground - 8.0)), -150.f, 30.f);   // 8 cm: a limb's half thickness
		}
		E.CrossDrop = Dt > 0 ? FMath::FInterpTo(E.CrossDrop, Want, float(Dt), 10.f) : Want;
		static double LastClimbLog = -1.0;
		if (bClimb && FPlatformTime::Seconds() - LastClimbLog > 0.25)   // U-42: what the climb drew, 4 lines a second (a live picture stalls the game ~1 s)
		{
			LastClimbLog = FPlatformTime::Seconds();
			UE_LOG(LogHrotDpsWorld, Display, TEXT("climb drawn: person %d sim %.3f progress %.2f clip %s forced %.2f drop %.0f cm (want %.0f) dt %.3f"), int32(EntityOfActor(A)), SimNow, L.CrossProgress,
				St->BaseAnim ? *St->BaseAnim->GetName() : TEXT("-"), St->BaseTimeForced, E.CrossDrop, Want, Dt);
			if (TrenchOut && Lead->GetBoneIndex(TEXT("pelvis")) != INDEX_NONE)   // U-46: where his body really is against the lip (the lab: hips -29 cm past it at 0.51 m over the floor ... +45 cm at 1.79 m)
			{
				const FVector Pv = Lead->GetBoneLocation(TEXT("pelvis"), EBoneSpaces::WorldSpace), Hd = Lead->GetBoneLocation(TEXT("head"), EBoneSpaces::WorldSpace);
				const double Floor = HrotDpsMotion::ToUnreal(FVector3d(E.Person.LinkFrom), OriginCm).Z;
				UE_LOG(LogHrotDpsWorld, Display, TEXT("climb body: person %d hips %.0f cm past the lip, %.0f cm over the floor; head %.0f cm over the floor; actor yaw %.0f, facing the lip %.2f"), int32(EntityOfActor(A)),
					FVector::DotProduct(Pv - E.LipAnchor, E.LipDir), Pv.Z - Floor, Hd.Z - Floor, A->GetActorRotation().Yaw,
					FVector::DotProduct(Lead->GetComponentTransform().GetRotation().GetRightVector(), E.LipDir));
			}
		}
		if (!bClimb && !bOver && !bSwim && !bLie && !bKneel && FMath::Abs(E.CrossDrop) < 0.5f) E.CrossDrop = 0.f;
		if (!bSwim) E.SwimPitch = 0.f;   // back on his own feet: done
	}
	const bool bHide = L.bHidden && !E.bRiding;   // a rider is in an open seat: seen
	if (A->IsHidden() != bHide) A->SetActorHiddenInGame(bHide);

	// the aim (HROT's rule): the target's chest (its shown position + 1 m) or the stated point; eased on sim time
	double Twist = 0, Pitch = 0;
	if (L.bCanAim)
	{
		const FEnt* T = E.AimTargetId ? Ents.Find(E.AimTargetId) : nullptr;
		const bool bPoint = !E.AimPoint.IsNearlyZero();
		if ((T && T->bHasState) || bPoint)
			HrotDpsPeople::Aim(E.Shown.P, E.Shown.Q, L.Stance, T && T->bHasState ? T->Shown.P + FVector3d(0, 0, 1) : E.AimPoint, Twist, Pitch);
	}
	E.AimTwist = Dt > 0 ? HrotDpsPeople::Ease(E.AimTwist, Twist, Dt) : Twist;
	E.AimPitchNow = Dt > 0 ? HrotDpsPeople::Ease(E.AimPitchNow, Pitch, Dt) : Pitch;
	St->AimYaw = -float(E.AimTwist);   // the contract's twist is to the LEFT; the spine's yaw turns to the right
	St->AimPitch = float(E.AimPitchNow);
	E.Look = FString::Printf(TEXT("%s=%s%s upper %s weapon %d hidden %d rate %.2f aim %.1f/%.1f%s"), *Role.ToString(),
		Base ? *Base->GetName() : TEXT("(none)"), L.bLoops ? TEXT("") : TEXT(" once"), L.Upper.IsNone() ? TEXT("-") : *L.Upper.ToString(),
		L.bWeapon, L.bHidden, St->PlayRate, E.AimTwist, E.AimPitchNow, bFlinch ? TEXT(" flinch") : bKick ? TEXT(" kick") : TEXT(""));
	if (bTube) E.Look += TEXT(" tube");
}

FString UHrotDpsWorld::PersonLook(int32 EntityId) const { const FEnt* E = Ents.Find(EntityId); return E ? E->Look : FString(); }

// ── actors ──

bool UHrotDpsWorld::MountedGunOfSeated(int32 PersonId, FVector& OutGunCm) const
{
	const FEnt* P = Ents.Find(PersonId);
	if (!P || P->SeatVehicleId == 0 || !P->bNoDrawnSeat) return false;
	for (const TPair<int32, FEnt>& It : Ents)
		if (It.Value.bGun && It.Value.GunCarrier == P->SeatVehicleId)
			if (const AActor* G = It.Value.Actor.Get())
			{
				// the DRAWN gun: its bounds (live 2026-12-12: the roof MG's pivot is ~2 m under its geometry - the eye went under the ground)
				const FBox B = G->GetComponentsBoundingBox(true);
				OutGunCm = B.IsValid ? FVector(B.GetCenter().X, B.GetCenter().Y, B.Max.Z) : G->GetActorLocation();
				return true;
			}
	return false;
}

UHrotVehicleKit* UHrotDpsWorld::KitFor(int32 Id, const FEnt& E) const
{
	if (E.bStanding) if (const TSoftObjectPtr<UHrotVehicleKit>* K = StandingKitsByType.Find(E.TypeId)) return K->LoadSynchronous();
	if (const TSoftObjectPtr<UHrotVehicleKit>* K = KitsByType.Find(E.TypeId)) return K->LoadSynchronous();
	if (const TArray<TSoftObjectPtr<UHrotVehicleKit>>* Ks = KitChoicesByType.Find(E.TypeId); Ks && Ks->Num())   // U-95
		return (*Ks)[HrotDpsTrafficKit::Pick(Id, Ks->Num())].LoadSynchronous();
	const TSoftObjectPtr<UHrotVehicleKit>* Best = nullptr;
	int32 BestLen = -1;
	for (const TPair<FString, TSoftObjectPtr<UHrotVehicleKit>>& P : KitsByDis)   // the longest dotted prefix
		if ((E.Dis == P.Key || E.Dis.StartsWith(P.Key + TEXT("."))) && P.Key.Len() > BestLen) { Best = &P.Value; BestLen = P.Key.Len(); }
	if (Best) return Best->LoadSynchronous();
	// U-19h: a SUMO car HROT took over (DIS 1.1.0.81, the mover's own id): the mover's model family, the mover's own pick - it keeps its look
	switch (HrotDpsTrafficKit::FamilyOf(E.Dis, int32(E.TypeId)))
	{
	case HrotDpsTrafficKit::EFamily::Bus: if (!BusKit.IsNull()) return BusKit.LoadSynchronous(); break;
	case HrotDpsTrafficKit::EFamily::Van: { const int32 I = HrotDpsTrafficKit::Pick(Id, VanKits.Num()); if (I >= 0) return VanKits[I].LoadSynchronous(); break; }
	case HrotDpsTrafficKit::EFamily::Car: { const int32 I = HrotDpsTrafficKit::Pick(Id, CarKits.Num()); if (I >= 0) return CarKits[I].LoadSynchronous(); break; }
	default: break;
	}
	if (HrotDpsDrone::SpanM(E.Dis) > 0.f) return nullptr;   // U-28: a small drone is a drawn quadcopter, never the "any other aircraft" jet
	if (const TSoftObjectPtr<UHrotVehicleKit>* K = KitsByDomain.Find(DomainName(E.Domain))) return K->LoadSynchronous();
	return nullptr;
}

void UHrotDpsWorld::SpawnIfReady(int32 Id, FEnt& E)
{
	if (E.Actor.IsValid() || !E.bHasEntity || !E.bHasState || E.bIsUnit) return;   // a body-less commander gets no stand-in body (DD-024)
	if (E.TypeId == MapCameraType) return;   // U-57: the scenario's saved camera is a view, never a body (HROT draws it as none either)
	if (StandingKitsByType.Contains(E.TypeId) && !E.bStandingDecided)
	{
		// user, usv-harbour-attack: the M2 and the ZU-23 standing on a quay and a deck drew as the roof gun. A weapon system with a standing kit
		// waits a second after it first appears (the vehicles of the same load arrive meanwhile), then takes it if no vehicle stands within 4 m
		const double Now = RealNow();
		if (E.FirstSeenReal < 0) E.FirstSeenReal = Now;
		if (Now - E.FirstSeenReal < 1.0) { DeferredSpawns.Add(Id); return; }
		const FVector P = HrotDpsMotion::ToUnreal(E.Shown, OriginCm).GetLocation();
		bool bNear = false;
		for (const TPair<int32, FEnt>& It : Ents)
		{
			const FEnt& O = It.Value;
			if (It.Key == Id || !O.bHasState || O.bHasPerson || O.Domain == SimNetGateway_Protocol_DdsPlayer_DomainPerson || StandingKitsByType.Contains(O.TypeId)) continue;
			const bool bVehicle = Cast<AHrotVehicle>(O.Actor.Get()) != nullptr || KitsByType.Contains(O.TypeId);
			if (bVehicle && FVector::DistSquared2D(HrotDpsMotion::ToUnreal(O.Shown, OriginCm).GetLocation(), P) < 400.0 * 400.0) { bNear = true; break; }
		}
		E.bStanding = !bNear; E.bStandingDecided = true;   // decided once, either way
		UE_LOG(LogHrotDpsWorld, Display, TEXT("weapon system %d (type %lld): %s"), Id, E.TypeId, bNear ? TEXT("on a vehicle - the roof gun") : TEXT("standing on its own - its standing kit"));
	}
	if (E.Domain == SimNetGateway_Protocol_DdsPlayer_DomainAnimal)
	{
		AActor* A = SpawnAnimal(E, HrotDpsMotion::ToUnreal(E.Shown, OriginCm));
		if (!A) return;
#if WITH_EDITOR
		A->SetActorLabel(FString::Printf(TEXT("DPS_%d_%s"), Id, *E.Name));
#endif
		E.Actor = A;
		++Spawned;
		return;
	}
	// ⚠ measured LIVE (U-18g, showcases/player-station): 510 of 551 entities were Domain Other — HROT's doors (no door state yet, the
	// guide's known gap), groups (teams, squads), score holders, a terrain's own buildings (already in the level). None is a body:
	// counted, never a box (the "never invisible" box is for a vehicle or a person with no model)
	if (E.bObstacle)   // T-084: a roadblock (Domain Other, a cultural feature) is drawn from its Obstacle size
	{
		AActor* A = SpawnObstacle(Id, E, HrotDpsMotion::ToUnreal(E.Shown, OriginCm));
		if (!A) return;
		E.Actor = A;
		++Spawned;
		ApplyObstacleDamage(E);
		return;
	}
	if (E.Domain == SimNetGateway_Protocol_DdsPlayer_DomainOther)   // CE-11089: a shooting-range target (DIS 5, a cultural feature) with a face in its type record
		if (UHrotDpsTargets* Tg = UHrotDpsTargets::Get(this); Tg && Tg->HasFace(E.TypeId))
		{
			AActor* A = Tg->Spawn(Id, E.TypeId, HrotDpsMotion::ToUnreal(E.Shown, OriginCm));
			if (!A) return;
#if WITH_EDITOR
			A->SetActorLabel(FString::Printf(TEXT("DPS_%d_%s"), Id, *E.Name));
#endif
			E.Actor = A; E.DrawnAs = TEXT("target face");
			++Spawned;
			return;
		}
	if (E.Domain == SimNetGateway_Protocol_DdsPlayer_DomainOther) { if (E.DrawnAs.IsEmpty()) Count(TEXT("not drawn: domain Other")); E.DrawnAs = TEXT("not drawn: domain Other"); return; }
	if (E.Domain == SimNetGateway_Protocol_DdsPlayer_DomainMunition && !E.bRound) { E.DrawnAs = TEXT("(waiting for its Round)"); return; }
	// CE-12006 (measured, Stechovice flight 2026-11-24): a person's construction script dresses him (SetCharacterDefinition + SetGroomBinding,
	// 25-60 ms each) - eight in one frame froze it 368 ms. At most MaxPersonSpawnsPerFrame new people a frame; the rest wait their turn (Tick)
	// U-104 E: a person waits up to 0.5 s for his Appearance (the body is chosen by its sex); then he is drawn without it
	if (E.Domain == SimNetGateway_Protocol_DdsPlayer_DomainPerson && !E.bHasAppearance)
	{
		const double Now = RealNow();
		if (E.FirstSeenReal < 0) E.FirstSeenReal = Now;
		if (Now - E.FirstSeenReal < 0.5) { DeferredSpawns.Add(Id); return; }
	}
	if (E.Domain == SimNetGateway_Protocol_DdsPlayer_DomainPerson && MaxPersonSpawnsPerFrame > 0)
	{
		if (PersonSpawnsThisFrame >= MaxPersonSpawnsPerFrame) { DeferredSpawns.Add(Id); return; }
		++PersonSpawnsThisFrame;
	}
	UWorld* W = GetWorld();
	FTransform At = HrotDpsMotion::ToUnreal(E.Shown, OriginCm);
	FActorSpawnParameters P;
	P.SpawnCollisionHandlingOverride = ESpawnActorCollisionHandlingMethod::AlwaysSpawn;
	AActor* A = nullptr;
	if (E.Domain == SimNetGateway_Protocol_DdsPlayer_DomainMunition)
		A = SpawnRound(E, At);
	else if (E.Domain == SimNetGateway_Protocol_DdsPlayer_DomainPerson && (E.Kit = KitOfPerson(Id, E)).IsValid())
	{
		A = SpawnPerson(E, At);
		if (!A) { E.DrawnAs = TEXT("person kit without a body"); return; }
	}
	else if (E.Domain == SimNetGateway_Protocol_DdsPlayer_DomainPerson && !PersonMesh.IsNull())
	{
		ASkeletalMeshActor* M = W->SpawnActor<ASkeletalMeshActor>(At.GetLocation(), At.Rotator(), P);
		USkeletalMeshComponent* C = M->GetSkeletalMeshComponent();
		C->SetSkeletalMeshAsset(PersonMesh.LoadSynchronous());
		E.MeshYaw = PersonMeshYaw;
		if (UAnimationAsset* Clip = PersonClip.LoadSynchronous()) C->PlayAnimation(Clip, true);
		E.DrawnAs = TEXT("person stand-in");
		A = M;
	}
	else if (UHrotVehicleKit* Kit = (E.Domain == SimNetGateway_Protocol_DdsPlayer_DomainPerson) ? nullptr : KitFor(Id, E))
	{
		AHrotVehicle* V = W->SpawnActorDeferred<AHrotVehicle>(AHrotVehicle::StaticClass(), At, nullptr, nullptr,
			ESpawnActorCollisionHandlingMethod::AlwaysSpawn);
		V->Kit = Kit;
		V->Dis = E.Dis;   // U-19h 21: the soundscape picks the engine voice by the entity's DIS
		V->Damage = EHrotVehicleDamage(FMath::Min<uint8>(E.Damage, 2));
		V->TurretYaw = E.TurretYaw; V->GunPitch = E.GunPitch;
		V->FinishSpawning(At);
		E.DrawnAs = Kit->GetName();
		if (Movers.Contains(Id) || TakenOverIds.Contains(Id))   // U-92: a SUMO car HROT took over - drawn by the ONE rule (the type's kit, the id's variant)
		{
			Count(TEXT("traffic takeover"));
			const FMover* M = Movers.Find(Id);
			const AActor* MA = M ? M->Actor.Get() : nullptr;
			TakeoverAt.Add(Id, RealNow());
			UE_LOG(LogHrotDpsWorld, Display, TEXT("traffic takeover: entity %d type %lld drawn as %s; the mover %s%s"), Id, E.TypeId, *Kit->GetName(),
				MA ? TEXT("still drawn, ") : TEXT("already gone"), MA ? *FString::Printf(TEXT("%.2f m from the entity (the jump), mover kit %s"),
					FVector::Dist(MA->GetActorLocation(), At.GetLocation()) / 100.0, MA->IsA<AHrotVehicle>() && Cast<AHrotVehicle>(MA)->Kit ? *Cast<AHrotVehicle>(MA)->Kit->GetName() : TEXT("-")) : TEXT(""));
		}
		A = V;
	}
	else if (E.ParentId != 0)   // ⚠ measured LIVE (U-18g): the M2 HMG mounted on the HMMWV, a vehicle-sized box over its carrier
	{
		E.DrawnAs = TEXT("not drawn: mounted on another entity"); Count(TEXT("not drawn: mounted, no model")); return;
	}
	else   // ⭐ never invisible: a box of the domain's rough size
	{
		AStaticMeshActor* B = W->SpawnActor<AStaticMeshActor>(At.GetLocation(), At.Rotator(), P);
		B->SetMobility(EComponentMobility::Movable);
		B->GetStaticMeshComponent()->SetStaticMesh(LoadObject<UStaticMesh>(nullptr, TEXT("/Engine/BasicShapes/Cube.Cube")));
		const bool bPerson = E.Domain == SimNetGateway_Protocol_DdsPlayer_DomainPerson;
		// ⚠ measured LIVE (U-18g): HROT's WEAPON SYSTEMS (DIS category 50: the M2 HMG, the M134, Kornet — NedTkbCatalog.WeaponSystemType,
		// a pintle / tripod gun) are their own entities, the M2 standing at the HMMWV: a vehicle-sized box hid the HMMWV ⇒ a gun-sized one
		TArray<FString> DisParts; E.Dis.ParseIntoArray(DisParts, TEXT("."));
		const float DroneSpanM = HrotDpsDrone::SpanM(E.Dis);   // U-28: an air drone's category is 50 too
		// ⭐ HROT CE-6557 (R-1067): a weapon system is a land platform of the FIXED GUN (42) or FIXED LAUNCHER (43) category - was 50, which is now
		//   the UNMANNED ground vehicle (a UGV must not become a gun). 📌 2026-12-19: the HMMWV's M2 fell through to the 5 m box and hid the HMMWV
		const int32 DisCat = DisParts.Num() > 3 ? FCString::Atoi(*DisParts[3]) : -1;
		const bool bWeaponSystem = DroneSpanM <= 0.f && DisParts.Num() > 3 && FCString::Atoi(*DisParts[0]) == HrotDisCodes::Kind::Platform
			&& FCString::Atoi(*DisParts[1]) == HrotDisCodes::Domain::Land && (DisCat == HrotDisCodes::LandCategory::FixedGun || DisCat == HrotDisCodes::LandCategory::FixedLauncher);
		// U-19h 21: a weapon system is drawn with the machine gun CUT out of the French VBL's roof (scripts/unreal/hrot_mesh_cut.py: SM_FR_vbl_Body, the roof MG on its
		// mount; our asset /Game/Hrot/Weapons/SM_HrotRoofMg, the pack's mesh untouched): barrel along the mesh's +Y, so yaw -90 turns it onto +X; x1.5 makes its 1.08 m a 1.6 m gun.
		UStaticMesh* Gun = bWeaponSystem ? LoadObject<UStaticMesh>(nullptr, TEXT("/Game/Hrot/Weapons/SM_HrotRoofMg.SM_HrotRoofMg"), nullptr, LOAD_NoWarn | LOAD_Quiet) : nullptr;
		if (DroneSpanM > 0.f)
		{
			// U-28: a quadcopter from engine shapes - a hub, two crossed arms, four rotor discs at the arm tips; dark grey; the entity's point is its centre
			// of gravity (HROT: "feet 0.07 m below"), so the hub sits on it. Span = rotor tip to rotor tip along a diagonal.
			const double Span = DroneSpanM * 100.0, Rotor = Span * 0.28, Arm = (Span - Rotor) * 0.5;   // arm: hub centre to a rotor centre (cm)
			UMaterialInstanceDynamic* Mat = UMaterialInstanceDynamic::Create(LoadObject<UMaterialInterface>(nullptr, TEXT("/Engine/BasicShapes/BasicShapeMaterial.BasicShapeMaterial")), B);
			if (Mat) Mat->SetVectorParameterValue(TEXT("Color"), FLinearColor(0.05f, 0.05f, 0.055f));
			UStaticMesh* Cube = LoadObject<UStaticMesh>(nullptr, TEXT("/Engine/BasicShapes/Cube.Cube"));
			UStaticMesh* Disc = LoadObject<UStaticMesh>(nullptr, TEXT("/Engine/BasicShapes/Cylinder.Cylinder"));
			UStaticMeshComponent* Root = B->GetStaticMeshComponent();   // the root stays unscaled and empty: a rotated part under a stretched parent would shear
			Root->SetStaticMesh(nullptr);
			auto Part = [&](UStaticMesh* Mesh, const FVector& AtCm, const FRotator& Rot, const FVector& SizeCm, UMaterialInterface* M = nullptr)   // engine shapes are 100 cm
			{
				UStaticMeshComponent* C = NewObject<UStaticMeshComponent>(B);
				C->SetStaticMesh(Mesh); C->SetMobility(EComponentMobility::Movable); C->SetCollisionEnabled(ECollisionEnabled::NoCollision);
				C->SetupAttachment(Root); C->SetRelativeTransform(FTransform(Rot, AtCm, SizeCm / 100.0));
				if (M ? M : Mat) C->SetMaterial(0, M ? M : Mat);
				C->RegisterComponent();
				B->AddInstanceComponent(C);
				return C;
			};
			const bool bBomber = DroneSpanM >= 1.f;
			if (bBomber)
			{
				// U-75 (user 2026-12-30: "make the bomber drone bigger, more realistic"): a heavy HEXACOPTER at HROT's own span (NedTkbCatalog
				// DroneKinds.BomberSize 1.2 m - its hit body; the client never draws it another size): six arms, motors, translucent prop discs
				// (the helicopters' M_HrotRotorDisc), a battery on top, two landing skids and its drop rack under the hub with the grenades HROT says
				// it still carries (EntityStatus.AmmoShare x the rack: U-75 RackShells, OnStatus). Hexagon: arm R, prop radius r, R + r = span / 2, R = 2.1 r
				const double Pr = Span * 0.5 / 3.1, R = 2.1 * Pr;
				// ⛔ ROOTED (HrotLoadRooted): a plain static pointer dangled - GC unloaded the material between two spawns and the second bomber crashed (2026-12-30)
				static UMaterialInterface* DiscMat = HrotLoadRooted<UMaterialInterface>(TEXT("/Game/Hrot/Fx/M_HrotRotorDisc.M_HrotRotorDisc"));
				UMaterialInstanceDynamic* Olive = UMaterialInstanceDynamic::Create(LoadObject<UMaterialInterface>(nullptr, TEXT("/Engine/BasicShapes/BasicShapeMaterial.BasicShapeMaterial")), B);
				if (Olive) Olive->SetVectorParameterValue(TEXT("Color"), FLinearColor(0.11f, 0.13f, 0.06f));
				UStaticMesh* Ball = LoadObject<UStaticMesh>(nullptr, TEXT("/Engine/BasicShapes/Sphere.Sphere"));
				Part(Disc, FVector::ZeroVector, FRotator::ZeroRotator, FVector(Span * 0.3, Span * 0.3, Span * 0.11));            // the hub (flight controller)
				Part(Cube, FVector(0, 0, Span * 0.09), FRotator::ZeroRotator, FVector(Span * 0.22, Span * 0.12, Span * 0.08));   // the battery
				for (int32 i = 0; i < 6; ++i)
				{
					const double Yaw = 30.0 + 60.0 * i, Rad = FMath::DegreesToRadians(Yaw);
					const FVector Dir(FMath::Cos(Rad), FMath::Sin(Rad), 0);
					Part(Cube, Dir * R * 0.5, FRotator(0, Yaw, 0), FVector(R, Span * 0.028, Span * 0.028));                   // the arm (a carbon tube)
					Part(Disc, Dir * R + FVector(0, 0, Span * 0.035), FRotator::ZeroRotator, FVector(Span * 0.06, Span * 0.06, Span * 0.05));   // the motor
					Part(Disc, Dir * R + FVector(0, 0, Span * 0.065), FRotator::ZeroRotator, FVector(2 * Pr, 2 * Pr, 0.6), DiscMat ? DiscMat : nullptr);   // the prop
				}
				for (const double Y : { -1.0, 1.0 })   // two skids, each on two struts
				{
					for (const double X : { -1.0, 1.0 })
						Part(Cube, FVector(X * Span * 0.1, Y * Span * 0.12, -Span * 0.13), FRotator(0, 0, -Y * 12.0), FVector(Span * 0.018, Span * 0.018, Span * 0.22));
					Part(Cube, FVector(0, Y * Span * 0.14, -Span * 0.24), FRotator::ZeroRotator, FVector(Span * 0.36, Span * 0.02, Span * 0.02));
				}
				Part(Cube, FVector(0, 0, -Span * 0.075), FRotator::ZeroRotator, FVector(Span * 0.2, Span * 0.05, Span * 0.025));   // the drop rack
				const int32 Rack = BombRack.Contains(E.TypeId) ? BombRack[E.TypeId] : 2;   // HROT's bomber: two M67 (DefineBomberDrone)
				E.RackShells.Reset();
				for (int32 i = 0; i < FMath::Clamp(Rack, 1, 6); ++i)   // M67: a 6.4 cm ball, hung under the rack
				{
					const double X = (i - (FMath::Clamp(Rack, 1, 6) - 1) * 0.5) * 8.0;
					E.RackShells.Add(Part(Ball, FVector(X, 0, -Span * 0.075 - 5.0), FRotator::ZeroRotator, FVector(6.4, 6.4, 7.5), Olive));
				}
				E.RackShown = -1;
				ShowRack(E);
			}
			else
			{
				Part(Cube, FVector::ZeroVector, FRotator::ZeroRotator, FVector(Span * 0.3, Span * 0.18, Span * 0.12));   // the hub (battery, camera, charge)
				for (const double Yaw : { 45.0, -45.0 })
					Part(Cube, FVector::ZeroVector, FRotator(0, Yaw, 0), FVector(2 * Arm, Span * 0.05, Span * 0.04));
				for (const FVector2D D : { FVector2D(1, 1), FVector2D(1, -1), FVector2D(-1, 1), FVector2D(-1, -1) })
					Part(Disc, FVector(D.X * Arm * 0.7071, D.Y * Arm * 0.7071, Span * 0.06), FRotator::ZeroRotator, FVector(Rotor, Rotor, 1.0));
			}
			E.DrawnAs = FString::Printf(TEXT("drone %s %.2f m"), bBomber ? TEXT("hexacopter") : TEXT("quadcopter"), DroneSpanM);
			// U-71 (user 2026-12-30, front-drone-house-look: "quadrocopter drone does no sounds in unreal"): the drone is not an AHrotVehicle, so the
			// soundscape's engines never saw it - its own looping buzz (veh/drone: the steady flight of a drone take), heard to ~250 m, pitched by its size
			if (UHrotSoundscape* Sc = UHrotSoundscape::Get(this))
				if (USoundBase* Buzz = Sc->One(TEXT("veh/drone")))
					UGameplayStatics::SpawnSoundAttached(Buzz, Root, NAME_None, FVector::ZeroVector, EAttachLocation::KeepRelativeOffset, true,
						bBomber ? 1.f : 0.8f, bBomber ? 0.5f : FMath::Clamp(0.6f / FMath::Max(DroneSpanM, 0.2f), 0.7f, 1.6f), FMath::FRandRange(0.f, 5.f),
						// U-75: heard as far as HROT says (NedTkbCatalog DroneKinds: FPV 400 m, recon 100 m, bomber 500 m - its big props a low hum, x0.5)
						Sc->Falloff(bBomber ? 8.f : 4.f, bBomber ? 500.f : DroneSpanM <= 0.4f ? 400.f : 100.f));
		}
		else if (bWeaponSystem && IsPlacedCharge(E.TypeId))
		{
			// live 2027-01-02 (lc-showcase-window-rescue: "incendiary shown as machinegun"): a placed charge (its mounts all grenade-like, "explosive_charge")
			// is the device itself on the ground - the IED model for a home-made one (an incendiary, an IED), else the C4 block
			const FString* Nm = TypeNames.Find(E.TypeId);
			const bool bHomeMade = Nm && (Nm->Contains(TEXT("IED"), ESearchCase::IgnoreCase) || Nm->Contains(TEXT("Incendiar"), ESearchCase::IgnoreCase));
			UStaticMesh* M = HrotLoadRooted<UStaticMesh>(bHomeMade ? TEXT("/Game/Hrot/Munitions/Ied/SM_Ied_Gun.SM_Ied_Gun") : TEXT("/Game/Hrot/Munitions/C4/SM_C4_Gun.SM_C4_Gun"));
			UStaticMeshComponent* C = B->GetStaticMeshComponent();
			C->SetStaticMesh(M); C->SetRelativeScale3D(FVector::OneVector); C->SetRelativeLocationAndRotation(FVector(0, 0, 1.0), FRotator::ZeroRotator);
			E.DrawnAs = FString::Printf(TEXT("placed charge (%s)"), M ? *M->GetName() : TEXT("-"));
		}
		else if (bWeaponSystem && HandWeaponTypes.Contains(E.TypeId))
		{
			// U-102: a hand weapon ITEM - its gun (by its mount's WeaponType, else the kit's 9 mm), lying on its side on the ground; hidden while held
			const TArray<FString>* WTs = MountWeaponTypes.Find(E.TypeId);
			const HrotDpsPeople::FGunLook* G = WTs && WTs->Num() > 0 ? HrotDpsPeople::GunLookFor((*WTs)[0]) : nullptr;
			UStaticMesh* M = G ? GunMeshOf(*G) : nullptr;
			if (!M) M = HrotLoadRooted<UStaticMesh>(TEXT("/Game/Hrot/Weapons/Pistol9mm/SM_Pistol9mm_Pistol.SM_Pistol9mm_Pistol"));
			UStaticMeshComponent* C = B->GetStaticMeshComponent();
			C->SetStaticMesh(M); C->SetRelativeScale3D(FVector::OneVector);
			C->SetRelativeLocationAndRotation(FVector(0, 0, 2.0), FRotator(0.f, 0.f, 90.f));   // on its side, barrel +X
			E.bHandItem = true; E.DrawnAs = FString::Printf(TEXT("hand weapon item (%s)"), M ? *M->GetName() : TEXT("-"));
		}
		else if (Gun)
		{
			constexpr double GunScale = 1.5, LiftCm = 120.0;
			UStaticMeshComponent* C = B->GetStaticMeshComponent();
			C->SetStaticMesh(Gun);
			C->SetRelativeScale3D(FVector(GunScale));
			C->SetRelativeRotation(FRotator(0, -90, 0));
#if WITH_EDITOR
			// ⚠ live 2026-11-25: in an editor run the mesh is still being built when the first gun spawns - its bounds read ZERO, the offset below was
			// not applied and the gun hung metres above and beside its pickup / HMMWV (the cut mesh keeps the VBL's origin). Finish it first.
			FStaticMeshCompilingManager::Get().FinishCompilation({ Gun });
#endif
			const FVector O = Gun->GetBounds().Origin;   // the mesh keeps its place on the VBL's roof: bring its centre to the entity's point (yaw -90: (x, y) -> (y, -x))
			C->SetRelativeLocation(FVector(-O.Y * GunScale, O.X * GunScale, LiftCm - O.Z * GunScale));
			UE_LOG(LogHrotDpsWorld, Display, TEXT("gun mesh %s: bounds origin (%.0f, %.0f, %.0f) cm, extent (%.0f, %.0f, %.0f) cm, relative (%.0f, %.0f, %.0f)"), *Gun->GetName(),
				O.X, O.Y, O.Z, Gun->GetBounds().BoxExtent.X, Gun->GetBounds().BoxExtent.Y, Gun->GetBounds().BoxExtent.Z, C->GetRelativeLocation().X, C->GetRelativeLocation().Y, C->GetRelativeLocation().Z);
			E.DrawnAs = TEXT("weapon-system gun (the VBL's roof MG, cut)");
			E.bGun = true;
		}
		else
		{
			B->GetStaticMeshComponent()->SetRelativeScale3D(bPerson ? FVector(0.4, 0.4, 1.8) : bWeaponSystem ? FVector(1.6, 0.25, 0.35) : FVector(5, 2.5, 2));
			B->GetStaticMeshComponent()->SetRelativeLocation(FVector(0, 0, bPerson ? 90 : bWeaponSystem ? 120 : 100));
			if (bWeaponSystem) E.DrawnAs = TEXT("weapon-system box");
		}
		if (E.DrawnAs.IsEmpty() || E.DrawnAs.StartsWith(TEXT("("))) E.DrawnAs = TEXT("box");
		A = B;
	}
#if WITH_EDITOR
	if (!E.bHasPerson && E.Domain != SimNetGateway_Protocol_DdsPlayer_DomainPerson) A->SetActorLabel(FString::Printf(TEXT("DPS_%d_%s"), Id, *E.Name));   // ⚠ never a person: a rename rebuilds its Blueprint (U-16d)
#endif
	E.Actor = A;
	++Spawned;
	if (E.BridgeLayer != 0) ApplyBridgeLayer(E);   // T-083: its VehicleLook came before its body
	E.LightMaskShown = 0xFFFFFFFFu; ApplyLights(E);   // U-68: a body spawned after its VehicleLook gets its lights
}

float UHrotDpsWorld::FlyOutSpeedMps(uint8 Category)
{
	switch (Category)
	{
	case SimNetGateway_Protocol_DdsPlayer_WeaponCategoryAtgm: return 250.f;      // a TOW / Kornet / Javelin
	case SimNetGateway_Protocol_DdsPlayer_WeaponCategorySam: return 650.f;       // a Stinger / Igla / radar SAM
	case SimNetGateway_Protocol_DdsPlayer_WeaponCategoryAirToAir: return 800.f;
	default: return 600.f;                                                        // a rocket (Hydra 70: ~700)
	}
}

void UHrotDpsWorld::TickFlyOuts(double Real)
{
	constexpr double Grace = 0.25, MaxFlight = 6.0;
	for (int32 I = FlyOuts.Num() - 1; I >= 0; --I)
	{
		FFlyOut& F = FlyOuts[I];
		if (F.EndAt > 0)   // flying: gone a moment after it arrives (its trail is the shot renderer's and fades by itself)
		{
			if (Real > F.EndAt) { if (AActor* A = F.M.Get()) A->Destroy(); FlyOuts.RemoveAt(I); }
			continue;
		}
		if (Real - F.Born < Grace) continue;
		UHrotMissileKind* Kind = nullptr;
		if (const TSoftObjectPtr<UHrotMissileKind>* K = MissileKindsByType.Find(F.Munition)) Kind = K->LoadSynchronous();
		if (!Kind) Kind = DefaultMissileKind.LoadSynchronous();
		if (!Kind) { FlyOuts.RemoveAt(I); continue; }
		const float Speed = FlyOutSpeedMps(F.Category) * 100.f;
		FVector To = F.From + F.Dir * Speed * MaxFlight;
		if (const FEnt* T = F.Target ? Ents.Find(F.Target) : nullptr)
			if (const AActor* TA = T->Actor.Get()) To = TA->GetActorLocation() + FVector(0, 0, 100.f);
		AHrotMissile* M = AHrotMissile::SpawnMissile(GetWorld(), Kind, FTransform((To - F.From).Rotation(), F.From));
		if (!M) { FlyOuts.RemoveAt(I); continue; }
		M->FlyTest(To, Speed, 0.f, -1.f, 0.f, false);   // HROT's own detonation draws the blast
		F.M = M; F.EndAt = Real + FVector::Dist(F.From, To) / Speed + 0.3;
		Count(TEXT("round: missile stand-in (no Round)"));
	}
}

int32 UHrotDpsWorld::TestSeatPeople(AActor* Vehicle, int32 Count)
{
	if (!Vehicle) return 0;
	int32 N = 0;
	for (int32 I = 0; I < Count; ++I)
	{
		FEnt& E = TestRiders.FindOrAdd(-1000 - I);
		E.Kit = PersonKit.LoadSynchronous(); E.bHasPerson = true; E.Name = FString::Printf(TEXT("test rider %d"), I);
		AActor* A = E.Actor.Get();
		if (!A) { A = SpawnPerson(E, Vehicle->GetActorTransform()); E.Actor = A; }
		const TArray<FHrotSeat> Seats = UHrotRiding::SeatsOf(Vehicle);
		if (Seats.IsValidIndex(I) && Seats[I].Name.ToString().StartsWith(TEXT("station"))) { if (A) A->SetActorHiddenInGame(true); continue; }   // a gun's seat: no man
		if (A && UHrotRiding::SitOn(A, Vehicle, I)) ++N;
		else UE_LOG(LogHrotDpsWorld, Warning, TEXT("TestSeatPeople: seat %d of %d not taken (%s)"), I, Seats.Num(), A ? TEXT("SitOn failed") : TEXT("no body"));
	}
	return N;
}

UHrotBuildingDamage* UHrotDpsWorld::Buildings()
{
	if (!BuildingDamage) BuildingDamage = NewObject<UHrotBuildingDamage>(this);
	return BuildingDamage;
}

UHrotGroundChange* UHrotDpsWorld::Ground()
{
	if (!GroundChange) GroundChange = NewObject<UHrotGroundChange>(this);
	return GroundChange;
}

UHrotFelledTrees* UHrotDpsWorld::Trees()
{
	if (!FelledTrees) FelledTrees = NewObject<UHrotFelledTrees>(this);
	return FelledTrees;
}

void UHrotDpsWorld::OnFelledTrees(const FHrotDpsSample& S)
{
	// CE-11110 (gateway DD-042, T-098): one 64 m cell's WHOLE list of felled lone trunks; disposed = they stand again (a seek back)
	const SimNetGateway_Protocol_DdsPlayer_FelledTrees& D = *static_cast<const SimNetGateway_Protocol_DdsPlayer_FelledTrees*>(S.Data);
	TArray<FHrotFelledIn> List;
	if (S.bValid && S.bAlive)
		for (uint32 I = 0; I < D.Trees._length; ++I)
		{
			const SimNetGateway_Protocol_DdsPlayer_FelledTree& T = D.Trees._buffer[I];
			FHrotFelledIn F; F.X = T.X; F.Y = T.Y; F.FelledAt = T.FelledAt; F.FallYaw = T.FallYaw; F.bHasFall = T.HasFall;
			List.Add(F);
		}
	Count(FString::Printf(TEXT("felled tree cell (%d trees)"), List.Num()));
	UE_LOG(LogHrotDpsWorld, Display, TEXT("felled trees cell %s: alive %d, %d trees"), UTF8_TO_TCHAR(D.Cell), S.bValid && S.bAlive, List.Num());
	const FString Cell = UTF8_TO_TCHAR(D.Cell);
	FelledRaw.Add(Cell, MoveTemp(List));
	FelledTreeCount.Remove(Cell);
	ApplyFelledCell(Cell);
}

FString UHrotDpsWorld::NetBayAt(double Xm, double Ym) const
{
	// U-33: the "<key>/<bay>" of the net part whose centre is at (Xm, Ym) - HROT puts a torn bay's entry exactly there (0.6 m tolerance)
	for (const TPair<FString, FPartIn>& It : TerrainParts)
	{
		if (It.Value.Material != TEXT("anti-drone-net") || It.Value.Points.IsEmpty()) continue;
		FVector3d C(0); for (const FVector3d& Q : It.Value.Points) C += Q; C /= double(It.Value.Points.Num());
		if (FMath::Square(C.X - Xm) + FMath::Square(C.Y - Ym) < 0.36)
		{
			int32 Slash; return It.Key.FindLastChar(TEXT('/'), Slash) ? It.Key.Left(Slash) : It.Key;
		}
	}
	return FString();
}

void UHrotDpsWorld::ApplyFelledCell(const FString& Cell)
{
	// U-33: a cell's entries at a net part's centre are TORN BAYS, never trees; the rest go to the felled trees (re-queued only when that set changed)
	const TArray<FHrotFelledIn>* Raw = FelledRaw.Find(Cell);
	TArray<FHrotFelledIn> Trees_;
	if (Raw)
		for (const FHrotFelledIn& F : *Raw)
		{
			const FString Bay = NetBayAt(F.X / 100.0, F.Y / 100.0);
			if (!Bay.IsEmpty()) { if (!TornBays.Contains(Bay)) { TornBays.Add(Bay); PartsChangedAt = RealNow(); Count(TEXT("net bay torn")); } }
			else Trees_.Add(F);
		}
	if (const int32* Was = FelledTreeCount.Find(Cell); Was && *Was == Trees_.Num()) return;
	FelledTreeCount.Add(Cell, Trees_.Num());
	Trees()->QueueCell(Cell, MoveTemp(Trees_));
}

float UHrotDpsWorld::GroundChangeCmAt(const FVector& Unreal) const { return GroundChange ? GroundChange->ChangeCmAt(Unreal) : 0.f; }
bool UHrotDpsWorld::DrawnGroundCm(const FVector& Unreal, double& OutZ) const
{
	UWorld* W = GetWorld();
	if (!W) return false;
	TArray<FHitResult> Hits;
	W->LineTraceMultiByObjectType(Hits, FVector(Unreal.X, Unreal.Y, OriginCm.Z + 50000.0), FVector(Unreal.X, Unreal.Y, OriginCm.Z - 50000.0), FCollisionObjectQueryParams(ECC_WorldStatic),
		FCollisionQueryParams(SCENE_QUERY_STAT(HrotDrawnGround), false));
	for (const FHitResult& H : Hits) if (Cast<ALandscapeProxy>(H.GetActor())) { OutZ = H.ImpactPoint.Z + GroundChangeCmAt(H.ImpactPoint); return true; }
	return false;
}

void UHrotDpsWorld::OnHeightPatch(const FHrotDpsSample& S)
{
	// U-21: a copy (the sample is valid only here), applied on Tick; a disposed key carries only PatchId
	const SimNetGateway_Protocol_DdsPlayer_HeightPatch& D = *static_cast<const SimNetGateway_Protocol_DdsPlayer_HeightPatch*>(S.Data);
	FHrotHeightPatchIn In;
	In.Id = UTF8_TO_TCHAR(D.PatchId);
	In.bAlive = S.bValid && S.bAlive;
	if (In.bAlive)
	{
		In.OriginX = D.OriginX; In.OriginY = D.OriginY; In.Cell = D.Cell; In.Columns = D.Columns; In.Rows = D.Rows;
		In.Heights.Append(D.Heights._buffer, int32(D.Heights._length));
		In.Soil.Append(D.Soil._buffer, int32(D.Soil._length));
	}
	UE_LOG(LogHrotDpsWorld, Display, TEXT("height patch %s: alive %d, %d x %d posts of %.2f m at (%.1f, %.1f), soil %d"), *In.Id, In.bAlive, In.Columns, In.Rows, In.Cell,
		In.OriginX, In.OriginY, In.Soil.Num());
	Count(In.bAlive ? TEXT("height patch") : TEXT("height patch removed"));
	Ground()->QueuePatch(MoveTemp(In));
}

void UHrotDpsWorld::OnTerrainPart(const FHrotDpsSample& S)
{
	// U-30 live (CE-13041; NOTE_UiIntegration_To_UnrealIg_Trench_Boards_Roofs_And_Nets): keyed by Label; a disposed key carries only the label
	const SimNetGateway_Protocol_DdsPlayer_TerrainPart& D = *static_cast<const SimNetGateway_Protocol_DdsPlayer_TerrainPart*>(S.Data);
	const FString Label = UTF8_TO_TCHAR(D.Label);
	if (!(S.bValid && S.bAlive)) { if (TerrainParts.Remove(Label)) PartsChangedAt = RealNow(); return; }
	const FString Mat = UTF8_TO_TCHAR(D.Material);
	const FString Tpl = UTF8_TO_TCHAR(D.Template);
	const bool bBunker = D.Kind == SimNetGateway_Protocol_DdsPlayer_TerrainPartKindBuilding && Tpl == TEXT("bunker");   // U-34: the room has no material, only its template
	const bool bBuried = D.Kind == SimNetGateway_Protocol_DdsPlayer_TerrainPartKindBuried;   // U-35: a buried volume - the landscape's cut, the room's ceiling
	const bool bDeckKind = D.Kind == SimNetGateway_Protocol_DdsPlayer_TerrainPartKindSlab || D.Kind == SimNetGateway_Protocol_DdsPlayer_TerrainPartKindRamp;
	const FString Structure = UTF8_TO_TCHAR(D.Structure);
	// U-67 (user: "only the pylon is rendered from the bridge"): a bridge's slab and ramps arrive GROUND-RELATIVE (DPS guide, DD-036: "Z ... the height
	// ABOVE THE GROUND under that point when GroundRelative (a bridge's slab and ramps, as Deck)") - they were dropped here, so only the pier drew
	const bool bDeck = bDeckKind && !Structure.IsEmpty();
	const bool bDrawn = (!D.GroundRelative || bDeckKind) && (!Mat.IsEmpty() || bBunker || bBuried || bDeck) && D.Points._length >= 3
		&& (bDeckKind || D.Kind == SimNetGateway_Protocol_DdsPlayer_TerrainPartKindBuilding || bBuried);
	if (!bDrawn)
	{
		static TSet<FString> Told;   // U-71 (front-netted-road: "unreal is not rendering any netted road"): say once what a skipped part was
		if (!Told.Contains(Label)) { Told.Add(Label); UE_LOG(LogHrotDpsWorld, Display, TEXT("terrain part %s NOT drawn: kind %d, template '%s', material '%s', structure '%s', %d points, ground-relative %d, height %.2f, base %.2f"),
			*Label, int32(D.Kind), *Tpl, *Mat, *Structure, int32(D.Points._length), int32(D.GroundRelative), D.Height, D.BaseZ); }
		if (TerrainParts.Remove(Label)) PartsChangedAt = RealNow(); Count(TEXT("terrain part: not drawn")); return;
	}
	FPartIn P; P.Kind = uint8(D.Kind); P.Height = D.Height; P.BaseZ = D.BaseZ; P.Material = Mat; P.Template = Tpl; P.Structure = Structure; P.bGroundRel = D.GroundRelative;
	if (bDeck) UE_LOG(LogHrotDpsWorld, Display, TEXT("bridge part %s (%s): %s, %d points, %s, material '%s'"), *Label, *Structure,
		D.Kind == SimNetGateway_Protocol_DdsPlayer_TerrainPartKindSlab ? TEXT("slab") : TEXT("ramp"), int32(D.Points._length), D.GroundRelative ? TEXT("ground-relative") : TEXT("absolute"), *Mat);
	for (uint32 I = 0; I < D.Points._length; ++I) P.Points.Add(FVector3d(D.Points._buffer[I].X, D.Points._buffer[I].Y, D.Points._buffer[I].Z));
	const bool bNet = P.Material == TEXT("anti-drone-net");
	TerrainParts.Add(Label, MoveTemp(P));
	PartsChangedAt = RealNow();
	Count(TEXT("terrain part"));
	if (bNet) { TArray<FString> Cells; FelledRaw.GetKeys(Cells); for (const FString& C : Cells) ApplyFelledCell(C); }   // U-33: a tear that came first
}

void UHrotDpsWorld::OnBuildingPanels(const FHrotDpsSample& S)
{
	// U-37 (gateway DD-044, HROT CE-3708): keyed by Key (a chunk `<key>#k` is its own sample, self-contained); a disposed key carries only the key
	const SimNetGateway_Protocol_DdsPlayer_BuildingPanels& D = *static_cast<const SimNetGateway_Protocol_DdsPlayer_BuildingPanels*>(S.Data);
	const FString Key = UTF8_TO_TCHAR(D.Key);
	const bool bFrame = Key.Contains(TEXT("/frame/"));   // U-49: a vehicle's layout - drawn under the vehicle (TickLayouts), never in the world
	if (!(S.bValid && S.bAlive)) { if (BuildingPanels.Remove(Key)) { if (bFrame) ++LayoutVersion; else PartsChangedAt = RealNow(); } return; }
	FBuildingIn B; B.Label = UTF8_TO_TCHAR(D.Label);
	for (uint32 I = 0; I < D.Panels._length; ++I)
	{
		const auto& Q = D.Panels._buffer[I];
		FPanelIn P; P.A = FVector2d(Q.AX, Q.AY); P.B = FVector2d(Q.BX, Q.BY); P.Base = Q.Base; P.Top = Q.Top; P.Thickness = Q.Thickness;
		P.Material = UTF8_TO_TCHAR(Q.Material); P.OpeningsFirst = Q.OpeningsFirst; P.OpeningsCount = Q.OpeningsCount; P.bMerged = Q.Merged;
		B.Panels.Add(MoveTemp(P));
	}
	for (uint32 I = 0; I < D.Openings._length; ++I)
	{
		const auto& Q = D.Openings._buffer[I];
		FOpeningIn O; O.Kind = uint8(Q.Kind); O.At = Q.At; O.Width = Q.Width; O.Sill = Q.Sill; O.Head = Q.Head; O.bGlazed = Q.Glazed;
		B.Openings.Add(O);
	}
	for (uint32 I = 0; I < D.Walkables._length; ++I)
	{
		const auto& Q = D.Walkables._buffer[I];
		FWalkIn Wk; Wk.Kind = uint8(Q.Kind); Wk.VerticesFirst = Q.VerticesFirst; Wk.VerticesCount = Q.VerticesCount; Wk.TrianglesFirst = Q.TrianglesFirst; Wk.TrianglesCount = Q.TrianglesCount; Wk.bMerged = Q.Merged;
		B.Walkables.Add(Wk);
	}
	for (uint32 I = 0; I < D.Vertices._length; ++I) B.Vertices.Add(FVector3d(D.Vertices._buffer[I].X, D.Vertices._buffer[I].Y, D.Vertices._buffer[I].Z));
	for (uint32 I = 0; I < D.Triangles._length; ++I) B.Triangles.Add(D.Triangles._buffer[I]);
	for (uint32 I = 0; I < D.Ladders._length; ++I)   // U-41 (DD-045): a template's ladders, a tunnel's shaft (on instance #0 of a cut building)
	{
		const auto& Q = D.Ladders._buffer[I];
		B.Ladders.Add({ FVector3d(Q.Foot.X, Q.Foot.Y, Q.Foot.Z), double(Q.TopZ), double(Q.FacingX), double(Q.FacingY) });
	}
	BuildingPanels.Add(Key, MoveTemp(B));
	if (bFrame) { ++LayoutVersion; Count(TEXT("vehicle layout panels")); UE_LOG(LogHrotDpsWorld, Display, TEXT("vehicle layout %s"), *Key); return; }
	PartsChangedAt = RealNow();
	Count(TEXT("building panels"));
}

UStaticMeshComponent* UHrotDpsWorld::DescentPart(AActor* Owner, TWeakObjectPtr<UStaticMeshComponent>& Slot, const TCHAR* Mesh, bool bAbsolute)
{
	if (UStaticMeshComponent* C = Slot.Get()) return C;
	UStaticMesh* M = HrotLoadRooted<UStaticMesh>(*FString::Printf(TEXT("/Game/Hrot/Airborne/%s.%s"), Mesh, Mesh));
	if (!M || !Owner) return nullptr;
	UStaticMeshComponent* C = NewObject<UStaticMeshComponent>(Owner);
	C->SetStaticMesh(M);
	C->SetCollisionEnabled(ECollisionEnabled::NoCollision);
	C->SetupAttachment(Owner->GetRootComponent());
	if (bAbsolute) C->SetUsingAbsoluteLocation(true), C->SetUsingAbsoluteRotation(true), C->SetUsingAbsoluteScale(true);
	C->RegisterComponent();
	Slot = C;
	return C;
}

void UHrotDpsWorld::TickDescent(double Real)
{
	// U-49 (DD-047): the three formulas on our clock (the guide; descent-vectors-v1.json pins them). No allocation in the steady state.
	const double Now = SimNow();
	UWorld* W = GetWorld();
	for (TPair<int32, FEnt>& It : Ents)
	{
		FEnt& E = It.Value;
		AActor* A = E.Actor.Get();
		if (!A) continue;
		if (E.bHasPerson)
		{
			const HrotDpsPeople::FIn& P = E.Person;
			const bool bOn = P.DescentKind != HrotDpsPeople::DescentNone;
			if (!bOn && !E.CanopyComp.IsValid() && !E.FallenComp.IsValid() && !E.SeatComp.IsValid()) continue;
			const uint8 Ph = P.DescentPhase;
			double Opening = -1, Collapse = 0;
			if (bOn && P.DescentKind != HrotDpsPeople::DescentFastRope && P.Canopy != 0 && Ph != HrotDpsPeople::PhaseExit && Ph != HrotDpsPeople::PhaseFreeFalling && Ph != HrotDpsPeople::PhaseFalling)
				Opening = Ph == HrotDpsPeople::PhaseDeploying ? FMath::Clamp((Now - E.DescentPhaseStart) / FMath::Max(0.2, double(P.CanopyOpenSeconds)), 0.05, 1.0) : 1.0;
			if (bOn) Collapse = Ph == HrotDpsPeople::PhaseLanding ? FMath::Clamp((Now - E.DescentPhaseStart) / 1.2, 0.0, 1.0) : Ph == HrotDpsPeople::PhaseLanded ? 1.0 : 0.0;
			if (P.Canopy != E.CanopyShown)   // the kind changed (or first): new meshes
			{
				if (UStaticMeshComponent* C = E.CanopyComp.Get()) C->DestroyComponent();
				if (UStaticMeshComponent* C = E.FallenComp.Get()) C->DestroyComponent();
				E.CanopyComp = nullptr; E.FallenComp = nullptr; E.CanopyShown = P.Canopy;
			}
			const bool bRam = P.Canopy == 2;
			// the canopy: from his shoulders in his body frame; opening squeezes it into a long streamer; collapsing it sinks into the sheet
			const bool bCanopy = Opening >= 0 && Collapse < 0.5;
			if (bCanopy || E.CanopyComp.IsValid())
				if (UStaticMeshComponent* C = DescentPart(A, E.CanopyComp, bRam ? TEXT("SM_HrotCanopy_RamAir") : TEXT("SM_HrotCanopy_Round"), false))
				{
					C->SetVisibility(bCanopy);
					if (bCanopy)
					{
						const double K = FMath::Max(Opening, 0.05);
						// his shoulders: hanging (the jumper) at standing height; the ejected pilot SITS (measured live 2026-12-22: the sitting clip drops
						// his shoulders ~1.05 m - the lines met ~1 m over his head)
						const double ShoulderCm = P.DescentKind == HrotDpsPeople::DescentEjection ? 26.0 : HrotDpsPeople::ShoulderStanding * 100.0;
						C->SetRelativeLocationAndRotation(FVector(0, 0, ShoulderCm), FRotator(0, -E.MeshYaw, 0));   // his BODY frame (not the model's facing)
						C->SetRelativeScale3D(FVector(K, K, FMath::Max(0.05, 1.0 - 2.0 * Collapse)));
					}
				}
			const bool bFallen = bOn && Collapse >= 0.5;   // lying flat behind him once it has come down
			if (bFallen || E.FallenComp.IsValid())
				if (UStaticMeshComponent* C = DescentPart(A, E.FallenComp, bRam ? TEXT("SM_HrotCanopy_RamAirFallen") : TEXT("SM_HrotCanopy_RoundFallen"), false))
				{ C->SetVisibility(bFallen); C->SetRelativeRotation(FRotator(0, -E.MeshYaw, 0)); }
			// the ejection seat: under him while he leaves the aircraft (Exit); not an entity, gone with the phase
			const bool bSeat = bOn && P.DescentKind == HrotDpsPeople::DescentEjection && Ph == HrotDpsPeople::PhaseExit;
			if (bSeat || E.SeatComp.IsValid())
				if (UStaticMeshComponent* C = DescentPart(A, E.SeatComp, TEXT("SM_HrotEjectionSeat"), false))
				{
					C->SetVisibility(bSeat);
					if (bSeat) C->SetRelativeLocationAndRotation(FVector(0, 0, -55.0), FRotator(0, -E.MeshYaw, 0));   // the seat pan under his hips (measured live: the sitting clip's hips ~0.55 m under his origin)
				}
			continue;
		}
		if (E.CargoKind != 0 || E.PlatformComp.IsValid()) TickCargo(E, A, Now);   // CE-11137
		// a helicopter's ropes: straight down from each anchor to the surface under it, at most RopeLength; the spare coiled at the foot
		if (!E.bRopesOut && E.RopeComps.IsEmpty()) continue;
		FHrotDpsPose VP = PoseAt(E, Real);
		VP.Q = HrotDpsMotion::WithBank(VP.Q, E.Bank);
		for (int32 I = 0; I < FMath::Max(E.RopeAnchors.Num(), E.RopeComps.Num()); ++I)
		{
			if (E.RopeComps.Num() <= I) { E.RopeComps.AddDefaulted(); E.CoilComps.AddDefaulted(); }
			const bool bShow = E.bRopesOut && E.RopeAnchors.IsValidIndex(I) && E.RopeLength > 0;
			UStaticMeshComponent* Rope = bShow ? DescentPart(A, E.RopeComps[I], TEXT("SM_HrotRope"), true) : E.RopeComps[I].Get();
			UStaticMeshComponent* Coil = bShow ? DescentPart(A, E.CoilComps[I], TEXT("SM_HrotRopeCoil"), true) : E.CoilComps[I].Get();
			if (Rope) Rope->SetVisibility(bShow);
			if (Coil) Coil->SetVisibility(false);
			if (!bShow || !Rope) continue;
			const FVector3d Top = VP.P + VP.Q.RotateVector(E.RopeAnchors[I]);
			const FVector TopU = HrotDpsMotion::ToUnreal(Top, OriginCm);
			// the surface: the highest static thing at or below the anchor (a roof, a floor, the ground) - never the helicopter itself
			double SurfZ = Top.Z - E.RopeLength - 1.0;
			FHitResult Hit;
			FCollisionQueryParams Q(SCENE_QUERY_STAT(HrotRope), false, A);
			if (W && W->LineTraceSingleByObjectType(Hit, TopU - FVector(0, 0, 5), TopU - FVector(0, 0, (E.RopeLength + 50.0) * 100.0), FCollisionObjectQueryParams(ECC_WorldStatic), Q))
				SurfZ = Top.Z - (TopU.Z - Hit.ImpactPoint.Z) / 100.0;
			const double Drop = Top.Z - SurfZ;
			double FootZ, Spare;
			if (Drop <= 0) { FootZ = Top.Z; Spare = E.RopeLength; }
			else if (Drop <= E.RopeLength) { FootZ = SurfZ; Spare = E.RopeLength - Drop; }
			else { FootZ = Top.Z - E.RopeLength; Spare = 0; }
			Rope->SetWorldLocationAndRotation(TopU, FQuat::Identity);
			Rope->SetWorldScale3D(FVector(1, 1, FMath::Max(0.01, Top.Z - FootZ)));
			if (Coil && Spare > 0.2) { Coil->SetVisibility(true); Coil->SetWorldLocationAndRotation(TopU - FVector(0, 0, (Top.Z - FootZ) * 100.0), FQuat::Identity); }
		}
	}
}

void UHrotDpsWorld::TickCargo(FEnt& E, AActor* A, double Now)
{
	// CE-11137 (DD-049, the guide's "Cargo drop"): in the actor's frame (cm; x forward, z up); the deck = the bottom of the vehicle's own box.
	// The round canopy (hrot_parachutes.py) is 10 m across, its lines meeting at its origin and its skirt 6.5 m up its axis: scaled 2x across
	// (HROT's ~10 m radius) and along an axis tilted out from ONE confluence 5 m over the deck to a skirt 20 m over it, 11.6 m out - so its own
	// lines are the guide's eight lines per canopy and only the four slings are drawn apart
	const bool bDrop = E.CargoKind == SimNetGateway_Protocol_DdsPlayer_DescentKindCargoDrop;
	const uint8 Ph = E.CargoPhase;
	if (!E.CargoBox.IsValid) E.CargoBox = A->CalculateComponentsBoundingBoxInLocalSpace(true, false);
	const FBox& B = E.CargoBox;
	if (!B.IsValid) return;
	const double Deck = B.Min.Z;
	// the platform: under it while dropping, or landed and still lashed (HROT's rule); 1 m longer, 0.6 m wider than the vehicle, its top the deck
	const bool bPlatform = bDrop || (E.bCargoTouchedDown && E.bCargoRigged);
	if (bPlatform || E.PlatformComp.IsValid())
		if (UStaticMeshComponent* C = DescentPart(A, E.PlatformComp, TEXT("SM_HrotCargoPlatform"), false))
		{
			C->SetVisibility(bPlatform);
			C->SetRelativeLocationAndRotation(FVector(B.GetCenter().X, B.GetCenter().Y, Deck), FRotator::ZeroRotator);
			C->SetRelativeScale3D(FVector((B.GetSize().X + 100.0) / 100.0, (B.GetSize().Y + 60.0) / 100.0, 1.0));
		}
	// opening: the men's formula with CanopyOpenSeconds (none out at Exit); collapse runs in LANDED (a man's in Landing)
	double Opening = -1, Collapse = 0;
	if (bDrop && Ph != SimNetGateway_Protocol_DdsPlayer_DescentPhaseExit)
		Opening = Ph == SimNetGateway_Protocol_DdsPlayer_DescentPhaseDeploying ? FMath::Clamp((Now - E.DescentPhaseStart) / FMath::Max(0.2, double(E.CargoOpenSeconds)), 0.05, 1.0) : 1.0;
	if (bDrop && Ph == SimNetGateway_Protocol_DdsPlayer_DescentPhaseLanded) Collapse = FMath::Clamp((Now - E.DescentPhaseStart) / 1.2, 0.0, 1.0);
	const bool bUp = Opening >= 0 && Collapse < 0.5, bFallen = bDrop && Collapse >= 0.5;
	const FVector Conf(B.GetCenter().X, B.GetCenter().Y, Deck + 500.0);
	for (int32 I = 0; I < 3; ++I)
	{
		const double Az = FMath::DegreesToRadians(120.0 * I);   // one ahead, 120 degrees apart
		const FVector Axis(1160.0 * FMath::Cos(Az), 1160.0 * FMath::Sin(Az), 1500.0);
		if (bUp || E.CargoCanopyComps[I].IsValid())
			if (UStaticMeshComponent* C = DescentPart(A, E.CargoCanopyComps[I], TEXT("SM_HrotCanopy_Round"), false))
			{
				C->SetVisibility(bUp);
				if (bUp)
				{
					const bool bFailed = I >= 3 - E.CargoFailed;   // the LAST CargoFailedCanopies stay streamers
					const double K = bFailed ? 0.06 : FMath::Max(Opening, 0.05);
					C->SetRelativeLocationAndRotation(Conf, FRotationMatrix::MakeFromZ(Axis).Rotator());
					C->SetRelativeScale3D(FVector(2.0 * K, 2.0 * K, Axis.Size() / 650.0 * FMath::Max(0.05, 1.0 - 2.0 * Collapse)));
				}
			}
		if (bFallen || E.CargoFallenComps[I].IsValid())   // flat behind the platform, side by side; the lines go
			if (UStaticMeshComponent* C = DescentPart(A, E.CargoFallenComps[I], TEXT("SM_HrotCanopy_RoundFallen"), false))
			{
				C->SetVisibility(bFallen);
				C->SetRelativeLocationAndRotation(FVector(B.Min.X - 50.0, B.GetCenter().Y + 1100.0 * (I - 1), Deck - 35.0), FRotator::ZeroRotator);
				C->SetRelativeScale3D(FVector(2.0, 2.0, 1.0));
			}
	}
	// four slings from the confluence to the platform's corners (the rope mesh runs 1 m DOWN its -z: aimed and stretched)
	for (int32 I = 0; I < 4; ++I)
	{
		const bool bSling = bDrop && Collapse < 0.5;
		if (!bSling && !E.SlingComps[I].IsValid()) continue;
		if (UStaticMeshComponent* C = DescentPart(A, E.SlingComps[I], TEXT("SM_HrotRope"), false))
		{
			C->SetVisibility(bSling);
			if (!bSling) continue;
			const FVector Corner((I & 1) ? B.Max.X + 50.0 : B.Min.X - 50.0, (I & 2) ? B.Max.Y + 30.0 : B.Min.Y - 30.0, Deck);
			const FVector D = Corner - Conf;
			C->SetRelativeLocationAndRotation(Conf, FRotationMatrix::MakeFromZ(-D).Rotator());
			C->SetRelativeScale3D(FVector(1.0, 1.0, D.Size() / 100.0));
		}
	}
}

void UHrotDpsWorld::TickDisplaySmoke(double Real)
{
	// CE-11136 (DD-048): a world-space trail of puffs from the kit's nozzle (the shot renderer's, as a missile's), one every 1.5 m of the path (from 3 m across), in
	// the received colour, to ~22 m (HROT's map: 0.5 m to ~11 m half width) over 45 s. A replay seek (a new TimelineEpoch)
	// takes the trail away: one sample cannot rebuild the path flown before it (our note's §3; the guide: "start it fresh")
	UHrotShotRenderer* SR = nullptr;
	const int64 NowEpoch = TimelineEpochNow();
	for (TPair<int32, FEnt>& It : Ents)
	{
		FEnt& E = It.Value;
		const int32 Tag = It.Key | (1 << 30);
		if (E.SmokeEpoch != NowEpoch)
		{
			if (!SR) SR = UHrotShotRenderer::Get(GetWorld());
			if (SR && E.SmokeEpoch != 0) SR->RemovePuffs(Tag);
			E.SmokeEpoch = NowEpoch; E.bSmokeHasLast = false;
		}
		if (!E.bDisplaySmoke) continue;
		AHrotVehicle* V = Cast<AHrotVehicle>(E.Actor.Get());
		if (!V) continue;
		if (!SR) SR = UHrotShotRenderer::Get(GetWorld());
		if (!SR) return;
		FVector P;
		if (V->Kit && !V->Kit->SmokeNozzle.IsNearlyZero() && V->Hull) P = V->Hull->GetComponentTransform().TransformPosition(V->Kit->SmokeNozzle);
		else { const FBox Bx = V->CalculateComponentsBoundingBoxInLocalSpace(true, false); P = V->GetActorTransform().TransformPosition(FVector(Bx.Min.X, 0, Bx.GetCenter().Z)); }
		const uint32 C = E.SmokeRgba;
		const FLinearColor Col = FLinearColor::FromSRGBColor(FColor(uint8(C >> 24), uint8(C >> 16), uint8(C >> 8)));
		const float Alpha = (C & 0xFF) ? float(C & 0xFF) / 255.f : 1.f;
		auto Puff = [&](const FVector& At) { SR->AddPuffTinted(At, 300.f, 2200.f, 45.f, Col, 15.f, 0.85f * Alpha, 0.05f, -1e9f, FVector::ZeroVector, 1.f, 0.f, Tag); };
		if (!E.bSmokeHasLast) { Puff(P); E.SmokeLastU = P; E.bSmokeHasLast = true; continue; }
		const FVector D = P - E.SmokeLastU;
		const double Len = D.Size();
		if (Len > 50000.0) { E.SmokeLastU = P; continue; }   // a jump (a teleport, a respawn): no 500 m streak
		const double Space = 150.0;   // live 2026-12-25: 3 m between 1 m puffs drew a string of beads
		const int32 N = FMath::Min(int32(Len / Space), 64);
		for (int32 K = 1; K <= N; ++K) Puff(E.SmokeLastU + D * (K * Space / Len));
		if (N > 0) E.SmokeLastU += D * (N * Space / Len);
	}
}

void UHrotDpsWorld::TickLayouts()
{
	// U-49 (DD-046): a vehicle's layout UNDER its actor - the pieces its model does NOT draw (Merged false): floors, stairs, decks as up faces,
	// walls as both faces (no openings cut: no unmerged wall with openings is known - the bus and the LCM are all merged, the C-130 has none).
	// Coordinates are the vehicle's HROT frame (x forward, y left, z up from its origin); the actor carries its model's offsets (MeshYaw, MeshZ,
	// the CG drop), so the mesh sits at their inverse in the actor
	for (TPair<int32, FEnt>& It : Ents)
	{
		FEnt& E = It.Value;
		if (E.Layout.IsEmpty() || E.LayoutBuilt == LayoutVersion) continue;
		AActor* A = E.Actor.Get();
		if (!A) continue;
		TArray<const FBuildingIn*> Chunks;
		for (const TPair<FString, FBuildingIn>& B : BuildingPanels)
			if (B.Key == E.Layout || B.Key.StartsWith(E.Layout + TEXT("#"))) Chunks.Add(&B.Value);
		if (Chunks.IsEmpty()) continue;   // not arrived yet
		E.LayoutBuilt = LayoutVersion;
		TArray<FVector> V; TArray<int32> T; TArray<FVector> N; TArray<FVector2D> UV;
		auto Add = [&](const FVector3d& Q, const FVector& Nrm) { const FVector X = HrotDpsMotion::ToUnreal(Q); V.Add(X); N.Add(Nrm); UV.Add(FVector2D(X.X / 100.0, X.Y / 100.0)); return V.Num() - 1; };
		int32 Floors = 0, Walls = 0, Skipped = 0;
		for (const FBuildingIn* Bd : Chunks)
		{
			for (const FWalkIn& Wk : Bd->Walkables)
			{
				if (Wk.bMerged) { ++Skipped; continue; }
				for (int32 K = 0; K + 2 < Wk.TrianglesCount; K += 3)
				{
					const int32 Ti = Wk.TrianglesFirst + K;
					if (!Bd->Triangles.IsValidIndex(Ti + 2)) break;
					FVector3d P[3];
					bool bOk = true;
					for (int32 J = 0; J < 3; ++J) { const int32 Vi = Wk.VerticesFirst + Bd->Triangles[Ti + J]; if (!Bd->Vertices.IsValidIndex(Vi)) { bOk = false; break; } P[J] = Bd->Vertices[Vi]; }
					if (!bOk) continue;
					const double Cz = (P[1].X - P[0].X) * (P[2].Y - P[0].Y) - (P[1].Y - P[0].Y) * (P[2].X - P[0].X);
					if (Cz < 0) Swap(P[1], P[2]);   // counter-clockwise in HROT = clockwise after the y mirror = Unreal's front face, up (as Tri1)
					const int32 B0 = Add(P[0], FVector::UpVector); Add(P[1], FVector::UpVector); Add(P[2], FVector::UpVector);
					T.Append({ B0, B0 + 1, B0 + 2 });
				}
				++Floors;
			}
			for (const FPanelIn& P : Bd->Panels)
			{
				if (P.bMerged) { ++Skipped; continue; }
				const FVector3d Q[4] = { {P.A.X, P.A.Y, P.Base}, {P.B.X, P.B.Y, P.Base}, {P.B.X, P.B.Y, P.Top}, {P.A.X, P.A.Y, P.Top} };
				for (int32 Side = 0; Side < 2; ++Side)
				{
					const int32 B0 = V.Num();
					for (int32 J = 0; J < 4; ++J) Add(Q[Side ? 3 - J : J], FVector::UpVector);
					T.Append({ B0, B0 + 1, B0 + 2, B0, B0 + 2, B0 + 3 });
				}
				++Walls;
			}
		}
		UProceduralMeshComponent* M = E.LayoutMesh.Get();
		if (!M)
		{
			M = NewObject<UProceduralMeshComponent>(A, TEXT("Layout"));
			M->SetupAttachment(A->GetRootComponent());
			M->SetCollisionEnabled(ECollisionEnabled::NoCollision);   // HROT walks the men on it; our traces must still find the ground
			M->RegisterComponent();
			if (UMaterialInterface* Base = HrotLoadRooted<UMaterialInterface>(TEXT("/Engine/BasicShapes/BasicShapeMaterial.BasicShapeMaterial")))
			{
				UMaterialInstanceDynamic* Mi = UMaterialInstanceDynamic::Create(Base, M);
				Mi->SetVectorParameterValue(TEXT("Color"), FLinearColor(0.13f, 0.14f, 0.13f));   // a hold's dark grey floor plates
				M->SetMaterial(0, Mi);
			}
			E.LayoutMesh = M;
		}
		M->ClearAllMeshSections();
		if (T.Num()) { M->CreateMeshSection(0, V, T, N, UV, TArray<FColor>(), TArray<FProcMeshTangent>(), false); M->UpdateBounds(); }
		const float* Drop = RestDropCm.Find(E.TypeId);
		M->SetRelativeTransform(FTransform(FRotator(0, -E.MeshYaw, 0), FVector(0, 0, -(E.MeshZ + (Drop ? *Drop : 0.f)))));
		Count(TEXT("vehicle layout drawn"));
		UE_LOG(LogHrotDpsWorld, Display, TEXT("vehicle %d (%s): layout %s drawn - %d floors / stairs, %d walls, %d merged pieces skipped (the model draws them)"),
			It.Key, *E.Name, *E.Layout, Floors, Walls, Skipped);
	}
}

void UHrotDpsWorld::TickParts(double)
{
	// U-30 live: the same prisms as the offline mesher (scripts/unreal/hrot_parts_mesh.py) - a slab's corners are its TOP (boards drawn 5 cm thick,
	// any other slab 30 cm); a prism with a material stands from BaseZ up Height. Slots by material: the trench floor, the thin roof, the net, the rest -
	// the look level's own materials (MI_HrotTrenchFloor, MI_HrotBranchRoof: the woods' leaf litter, user 2026-12-18/19)
	PartsChangedAt = -1.0;
	UWorld* W = GetWorld();
	if (!W) return;
	if (AActor* Old = PartsActor.Get()) Old->Destroy();
	PartsActor = nullptr;
	// U-35 — the BURIED volumes (DESIGN_Buried_Buildings_And_Moving_Rooms §8): each footprint triangulated, in Unreal cm, to the ground material's cut;
	// their buildings (the label before "/buried/") are drawn from INSIDE - no solid block, no bunker dressing (no roof: the earth is the lid)
	TSet<FString> BuriedOwners;
	TMap<FString, TArray<UE::Geometry::FIndex3i>> BuriedTris;
	{
		TArray<FVector4f> Rows;
		for (const TPair<FString, FPartIn>& It : TerrainParts)
		{
			const FPartIn& P = It.Value;
			if (P.Kind != uint8(SimNetGateway_Protocol_DdsPlayer_TerrainPartKindBuried)) continue;
			const int32 At = It.Key.Find(TEXT("/buried/"), ESearchCase::CaseSensitive, ESearchDir::FromEnd);
			if (At > 0) BuriedOwners.Add(It.Key.Left(At));
			TArray<FVector3d> R = P.Points; if (R.Num() > 1 && R[0].Equals(R.Last())) R.Pop();
			TArray<FVector2d> R2; for (const FVector3d& Q : R) R2.Add(FVector2d(Q.X, Q.Y));
			TArray<UE::Geometry::FIndex3i>& T = BuriedTris.Add(It.Key);
			PolygonTriangulation::TriangulateSimplePolygon<double>(R2, T);
			const double Zf = HrotDpsMotion::ToUnreal(FVector3d(0, 0, P.BaseZ - 0.01), OriginCm).Z, Zc = HrotDpsMotion::ToUnreal(FVector3d(0, 0, P.BaseZ + P.Height + 0.01), OriginCm).Z;
			for (const UE::Geometry::FIndex3i& Tr : T)
			{
				const FVector A = HrotDpsMotion::ToUnreal(R[Tr.A], OriginCm), B = HrotDpsMotion::ToUnreal(R[Tr.B], OriginCm), C = HrotDpsMotion::ToUnreal(R[Tr.C], OriginCm);
				Rows.Add(FVector4f(float(A.X), float(A.Y), float(B.X), float(B.Y)));
				Rows.Add(FVector4f(float(C.X), float(C.Y), float(Zf), float(Zc)));
			}
		}
		Ground()->SetBuried(MoveTemp(Rows));
	}
	if (TerrainParts.IsEmpty() && BuildingPanels.IsEmpty()) return;
	// U-37: the labels HROT sends as walls (DPS_BuildingPanels) - never their solid block, their bunker dress or a buried volume's plank shell
	TSet<FString> Paneled;
	for (const TPair<FString, FBuildingIn>& It : BuildingPanels) if (!It.Value.Label.StartsWith(TEXT("frame/"))) Paneled.Add(It.Value.Label);
	struct FSec { TArray<FVector> V; TArray<int32> T; TArray<FVector> N; TArray<FVector2D> UV; };
	constexpr int32 NSec = 13;
	FSec Sec[NSec];   // 0 floor, 1 roof (the ground's look), 2 net, 3 other, 4 camouflage net, 5 a bunker's plank walls (U-34); U-37 walls: 6 brick, 7 plaster (concrete), 8 old plaster (any other), 9 glass, 10 window frame; U-67: 11 a bridge deck's top, 12 its concrete
	auto SlotOf = [](const FString& M) { return M == TEXT("boards") ? 0 : (M == TEXT("branches") || M == TEXT("log-earth")) ? 1 : M == TEXT("anti-drone-net") ? 2 : M == TEXT("camo-net") ? 4 : 3; };
	// U-33: a net is a SHEET (UVs in metres: the material's lattice at true scale), never a box; the vertex at HROT (x, y, z)
	auto Vtx = [this](FSec& S, const FVector3d& Q, double U, double Vv, const FVector& Nrm)
	{
		S.V.Add(HrotDpsMotion::ToUnreal(Q, OriginCm)); S.N.Add(Nrm); S.UV.Add(FVector2D(U, Vv)); return S.V.Num() - 1;
	};
	// a grid sheet over the corners A (u 0, v 0), B (u 1), D (v 1) - Pos(u, v) gives the point, so a sheet can sag or hang
	auto Sheet = [&](FSec& S, int32 Nu, int32 Nv, double LenU, double LenV, TFunctionRef<FVector3d(double, double)> Pos)
	{
		const int32 B0 = S.V.Num();
		for (int32 J = 0; J <= Nv; ++J)
			for (int32 I = 0; I <= Nu; ++I)
				Vtx(S, Pos(double(I) / Nu, double(J) / Nv), LenU * I / Nu, LenV * J / Nv, FVector::UpVector);
		for (int32 J = 0; J < Nv; ++J)
			for (int32 I = 0; I < Nu; ++I)
			{
				const int32 A = B0 + J * (Nu + 1) + I, B = A + 1, Cc = A + (Nu + 1), Dd = Cc + 1;
				S.T.Append({ A, B, Dd, A, Dd, Cc });   // two-sided materials: either winding shows
			}
	};

	auto Quad = [this](FSec& S, const FVector3d& A, const FVector3d& B, const FVector3d& C, const FVector3d& Dd)
	{
		const FVector U[4] = { HrotDpsMotion::ToUnreal(A, OriginCm), HrotDpsMotion::ToUnreal(B, OriginCm), HrotDpsMotion::ToUnreal(C, OriginCm), HrotDpsMotion::ToUnreal(Dd, OriginCm) };
		const FVector Nrm = FVector::CrossProduct(U[2] - U[0], U[1] - U[0]).GetSafeNormal();
		const int32 Base = S.V.Num();
		// UVs in 2 m: plan X, Y on a flat face; along the face and up on a steep one (U-37: a wall's texture is not streaked down its height)
		const bool bFlat = FMath::Abs(Nrm.Z) > 0.7;
		for (const FVector& X : U) { S.V.Add(X); S.N.Add(Nrm); S.UV.Add(bFlat ? FVector2D(X.X / 200.0, X.Y / 200.0) : FVector2D((X.X * -Nrm.Y + X.Y * Nrm.X) / 200.0, -X.Z / 200.0)); }
		S.T.Append({ Base, Base + 1, Base + 2, Base, Base + 2, Base + 3 });
	};
	// a pole: a thin square post (8 cm) from Z0 to Z1 - look only (HROT models no supports; a net floating in the air reads wrong)
	auto Pole = [&](FSec& S, const FVector3d& At, double Z0, double Z1)
	{
		const double H = 0.04;
		const FVector3d C[4] = { {At.X - H, At.Y - H, 0}, {At.X + H, At.Y - H, 0}, {At.X + H, At.Y + H, 0}, {At.X - H, At.Y + H, 0} };
		for (int32 I = 0; I < 4; ++I)
		{
			const FVector3d& A = C[I]; const FVector3d& B = C[(I + 1) % 4];
			Quad(S, FVector3d(A.X, A.Y, Z0), FVector3d(B.X, B.Y, Z0), FVector3d(B.X, B.Y, Z1), FVector3d(A.X, A.Y, Z1));
		}
	};
	// both windings: a room is seen from inside (buried) and from outside
	auto Quad2 = [&](FSec& S, const FVector3d& A, const FVector3d& B, const FVector3d& C, const FVector3d& Dd) { Quad(S, A, B, C, Dd); Quad(S, Dd, C, B, A); };
	// U-37: ONE face of a flat triangle, facing up (a floor, a stair) or down (a ceiling seen from the room) - two coplanar faces of a two-sided
	// material fight (measured: the dugout room's floor drew black); the HROT winding is made counter-clockwise from above for an up face
	auto Tri1 = [this](FSec& S, FVector3d A, FVector3d B, FVector3d C, bool bUp)
	{
		const double Cz = (B.X - A.X) * (C.Y - A.Y) - (B.Y - A.Y) * (C.X - A.X);
		if ((Cz > 0) != bUp) Swap(B, C);
		const FVector Nrm = bUp ? FVector::UpVector : FVector::DownVector;
		const int32 Base = S.V.Num();
		for (const FVector3d& Q : { A, B, C }) { const FVector X = HrotDpsMotion::ToUnreal(Q, OriginCm); S.V.Add(X); S.N.Add(Nrm); S.UV.Add(FVector2D(X.X / 200.0, X.Y / 200.0)); }
		S.T.Append({ Base, Base + 1, Base + 2 });
	};
	// U-37: the drawn ground's height (Unreal cm) under a HROT point - the landscape's collision plus the scenario's reshaping (a trench); a
	// buried volume's ceiling over it is open to the sky (the side dugout's steps in the trench wall's notch) and is not drawn
	auto GroundCmAt = [&](const FVector3d& Q, double& OutZ)
	{
		const FVector Flat = HrotDpsMotion::ToUnreal(FVector3d(Q.X, Q.Y, 0.0), OriginCm);
		TArray<FHitResult> Hits;
		W->LineTraceMultiByObjectType(Hits, FVector(Flat.X, Flat.Y, OriginCm.Z + 50000.0), FVector(Flat.X, Flat.Y, OriginCm.Z - 50000.0), FCollisionObjectQueryParams(ECC_WorldStatic), FCollisionQueryParams(SCENE_QUERY_STAT(HrotCeilingGround), false));
		for (const FHitResult& H : Hits) if (Cast<ALandscapeProxy>(H.GetActor())) { OutZ = H.ImpactPoint.Z + GroundChangeCmAt(H.ImpactPoint); return true; }
		return false;
	};
	int32 Nets = 0, Torn = 0, Bunkers = 0, Buried = 0, BridgeParts = 0;
	for (const TPair<FString, FPartIn>& It : TerrainParts)
	{
		const FPartIn& P = It.Value;
		if (P.Kind == uint8(SimNetGateway_Protocol_DdsPlayer_TerrainPartKindBuried))
		{
			// U-35 — the room's CEILING (timber, under the earth: a buried building has no roof slab); a building whose template the client does not
			// draw from inside (any but the bunker's room) also gets its shell - plank walls round the footprint and a board floor (its doors and inner
			// walls are not drawn: HROT's template is not on the wire)
			TArray<FVector3d> R = P.Points; if (R.Num() > 1 && R[0].Equals(R.Last())) R.Pop();
			const TArray<UE::Geometry::FIndex3i>* T = BuriedTris.Find(It.Key);
			const double Zf = P.BaseZ, Zc = P.BaseZ + P.Height;
			const int32 At = It.Key.Find(TEXT("/buried/"), ESearchCase::CaseSensitive, ESearchDir::FromEnd);
			const FPartIn* Owner = At > 0 ? TerrainParts.Find(It.Key.Left(At)) : nullptr;
			const bool bShell = !(Owner && Owner->Template == TEXT("bunker")) && !(At > 0 && Paneled.Contains(It.Key.Left(At)));   // U-37: its own walls come as panels
			if (T)
				for (const UE::Geometry::FIndex3i& Tr : *T)
				{
					auto Tri = [&](FSec& S, double Z, bool bUp)
					{
						const FVector3d A(R[Tr.A].X, R[Tr.A].Y, Z), B(R[Tr.B].X, R[Tr.B].Y, Z), C(R[Tr.C].X, R[Tr.C].Y, Z);
						Tri1(S, A, B, C, bUp);
					};
					double Gz = 0.0;
					const FVector3d Mid((R[Tr.A] + R[Tr.B] + R[Tr.C]) / 3.0);
					const double CeilCm = HrotDpsMotion::ToUnreal(FVector3d(0, 0, Zc - 0.03), OriginCm).Z;
					const bool bGround = GroundCmAt(Mid, Gz);
					if (!bGround || CeilCm < Gz - 5.0) Tri(Sec[5], Zc - 0.03, false);   // U-37: none where the volume is open to the sky
					UE_LOG(LogHrotDpsWorld, Display, TEXT("buried ceiling %s at (%.2f, %.2f): ceiling %.2f m, drawn ground %.2f m - %s"), *It.Key, Mid.X, Mid.Y, Zc,
						bGround ? (Gz - OriginCm.Z) / 100.0 : -999.0, (!bGround || CeilCm < Gz - 5.0) ? TEXT("drawn") : TEXT("SKIPPED (open to the sky)"));
					if (bShell) Tri(Sec[0], Zf + 0.02, true);
				}
			if (bShell)
				for (int32 I = 0; I < R.Num(); ++I)
				{
					const FVector3d& A = R[I]; const FVector3d& B = R[(I + 1) % R.Num()];
					Quad2(Sec[5], FVector3d(A.X, A.Y, Zf), FVector3d(B.X, B.Y, Zf), FVector3d(B.X, B.Y, Zc), FVector3d(A.X, A.Y, Zc));
				}
			// U-37 — the SKIRT: round the ceiling, a plank face from it up toward the ground (at most 2 m). Where a neighbour's ceiling is higher (the
			// side dugout's passage steps down 1.9 / 1.6 / 1.3 m) the face between the two ceilings is nobody's - without it a man looks up through
			// the landscape's underside at the sky (user 2026-12-20: "it looks like I see the terrain from the bottom"). Inside the uncut earth it is unseen
			for (int32 I = 0; I < R.Num(); ++I)
			{
				const FVector3d& A = R[I]; const FVector3d& B = R[(I + 1) % R.Num()];
				double Gz = 0.0;
				if (!GroundCmAt((A + B) * 0.5, Gz)) continue;
				const double Top = FMath::Min((Gz - OriginCm.Z) / 100.0 - 0.02, Zc + 2.0);
				if (Top <= Zc) continue;   // open to the sky here (the notch): no ceiling, no skirt
				Quad2(Sec[5], FVector3d(A.X, A.Y, Zc - 0.03), FVector3d(B.X, B.Y, Zc - 0.03), FVector3d(B.X, B.Y, Top), FVector3d(A.X, A.Y, Top));
			}
			++Buried;
			continue;
		}
		if (P.Kind == uint8(SimNetGateway_Protocol_DdsPlayer_TerrainPartKindBuilding) && Paneled.Contains(It.Key))
			continue;   // U-37: drawn from its walls below
		if (P.Kind == uint8(SimNetGateway_Protocol_DdsPlayer_TerrainPartKindBuilding) && BuriedOwners.Contains(It.Key) && P.Template != TEXT("bunker"))
			continue;   // U-35: a buried building is not a solid block - its volume's shell is drawn above
		if (P.Template == TEXT("bunker") && P.Points.Num() >= 4)
		{
			// U-34 — the ROOM's walls (BaseZ up Height) as plank sheets, the door wall (the one facing the approach) with a 0.9 m gap and a lintel at 2.1 m (CE-3700: the template's door head, was 1.9)
			// (the template's door, assets/buildings/bunker.building.json), and its floor; the roof, the approach and the dress are the other parts / DressBunker
			FString Key = It.Key; Key.RemoveFromEnd(TEXT("/0"));
			const FPartIn* Ap = TerrainParts.Find(Key + TEXT("/boards/approach"));
			FVector3d C(0); for (const FVector3d& Q : P.Points) C += Q; C /= double(P.Points.Num());
			FVector3d Door(0, -1, 0);
			if (Ap && Ap->Points.Num()) { FVector3d A(0); for (const FVector3d& Q : Ap->Points) A += Q; A /= double(Ap->Points.Num()); Door = FVector3d(A.X - C.X, A.Y - C.Y, 0).GetSafeNormal(); }
			const double Z0 = P.BaseZ, Z1 = P.BaseZ + FMath::Max(P.Height, 2.0f);
			TArray<FVector3d> R = P.Points; if (R.Num() > 1 && R[0].Equals(R.Last())) R.Pop();
			FSec& Planks = Sec[5];
			for (int32 I = 0; I < R.Num(); ++I)
			{
				const FVector3d A(R[I].X, R[I].Y, 0), B(R[(I + 1) % R.Num()].X, R[(I + 1) % R.Num()].Y, 0);
				const FVector3d Mid = (A + B) * 0.5; const FVector3d Out = FVector3d(Mid.X - C.X, Mid.Y - C.Y, 0).GetSafeNormal();
				const bool bIn = BuriedOwners.Contains(It.Key);   // U-35: a buried room is seen from inside
				auto Wall = [&](const FVector3d& P0, const FVector3d& P1, double Za, double Zb)
				{
					if (bIn) Quad2(Planks, FVector3d(P0.X, P0.Y, Za), FVector3d(P1.X, P1.Y, Za), FVector3d(P1.X, P1.Y, Zb), FVector3d(P0.X, P0.Y, Zb));
					else Quad(Planks, FVector3d(P0.X, P0.Y, Za), FVector3d(P1.X, P1.Y, Za), FVector3d(P1.X, P1.Y, Zb), FVector3d(P0.X, P0.Y, Zb));
				};
				if (FVector3d::DotProduct(Out, Door) > 0.7)
				{
					const FVector3d Dir = (B - A).GetSafeNormal(); const double L = (B - A).Size(), G0 = L * 0.5 - 0.45, G1 = L * 0.5 + 0.45;
					Wall(A, A + Dir * G0, Z0, Z1); Wall(A + Dir * G1, B, Z0, Z1); Wall(A + Dir * G0, A + Dir * G1, Z0 + 2.1, Z1);
				}
				else Wall(A, B, Z0, Z1);
			}
			Quad(Sec[0], FVector3d(R[0].X, R[0].Y, Z0 + 0.02), FVector3d(R[1].X, R[1].Y, Z0 + 0.02), FVector3d(R[2].X, R[2].Y, Z0 + 0.02), FVector3d(R[3].X, R[3].Y, Z0 + 0.02));
			++Bunkers;
			continue;
		}
		if ((P.Material == TEXT("anti-drone-net") || P.Material == TEXT("camo-net")) && P.Points.Num() >= 4)
		{
			// U-33 — the NET: its footprint's long axis U and short axis V (the ring's first two edges); a CANOPY (horizontal, BaseZ up) sags toward
			// its middle and stands on four poles; a CURTAIN (a thin wall) is a vertical sheet BaseZ..BaseZ+Height along its long axis; a TORN bay's
			// canopy is split lengthways, both halves hanging 60 deg down from their long edges (HROT says only THAT it tore, not where: the middle)
			FSec& S = Sec[SlotOf(P.Material)];
			const FVector3d P0(P.Points[0].X, P.Points[0].Y, 0), P1(P.Points[1].X, P.Points[1].Y, 0), P3(P.Points[3].X, P.Points[3].Y, 0);
			FVector3d Eu = P1 - P0, Ev = P3 - P0;
			FVector3d O = P0;
			if (Eu.Size() < Ev.Size()) Swap(Eu, Ev);
			const double Lu = Eu.Size(), Lv = Ev.Size();
			int32 Slash; const FString Bay = It.Key.FindLastChar(TEXT('/'), Slash) ? It.Key.Left(Slash) : It.Key;
			const bool bCanopy = It.Key.EndsWith(TEXT("/canopy")) || (P.Material == TEXT("camo-net"));
			if (bCanopy)
			{
				const double Z = P.BaseZ + FMath::Max(P.Height, 0.02f);
				const bool bTorn = TornBays.Contains(Bay);
				if (!bTorn)
					Sheet(S, 12, 6, Lu, Lv, [&](double u, double v) { return O + Eu * u + Ev * v + FVector3d(0, 0, Z - 0.4 * FMath::Sin(PI * u) * FMath::Sin(PI * v)); });
				else
				{
					const double Drop = FMath::DegreesToRadians(60.0);
					for (int32 Half = 0; Half < 2; ++Half)   // each half hinged on its long edge (v = 0 or v = 1), hanging toward the middle and down
					{
						const FVector3d Edge = Half == 0 ? O : O + Ev; const FVector3d In = (Half == 0 ? Ev : -Ev).GetSafeNormal();
						Sheet(S, 12, 3, Lu, Lv * 0.5, [&](double u, double v) {
							const double T = v * Lv * 0.5 * (0.75 + 0.25 * FMath::Sin(7.0 * u + Half));   // a ragged torn edge
							return Edge + Eu * u + In * (T * FMath::Cos(Drop)) + FVector3d(0, 0, Z - T * FMath::Sin(Drop)); });
					}
					++Torn;
				}
				if (P.Material == TEXT("anti-drone-net"))
					for (const FVector3d& Cn : { O, O + Eu, O + Ev, O + Eu + Ev }) Pole(Sec[3], Cn, P.BaseZ - 4.5, Z);
			}
			else   // a curtain: a vertical sheet along the long axis, through the footprint's middle
			{
				const FVector3d Mid = O + Ev * 0.5;
				Sheet(S, 12, 6, Lu, FMath::Max(P.Height, 0.1f), [&](double u, double v) { return Mid + Eu * u + FVector3d(0, 0, P.BaseZ + v * FMath::Max(P.Height, 0.1f)); });
			}
			++Nets;
			continue;
		}
		TArray<FVector3d> Top, Bot;
		if (P.Kind == SimNetGateway_Protocol_DdsPlayer_TerrainPartKindBuilding)
			for (const FVector3d& Q : P.Points) { Top.Add(FVector3d(Q.X, Q.Y, P.BaseZ + FMath::Max(P.Height, 0.02f))); Bot.Add(FVector3d(Q.X, Q.Y, P.BaseZ)); }
		else
		{
			const bool bBridge = !P.Structure.IsEmpty();
			const double Th = P.Material == TEXT("boards") ? 0.05 : bBridge ? 0.6 : 0.3;   // U-67: a bridge deck 0.6 m (its pier stops 0.6 m under the top, DESIGN_Terrain_OSM_Bridges §9)
			bool bLost = false;
			for (const FVector3d& Q : P.Points)
			{
				FVector3d T = Q;
				if (P.bGroundRel)   // U-67: the height above the drawn ground under the point (the landscape + the scenario's reshaping)
				{
					double Gz = 0.0;
					if (!GroundCmAt(Q, Gz)) { bLost = true; break; }
					T.Z = (Gz - OriginCm.Z) / 100.0 + Q.Z;
				}
				Top.Add(T); Bot.Add(FVector3d(T.X, T.Y, T.Z - Th));
			}
			if (bLost) { UE_LOG(LogHrotDpsWorld, Warning, TEXT("bridge part %s: no ground under a corner - not drawn"), *It.Key); continue; }
			if (bBridge)
			{
				// the deck's top dark asphalt, its sides and underside concrete - the offline bridges' two materials (hrot_add_bridges.py)
				if (Top.Num() > 1 && Top[0].Equals(Top.Last())) { Top.Pop(); Bot.Pop(); }
				if (Top.Num() < 3) continue;
				double A2 = 0; for (int32 I = 0; I < Top.Num(); ++I) { const FVector3d& a = Top[I]; const FVector3d& b = Top[(I + 1) % Top.Num()]; A2 += a.X * b.Y - b.X * a.Y; }
				if (A2 < 0) { Algo::Reverse(Top); Algo::Reverse(Bot); }
				for (int32 I = 1; I + 1 < Top.Num(); ++I) { Tri1(Sec[11], Top[0], Top[I], Top[I + 1], true); Tri1(Sec[12], Bot[0], Bot[I], Bot[I + 1], false); }
				for (int32 I = 0; I < Top.Num(); ++I) { const int32 J = (I + 1) % Top.Num(); Quad2(Sec[12], Bot[I], Bot[J], Top[J], Top[I]); }
				FVector3d Mid = FVector3d::ZeroVector; for (const FVector3d& Q : Top) Mid += Q; Mid /= Top.Num();
				UE_LOG(LogHrotDpsWorld, Display, TEXT("bridge part %s drawn: top z %.2f .. %.2f m, centre HROT (%.1f, %.1f) = Unreal %s"), *It.Key,
					FMath::Min(FMath::Min(Top[0].Z, Top[1].Z), Top[2].Z), FMath::Max(FMath::Max(Top[0].Z, Top[1].Z), Top[2].Z), Mid.X, Mid.Y,
					*HrotDpsMotion::ToUnreal(Mid, OriginCm).ToString());
				++BridgeParts;
				continue;
			}
		}
		if (Top.Num() > 1 && Top[0].Equals(Top.Last())) { Top.Pop(); Bot.Pop(); }
		if (Top.Num() < 3) continue;
		double A2 = 0; for (int32 I = 0; I < Top.Num(); ++I) { const FVector3d& a = Top[I]; const FVector3d& b = Top[(I + 1) % Top.Num()]; A2 += a.X * b.Y - b.X * a.Y; }
		if (A2 < 0) { Algo::Reverse(Top); Algo::Reverse(Bot); }   // counter-clockwise in HROT (x east, y north)
		FSec& S = Sec[SlotOf(P.Material)];
		for (int32 I = 1; I + 1 < Top.Num(); ++I)   // the top and the underside, a fan (HROT's parts are convex rings)
		{
			const int32 B0 = S.V.Num();
			for (const FVector3d& Q : { Top[0], Top[I], Top[I + 1], Bot[0], Bot[I + 1], Bot[I] })
			{ const FVector X = HrotDpsMotion::ToUnreal(Q, OriginCm); S.V.Add(X); S.UV.Add(FVector2D(X.X / 200.0, X.Y / 200.0)); }
			S.N.Append({ FVector::UpVector, FVector::UpVector, FVector::UpVector, FVector::DownVector, FVector::DownVector, FVector::DownVector });
			S.T.Append({ B0, B0 + 1, B0 + 2, B0 + 3, B0 + 4, B0 + 5 });   // HROT's counter-clockwise, mirrored by Unreal's -y = clockwise from above: Unreal's front face
		}
		FSec& SideS = P.Material == TEXT("log-earth") ? Sec[5] : S;   // U-34: a log-earth roof's sides are its timber (planks), its top the ground's look
		for (int32 I = 0; I < Top.Num(); ++I) { const int32 J = (I + 1) % Top.Num(); Quad(SideS, Bot[I], Bot[J], Top[J], Top[I]); }
	}
	// U-37 — the BUILDINGS HROT sends as walls (DD-044): each panel a wall of its thickness from A to B, Base..Top, its openings cut through
	// (reveals at the cuts), a window's frame and glass in the wall's middle plane - the offline importer's build_panels (scripts/terrain_look.py),
	// so a scenario house looks like a terrain house; each walkable (floor slab, stair, ramp) its triangles, both faces. Door leaves: not yet (the
	// doorway is open; DD-041's leaves are built for the terrain's houses only)
	int32 PanelWalls = 0, PanelOpenings = 0, PanelWalks = 0;
	auto WallSec = [](const FString& M) { return (M == TEXT("log-earth") || M == TEXT("timber")) ? 5 : M == TEXT("brick") ? 6 : M == TEXT("concrete") ? 7 : 8; };
	int32 PanelLadders = 0;
	for (const TPair<FString, FBuildingIn>& It : BuildingPanels)
	{
		const FBuildingIn& Bd = It.Value;
		if (Bd.Label.StartsWith(TEXT("frame/"))) continue;   // U-49: a vehicle's layout is drawn under the vehicle (TickLayouts)
		for (const FLadderIn& Ld : Bd.Ladders)   // U-41 (DD-045): rails and rungs against the wall, the metal frame look (one ladder shape, HrotLadder.h)
		{
			double Half = 0.15;   // the wall it stands on: the panel whose line passes through its foot (else a 0.3 m wall)
			for (const FPanelIn& P : Bd.Panels)
			{
				const FVector2d E2 = P.B - P.A; const double L2 = E2.SizeSquared();
				if (L2 < 1e-6 || Ld.Foot.Z < P.Base - 0.5 || Ld.Foot.Z > P.Top) continue;
				const double U = FMath::Clamp(FVector2d::DotProduct(FVector2d(Ld.Foot.X, Ld.Foot.Y) - P.A, E2) / L2, 0.0, 1.0);
				if (FVector2d::Distance(P.A + E2 * U, FVector2d(Ld.Foot.X, Ld.Foot.Y)) < 0.1) { Half = FMath::Max(double(P.Thickness), 0.05) * 0.5; break; }
			}
			HrotLadder::Fixed(Ld.Foot, Ld.TopZ, Ld.FacingX, Ld.FacingY, Half, [&](const FVector3d& A, const FVector3d& B, const FVector3d& C, const FVector3d& Dd) { Quad(Sec[10], A, B, C, Dd); });
			++PanelLadders;
		}
		for (const FPanelIn& P : Bd.Panels)
		{
			const FVector2d E2 = P.B - P.A; const double L = E2.Size();
			if (L < 1e-3 || P.Top - P.Base < 1e-3) continue;
			const FVector2d E = E2 / L, Nn(E.Y, -E.X); const double H = FMath::Max(double(P.Thickness), 0.05) * 0.5;
			const double Z0 = P.Base, Z1 = P.Top;
			auto Pt = [&](double U, double Sd, double Z) { const FVector2d Q = P.A + E * U + Nn * (H * Sd); return FVector3d(Q.X, Q.Y, Z); };
			FSec& S = Sec[WallSec(P.Material)];
			struct FHole { double U0, U1, H0, H1; const FOpeningIn* O; };
			TArray<FHole, TInlineAllocator<8>> Holes;
			for (int32 K = 0; K < P.OpeningsCount; ++K)
			{
				const int32 Oi = P.OpeningsFirst + K;
				if (!Bd.Openings.IsValidIndex(Oi)) continue;
				const FOpeningIn& O = Bd.Openings[Oi];
				const double U0 = FMath::Max(double(O.At), 0.0), U1 = FMath::Min(double(O.At + O.Width), L), H0 = FMath::Max(double(O.Sill), Z0), H1 = FMath::Min(double(O.Head), Z1);
				if (U1 - U0 > 0.05 && H1 - H0 > 0.05) Holes.Add({ U0, U1, H0, H1, &O });
			}
			// the panel rectangle minus the holes: vertical strips at every hole edge, each strip's free height intervals (terrain_look._free_rects)
			TArray<double, TInlineAllocator<16>> Xs; Xs.Add(0.0); Xs.Add(L);
			for (const FHole& Hh : Holes) { Xs.Add(FMath::Clamp(Hh.U0, 0.0, L)); Xs.Add(FMath::Clamp(Hh.U1, 0.0, L)); }
			Xs.Sort();
			for (int32 I = 0; I + 1 < Xs.Num(); ++I)
			{
				const double Ua = Xs[I], Ub = Xs[I + 1];
				if (Ub - Ua < 1e-4) continue;
				const double Um = (Ua + Ub) * 0.5;
				TArray<TPair<double, double>, TInlineAllocator<8>> Cut;
				for (const FHole& Hh : Holes) if (Hh.U0 < Um && Um < Hh.U1) Cut.Add({ Hh.H0, Hh.H1 });
				Cut.Sort([](const TPair<double, double>& X, const TPair<double, double>& Y) { return X.Key < Y.Key; });
				double Z = Z0;
				auto Face = [&](double Za, double Zb) { for (double Sd : { 1.0, -1.0 }) { if (Sd > 0) Quad(S, Pt(Ua, Sd, Za), Pt(Ub, Sd, Za), Pt(Ub, Sd, Zb), Pt(Ua, Sd, Zb)); else Quad(S, Pt(Ua, Sd, Zb), Pt(Ub, Sd, Zb), Pt(Ub, Sd, Za), Pt(Ua, Sd, Za)); } };
				for (const TPair<double, double>& C : Cut) { if (C.Key > Z + 1e-4) Face(Z, FMath::Min(C.Key, Z1)); Z = FMath::Max(Z, C.Value); }
				if (Z < Z1 - 1e-4) Face(Z, Z1);
			}
			// the caps joining the two faces: both ends, the top, every reveal (two-sided: either winding shows from either side)
			auto CapV = [&](double U, double Za, double Zb) { Quad2(S, Pt(U, 1, Za), Pt(U, -1, Za), Pt(U, -1, Zb), Pt(U, 1, Zb)); };
			auto CapH = [&](double Ua, double Ub, double Z) { Quad2(S, Pt(Ua, 1, Z), Pt(Ub, 1, Z), Pt(Ub, -1, Z), Pt(Ua, -1, Z)); };
			CapV(0.0, Z0, Z1); CapV(L, Z0, Z1); CapH(0.0, L, Z1);
			for (const FHole& Hh : Holes)
			{
				CapV(Hh.U0, Hh.H0, Hh.H1); CapV(Hh.U1, Hh.H0, Hh.H1); CapH(Hh.U0, Hh.U1, Hh.H1);
				if (Hh.H0 > Z0 + 1e-3) CapH(Hh.U0, Hh.U1, Hh.H0);
				if (Hh.O->Kind == uint8(SimNetGateway_Protocol_DdsPlayer_BuildingOpeningKindWindow))
				{
					const double F = 0.06;
					const double Fr[4][4] = { { Hh.U0, Hh.U1, Hh.H0, Hh.H0 + F }, { Hh.U0, Hh.U1, Hh.H1 - F, Hh.H1 }, { Hh.U0, Hh.U0 + F, Hh.H0 + F, Hh.H1 - F }, { Hh.U1 - F, Hh.U1, Hh.H0 + F, Hh.H1 - F } };
					for (const auto& R : Fr) Quad2(Sec[10], Pt(R[0], 0, R[2]), Pt(R[1], 0, R[2]), Pt(R[1], 0, R[3]), Pt(R[0], 0, R[3]));
					if (Hh.O->bGlazed) Quad2(Sec[9], Pt(Hh.U0 + F, 0, Hh.H0 + F), Pt(Hh.U1 - F, 0, Hh.H0 + F), Pt(Hh.U1 - F, 0, Hh.H1 - F), Pt(Hh.U0 + F, 0, Hh.H1 - F));
				}
				++PanelOpenings;
			}
			++PanelWalls;
		}
		// the walkables: floors, stairs, landings, a flat roof - HROT's triangles (indices into the walkable's own vertex run), the top face, 2 cm up
		// so a buried room's floor is not lost in the cut ground; boards in a buried building (the trench floor's look), the planks elsewhere
		const bool bBuriedBd = BuriedOwners.Contains(Bd.Label);
		for (const FWalkIn& Wk : Bd.Walkables)
		{
			FSec& S = Sec[bBuriedBd ? 0 : 5];
			for (int32 T = 0; T + 2 < Wk.TrianglesCount; T += 3)
			{
				const int32 Ti = Wk.TrianglesFirst + T;
				if (!Bd.Triangles.IsValidIndex(Ti + 2)) break;
				const int32 Ia = Wk.VerticesFirst + Bd.Triangles[Ti], Ib = Wk.VerticesFirst + Bd.Triangles[Ti + 1], Ic = Wk.VerticesFirst + Bd.Triangles[Ti + 2];
				if (!Bd.Vertices.IsValidIndex(Ia) || !Bd.Vertices.IsValidIndex(Ib) || !Bd.Vertices.IsValidIndex(Ic)) continue;
				const FVector3d Up(0, 0, 0.02);
				Tri1(S, Bd.Vertices[Ia] + Up, Bd.Vertices[Ib] + Up, Bd.Vertices[Ic] + Up, true);
			}
			++PanelWalks;
		}
	}
	FActorSpawnParameters SP; SP.SpawnCollisionHandlingOverride = ESpawnActorCollisionHandlingMethod::AlwaysSpawn;
	AActor* A = W->SpawnActor<AActor>(AActor::StaticClass(), FTransform::Identity, SP);
	UProceduralMeshComponent* M = NewObject<UProceduralMeshComponent>(A, TEXT("TerrainParts"));
	A->SetRootComponent(M);
	static const TCHAR* Mats[NSec] = { TEXT("/Game/Hrot/MI_HrotTrenchFloor.MI_HrotTrenchFloor"), TEXT("/Game/Hrot/MI_HrotBranchRoof.MI_HrotBranchRoof"),
		TEXT("/Game/Hrot/M_HrotNet.M_HrotNet"), TEXT("/Game/Hrot/M_HrotPartOther.M_HrotPartOther"), TEXT("/Game/Hrot/M_HrotCamoNet.M_HrotCamoNet"),   // U-33: the nets masked
		TEXT("/Game/Fab/Megascans/Surfaces/Wooden_Planks_ub1obimfw/Medium/ub1obimfw_tier_2/Materials/MI_ub1obimfw.MI_ub1obimfw"),   // U-34: a bunker's plank walls
		TEXT("/Game/Hrot/MI_Hrot_Brick.MI_Hrot_Brick"), TEXT("/Game/Hrot/MI_Hrot_Plaster.MI_Hrot_Plaster"), TEXT("/Game/Hrot/MI_Hrot_OldPlaster.MI_Hrot_OldPlaster"),   // U-37: the look level's house walls (hrot_look.step_buildings)
		TEXT("/Game/Hrot/M_HrotGlass.M_HrotGlass"), TEXT("/Game/Hrot/M_HrotFrame.M_HrotFrame"),
		TEXT("/Game/Hrot/M_HrotBridgeDeck.M_HrotBridgeDeck"), TEXT("/Game/Hrot/M_HrotBridgeConcrete.M_HrotBridgeConcrete") };   // U-67
	int32 Tris = 0;
	for (int32 K = 0; K < NSec; ++K)
	{
		if (Sec[K].T.IsEmpty()) continue;
		M->CreateMeshSection_LinearColor(K, Sec[K].V, Sec[K].T, Sec[K].N, Sec[K].UV, {}, {}, false);
		UMaterialInterface* Mi = nullptr;
		if (K == 1)   // the thin roof: the terrain's own roof material (hrot_look.roof_material: the ground's look under it - leaf litter in a wood, grass in the open)
		{
			const FString Tn = ShownTerrain.Replace(TEXT("-"), TEXT("_"));
			Mi = LoadObject<UMaterialInterface>(nullptr, *FString::Printf(TEXT("/Game/Hrot/M_HrotRoof_%s.M_HrotRoof_%s"), *Tn, *Tn), nullptr, LOAD_NoWarn | LOAD_Quiet);
		}
		if (!Mi) Mi = LoadObject<UMaterialInterface>(nullptr, Mats[K], nullptr, LOAD_NoWarn | LOAD_Quiet);
		if (Mi) M->SetMaterial(K, Mi);
		Tris += Sec[K].T.Num() / 3;
	}
	M->SetCollisionEnabled(ECollisionEnabled::NoCollision);
	M->RegisterComponent();
#if WITH_EDITOR
	A->SetActorLabel(TEXT("DPS_TerrainParts"));
#endif
	PartsActor = A;
	for (const TPair<FString, FPartIn>& It : TerrainParts)
		if (It.Value.Template == TEXT("bunker") && !BuriedOwners.Contains(It.Key) && !Paneled.Contains(It.Key)) { FString Key = It.Key; Key.RemoveFromEnd(TEXT("/0")); DressBunker(A, Key, It.Value); }
	UE_LOG(LogHrotDpsWorld, Display, TEXT("terrain parts: %d drawn, %d triangles (%d net parts, %d torn bays, %d bunkers, %d buried volumes, %d buried buildings, %d bridge parts); building panels: %d samples, %d labels, %d walls, %d openings, %d walkables, %d ladders"),
		TerrainParts.Num(), Tris, Nets, Torn, Bunkers, Buried, BuriedOwners.Num(), BridgeParts, BuildingPanels.Num(), Paneled.Num(), PanelWalls, PanelOpenings, PanelWalks, PanelLadders);
	Count(TEXT("terrain parts drawn"));
}

namespace HrotBunkerKit
{
	// U-34 (user 2026-12-19: "I also added some tunnel entrance, which could be used as a model for bunkers"): the Megascans "Military Trenches" kit
	const TCHAR* Tunnel = TEXT("/Game/Fab/Megascans/3D/Military_Trenches_Tunnel_Metal_Corrugated_01_yd0hehq/Medium/SM_yd0hehq_tier_2/StaticMeshes/SM_yd0hehq_tier_2.SM_yd0hehq_tier_2");
	const TCHAR* Sandbags = TEXT("/Game/Fab/Megascans/3D/Military_Trenches_Equipment_Sandbag_Canvas_Stack_03_ydxqccx/Medium/SM_ydxqccx_tier_2/StaticMeshes/SM_ydxqccx_tier_2.SM_ydxqccx_tier_2");
	const TCHAR* Log = TEXT("/Game/Fab/Megascans/3D/Nordic_Forest_Tree_Log_Large_xicjcacr/Medium/xicjcacr_tier_2/StaticMeshes/xicjcacr_tier_2.xicjcacr_tier_2");

	/** A Megascans mesh FITTED to a box: its LENGTH axis (bX: local X, else local Y - MEASURED per mesh in the vehicle lab, 2026-12-19: the tunnel's
	 *  tube runs along Y, the sandbag wall and the log along X; a guess by the longest side put the tunnel's width along the approach) turned onto
	 *  Along (an Unreal direction), scaled to Length x Width x Height (cm), its bounds' centre on Centre */
	static UStaticMeshComponent* Fit(AActor* A, UStaticMesh* M, const FVector& Centre, const FVector& Along, double Length, double Width, double Height, const FName& Name, bool bX)
	{
		if (!M) return nullptr;
		const FBox B = M->GetBoundingBox(); const FVector Ext = B.GetSize(), Mid = B.GetCenter();
		const FVector S(bX ? Length / FMath::Max(Ext.X, 1.0) : Width / FMath::Max(Ext.X, 1.0), bX ? Width / FMath::Max(Ext.Y, 1.0) : Length / FMath::Max(Ext.Y, 1.0), Height / FMath::Max(Ext.Z, 1.0));
		const FRotator R(0, FMath::RadiansToDegrees(FMath::Atan2(Along.Y, Along.X)) - (bX ? 0.0 : 90.0), 0);
		UStaticMeshComponent* C = NewObject<UStaticMeshComponent>(A, Name);
		C->SetStaticMesh(M); C->SetupAttachment(A->GetRootComponent());
		C->SetWorldScale3D(S); C->SetWorldRotation(R);
		C->SetWorldLocation(Centre - R.RotateVector(Mid * S));
		C->SetCollisionEnabled(ECollisionEnabled::NoCollision);
		C->RegisterComponent();
		return C;
	}
}

void UHrotDpsWorld::DressBunker(AActor* A, const FString& Key, const FPartIn& Room)
{
	// U-34: what makes the log-earth box a BUNKER - logs laid across the roof (their ends along both long sides), the corrugated tunnel over the
	// approach from the door down to the trench, sandbag stacks either side of its mouth. HROT's geometry is untouched; this is the look only.
	using namespace HrotBunkerKit;
	const FPartIn* Roof = TerrainParts.Find(TEXT("dugout-roof/") + Key);
	const FPartIn* Ap = TerrainParts.Find(Key + TEXT("/boards/approach"));
	auto Centre = [](const TArray<FVector3d>& Ps) { FVector3d C(0); for (const FVector3d& Q : Ps) C += Q; return C / double(FMath::Max(Ps.Num(), 1)); };
	const FVector3d RoomC = Centre(Room.Points);
	int32 N = 0;
	if (Roof && Roof->Points.Num() >= 4)
	{
		// the roof's long axis U and short axis V; logs ACROSS it (along V), 0.32 m apart, in the roof's lower half
		const FVector3d P0 = Roof->Points[0], P1 = Roof->Points[1], P3 = Roof->Points[3];
		FVector3d Eu = FVector3d(P1.X - P0.X, P1.Y - P0.Y, 0), Ev = FVector3d(P3.X - P0.X, P3.Y - P0.Y, 0);
		if (Eu.Size() < Ev.Size()) Swap(Eu, Ev);
		const double Lu = Eu.Size(), Lv = Ev.Size(); const FVector3d Un = Eu / Lu, Vn = Ev / Lv;
		const FVector3d O(P0.X, P0.Y, 0);
		UStaticMesh* LogM = LoadObject<UStaticMesh>(nullptr, Log, nullptr, LOAD_NoWarn | LOAD_Quiet);
		const FVector AlongV = HrotDpsMotion::ToUnreal(FVector3d(Vn.X, Vn.Y, 0)) - HrotDpsMotion::ToUnreal(FVector3d(0, 0, 0));
		for (double u = 0.2; u < Lu - 0.1 && LogM; u += 0.32)
		{
			const FVector3d Mid = O + Un * u + Vn * (Lv * 0.5) + FVector3d(0, 0, Roof->BaseZ + 0.35);   // mid-height of the 0.7 m roof, 35 cm out each side
			Fit(A, LogM, HrotDpsMotion::ToUnreal(Mid, OriginCm), AlongV, (Lv + 0.7) * 100.0, 32.0, 32.0, *FString::Printf(TEXT("BunkerLog_%s_%d"), *Key.Replace(TEXT("/"), TEXT("_")), N++), true);
		}
	}
	if (Ap && Ap->Points.Num() >= 3)
	{
		// the tunnel: from the door wall out over the approach (its length and width), 2 m high from the floor
		const FVector3d ApC = Centre(Ap->Points);
		const FVector3d Dir = FVector3d(ApC.X - RoomC.X, ApC.Y - RoomC.Y, 0).GetSafeNormal();
		double Len = 0; for (const FVector3d& Q : Ap->Points) Len = FMath::Max(Len, FMath::Abs(FVector3d::DotProduct(FVector3d(Q.X - ApC.X, Q.Y - ApC.Y, 0), Dir)));
		Len *= 2.0;
		const FVector Along = HrotDpsMotion::ToUnreal(Dir) - HrotDpsMotion::ToUnreal(FVector3d(0, 0, 0));
		const double Floor = Ap->Points[0].Z;
		// the tunnel: the pack's ARCH SEGMENT (1.4 wide, 1.0 long along its Y, 1.04 high) repeated from the door over the approach, 1.2 m wide, 2.0 m high
		UStaticMesh* TunnelM = LoadObject<UStaticMesh>(nullptr, Tunnel, nullptr, LOAD_NoWarn | LOAD_Quiet);
		const FVector3d Start = ApC - Dir * (Len * 0.5) - Dir * 0.15;
		const int32 Segs = FMath::Max(1, FMath::CeilToInt((Len + 0.15) / 1.0));
		const double SegLen = (Len + 0.15) / Segs;
		for (int32 K = 0; K < Segs; ++K)
			Fit(A, TunnelM, HrotDpsMotion::ToUnreal(Start + Dir * (SegLen * (K + 0.5)) + FVector3d(0, 0, Floor + 1.0), OriginCm), Along,
				SegLen * 100.0 + 2.0, 120.0, 200.0, *FString::Printf(TEXT("BunkerTunnel_%s_%d"), *Key.Replace(TEXT("/"), TEXT("_")), K), false);
		// sandbag walls (the pack's wall: 1.38 m along its X) either side of the tunnel's MOUTH, along the trench (across the approach), on the natural ground
		const FVector3d Side(-Dir.Y, Dir.X, 0); const FVector3d Mouth = ApC + Dir * (Len * 0.5);
		const FVector AlongTrench = HrotDpsMotion::ToUnreal(Side) - HrotDpsMotion::ToUnreal(FVector3d(0, 0, 0));
		UStaticMesh* Bags = LoadObject<UStaticMesh>(nullptr, Sandbags, nullptr, LOAD_NoWarn | LOAD_Quiet);
		for (int32 K = -1; K <= 1; K += 2)
			Fit(A, Bags, HrotDpsMotion::ToUnreal(Mouth - Dir * 0.6 + Side * (K * 1.4) + FVector3d(0, 0, Floor + 1.5 + 0.3), OriginCm), AlongTrench, 120.0, 40.0, 60.0,
				*FString::Printf(TEXT("BunkerBags_%s_%d"), *Key.Replace(TEXT("/"), TEXT("_")), K + 1), true);
	}
	Count(TEXT("bunker dressed"));
}

void UHrotDpsWorld::OnGroundDamage(const FHrotDpsSample& S)
{
	// U-21: one 64 m cell's whole crater list
	const SimNetGateway_Protocol_DdsPlayer_GroundDamage& D = *static_cast<const SimNetGateway_Protocol_DdsPlayer_GroundDamage*>(S.Data);
	TArray<FHrotCraterIn> Craters;
	if (S.bValid && S.bAlive)
		for (uint32 I = 0; I < D.Craters._length; ++I)
		{
			const SimNetGateway_Protocol_DdsPlayer_Crater& C = D.Craters._buffer[I];
			FHrotCraterIn K; K.X = C.Centre.X; K.Y = C.Centre.Y; K.Z = C.Centre.Z; K.Radius = C.Radius; K.Depth = C.Depth; K.Rim = C.Rim;
			Craters.Add(K);
		}
	Count(FString::Printf(TEXT("crater cell (%d craters)"), Craters.Num()));
	Ground()->QueueCell(UTF8_TO_TCHAR(D.Cell), MoveTemp(Craters));
}

void UHrotDpsWorld::OnDoorState(const FHrotDpsSample& S)
{
	// DD-041: only a door that differs from its terrain initial state is sent (and once when it goes back); never disposed while the world lives
	if (!S.bValid || !S.bAlive) return;
	const SimNetGateway_Protocol_DdsPlayer_DoorState& D = *static_cast<const SimNetGateway_Protocol_DdsPlayer_DoorState*>(S.Data);
	Count(TEXT("door state"));
	Buildings()->QueueDoor(UTF8_TO_TCHAR(D.Key), uint8(D.State), D.SimTime);
}

void UHrotDpsWorld::OnBuildingDamage(const FHrotDpsSample& S)
{
	// U-20: a copy (the sample is valid only here), applied on Tick
	const SimNetGateway_Protocol_DdsPlayer_BuildingDamage& D = *static_cast<const SimNetGateway_Protocol_DdsPlayer_BuildingDamage*>(S.Data);
	FHrotBuildingDamageIn In;
	In.Key = UTF8_TO_TCHAR(D.Building);
	In.bAlive = S.bValid && S.bAlive;
	if (In.bAlive)
	{
		In.bCollapsed = D.Collapsed; In.CollapsedAt = D.CollapsedAt;
		for (uint32 I = 0; I < D.Breaches._length; ++I)
		{
			const auto& B = D.Breaches._buffer[I];
			In.Breaches.Add({ B.Panel, B.From, B.To, B.Bottom, B.Top, B.MadeAt, FVector(B.Blast.X, B.Blast.Y, B.Blast.Z) });
		}
		for (uint32 I = 0; I < D.Windows._length; ++I)
		{
			const auto& Wd = D.Windows._buffer[I];
			FHrotWindowIn W; W.Panel = Wd.Panel; W.Opening = Wd.Opening; W.Hits = Wd.Hits; W.HitAt = Wd.HitAt; W.U0 = Wd.U0; W.V0 = Wd.V0; W.U1 = Wd.U1; W.V1 = Wd.V1;
			In.Windows.Add(W);
		}
	}
	Count(TEXT("building damage"));
	if (In.bAlive && (D.FireSince > 0 || D.FireSeconds > 0)) HouseFire(In.Key, D.FireSince, D.FireSeconds);   // DD-033
	if (!In.bAlive)   // U-71: HROT's damage gone (STOP, a seek back) - its fire too
		if (FHouseFire* F = HouseFires.Find(In.Key))
		{
			if (TArray<FSpot>* L = Spots.Find(F->SpotsKey)) { for (FSpot& Sp : *L) if (AActor* A = Sp.Fire.Get()) A->Destroy(); Spots.Remove(F->SpotsKey); }
			HouseFires.Remove(In.Key);
		}
	UE_LOG(LogHrotDpsWorld, Display, TEXT("building damage %s: alive %d, collapsed %d, %d breaches, %d windows"), *In.Key, In.bAlive, In.bCollapsed,
		In.Breaches.Num(), In.Windows.Num());
	Buildings()->Queue(MoveTemp(In));
}

void UHrotDpsWorld::OnSolidCollapse(const FHrotDpsSample& S)
{
	// T-101 (gateway DD-043, R-173): a garage / shed / hut HROT flattened - keyed <terrain>/<body label> like a house, so it goes the house's way
	// (our damage index holds it with "panels": false): cut out of its tile, a heap of HROT's height. Disposed = standing again (a seek back)
	const SimNetGateway_Protocol_DdsPlayer_SolidCollapse& D = *static_cast<const SimNetGateway_Protocol_DdsPlayer_SolidCollapse*>(S.Data);
	FHrotBuildingDamageIn In;
	In.Key = UTF8_TO_TCHAR(D.Key);
	In.bAlive = S.bValid && S.bAlive;
	if (In.bAlive)
	{
		In.bCollapsed = true; In.CollapsedAt = D.CollapsedAt; In.RubbleHeight = D.RubbleHeight;
		In.bBlastCollapse = D.CollapseCause == SimNetGateway_Protocol_DdsPlayer_BreachCauseDetonation || D.CollapseCause == SimNetGateway_Protocol_DdsPlayer_BreachCauseUnknown;
	}
	Count(TEXT("solid collapse"));
	UE_LOG(LogHrotDpsWorld, Display, TEXT("solid collapse %s: alive %d, cause %d, rubble %.2f m, at %.1f s"), *In.Key, In.bAlive, int32(D.CollapseCause), D.RubbleHeight, D.CollapsedAt);
	Buildings()->Queue(MoveTemp(In));
}

void UHrotDpsWorld::HouseFire(const FString& Key, double Since, float Seconds)
{
	FHouseFire& F = HouseFires.FindOrAdd(Key);
	if (F.SpotsKey != 0 && F.Since == Since && F.Seconds == Seconds) return;
	F.Since = Since; F.Seconds = Seconds; F.bCharred = false;
	F.SpotsKey = -int32(GetTypeHash(Key) & 0x3fffffff) - 1;   // a holder id of its own (negative: never an entity)
	TArray<FVector2D> Fp; float Base = 0, Top = 0;
	if (!Buildings()->HouseShape(ShownTerrain, Key, Fp, Base, Top) || Fp.Num() < 3) { UE_LOG(LogHrotDpsWorld, Warning, TEXT("house fire %s: not in the index"), *Key); return; }
	FVector2D C(0, 0); for (const FVector2D& P : Fp) C += P; C /= Fp.Num();
	TArray<FSpot>& L = Spots.FindOrAdd(F.SpotsKey);
	for (FSpot& Sp : L) if (AActor* A = Sp.Fire.Get()) A->Destroy();
	L.Reset();
	// flames inside at the floor (seen through the windows and holes) and over the roof, spread over the footprint
	auto Add = [&](const FVector2D& P, float Z, float R) { FSpot S; S.P = FVector3d(P.X, P.Y, Z); S.Radius = R; S.Intensity = 1.f; S.Since = Since; S.Seconds = Seconds; L.Add(S); };
	float Span = 0; for (const FVector2D& P : Fp) Span = FMath::Max(Span, float(FVector2D::Distance(P, C)));
	Add(C, Base + 0.3f, FMath::Clamp(Span * 0.5f, 1.f, 4.f));
	Add(C, Top + 0.2f, FMath::Clamp(Span * 0.6f, 1.5f, 6.f));
	for (int32 I = 0; I < Fp.Num(); I += FMath::Max(1, Fp.Num() / 4)) Add(FMath::Lerp(C, Fp[I], 0.5f), Base + 0.3f, FMath::Clamp(Span * 0.3f, 0.8f, 3.f));
	UE_LOG(LogHrotDpsWorld, Display, TEXT("house fire %s: since %.1f s for %.0f s, %d spots"), *Key, Since, Seconds, L.Num());
	Count(TEXT("house fire"));
}

void UHrotDpsWorld::TickHouseFires(double SimNow)
{
	for (TPair<FString, FHouseFire>& It : HouseFires)
	{
		FHouseFire& F = It.Value;
		if (F.bCharred || F.Seconds <= 0 || SimNow < F.Since + F.Seconds) continue;
		F.bCharred = true;   // burnt out: its spots fade by their own time; the house is charred
		Buildings()->Char(GetWorld(), ShownTerrain, It.Key);
	}
}

void UHrotDpsWorld::OnCloud(const FHrotDpsSample& S)
{
	const SimNetGateway_Protocol_DdsPlayer_Cloud& D = *static_cast<const SimNetGateway_Protocol_DdsPlayer_Cloud*>(S.Data);
	if (!S.bValid || !S.bAlive) { Clouds.Remove(D.CloudId); return; }
	FCloud& C = Clouds.FindOrAdd(D.CloudId);
	if (C.Radius <= 0) { Count(TEXT("cloud")); UE_LOG(LogHrotDpsWorld, Display, TEXT("cloud %d: kind %d, r %.1f m, h %.1f m, sight %.2f, %.0f s"), D.CloudId, int32(D.Kind), D.Radius, D.Height, D.SightTransmittance, D.Seconds); }
	C.Kind = uint8(D.Kind); C.SimTime = D.SimTime; C.BornAt = D.BornAt; C.Centre = V3(D.Centre);
	C.Drift = FVector3f(D.Drift.X, D.Drift.Y, D.Drift.Z); C.Radius = D.Radius; C.Height = D.Height; C.Sight = D.SightTransmittance; C.Seconds = D.Seconds;
}

void UHrotDpsWorld::TickOpenings(double SimNow)
{
	for (TPair<int32, FEnt>& It : Ents)
	{
		FEnt& E = It.Value;
		if (!E.bHasOpening0) continue;
		AHrotVehicle* V = Cast<AHrotVehicle>(E.Actor.Get());
		if (!V) continue;
		const double F = E.Open0Seconds > 0 ? FMath::Clamp((SimNow - E.Open0ChangedAt) / E.Open0Seconds, 0.0, 1.0) : 1.0;
		const float P = float(FMath::Lerp(1.0 - E.Open0Target, double(E.Open0Target), F));   // HROT's VehicleOpenings.Progress
		if (FMath::Abs(P - E.Open0Shown) < 0.002f) continue;
		E.Open0Shown = P;
		V->SetOpen(P);
	}
	for (TPair<int32, FEnt>& It : Ents)   // U-68: every other opening by its id (opening 0 is the one above)
	{
		FEnt& E = It.Value;
		if (E.Opens.Num() == 0) continue;
		AHrotVehicle* V = Cast<AHrotVehicle>(E.Actor.Get());
		if (!V) continue;
		const TMap<int32, int32>* Slots = DoorSlots.Find(E.TypeId);   // U-95: the named doors (a City Sample kit's door parts, openings 100 + slot)
		for (TPair<int32, FEnt::FOpenIn>& O : E.Opens)
		{
			const int32* Slot = Slots ? Slots->Find(O.Key) : nullptr;
			if (O.Key == 0 && !Slot) continue;
			FEnt::FOpenIn& Q = O.Value;
			const double F = Q.Seconds > 0 ? FMath::Clamp((SimNow - Q.ChangedAt) / Q.Seconds, 0.0, 1.0) : 1.0;
			const float P = float(FMath::Lerp(1.0 - Q.Target, double(Q.Target), F));
			if (FMath::Abs(P - Q.Shown) < 0.002f) continue;
			Q.Shown = P;
			if (O.Key != 0) V->SetOpening(O.Key, P);   // opening 0 is SetOpen's (above)
			if (Slot) V->SetOpening(HrotDpsPeople::DoorSlotOpening + *Slot, P);
		}
	}
}

// U-68 (user 2026-12-29: "i will need it to be flashing when HROT says so"): VehicleLook.LightMask -> the kit's light kinds. Bit i is the type's
// light group i, and WHICH group is the emergency beacon is the TYPE's (HROT Gen.Lights: Id, Kind, Socket - Urban Incident IR-10's new
// EmergencyBeacon kind). ⭐ U-73: the gateway sends them now (DD-051 P-4: VehicleLightsDto in DPS_TkbType, OnTkbType); a type without them keeps nothing
// switched: the client never guesses a bit (it never masks HROT's state either way)
void UHrotDpsWorld::ApplyLights(FEnt& E)
{
	AHrotVehicle* V = Cast<AHrotVehicle>(E.Actor.Get());
	// U-73 (DD-051 P-2): the siren while HROT says it sounds - a looping veh/siren on the vehicle, heard to ~600 m. U-74: veh/siren is the wail
	// of freesound pack 3714 (CC0, two whole 7.7 s sweeps; sound_cut.py --set siren), started at a random point so two cars are not in step.
	// Without veh/siren nothing plays and it is said once
	if (V && E.bSiren != E.bSirenShown)
	{
		E.bSirenShown = E.bSiren;
		if (UAudioComponent* Old = E.SirenAudio.Get()) { Old->Stop(); Old->DestroyComponent(); }
		E.SirenAudio = nullptr;
		UHrotSoundscape* Sc = E.bSiren ? UHrotSoundscape::Get(this) : nullptr;
		if (USoundBase* Wail = Sc ? Sc->One(TEXT("veh/siren")) : nullptr)
			E.SirenAudio = UGameplayStatics::SpawnSoundAttached(Wail, V->GetRootComponent(), NAME_None, FVector::ZeroVector, EAttachLocation::KeepRelativeOffset, true,
				1.f, 1.f, FMath::FRandRange(0.f, 15.f), Sc->Falloff(8.f, 600.f));
		else if (Sc) { static bool bTold = false; if (!bTold) { bTold = true; UE_LOG(LogHrotDpsWorld, Warning, TEXT("siren on but no veh/siren sound - not heard")); } }
		if (E.bSiren) Count(E.SirenAudio.IsValid() ? TEXT("drawn: siren") : TEXT("siren: no sound"));
	}
	if (!V || E.LightMask == E.LightMaskShown) return;
	const TArray<FName>* Kinds = LightGroupKinds.Find(E.TypeId);
	if (!Kinds)
	{
		if (E.LightMask != 0) { static TSet<int64> Told; if (!Told.Contains(E.TypeId)) { Told.Add(E.TypeId); UE_LOG(LogHrotDpsWorld, Warning, TEXT("type %lld: lights mask %08X but its light groups are not on the wire (DPS_TkbType) - not shown"), E.TypeId, E.LightMask); } }
		return;
	}
	E.LightMaskShown = E.LightMask;
	for (const FName& K : V->KitLightKinds())
	{
		bool bOn = false;
		for (int32 G = 0; G < Kinds->Num() && G < 32; ++G) bOn |= (*Kinds)[G] == K && (E.LightMask & (1u << G)) != 0;
		if (V->SetLightKindOn(K, bOn)) UE_LOG(LogHrotDpsWorld, Display, TEXT("vehicle (%s): %s %s"), *E.Name, *K.ToString(), bOn ? TEXT("on") : TEXT("off"));
	}
}

void UHrotDpsWorld::TickWaves(double SimNow)
{
	static UMaterialParameterCollection* Mpc = HrotLoadRooted<UMaterialParameterCollection>(TEXT("/Game/Hrot/Water/MPC_HrotWaves.MPC_HrotWaves"));
	UWorld* W = GetWorld();
	if (!Mpc || !W) return;
	UHrotShotRenderer* R = UHrotShotRenderer::Get(W);
	const FVector E = UnrealToEnuM(R ? R->ViewLocation() : OriginCm);
	HrotWaves::FSea Sea;
	float H = 0, P = 0, F = 0;
	if (Weather.SeaAt(FVector2D(E.X, E.Y), H, P, F)) Sea = { double(H), double(P), double(F) };
	HrotWaves::FGpuTrain G[3];
	const int32 N = HrotWaves::GpuTrains(Sea, SimNow, OriginCm, G);
	static const FName Names[3] = { TEXT("Train0"), TEXT("Train1"), TEXT("Train2") };
	for (int32 I = 0; I < 3; ++I)
		UKismetMaterialLibrary::SetVectorParameterValue(W, Mpc, Names[I], FLinearColor(G[I].DirU.X, G[I].DirU.Y, G[I].KCm, G[I].AmpCm));
	UKismetMaterialLibrary::SetVectorParameterValue(W, Mpc, TEXT("Phase"), FLinearColor(G[0].PhaseNow, G[1].PhaseNow, G[2].PhaseNow, 0.f));
	// U-40 (user: "the water is perfectly still like a mirror"): the wind's ripples - look only (a normal, no height): a calm floor, plus HROT's wind
	// (FHrotWeatherPick::At - 15 m/s = full); they run with the waves, else along +x
	const float Wind = Weather.Num() ? Weather.At(FVector2D(E.X, E.Y)).Wind : 0.f;
	const FVector2D RDir = N ? FVector2D(G[0].DirU.X, G[0].DirU.Y) : FVector2D(1, 0);
	// ⚠ live 2026-12-22 (user, Štěchovice battle - a scenario with no weather: "the river water surface is flat and reflective as a mirror, some little waves
	// necessary"): the calm floor 0.15 → 0.45 - open water is rarely glassy; the wind adds the rest
	UKismetMaterialLibrary::SetVectorParameterValue(W, Mpc, TEXT("Ripple"), FLinearColor(RDir.X, RDir.Y, 0.45f + 0.55f * Wind, 0.f));
	const FString Shown = N ? FString::Printf(TEXT("%.2f m from %.0f deg, period %.2f s"), H, F, HrotWaves::ResolvedPeriod(Sea)) : TEXT("flat");
	if (Shown != WavesShown) { WavesShown = Shown; UE_LOG(LogHrotDpsWorld, Display, TEXT("sea: %s"), *Shown); Count(N ? TEXT("sea: waves") : TEXT("sea: flat")); }
}

// U-44 (user 2026-12-21: "any chance of rendering some kind of wake behind a moving floating object in the water? ship, soldier..."): the foam behind
// a moving BOAT (a vehicle kit under /Vehicles/Boats/) or a SWIMMER (HROT's Swimming flag) - LOOK ONLY, nothing in HROT knows of it. A unit grid
// (u along, v across) of M_HrotWake laid on the still water behind him, along his velocity (HROT's track), scaled by his speed; the material rides
// HROT's waves with the water's own wave graph, so the grid sits at the STILL level (his z minus HROT's wave term there).
bool UHrotDpsWorld::IsBoat(const FEnt& E) const
{
	const TSoftObjectPtr<UHrotVehicleKit>* K = KitsByType.Find(E.TypeId);
	if (!K) return false;
	const FString Path = K->ToSoftObjectPath().ToString();   // the non-commercial sea drones live under NC/ (user, usv-harbour-attack: no wake behind the Maguras)
	return Path.Contains(TEXT("/Vehicles/Boats/")) || Path.Contains(TEXT("/DA_Usv_"));
}

void UHrotDpsWorld::TickWakes(double SimNow, float Dt)
{
	static UMaterialInterface* Mat = HrotLoadRooted<UMaterialInterface>(TEXT("/Game/Hrot/Water/M_HrotWake.M_HrotWake"));
	UWorld* W = GetWorld();
	if (!Mat || !W) return;
	if (!WakeHolder.IsValid())
	{
		FActorSpawnParameters Sp; Sp.Name = MakeUniqueObjectName(W, AActor::StaticClass(), TEXT("HrotWakes")); Sp.ObjectFlags |= RF_Transient;
		AActor* H = W->SpawnActor<AActor>(AActor::StaticClass(), FTransform::Identity, Sp);
		if (!H) return;
		USceneComponent* Root = NewObject<USceneComponent>(H, TEXT("Root")); H->SetRootComponent(Root); Root->RegisterComponent();
		WakeHolder = H;
	}
	static TArray<FVector> V; static TArray<int32> Tri; static TArray<FVector> Nrm; static TArray<FVector2D> Uv;
	if (V.Num() == 0)   // the unit grid: u 0..1 along (+x), v -0.5..0.5 across (+y), UV0 = (u, v + 0.5)
	{
		constexpr int32 NU = 40, NV = 14;
		for (int32 I = 0; I <= NU; ++I) for (int32 J = 0; J <= NV; ++J)
		{
			const float U = float(I) / NU, Vv = float(J) / NV;
			V.Add(FVector(U, Vv - 0.5f, 0)); Nrm.Add(FVector::UpVector); Uv.Add(FVector2D(U, Vv));
		}
		for (int32 I = 0; I < NU; ++I) for (int32 J = 0; J < NV; ++J)
		{
			const int32 A0 = I * (NV + 1) + J, B0 = A0 + NV + 1;
			Tri.Append({ A0, B0, A0 + 1, A0 + 1, B0, B0 + 1 });
		}
	}
	HrotWaves::FSea Sea;
	TSet<int32> Seen;
	for (TPair<int32, FEnt>& It : Ents)
	{
		FEnt& E = It.Value;
		if (!E.bHasState || !E.Actor.IsValid()) continue;
		const bool bBoat = IsBoat(E), bSwimmer = E.bHasPerson && E.Person.bSwimming && E.SeatVehicleId == 0;
		if (!bBoat && !bSwimmer) continue;
		const FVector2D Vel(E.Track.V.X, E.Track.V.Y);
		const float Speed = float(Vel.Size());
		const float Want = bBoat ? FMath::Clamp(Speed / 7.f, 0.f, 1.f) : FMath::Clamp(Speed / 0.7f, 0.f, 1.f) * 0.45f;
		FWake* Wk = Wakes.Find(It.Key);
		if (!Wk && Want < 0.02f) continue;
		Seen.Add(It.Key);
		if (!Wk)
		{
			Wk = &Wakes.Add(It.Key);
			UProceduralMeshComponent* M = NewObject<UProceduralMeshComponent>(WakeHolder.Get());
			M->SetupAttachment(WakeHolder->GetRootComponent());
			M->SetCollisionEnabled(ECollisionEnabled::NoCollision); M->SetGenerateOverlapEvents(false); M->SetCanEverAffectNavigation(false);
			M->SetCastShadow(false); M->bReceivesDecals = false; M->bVisibleInRayTracing = false;
			M->BoundsScale = 4.f;   // the material lifts it by the waves (WPO) - keep it from being culled on a crest
			M->CreateMeshSection(0, V, Tri, Nrm, Uv, TArray<FColor>(), TArray<FProcMeshTangent>(), false);
			UMaterialInstanceDynamic* Mid = UMaterialInstanceDynamic::Create(Mat, M);
			M->SetMaterial(0, Mid);
			M->RegisterComponent();
			Wk->Mesh = M; Wk->Mid = Mid;
			Count(bBoat ? TEXT("wake: a boat") : TEXT("wake: a swimmer"));
		}
		UProceduralMeshComponent* M = Wk->Mesh.Get();
		if (!M) continue;
		Wk->Strength = Dt > 0 ? FMath::FInterpTo(Wk->Strength, Want, Dt, 1.5f) : Want;
		const bool bShow = Wk->Strength > 0.02f && Speed > 0.05f;
		M->SetVisibility(bShow);
		if (!bShow) continue;
		if (bBoat && Wk->HalfLenCm < 0)
		{
			FVector O, X; E.Actor->GetActorBounds(true, O, X);
			Wk->HalfLenCm = FMath::Max(150.f, float(FMath::Max(X.X, X.Y)));
		}
		const FVector2D DirE = Vel / FMath::Max(Speed, 1e-3f);            // sim frame
		const FVector DirU(DirE.X, -DirE.Y, 0);                           // Unreal axes (x, -y)
		float H = 0, Pd = 0, F = 0;
		if (Weather.SeaAt(FVector2D(E.Shown.P.X, E.Shown.P.Y), H, Pd, F)) Sea = { double(H), double(Pd), double(F) }; else Sea = {};
		// the STILL level under him: a swimmer's z is HROT's surface at his point (WaveAt) - exact; ⚠ live (the foam half sunk, seen from above): a HULL's z is
		// its float over four samples (CE-13094), not the surface at its centre - its still level is its z averaged over the waves (~6 s; the sum is zero-mean)
		const double Point = E.Shown.P.Z - HrotWaves::Wave(Sea, HrotWaves::ShoalMetres, E.Shown.P.X, E.Shown.P.Y, SimNow);
		if (!bBoat || Wk->StillZ == TNumericLimits<double>::Lowest()) Wk->StillZ = Point;
		else Wk->StillZ += (E.Shown.P.Z - Wk->StillZ) * FMath::Min(1.0, double(Dt) / 6.0);
		const double Still = Wk->StillZ;
		const FVector At = HrotDpsMotion::ToUnreal(FVector3d(E.Shown.P.X, E.Shown.P.Y, Still), OriginCm);
		const float Len = bBoat ? FMath::Clamp(Wk->HalfLenCm * 2.f * (1.2f + 0.25f * Speed), 600.f, 9000.f) : 350.f;
		const float Wid = bBoat ? Len * 0.72f : 140.f;
		// ⚠ user 2026-12-21: "the v-wake now starts at the rear of the ship, it should start on the front" - a Kelvin wedge springs from the BOW (the bow
		// wave; the hull rides inside it); only the churn starts at the stern: the grid's apex at the bow, SternU = where the stern falls along it
		const float HullCm = bBoat ? Wk->HalfLenCm * 1.8f : 0.f;
		const FVector Bow = At + DirU * (bBoat ? Wk->HalfLenCm * 0.9f : -40.f);
		const float LenAll = Len + HullCm;
		M->SetWorldTransform(FTransform((-DirU).Rotation(), Bow, FVector(LenAll, Wid * LenAll / Len, 1.f)));
		const FVector Stern = Bow - DirU * HullCm;
		static double LastWakeLog = -1.0;
		if (FPlatformTime::Seconds() - LastWakeLog > 1.0)
		{
			LastWakeLog = FPlatformTime::Seconds();
			FVector O, X; E.Actor->GetActorBounds(false, O, X);
			UE_LOG(LogHrotDpsWorld, Display, TEXT("wake: %d %s speed %.1f m/s strength %.2f len %.1f m wid %.1f m half %.1f m stern (%.0f, %.0f, %.0f) actor (%.0f, %.0f, %.0f) bounds %.0f x %.0f"),
				It.Key, bBoat ? TEXT("boat") : TEXT("swimmer"), Speed, Wk->Strength, Len / 100, Wid / 100, Wk->HalfLenCm / 100, Stern.X, Stern.Y, Stern.Z,
				E.Actor->GetActorLocation().X, E.Actor->GetActorLocation().Y, E.Actor->GetActorLocation().Z, X.X * 2 / 100, X.Y * 2 / 100);
		}
		if (UMaterialInstanceDynamic* Mid = Wk->Mid.Get()) { Mid->SetScalarParameterValue(TEXT("Strength"), Wk->Strength); Mid->SetScalarParameterValue(TEXT("SternU"), HullCm / LenAll); }
	}
	for (auto It = Wakes.CreateIterator(); It; ++It)   // a hull or swimmer gone (or no longer swimming): its wake goes
		if (!Seen.Contains(It.Key())) { if (UProceduralMeshComponent* M = It.Value().Mesh.Get()) M->DestroyComponent(); It.RemoveCurrent(); }
}

void UHrotDpsWorld::TickClouds(double SimNow, float Dt)
{
	UHrotShotRenderer* R = UHrotShotRenderer::Get(GetWorld());
	if (!R || Clouds.Num() == 0) return;
	FRandomStream Rand(int32(SimNow * 1000.0));
	for (TPair<int32, FCloud>& It : Clouds)
	{
		FCloud& C = It.Value;
		// where it is now: HROT's centre at its SimTime plus its drift since (the client moves it, DD-033)
		const FVector3d Now = C.Centre + FVector3d(C.Drift) * FMath::Max(0.0, SimNow - C.SimTime);
		const float R0 = FMath::Max(C.Radius, 0.5f), H = FMath::Max(C.Height, 0.5f);
		// puffs per second: the cloud's volume, denser the more sight it blocks; a budget per cloud
		const double Rate = FMath::Clamp(R0 * R0 * H * 0.08 * (1.5 - FMath::Clamp(C.Sight, 0.f, 1.f)), 4.0, 60.0);
		C.Carry += Rate * Dt;
		const float Bright = C.Kind == SimNetGateway_Protocol_DdsPlayer_CloudKindTearGas ? 0.85f : 0.45f;
		while (C.Carry >= 1.0)
		{
			C.Carry -= 1.0;
			const float A = Rand.FRandRange(0.f, 2.f * PI), Rr = R0 * FMath::Sqrt(Rand.FRand());
			const FVector3d P = Now + FVector3d(FMath::Cos(A) * Rr, FMath::Sin(A) * Rr, Rand.FRandRange(0.f, H * 0.8f));
			const float Size = FMath::Clamp(R0 * 0.5f, 1.5f, 5.f) * 100.f;
			R->AddPuff(HrotDpsMotion::ToUnreal(P, OriginCm), Size * 0.6f, Size * 1.4f, Rand.FRandRange(3.f, 6.f), Bright);
		}
	}
}

// live 2026-12-11: the highest vertex of a carrier's drawn meshes within RadiusCm of a point (horizontally) - the roof / ring under a mounted gun on
// the STAND-IN model, whose roof is not HROT's (the VBL drawn for the HMMWV is ~0.5 m lower than HROT's 2.3 m ring pivot). LOD 0's CPU positions
// (an editor build keeps them); run once per gun, never per frame. False when no vertex is near (then HROT's height stands).
static bool TopOfCarrierNear(const AActor* Carrier, const FVector& At, double RadiusCm, double& OutZ)
{
	bool bAny = false; OutZ = -DBL_MAX;
	TArray<UStaticMeshComponent*> Cs; const_cast<AActor*>(Carrier)->GetComponents(Cs);
	for (const UStaticMeshComponent* C : Cs)
	{
		const UStaticMesh* M = C ? C->GetStaticMesh() : nullptr;
		if (!M || !C->IsVisible() || !C->IsRegistered() || !M->GetRenderData() || M->GetRenderData()->LODResources.Num() == 0) continue;
		const FPositionVertexBuffer& Pos = M->GetRenderData()->LODResources[0].VertexBuffers.PositionVertexBuffer;
		if (Pos.GetNumVertices() == 0 || !Pos.GetVertexData()) continue;
		const FTransform X = C->GetComponentTransform();
		for (uint32 I = 0; I < Pos.GetNumVertices(); ++I)
		{
			const FVector W = X.TransformPosition(FVector(Pos.VertexPosition(I)));
			if (FVector::DistSquared2D(W, At) <= RadiusCm * RadiusCm && W.Z > OutZ) { OutZ = W.Z; bAny = true; }
		}
	}
	return bAny;
}

void UHrotDpsWorld::GunOnCarrier(FEnt& E, FTransform& T)
{
	// a weapon system (DIS cat 50) on a vehicle: drawn at HROT's mount pivot (below), turned by its own turret's lay; the nearest drawn vehicle within
	// 4 m (found once) is its carrier - with none (a gun on the ground) it stays where SpawnIfReady put it. Presentation only - nothing HROT sends is changed.
	const FVector P = T.GetLocation();
	AActor* Carrier = nullptr;
	if (!E.GunCarrier && E.ParentId != 0 && Ents.Contains(E.ParentId)) E.GunCarrier = E.ParentId;   // HROT's own mount link, when it sends one
	if (FEnt* C = E.GunCarrier ? Ents.Find(E.GunCarrier) : nullptr) Carrier = C->Actor.Get();
	if (!Carrier)
	{
		double Best = 400.0 * 400.0;
		for (TPair<int32, FEnt>& It : Ents)
			if (AHrotVehicle* V = Cast<AHrotVehicle>(It.Value.Actor.Get()))
			{
				const double D = FVector::DistSquared2D(V->GetActorLocation(), P);
				if (D < Best) { Best = D; Carrier = V; E.GunCarrier = It.Key; }
			}
	}
	if (!Carrier) return;
	FBox Box(ForceInit);
	TArray<UMeshComponent*> Ms; Carrier->GetComponents(Ms);
	// the roof from each body mesh's OWN bounds (the asset's, placed by the component) - ⚠ live 2026-11-25 (Stechovice): the guns floated metres above
	// their pickups / HMMWVs with the components' world Bounds (a skinned body's bounds are deliberately loose, and they grow with bounds scale)
	for (const UMeshComponent* M : Ms)
	{
		if (!M->IsVisible() || !M->IsRegistered()) continue;
		FBox Local(ForceInit);
		if (const UStaticMeshComponent* S = Cast<UStaticMeshComponent>(M)) { if (S->GetStaticMesh()) Local = S->GetStaticMesh()->GetBoundingBox(); }
		else if (const USkeletalMeshComponent* K = Cast<USkeletalMeshComponent>(M)) { if (K->GetSkeletalMeshAsset()) Local = K->GetSkeletalMeshAsset()->GetImportedBounds().GetBox(); }
		if (Local.IsValid) Box += Local.TransformBy(M->GetComponentTransform());
	}
	if (!Box.IsValid) return;
	constexpr double LiftCm = 120.0;   // the gun's centre sits LiftCm above the actor (SpawnIfReady)
	// put the GUN MESH's centre (not the actor) on the roof line: its centre in the actor's frame is the component's relative transform applied to the
	// mesh's own bounds origin - exact, whatever the actor's scale (⚠ live 2026-11-25: the actor carried scale 1.5 too, the offsets were scaled
	// twice and the gun hung metres above and beside its pickup)
	// live 2026-12-11 (the HMMWV RWS): the roof line from the drawn body's bounds put the RWS gun 2 m above the roof (the VBL kit's bounds top is not
	// its roof) ⇒ the height is HROT's: a mounted gun's position is its pivot minus WeaponPivotZ (NedTkbCatalog: WeaponPivotZ 0.3 m - the HMMWV
	// ring pivot 2.3 m, a pickup's pintle 1.9 m above the carrier), so the gun's centre goes on HROT's pivot; the bounds stay in the log only
	constexpr double HrotWeaponPivotCm = 30.0;
	FVector Want(P.X, P.Y, P.Z + HrotWeaponPivotCm);
	const AStaticMeshActor* GA = Cast<AStaticMeshActor>(E.Actor.Get());
	const UStaticMeshComponent* GC = GA ? GA->GetStaticMeshComponent() : nullptr;
	if (GC && GC->GetStaticMesh())
	{
		// ⚠ the mesh component IS the actor's root: its "relative" yaw / scale / offset set at spawn are the actor's own transform, which Place
		// overwrites every frame - so the whole gun transform is made here: HROT's heading turned onto the mesh's barrel (+Y -> +X), the gun's
		// scale, and its mesh centre (the cut mesh keeps the VBL's origin) on the carrier's roof line
		// CE-13073 (the combat robot, HROT 129 Ugv_Gun: a 7.62 mm MG on a 1.5 m robot): x1.5 drew the cut roof MG 1.6 m long - longer than its carrier.
		// On an UNMANNED ground vehicle (DIS land category 50) it is drawn at x1 (1.08 m: a PKT / M240 class gun)
		const FEnt* CarrierEnt = E.GunCarrier ? Ents.Find(E.GunCarrier) : nullptr;
		TArray<FString> CarrierDis; if (CarrierEnt) CarrierEnt->Dis.ParseIntoArray(CarrierDis, TEXT("."));
		const bool bOnUgv = CarrierDis.Num() > 3 && FCString::Atoi(*CarrierDis[1]) == HrotDisCodes::Domain::Land && FCString::Atoi(*CarrierDis[3]) == HrotDisCodes::LandCategory::Unmanned;
		const double GunScale = bOnUgv ? 1.0 : 1.5;
		// live 2026-12-11: the RWS gun did not follow its gunner - HROT lays the gun's OWN turret part (TurretPose, turret 0), the gateway sends it as
		// the gun entity's Articulation (OnArticulation: TurretYaw / GunPitch), which only a vehicle kit applied ⇒ the gun turns by it here
		T.SetRotation(T.GetRotation() * FQuat(FRotator(E.GunPitch, E.TurretYaw, 0.0)) * FQuat(FVector::UpVector, FMath::DegreesToRadians(-90.0)));
		T.SetScale3D(FVector(GunScale));
		// live 2026-12-11 (user's picture: the gun ~0.5 m above the HMMWV's roof): HROT's pivot is the REAL vehicle's; the model drawn is a stand-in
		// with its own roof ⇒ the gun's mount (the mesh's bottom) goes on the drawn roof under it, kept as a height above the carrier (found once;
		// antennas stand outside the 40 cm); no roof found ⇒ HROT's pivot as above
		// CE-13073 live (ig-ugv): the rover's sensor mast is the highest thing within 40 cm - the MG stood on the mast top, 1.16 m up ⇒ on a robot the gun
		// keeps HROT's own pivot (0.8 m, NedTkbCatalog), never a drawn roof
		if (!E.bGunRoofDone && bOnUgv) E.bGunRoofDone = true;
		if (!E.bGunRoofDone)
		{
			E.bGunRoofDone = true;
			double Top;
			if (TopOfCarrierNear(Carrier, P, 40.0, Top)) { E.bGunOnDrawnRoof = true; E.GunRoofAboveCarrierCm = Top - Carrier->GetActorLocation().Z; }
		}
		if (E.bGunOnDrawnRoof) Want.Z = Carrier->GetActorLocation().Z + E.GunRoofAboveCarrierCm + GC->GetStaticMesh()->GetBounds().BoxExtent.Z * GunScale;
		T.SetLocation(Want - T.TransformVector(GC->GetStaticMesh()->GetBounds().Origin));
	}
	else T.SetLocation(FVector(P.X, P.Y, Want.Z - LiftCm));
	if (!E.bGunSaid)
	{
		E.bGunSaid = true;
		UE_LOG(LogHrotDpsWorld, Display, TEXT("gun %s: %s"), *E.Name, E.bGunOnDrawnRoof ? *FString::Printf(TEXT("on the drawn roof, %.2f m above its carrier"), E.GunRoofAboveCarrierCm / 100) : TEXT("no drawn roof under it - HROT's pivot height"));
		UE_LOG(LogHrotDpsWorld, Display, TEXT("gun %s on carrier %d (parent %d) %s: HROT z %.1f m, carrier at z %.1f m, roof %.1f m, drawn %.1f m, xy off %.1f m, %d components"),
			*E.Name, E.GunCarrier, E.ParentId, *Carrier->GetName(), P.Z / 100, Carrier->GetActorLocation().Z / 100, Box.Max.Z / 100, T.GetLocation().Z / 100,
			FVector::Dist2D(P, Carrier->GetActorLocation()) / 100, Ms.Num());
		if (GC && GC->GetStaticMesh())
		{
			const FVector C3 = T.TransformPosition(GC->GetStaticMesh()->GetBounds().Origin);
			UE_LOG(LogHrotDpsWorld, Display, TEXT("gun %s mesh centre drawn at z %.2f m (roof %.2f m), %.2f m from the carrier in xy (actor scale %.2f)"), *E.Name,
				C3.Z / 100, Box.Max.Z / 100, FVector::Dist2D(C3, Carrier->GetActorLocation()) / 100, T.GetScale3D().Z);
		}
	}
}

// U-89 (DD-053): the boarding table's row for the door HROT sends him through - resolved ONCE per crossing (its LinkStart). Every fact is the wire's:
// the crossing (9 in / 10 out), its door (LinkOpeningId) and side (LinkSide) - the row's door side must be that side. ⚠ interim until the
// gateway names the crossing's vehicle (NOTE-2027-01-01-Unreal-Boarding-Which-Vehicle): his SEAT's vehicle, accepted only when HROT's seat point
// (in: LinkTo, out: LinkFrom) lies at the row's seated hips on that vehicle. Anything missing ⇒ no clip: he is drawn walking along HROT's path
void UHrotDpsWorld::ResolveBoarding(FEnt& E, const UHrotPersonKit* K)
{
	const HrotDpsPeople::FIn& P = E.Person;
	const bool bBoard = (P.LinkKind == HrotDpsPeople::LinkEnterVehicle || P.LinkKind == HrotDpsPeople::LinkExitVehicle) && P.LinkDuration > 0;
	if (!bBoard) { E.Board = nullptr; E.BoardFor = -1; return; }
	if (E.BoardFor == P.LinkStart) return;
	E.BoardFor = P.LinkStart; E.Board = nullptr; E.BoardVehicleId = 0;
	const int32 Id = int32(EntityOfActor(E.Actor.Get()));
	auto No = [&](const TCHAR* Why, double Extra = 0)
	{
		Count(FString(TEXT("boarding: no clip - ")) + Why);
		UE_LOG(LogHrotDpsWorld, Display, TEXT("boarding: person %d door %d side %d: no clip - %s %.2f"), Id, int32(P.LinkOpeningId), int32(P.LinkSide), Why, Extra);
	};
	if (P.LinkOpeningId == HrotDpsPeople::LinkNoOpening || P.LinkSide == 0) return No(TEXT("no door or side on the wire"));
	// U-89 b (gateway T-124, 1779309: PersonState.LinkVehicleId, HROT's LinkTraversal.Vehicle - right for the EXIT too): the crossing's own vehicle;
	// 0 on a cluster node that only replicates the man (until HROT CE-13433) - then the interim: his seat's vehicle
	const int32 VehicleId = E.Person.LinkVehicleId ? E.Person.LinkVehicleId : E.SeatVehicleId;
	const FEnt* V = VehicleId ? Ents.Find(VehicleId) : nullptr;
	const AHrotVehicle* VA = V ? Cast<AHrotVehicle>(V->Actor.Get()) : nullptr;
	if (!VA || !VA->Kit) return No(TEXT("no seat vehicle drawn"));
	const bool bEnter = P.LinkKind == HrotDpsPeople::LinkEnterVehicle;
	const bool bCuffed = P.Gesture == HrotDpsPeople::GestureCuffed;
	const HrotDpsPeople::FBoardRow* R = HrotDpsPeople::BoardRow(VA->Kit->GetName(), P.LinkOpeningId, bEnter, bCuffed);
	const HrotDpsPeople::FBoardDonor* Dn = R ? nullptr : HrotDpsPeople::BoardDonor(VA->Kit->GetName());
	if (Dn)   // U-95: a kit with no rows of its own borrows its class's donor row for this door's SLOT (by the opening's name in HROT's type)
	{
		const TMap<int32, int32>* Slots = DoorSlots.Find(V->TypeId);
		const int32* S = Slots ? Slots->Find(P.LinkOpeningId) : nullptr;
		const int32 Slot = S ? *S : (P.LinkOpeningId < 4 ? int32(P.LinkOpeningId) : -1);   // no names: the doors numbered FL 0 .. RR 3
		if (Slot < 0 || !Dn->Donor[Slot]) return No(TEXT("no donor clip for this door"));
		R = HrotDpsPeople::BoardRow(Dn->Donor[Slot], Dn->Opening[Slot], bEnter, bCuffed);
	}
	if (!R) return No(TEXT("no row for this vehicle's door"));
	if (R->Side != P.LinkSide) return No(TEXT("the wire's side is not this door's side"));
	if (!K || !K->Clip(FName(R->Role))) return No(TEXT("the body has no clip for it"));
	const FVector Hips = VA->GetActorTransform().TransformPosition(FVector(R->Hips[0] * 100.f, -R->Hips[1] * 100.f, R->Hips[2] * 100.f));
	const FVector Seat = HrotDpsMotion::ToUnreal(bEnter ? P.LinkTo : P.LinkFrom, OriginCm);
	// U-99 (live 2027-01-01, lc-showcase-buffalo: the officer "stays in this pose out of a car stuck to the car when car drives away"): HROT's seat
	// point for this man, in the vehicle's frame - his drawn seat is the kit's NEAREST to it (HROT's seat numbers are not the kit's: its seat 0 here
	// was the front passenger, the cruiser kit's the driver)
	if (bEnter) { E.SeatLocal = VA->GetActorTransform().InverseTransformPosition(Seat); E.SeatLocalFor = VehicleId; }
	const double Off = FVector::Dist(Hips, Seat) / 100.0;
	// U-95: a borrowed row is MOVED to HROT's seat point (the artifact the user accepts: the hands reach a little off the door); an own row must sit there
	// U-99 (user, live lc-showcase-carjacking: "the policeman from its cruiser just floats out, no nice animation"): getting OUT right after the car
	// stopped, HROT's seat point lay 0.66 - 2.73 m off the car as DRAWN (its smoothing lags) - the clip plays from the drawn seat, so out is
	// accepted within 3 m; in (the car standing) stays strict. A point farther off (22 m: a stale one) is still no clip
	// U-102 (user, live lc-showcase-noticing: the prisoner drawn into the cruiser with no clip - HROT's seat point 0.70 m off its own row): an own row
	// is accepted to 1.2 m too, moved to HROT's seat point like a borrowed one (< 0.5 m it stays where the lab measured it)
	const double Tolerance = !bEnter ? 3.0 : 1.2;
	if (Off > Tolerance) return No(TEXT("HROT's seat point is not at this door's seat, m:"), Off);
	E.Board = R; E.BoardVehicleId = VehicleId;
	E.BoardShift = (Dn || (bEnter && Off > 0.5)) ? VA->GetActorTransform().InverseTransformVectorNoScale(Seat - Hips) : FVector::ZeroVector;
	Count(FString(TEXT("boarding: ")) + R->Role);
	UE_LOG(LogHrotDpsWorld, Display, TEXT("boarding: person %d %s %s door %d side %d -> %s (%.2f s over HROT's %.2f s, seat point %.2f m off)"), Id,
		bEnter ? TEXT("in") : TEXT("out"), *VA->Kit->GetName(), int32(P.LinkOpeningId), int32(P.LinkSide), R->Role, R->Length, P.LinkDuration, Off);
	if (Dn) UE_LOG(LogHrotDpsWorld, Display, TEXT("boarding: person %d borrows %s's row, moved %s cm"), Id, R->Kit, *E.BoardShift.ToCompactString());
}

// U-89: his BODY mesh where the boarding lab put its bare mesh - the row's standing / seated transforms in the vehicle actor's frame, blended by the
// lab's keys at the clip's time, mirrored across the body's own left-right axis; the actor is solved from the body's place in it
bool UHrotDpsWorld::PlaceBoarding(FEnt& E)
{
	const HrotDpsPeople::FBoardRow& R = *E.Board;
	const FEnt* V = Ents.Find(E.BoardVehicleId);
	AActor* A = E.Actor.Get();
	const AActor* VA = V ? V->Actor.Get() : nullptr;
	const UHrotPersonState* St = A ? A->FindComponentByClass<UHrotPersonState>() : nullptr;
	const USkeletalMeshComponent* Body = St ? St->FindLeader() : nullptr;
	if (!VA || !Body) return false;
	const float T = FMath::Clamp(float(SimNow() - E.Person.LinkStart) * R.Length / FMath::Max(0.1f, E.Person.LinkDuration), 0.f, R.Length);
	const float W = HrotDpsPeople::BoardWeight(R, T);
	const FVector Loc = FVector(FMath::Lerp(R.Stand[0], R.Seated[0], W), FMath::Lerp(R.Stand[1], R.Seated[1], W), FMath::Lerp(R.Stand[2], R.Seated[2], W)) + E.BoardShift;
	const FRotator Rot(R.SeatedRot[1] * W, FMath::Lerp(R.StandYaw, R.SeatedRot[2], W), R.SeatedRot[0] * W);   // pitch, yaw, roll
	const FTransform VT(VA->GetActorQuat(), VA->GetActorLocation());
	const FQuat BodyQ = VT.GetRotation() * Rot.Quaternion();
	const FVector BodyP = VT.TransformPosition(Loc);
	// U-98 (live 2027-01-01, lc-showcase-armed-response: "rendered 1 meter below they should normally sit"): the body's place in the ACTOR, not in its
	// parent - the US soldier's leader (SkeletalMesh_0) hangs under a component that carries his 90 cm origin height; its own relative missed it
	const FTransform Rel = Body->GetComponentTransform().GetRelativeTransform(A->GetActorTransform());
	const FVector Sc = A->GetActorScale3D().GetAbs();
	FQuat ActorQ = BodyQ * Rel.GetRotation().Inverse();   // (U-104: eased onto HROT's heading at the end of an exit)
	FVector ActorP = BodyP - ActorQ.RotateVector(Rel.GetTranslation() * Sc);
	// U-99 (live 2027-01-01, lc-showcase-car-theft: the thief's "animation played but DID NOT MOVE himself in the car ... on the exit fully INSIDE
	// THE CAR"): the boarding clips carry the walk into / out of the seat on the ROOT bone (measured: 178 cm across the door); the crowd bodies'
	// skeleton (metahuman_base_skel) takes the root's translation from its reference pose, not the animation - so it was thrown away. On such a
	// skeleton the clip's own root travel since its start is added here, in the body's frame
	// measured (the lab, DA_Person_Civ_12 on SK_Base): at t 1 s the clip's root is (-24.6, 52.3, 96.1) cm, the rendered root (0, 0, 95.5) - its height
	// kept, its travel DROPPED. So the travel the body does not render is added here, in the body's frame: the clip root's horizontal place minus
	// the rendered root's (~0 on the bodies that render it, the soldier's and the police officers')
	FVector MissingTravel = FVector::ZeroVector;   // in the body's own (component) frame
	if (Body->GetSkinnedAsset())
		if (const UHrotPersonState* Ps = St; Ps && Ps->BaseAnim)
		{
			FTransform RT;
			Ps->BaseAnim->GetBoneTransform(RT, FSkeletonPoseBoneIndex(0), FAnimExtractContext(double(FMath::Min(T, Ps->BaseAnim->GetPlayLength()))), false);
			const FVector Drawn = Body->GetBoneLocation(Body->GetBoneName(0), EBoneSpaces::ComponentSpace);
			const FVector Missing(RT.GetTranslation().X - Drawn.X, RT.GetTranslation().Y - Drawn.Y, 0.0);
			if (Missing.SizeSquared() > 4.0) MissingTravel = Missing;   // > 2 cm: not the soldier's one-frame lag
		}
	FVector S = Sc;
	if (R.bMirror)   // across the body's left-right axis: the actor's Y, or its X when the body is turned 90 deg inside it (U-86's rule)
	{
		const FVector Lat = Rel.GetRotation().RotateVector(FVector::YAxisVector);
		(FMath::Abs(Lat.X) > FMath::Abs(Lat.Y) ? S.X : S.Y) *= -1.0;
	}
	E.bCarMirror = false;
	// the travel through the ACTOR's scale, mirror included - as the rendered root would go (a mirrored row's clip walks to the other side)
	if (!MissingTravel.IsNearlyZero()) ActorP += ActorQ.RotateVector(Rel.GetRotation().RotateVector(MissingTravel) * S);
	// U-104 K (live 2027-01-02: "when finishing get-out anim there is a little pause and then jump around half a meter of the standing figure as HROT
	// movement takes over"): getting OUT, the last 40% of the clip eases his ground point onto HROT's own (where he stands once it ends) - no snap
	if (E.Person.LinkKind == HrotDpsPeople::LinkExitVehicle && R.Length > 0)
	{
		const float Ease = FMath::SmoothStep(0.6f, 1.0f, T / R.Length);
		if (Ease > 0.f)
		{
			const FVector Hrot = HrotDpsMotion::ToUnreal(E.Shown, OriginCm).GetLocation();
			ActorP.X = FMath::Lerp(ActorP.X, Hrot.X, double(Ease));
			ActorP.Y = FMath::Lerp(ActorP.Y, Hrot.Y, double(Ease));
			// and his heading onto HROT's (the facing he keeps once the clip ends - no turn snap after it)
			FQuat HrotQ = HrotDpsMotion::ToUnreal(E.Shown, OriginCm).GetRotation();
			if (E.MeshYaw != 0) HrotQ = HrotQ * FQuat(FVector::UpVector, FMath::DegreesToRadians(E.MeshYaw));
			ActorQ = FQuat::Slerp(ActorQ, HrotQ, Ease);
		}
	}
	const FTransform To(ActorQ, ActorP, S);
	if (HrotDpsMotion::NeedsPlace(A->GetActorTransform(), To)) { A->SetActorTransform(To); ++PlacedActors; }
	return true;
}

// U-90 (user 2027-01-01, lc-showcase-square: "civilian animation broken, often sliding in T pose, tilted forward"): every 4 s, a body shown within 40 m
// of a view is measured on its LEADER's bones - the T-pose (both hands at shoulder height, 1.2 m+ apart) or a trunk tilted > 20 deg while he stands -
// and logged with the clip, the kit, the leader's animation state and its LOD; the carried man's yaw against his carrier's (the user: "still wrongly oriented")
void UHrotDpsWorld::PoseCheck(FEnt& E, AActor* A, UHrotPersonState* St, const UHrotPersonKit* K, const UAnimSequence* Base, const HrotDpsPeople::FLook& L, double Real)
{
	if (!A || A->IsHidden() || Real < E.PoseCheckAt) return;
	const bool bLab = LabState == 1 && LabFrames > LabWarmFrames;   // U-91: the lab checks every body twice a second, wherever the camera is (after its warm-up)
	E.PoseCheckAt = Real + (bLab ? 0.5 : 4.0);
	const FVector At = A->GetActorLocation();
	bool bNear = false;
	for (const FVector& V : GetWorld()->ViewLocationsRenderedLastFrame) bNear |= FVector::DistSquared(V, At) < FMath::Square(4000.f);
	if (!bNear && !bLab) return;
	USkeletalMeshComponent* Lead = St->FindLeader();
	if (!Lead || !Lead->GetSkinnedAsset()) return;
	auto Bone = [&](std::initializer_list<const TCHAR*> Names, FVector& Out)
	{
		for (const TCHAR* N : Names) if (Lead->GetBoneIndex(N) != INDEX_NONE) { Out = Lead->GetBoneLocation(N); return true; }
		return false;
	};
	FVector Pel, Head, HL, HR, Neck;
	if (!Bone({ TEXT("pelvis"), TEXT("Hips") }, Pel) || !Bone({ TEXT("head"), TEXT("Head") }, Head) || !Bone({ TEXT("hand_l"), TEXT("LeftHand") }, HL)
		|| !Bone({ TEXT("hand_r"), TEXT("RightHand") }, HR) || !Bone({ TEXT("neck_01"), TEXT("Neck") }, Neck)) return;
	const bool bT = FMath::Abs(HL.Z - Neck.Z) < 30.f && FMath::Abs(HR.Z - Neck.Z) < 30.f && FVector::Dist2D(HL, HR) > 120.f;
	const FVector Up = (Head - Pel).GetSafeNormal();
	const float Tilt = FMath::RadiansToDegrees(FMath::Acos(FMath::Clamp(Up.Z, -1.f, 1.f)));
	const bool bTilt = L.Stance == HrotDpsPeople::Standing && !L.bBoarding && Tilt > 20.f && E.Person.CarryRole != HrotDpsPeople::CarryRoleCarried;
	if (bLab) LabRecord(E, Base ? Base->GetName() : FString(TEXT("none")), bT, bTilt, Tilt, Pel);
	if (bT || bTilt)
	{
		const UAnimInstance* AI = Lead->GetAnimInstance();
		Count(bT ? TEXT("pose: T-pose drawn") : TEXT("pose: tilted drawn"));
		const UHrotPersonAnimInstance* PAI = Cast<UHrotPersonAnimInstance>(AI);   // U-91: the clip the INSTANCE plays (null ⇒ it draws the reference pose)
		UE_LOG(LogHrotDpsWorld, Display, TEXT("pose: person %d instance clip %s, %d parts on the actor, leader is the actor's root %d"), int32(EntityOfActor(A)),
			PAI && PAI->BaseAnim ? *PAI->BaseAnim->GetName() : TEXT("NONE"), A->GetComponents().Num(), int32(Lead == A->GetRootComponent()));
		UE_LOG(LogHrotDpsWorld, Display, TEXT("pose: person %d %s - tilt %.0f deg, hands %.0f cm apart at %.0f / %.0f cm from the neck; clip %s (role %s), kit %s, leader %s anim %s tick %d noSkel %d paused %d LOD %d visible %d"),
			int32(EntityOfActor(A)), bT ? TEXT("T-POSE") : TEXT("TILTED"), Tilt, FVector::Dist2D(HL, HR), HL.Z - Neck.Z, HR.Z - Neck.Z, Base ? *Base->GetName() : TEXT("none"),
			*L.Base.ToString(), K ? *K->GetName() : TEXT("-"), *Lead->GetSkinnedAsset()->GetName(), AI ? *AI->GetClass()->GetName() : TEXT("none"),
			int32(Lead->IsComponentTickEnabled()), int32(Lead->bNoSkeletonUpdate), int32(Lead->bPauseAnims), Lead->GetPredictedLODLevel(), int32(Lead->IsVisible()));
			// U-102 diagnostic: the clip's ROOT and PELVIS against the drawn ones (the crowd bodies drop the root's travel - do they drop its turn too?)
			if (PAI && PAI->BaseAnim && Lead->GetNumBones() > 1)
			{
				const UAnimSequence* Clip = PAI->BaseAnim;
				const double Tc = FMath::Fmod(double(GetWorld()->GetTimeSeconds()), double(FMath::Max(0.1f, Clip->GetPlayLength())));
				FTransform R0, P0;
				Clip->GetBoneTransform(R0, FSkeletonPoseBoneIndex(0), FAnimExtractContext(Tc), false);
				const int32 Pi = Clip->GetSkeleton() ? Clip->GetSkeleton()->GetReferenceSkeleton().FindBoneIndex(TEXT("pelvis")) : INDEX_NONE;
				if (Pi != INDEX_NONE) Clip->GetBoneTransform(P0, FSkeletonPoseBoneIndex(Pi), FAnimExtractContext(Tc), false);
				const FTransform DR = Lead->GetBoneTransform(0, FTransform::Identity);
				const int32 DPi = Lead->GetBoneIndex(TEXT("pelvis"));
				const FTransform DP = DPi != INDEX_NONE ? Lead->GetBoneTransform(DPi, FTransform::Identity) : FTransform::Identity;
				UE_LOG(LogHrotDpsWorld, Display, TEXT("pose: person %d root clip %s / drawn %s; pelvis (local) clip %s / drawn (component) %s; skel clip %s mesh %s"), int32(EntityOfActor(A)),
					*R0.Rotator().ToCompactString(), *DR.Rotator().ToCompactString(), *P0.Rotator().ToCompactString(), *DP.Rotator().ToCompactString(),
					Clip->GetSkeleton() ? *Clip->GetSkeleton()->GetName() : TEXT("-"), *Lead->GetSkinnedAsset()->GetSkeleton()->GetName());
			}
	}
	if (E.Person.CarryRole == HrotDpsPeople::CarryRoleCarried && E.CarryOtherId != 0)
		if (const FEnt* C = Ents.Find(E.CarryOtherId); C && C->Actor.IsValid())
			UE_LOG(LogHrotDpsWorld, Display, TEXT("carry: person %d carried by %d - his yaw %.0f, the carrier's %.0f, carrier speed %.2f m/s, clip %s, pelvis-to-head %.0f deg from vertical"),
				int32(EntityOfActor(A)), E.CarryOtherId, A->GetActorRotation().Yaw, C->Actor->GetActorRotation().Yaw, C->Person.Speed, Base ? *Base->GetName() : TEXT("none"), Tilt);
}

FHrotDpsPose UHrotDpsWorld::PoseAt(const FEnt& E, double Real) const
{
	const FHrotDpsPose Pose = HrotDpsMotion::Extrapolate(E.Track, Clock.Now(Real));
	if (E.BlendStart < 0) return Pose;
	const double Alpha = (Real - E.BlendStart) / HrotDpsMotion::BlendSeconds;
	return Alpha >= 1 ? Pose : HrotDpsMotion::Corrected(Pose, E.Blend, Alpha);
}

void UHrotDpsWorld::Place(FEnt& E, double Real)
{
	FHrotDpsPose Pose = PoseAt(E, Real);
	// U-75: a man CARRIED in another's arms is drawn on his carrier's pose - the Mixamo pair (Carry Walking / Being Carried) is one take, its two
	// roots at one point - so he lies in the arms however HROT places him on the carrier (HROT's own map draws him over the shoulders)
	const bool bLaidDown = E.Person.PutDownAt > 0 && E.Person.PutDownRole == HrotDpsPeople::CarryRoleCarried && E.PutDownOtherId != 0
		&& SimNow() - E.Person.PutDownAt < HrotDpsPeople::PlaceEnd - HrotDpsPeople::PlaceFrom;
	if (bLaidDown)   // U-75 b: laid down by his carrier - the Placement pair's roots differ by PlacedForwardCm (measured), drawn on the carrier for its length
		if (const FEnt* C = Ents.Find(E.PutDownOtherId); C && C->bHasState)
		{ Pose = PoseAt(*C, Real); Pose.P += Pose.Q.GetForwardVector() * (HrotDpsPeople::PlacedForwardCm * 0.01); }
	if (E.Person.CarryRole == HrotDpsPeople::CarryRoleCarried && E.CarryOtherId != 0)
		if (const FEnt* C = Ents.Find(E.CarryOtherId); C && C->bHasState)
		{
			// the two clips were exported with separate roots (measured 2026-12-30, S/carry/carry_clips.json): the carrier's hands are ~30 cm
			// in front of his root, the carried man's shoulders ~50 cm BEHIND his own - so he is drawn forward of the carrier's root by
			// HrotDpsPeople::CarriedForwardCm (-HrotIgCarryFwd=<cm> to tune it live)
			static const float Fwd = [] { float F = HrotDpsPeople::CarriedForwardCm; FParse::Value(FCommandLine::Get(), TEXT("HrotIgCarryFwd="), F); return F; }();
			Pose = PoseAt(*C, Real);
			Pose.P += Pose.Q.GetForwardVector() * (Fwd * 0.01);   // the pose is the CONTRACT one: metres
			// U-84 (user 2026-12-31: "person carries is rotated wrongly when carrier is walking (needs 90 deg yaw turn), when laying down it is ok"):
			// the carrier's WALK clip (Carry Walking) holds him across its front, the standing one (Carrying) as Being Carried was taken - turned while
			// the carrier moves (lab S/crowdfix/carry: +90 lies across his arms, -90 does not; -HrotIgCarryWalkYaw=<deg> to tune it live)
			static const float WalkYaw = [] { float Y = 90.f; FParse::Value(FCommandLine::Get(), TEXT("HrotIgCarryWalkYaw="), Y); return Y; }();
			E.CarryTurnDeg = C->Person.Speed > 0.3f ? WalkYaw : 0.f;
			if (E.CarryTurnDeg != 0.f) Pose.Q = Pose.Q * FQuat4d(FVector3d::UpVector, FMath::DegreesToRadians(double(WalkYaw)));
		}
	if (E.BlendStart >= 0 && Real - E.BlendStart >= HrotDpsMotion::BlendSeconds) E.BlendStart = -1;
	// U-86: getting in / out of a car - he faces the car's way for the clip, and is MIRRORED when the gateway's side is not the one the clip goes to
	// (the clip moves him to one side as authored - measured from the asset)
	E.bCarMirror = false;
	if (E.Person.ActionState == HrotDpsPeople::ActionRunning && E.Person.bActionOnVehicle && !E.Person.bInSeat && E.Person.ActionSide != 0
		&& (E.Person.Action == HrotDpsPeople::ActionEmbark || E.Person.Action == HrotDpsPeople::ActionDisembark))
		if (const FEnt* V = Ents.Find(E.Person.ActionTargetId); V && V->bHasState)
		{
			const FHrotDpsPose VP = PoseAt(*V, Real);
			// the gateway's side (never judged from where he is drawn) against the clips' own door side (measured from the assets)
			Pose.Q = VP.Q; E.bCarMirror = E.Person.ActionSide != HrotDpsPeople::CarClipDoorSide;
		}
	E.Shown = Pose;
	if (E.Board && PlaceBoarding(E)) return;   // U-89: through a door - his body where the boarding lab put it, in the vehicle's frame
	if (E.bRiding) return;   // U-18i: attached to its mount's seat — the mount carries it
	if (AActor* A = E.Actor.Get())
	{
		FHrotDpsPose Drawn = Pose;
		Drawn.Q = HrotDpsMotion::WithBank(Pose.Q, E.Bank);
		// U-49 (DD-046 ④): a man standing aboard rides on the vehicle's OWN drawn pose x his Local - one smoothing, he does not slide on a bobbing
		// deck. The vehicle's pose is computed here (not read from its actor: that carries its model's offsets); until it is known, EntityState.
		if (E.AboardVehicleId != 0)
			if (const FEnt* V = Ents.Find(E.AboardVehicleId); V && V->Actor.IsValid())
			{
				FHrotDpsPose VP = PoseAt(*V, Real);
				VP.Q = HrotDpsMotion::WithBank(VP.Q, V->Bank);
				Drawn.P = VP.P + VP.Q.RotateVector(E.AboardLocal);
				Drawn.Q = VP.Q * FQuat4d(FVector3d::UnitZ(), double(E.AboardYaw));
			}
		FTransform T = HrotDpsMotion::ToUnreal(Drawn, OriginCm);
		if (E.SwimPitch != 0.f)   // U-43: tilted head-up about his own right axis (a world rotation that lifts his heading by SwimPitch)
		{
			const float Yaw = T.GetRotation().Rotator().Yaw;
			T.SetRotation(FRotator(E.SwimPitch, Yaw, 0).Quaternion() * FRotator(0, Yaw, 0).Quaternion().Inverse() * T.GetRotation());
		}
		if (E.MeshYaw != 0) T.SetRotation(T.GetRotation() * FQuat(FVector::UpVector, FMath::DegreesToRadians(E.MeshYaw)));   // the model's own facing
		// U-104 (user 2027-01-02: police getting out "finishing their animation as standing, facing from the cruiser, then pausing for a short while, and
		// then suddenly turning very fast, almost like teleported, 180 degrees ... should be smooth, interpolated"): a person on foot is TURNED toward
		// HROT's heading at most MaxPersonTurnDegPerSec from where his body faces now (continuous from the exit clip) - a jump becomes a short turn,
		// which the turn clips step through (ApplyPerson measures the DRAWN turn)
		if (E.Domain == SimNetGateway_Protocol_DdsPlayer_DomainPerson && E.Person.CarryRole == 0 && E.AboardVehicleId == 0 && !E.bFirstPlace)
		{
			const double Dt = FMath::Clamp(Real - E.LastTurnPlaceReal, 0.0, 0.2);
			const double From = A->GetActorRotation().Yaw, Want = T.GetRotation().Rotator().Yaw;
			const double D = FMath::FindDeltaAngleDegrees(From, Want), Step = MaxPersonTurnDegPerSec * Dt;
			if (FMath::Abs(D) > Step && Dt > 0)
			{
				FRotator R = T.GetRotation().Rotator(); R.Yaw = From + FMath::Sign(D) * Step;
				T.SetRotation(R.Quaternion());
				if (LabState == 1 && Real - E.LastTurnLogReal > 0.1) { E.LastTurnLogReal = Real; UE_LOG(LogHrotDpsWorld, Display, TEXT("lab turn: %s drawn %.0f, HROT %.0f (%.0f to go)"), *E.Name, R.Yaw, Want, D - FMath::Sign(D) * Step); }
			}
		}
		E.bFirstPlace = false; E.LastTurnPlaceReal = Real;
		if (E.MeshZ != 0) T.AddToTranslation(FVector(0, 0, E.MeshZ));                                                          // and its origin
		if (E.CrossDrop != 0.f) T.AddToTranslation(FVector(0, 0, E.CrossDrop));   // U-42: a climb's body kept on HROT's ground (ApplyPerson measures it)
		if (!E.CrossShift.IsZero()) T.AddToTranslation(E.CrossShift);             // U-46: a trench climb-out drawn at the wall (ApplyPerson)
		// U-90 (user 2027-01-01: "carried-in-hands person oriented ok just way to far from the carrier"): the walking turn is about his ROOT, but the
		// Being Carried clip holds his body ~50 cm off it - turned, the body swung out of the arms. ⇒ turned about his PELVIS instead: the pelvis's
		// place in his actor (measured on his drawn bones, last frame) is put back where the unturned pose had it
		if (E.CarryTurnDeg != 0.f && E.Person.CarryRole == HrotDpsPeople::CarryRoleCarried)
			if (const UHrotPersonState* PS = A->FindComponentByClass<UHrotPersonState>())
				if (const USkeletalMeshComponent* Lead = PS->FindLeader())
				{
					const FName Pel = Lead->GetBoneIndex(TEXT("pelvis")) != INDEX_NONE ? FName(TEXT("pelvis")) : FName(TEXT("Hips"));
					if (Lead->GetBoneIndex(Pel) != INDEX_NONE)
					{
						FVector Local = A->GetActorTransform().InverseTransformPositionNoScale(Lead->GetBoneLocation(Pel));
						Local.Z = 0;
						const FQuat Unturned = T.GetRotation() * FQuat(FVector::UpVector, FMath::DegreesToRadians(-E.CarryTurnDeg));
						T.AddToTranslation(Unturned.RotateVector(Local) - T.GetRotation().RotateVector(Local));
					}
				}
		if (const float* Drop = RestDropCm.Find(E.TypeId)) T.AddToTranslation(T.GetRotation().RotateVector(FVector(0, 0, *Drop)));   // a CG body: its feet
		T.SetScale3D(A->GetActorScale3D());   // ⚠ measured (U-18e): the full transform reset a sized body (a grenade, the unknown-type box) to scale 1
		if (E.bHasPerson)   // U-86: a mirrored car clip - a negative scale across his OWN left-right axis (the actor's Y, or X when the model is turned 90 deg)
		{
			FVector Sc = T.GetScale3D().GetAbs();
			const bool bLatX = FMath::Abs(FMath::Abs(FRotator::NormalizeAxis(E.MeshYaw)) - 90.f) < 45.f;
			if (E.bCarMirror) (bLatX ? Sc.X : Sc.Y) *= -1.0;
			T.SetScale3D(Sc);
		}
		if (E.bGun) GunOnCarrier(E, T);   // U-19h (live: the technical's gun was hidden inside the pickup): on its carrier's roof line
		if (E.bRound && E.bRoundAlongFlight)   // U-97: an arrow / a bomb points along its flight (HROT's round carries no flight orientation); still, its last
		{
			const FVector3d V = E.Track.V;
			if (!E.bLying && V.SizeSquared() > 1.0)
			{
				const FVector Dir = HrotDpsMotion::ToUnreal(E.Shown.P + V.GetSafeNormal(), OriginCm) - HrotDpsMotion::ToUnreal(E.Shown.P, OriginCm);
				E.RoundQ = FRotationMatrix::MakeFromX(Dir).ToQuat(); E.bRoundQ = true;
			}
			if (E.bRoundQ) T.SetRotation(E.RoundQ);
		}
		if (HrotDpsMotion::NeedsPlace(A->GetActorTransform(), T)) { A->SetActorTransform(T); ++PlacedActors; }   // U-19h ⑱ B: a body standing still is not re-placed
		// a rocket's motor burns BurnSeconds from its launch (Hrot.Look RoundLook.BurnOf; 0 = no motor data: burning while it flies)
		if (AHrotMissile* M = Cast<AHrotMissile>(A))
			M->bMotor = !E.bLying && (E.BurnSeconds <= 0 || Clock.Now(Real) - E.LaunchedAt < E.BurnSeconds);
		if (E.bRound && !Cast<AHrotMissile>(A))
		{
			const FRoundLook* L = RoundLooks.Find(E.MunitionType);
			const bool bTracer = L && L->bTracer;
			if (A->IsHidden() != bTracer) A->SetActorHiddenInGame(bTracer);   // a tracer round is its streak, not a ball (HROT: "a tracer one is its streak")
			if (bTracer) DrawTracerRound(E, Clock.Now(Real));
		}
	}
}

void UHrotDpsWorld::DrawTracerRound(FEnt& E, double SimNow)
{
	// U-25 - HROT's RoundLook.TracerOf, ported: the last TracerSeconds of the round's flight, at most TracerMaxLength, never past its muzzle;
	// none when it lies or is still. Drawn with the MG streams' glowing dashes (UHrotShotRenderer::AddDash: at least TracerMinAngle wide).
	constexpr double TracerSeconds = 0.03, TracerMaxLength = 25.0;   // s, m (Hrot.Look/Effects/RoundLook.cs)
	if (E.bLying) return;
	UHrotShotRenderer* R = UHrotShotRenderer::Get(GetWorld());
	if (!R) return;
	const FVector3d V = E.Track.V + E.Track.A * FMath::Clamp(SimNow - E.Track.T, 0.0, 1.0);
	const double Speed = V.Size();
	if (Speed <= 0.1) return;
	const double Length = FMath::Min3(Speed * TracerSeconds, TracerMaxLength, FVector3d::Dist(E.Shown.P, E.Muzzle));
	if (Length <= 0.01) return;
	const FVector Head = HrotDpsMotion::ToUnreal(E.Shown.P, OriginCm);
	const FVector Tail = HrotDpsMotion::ToUnreal(E.Shown.P - V / Speed * Length, OriginCm);
	R->AddDash(Tail, Head, 1.f);
	++TracersThisFrame;
	if (!E.bStreaked)
	{
		E.bStreaked = true; ++TracerRoundsSeen; Count(TEXT("tracer streak"));
		if (TracerRoundsSeen <= 10) UE_LOG(LogHrotDpsWorld, Display, TEXT("tracer round %s (shooter's munition %lld): %.0f m/s, streak %.1f m, %.0f m from its muzzle"),
			*E.Name, (long long)E.MunitionType, Speed, Length, FVector3d::Dist(E.Shown.P, E.Muzzle));
	}
}

// U-19h ⑱: the client's frame by part in Unreal's CSV profiler (-csvCaptureFrames / csvprofile start): HrotDps/<part> ms, HrotDps/PlacedActors
CSV_DEFINE_CATEGORY(HrotDps, true);

void UHrotDpsWorld::Tick(float)
{
	CSV_SCOPED_TIMING_STAT(HrotDps, WorldTick);
	const double R = RealNow();
	if (LabState >= 0) LabTick(R);   // U-91: the person lab's scripted people (-HrotIgLab), before they are placed and posed
	if (!PendingLevel.IsEmpty())   // U-18r: the level of the station's terrain (opened here, never inside a DDS handler)
	{
		UE_LOG(LogHrotDpsWorld, Display, TEXT("DPS world: opening %s for the station's terrain"), *PendingLevel);
		UGameplayStatics::OpenLevel(this, FName(*PendingLevel), true, TEXT("game=/Script/HrotDps.HrotDpsGameMode"));
		PendingLevel.Reset();
	}
	{ CSV_SCOPED_TIMING_STAT(HrotDps, Clock); TickClock(R); }   // U-18p: the probe's echoes, ClientWorld
	PersonSpawnsThisFrame = 0;   // CE-12006: the people that waited for a frame's budget
	if (UHrotSoundscape* Sc = UHrotSoundscape::Get(this)) Sc->PanicAmount = FMath::Clamp(PanicNear / 6.f, 0.f, 1.f);   // U-80: last frame's count
	PanicNear = 0;
	if (DeferredSpawns.Num())
	{
		TArray<int32> Waiting = DeferredSpawns.Array(); DeferredSpawns.Reset();
		for (int32 Id : Waiting) if (FEnt* E = Ents.Find(Id)) if (!E->Actor.IsValid()) SpawnIfReady(Id, *E);
	}
	if (BuildingDamage || !ShownTerrain.IsEmpty()) { CSV_SCOPED_TIMING_STAT(HrotDps, Buildings); Buildings()->Tick(GetWorld(), ShownTerrain, SimNow()); }   // U-20; DD-041 draws the doors at once
	if (GroundChange) { CSV_SCOPED_TIMING_STAT(HrotDps, Ground); GroundChange->Tick(GetWorld(), OriginCm); }   // U-21
	if (PartsChangedAt >= 0.0 && R - PartsChangedAt > 0.5) TickParts(R);   // U-30 live: once the parts stop arriving
	TickLayouts();   // U-49
	TickDescent(R);  // U-49
	TickDisplaySmoke(R);   // CE-11136
	if (FelledTrees) { CSV_SCOPED_TIMING_STAT(HrotDps, Trees); FelledTrees->Tick(GetWorld(), OriginCm, SimNow(), [this](const FVector& U) { return GroundChangeCmAt(U); }); }   // CE-11110
	if (Weather.Num() && R >= NextWeatherAt) { NextWeatherAt = R + 1.0; ApplyWeather(); }   // U-19d: the camera moves between regions
	{   // U-19c: a burst whose rounds stopped is faded out (after the same delay as its start)
		TArray<int32> Cuts; Bursts.PollCuts(R, Cuts);
		if (Cuts.Num()) if (UHrotShotRenderer* SR = UHrotShotRenderer::Get(GetWorld())) for (int32 H : Cuts) { SR->FadeHeld(H, 0.06f); Count(TEXT("burst cut")); }
	}
	const double Prev = Placed;
	Placed = Clock.Now(R);
	PlacedReal = R;
	PlacedActors = 0;
	TracersThisFrame = 0;
	{ CSV_SCOPED_TIMING_STAT(HrotDps, Place); for (TPair<int32, FEnt>& It : Ents) if (It.Value.bHasState) Place(It.Value, R); }
	CSV_CUSTOM_STAT(HrotDps, PlacedActors, PlacedActors, ECsvCustomStatOp::Set);
	CSV_CUSTOM_STAT(HrotDps, Entities, Ents.Num(), ECsvCustomStatOp::Set);
	const double Dt = FMath::Clamp(Placed - Prev, 0.0, 0.5);
	{ CSV_SCOPED_TIMING_STAT(HrotDps, RidingCrews); for (TPair<int32, FEnt>& It : Ents) if (It.Value.bHasPerson && It.Value.Actor.IsValid()) UpdateRiding(It.Value);
	UpdateCrews(); }
	{ CSV_SCOPED_TIMING_STAT(HrotDps, ApplyPerson); for (TPair<int32, FEnt>& It : Ents) if (It.Value.bHasPerson && It.Value.Actor.IsValid()) ApplyPerson(It.Value, Placed, Dt); }   // after every pose: an aim reads its target's
	for (TPair<int32, FEnt>& It : Ents)
	{
		FEnt& E = It.Value;
		if (!E.Actor.IsValid()) continue;
		if (E.bAnimal) ApplyAnimal(E, Placed);
		ApplyFlight(E, float(Dt));
		if (E.bJet || E.JetComp.IsValid() || E.bPersonBurning != E.bShownBurning || (!E.bFlamerLook && E.bHasPerson && !E.bFlamerChecked)) { ApplyFlame(E); E.bFlamerChecked = true; }
	}
	{ CSV_SCOPED_TIMING_STAT(HrotDps, StreamsSpots); DrawStreams(Placed); TickLiquids(); TickSpots(Placed); TickWallMarks(Placed); TickHouseFires(Placed); TickClouds(Placed, float(Dt)); TickWaves(Placed); TickWakes(Placed, float(Dt)); TickOpenings(Placed); TickNight(); }
	TickFlyOuts(R);
	{ CSV_SCOPED_TIMING_STAT(HrotDps, Movers); TickMovers(R); }
	{ CSV_SCOPED_TIMING_STAT(HrotDps, Gizmos); SendGizmoView(R);   // U-18z
	DrawGizmos(); }     // (its texts are drawn by TickCards, so first)
	{ CSV_SCOPED_TIMING_STAT(HrotDps, Cards); TickCards(); }   // U-18y: after every pose (a card hangs above the drawn body)
}

// ── read back ──

double UHrotDpsWorld::SimNow() const { return Clock.Now(RealNow()); }

TArray<int32> UHrotDpsWorld::EntityIds() const { TArray<int32> Ids; Ents.GetKeys(Ids); Ids.Sort(); return Ids; }

bool UHrotDpsWorld::ThermalFacts(int32 EntityId, int64& OutType, FVector3d& OutVelocity, bool& bOutBurning) const
{
	const FEnt* E = Ents.Find(EntityId);
	if (!E || !E->bHasEntity) return false;
	OutType = E->TypeId; OutVelocity = E->bHasState ? FVector3d(E->Track.V) : FVector3d::ZeroVector; bOutBurning = E->bBurning;
	return true;
}

bool UHrotDpsWorld::BodyBox(int32 EntityId, FBox& Out, bool& bOutMan) const
{
	const FEnt* E = Ents.Find(EntityId);
	bOutMan = false;
	if (!E) return false;
	if (const AActor* A = E->Actor.Get())
	{
		if (A->IsHidden()) return false;
		bOutMan = E->bHasPerson || E->Domain == SimNetGateway_Protocol_DdsPlayer_DomainPerson;
		// the body's OWN mesh components - never the whole actor's bounds (they take in effects, the parts' sockets, anything attached) and never a held rifle
		FBox Box(ForceInit);
		if (bOutMan) { TArray<USkeletalMeshComponent*> Sk; A->GetComponents(Sk); for (const USkeletalMeshComponent* M : Sk) if (M->IsVisible() && M->IsRegistered()) Box += M->Bounds.GetBox(); }
		else { TArray<UMeshComponent*> Ms; A->GetComponents(Ms); for (const UMeshComponent* M : Ms) if (M->IsVisible() && M->IsRegistered()) Box += M->Bounds.GetBox(); }
		// a man's skeletal bounds are those of its LAST RENDER and, live, were stale / elsewhere (2026-11-22: no soldier was a pick candidate, the
		// nearest candidate 200-370 px from clicks on soldiers); trust them only near where the man IS, else a standing man's box at his feet
		if (bOutMan)
		{
			FVector Feet = A->GetActorLocation();
			if (const USkeletalMeshComponent* Sk0 = A->FindComponentByClass<USkeletalMeshComponent>()) Feet = Sk0->GetComponentLocation();
			if (!Box.IsValid || FVector::Dist2D(Box.GetCenter(), Feet) > 300.0 || Box.GetSize().Z > 400.0)
				Box = FBox(Feet + FVector(-40, -40, 0), Feet + FVector(40, 40, 180));
		}
		if (!Box.IsValid) { FVector C, Ext; A->GetActorBounds(true, C, Ext); Box = FBox(C - Ext, C + Ext); }
		Out = Box;
		return true;
	}
	// a body-less UNIT (its card is drawn there) only: the ~500 undrawn entities (doors, groups, the terrain's buildings - Domain Other, measured live
	// U-18g) also have a state, and offered to the pick they took every click near a soldier (live 2026-11-22: "clicking on the soldier did nothing")
	if (E->bIsUnit && E->bHasState) { const FVector P = HrotDpsMotion::ToUnreal(E->Shown, OriginCm).GetLocation() + FVector(0, 0, 160); Out = FBox(P - FVector(40), P + FVector(40)); return true; }
	return false;
}

AActor* UHrotDpsWorld::AttachTestPart(int32 EntityId, float UpM)
{
	AActor* Host = ActorOf(EntityId);
	UStaticMesh* Cube = LoadObject<UStaticMesh>(nullptr, TEXT("/Engine/BasicShapes/Cube.Cube"));
	if (!Host || !Cube) return nullptr;
	FActorSpawnParameters P; P.ObjectFlags |= RF_Transient;
	AStaticMeshActor* Part = GetWorld()->SpawnActor<AStaticMeshActor>(AStaticMeshActor::StaticClass(), Host->GetActorLocation() + FVector(0, 0, UpM * 100.f), FRotator::ZeroRotator, P);
	if (!Part) return nullptr;
	Part->SetMobility(EComponentMobility::Movable);
	Part->GetStaticMeshComponent()->SetStaticMesh(Cube);
	Part->SetActorScale3D(FVector(0.5f));
	Part->AttachToActor(Host, FAttachmentTransformRules::KeepWorldTransform);
	return Part;
}

FString UHrotDpsWorld::BodyBoxText(int32 EntityId) const
{
	FBox B; bool bMan;
	if (!BodyBox(EntityId, B, bMan)) return FString();
	return FString::Printf(TEXT("%.1f %.1f %.1f %.1f %.1f %.1f"), B.Min.X / 100, B.Min.Y / 100, B.Min.Z / 100, B.Max.X / 100, B.Max.Y / 100, B.Max.Z / 100);
}

bool UHrotDpsWorld::CentreOf(int32 EntityId, FVector& Out) const
{
	FBox B; bool bMan;
	if (!BodyBox(EntityId, B, bMan)) return false;
	Out = B.GetCenter();
	return true;
}

AActor* UHrotDpsWorld::ActorOf(int32 EntityId) const { const FEnt* E = Ents.Find(EntityId); return E ? E->Actor.Get() : nullptr; }

FVector UHrotDpsWorld::ShownPosition(int32 EntityId) const { const FEnt* E = Ents.Find(EntityId); return E ? FVector(E->Shown.P) : FVector::ZeroVector; }

FString UHrotDpsWorld::Describe(int32 EntityId) const
{
	const FEnt* E = Ents.Find(EntityId);
	if (!E) return TEXT("unknown");
	return FString::Printf(TEXT("'%s' %s type %lld dis %s -> %s, damage %u, track t %.3f"), *E->Name, DomainName(E->Domain), E->TypeId,
		*E->Dis, E->DrawnAs.IsEmpty() ? TEXT("(waiting)") : *E->DrawnAs, E->Damage, E->Track.T);
}

// ── U-18h: animals, flame, traffic ──

namespace
{
	FVector ToUe(const FVector3d& P, const FVector& OriginCm) { return FVector(P.X, -P.Y, P.Z) * 100.0 + OriginCm; }
	/** the body's heading in the contract's frame (radians, 0 = +x, counter-clockwise) */
	double HeadingOf(const FQuat4d& Q) { const FVector3d F = Q.RotateVector(FVector3d(1, 0, 0)); return FMath::Atan2(F.Y, F.X); }
}

void UHrotDpsWorld::DefaultLife()
{
	// stand-ins from the Animal Variety Pack (U-17e kinds) until real bodies exist: the nearest body by build, sized to the family
	if (AnimalKinds.Num() == 0)
	{
		auto K = [this](const TCHAR* Family, const TCHAR* Kind, float Scale)
		{
			AnimalKinds.Add(Family, TSoftObjectPtr<UHrotAnimalKind>(FSoftObjectPath(FString::Printf(TEXT("/Game/Hrot/Animals/%s.%s"), Kind, Kind))));
			AnimalScales.FindOrAdd(Family, Scale);
		};
		K(TEXT("Cattle"), TEXT("DA_Animal_Buffalo"), 1.f);  // U-50: the stylized buffalo (AnimalMesh 3D, CC-BY-NC) - user 2026-12-23: "use the buffalo in place of the cow" (DA_Animal_Cow, the dairy cow, has no walk; back when a walking cow is found)
		K(TEXT("Horse"), TEXT("DA_Animal_Horse"), 1.f);   // U-50: a horse (MAXDESIGN-3D, CC-BY) at real size (was the stag)
		K(TEXT("Sheep"), TEXT("DA_Animal_Doe"), 0.7f);
		K(TEXT("Goat"), TEXT("DA_Animal_Doe"), 0.65f);
		K(TEXT("Pig"), TEXT("DA_Animal_Pig"), 1.f);
		K(TEXT("Dog"), TEXT("DA_Animal_Dog"), 1.f);       // U-50: a dog (MAXDESIGN-3D, CC-BY) at real size (was the wolf)
		K(TEXT("Cat"), TEXT("DA_Animal_Fox"), 0.6f);
		K(TEXT("Rabbit"), TEXT("DA_Animal_Fox"), 0.4f);
		K(TEXT("Bird"), TEXT("DA_Animal_Crow"), 1.5f);
		K(TEXT("Poultry"), TEXT("DA_Animal_Chicken"), 1.f);   // U-50: a chicken (AnimalMesh 3D, CC-BY-NC - the IG is an internal demonstrator, user 2026-12-23) at real size: walk, pecking, sitting (was the crow)
	}
	auto Kit = [](const TCHAR* Name) { return TSoftObjectPtr<UHrotVehicleKit>(FSoftObjectPath(FString::Printf(TEXT("/Game/Hrot/Vehicles/%s.%s"), Name, Name))); };
	// U-18k — HROT's military vehicle types on the French pack (user: "use them, replace stand-ins"), by DIS prefix; a job's own entry
	// wins. Green = HROT's own side's look; the desert Leclerc stands for the opposing tank (the T-72) so the two sides differ.
	auto AddDis = [this, &Kit](const TCHAR* Dis, const TCHAR* Name) { if (!KitsByDis.Contains(Dis)) KitsByDis.Add(Dis, Kit(Name)); };
	AddDis(TEXT("1.1.225.1"), TEXT("DA_Tank_M1"));            // M1 Abrams, M67 flame tank: the M1 Abrams (Sketchfab, CC-BY - U-50; was the green Leclerc)
	AddDis(TEXT("1.1.222.1"), TEXT("DA_Tank_T72"));           // T-72: the T-72M1 (Sketchfab, DustyMojito, CC-BY - U-50; was the Leclerc)
	AddDis(TEXT("1.1.225.2"), TEXT("DA_FR_VBCI_Green"));      // M2 Bradley IFV (was a box)
	// HMMWV (was the armoured truck). live 2026-12-11: drawn with TWO guns - the VBL body's own roof MG and HROT's ring weapon (its own entity, drawn by
	// GunOnCarrier) - so the HMMWV kit is the VBL with that MG cut away (SM_FR_vbl_Body_NoMg: hrot_mesh_cut.py, the SM_HrotRoofMg box inverted)
	// U-87i (user 2026-12-31: "hrot's hmmwv now shown as french VBL, let's use correct humvee"): the M1151 (42manako, CC-BY-NC; the LRAS3 left out),
	// its four doors hinged, its seats in HROT's HmmwvSeats order (0-2 passengers, 3 the ring gunner, 4 the station, 5 the driver, 6 a commander)
	AddDis(TEXT("1.1.225.6"), TEXT("NC/DA_Car_HMMWV"));
	AddDis(TEXT("1.1.225.6.1.34.200"), TEXT("DA_FR_Serval_Green"));  // HMMWV drone jammer (CE-6557: M1165 + extra 200; was 1.1.225.6.9)
	AddDis(TEXT("1.1.222"), TEXT("DA_BTR60"));                // any other Russian ground vehicle
	// CE-13073 — HROT's COMBAT ROBOTS (NOTE_Backend_To_Ui_UnrealIg_Robots_Built, R-4421): the gun robot 1.1.0.50.200 (TKB 129) and the kamikaze robot 1.1.0.50.201
	// (TKB 130) share one body - the Fab "Military Robotic Rover" (tracked) at HROT's 1.5 x 1.0 x 0.8 m (scripts/unreal/hrot_ugv_kit.py). The gun robot's MG is its
	// own entity (TKB 627) drawn on the roof by GunOnCarrier; the kamikaze's charge is not drawn (HROT: a concealed cargo station) until it bursts
	AddDis(*FString::Printf(TEXT("1.1.0.%d"), HrotDisCodes::LandCategory::Unmanned), TEXT("DA_Ugv_Rover"));
	// U-19h 20: HROT's AIRCRAFT (NedTkbCatalog) on the pack's air kits - the pack has no exact model for most, so a stand-in each:
	AddDis(TEXT("1.2.225.20"), TEXT("DA_Air_AH64"));          // AH-64D Apache (Muhamad Mirza Arrafi, CC-BY - U-50; its rotors turn; was the broken pack Apache)
	AddDis(TEXT("1.2.225.2"), TEXT("DA_Air_F16D"));           // A-10: no A-10 model - the F-16D (U-50), the closest US jet
	AddDis(TEXT("1.2.225.1"), TEXT("DA_Air_F16D"));           // F-16: the F-16D Block 60 (Muhamad Mirza Arrafi, CC-BY - U-50; was the broken pack F-16)
	AddDis(TEXT("1.2.222.1"), TEXT("DA_Air_F22"));            // MiG-29: the twin-tail stand-in - live 2026-12-22 (user: "one of the jet aircraft is missing its left wing"):
	                                                          // it was the Typhoon, which U-17e had measured BROKEN in the vendor FBX (a one-sided wing, its stores in the air)
	AddDis(TEXT("1.2.225.4"), TEXT("DA_Air_AC130"));          // C-130
	AddDis(TEXT("1.2.225.21"), TEXT("DA_Air_UH60b"));          // UH-60 (all three variants): the UH-60 (Hurricane, CC-BY - U-50): riders in its open doors, door guns; was the OH-1 stand-in
	// HROT's DRAGON (TKB 411, NOTE_Ui_To_UnrealIg_Dragon_And_Flame_Helicopter §1: key the look on its DIS class) - our dragon kit (U-17i: wings cut
	// out and beating, riders' seats, the mouth's flamethrower). The flame helicopter (412, 1.2.225.20.0.1) is the Apache's kit by its prefix.
	AddDis(*FString::Printf(TEXT("1.2.0.%d.%d"), HrotDisCodes::AirCategory::AttackHelicopter, HrotDisCodes::Hrot::DragonSub), TEXT("DA_Dragon"));   // CE-6557: 20.199 (was 20.99)          // UH-60: no Black Hawk - the OH-1 with doors cut, seats, door guns (CE-12008, hrot_heli_kit.py)
	// U-19h 21: HROT's TECHNICALS and pickup (TKB 104 HMG, 105 ATGM, 106 bare pickup, 108 DShK, 109 minigun, 110 ZU-23-2; NedTkbCatalog Pickup(): 5.3 x 1.9 m, drives like a car) were
	// a grey box. The city pack's truck (DA_City_vehicle04_Truck, 5.6 m, a cab and a bed) is the closest open-bed vehicle we have; their weapon is its own entity on the roof / bed.
	// U-54 (2026-12-25): the pickup technical (Sketchfab, Mateusz Wolinski, Standard licence): 5.3 x 1.9 m like HROT's, its pintle post's top 1.88 m up -
	// HROT's station (1.6 + the weapon's 0.3 pivot) - so the gun entity stands on the drawn post; seats in HROT's order (driver, gunner, the station)
	for (const int64 Type : { 104, 105, 106, 108, 109, 110 }) if (!KitsByType.Contains(Type)) KitsByType.Add(Type, Kit(TEXT("DA_Pickup_Technical")));
	// U-54: the GROUND weapon systems as their own models (were a 5 x 2.5 x 2 m box: a mortar's DIS class 10 and a towed gun's 5 are not the
	// fixed-gun 42 the weapon-system drawing keys on). Barrels laid level in the kit, so HROT's elevation (GunPitch) is the drawn one; their gunner /
	// loader seats in HROT's order (NOTE_UnrealIg_To_Backend_Crew_Served_Weapons). 609 M224, 610 the M224 scaled to an 81 mm tube, 611 M120,
	// 612 the 152 mm M-10 as the 105 mm's stand-in
	auto Weapon = [](const TCHAR* Name) { return TSoftObjectPtr<UHrotVehicleKit>(FSoftObjectPath(FString::Printf(TEXT("/Game/Hrot/Weapons/%s.%s"), Name, Name))); };
	{
		const TPair<int64, const TCHAR*> Ground[] = { { 609, TEXT("DA_Ws_MortarM224") }, { 610, TEXT("DA_Ws_MortarM252") }, { 611, TEXT("DA_Ws_MortarM120") },
			{ 612, TEXT("DA_Ws_HowitzerM10") },
			// acro CE-19040 (NOTE_Acro_To_UnrealIg_Lsv_And_Crew_Weapons_Types): 630 the 88 mm Flak 18/36, 631 the 152 mm M-10 as its own type
			{ 630, TEXT("DA_Ws_Flak88") }, { 631, TEXT("DA_Ws_HowitzerM10") } };
		// user, usv-harbour-attack (2026-12-26): 600 the M2 on its tripod and 615 the ZU-23-2 on its carriage, when they STAND ON THEIR OWN
		const TPair<int64, const TCHAR*> Standing[] = { { 600, TEXT("DA_Ws_HmgM2Tripod") }, { 615, TEXT("DA_Ws_Zu23") } };
		for (const TPair<int64, const TCHAR*>& T : Standing) if (!StandingKitsByType.Contains(T.Key)) StandingKitsByType.Add(T.Key, Weapon(T.Value));
		for (const TPair<int64, const TCHAR*>& T : Ground) if (!KitsByType.Contains(T.Key)) KitsByType.Add(T.Key, Weapon(T.Value));
	}
	// acro CE-19040: 163 the Damen LSV (a boat kit: its frame on the water line), 164 ZSU-23-4, 165 Fennek, 166 the police Defender, 426 F/A-18C
	if (!KitsByType.Contains(146)) KitsByType.Add(146, TSoftObjectPtr<UHrotVehicleKit>(FSoftObjectPath(TEXT("/Game/Hrot/Vehicles/Boats/DA_Usv_SeaBaby.DA_Usv_SeaBaby"))));   // 146 the Sea Baby
	if (!KitsByType.Contains(163)) KitsByType.Add(163, TSoftObjectPtr<UHrotVehicleKit>(FSoftObjectPath(TEXT("/Game/Hrot/Vehicles/Boats/DA_Ship_DamenLSV.DA_Ship_DamenLSV"))));
	{
		const TPair<int64, const TCHAR*> Nc[] = { { 164, TEXT("NC/DA_Spaag_ZSU234") }, { 165, TEXT("NC/DA_Recon_Fennek") }, { 166, TEXT("NC/DA_Car_DefenderPolice") },
			{ 426, TEXT("NC/DA_Air_FA18C") },
			// the crewless boats (CE-13187 / acro CE-19027): 144 Magura V5 (explosive), 145 V3, 161 the V5 drone carrier (the same kit: its bay hatch is opening 1), 162 V7
			{ 144, TEXT("NC/DA_Usv_MaguraV5") }, { 145, TEXT("NC/DA_Usv_MaguraV3") }, { 161, TEXT("NC/DA_Usv_MaguraV5") }, { 162, TEXT("NC/DA_Usv_MaguraV7") } };
		for (const TPair<int64, const TCHAR*>& T : Nc)
			if (!KitsByType.Contains(T.Key))
			{
				const FString Path(T.Value);
				KitsByType.Add(T.Key, TSoftObjectPtr<UHrotVehicleKit>(FSoftObjectPath(FString::Printf(TEXT("/Game/Hrot/Vehicles/%s.%s"), T.Value, *Path.Mid(3)))));   // "NC/X" -> X
			}
	}
	// HROT's MOTORCYCLE (TKB 115, NedTkbCatalog: seat 0 the driver, seat 1 the pillion - both astride and exposed - and a stowed cargo station):
	// our motorcycle kit (U-17j), its seats in the same order (driver, passenger) with the riding clip
	if (!KitsByType.Contains(115)) KitsByType.Add(115, Kit(TEXT("DA_Motorcycle")));
	if (!KitsByType.Contains(1053)) KitsByType.Add(1053, Kit(TEXT("DA_Truck_Box")));
	// U-95 (user 2027-01-01: "every car be able to open the doors and play the animation for get in, get out"): each traffic TYPE its City Sample
	// kits of ONE boarding class, picked per car by its id (HROT's seats and doors are the type's) - ⛔ no longer any of the four cars: a "sedan" drawn
	// as the two-door coupe had no rear doors for HROT's rear seats. The coupe (c06) stays for SUMO cars with no type
	if (KitChoicesByType.Num() == 0)
	{
		auto Choice = [&](int64 Type, std::initializer_list<const TCHAR*> Kits) { auto& A = KitChoicesByType.Add(Type); for (const TCHAR* N : Kits) A.Add(Kit(N)); };
		Choice(1002, { TEXT("DA_City_vehicle03_Car"), TEXT("DA_City_vehicle02_Car") });   // CivilianCar (a sedan, the cruiser's numbers)
		Choice(1054, { TEXT("DA_City_vehicle03_Car") });                                   // Sedan
		Choice(1055, { TEXT("DA_City_vehicle02_Car") });                                   // Estate
		Choice(1050, { TEXT("DA_City_vehicle02_Car") });                                   // Hatchback (5 doors)
		Choice(1056, { TEXT("DA_City_vehicle05_Car"), TEXT("DA_City_vehicle04_Truck") });  // Suv: the SUV, the crew-cab pickup
		Choice(1051, { TEXT("DA_City_vehicle01_Van") });                                   // DeliveryVan
	}   // U-50: the box truck (ROY, CC-BY), its rear doors hinged (was the minivan or the pickup)
	// U-22 — HROT's BULLDOZER (TKB 112, NedTkbCatalog DefineBulldozer: a D9-class dozer, 8.0 x 4.3 x 4.0 m, no weapon) was a grey box. The user's JCB
	// backhoe loader (scripts/unreal/hrot_jcb_materials.py), scaled to 8 m (8.0 x 3.9 x 3.45 m), weathered yellow; the Fab "Clarkair" was measured
	// unusable (a photoscanned WWII wreck lying on its side)
	if (!KitsByType.Contains(112)) KitsByType.Add(112, Kit(TEXT("DA_Dozer_JCB")));
	// U-50 (2026-12-27, user: "fire truck model, pls tell hrot"): HROT's FIRE ENGINE (TKB 170, CE-3902: a 9.5 m pumper, four passengers then the driver, a roof
	// monitor on turret 0) - the Ural AC-40 fire tanker ("Ural AC40 PM102b (43202) / interior", Basic Hsu, CC-BY), 7.3 m, its double cab's seats in HROT's
	// order (NOTE_UnrealIg_To_Backend_Fire_Truck). ⚠ the model draws no monitor: HROT's water stream leaves its turret pivot over the cab
	if (!KitsByType.Contains(170)) KitsByType.Add(170, Kit(TEXT("DA_Truck_FireUral")));
	// U-62 (2026-12-27, user: "we need firefighter character"): HROT's FIREFIGHTER (TKB 1117, CE-3902) - "Character (Type Fire Fighter)" (LokitoBlu, CC-BY), rigged
	// on Mixamo, our clips retargeted onto it (Anims_Firefighter); a civilian by DIS, so routed by TYPE before the crowd bodies
	if (!PersonKitsByType.Contains(1117)) PersonKitsByType.Add(1117, TSoftObjectPtr<UHrotPersonKit>(FSoftObjectPath(TEXT("/Game/Hrot/People/DA_Person_Firefighter.DA_Person_Firefighter"))));
	// U-90 (user 2027-01-01, lc-showcase-square: "medics do not look like medics but like ordinary civilians"): HROT's PARAMEDIC (TKB 1118, CE-3924 -
	// asked for in NOTE_UnrealIg_To_Backend_City_Models ②D) was never routed here, so a paramedic fell to the crowd bodies - the Doctor body
	if (!PersonKitsByType.Contains(1118)) PersonKitsByType.Add(1118, TSoftObjectPtr<UHrotPersonKit>(FSoftObjectPath(TEXT("/Game/Hrot/People/DA_Person_Doctor.DA_Person_Doctor"))));
	// U-68 (2026-12-29, user: "few more soldier variation characters"): HROT's SECURITY police (TKB 1201 shield, 1202 baton, 1203 less-lethal launcher,
	// CE-2239) - "Swat" (doctortex, CC-BY), Mixamo-rigged in its file. The other new bodies (UkrSoldier, RusSoldier, Marine, Sailor, SoldierB, Doctor)
	// have kits but no HROT type to route them by yet (NOTE_UnrealIg_To_Backend_City_Models)
	for (const int64 T : { 1201, 1202, 1203 })
		if (!PersonKitsByType.Contains(T)) PersonKitsByType.Add(T, TSoftObjectPtr<UHrotPersonKit>(FSoftObjectPath(TEXT("/Game/Hrot/People/DA_Person_Swat.DA_Person_Swat"))));
	// U-39 — HROT's BOATS (CE-13094, NOTE_Backend_To_UnrealIg_Boat_Types): 124 Swift (PCF), 125 CB90, 126 landing craft (LCM, its ramp = opening 0),
	// 127 speedboat - the kits' frame is HROT's (mid-length, mid-beam, the water line); seats in HROT's order
	auto Boat = [](const TCHAR* Name) { return TSoftObjectPtr<UHrotVehicleKit>(FSoftObjectPath(FString::Printf(TEXT("/Game/Hrot/Vehicles/Boats/%s.%s"), Name, Name))); };
	if (!KitsByType.Contains(124)) KitsByType.Add(124, Boat(TEXT("DA_Boat_Swift")));
	if (!KitsByType.Contains(125)) KitsByType.Add(125, Boat(TEXT("DA_Boat_CB90")));
	if (!KitsByType.Contains(126)) KitsByType.Add(126, Boat(TEXT("DA_Boat_LandingCraft")));
	if (!KitsByType.Contains(127)) KitsByType.Add(127, Boat(TEXT("DA_Boat_Speed")));
	// U-50 (CE-13119): HROT's ASSAULT RHIB (131) - the US Navy 7 m RHIB ("navy Boat v2", PVE-visp, CC-BY), 7.9 x 2.7 m; its seats in HROT's order (coxswain,
	// bow gunner, the MG station, nine troops on the tubes - scripts/unreal/hrot_small_boat_jobs.py); HROT's MG entity is drawn at the station
	if (!KitsByType.Contains(131)) KitsByType.Add(131, Boat(TEXT("DA_Boat_RHIB7")));
	// U-50 (CE-13178, NOTE_Coordinator_To_UnrealIg_Map_The_New_Types): the small boats got HROT types - 140 rescue inflatable, 141 CRRC, 142 fast RIB -
	// their seats in the order of NOTE_UnrealIg_To_Backend_Small_Boats; and the carrier (139, CE-3818), its flight deck a moving building HROT walks on
	if (!KitsByType.Contains(140)) KitsByType.Add(140, Boat(TEXT("DA_Boat_Inflatable")));
	if (!KitsByType.Contains(141)) KitsByType.Add(141, Boat(TEXT("DA_Boat_AssaultBoat")));
	if (!KitsByType.Contains(142)) KitsByType.Add(142, Boat(TEXT("DA_Boat_Zodiac")));
	if (!KitsByType.Contains(139)) KitsByType.Add(139, Boat(TEXT("DA_Ship_CVN65")));
	// U-52 (CE-5121, TkbEntityTypes Ship_CarFerryLct / Ship_CruiseFerry / Ship_Cutter): the two ferries and the cutter - live 2026-12-26 (user, os-carrier-sails:
	// "Cinderella is rendered as gray block"): the kits were built and never routed, HROT's types came later
	if (!KitsByType.Contains(158)) KitsByType.Add(158, Boat(TEXT("DA_Ship_FerryLCT")));
	if (!KitsByType.Contains(159)) KitsByType.Add(159, Boat(TEXT("DA_Ship_FerryCinderella")));
	if (!KitsByType.Contains(160)) KitsByType.Add(160, Boat(TEXT("DA_Ship_Cutter")));
	// CE-19010 (aero, TkbEntityTypes.Sub_Type209 = 167, DESIGN_Undersea_Warfare §10): the Type 209 submarine - HROT's frame is the kit's, the origin on the hull AXIS
	// (2.54 m under the water line surfaced; dived, z is the axis' depth) - so no offset. Live 2026-12-26 (user: "Aero lane already registered submarine type 209")
	if (!KitsByType.Contains(167)) KitsByType.Add(167, Boat(TEXT("DA_Sub_Type209")));
	// U-50 (CE-3816, NOTE_Backend_To_UnrealIg_New_Vehicle_Types): the ten new models by TKB id, so a DIS change on HROT's side never re-routes one
	// (by DIS they fell to the F-16D, the AH-64 and the T-72). Kits keep the model's own size (HROT's body box is for hits only)
	{
		const TPair<int64, const TCHAR*> Ten[] = {
			{ 133, TEXT("DA_Tank_Leopard2") }, { 134, TEXT("DA_Tank_T62") }, { 135, TEXT("DA_IFV_Jaguar") },
			{ 136, TEXT("DA_SAM_PatriotLauncher") }, { 137, TEXT("DA_SAM_PatriotTruck") }, { 138, TEXT("DA_Truck_TrmRadar") },
			{ 415, TEXT("DA_Air_CH47") }, { 416, TEXT("DA_Air_MH6") }, { 417, TEXT("DA_Air_RAH66") }, { 418, TEXT("DA_Air_Cessna172") }, { 419, TEXT("DA_Air_MB339") } };   // 419: the MB-339 PAN (acro lane, CE-11136)
		for (const TPair<int64, const TCHAR*>& T : Ten) if (!KitsByType.Contains(T.Key)) KitsByType.Add(T.Key, Kit(T.Value));
	}
	// U-71 (2026-12-30, user going over the scenarios: "jet ski - not rendered", "nv-tanker … tanker not shown", "uc-convoy-hit … the apc shows a gray block",
	// "sc-garage-shelled … Shell Gun … gray block", "nv-deck-cover … no ship"): HROT gave our kits their TKB ids (CE-13187, CE-3899, CE-3908, CE-13296, CE-3924)
	// and the routing was never added - the kits were built, the types fell to a box. ⭐ The ones with no model of their own take the nearest kit (a stand-in).
	{
		const TPair<int64, const TCHAR*> Routed[] = {
			{ 147, TEXT("Boats/DA_Ship_FFG7") }, { 148, TEXT("Boats/DA_Ship_Type054A") },
			{ 149, TEXT("DA_IFV_Puma") }, { 150, TEXT("DA_Tank_T72B3") }, { 151, TEXT("DA_Truck_EQ240") }, { 152, TEXT("DA_Truck_HEMTT") },
			{ 153, TEXT("DA_Car_Tigr") }, { 154, TEXT("DA_MRAP_MATV") },
			{ 168, TEXT("Boats/DA_Boat_JetSki") }, { 169, TEXT("Boats/DA_Boat_JetSki2") },
			{ 171, TEXT("Boats/DA_Ship_SuezTanker") }, { 172, TEXT("Boats/DA_Ship_Tanker") }, { 173, TEXT("Boats/DA_Ship_Coaster") },
			{ 174, TEXT("Boats/DA_Boat_Patrol18") }, { 175, TEXT("Boats/DA_Boat_PatrolM21") },
			{ 176, TEXT("DA_Car_Ambulance") }, { 178, TEXT("DA_Car_PoliceCruiser") }, { 427, TEXT("DA_Air_EC135") },
			// U-88 (user 2027-01-01: "let's try this one"; coordinator: HROT's VAB is TKB 180 Apc_Vab, DIS 1.1.71.2.200.0.0) - the VAB Mephisto (42manako,
			// CC-BY-NC), its rear doors hinged (openings 0 / 1)
			{ 180, TEXT("NC/DA_Car_VABM") },
			// U-94 (coordinator 2027-01-01, drone CE-13444): HROT's TAXI - TKB 181 Car_Taxi (DIS 1.1.0.81.214) - the cruiser repainted, its roof sign lit
			// by HROT's TaxiSign light kind (10); it boards as the cruiser (hrot_board_table.py ALIAS)
			{ 181, TEXT("DA_Car_Taxi") },
			// stand-ins (no model of their own yet): 132 the 60 m small ship - the 64 m feeder; 2001 the urban APC - the VAB; 107 the M109 - the Leclerc's
			// hull and turret (a tracked gun); 155 Foxhound - the M-ATV; 143 AAV7 - the VAB; 177 the news van - the city van
			{ 132, TEXT("Boats/DA_Ship_Coaster") }, { 2001, TEXT("DA_FR_VAB_Green") }, { 107, TEXT("DA_FR_Leclerc_Green") }, { 155, TEXT("DA_MRAP_MATV") },
			{ 143, TEXT("DA_FR_VAB_Green") }, { 177, TEXT("DA_City_vehicle01_Van") },
			// U-77 (user 2026-12-30): 428 the police helicopter - "Helicopter-police" (surveytown, CC-BY), 429 the news helicopter - "Animated civilian
			// Helicopter" (assetfactory, Sketchfab STANDARD licence: kept out of git under Vehicles/Standard - a machine without it falls back to the EC 135)
			{ 428, TEXT("DA_Air_PoliceHeli") },
			// U-99: 430 the marksman's Bell H-13 (HROT CE-13465, DIS 1.2.0.21.213) - the NC kit, left door off (live 2027-01-02: unrouted it fell to the F-16D)
			{ 430, TEXT("NC/DA_Air_BellH13") },
			{ 429, FPackageName::DoesPackageExist(TEXT("/Game/Hrot/Vehicles/Standard/DA_Air_NewsHeli")) ? TEXT("Standard/DA_Air_NewsHeli") : TEXT("DA_Air_EC135") } };
		for (const TPair<int64, const TCHAR*>& T : Routed)
			if (!KitsByType.Contains(T.Key))
			{
				const FString Path(T.Value);
				int32 Slash; const FString Name = Path.FindLastChar(TEXT('/'), Slash) ? Path.Mid(Slash + 1) : Path;
				KitsByType.Add(T.Key, TSoftObjectPtr<UHrotVehicleKit>(FSoftObjectPath(FString::Printf(TEXT("/Game/Hrot/Vehicles/%s.%s"), T.Value, *Name))));
			}
	}
	if (!KitsByDomain.Contains(TEXT("Air"))) KitsByDomain.Add(TEXT("Air"), Kit(TEXT("DA_Air_F16D")));   // any other aircraft (U-50: the F-16D)
	if (CarKits.Num() == 0)
		for (const TCHAR* N : { TEXT("DA_City_vehicle02_Car"), TEXT("DA_City_vehicle03_Car"), TEXT("DA_City_vehicle05_Car"), TEXT("DA_City_vehicle06_Car") })
			CarKits.Add(Kit(N));
	if (VanKits.Num() == 0)
		for (const TCHAR* N : { TEXT("DA_City_vehicle01_Van"), TEXT("DA_City_vehicle04_Truck") }) VanKits.Add(Kit(N));
	if (BusKit.IsNull()) BusKit = Kit(TEXT("DA_City_vehicle10_Bus"));
}

void UHrotDpsWorld::ClearLife()
{
	for (TPair<int32, FMover>& M : Movers) if (AActor* A = M.Value.Actor.Get()) A->Destroy();
	Movers.Reset();
	Walkers.Reset();
	NewestBatchSim = -1e300;
	for (TPair<int32, TArray<FSpot>>& H : Spots) for (FSpot& S : H.Value) if (AActor* A = S.Fire.Get()) A->Destroy();
	Spots.Reset();
	for (TPair<int32, FLiquid>& L : Liquids) if (AActor* A = L.Value.Arc.Get()) A->Destroy();
	Liquids.Reset();
	for (TPair<int32, TArray<TWeakObjectPtr<ADecalActor>>>& H : Scorches) for (TWeakObjectPtr<ADecalActor>& D : H.Value) if (ADecalActor* A = D.Get()) A->Destroy();
	Scorches.Reset();
	for (TPair<int32, TWeakObjectPtr<AActor>>& H : Decks) if (AActor* A = H.Value.Get()) A->Destroy();
	Decks.Reset();
}

// ── animals ──

AActor* UHrotDpsWorld::SpawnAnimal(FEnt& E, const FTransform& At)
{
	const HrotDpsLife::EFamily F = HrotDpsLife::FamilyOfDis(E.Dis);
	E.Family = uint8(F);
	E.bAnimal = true;
	E.MeshYaw = 0; E.MeshZ = 0;   // the kind turns its own body (UHrotAnimalKind::MeshYaw)
	const FString Family = HrotDpsLife::FamilyName(F);
	const TSoftObjectPtr<UHrotAnimalKind>* KP = AnimalKinds.Find(Family);
	UHrotAnimalKind* Kind = KP ? KP->LoadSynchronous() : nullptr;
	if (!Kind) { E.bAnimal = false; E.DrawnAs = FString::Printf(TEXT("not drawn: no kind for %s"), *Family); Count(E.DrawnAs); return nullptr; }
	const bool bFlock = E.TypeId == 707 || E.FlockCount > 1;   // HROT: a flock is type 707, ONE entity drawn as N birds
	if (bFlock)
	{
		// the flock's own actor is only its centre; the birds are actors of their own, placed by FlockBirds every frame
		AActor* C = GetWorld()->SpawnActor<AActor>(AActor::StaticClass(), At);
		USceneComponent* R = NewObject<USceneComponent>(C, TEXT("Root"));
		C->SetRootComponent(R);
		R->RegisterComponent();
		C->SetActorTransform(At);
		E.DrawnAs = FString::Printf(TEXT("flock of %s"), *Kind->GetName());
		Count(TEXT("animal drawn: flock"));
		return C;
	}
	AHrotAnimal* A = GetWorld()->SpawnActorDeferred<AHrotAnimal>(AHrotAnimal::StaticClass(), At, nullptr, nullptr, ESpawnActorCollisionHandlingMethod::AlwaysSpawn);
	A->Kind = Kind;
	A->Family = FName(*Family);   // U-18n: what it sounds like
	A->FinishSpawning(At);
	const float Scale = AnimalScales.FindRef(Family);
	A->SetActorScale3D(FVector(Scale > 0 ? Scale : 1.f));
	E.DrawnAs = FString::Printf(TEXT("animal %s as %s"), *Family, *Kind->GetName());
	// U-104 diagnostic (the buffalo's "far leg drawn on top of the near leg"): -HrotIgFlatAnimals draws every animal with the engine's plain opaque
	// material - a far leg still on top is the geometry / the pose, not its material; the material the body really renders with is logged once per kind
	if (USkeletalMeshComponent* Bd = A->Body)
	{
		if (FParse::Param(FCommandLine::Get(), TEXT("HrotIgFlatAnimals")))
			if (UMaterialInterface* Flat = LoadObject<UMaterialInterface>(nullptr, TEXT("/Engine/BasicShapes/BasicShapeMaterial.BasicShapeMaterial"))) for (int32 I = 0; I < Bd->GetNumMaterials(); ++I) Bd->SetMaterial(I, Flat);
		static TSet<FString> Said;
		if (!Said.Contains(Kind->GetName()) && Bd->GetMaterial(0))
		{
			Said.Add(Kind->GetName());
			const UMaterialInterface* M0 = Bd->GetMaterial(0);
			UE_LOG(LogHrotDpsWorld, Display, TEXT("animal %s renders with %s: blend %d, two-sided %d"), *Kind->GetName(), *M0->GetName(), int32(M0->GetBlendMode()), int32(M0->IsTwoSided()));
		}
	}
	Count(FString::Printf(TEXT("animal drawn: %s"), *Family));
	return A;
}

void UHrotDpsWorld::OnAnimal(const FHrotDpsSample& S)
{
	const FAnimalS& D = *static_cast<const FAnimalS*>(S.Data);
	if (!S.bValid) return;   // gone with its Entity
	FEnt& E = Ents.FindOrAdd(D.EntityId);
	E.bHasAnimal = true;
	E.AnimalMode = uint8(D.Mode); E.bDangerous = D.Dangerous; E.bAirborne = D.Airborne;
	E.FlockCount = D.FlockCount; E.FlockSeed = D.FlockSeed; E.FlockMode = uint8(D.FlockMode);
}

void UHrotDpsWorld::ApplyAnimal(FEnt& E, double SimNow)
{
	using namespace HrotDpsLife;
	const EFamily F = EFamily(E.Family);
	const FString Family = FamilyName(F);
	AActor* Actor = E.Actor.Get();
	if (AHrotAnimal* A = Cast<AHrotAnimal>(Actor))
	{
		FAnimalIn In;
		In.Family = F; In.Mode = E.AnimalMode; In.bDangerous = E.bDangerous; In.bAirborne = E.bAirborne;
		In.bDead = E.StateDamage >= SimNetGateway_Protocol_DdsPlayer_PartConditionDestroyed;
		In.Speed = float(FVector2d(E.Track.V.X, E.Track.V.Y).Size());
		const FAnimalOut O = AnimalShown(In);
		const EHrotAnimalState Want = EHrotAnimalState(uint8(O.Shown));
		if (A->State != Want || FMath::Abs(A->PlayRate - O.PlayRate) > 0.05f)
		{
			if (A->State != Want) Count(FString::Printf(TEXT("animal %s: %s"), *Family, *UEnum::GetDisplayValueAsText(Want).ToString()));
			A->PlayRate = O.PlayRate;
			A->SetState(Want);
		}
		return;
	}
	if (!Actor) return;
	// a flock: min(alive, MaxFlockDrawn) birds at FlockBirds' offsets about the centre, in the flock's frame (x along its heading)
	const int32 Want = FMath::Clamp(E.FlockCount, 0, FMath::Min(MaxFlockDrawn, FlockMaxDrawn));
	const TSoftObjectPtr<UHrotAnimalKind>* KP = AnimalKinds.Find(Family);
	UHrotAnimalKind* Kind = KP ? KP->Get() : nullptr;
	while (E.Birds.Num() > Want) { if (AHrotAnimal* B = E.Birds.Pop().Get()) B->Destroy(); }   // the HIGHEST indices go first (HROT)
	const float Scale = AnimalScales.FindRef(Family) > 0 ? AnimalScales.FindRef(Family) : 1.f;
	while (Kind && E.Birds.Num() < Want)
	{
		AHrotAnimal* B = GetWorld()->SpawnActorDeferred<AHrotAnimal>(AHrotAnimal::StaticClass(), Actor->GetActorTransform(), nullptr, nullptr,
			ESpawnActorCollisionHandlingMethod::AlwaysSpawn);
		B->Kind = Kind;
		B->FinishSpawning(Actor->GetActorTransform());
		B->SetActorScale3D(FVector(Scale));
		E.Birds.Add(B);
	}
	const double Yaw = HeadingOf(E.Shown.Q);
	const FQuat4d Turn(FVector3d::UnitZ(), Yaw);
	const EHrotAnimalState Shown = E.FlockMode == FlockFlying ? EHrotAnimalState::Fly : EHrotAnimalState::Idle;
	for (int32 I = 0; I < E.Birds.Num(); ++I)
	{
		AHrotAnimal* B = E.Birds[I].Get();
		if (!B) continue;
		const FVector3f O = FlockOffset(E.FlockSeed, I, SimNow, E.FlockMode, E.FlockCount);
		const FVector3d P = E.Shown.P + Turn.RotateVector(FVector3d(O));
		const double BirdYaw = Yaw + FlockYaw(E.FlockSeed, I, SimNow, E.FlockMode);
		B->SetActorLocationAndRotation(ToUe(P, OriginCm), FRotator(0, -FMath::RadiansToDegrees(BirdYaw), 0));
		if (B->State != Shown) B->SetState(Shown);
	}
}

// ── flame ──

void UHrotDpsWorld::OnFlameJet(const FHrotDpsSample& S)
{
	const FFlameJet& D = *static_cast<const FFlameJet*>(S.Data);
	FEnt* E = Ents.Find(D.EntityId);
	if (!S.bValid || !S.bAlive) { if (E) E->bJet = false; return; }   // the jet went out (disposed when unlit)
	if (!E) E = &Ents.Add(D.EntityId);
	if (!E->bJet) { Count(TEXT("flame jet lit")); UE_LOG(LogHrotDpsWorld, Display, TEXT("flame jet lit: entity %d mount %d, range %.0f m"), D.EntityId, int32(D.Mount), D.RangeM); }
	E->bJet = true;
	E->JetAim = V3(D.AimPoint); E->JetTarget = D.TargetId; E->JetRange = D.RangeM; E->JetIntensity = D.Intensity;
}

void UHrotDpsWorld::OnLiquidStream(const FHrotDpsSample& S)
{
	const FLiquidS& D = *static_cast<const FLiquidS*>(S.Data);
	if (!S.bValid || !S.bAlive)   // the thrower went
	{
		if (FLiquid* L = Liquids.Find(D.EntityId)) if (AActor* A = L->Arc.Get()) A->Destroy();
		Liquids.Remove(D.EntityId);
		if (FEnt* E = Ents.Find(D.EntityId)) E->bFlameStream = false;
		return;
	}
	FLiquid& L = Liquids.FindOrAdd(D.EntityId);
	const bool bWas = L.bActive;
	L.bActive = D.Active; L.bWater = D.Kind == SimNetGateway_Protocol_DdsPlayer_StreamKindWater;
	L.Origin = V3(D.Origin); L.Velocity = V3(D.Velocity); L.Landing = V3(D.Landing);
	L.Flight = D.FlightSeconds; L.Half = D.HalfAngleRad; L.Splash = D.SplashRadiusM; L.LandedOn = uint8(D.LandedOn);
	// water reaching a building (a wall it hit, or a room through an opening) - where the fires are: steam rather than mist
	L.bSteam = L.bWater && D.Building[0] != 0;
	L.bDirty = true;
	FEnt* E = Ents.Find(D.EntityId);
	if (!E && L.bActive && !L.bWater) E = &Ents.Add(D.EntityId);
	if (E) { E->bFlameStream = L.bActive && !L.bWater && L.Flight > 0.f; E->FlameStreamLanding = L.Landing; }
	if (L.bActive != bWas || !L.bActive)
		UE_LOG(LogHrotDpsWorld, Display, TEXT("liquid stream %s: entity %d, %s, %.1f s, lands on %d %s room %d, %.0f l/s"), L.bActive ? TEXT("on") : TEXT("off"),
			D.EntityId, L.bWater ? TEXT("water") : TEXT("flame"), D.FlightSeconds, int32(D.LandedOn), UTF8_TO_TCHAR(D.Building), D.Room, D.FlowLps);
	Count(L.bWater ? TEXT("liquid stream water") : TEXT("liquid stream flame"));
}

void UHrotDpsWorld::TickLiquids()
{
	for (TPair<int32, FLiquid>& P : Liquids)
	{
		FLiquid& L = P.Value;
		// U-71: the SPRAY where the water lands (a wall, the ground, inside, the water) - the shot renderer's splash, re-thrown while it flows; sized
		// by HROT's splash radius (0.5 m at the least: a jet that hits does splash)
		if (L.bActive && L.bWater && L.Flight > 0.f && L.LandedOn != SimNetGateway_Protocol_DdsPlayer_StreamLandingAim && L.LandedOn != SimNetGateway_Protocol_DdsPlayer_StreamLandingNone)
			if (const double Real = RealNow(); Real >= L.NextSpray)
				if (UHrotShotRenderer* Sr = UHrotShotRenderer::Get(GetWorld()))
				{
					L.NextSpray = Real + 0.25;
					Sr->AddSplash(ToUe(L.Landing, OriginCm), FMath::Clamp(L.Splash, 0.5f, 3.f) * 0.6f);
				}
		if (!L.bDirty) continue;
		L.bDirty = false;
		AHrotLiquidStream* A = L.Arc.Get();
		if (!L.bActive || !L.bWater || L.Flight <= 0.f) { if (A) A->Destroy(); L.Arc = nullptr; continue; }
		if (!A)
		{
			FActorSpawnParameters Sp; Sp.ObjectFlags |= RF_Transient;
			A = GetWorld()->SpawnActor<AHrotLiquidStream>(AHrotLiquidStream::StaticClass(), FTransform::Identity, Sp);
			L.Arc = A;
			Count(TEXT("liquid stream drawn"));
		}
		// contract ENU m, m/s -> Unreal cm (x, -y, z)
		if (A) A->SetArc(ToUe(L.Origin, OriginCm), FVector(L.Velocity.X, -L.Velocity.Y, L.Velocity.Z) * 100.0, L.Flight, L.Half,
			L.LandedOn == SimNetGateway_Protocol_DdsPlayer_StreamLandingAim ? 0.f : L.Splash * 100.f, L.bSteam);
	}
}

void UHrotDpsWorld::ApplyFlame(FEnt& E)
{
	AActor* A = E.Actor.Get();
	if (!A) return;
	// a burning man (PersonState.Burning; FlameLook U-3: one body-sized fire)
	if (E.bPersonBurning != E.bShownBurning)
	{
		E.bShownBurning = E.bPersonBurning;
		UHrotBurning::SetBurning(A, E.bPersonBurning ? 1.f : 0.f);
		Count(E.bPersonBurning ? TEXT("man burning") : TEXT("man stopped burning"));
		UE_LOG(LogHrotDpsWorld, Display, TEXT("person %s %s"), *E.Name, E.bPersonBurning ? TEXT("burning") : TEXT("stopped burning"));
	}
	// HROT's answer (NOTE_Ui_To_UnrealIg_Fire_On_The_Wire_Answer §2.3): the flamethrower man is his type's mount category Flamethrower - his
	// flamethrower is in his hands from the start, not only while his jet burns
	if (!E.bFlamerLook)
		if (const TArray<FString>* M = MountCategories.Find(E.TypeId); M && M->Contains(TEXT("flamethrower")))
			if (UHrotPersonState* St = A->FindComponentByClass<UHrotPersonState>()) { St->bFlamethrower = true; E.bFlamerLook = true; Count(TEXT("flamethrower man")); }
	// the jet: FlameLook — from the muzzle toward the aim (the target's chest when it is an entity we have), min(distance, RangeM) long
	UHrotFlamethrower* F = E.JetComp.Get();
	AHrotVehicle* V = Cast<AHrotVehicle>(A);
	if (!E.bJet)
	{
		if (V && V->bFlaming) V->SetFlaming(false);
		if (F && F->bFiring) F->SetFiring(false);
		return;
	}
	if (!F)
	{
		if (UHrotPersonState* St = A->FindComponentByClass<UHrotPersonState>())
		{
			St->bFlamethrower = true;
			St->SetFlameFiring(true);
			F = St->ApplyFlame();
		}
		if (!F && V) F = V->GetFlame();   // the kit's own flamethrower (the dragon's mouth)
		if (!F && V)   // a vehicle whose kit has none (the flame helicopter: the AH-64's kit) - a nozzle under its nose, 1/4 up the body
		{
			const FBox B = V->CalculateComponentsBoundingBoxInLocalSpace(true);
			const FVector Nose = B.IsValid ? FVector(B.Max.X - 0.1 * (B.Max.X - B.Min.X), 0, B.Min.Z + 0.25 * (B.Max.Z - B.Min.Z)) : FVector(0, 0, 150);
			F = UHrotFlamethrower::Attach(V->GetRootComponent(), NAME_None, FTransform(Nose), 1.5f);
			Count(TEXT("flame jet at a vehicle's nose"));
		}
		if (!F)   // not a person and not a vehicle: a flame on its body, 1.5 m up
			F = UHrotFlamethrower::Attach(A->GetRootComponent(), NAME_None, FTransform(FVector(0, 0, 150)), 1.f);
		E.JetComp = F;
		Count(TEXT("flame jet drawn"));
		UE_LOG(LogHrotDpsWorld, Display, TEXT("flame jet of %s drawn from %s"), *E.Name, !F ? TEXT("nothing") : V && F == V->GetFlame() ? TEXT("the kit's flamethrower") : V ? TEXT("the vehicle's nose") : TEXT("a person or the body"));
	}
	if (!F) return;
	FVector3d Aim = E.JetAim;
	// U-66: a flame STREAM (LiquidStream Kind Flame) ends where HROT stopped it - the jet aimed at its landing, no longer than that
	if (E.bFlameStream) Aim = E.FlameStreamLanding;
	else if (E.JetTarget != 0) if (const FEnt* T = Ents.Find(E.JetTarget); T && T->bHasState) Aim = T->Shown.P + FVector3d(0, 0, 1);
	const FVector From = F->GetComponentLocation(), To = ToUe(Aim, OriginCm);
	const float Dist = float((To - From).Size() / 100.0);
	if (Dist > 0.5f) F->SetWorldRotation((To - From).Rotation());
	F->Range = HrotDpsLife::JetLength(Dist, E.JetRange) * 100.f / FMath::Max(F->Size, 0.01f);
	if (V && F == V->GetFlame()) { if (!V->bFlaming) V->SetFlaming(true); }   // the kit's stream: lit through the vehicle (its wreck never fires)
	else if (!F->bFiring) F->SetFiring(true);
}

void UHrotDpsWorld::ApplyFlight(FEnt& E, float Dt)
{
	AHrotVehicle* V = Cast<AHrotVehicle>(E.Actor.Get());
	if (!V) return;
	// speed and climb as drawn (HROT's local metres), smoothed over ~0.5 s - they only choose the wings' look
	if (E.bFlightPrev && Dt > 1e-3f)
	{
		const FVector3d D = (E.Shown.P - E.FlightPrevP) / Dt;
		const float K = FMath::Clamp(Dt / 0.5f, 0.f, 1.f);
		E.FlightSpeed += K * (float(D.Size()) - E.FlightSpeed);
		E.FlightClimb += K * (float(D.Z) - E.FlightClimb);
	}
	E.FlightPrevP = E.Shown.P; E.bFlightPrev = true;
	const bool bFly = E.bVehicleAirborne && E.Damage < 2;
	V->SetFlight(bFly, bFly && E.FlightSpeed > 10.f && E.FlightClimb <= 1.f);
}

void UHrotDpsWorld::OnFireSpots(const FHrotDpsSample& S)
{
	const FFireSpots& D = *static_cast<const FFireSpots*>(S.Data);
	TArray<FSpot>& L = Spots.FindOrAdd(D.EntityId);
	const uint32 N = (S.bValid && S.bAlive) ? D.Spots._length : 0;
	// the holder's spots, in world coordinates: reuse the fires in order, spawn the new ones, put out the rest
	while (L.Num() > int32(N)) { if (AActor* A = L.Last().Fire.Get()) A->Destroy(); L.Pop(); }
	for (uint32 I = 0; I < N; ++I)
	{
		const auto& X = D.Spots._buffer[I];
		if (int32(I) >= L.Num()) { L.AddDefaulted(); Count(TEXT("fire spot")); UE_LOG(LogHrotDpsWorld, Display, TEXT("fire spot %d of holder %d: r %.1f m, %.0f s"), I, D.EntityId, D.Spots._buffer[I].Radius, D.Spots._buffer[I].Seconds); }
		FSpot& Sp = L[I];
		Sp.P = V3(X.Position); Sp.Radius = X.Radius; Sp.Intensity = X.Intensity; Sp.Since = X.Since; Sp.Seconds = X.Seconds;
		Sp.ShownStrength = -1;
	}
	if (N == 0) Spots.Remove(D.EntityId);
}

void UHrotDpsWorld::AddWallMark(FVector At, FVector N, float SizeM, double Born, float Life)
{
	static UStaticMesh* Sheet = HrotLoadRooted<UStaticMesh>(TEXT("/Engine/BasicShapes/Plane.Plane"));                        // 100 x 100 cm, facing +Z
	static UMaterialInterface* HoleMat = HrotLoadRooted<UMaterialInterface>(TEXT("/Game/Hrot/Fx/M_HrotHole.M_HrotHole"));   // scripts/unreal/hrot_shotfx_assets.py
	UWorld* W = GetWorld();
	if (!Sheet || !HoleMat || !W) { Count(TEXT("not drawn: wall mark (no M_HrotHole)")); return; }
	N = N.GetSafeNormal(); if (N.IsNearlyZero()) N = FVector::UpVector;
	// onto OUR wall: HROT's point is on HROT's wall, which ours is built from - a trace along the normal snaps it to the drawn face
	// (a plaster skin, a window frame); nothing of ours from 80 cm out to 25 cm in ⇒ HROT's own point
	FHitResult H; FCollisionQueryParams Qp(TEXT("HrotWallMark"), true); Qp.bReturnFaceIndex = true;
	// a mark on a parked car / a vehicle: HitMarks draws it on the car (CE-11117/11119) - this one would float at HROT's point beside it.
	// By the drawn bounds (a trace sees only the first surface; measured 2026-12-15: two of three such marks were still drawn on cars)
	for (const TPair<int32, FEnt>& E : Ents)
	{
		const AActor* Ea = E.Value.Actor.Get();
		if (!Ea || E.Value.bHasPerson) continue;
		if (Ea->GetComponentsBoundingBox(false, true).ExpandBy(30.0).IsInside(At)) { Count(TEXT("not drawn: wall mark on an entity (its HitMarks draw it)")); return; }
	}
	// HROT's point lies up to ~45 cm inside our wall (measured on demo-city's shop front, 2026-12-15): the trace starts 80 cm out, so it meets the face
	const bool bSnap = W->LineTraceSingleByObjectType(H, At + N * 80.0, At - N * 25.0, FCollisionObjectQueryParams(ECC_WorldStatic), Qp);
	if (bSnap) { At = H.ImpactPoint; if (FVector::DotProduct(H.ImpactNormal, N) > 0.5) N = H.ImpactNormal.GetSafeNormal(); }
	Count(bSnap ? TEXT("wall mark (on our wall)") : TEXT("wall mark (at HROT's point)"));
	if (!WallMarkHolder.IsValid())
	{
		AActor* A = W->SpawnActor<AActor>();
		USceneComponent* Root = NewObject<USceneComponent>(A, TEXT("Root"));
		A->SetRootComponent(Root); Root->RegisterComponent();
#if WITH_EDITOR
		A->SetActorLabel(TEXT("HrotWallMarks"));
#endif
		WallMarkHolder = A;
	}
	while (WallMarks.Num() >= FMath::Max(1, WallMarkCap))   // HROT's DecalCap: the oldest goes
	{
		if (UStaticMeshComponent* Old = WallMarks[0].Comp.Get()) Old->DestroyComponent();
		WallMarks.RemoveAt(0);
	}
	// the user, 2026-12-15: a different hole in a wall and in glass. By OUR material where it landed: glass - a crushed star with cracks; a wall - the
	// face spalled off round the hole, the fresh material under it lighter (brick red, plaster white, concrete grey, wood pale); a big mark (a
	// grenade's 1.8 m): a scorch, no hole
	const bool bScorch = SizeM > 0.5f;
	const FString MatName = bSnap ? HrotMark::HitMaterialName(H) : FString();
	const HrotMark::ESurface Sf = HrotMark::SurfaceOf(MatName);
	const bool bGlass = !bScorch && Sf == HrotMark::ESurface::Glass;
	const FLinearColor Fresh = Sf == HrotMark::ESurface::Brick ? FLinearColor(0.42f, 0.17f, 0.10f)
		: Sf == HrotMark::ESurface::Concrete ? FLinearColor(0.46f, 0.45f, 0.42f)
		: Sf == HrotMark::ESurface::Wood ? FLinearColor(0.55f, 0.42f, 0.27f)
		: FLinearColor(0.62f, 0.6f, 0.56f);   // plaster (and anything else)
	Count(FString::Printf(TEXT("wall mark material %s"), MatName.IsEmpty() ? TEXT("(none)") : *MatName));
	// ⚠ live 2026-12-22 (user, Štěchovice: "when firing with HEAT MP into a building i get a huge dark decal instead of a hole (maybe the hole is there just not
	// seen because of the decal as big as the whole building wall)"): a big mark was a SOLID dark sheet in front of the wall, HROT's size × 1.4 - it covered the
	// breach HROT cut. ⇒ a scorch is a RING (its middle open: the hole behind shows) and at most 2.5 m across
	const double Cm = bGlass ? FMath::Max(SizeM * 100.0 * 3.3, 12.0) : bScorch ? FMath::Clamp(SizeM * 100.0 * WallMarkScale, 5.0, 250.0) : FMath::Max(SizeM * 100.0 * WallChipScale, 5.0);
	UStaticMeshComponent* C = NewObject<UStaticMeshComponent>(WallMarkHolder.Get());
	C->SetMobility(EComponentMobility::Movable);
	C->SetStaticMesh(Sheet);
	C->SetCollisionEnabled(ECollisionEnabled::NoCollision);
	C->SetCastShadow(false);
	C->bReceivesDecals = false;
	C->SetupAttachment(WallMarkHolder->GetRootComponent());
	C->RegisterComponent();
	const bool bWood = !bScorch && !bGlass && Sf == HrotMark::ESurface::Wood;
	// turned at random: no two alike - but wood's tear runs along the GRAIN, the plane's U (its X): up the wall, like a door's planks
	const FQuat Rot = bWood && FMath::Abs(N.Z) < 0.8 ? FRotationMatrix::MakeFromZX(N, FVector::UpVector).ToQuat() * FQuat(FVector::UpVector, FMath::FRandRange(-0.08, 0.08))
		: FRotationMatrix::MakeFromZ(N).ToQuat() * FQuat(FVector::UpVector, FMath::FRandRange(0.0, 2.0 * PI));
	C->SetWorldLocationAndRotation(At + N * 0.4, Rot);
	C->SetWorldScale3D(FVector(Cm / 100.0, Cm / 100.0, 1.0));
	UMaterialInstanceDynamic* Mi = UMaterialInstanceDynamic::Create(HoleMat, C);
	Mi->SetVectorParameterValue(TEXT("Color"), bScorch ? FLinearColor(0.03f, 0.027f, 0.024f) : Fresh);
	Mi->SetScalarParameterValue(TEXT("HoleFrac"), bScorch ? 0.45f : bGlass ? 0.07f : bWood ? 0.1f : 0.2f);
	// M_HrotHole's Style: 1 glass · 3 scorch · 4 wood (a tear and splinters along the grain) · 5 plaster over brick (plaster flaked off, red brick
	// bared, an angular crater) · 2 other masonry - brick, concrete, stone (the angular crater of the wall's own material)
	Mi->SetScalarParameterValue(TEXT("Style"), bScorch ? 3.f : bGlass ? 1.f : bWood ? 4.f : Sf == HrotMark::ESurface::Plaster ? 5.f : 2.f);
	C->SetMaterial(0, Mi);
	WallMarks.Add({ C, Born, Born + FMath::Max(Life, 1.f) });
	WallMarksShown = WallMarks.Num();
}

TArray<FVector> UHrotDpsWorld::WallMarkPoses() const
{
	TArray<FVector> Out;
	for (const FWallMark& M : WallMarks)
		if (const UStaticMeshComponent* C = M.Comp.Get()) { Out.Add(C->GetComponentLocation()); Out.Add(C->GetUpVector()); }
	return Out;
}

void UHrotDpsWorld::TickWallMarks(double SimNow)
{
	// gone when HROT's effect ends; a jump back before a mark's birth (a replay seek) takes it away too
	for (int32 I = WallMarks.Num() - 1; I >= 0; --I)
		if (SimNow > WallMarks[I].Until || SimNow < WallMarks[I].Born - 1.0 || !WallMarks[I].Comp.IsValid())
		{
			if (UStaticMeshComponent* C = WallMarks[I].Comp.Get()) C->DestroyComponent();
			WallMarks.RemoveAt(I);
		}
	WallMarksShown = WallMarks.Num();
}

void UHrotDpsWorld::TickSpots(double SimNow)
{
	for (TPair<int32, TArray<FSpot>>& H : Spots)
	{
		// a vehicle that burns already shows its own fire (VehicleLook.Burning → AHrotVehicle destroyed): its spots are not doubled
		const FEnt* Holder = Ents.Find(H.Key);
		if (Holder && Cast<AHrotVehicle>(Holder->Actor.Get()) && Holder->Damage >= 2) continue;
		for (FSpot& Sp : H.Value)
		{
			// strength in quarter steps: the ground fire rebuilds its flames on a change
			const float Strength = FMath::RoundToFloat(HrotDpsLife::SpotStrength(Sp.Intensity, Sp.Since, Sp.Seconds, SimNow) * 4.f) / 4.f;
			if (Strength == Sp.ShownStrength && Sp.Fire.IsValid()) continue;
			Sp.ShownStrength = Strength;
			AHrotGroundFire* G = Sp.Fire.Get();
			const FVector At = ToUe(Sp.P, OriginCm);
			if (!G)
			{
				G = GetWorld()->SpawnActor<AHrotGroundFire>(AHrotGroundFire::StaticClass(), At, FRotator::ZeroRotator);
				Sp.Fire = G;
			}
			else G->SetActorLocation(At);
			// the burning disc: the spot's radius, within FlameLook's 0.3–8 m (the flames themselves are the ground fire's ~1 m ones)
			if (G) G->SetFire(FMath::Clamp(Sp.Radius, 0.4f, 8.f) * 100.f, Strength);
		}
	}
	FireDetail();
}

// U-71 (user 2026-12-30: "stechovice-battle is 1 FPS in unreal, maybe because of the fire spred? house on fire and forest of fire create quite a lot of
// fire effects"): every burning spot ran its full look (up to 24 flame emitters + embers) wherever it was - a burning forest is hundreds of spots. Twice a
// second each fire gets a detail by its distance from the camera (full within 120 m, 4 flames within 500 m, one flame within 2.5 km, beyond only the
// scorch), and the nearest keep theirs within a budget of FireBudget emitters - the far ones step down first
void UHrotDpsWorld::FireDetail()
{
	const double Real = RealNow();
	if (Real < NextFireDetail) return;
	NextFireDetail = Real + 0.5;
	const APlayerController* PC = GetWorld() ? GetWorld()->GetFirstPlayerController() : nullptr;
	if (!PC || !PC->PlayerCameraManager) return;
	const FVector Cam = PC->PlayerCameraManager->GetCameraLocation();
	FireOrder.Reset();
	for (TPair<int32, TArray<FSpot>>& H : Spots)
		for (FSpot& Sp : H.Value)
			if (AHrotGroundFire* G = Sp.Fire.Get()) FireOrder.Add(TPair<double, AHrotGroundFire*>(FVector::DistSquared(Cam, G->GetActorLocation()), G));
	FireOrder.Sort([](const TPair<double, AHrotGroundFire*>& A, const TPair<double, AHrotGroundFire*>& B) { return A.Key < B.Key; });
	int32 Used = 0;
	for (const TPair<double, AHrotGroundFire*>& F : FireOrder)
	{
		const double M = FMath::Sqrt(F.Key) / 100.0;
		int32 D = M < 120.0 ? 0 : M < 500.0 ? 1 : M < 2500.0 ? 2 : 3;
		const int32 Cost[4] = { 26, 5, 1, 0 };
		while (D < 3 && Used + Cost[D] > FireBudget) ++D;   // over the budget: this (farther) one steps down
		Used += Cost[D];
		F.Value->SetDetail(D);
	}
}

void UHrotDpsWorld::OnGroundMarks(const FHrotDpsSample& S)
{
	const FGroundMarks& D = *static_cast<const FGroundMarks*>(S.Data);
	TArray<TWeakObjectPtr<ADecalActor>>& L = Scorches.FindOrAdd(D.EntityId);
	for (TWeakObjectPtr<ADecalActor>& X : L) if (ADecalActor* A = X.Get()) A->Destroy();
	L.Reset();
	if (!S.bValid || !S.bAlive) { Scorches.Remove(D.EntityId); return; }
	static UMaterialInterface* Mat = HrotLoadRooted<UMaterialInterface>(TEXT("/Game/Hrot/Fx/M_HrotScorch.M_HrotScorch"));   // rooted (a plain static dangles)   // FHrotFireLook::Scorch (not exported)
	for (uint32 I = 0; I < D.Marks._length; ++I)
	{
		const auto& M = D.Marks._buffer[I];
		// BurnedArea = a scorch (FlameLook.Scorch); VehicleStand / BodyImprint are THERMAL marks (a sensor view's, not the eye's)
		if (M.Kind != SimNetGateway_Protocol_DdsPlayer_HeatMarkKindBurnedArea) { Count(TEXT("not drawn: thermal ground mark")); continue; }
		ADecalActor* A = GetWorld()->SpawnActor<ADecalActor>(ToUe(V3(M.Centre), OriginCm), FRotator(-90.f, -FMath::RadiansToDegrees(M.Heading), 0.f));
		if (!A) continue;
		A->SetDecalMaterial(Mat);
		A->GetDecal()->DecalSize = FVector(150.f, FMath::Max(M.Width, 0.5f) * 50.f, FMath::Max(M.Length, 0.5f) * 50.f);
		A->GetDecal()->MarkRenderStateDirty();
		L.Add(A);
		Count(TEXT("scorch"));
	}
}

// ── T-083 (DD-035): laid bridges ──
// The span entity (TKB 8825 / 8826, DIS kind 5 = domain Other) is never drawn as a box; its deck comes from Deck: the slab and two ramps, each four
// corners whose Z is the height ABOVE THE GROUND - laid here on OUR terrain under each corner, exactly as HROT lays them on its own.
void UHrotDpsWorld::OnDeck(const FHrotDpsSample& S)
{
	const FDeckS& D = *static_cast<const FDeckS*>(S.Data);
	TWeakObjectPtr<AActor>* Have = Decks.Find(D.EntityId);
	if (!S.bAlive)   // the span went: recovered, or fallen (its EntityState.Damage went destroyed before this dispose)
	{
		const FEnt* E = Ents.Find(D.EntityId);
		const bool bFell = E && E->StateDamage >= SimNetGateway_Protocol_DdsPlayer_PartConditionDestroyed;
		if (Have) if (AActor* A = Have->Get())
		{
			if (bFell)   // dropped into the gap, tilted, then gone (HROT's own detonation draws the blast; no splash asset of ours yet)
			{
				A->SetActorLocation(A->GetActorLocation() - FVector(0, 0, 250.0));   // (the vertices are world-space around an identity actor: no tilt)
				A->SetLifeSpan(6.f);
			}
			else A->Destroy();
		}
		Decks.Remove(D.EntityId);
		UE_LOG(LogHrotDpsWorld, Display, TEXT("deck %d gone: %s"), D.EntityId, bFell ? TEXT("fell") : TEXT("recovered"));
		Count(bFell ? TEXT("deck fell") : TEXT("deck recovered"));
		return;
	}
	if (!S.bValid) return;
	UWorld* W = GetWorld();
	if (!W) return;
	AActor* A = Have ? Have->Get() : nullptr;
	UProceduralMeshComponent* PM = A ? A->FindComponentByClass<UProceduralMeshComponent>() : nullptr;
	if (!A)
	{
		FActorSpawnParameters P; P.SpawnCollisionHandlingOverride = ESpawnActorCollisionHandlingMethod::AlwaysSpawn;
		A = W->SpawnActor<AActor>(AActor::StaticClass(), FTransform::Identity, P);
		PM = NewObject<UProceduralMeshComponent>(A, TEXT("Deck"));
		A->SetRootComponent(PM);
		PM->RegisterComponent();
		PM->SetCollisionEnabled(ECollisionEnabled::NoCollision);   // HROT moves the units on it; our ground traces must still find the terrain
		if (UMaterialInterface* Base = HrotLoadRooted<UMaterialInterface>(TEXT("/Engine/BasicShapes/BasicShapeMaterial.BasicShapeMaterial")))
		{
			UMaterialInstanceDynamic* M = UMaterialInstanceDynamic::Create(Base, PM);
			const bool bFloat = D.Kind == SimNetGateway_Protocol_DdsPlayer_DeckKindFloating;
			M->SetVectorParameterValue(TEXT("Color"), bFloat ? FLinearColor(0.24f, 0.26f, 0.22f) : FLinearColor(0.20f, 0.22f, 0.16f));
			PM->SetMaterial(0, M);
		}
#if WITH_EDITOR
		A->SetActorLabel(FString::Printf(TEXT("DPS_Deck_%d"), D.EntityId));
#endif
		Decks.Add(D.EntityId, A);
	}
	// the ground under a corner: a downward trace against static geometry (the landscape, a building) - never a unit, never another deck
	auto Lay = [&](const SimNetGateway_Protocol_DdsPlayer_Vec3d& C)
	{
		const FVector Flat = ToUe(FVector3d(C.X, C.Y, 0.0), OriginCm);
		FHitResult Hit; double Z = OriginCm.Z;
		const FCollisionObjectQueryParams Obj(ECC_WorldStatic);
		FCollisionQueryParams Q(SCENE_QUERY_STAT(HrotDeckLay), false); Q.AddIgnoredActor(A);
		if (W->LineTraceSingleByObjectType(Hit, FVector(Flat.X, Flat.Y, OriginCm.Z + 50000.0), FVector(Flat.X, Flat.Y, OriginCm.Z - 50000.0), Obj, Q))
		{
			Z = Hit.ImpactPoint.Z;
			if (Cast<ALandscapeProxy>(Hit.GetActor())) Z += GroundChangeCmAt(Hit.ImpactPoint);   // U-21
		}
		return FVector(Flat.X, Flat.Y, Z + C.Z * 100.0);
	};
	TArray<FVector> V; TArray<int32> T; TArray<FVector> N;
	auto Quad = [&](const FVector& P0, const FVector& P1, const FVector& P2, const FVector& P3)   // both faces (the ramps are thin sheets)
	{
		const int32 B = V.Num();
		const FVector Up = FVector::CrossProduct(P1 - P0, P3 - P0).GetSafeNormal() * (FVector::CrossProduct(P1 - P0, P3 - P0).Z >= 0 ? 1.0 : -1.0);
		V.Append({ P0, P1, P2, P3, P0, P1, P2, P3 });
		for (int32 K = 0; K < 4; ++K) N.Add(Up);
		for (int32 K = 0; K < 4; ++K) N.Add(-Up);
		T.Append({ B, B + 2, B + 1, B, B + 3, B + 2 });            // seen from above (UE is left-handed: clockwise from the viewer)
		T.Append({ B + 4, B + 5, B + 6, B + 4, B + 6, B + 7 });    // and from below
	};
	const float SlabCm = D.Kind == SimNetGateway_Protocol_DdsPlayer_DeckKindFloating ? 60.f : 40.f;   // the slab's own thickness, below its top
	for (uint32 I = 0; I < D.Parts._length; ++I)
	{
		const auto& Pt = D.Parts._buffer[I];
		const FVector C[4] = { Lay(Pt.C0), Lay(Pt.C1), Lay(Pt.C2), Lay(Pt.C3) };
		Quad(C[0], C[1], C[2], C[3]);
		if (Pt.Kind == SimNetGateway_Protocol_DdsPlayer_DeckPartKindDeck)   // the slab's sides and ends, so it reads as a girder, not a sheet
			for (int32 K = 0; K < 4; ++K)
			{
				const FVector& P = C[K]; const FVector& Q = C[(K + 1) % 4];
				Quad(P, Q, Q - FVector(0, 0, SlabCm), P - FVector(0, 0, SlabCm));
			}
	}
	PM->CreateMeshSection(0, V, T, N, TArray<FVector2D>(), TArray<FColor>(), TArray<FProcMeshTangent>(), false);
	UE_LOG(LogHrotDpsWorld, Display, TEXT("deck %d: %s, %.1f x %.1f m, %.2f m above the bank, %u parts"), D.EntityId,
		D.Kind == SimNetGateway_Protocol_DdsPlayer_DeckKindFloating ? TEXT("floating") : TEXT("assault"), D.Length, D.Width, D.Height, D.Parts._length);
	Count(TEXT("deck shown"));
}

// ── roadblocks (T-084) ──

void UHrotDpsWorld::OnObstacle(const FHrotDpsSample& S)
{
	const FObstacleS& D = *static_cast<const FObstacleS*>(S.Data);
	if (!S.bAlive || !S.bValid) return;   // its removal comes with the entity's own dispose (Forget: breached or just gone)
	FEnt& E = Ents.FindOrAdd(D.EntityId);
	const FVector Size(FMath::Max(D.Length, 0.1f), FMath::Max(D.Width, 0.1f), FMath::Max(D.Height, 0.1f));
	const FVector3d Foot(D.LadderFoot.X, D.LadderFoot.Y, D.LadderFoot.Z), Top(D.LadderTop.X, D.LadderTop.Y, D.LadderTop.Z);
	if (E.bObstacle && E.ObstacleSize.Equals(Size, 0.01) && E.bLadderLinked == D.LadderLinked && E.LadderFoot.Equals(Foot, 1e-3) && E.LadderTop.Equals(Top, 1e-3)) return;
	E.bObstacle = true;
	E.ObstacleSize = Size;
	E.bLadderLinked = D.LadderLinked; E.LadderFoot = Foot; E.LadderTop = Top;   // U-41: re-sent when the world changes the answer
	E.ObstacleShownDamage = 255;
	if (AActor* A = E.Actor.Get()) { A->Destroy(); E.Actor.Reset(); }   // re-sized: rebuilt
	E.DrawnAs.Reset();
	UE_LOG(LogHrotDpsWorld, Display, TEXT("roadblock %d: type %lld, %.1f x %.1f x %.1f m"), D.EntityId, (long long)E.TypeId, D.Length, D.Width, D.Height);
	Count(TEXT("roadblock shown"));
	SpawnIfReady(D.EntityId, E);
}

AActor* UHrotDpsWorld::SpawnObstacle(int32 Id, FEnt& E, const FTransform& At)
{
	UWorld* W = GetWorld();
	if (!W) return nullptr;
	FActorSpawnParameters P; P.SpawnCollisionHandlingOverride = ESpawnActorCollisionHandlingMethod::AlwaysSpawn;
	AActor* A = W->SpawnActor<AActor>(AActor::StaticClass(), At, P);
	USceneComponent* Root = NewObject<USceneComponent>(A, TEXT("Root"));
	Root->SetMobility(EComponentMobility::Movable);
	A->SetRootComponent(Root);
	Root->RegisterComponent();
	A->SetActorTransform(At);
	USceneComponent* Body = NewObject<USceneComponent>(A, TEXT("Body"));   // ApplyObstacleDamage scales this, never the actor the motion moves
	Body->SetupAttachment(Root);
	Body->RegisterComponent();
	const FVector Cm = E.ObstacleSize * 100.0;   // X along the heading, Y across, Z up; the base at the entity's point (HROT's TerrainObstacles.PrismOf)
	UMaterialInterface* Base = HrotLoadRooted<UMaterialInterface>(TEXT("/Engine/BasicShapes/BasicShapeMaterial.BasicShapeMaterial"));
	auto Paint = [&](UPrimitiveComponent* C, const FLinearColor& Col)
	{
		if (!Base) return;
		UMaterialInstanceDynamic* M = UMaterialInstanceDynamic::Create(Base, C);
		M->SetVectorParameterValue(TEXT("Color"), Col);
		C->SetMaterial(0, M);
	};
	int32 N = 0;
	auto Part = [&](const TCHAR* Mesh, const FVector& SizeCm, const FVector& CentreCm, const FLinearColor& Col)   // a basic shape is 100 cm, centred
	{
		UStaticMeshComponent* C = NewObject<UStaticMeshComponent>(A, *FString::Printf(TEXT("Part%d"), N++));
		C->SetStaticMesh(LoadObject<UStaticMesh>(nullptr, Mesh));
		C->SetupAttachment(Body);
		C->SetRelativeLocation(CentreCm);
		C->SetRelativeScale3D(SizeCm / 100.0);
		C->SetCollisionEnabled(ECollisionEnabled::NoCollision);   // HROT stops the units; our ground traces must not land on it
		Paint(C, Col);
		C->RegisterComponent();
	};
	if (E.TypeId == 8827)   // U-41 (DD-045): a PLACED LADDER (TKB 8827, DIS 5.1.0.5.201) - not a box: rails and rungs (HrotLadder.h)
	{
		UProceduralMeshComponent* M = NewObject<UProceduralMeshComponent>(A, TEXT("Ladder"));
		M->SetupAttachment(Root);
		M->SetUsingAbsoluteLocation(true); M->SetUsingAbsoluteRotation(true); M->SetUsingAbsoluteScale(true);   // its vertices are WORLD points (HROT's ends)
		M->SetCollisionEnabled(ECollisionEnabled::NoCollision);
		TArray<FVector> V; TArray<int32> T; TArray<FVector> Nm; TArray<FVector2D> UV;
		auto Quad = [&](const FVector3d& Pa, const FVector3d& Pb, const FVector3d& Pc, const FVector3d& Pd)
		{
			const FVector U[4] = { HrotDpsMotion::ToUnreal(Pa, OriginCm), HrotDpsMotion::ToUnreal(Pb, OriginCm), HrotDpsMotion::ToUnreal(Pc, OriginCm), HrotDpsMotion::ToUnreal(Pd, OriginCm) };
			const FVector Nr = FVector::CrossProduct(U[2] - U[0], U[1] - U[0]).GetSafeNormal();
			const int32 B0 = V.Num();
			for (const FVector& X : U) { V.Add(X); Nm.Add(Nr); UV.Add(FVector2D(X.X / 100.0, X.Z / 100.0)); }
			T.Append({ B0, B0 + 1, B0 + 2, B0, B0 + 2, B0 + 3, B0, B0 + 2, B0 + 1, B0, B0 + 3, B0 + 2 });   // both windings: thin parts seen from any side
		};
		const FVector Fwd = At.GetRotation().GetForwardVector();   // its heading = the climber's facing (toward the wall)
		HrotLadder::Placed(E.bLadderLinked, E.LadderFoot, E.LadderTop, E.Shown.P, Fwd.X, -Fwd.Y, E.ObstacleSize.Z, Quad);
		M->CreateMeshSection(0, V, T, Nm, UV, TArray<FColor>(), TArray<FProcMeshTangent>(), false);
		if (UMaterialInterface* Mt = HrotLoadRooted<UMaterialInterface>(TEXT("/Game/Hrot/M_HrotFrame.M_HrotFrame"))) M->SetMaterial(0, Mt);
		M->RegisterComponent();
		A->SetActorLabel(FString::Printf(TEXT("DPS_Ladder_%d"), Id));
		Count(E.bLadderLinked ? TEXT("ladder placed: linked") : TEXT("ladder placed: leaning"));
		UE_LOG(LogHrotDpsWorld, Display, TEXT("placed ladder %d: %s, reach %.1f m, foot (%.2f, %.2f, %.2f) top (%.2f, %.2f, %.2f)"), Id, E.bLadderLinked ? TEXT("linked") : TEXT("leaning"),
			E.ObstacleSize.Z, E.LadderFoot.X, E.LadderFoot.Y, E.LadderFoot.Z, E.LadderTop.X, E.LadderTop.Y, E.LadderTop.Z);
		return A;
	}
	const TCHAR* Cube = TEXT("/Engine/BasicShapes/Cube.Cube");
	const TCHAR* Cylinder = TEXT("/Engine/BasicShapes/Cylinder.Cylinder");
	// the kind by HROT's obstacle type (Entity.TypeId) until Obstacle carries one (asked, NOTE_UnrealIg_To_UiIntegration_Roadblocks_Needs.md #2)
	switch (E.TypeId)
	{
	case 8807:   // a sandbag wall: the Megascans sandbag-wall segment (3.2 x 0.39 x 0.87 m, cooked by hrot_package_client.ps1) tiled along its length
	{
		static UStaticMesh* Seg = HrotLoadRooted<UStaticMesh>(TEXT("/Game/Fab/Megascans/3D/Military_Trenches_Barrier_Sandbag_Canvas_Worn_ydxlcck/Medium/SM_ydxlcck_tier_2/StaticMeshes/SM_ydxlcck_tier_2.SM_ydxlcck_tier_2"));
		if (Seg)
		{
			UInstancedStaticMeshComponent* I = NewObject<UInstancedStaticMeshComponent>(A, TEXT("Bags"));
			I->SetStaticMesh(Seg);
			I->SetupAttachment(Body);
			I->SetCollisionEnabled(ECollisionEnabled::NoCollision);
			I->RegisterComponent();
			const FBox B = Seg->GetBoundingBox();
			const FVector SegSize = B.GetSize().ComponentMax(FVector(1.0));
			const FVector SegCentre = B.GetCenter();
			// whole segments along the length, a row per segment depth across, stacked when the wall is much taller; each scaled to fill exactly
			const int32 Along = FMath::Max(1, FMath::RoundToInt(Cm.X / SegSize.X));
			const int32 Across = FMath::Max(1, FMath::RoundToInt(Cm.Y / SegSize.Y));
			const int32 Courses = FMath::Max(1, FMath::RoundToInt(Cm.Z / SegSize.Z));
			const FVector Step(Cm.X / Along, Cm.Y / Across, Cm.Z / Courses);
			const FVector Scale = Step / SegSize;
			for (int32 K = 0; K < Courses; ++K)
				for (int32 J = 0; J < Across; ++J)
					for (int32 L = 0; L < Along; ++L)
					{
						const bool bFlip = ((L + J + K + Id) & 1) != 0;   // every other segment turned round, so the repeat does not read
						const FRotator R(0, bFlip ? 180.0 : 0.0, 0);
						const FVector Target(-Cm.X * 0.5 + Step.X * (L + 0.5), -Cm.Y * 0.5 + Step.Y * (J + 0.5), Step.Z * (K + 0.5));
						I->AddInstance(FTransform(R, Target - R.RotateVector(SegCentre * Scale), Scale));   // the segment's bounds centre lands on the cell's centre
					}
			E.DrawnAs = FString::Printf(TEXT("sandbag wall (%d segments)"), I->GetInstanceCount());
			break;
		}
		// the mesh missing (an older cook): bags drawn from basic shapes
		UInstancedStaticMeshComponent* I = NewObject<UInstancedStaticMeshComponent>(A, TEXT("Bags"));
		I->SetStaticMesh(LoadObject<UStaticMesh>(nullptr, TEXT("/Engine/BasicShapes/Sphere.Sphere")));
		I->SetupAttachment(Body);
		I->SetCollisionEnabled(ECollisionEnabled::NoCollision);
		Paint(I, FLinearColor(0.42f, 0.36f, 0.24f));
		I->RegisterComponent();
		const double BagL = 60, BagW = 34, BagH = 16;
		const int32 Along = FMath::Max(1, FMath::RoundToInt(Cm.X / (BagL * 0.95)));
		const int32 Across = FMath::Max(1, FMath::RoundToInt(Cm.Y / BagW));
		const int32 Courses = FMath::Max(1, FMath::RoundToInt(Cm.Z / (BagH * 0.85)));
		const double StepL = Cm.X / Along, StepW = Cm.Y / Across, StepH = Cm.Z / Courses;
		for (int32 K = 0; K < Courses; ++K)
			for (int32 J = 0; J < Across; ++J)
			{
				const bool bOdd = (K & 1) != 0 && Along > 1;   // every other course is offset by half a bag (one bag fewer)
				for (int32 L = 0; L < (bOdd ? Along - 1 : Along); ++L)
				{
					const double X = -Cm.X * 0.5 + StepL * (L + (bOdd ? 1.0 : 0.5));
					const double Jit = FMath::Frac(FMath::Abs(FMath::Sin(double(Id * 131 + K * 17 + J * 7 + L) * 12.9898)) * 43758.5453) - 0.5;   // a fixed per-bag wobble
					I->AddInstance(FTransform(FRotator(0, Jit * 8.0, Jit * 4.0), FVector(X, -Cm.Y * 0.5 + StepW * (J + 0.5), StepH * (K + 0.5)),
						FVector(StepL * 1.02, StepW * 1.05, StepH * 1.25) / 100.0));
				}
			}
		E.DrawnAs = FString::Printf(TEXT("sandbag wall (%d bags)"), I->GetInstanceCount());
		break;
	}
	case 8820: case 8823: case 8824:   // barrels: a drum per diameter of length
	{
		const double Dia = FMath::Min(Cm.X, Cm.Y);
		const int32 Drums = FMath::Max(1, FMath::RoundToInt(Cm.X / Dia));
		const FLinearColor Col = E.TypeId == 8823 ? FLinearColor(0.10f, 0.20f, 0.45f) : E.TypeId == 8824 ? FLinearColor(0.45f, 0.38f, 0.25f) : FLinearColor(0.30f, 0.32f, 0.20f);
		for (int32 K = 0; K < Drums; ++K) Part(Cylinder, FVector(Dia * 0.95, Dia * 0.95, Cm.Z), FVector(-Cm.X * 0.5 + Cm.X / Drums * (K + 0.5), 0, Cm.Z * 0.5), Col);
		E.DrawnAs = TEXT("barrels");
		break;
	}
	case 8821:   // a jersey barrier: a wide foot under a narrow wall
		Part(Cube, FVector(Cm.X, Cm.Y, Cm.Z * 0.3), FVector(0, 0, Cm.Z * 0.15), FLinearColor(0.62f, 0.61f, 0.57f));
		Part(Cube, FVector(Cm.X, Cm.Y * 0.45, Cm.Z * 0.7), FVector(0, 0, Cm.Z * 0.65), FLinearColor(0.62f, 0.61f, 0.57f));
		E.DrawnAs = TEXT("jersey barrier");
		break;
	case 8806:   // a parked car
	{
		// the user, live on cqb-village-green 2026-12-11: the two-box car was "weird car-like blocks ... unfilmable" ⇒ the traffic car kit (the
		// same four city cars a SUMO car is drawn with), picked and painted by id so the row does not repeat. A child actor on Body: it moves,
		// scales with the damage and goes with the obstacle; the boxes stay only when no car kit loads
		const int32 KI = CarKits.Num() ? int32(uint32(Id * 2654435761u) % uint32(CarKits.Num())) : -1;
		if (UHrotVehicleKit* Kit = KI >= 0 ? CarKits[KI].LoadSynchronous() : nullptr)
		{
			static const FColor Paints[] = { FColor(0x2B, 0x2E, 0x33), FColor(0xB8, 0xBC, 0xC0), FColor(0x6E, 0x1E, 0x1E), FColor(0x1F, 0x35, 0x5C),
				FColor(0xE6, 0xE6, 0xE1), FColor(0x4A, 0x55, 0x3C), FColor(0x8A, 0x7A, 0x5C), FColor(0x50, 0x53, 0x57) };
			const FLinearColor Col = FLinearColor::FromSRGBColor(Paints[uint32(Id * 40503u) % UE_ARRAY_COUNT(Paints)]);
			UChildActorComponent* C = NewObject<UChildActorComponent>(A, TEXT("Car"));
			C->SetupAttachment(Body);
			C->SetChildActorClass(AHrotVehicle::StaticClass());
			C->RegisterComponent();
			// U-22 — the user, 2026-12-13: parked "obstacle" cars "are nice and shiny. in this rural terrain i would like to have them ugly and worn" ⇒ an
			// obstacle car is an abandoned one: worn, 0.6..1 by id (HROT has no condition for it; the traffic cars stay as made)
			const float Wear = 0.6f + 0.4f * float(uint32(Id * 2246822519u) % 1000u) / 999.f;
			const FLinearColor Faded = FMath::Lerp(Col, FLinearColor(0.16f, 0.14f, 0.11f), 0.35f * Wear);   // sun-faded toward dust
			C->CreateChildActor([Kit, Faded, Wear](AActor* Child) { if (AHrotVehicle* V = Cast<AHrotVehicle>(Child)) { V->Kit = Kit; V->bPainted = true; V->Paint = Faded; V->Wear = Wear; } });
			if (C->GetChildActor()) { E.DrawnAs = FString::Printf(TEXT("car (traffic kit, worn %.2f)"), Wear); break; }
			C->DestroyComponent();
		}
		Part(Cube, FVector(Cm.X, Cm.Y, Cm.Z * 0.55), FVector(0, 0, Cm.Z * 0.3), FLinearColor(0.18f, 0.22f, 0.28f));
		Part(Cube, FVector(Cm.X * 0.5, Cm.Y * 0.9, Cm.Z * 0.4), FVector(-Cm.X * 0.05, 0, Cm.Z * 0.78), FLinearColor(0.12f, 0.14f, 0.16f));
		E.DrawnAs = TEXT("car");
		break;
	}
	case 8819:   // a wreck: a burnt junkyard chassis (or, for a short high box, the rusty cement mixer), fitted to HROT's box
	{
		// U-22 — the user, 2026-12-13: the junkyard wrecks are "good as replacements for the parked car obstacle". Measured sizes: chassis 01 / 02
		// 4.1 x 1.6 x 1.2 m and the mixer 2.6 x 1.2 x 1.5 m, their LENGTH along Y (turned 90 to HROT's X); one scale, fitted to the box's length
		static const TCHAR* Paths[] = {
			TEXT("/Game/Fab/Megascans/3D/Industrial_Junkyard_Vehicle_Chassis_Burned_01_wkrvdciaw/Medium/SM_wkrvdciaw_tier_2/StaticMeshes/SM_wkrvdciaw_tier_2.SM_wkrvdciaw_tier_2"),
			TEXT("/Game/Fab/Megascans/3D/Industrial_Junkyard_Vehicle_Chassis_Burned_02_wktgcbmaw/Medium/SM_wktgcbmaw_tier_2/StaticMeshes/SM_wktgcbmaw_tier_2.SM_wktgcbmaw_tier_2"),
			TEXT("/Game/Fab/Megascans/3D/Industrial_Junkyard_Equipment_Mixer_Cement_Rusty_xgxnebl/Medium/SM_xgxnebl_tier_2/StaticMeshes/SM_xgxnebl_tier_2.SM_xgxnebl_tier_2") };
		const bool bShortHigh = Cm.X < 300.0 && Cm.Z > Cm.X * 0.45;
		const int32 Pick = bShortHigh ? 2 : int32(uint32(Id * 2654435761u) % 2u);
		UStaticMesh* Mesh = HrotLoadRooted<UStaticMesh>(Paths[Pick]);
		if (Mesh)
		{
			const FBox B = Mesh->GetBoundingBox();
			const double Len = FMath::Max(1.0, B.GetSize().Y);
			const double K = FMath::Clamp(Cm.X / Len, 0.6, 1.8);
			UStaticMeshComponent* C = NewObject<UStaticMeshComponent>(A, TEXT("Wreck"));
			C->SetStaticMesh(Mesh);
			C->SetupAttachment(Body);
			const FRotator R(0, 90.0, 0);
			C->SetRelativeTransform(FTransform(R, -R.RotateVector(FVector(B.GetCenter().X, B.GetCenter().Y, B.Min.Z)) * K, FVector(K)));   // centred, on the ground
			C->SetCollisionEnabled(ECollisionEnabled::NoCollision);
			C->bReceivesDecals = false;
			C->RegisterComponent();
			E.DrawnAs = FString::Printf(TEXT("wreck (%s, x%.2f)"), Pick == 2 ? TEXT("mixer") : Pick ? TEXT("chassis 02") : TEXT("chassis 01"), K);
			break;
		}
		Part(Cube, Cm, FVector(0, 0, Cm.Z * 0.5), FLinearColor(0.08f, 0.07f, 0.06f));
		E.DrawnAs = TEXT("wreck (box)");
		break;
	}
	default:
	{
		const FLinearColor Col = E.TypeId == 8808 ? FLinearColor(0.55f, 0.55f, 0.52f)   // concrete block
			: E.TypeId == 8809 ? FLinearColor(0.38f, 0.27f, 0.15f)                         // crate
			: E.TypeId == 8819 ? FLinearColor(0.08f, 0.07f, 0.06f)                         // wreck
			: E.TypeId == 8822 ? FLinearColor(0.35f, 0.38f, 0.30f)                         // guard booth
			: FLinearColor(0.40f, 0.40f, 0.38f);
		Part(Cube, Cm, FVector(0, 0, Cm.Z * 0.5), Col);
		E.DrawnAs = FString::Printf(TEXT("obstacle %lld"), (long long)E.TypeId);
	}
	}
#if WITH_EDITOR
	A->SetActorLabel(FString::Printf(TEXT("DPS_Obstacle_%d"), Id));
#endif
	return A;
}

void UHrotDpsWorld::ApplyObstacleDamage(FEnt& E)
{
	AActor* A = E.Actor.Get();
	if (!A || !A->GetRootComponent() || E.ObstacleShownDamage == E.StateDamage) return;
	E.ObstacleShownDamage = E.StateDamage;
	USceneComponent* Body = nullptr;
	for (USceneComponent* C : A->GetRootComponent()->GetAttachChildren()) if (C && C->GetFName() == TEXT("Body")) Body = C;
	if (!Body) return;
	if (E.StateDamage >= SimNetGateway_Protocol_DdsPlayer_PartConditionDestroyed)   // breached: a low spill, wider than the wall stood
	{
		Body->SetRelativeScale3D(FVector(1.1, 1.8, 0.3));
		Body->SetRelativeRotation(FRotator::ZeroRotator);
	}
	else if (E.StateDamage >= SimNetGateway_Protocol_DdsPlayer_PartConditionDamaged)   // being pushed: it sags and leans
	{
		Body->SetRelativeScale3D(FVector(1.0, 1.15, 0.8));
		Body->SetRelativeRotation(FRotator(0, 0, 6));
	}
	else
	{
		Body->SetRelativeScale3D(FVector::OneVector);
		Body->SetRelativeRotation(FRotator::ZeroRotator);
	}
}

// ── traffic ──

void UHrotDpsWorld::OnMover(const FHrotDpsSample& S)
{
	const FMoverS& D = *static_cast<const FMoverS*>(S.Data);
	if (!S.bAlive)   // despawned
	{
		FMover M;
		if (Movers.RemoveAndCopyValue(D.MoverId, M)) if (AActor* A = M.Actor.Get()) A->Destroy();
		if (const double* T = TakeoverAt.Find(D.MoverId))   // U-92: how long the car was drawn TWICE (mover + entity) at a takeover
			UE_LOG(LogHrotDpsWorld, Display, TEXT("traffic takeover: mover %d removed %.2f s after its entity appeared"), D.MoverId, RealNow() - *T);
		Walkers.Remove(D.MoverId);
		return;
	}
	if (!S.bValid) return;
	FMover& M = Movers.FindOrAdd(D.MoverId);
	M.bInfo = true; M.Kind = uint8(D.Kind); M.Length = D.Length; M.Width = D.Width; M.Colour = D.ColourRgba; M.Seed = D.Seed; M.TypeId = D.TypeId;   // U-92
}

void UHrotDpsWorld::OnMoverTracks(const FHrotDpsSample& S)
{
	if (!S.bValid) return;
	const FMoverTracks& D = *static_cast<const FMoverTracks*>(S.Data);
	for (uint32 I = 0; I < D.Knots._length; ++I)
	{
		const auto& K = D.Knots._buffer[I];
		TArray<HrotDpsLife::FKnot>& Ks = Movers.FindOrAdd(K.MoverId).Knots;
		HrotDpsLife::FKnot N;
		N.T = D.SimTime + K.Dt;
		if (Ks.Num() > 0 && N.T <= Ks.Last().T) continue;   // a late or repeated knot
		N.P = FVector3d(K.X, K.Y, K.Z);
		N.Heading = K.HeadingCentiDeg * UE_DOUBLE_PI / 18000.0; N.Pitch = K.PitchCentiDeg * UE_DOUBLE_PI / 18000.0; N.Speed = K.Speed;
		Ks.Add(N);
	}
	NewestBatchSim = FMath::Max(NewestBatchSim, D.SimTime);
	NewestBatchAt = RealNow();
}

void UHrotDpsWorld::TickMovers(double Real)
{
	if (NewestBatchSim < -1e299) return;
	// MoverPlayback: the batch clock (at most 0.25 s past the newest batch: a paused sim sends none and the movers stand) less the delay
	const double T = NewestBatchSim + FMath::Clamp(Real - NewestBatchAt, 0.0, HrotDpsLife::MaxExtrapolation) - HrotDpsLife::PlaybackDelay;
	const double PlaybackT = T;
	int32 Drawn = 0, NewThisFrame = 0;
	// U-18i — the traffic DRAW DISTANCE: where the views rendered last frame (an editor viewport, a PIE / game camera, every channel
	// of a cluster), and a mover farther than TrafficDrawRadiusCm from all of them is neither spawned, moved nor animated.
	// ⚠ measured LIVE: ~1050 cars, each an actor of 8 parts moved every frame, ran at ~9 fps (cars only; ~1.3 fps with 300 pedestrians)
	// and Unreal took ~9 GB — most of them kilometres away (demo-city's SUMO net reaches 4.9 km round an 800 m town)
	const TArray<FVector>& Views = GetWorld()->ViewLocationsRenderedLastFrame;
	const double R2 = TrafficDrawRadiusCm > 0 ? double(TrafficDrawRadiusCm) * TrafficDrawRadiusCm : 0;
	auto InRange = [&Views, R2](const FVector& At, bool bShown)
	{
		if (R2 <= 0 || Views.Num() == 0) return true;   // no limit, or no view yet: everything
		const double Lim = bShown ? R2 * 1.1025 : R2;    // 5 % hysteresis: a car on the edge does not flicker
		for (const FVector& V : Views) if (FVector::DistSquared(V, At) <= Lim) return true;
		return false;
	};
	for (TPair<int32, FMover>& It : Movers)
	{
		FMover& M = It.Value;
		AActor* A = M.Actor.Get();
		// shown from its second knot, once playback reaches its first
		HrotDpsLife::FTrackPose P;
		bool bShow = M.bInfo && M.Knots.Num() >= 2 && T >= M.Knots[0].T;
		if (bShow) { HrotDpsLife::TrimBefore(M.Knots, T); bShow = HrotDpsLife::PoseAt(M.Knots, T, P); }
		if (!bShow) { if (A) A->SetActorHiddenInGame(true); continue; }
		// U-92 (the user, 2027-01-01: "if that creates two cars at the same time, and if we can detect this situation, that might be the responsibility
		// of the image generator to cover this transition"): an ENTITY under this mover's id is the same car (HROT took it over, same network id) -
		// while both exist the entity is drawn, the mover hidden. From the wire as it is now: no memory, a late joiner draws the same
		if (const FEnt* Same = Ents.Find(It.Key); Same && Same->Actor.IsValid())
		{
			if (A && !A->IsHidden()) { A->SetActorHiddenInGame(true); Count(TEXT("traffic takeover: mover hidden under its entity")); }
			continue;
		}
		const FVector At = ToUe(P.P, OriginCm);
		const FRotator Rot(FMath::RadiansToDegrees(P.Pitch), -FMath::RadiansToDegrees(P.Heading), 0.f);
		if (!InRange(At, A && !A->IsHidden())) { if (A && !A->IsHidden()) A->SetActorHiddenInGame(true); continue; }
		if (!A && !M.bSkipped)
		{
			// U-18i: at most MaxMoverSpawnsPerFrame new bodies a frame — a join into a full town is spread over frames, not one hitch
			if (MaxMoverSpawnsPerFrame > 0 && NewThisFrame >= MaxMoverSpawnsPerFrame) continue;
			++NewThisFrame;
			if (MaxMovers > 0 && Drawn >= MaxMovers) { M.bSkipped = true; Count(TEXT("not drawn: traffic over MaxMovers")); continue; }
			if (M.Kind == SimNetGateway_Protocol_DdsPlayer_MoverKindPedestrian)
			{
				// U-18i — a pedestrian: a civilian body by its seed, driven like any person (idle / walk / run by its speed)
				FEnt& W = Walkers.FindOrAdd(It.Key);
				W.Kit = CivilianKits.Num() ? CivilianKits[M.Seed % uint32(CivilianKits.Num())].LoadSynchronous() : PersonKit.Get();
				W.Name = FString::Printf(TEXT("pedestrian %d"), It.Key);
				W.bHasPerson = true; W.bHasState = true;
				A = W.Kit.IsValid() ? SpawnPerson(W, FTransform(FRotator(0.f, Rot.Yaw, 0.f), At)) : nullptr;   // upright, as below
				if (!A) { M.bSkipped = true; Count(TEXT("not drawn: pedestrian, no person kit")); continue; }
#if WITH_EDITOR
				A->Tags.Add(TEXT("DPS_Walker"));   // a tag, not a label: renaming a Blueprint person rebuilds it (U-16d)
#endif
				M.Actor = A;
				Count(TEXT("traffic pedestrian"));
			}
			else if (M.Kind != SimNetGateway_Protocol_DdsPlayer_MoverKindCar) { M.bSkipped = true; Count(TEXT("not drawn: mover of unknown kind")); continue; }
			else
			{
			// U-92 (user 2027-01-01: a car "turns into some other vehicle" when HROT takes it over): ONE rule for a mover and an entity - the Mover
			// carries its TKB type (the guide: "TypeId (a TKB type; describe it from TkbType)"), so it is drawn by KitFor, exactly as the entity HROT
			// makes of it under the same id and type: the type picks the kit, the id the variant. The LENGTH rule stays only for a mover with no type
			UHrotVehicleKit* Kit = nullptr;
			if (M.TypeId != 0) { FEnt TypeOnly; TypeOnly.TypeId = M.TypeId; Kit = KitFor(It.Key, TypeOnly); }
			if (!Kit)
			{
				const TSoftObjectPtr<UHrotVehicleKit>* KP = M.Length >= 8.5f ? &BusKit
					: M.Length >= 5.5f ? (VanKits.Num() ? &VanKits[It.Key % VanKits.Num()] : nullptr)
					: (CarKits.Num() ? &CarKits[It.Key % CarKits.Num()] : nullptr);
				Kit = KP ? KP->LoadSynchronous() : nullptr;
			}
			if (!Kit) { M.bSkipped = true; Count(TEXT("not drawn: no traffic kit")); continue; }
			const FTransform X(Rot, At);
			AHrotVehicle* V = GetWorld()->SpawnActorDeferred<AHrotVehicle>(AHrotVehicle::StaticClass(), X, nullptr, nullptr, ESpawnActorCollisionHandlingMethod::AlwaysSpawn);
			V->Kit = Kit;
			// U-18i — HROT's street paint (TrafficPaint, chosen by vehicle id in the gateway: every viewer agrees), 0xRRGGBBAA, sRGB
			if (M.Colour != 0) { V->bPainted = true; V->Paint = FLinearColor::FromSRGBColor(FColor(uint8(M.Colour >> 24), uint8(M.Colour >> 16), uint8(M.Colour >> 8))); }
			TakenOverIds.Add(It.Key);   // U-92: an entity may appear under this id (HROT takes the car over) - logged, nothing kept for it
			V->FinishSpawning(X);
#if WITH_EDITOR
			// (a tag, not a label: SetActorLabel is an editor edit per actor — measured U-18i, spawning ran ~45 ms a body)
#endif
			V->Tags.Add(TEXT("DPS_Mover"));
			M.Actor = V; A = V;
			Count(TEXT("traffic car"));
			if (M.Colour != 0) Count(TEXT("traffic car painted"));
			}
		}
		if (!A) continue;
		A->SetActorHiddenInGame(false);
		if (FEnt* W = Walkers.Find(It.Key))
		{
			// a walker: its pose as a person's (the kit's facing and origin), its gait from the track's speed
			W->Shown.P = P.P; W->Shown.Q = FQuat4d(FVector3d::UnitZ(), P.Heading);
			W->Track.V = FVector3d(FMath::Cos(P.Heading), FMath::Sin(P.Heading), 0) * P.Speed;
			// a walker stays UPRIGHT: the track's pitch is a car's (live 2026-11-22: a SUMO pedestrian entering a house - the floor's height jump over
			// a short step gave ~90 deg - lay on his back and walked on, "like Spider-Man")
			FTransform Tw(FRotator(0.f, Rot.Yaw, 0.f), At);
			Tw.SetRotation(Tw.GetRotation() * FQuat(FVector::UpVector, FMath::DegreesToRadians(W->MeshYaw)));
			Tw.AddToTranslation(FVector(0, 0, W->MeshZ));
			Tw.SetScale3D(A->GetActorScale3D());
			A->SetActorTransform(Tw);
			ApplyPerson(*W, PlaybackT, 0.0);
		}
		else A->SetActorLocationAndRotation(At, Rot);
		++Drawn;
	}
}

int32 UHrotDpsWorld::MoversDrawn() const
{
	int32 N = 0;
	for (const TPair<int32, FMover>& M : Movers) if (const AActor* A = M.Value.Actor.Get(); A && !A->IsHidden()) ++N;
	return N;
}

FString UHrotDpsWorld::FireSummary() const
{
	int32 Jets = 0, Men = 0, Lit = 0, Marks = 0;
	for (const TPair<int32, FEnt>& E : Ents) { Jets += E.Value.bJet; Men += E.Value.bShownBurning; }
	for (const TPair<int32, TArray<FSpot>>& H : Spots) for (const FSpot& S : H.Value) Lit += S.ShownStrength > 0;
	for (const TPair<int32, TArray<TWeakObjectPtr<ADecalActor>>>& H : Scorches) Marks += H.Value.Num();
	return FString::Printf(TEXT("%d jets, %d men, %d spots, %d scorches"), Jets, Men, Lit, Marks);
}

TArray<int32> UHrotDpsWorld::AnimalIds() const
{
	TArray<int32> Ids;
	for (const TPair<int32, FEnt>& E : Ents) if (E.Value.bAnimal && E.Value.Actor.IsValid()) Ids.Add(E.Key);
	Ids.Sort();
	return Ids;
}

TArray<int32> UHrotDpsWorld::JetShooterIds() const
{
	TArray<int32> Ids;
	for (const TPair<int32, FEnt>& E : Ents) if (E.Value.bJet) Ids.Add(E.Key);
	Ids.Sort();
	return Ids;
}

// ── U-18i: civilians, riders ──

uint8 UHrotDpsWorld::KitSex(const UHrotPersonKit* K) const
{
	if (!K) return 0;
	if (const uint8* Had = KitSexes.Find(K)) return *Had;
	auto OfMesh = [](const USkeletalMesh* M) -> uint8
	{
		if (!M) return 0;
		const FString N = M->GetName();
		return N.StartsWith(TEXT("f_")) ? 2 : N.StartsWith(TEXT("m_")) ? 1 : 0;
	};
	uint8 Sex = K->GetName().Contains(TEXT("Female")) ? 2 : OfMesh(K->BodyMesh);
	// a crowd kit: its BodyClass blueprint holds the body (measured on the assets: BP_Person_NN -> m_tal_unw_base / f_tal_nrw_base ...). ⚠ measured
	// (the lab, 2027-01-02): the child blueprints set it as an OVERRIDE of the parent's component (the inheritable component handler), not in their
	// own construction script - both are read, the class and its parents, the child's first
	for (const UBlueprintGeneratedClass* Bp = Cast<UBlueprintGeneratedClass>(K->BodyClass.LoadSynchronous()); Bp && Sex == 0; Bp = Cast<UBlueprintGeneratedClass>(Bp->GetSuperClass()))
	{
		if (UInheritableComponentHandler* H = const_cast<UBlueprintGeneratedClass*>(Bp)->GetInheritableComponentHandler(false))
		{
			TArray<UActorComponent*> Ts; H->GetAllTemplates(Ts);
			for (const UActorComponent* T : Ts) if (const USkeletalMeshComponent* C = Cast<USkeletalMeshComponent>(T)) if (const uint8 X = OfMesh(C->GetSkeletalMeshAsset())) { Sex = X; break; }
		}
		if (Sex == 0 && Bp->SimpleConstructionScript)
			for (const USCS_Node* Nd : Bp->SimpleConstructionScript->GetAllNodes())
				if (const USkeletalMeshComponent* C = Nd ? Cast<USkeletalMeshComponent>(Nd->ComponentTemplate) : nullptr)
					if (const uint8 X = OfMesh(C->GetSkeletalMeshAsset())) { Sex = X; break; }
	}
	KitSexes.Add(K, Sex);
	UE_LOG(LogHrotDpsWorld, Display, TEXT("body kit %s: sex %s"), *K->GetName(), Sex == 2 ? TEXT("female") : Sex == 1 ? TEXT("male") : TEXT("unknown"));
	return Sex;
}

void UHrotDpsWorld::OnAppearance(const FHrotDpsSample& S)
{
	const FAppearance& D = *static_cast<const FAppearance*>(S.Data);
	if (!S.bValid) return;
	FEnt& E = Ents.FindOrAdd(D.EntityId);
	const uint8 Sex = D.Sex == SimNetGateway_Protocol_DdsPlayer_SexFemale || D.IsWoman ? 2 : D.Sex == SimNetGateway_Protocol_DdsPlayer_SexMale ? 1 : 0;
	const bool bChanged = Sex != E.Sex;
	E.Sex = Sex; E.bHasAppearance = true;
	// drawn before it came with a body of the other sex: dressed again (the next spawn pass)
	if (bChanged && Sex != 0 && E.Actor.IsValid() && E.Domain == SimNetGateway_Protocol_DdsPlayer_DomainPerson && E.Kit.IsValid() && KitSex(E.Kit.Get()) != 0 && KitSex(E.Kit.Get()) != Sex)
	{
		UE_LOG(LogHrotDpsWorld, Display, TEXT("appearance: %d (%s) is %s - dressed again"), D.EntityId, *E.Name, Sex == 2 ? TEXT("a woman") : TEXT("a man"));
		E.Actor->Destroy(); E.Actor = nullptr;
		DeferredSpawns.Add(D.EntityId);
	}
}

UHrotPersonKit* UHrotDpsWorld::KitOfPerson(int32 Id, const FEnt& E) const
{
	// a CIVILIAN gets a crowd body by its id: the same one on every channel. ⭐ HROT CE-6557: a life form of the SISO civilian categories
	// (HrotDisCodes::LifeFormCategory CivilianFirst..Last, 120-139: humanitarian, civilian); ⛔ the pre-CE-6557 category 2 kept for older recordings
	// U-77 (2026-12-31, the user's police re-rigs): HROT's PATROL OFFICER (TKB 1204 Security_Patrol) - one of three police bodies by its id, the same on every channel:
	// "Realistic Male Police Officer" (Realistic 3d), "Male police v1" and "Female Police v1" (Michael Constantine), rigged on Mixamo in centimetres
	if (E.TypeId == 1204)
	{
		// ⚠ measured live: loaded on demand and held by nothing, the kit was collected - the person (E.Kit is weak) fell back to the US soldier's kit
		// and played ITS clips on the police skeleton: the T-pose. Rooted, like every kit the preload holds
		static UHrotPersonKit* const Police[] = {
			HrotLoadRooted<UHrotPersonKit>(TEXT("/Game/Hrot/People/DA_Person_PoliceOfficer.DA_Person_PoliceOfficer")),
			HrotLoadRooted<UHrotPersonKit>(TEXT("/Game/Hrot/People/DA_Person_PoliceMale1.DA_Person_PoliceMale1")),
			HrotLoadRooted<UHrotPersonKit>(TEXT("/Game/Hrot/People/DA_Person_PoliceFemale1.DA_Person_PoliceFemale1")) };
		if (E.Sex == 2 && Police[2]) return Police[2];   // U-104 E: by HROT's sex (the one female body), else by the id
		if (E.Sex == 1) { if (UHrotPersonKit* K = Police[uint32(Id) % 2]) return K; }
		else if (UHrotPersonKit* K = Police[uint32(Id) % 3]) return K;
	}
	if (const TSoftObjectPtr<UHrotPersonKit>* T = PersonKitsByType.Find(E.TypeId)) if (UHrotPersonKit* K = T->LoadSynchronous()) return K;   // U-62: a type's own body
	TArray<FString> Parts; E.Dis.ParseIntoArray(Parts, TEXT("."));
	const int32 PersonCat = Parts.Num() > 3 ? FCString::Atoi(*Parts[3]) : -1;
	const bool bCivilian = Parts.Num() > 3 && FCString::Atoi(*Parts[0]) == HrotDisCodes::Kind::LifeForm
		&& ((PersonCat >= HrotDisCodes::LifeFormCategory::CivilianFirst && PersonCat <= HrotDisCodes::LifeFormCategory::CivilianLast) || PersonCat == 2);
	if (bCivilian && CivilianKits.Num())
	{
		if (E.Sex != 0)   // U-104 E (live: "Man with a pistol" drawn as a woman): a crowd body of HROT's sex, by his id among those
		{
			// a kit known to be of his sex; else one not yet known (it is learnt when dressed - U-104 E); never one known to be the other
			TArray<UHrotPersonKit*, TInlineAllocator<32>> Of, Unknown;
			for (const TSoftObjectPtr<UHrotPersonKit>& C : CivilianKits)
				if (UHrotPersonKit* K = C.LoadSynchronous()) { const uint8 Ks = KitSex(K); if (Ks == E.Sex) Of.Add(K); else if (Ks == 0) Unknown.Add(K); }
			if (Of.Num()) return Of[uint32(Id) % uint32(Of.Num())];
			if (Unknown.Num()) return Unknown[uint32(Id) % uint32(Unknown.Num())];
		}
		return CivilianKits[uint32(Id) % uint32(CivilianKits.Num())].LoadSynchronous();
	}
	// U-32: an IRREGULAR (his type's outfit has no uniform top) gets an insurgent body by his id
	if (IrregularTypes.Contains(E.TypeId) && IrregularKits.Num()) return IrregularKits[uint32(Id) % uint32(IrregularKits.Num())].LoadSynchronous();
	return PersonKit.Get();
}

void UHrotDpsWorld::UpdateRiding(FEnt& E)
{
	AActor* A = E.Actor.Get();
	if (!A) return;
	// HROT's seat (PersonState.SeatVehicleId / SeatIndex) on a mount that HAS seats here — an animal (HROT: a riding horse is a carrier,
	// seat 0 the rider, seat 1 a second rider) or an open vehicle seat (a motorcycle) — puts the rider ON it (U-17j SitOn: attached to
	// the mount, the seat's clip); a closed seat stays hidden inside (U-18d)
	AActor* Mount = nullptr;
	bool bAnimal = false;
	if (E.SeatVehicleId != 0) if (const FEnt* C = Ents.Find(E.SeatVehicleId)) { Mount = C->Actor.Get(); bAnimal = C->bAnimal; }
	const TArray<FHrotSeat> Seats = Mount ? UHrotRiding::SeatsOf(Mount) : TArray<FHrotSeat>();
	int32 Seat = E.SeatIndex == 255 ? 0 : E.SeatIndex;
	const FEnt* MountEnt = E.SeatVehicleId ? Ents.Find(E.SeatVehicleId) : nullptr;
	const TArray<FVector>* TypePts = MountEnt ? TypeSeats.Find(MountEnt->TypeId) : nullptr;
	if (!bAnimal && Mount && Seats.Num() > 0 && TypePts && TypePts->IsValidIndex(E.SeatIndex))   // U-102: by the TYPE's seat point (no memory)
	{
		const FVector Want = (*TypePts)[E.SeatIndex];
		double Best = 1e30;
		for (int32 I = 0; I < Seats.Num(); ++I)
			if (const double D = FVector::DistSquared2D(Seats[I].Offset.GetLocation(), Want); D < Best) { Best = D; Seat = I; }
	}
	else if (!bAnimal && Mount && E.SeatLocalFor == E.SeatVehicleId && Seats.Num() > 0)   // U-99: no type seats - the kit seat nearest HROT's point at his entry
	{
		double Best = 1e30;
		for (int32 I = 0; I < Seats.Num(); ++I)
			if (const double D = FVector::DistSquared(Seats[I].Offset.GetLocation(), E.SeatLocal); D < Best) { Best = D; Seat = I; }
	}
	// a kit names only OPEN seats (an animal's saddle, a motorcycle's driver and pillion — U-17j / U-17l); a closed seat (an APC's) has
	// none, so its man stays hidden inside. ⚠ HROT's SeatExposed is per seat RULE, not "visible": a pillion's firing seat says it, a
	// motorcycle driver's need not — the kit's seat list decides
	// U-43 (HROT CE-3737): aboard a boat from the water HROT SEATS him first and then plays OverSide up to the seat - he sits only when it ends
	const bool bClimbingAboard = E.Person.LinkKind == HrotDpsPeople::LinkOverSide && E.Person.LinkDuration > 0;
	const bool bSeatDrawn = Mount && Seats.IsValidIndex(Seat) && !Seats[Seat].bModelled;   // U-96: a modelled occupant's seat hides HROT's man
	// U-99: never seated while a door crossing runs (in or out) - the boarding clip places him; seated only once it has ended
	const bool bCrossing = (E.Person.LinkKind == HrotDpsPeople::LinkEnterVehicle || E.Person.LinkKind == HrotDpsPeople::LinkExitVehicle) && E.Person.LinkDuration > 0;
	const bool bCan = bSeatDrawn && !bClimbingAboard && !bCrossing;
	// live 2026-12-11 (user's picture: "funny legs peeking out at the bottom" of the HMMWV - its RWS gunner, an EXPOSED seat): a vehicle model with no
	// such seat cannot show him where HROT seats him - he stood at HROT's point, inside the stand-in, legs out below ⇒ drawn as inside (hidden)
	E.bNoDrawnSeat = Mount && !bAnimal && !bSeatDrawn;   // (not bCan: a man climbing aboard has a seat - he is not hidden inside)
	if (E.bNoDrawnSeat) E.Person.bSeatExposed = false;
	if (E.bRiding && (!bCan || E.RidingOn.Get() != Mount || E.RidingSeat != E.SeatIndex))
	{
		UHrotRiding::GetOff(A);
		E.bRiding = false; E.RidingOn = nullptr; E.SeatPose = nullptr;
		Count(TEXT("rider got off"));
	}
	// CE-12010: a seated gunner turns the gun his seat aims (the UH-60's door gun) toward his aim point (PersonAim, HROT's)
	if (E.bRiding && E.AimPoint.SquaredLength() > 1.0)
		if (AHrotVehicle* GunOn = Cast<AHrotVehicle>(E.RidingOn.Get()))
			GunOn->AimSeatGun(E.SeatIndex, HrotDpsMotion::ToUnreal(E.AimPoint, OriginCm));
	// U-75 (user 2026-12-30, war-party: "the horse riders are turned right by 90 degrees and they sit too high"): the seats are fitted on the
	// US soldier's body (the labs: hips at the seat, facing +X); another body has its own mesh yaw / origin on its actor (its kit's YawOffset /
	// ZOffset, E.MeshYaw / MeshZ) - SitOn placed the ACTOR, so that body sat turned and offset by the difference
	float BodyYaw = 0.f, BodyZ = 0.f;
	if (!E.bRiding && bCan)
	{
		static TWeakObjectPtr<UHrotPersonKit> RefKit;
		if (!RefKit.IsValid()) RefKit = LoadObject<UHrotPersonKit>(nullptr, TEXT("/Game/Hrot/People/DA_Person_USSoldier.DA_Person_USSoldier"), nullptr, LOAD_NoWarn | LOAD_Quiet);
		// U-98: the body this mount's seats were fitted on (a vehicle kit says it; none = the US soldier)
		const UHrotPersonKit* Fit = RefKit.Get();
		if (const AHrotVehicle* MV = Cast<AHrotVehicle>(Mount); MV && MV->Kit && !MV->Kit->SeatsFittedOn.IsNull())
			if (const UHrotPersonKit* F = MV->Kit->SeatsFittedOn.LoadSynchronous()) Fit = F;
		if (const UHrotPersonKit* Ref = Fit; Ref && E.Kit.IsValid() && E.Kit.Get() != Ref)
		{
			BodyYaw = E.MeshYaw - (-90.f - Ref->YawOffset);
			BodyZ = E.MeshZ - (-Ref->ZOffset);
			if (FMath::Abs(BodyYaw) > 1.f || FMath::Abs(BodyZ) > 1.f)
				UE_LOG(LogHrotDpsWorld, Display, TEXT("rider %d (%s, body %s): seated turned %.0f deg, %.0f cm against %s, the body the seats fit"),
					int32(EntityOfActor(A)), *E.Name, *E.Kit->GetName(), BodyYaw, BodyZ, *Ref->GetName());
		}
	}
	if (!E.bRiding && bCan && UHrotRiding::SitOn(A, Mount, Seat, BodyYaw, BodyZ))
	{
		E.bRiding = true; E.RidingOn = Mount; E.RidingSeat = E.SeatIndex; E.SeatPose = Seats[Seat].Pose.Get();
		Count(FString::Printf(TEXT("rider on %s seat %d"), bAnimal ? TEXT("an animal") : TEXT("a vehicle"), Seat));
	}
	if (E.bRiding) E.SeatHipZ = A->GetActorLocation().Z;   // U-43: the drawn seat (over a boat's side he starts from it)
	else if (!E.bRiding && E.SeatVehicleId != 0 && Mount && !bCan && bAnimal && !E.bNoSeatCounted)
	{
		E.bNoSeatCounted = true;
		Count(TEXT("not drawn: rider, the mount's kind has no such seat"));
	}
}

void UHrotDpsWorld::UpdateCrews()
{
	CrewScratch.Reset();
	for (const TPair<int32, FEnt>& It : Ents)
	{
		const FEnt& E = It.Value;
		if (!(E.bHasPerson || E.Domain == SimNetGateway_Protocol_DdsPlayer_DomainPerson)) continue;
		if (E.SeatVehicleId != 0) CrewScratch.Add(E.SeatVehicleId);
		if (E.ParentId != 0) CrewScratch.Add(E.ParentId);
	}
	for (const TPair<int32, FEnt>& It : Ents)
	{
		if (AHrotVehicle* V = Cast<AHrotVehicle>(It.Value.Actor.Get())) V->bCrewed = CrewScratch.Contains(It.Key);
		// U-102: a hand weapon item is in its holder's hand (his own drawn pistol) while its gunner seat is taken
		if (It.Value.bHandItem) if (AActor* A = It.Value.Actor.Get()) { const bool bHeld = CrewScratch.Contains(It.Key); if (A->IsHidden() != bHeld) A->SetActorHiddenInGame(bHeld); }
	}
}

int32 UHrotDpsWorld::RidersNow() const
{
	int32 N = 0;
	for (const TPair<int32, FEnt>& E : Ents) N += E.Value.bRiding;
	return N;
}

TArray<int32> UHrotDpsWorld::RiderIds() const
{
	TArray<int32> Ids;
	for (const TPair<int32, FEnt>& E : Ents) if (E.Value.bRiding) Ids.Add(E.Key);
	Ids.Sort();
	return Ids;
}

int32 UHrotDpsWorld::WalkersDrawn() const
{
	int32 N = 0;
	for (const TPair<int32, FEnt>& W : Walkers) if (const AActor* A = W.Value.Actor.Get(); A && !A->IsHidden()) ++N;
	return N;
}

// ── U-18l: for a camera ──

bool UHrotDpsWorld::PoseNow(int32 EntityId, FVector& PositionM, FQuat& Rotation, int32& Domain) const
{
	const FEnt* E = Ents.Find(EntityId);
	if (!E || !E->bHasState) return false;
	// the pose DRAWN this frame (Tick's time), never a few ms later: live 2026-12-22 (user: a possessed jet "jumping around ... not in sync with camera") -
	// at 250 m/s every ms between the bodies' placing and the camera's is 25 cm
	const FHrotDpsPose P = PoseAt(*E, PlacedReal >= 0.0 ? PlacedReal : RealNow());
	PositionM = FVector(P.P); Rotation = FQuat(P.Q); Domain = E->Domain;
	return true;
}

bool UHrotDpsWorld::MapCameraNow(FVector& PositionM, FQuat& Rotation) const
{
	for (const TPair<int32, FEnt>& It : Ents)
	{
		if (It.Value.TypeId != MapCameraType || !It.Value.bHasState) continue;
		const FHrotDpsPose P = PoseAt(It.Value, RealNow());
		PositionM = FVector(P.P); Rotation = FQuat(P.Q);
		return true;
	}
	return false;
}

int32 UHrotDpsWorld::EntityOfActor(const AActor* Actor) const
{
	if (!Actor) return 0;
	for (const TPair<int32, FEnt>& E : Ents) if (E.Value.Actor.Get() == Actor) return E.Key;
	return 0;
}

int32 UHrotDpsWorld::DomainPerson() const { return SimNetGateway_Protocol_DdsPlayer_DomainPerson; }
int32 UHrotDpsWorld::DomainAir() const { return SimNetGateway_Protocol_DdsPlayer_DomainAir; }
int32 UHrotDpsWorld::DomainAnimal() const { return SimNetGateway_Protocol_DdsPlayer_DomainAnimal; }
