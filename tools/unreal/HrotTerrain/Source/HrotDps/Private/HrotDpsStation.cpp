// CE-4651 (U-18m) — see HrotDpsStation.h
#include "HrotDpsStation.h"
#include "ProfilingDebugging/CsvProfiler.h"
#include "HrotDpsNative.h"
#include "HrotDpsSubsystem.h"
#include "HrotDpsWorld.h"
#include "Engine/Engine.h"
#include "Engine/World.h"
#include "HAL/PlatformTime.h"
#include "Math/RandomStream.h"
#include "HrotCards.h"
#include "ProceduralMeshComponent.h"
#include "Materials/MaterialInterface.h"
#include "UObject/SoftObjectPath.h"
#include "GameFramework/PlayerController.h"
#include "Camera/PlayerCameraManager.h"
#include "Engine/GameViewportClient.h"

DEFINE_LOG_CATEGORY_STATIC(LogHrotDpsStation, Log, All);

namespace
{
	using FSlotS = SimNetGateway_Protocol_DdsPlayer_PlayerSlot;
	using FOwnS = SimNetGateway_Protocol_DdsPlayer_OwnUnit;
	using FDetS = SimNetGateway_Protocol_DdsPlayer_Detonation;
	using FDownS = SimNetGateway_Protocol_DdsPlayer_ManDowned;
	double Now() { return FPlatformTime::Seconds(); }
	const TCHAR* StateName(uint8 S)
	{
		static const TCHAR* N[] = { TEXT("Waiting"), TEXT("Observing"), TEXT("Choosing"), TEXT("Requesting"), TEXT("Spawning"),
		                            TEXT("TakingControl"), TEXT("Playing"), TEXT("Dead") };
		return S < UE_ARRAY_COUNT(N) ? N[S] : TEXT("?");
	}
}

UHrotDpsStation* UHrotDpsStation::Get(const UObject* WorldContext)
{
	const UWorld* W = WorldContext ? WorldContext->GetWorld() : nullptr;
	return W ? W->GetSubsystem<UHrotDpsStation>() : nullptr;
}

void UHrotDpsStation::Connect()
{
	if (Subs.Num()) return;
	UHrotDpsSubsystem* Dps = GEngine->GetEngineSubsystem<UHrotDpsSubsystem>();
	if (!Dps || !Dps->IsRunning()) return;
	FHrotDpsClient& C = Dps->Client();
	// a random nonzero ClientId (the guide): the gateway tells this station from another
	if (ClientId == 0) ClientId = Dps->GetClientId();   // U-18p: the process's one id (the clock probe and ClientWorld say it too)
	auto Sub = [this, &C](const TCHAR* Topic, void (UHrotDpsStation::*Fn)(const FHrotDpsSample&))
	{
		Subs.Add({ Topic, C.Subscribe(Topic, [this, Fn](const FHrotDpsSample& S) { (this->*Fn)(S); }) });
	};
	Sub(TEXT("DPS_PlayerSlot"), &UHrotDpsStation::OnSlot);
	Sub(TEXT("DPS_OwnUnit"), &UHrotDpsStation::OnOwnUnit);
	Sub(TEXT("DPS_Detonation"), &UHrotDpsStation::OnDetonation);
	Sub(TEXT("DPS_ManDowned"), &UHrotDpsStation::OnManDowned);
	// CE-11079 (DD-037): the seat's devices; Laser is the world's
	Subs.Add({ TEXT("DPS_DeviceList"), C.Subscribe(TEXT("DPS_DeviceList"), [this](const FHrotDpsSample& S)
	{
		Devs.OnList(S.Data, S.bValid);
		if (S.bValid && Devs.Devices.Num() != LoggedDevices)
		{
			LoggedDevices = Devs.Devices.Num();
			FString L; for (const FHrotDpsDevices::FDevice& D : Devs.Devices) L += FString::Printf(TEXT(" %d '%s' (type %lld, sensors %d, mode %d)"), D.Id, *D.Label, D.Type, D.SensorMask, D.Mode);
			UE_LOG(LogHrotDpsStation, Display, TEXT("devices: %d:%s; %d element tables"), LoggedDevices, *L, Devs.Types.Num());
		}
	}) });
	Subs.Add({ TEXT("DPS_DeviceView"), C.Subscribe(TEXT("DPS_DeviceView"), [this](const FHrotDpsSample& S) { Devs.OnView(S.Data, S.bValid, S.bAlive); }) });
	Subs.Add({ TEXT("DPS_DeviceHud"), C.Subscribe(TEXT("DPS_DeviceHud"), [this](const FHrotDpsSample& S) { Devs.OnHud(S.Data, S.bValid); }) });
	Subs.Add({ TEXT("DPS_Laser"), C.Subscribe(TEXT("DPS_Laser"), [this](const FHrotDpsSample& S)
	{
		Devs.OnLaser(S.Data, S.bValid, S.bAlive, S.Data ? static_cast<const SimNetGateway_Protocol_DdsPlayer_Laser*>(S.Data)->EmitterId : 0);
	}) });
	// live 2026-12-11: the station is per WORLD, the readers are the process's - after the switch to the terrain's level the new station only
	// ADDED handlers to readers that had already taken HROT's retained slot, so it never heard its offers and "Possess" stayed grey ("no player
	// slot"). A fresh reader per world replays every TransientLocal topic's state (the precedent: DPS_HitMarks, U-18r); a volatile one is untouched
	for (const TPair<FString, int32>& S : Subs) if (C.IsTransientLocal(S.Key)) C.Refresh(S.Key);
	UE_LOG(LogHrotDpsStation, Display, TEXT("player station: client %llx"), ClientId);
}

void UHrotDpsStation::Deinitialize()
{
	if (GEngine)
		if (UHrotDpsSubsystem* Dps = GEngine->GetEngineSubsystem<UHrotDpsSubsystem>())
			for (const TPair<FString, int32>& S : Subs) Dps->Client().Unsubscribe(S.Key, S.Value);
	Subs.Reset();
	Super::Deinitialize();
}

void UHrotDpsStation::Join(int32 UnitId)
{
	Connect();
	SimNetGateway_Protocol_DdsPlayer_JoinRequest J = {};
	J.RequestSeq = ++RequestSeq;
	J.Kind = SimNetGateway_Protocol_DdsPlayer_JoinKindUnit;
	J.UnitId = UnitId;
	J.ClientId = ClientId;
	Requested = UnitId;
	if (UHrotDpsSubsystem* Dps = GEngine->GetEngineSubsystem<UHrotDpsSubsystem>()) Dps->Client().Write(TEXT("DPS_JoinRequest"), &J);
	UE_LOG(LogHrotDpsStation, Display, TEXT("join: unit %d (request %u)"), UnitId, RequestSeq);
}

void UHrotDpsStation::Leave()
{
	SimNetGateway_Protocol_DdsPlayer_Leave L = {};
	L.Seq = ++LeaveSeq;
	L.ClientId = ClientId;
	Requested = 0;
	Devs.ResetSession();   // the gateway forgets the press counters when the player leaves (DD-037)
	if (UHrotDpsSubsystem* Dps = GEngine->GetEngineSubsystem<UHrotDpsSubsystem>()) Dps->Client().Write(TEXT("DPS_Leave"), &L);
	UE_LOG(LogHrotDpsStation, Display, TEXT("leave"));
}

void UHrotDpsStation::Send(const FHrotDpsControl& F)
{
	SimNetGateway_Protocol_DdsPlayer_ControlFrame C = {};
	C.Seq = ++Seq;
	C.Forward = F.Forward; C.Lateral = F.Lateral; C.Steer = F.Steer; C.Yaw = F.Yaw; C.Vertical = F.Vertical;
	// the old bytes and the new enums both (the guide: the old Gait byte's 0 is RUN; Stance byte = stance + 1)
	C.Gait = F.bRun ? 0 : 1;
	C.GaitMode = F.bRun ? SimNetGateway_Protocol_DdsPlayer_GaitRun : SimNetGateway_Protocol_DdsPlayer_GaitWalk;
	C.Stance = F.Stance;
	C.StanceWanted = F.Stance == 0 ? SimNetGateway_Protocol_DdsPlayer_StanceRequestNone
	               : F.Stance == 1 ? SimNetGateway_Protocol_DdsPlayer_StanceRequestStanding
	               : F.Stance == 2 ? SimNetGateway_Protocol_DdsPlayer_StanceRequestCrouched : SimNetGateway_Protocol_DdsPlayer_StanceRequestProne;
	C.Trigger = F.bTrigger ? 1 : 0;
	C.Mount = F.Mount;
	C.AimPoint = { F.AimPoint.X, F.AimPoint.Y, F.AimPoint.Z };
	C.ShotSeq = F.ShotSeq; C.ShotTarget = F.ShotTarget; C.CancelSeq = F.CancelSeq; C.AmmoSeq = F.AmmoSeq;
	C.SeatSeq = F.SeatSeq; C.RoundPickSeq = F.RoundPickSeq; C.RoundPick.Slot = F.RoundPickSlot; C.RoundPick.Index = F.RoundPickIndex;   // T-094
	C.UseSeq = F.UseSeq; C.UseVerb = 0; C.UseTarget = F.UseTarget; C.Verb = SimNetGateway_Protocol_DdsPlayer_UseVerb(F.Verb);
	C.Lean = F.Lean; C.Binoculars = 0; C.FirePref = F.FirePref;   // CE-11079: HROT removed the binoculars level - binoculars are a device (ViewedDevice)
	// CE-11079 (DD-037): the device looked through and the element press counters (the 8 most recently pressed)
	C.ViewedDevice = Devs.Viewed;
	SimNetGateway_Protocol_DdsPlayer_DevicePress Presses[8] = {};
	TArray<HrotDpsDevice::FPress> Latest; Devs.Presses.Latest(Latest, 8);
	for (int32 I = 0; I < Latest.Num(); ++I)
	{
		Presses[I].DeviceId = Latest[I].Device; Presses[I].Kind = SimNetGateway_Protocol_DdsPlayer_DeviceElementKind(Latest[I].Kind);
		Presses[I].Element = Latest[I].Element; Presses[I].PressCount = Latest[I].Count;
	}
	C.DevicePresses._maximum = 8; C.DevicePresses._length = uint32(Latest.Num()); C.DevicePresses._buffer = Latest.Num() ? Presses : nullptr; C.DevicePresses._release = false;
	if (Devs.Viewed != LoggedViewed) { LoggedViewed = Devs.Viewed; UE_LOG(LogHrotDpsStation, Display, TEXT("view through device %d"), Devs.Viewed); }
	C.LookFrom = { F.LookFrom.X, F.LookFrom.Y, F.LookFrom.Z };
	C.LookDir = { float(F.LookDir.X), float(F.LookDir.Y), float(F.LookDir.Z) };
	C.ClientId = ClientId;
	if (UHrotDpsSubsystem* Dps = GEngine->GetEngineSubsystem<UHrotDpsSubsystem>()) Dps->Client().Write(TEXT("DPS_ControlFrame"), &C);
}

FString UHrotDpsStation::SlotState() const { return bSlot ? StateName(State) : TEXT("(no slot)"); }

bool UHrotDpsStation::CanPossess(int32 UnitId, FString& Why) const
{
	if (!bSlot) { Why = TEXT("no player slot on this station"); return false; }
	for (const FOffer& O : Offers)
		if (O.Id == UnitId) { if (O.bFree) return true; Why = TEXT("taken by another player"); return false; }
	Why = TEXT("not offered to this station");
	if (!SaidRefused.Contains(UnitId)) { SaidRefused.Add(UnitId); UE_LOG(LogHrotDpsStation, Display, TEXT("possess %d refused: not among the %d offers"), UnitId, Offers.Num()); }
	return false;
}

void UHrotDpsStation::OnSlot(const FHrotDpsSample& S)
{
	if (!S.bValid) { if (!S.bAlive) bSlot = false; return; }
	const FSlotS& D = *static_cast<const FSlotS*>(S.Data);
	const uint8 Was = State;
	if (D.UnitId != SlotUnit) Devs.Viewed = 0;   // CE-11079: another unit (a seat switch, a death): back to the eye
	bSlot = true; State = uint8(D.State); SlotUnit = D.UnitId; Reason = UTF8_TO_TCHAR(D.Reason);
	const uint8 WasTraining = Training;
	Training = uint8(D.Training); Trainee = UTF8_TO_TCHAR(D.Trainee);   // CE-11089 (DD-039): appended - 0 = a game seat
	if (WasTraining != Training) UE_LOG(LogHrotDpsStation, Display, TEXT("training seat: %s"), *TrainingLine());
	Offers.Reset();
	for (uint32 I = 0; I < D.Offers._length; ++I)
	{
		const auto& O = D.Offers._buffer[I];
		Offers.Add({ O.Id, UTF8_TO_TCHAR(O.Name), O.Free, uint8(O.Kind) });
	}
	if (State == 6 || State == 7 || State <= 2) Requested = 0;   // taken, dead, or back to choosing: the request is over
	if (Was != State) UE_LOG(LogHrotDpsStation, Display, TEXT("slot: %s unit %d (%d offers) %s"), StateName(State), SlotUnit, Offers.Num(), *Reason);
	if (Offers.Num() != LoggedOffers)   // live 2026-11-25: most soldiers' "Possess" was greyed - say what the station offers
	{
		LoggedOffers = Offers.Num();
		int32 Free = 0; FString Some;
		for (int32 I = 0; I < Offers.Num(); ++I) { if (Offers[I].bFree) ++Free; if (I < 12) Some += FString::Printf(TEXT(" %d '%s'%s"), Offers[I].Id, *Offers[I].Name, Offers[I].bFree ? TEXT("") : TEXT(" taken")); }
		UE_LOG(LogHrotDpsStation, Display, TEXT("offers: %d (%d free):%s"), Offers.Num(), Free, *Some);
	}
}

void UHrotDpsStation::OnOwnUnit(const FHrotDpsSample& S)
{
	if (!S.bValid) return;
	const FOwnS& D = *static_cast<const FOwnS*>(S.Data);
	if (LastHealth >= 0 && D.Health < LastHealth) PendingDamage += LastHealth - D.Health;   // the arc's thickness: what the hit took
	LastHealth = D.Health;
	OwnHealth = D.Health; OwnMaxHealth = D.MaxHealth; OwnActiveSlot = D.ActiveSlot; OwnFireMode = uint8(D.FireMode); OwnSpread = D.SpreadRad;
	if (uint8(D.Seat) != OwnSeat || D.SeatCount != OwnSeatCount) UE_LOG(LogHrotDpsStation, Display, TEXT("own unit %d seat %d of %d seats"), D.UnitId, int32(D.Seat), int32(D.SeatCount));
	OwnSeat = uint8(D.Seat); OwnSeatCount = D.SeatCount;   // T-094
	{   // what HROT offers on the crosshair's target and how a use went - logged on change (the drive check, 2026-11-23)
		const FString Use = FString::Printf(TEXT("can %d target %d verb %d/%d '%s' seq %d outcome %d reason %d"), D.CanUse ? 1 : 0, D.UseTargetId, int32(D.Verb), int32(D.UseVerb),
			UTF8_TO_TCHAR(D.UseLabel), int32(D.UseSeq), int32(D.UseOutcome), int32(D.UseReason));
		// HROT's whole offered list for the target, in its order (gateway DD-029: OwnUnit.Actions) - the hold-F list's rows
		UseActions.Reset();
		FString List;
		for (uint32 I = 0; I < D.Actions._length; ++I)
		{
			const auto& A = D.Actions._buffer[I];
			UseActions.Add({ uint8(A.Verb), UTF8_TO_TCHAR(A.Label), A.Available, uint8(A.Reason), A.HoldOnly });
			List += FString::Printf(TEXT(" [%d '%s'%s%s]"), int32(A.Verb), UTF8_TO_TCHAR(A.Label), A.Available ? TEXT("") : *FString::Printf(TEXT(" refused %d"), int32(A.Reason)),
				A.HoldOnly ? TEXT(" hold") : TEXT(""));
		}
		const FString Now = Use + (List.IsEmpty() ? FString() : TEXT(" list") + List);
		if (Now != LastUseLine) { LastUseLine = Now; UE_LOG(LogHrotDpsStation, Display, TEXT("own unit %d use: %s"), D.UnitId, *Now); }
	}
	bCanUse = D.CanUse; UseLabel = UTF8_TO_TCHAR(D.UseLabel);
	OwnAmmo.Reset();
	for (uint32 I = 0; I < D.Ammo._length; ++I)
	{
		const auto& A = D.Ammo._buffer[I];
		FHrotDpsAmmoLine L;
		L.Slot = A.Slot; L.Weapon = UTF8_TO_TCHAR(A.Weapon); L.AmmoType = UTF8_TO_TCHAR(A.AmmoType); L.Rounds = A.Rounds; L.Max = A.Max;
		L.Magazine = A.Magazine; L.LoadedRounds = A.LoadedRounds; L.bBusy = A.Busy; L.bOverheated = A.Overheated; L.HeatPercent = A.HeatPercent;
		for (uint32 R = 0; R < A.RoundList._length; ++R) { L.RoundNames.Add(UTF8_TO_TCHAR(A.RoundList._buffer[R].Name)); L.RoundCounts.Add(A.RoundList._buffer[R].Count); }
		L.LoadedIndex = A.LoadedIndex;
		OwnAmmo.Add(L);
	}
	{   // live 2026-12-11 (user: "nowhere to see what weapon is selected or what ammo is loaded"): what HROT reports, logged on change
		FString W = FString::Printf(TEXT("active slot %d:"), int32(D.ActiveSlot));
		for (const FHrotDpsAmmoLine& L : OwnAmmo) W += FString::Printf(TEXT(" [slot %d %s '%s' %d/%d, %d rounds listed, loaded %d]"), L.Slot, *L.Weapon, *L.AmmoType, L.Rounds, L.Max, L.RoundNames.Num(), L.LoadedIndex);
		if (OwnAmmo.Num() == 0) W += TEXT(" no weapons");
		if (W != LastAmmoLine) { LastAmmoLine = W; UE_LOG(LogHrotDpsStation, Display, TEXT("own unit %d weapons: %s"), D.UnitId, *W); }
	}
	if (PendingDamage > 0 && Hits.Num()) { Hits.Last().Damage += PendingDamage; PendingDamage = 0; }
}

void UHrotDpsStation::OnDetonation(const FHrotDpsSample& S)
{
	if (!S.bValid || SlotUnit == 0) return;
	const FDetS& D = *static_cast<const FDetS*>(S.Data);
	if (D.TargetId == SlotUnit)
	{
		// HitFeedback.FromWhere: back along the round's travel, else toward the shooter
		FVector3d From(-D.Velocity.X, -D.Velocity.Y, -D.Velocity.Z);
		if (From.IsNearlyZero())
			if (UHrotDpsWorld* W = UHrotDpsWorld::Get(this))
			{
				FVector P; FQuat Q; int32 Dom;
				if (W->PoseNow(D.ShooterId, P, Q, Dom)) From = FVector3d(P) - FVector3d(D.Position.X, D.Position.Y, D.Position.Z);
			}
		if (!From.IsNearlyZero()) Hits.Add({ From, Now(), PendingDamage });
		PendingDamage = 0;
	}
	if (D.ShooterId == SlotUnit && D.TargetId != 0 && D.TargetId != SlotUnit) { MarkerAt = Now(); bMarkerKill = false; MarkerTarget = D.TargetId; }
}

void UHrotDpsStation::OnManDowned(const FHrotDpsSample& S)
{
	if (!S.bValid) return;
	const FDownS& D = *static_cast<const FDownS*>(S.Data);
	if (D.VictimId == MarkerTarget && MarkerAt >= 0 && Now() - MarkerAt < 1.0) bMarkerKill = true;   // the one we just hit went down: red
}

CSV_DECLARE_CATEGORY_EXTERN(HrotDps);

void UHrotDpsStation::Tick(float)
{
	CSV_SCOPED_TIMING_STAT(HrotDps, Station);
	const double T = Now();
	Hits.RemoveAll([T](const FHit& H) { return T - H.At > 2.0; });   // HitFeedback.ArcSeconds
	DrawLasers();
}

// ───────────────────────── CE-11079: the lasers (DD-037; HROT's LaserVisibility, its map draws them the same way) ─────────────────────────
// A beam runs Origin -> Points[0] -> Points[1] ... (or MaxRangeM along Direction with no point), each leg fading exp(-d / FadeLengthM) along the
// distance travelled, BeamX at the origin = the alpha of a 1.6 px beam (6 pieces a leg, as HROT draws it); a spot is a small glow of SpotX. X is
// the VIEWER's sensor: the bound device's, else the eye - so a 1 064 nm designator is invisible to the eye and faint in night vision.
void UHrotDpsStation::DrawLasers()
{
	UWorld* W = GetWorld();
	UHrotDpsWorld* Dw = UHrotDpsWorld::Get(this);
	if (!W || !Dw) return;
	UProceduralMeshComponent* Mesh = LaserMesh.Get();
	if (Devs.Lasers.Num() == 0 && !Mesh) return;
	if (Devs.Lasers.Num() != LoggedLasers)
	{
		LoggedLasers = Devs.Lasers.Num();
		FString L; for (const TPair<int32, FHrotDpsDevices::FLaser>& It : Devs.Lasers) L += FString::Printf(TEXT(" %d (band %d, %d spots, beam eye/night/thermal %.2f/%.2f/%.2f%s)"), It.Key, It.Value.Band, It.Value.Spots.Num(),
			It.Value.BeamEye, It.Value.BeamNight, It.Value.BeamThermal, It.Value.bPreview ? TEXT(", preview") : TEXT(""));
		UE_LOG(LogHrotDpsStation, Display, TEXT("lasers on: %d%s"), LoggedLasers, *L);
	}
	if (!Mesh)
	{
		FActorSpawnParameters P; P.ObjectFlags |= RF_Transient; P.Name = MakeUniqueObjectName(W, AActor::StaticClass(), TEXT("HrotLasers"));
		AActor* Holder = W->SpawnActor<AActor>(AActor::StaticClass(), FTransform::Identity, P);
		if (!Holder) return;
		Mesh = NewObject<UProceduralMeshComponent>(Holder, TEXT("Beams"));
		Holder->SetRootComponent(Mesh);
		Mesh->SetCollisionEnabled(ECollisionEnabled::NoCollision); Mesh->SetGenerateOverlapEvents(false); Mesh->SetCanEverAffectNavigation(false);
		Mesh->SetCastShadow(false); Mesh->bVisibleInRayTracing = false; Mesh->bVisibleInReflectionCaptures = false; Mesh->bVisibleInRealTimeSkyCaptures = false; Mesh->bReceivesDecals = false;
		Mesh->RegisterComponent();
		Mesh->SetMaterial(0, Cast<UMaterialInterface>(FSoftObjectPath(TEXT("/Game/Hrot/Fx/Labels/M_HrotGizmoLine.M_HrotGizmoLine")).TryLoad()));
		LaserMesh = Mesh;
	}
	FVector Cam = FVector::ZeroVector; float TanHalf = 1.f, ViewW = 1280.f;
	if (APlayerController* PC = W->GetFirstPlayerController(); PC && PC->PlayerCameraManager)
	{
		Cam = PC->PlayerCameraManager->GetCameraLocation();
		TanHalf = FMath::Tan(FMath::DegreesToRadians(PC->PlayerCameraManager->GetFOVAngle()) * 0.5f);
		FVector2D S; if (UGameViewportClient* G = W->GetGameViewport()) { G->GetViewportSize(S); if (S.X > 0) ViewW = float(S.X); }
	}
	LzVerts.Reset(); LzNormals.Reset(); LzTris.Reset(); LzUv.Reset(); LzCols.Reset();
	auto Ribbon = [&](const FVector& A, const FVector& B, const FColor& Col, float Px)
	{
		const FVector Across = FVector::CrossProduct(B - A, (A + B) * 0.5 - Cam).GetSafeNormal();
		if (Across.IsNearlyZero()) return;
		const float Ha = HrotCards::PxToCm(Px * 0.5f + 1.f, float(FVector::Dist(A, Cam)), TanHalf, ViewW), Hb = HrotCards::PxToCm(Px * 0.5f + 1.f, float(FVector::Dist(B, Cam)), TanHalf, ViewW);
		const int32 V0 = LzVerts.Num();
		LzVerts.Add(A + Across * Ha); LzVerts.Add(A - Across * Ha); LzVerts.Add(B + Across * Hb); LzVerts.Add(B - Across * Hb);
		for (int32 K = 0; K < 4; K++) { LzNormals.Add(FVector::UpVector); LzCols.Add(Col); LzUv.Add(FVector2D(Px, (K & 1) ? -1.0 : 1.0)); }
		LzTris.Append({ V0, V0 + 1, V0 + 2, V0 + 2, V0 + 1, V0 + 3 });
	};
	auto Alpha = [](float B) { return uint8(FMath::Clamp(FMath::RoundToInt(B * 255.f), 0, 255)); };
	const uint8 Sensor = Devs.Sensor();
	constexpr int32 Pieces = 6;
	for (const TPair<int32, FHrotDpsDevices::FLaser>& It : Devs.Lasers)
	{
		const FHrotDpsDevices::FLaser& L = It.Value;
		const FColor Hue = L.Band == 0 ? FColor(40, 255, 60) : FColor(255, 255, 255);   // band 0 (visible) green, any other white
		const float Beam = HrotDpsDevice::ForSensor(Sensor, L.BeamEye, L.BeamNight, L.BeamThermal);
		TArray<FVector3d, TInlineAllocator<5>> Path; Path.Add(L.Origin);
		for (const FHrotDpsDevices::FSpot& S : L.Spots) Path.Add(S.At);
		if (Path.Num() == 1) Path.Add(L.Origin + FVector3d(L.Direction).GetSafeNormal() * double(FMath::Max(1.f, L.MaxRangeM)));
		double Travel = 0;
		if (Beam > 0.f)
			for (int32 I = 0; I + 1 < Path.Num(); ++I)
			{
				const double Leg = FVector3d::Dist(Path[I], Path[I + 1]);
				for (int32 K = 0; K < Pieces; ++K)
				{
					const double T0 = double(K) / Pieces, T1 = double(K + 1) / Pieces;
					const float A = Beam * HrotDpsDevice::Fade(float(Travel + Leg * (T0 + T1) * 0.5), L.FadeLengthM);
					if (A < 1.f / 255.f) continue;
					FColor C = Hue; C.A = Alpha(A);
					Ribbon(Dw->EnuMToUnreal(FVector(FMath::Lerp(Path[I], Path[I + 1], T0))), Dw->EnuMToUnreal(FVector(FMath::Lerp(Path[I], Path[I + 1], T1))), C, 1.6f);
				}
				Travel += Leg;
			}
		for (const FHrotDpsDevices::FSpot& S : L.Spots)   // the spot's glow: a short fat ribbon across the view at the spot (8 px)
		{
			const float A = HrotDpsDevice::ForSensor(Sensor, S.Eye, S.Night, S.Thermal);
			if (A < 1.f / 255.f) continue;
			const FVector At = Dw->EnuMToUnreal(FVector(S.At));
			const FVector SpotAcross = FVector::CrossProduct(At - Cam, FVector::UpVector).GetSafeNormal();
			const float R = HrotCards::PxToCm(4.f, float(FVector::Dist(At, Cam)), TanHalf, ViewW);
			FColor C = Hue; C.A = Alpha(A);
			Ribbon(At - SpotAcross * R, At + SpotAcross * R, C, 8.f);
		}
	}
	if (LzVerts.Num() == 0) { Mesh->ClearMeshSection(0); LzSectionVerts = -1; }
	else if (LzVerts.Num() == LzSectionVerts) Mesh->UpdateMeshSection(0, LzVerts, LzNormals, LzUv, LzCols, TArray<FProcMeshTangent>());
	else { Mesh->CreateMeshSection(0, LzVerts, LzTris, LzNormals, LzUv, LzCols, TArray<FProcMeshTangent>(), false); LzSectionVerts = LzVerts.Num(); }
}

// ── CE-11079: console - the devices for a live check without a keyboard (hrot.dev.state / next / press / click) ──
static UHrotDpsStation* DevStation(UWorld* W) { return W ? W->GetSubsystem<UHrotDpsStation>() : nullptr; }
static FAutoConsoleCommandWithWorldAndArgs GDevState(TEXT("hrot.dev.state"), TEXT("CE-11079: log the seat's devices, the view, the HUD and the lasers"),
	FConsoleCommandWithWorldAndArgsDelegate::CreateLambda([](const TArray<FString>&, UWorld* W)
	{
		const UHrotDpsStation* St = DevStation(W);
		if (!St) return;
		const FHrotDpsDevices& D = St->Devices();
		FString L; for (const FHrotDpsDevices::FDevice& X : D.Devices) L += FString::Printf(TEXT(" %d '%s'/'%s' type %lld mask %d mode %d;"), X.Id, *X.Label, *X.Short, X.Type, X.SensorMask, X.Mode);
		UE_LOG(LogHrotDpsStation, Display, TEXT("[HROT-DEV] devices%s viewed %d"), *L, D.Viewed);
		for (const TPair<int64, TArray<FHrotDpsDevices::FElement>>& T : D.Types)
		{
			FString E; for (const FHrotDpsDevices::FElement& X : T.Value) E += FString::Printf(TEXT(" [%s k%d i%d key '%s' wheel %d]"), *X.Name, X.Kind, X.Index, *X.Hotkey, X.Wheel);
			UE_LOG(LogHrotDpsStation, Display, TEXT("[HROT-DEV] type %lld:%s"), T.Key, *E);
		}
		const FHrotDpsDevices::FView& V = D.View;
		UE_LOG(LogHrotDpsStation, Display, TEXT("[HROT-DEV] view valid %d device %d at (%.2f, %.2f, %.2f) fov %.2f sensor %d mag %.1f"), V.bValid ? 1 : 0, V.DeviceId, V.Position.X, V.Position.Y, V.Position.Z, V.FovDeg, V.Sensor, V.Magnification);
		FString B; for (const HrotDpsDevice::FButton& X : D.Buttons) B += FString::Printf(TEXT(" [k%d e%d (%.0f,%.0f %.0fx%.0f) s%d]"), X.Kind, X.Element, X.X, X.Y, X.W, X.H, X.State);
		int32 Texts = 0; FString T; for (const FHrotDpsDevices::FHudPrim& P : D.Hud) if (P.Shape == 5 && Texts++ < 12) T += TEXT(" '") + P.Text + TEXT("'");
		UE_LOG(LogHrotDpsStation, Display, TEXT("[HROT-DEV] hud device %d: %d primitives (rev %u), texts%s; %d zones%s"), D.HudDevice, D.Hud.Num(), D.HudRevision, *T, D.Buttons.Num(), *B);
		for (const TPair<int32, FHrotDpsDevices::FLaser>& It : D.Lasers)
		{
			const FHrotDpsDevices::FLaser& X = It.Value;
			FString S; for (const FHrotDpsDevices::FSpot& P : X.Spots) S += FString::Printf(TEXT(" (%.1f, %.1f, %.1f) r %.0f spot %.2f/%.2f/%.2f"), P.At.X, P.At.Y, P.At.Z, P.RangeM, P.Eye, P.Night, P.Thermal);
			UE_LOG(LogHrotDpsStation, Display, TEXT("[HROT-DEV] laser %d band %d preview %d beam %.2f/%.2f/%.2f fade %.0f max %.0f:%s"), X.Id, X.Band, X.bPreview ? 1 : 0, X.BeamEye, X.BeamNight, X.BeamThermal, X.FadeLengthM, X.MaxRangeM, *S);
		}
	}));

FString UHrotDpsStation::TrainingLine() const
{
	// CE-11089 (the client guide "Trainee seats"): HROT's own training flow on this seat - the client chooses and deploys nothing; the trainee checks in
	// at the desk (the armoury kiosk or the instructor's app), the instructor's scenario goes live and HROT spawns him. A refusal is PlayerSlot.Reason
	switch (Training)
	{
	case SimNetGateway_Protocol_DdsPlayer_TrainingFlowStateNone: return FString();
	case SimNetGateway_Protocol_DdsPlayer_TrainingFlowStateIdle: return TEXT("Trainee seat - check in at the desk");
	case SimNetGateway_Protocol_DdsPlayer_TrainingFlowStateChoosing:
	case SimNetGateway_Protocol_DdsPlayer_TrainingFlowStateBriefing:
	case SimNetGateway_Protocol_DdsPlayer_TrainingFlowStateLoading:
	case SimNetGateway_Protocol_DdsPlayer_TrainingFlowStateWaitingLive:
		return Trainee.IsEmpty() ? FString(TEXT("Checked in - waiting for the instructor")) : FString::Printf(TEXT("Checked in as %s - waiting for the instructor"), *Trainee);
	case SimNetGateway_Protocol_DdsPlayer_TrainingFlowStateSpawning: return TEXT("Deploying - the run is starting");
	case SimNetGateway_Protocol_DdsPlayer_TrainingFlowStateRunning:
	case SimNetGateway_Protocol_DdsPlayer_TrainingFlowStateOnSite:
		return Trainee.IsEmpty() ? FString(TEXT("Training run")) : FString::Printf(TEXT("You are %s"), *Trainee);
	case SimNetGateway_Protocol_DdsPlayer_TrainingFlowStateDebriefing:
	case SimNetGateway_Protocol_DdsPlayer_TrainingFlowStateSaving:
	case SimNetGateway_Protocol_DdsPlayer_TrainingFlowStateUnloading:
		return TEXT("The run is over - see the instructor");
	default: return FString::Printf(TEXT("Training state %d"), int32(Training));
	}
}
