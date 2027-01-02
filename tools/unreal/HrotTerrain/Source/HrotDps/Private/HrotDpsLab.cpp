// U-91 (user 2027-01-01: "the broken human animations are a never ending story; what about creating some lab, without HROT, where you can
// experiment until you get it right?") - the PERSON LAB: scripted people fed into the IG's OWN world (UHrotDpsWorld::Ents), so every body
// is drawn by exactly the live code path (kit by type, SpawnIfReady, Place, ApplyPerson, the LOD tiers), measured every 0.5 s by the live pose
// check (PoseCheck: the T-pose, the trunk's tilt) plus a carried man's distance from his carrier, pictured by scene captures (they render
// whatever the window does), and written to a JSON report. No HROT, no gateway: the lab's own clock anchors the IG's.
//
//   UnrealEditor <project> /Game/Maps/<level>?game=/Script/HrotDps.HrotDpsGameMode -game -RenderOffScreen -HrotIgLab=<job.json>
//   job: { "out": <report.json>, "shots": <dir>, "seconds": 20,
//          "rows": [{ "name", "kit": "/Game/Hrot/People/DA_Person_Doctor.DA_Person_Doctor" (or "type": <HROT TKB type>), "dis": "3.1.0.130.0.0.70",
//                     "at": [x, y] (m, ENU), "heading": deg (0 = east, CCW),
//                     "states": [{ "at": s, "speed": m/s, "stance": 0 Standing | 1 Crouched | 2 Prone, "held", "gesture", "injury",
//                                  "carry": <CarryRole>, "with": <the other row's name> }] }],
//          "pictures": [{ "at": s, "name", "eye": [x, y, z] (m), "look": [x, y, z] (m) }] }
#include "HrotDpsWorld.h"
#include "HrotAnimal.h"
#include "Dom/JsonObject.h"
#include "Serialization/JsonReader.h"
#include "Serialization/JsonSerializer.h"
#include "Misc/FileHelper.h"
#include "Misc/Paths.h"
#include "Misc/CommandLine.h"
#include "Engine/SceneCapture2D.h"
#include "Engine/World.h"
#include "Components/SceneCaptureComponent2D.h"
#include "Engine/TextureRenderTarget2D.h"
#include "Kismet/KismetRenderingLibrary.h"
#include "HrotPersonKit.h"
#include "HrotPersonAnimInstance.h"
#include "HrotPeopleLod.h"
#include "CollisionQueryParams.h"
#include "Engine/StaticMeshActor.h"
#include "Components/SkeletalMeshComponent.h"
#include "Components/StaticMeshComponent.h"

DEFINE_LOG_CATEGORY_STATIC(LogHrotLab, Display, All);

namespace
{
	FVector3d Vec(const TSharedPtr<FJsonObject>& O, const TCHAR* K, FVector3d Def = FVector3d::ZeroVector)
	{
		const TArray<TSharedPtr<FJsonValue>>* A;
		if (!O->TryGetArrayField(K, A) || A->Num() < 2) return Def;
		return FVector3d((*A)[0]->AsNumber(), (*A)[1]->AsNumber(), A->Num() > 2 ? (*A)[2]->AsNumber() : Def.Z);
	}
}

// the ground under an ENU point (m): a trace down through the level; 0 where nothing is hit
double UHrotDpsWorld::LabGroundM(double X, double Y) const
{
	UWorld* W = GetWorld();
	if (!W) return 0;
	const FVector A = EnuMToUnreal(FVector(X, Y, 3000)), B = EnuMToUnreal(FVector(X, Y, -3000));
	FHitResult H;
	FCollisionQueryParams Q(SCENE_QUERY_STAT(HrotLabGround), true);
	// ⚠ measured 2027-01-01: a trace by CHANNEL hit the body standing at the point (a picture's ground was its head) - static world geometry only
	return W->LineTraceSingleByObjectType(H, A, B, FCollisionObjectQueryParams(ECC_WorldStatic), Q) ? UnrealToEnuM(H.ImpactPoint).Z : 0.0;
}

bool UHrotDpsWorld::LabTick(double Real)
{
	if (LabState == 0)
	{
		FString Path;
		LabState = FParse::Value(FCommandLine::Get(), TEXT("HrotIgLab="), Path) ? 1 : -1;
		if (LabState < 0) return false;
		FString Text;
		TSharedPtr<FJsonObject> J;
		if (!FFileHelper::LoadFileToString(Text, *Path) || !FJsonSerializer::Deserialize(TJsonReaderFactory<>::Create(Text), J) || !J.IsValid())
		{ UE_LOG(LogHrotLab, Error, TEXT("lab: cannot read %s"), *Path); LabState = -1; return false; }
		LabOut = J->GetStringField(TEXT("out"));
		LabShots = J->HasField(TEXT("shots")) ? J->GetStringField(TEXT("shots")) : FPaths::GetPath(LabOut);
		LabSeconds = J->HasField(TEXT("seconds")) ? J->GetNumberField(TEXT("seconds")) : 20.0;
		bLabMarkers = J->HasField(TEXT("markers")) && J->GetBoolField(TEXT("markers"));
		if (J->HasField(TEXT("peopleLod")) && !J->GetBoolField(TEXT("peopleLod")))   // an experiment switch: the people's distance tiers off
			if (UHrotPeopleLod* Lod = UHrotPeopleLod::Get(this)) { Lod->bEnabled = false; UE_LOG(LogHrotLab, Display, TEXT("lab: people LOD tiers OFF")); }
		// U-104: the animals' kinds (Start() loads them for a live session; the lab never starts one) - held like the live preload
		DefaultLife();
		for (const auto& AK : AnimalKinds) if (UObject* AO = AK.Value.LoadSynchronous()) Preloaded.Add(AO);
		int32 I = 0;
		for (const TSharedPtr<FJsonValue>& V : J->GetArrayField(TEXT("rows")))
		{
			const TSharedPtr<FJsonObject> O = V->AsObject();
			FLabRow R;
			R.Name = O->GetStringField(TEXT("name"));
			R.Id = -3000 - I;
			R.TypeId = O->HasField(TEXT("type")) ? int64(O->GetNumberField(TEXT("type"))) : -9000 - I;
			if (O->HasField(TEXT("kit")))   // the row's own body: a lab-only type routed to it (the live kit choice is untouched)
			{
				const TSoftObjectPtr<UHrotPersonKit> K{ FSoftObjectPath(O->GetStringField(TEXT("kit"))) };
				PersonKitsByType.Add(R.TypeId, K);
				// ⚠ measured 2027-01-01: the lab's kits are routed AFTER the join preload - loaded on demand and held by nothing they were collected, and
				// the Mixamo bodies stood in the T-pose (the live path's U-77 trap, where the police kits are rooted). Held like the preload holds its own
				if (UHrotPersonKit* L = K.LoadSynchronous()) { Preloaded.Add(L); for (const TPair<FName, TObjectPtr<UAnimSequence>>& C : L->Clips) Preloaded.Add(C.Value); }
			}
			R.Kit = O->HasField(TEXT("kit")) ? O->GetStringField(TEXT("kit")) : FString::Printf(TEXT("type %lld"), R.TypeId);
			R.Dis = O->HasField(TEXT("dis")) ? O->GetStringField(TEXT("dis")) : TEXT("3.1.0.130.0.0.70");
			// U-97: the row type's weapon mounts, as HROT's TkbType WeaponSuiteDto gives them: {"mounts": [{"category": "smallarms", "weaponType": "M4_Carbine"}]}
			if (O->HasField(TEXT("mounts")))
			{
				TArray<FString> Cats, Names;
				for (const TSharedPtr<FJsonValue>& MV : O->GetArrayField(TEXT("mounts")))
				{
					const TSharedPtr<FJsonObject> M = MV->AsObject();
					Cats.Add(M->HasField(TEXT("category")) ? M->GetStringField(TEXT("category")).ToLower() : FString(TEXT("smallarms")));
					Names.Add(M->HasField(TEXT("weaponType")) ? M->GetStringField(TEXT("weaponType")) : FString());
				}
				MountCategories.Add(R.TypeId, Cats); MountWeaponTypes.Add(R.TypeId, Names);
			}
			if (O->HasField(TEXT("sex"))) { const FString Sx = O->GetStringField(TEXT("sex")); R.bSex = true; R.Sex = Sx.Equals(TEXT("female"), ESearchCase::IgnoreCase) ? 2 : Sx.Equals(TEXT("male"), ESearchCase::IgnoreCase) ? 1 : 0; }
			const FVector3d At = Vec(O, TEXT("at"));
			R.P = FVector3d(At.X, At.Y, 0);
			R.Heading = FMath::DegreesToRadians(O->HasField(TEXT("heading")) ? O->GetNumberField(TEXT("heading")) : 0.0);
			for (const TSharedPtr<FJsonValue>& SV : O->GetArrayField(TEXT("states")))
			{
				const TSharedPtr<FJsonObject> S = SV->AsObject();
				FLabStep St;
				auto N = [&](const TCHAR* K, double D) { return S->HasField(K) ? S->GetNumberField(K) : D; };
				St.At = N(TEXT("at"), 0); St.Speed = float(N(TEXT("speed"), 0)); St.Stance = uint8(N(TEXT("stance"), 0)); St.Held = uint8(N(TEXT("held"), 0));
				St.Gesture = uint8(N(TEXT("gesture"), 0)); St.Injury = uint8(N(TEXT("injury"), 0)); St.Carry = uint8(N(TEXT("carry"), 0));
				St.With = S->HasField(TEXT("with")) ? S->GetStringField(TEXT("with")) : FString();
				St.Link = uint8(N(TEXT("link"), 0)); St.LinkOpening = uint8(N(TEXT("opening"), 255)); St.LinkSide = uint8(N(TEXT("side"), 0));
				St.LinkVehicle = S->HasField(TEXT("vehicle")) ? S->GetStringField(TEXT("vehicle")) : FString();
				St.LinkFrom = Vec(S, TEXT("from")); St.LinkTo = Vec(S, TEXT("to")); St.LinkDuration = float(N(TEXT("duration"), 0));
				St.SeatIn = S->HasField(TEXT("seatIn")) ? S->GetStringField(TEXT("seatIn")) : FString(); St.Seat = uint8(N(TEXT("seat"), 255));
				St.HeldLook = uint8(N(TEXT("heldLook"), 0));
				St.TurnDegPerSec = float(N(TEXT("turn"), 0));
				St.Posture = uint8(N(TEXT("posture"), 0));
				R.Steps.Add(St);
			}
			LabRows.Add(R); ++I;
		}
		// U-95: the parked vehicles the crossings go through - each its own lab type, drawn by its kit, its doors NAMED as HROT's type names them
		// ({"doors": {"<opening id>": <slot FL 0 .. RR 3>}}), so the IG's own door-name path runs
		if (J->HasField(TEXT("vehicles")))
			for (const TSharedPtr<FJsonValue>& V : J->GetArrayField(TEXT("vehicles")))
			{
				const TSharedPtr<FJsonObject> O = V->AsObject();
				FLabRow R; R.bVehicle = true;
				R.Name = O->GetStringField(TEXT("name")); R.Id = -3000 - I; R.TypeId = O->HasField(TEXT("type")) ? int64(O->GetNumberField(TEXT("type"))) : -9000 - I;
				R.Kit = O->HasField(TEXT("kit")) ? O->GetStringField(TEXT("kit")) : FString();   // U-102: none = drawn by its DIS (a weapon item)
				// ⚠ measured 2027-01-01: a bare package path ("/Game/…/DA_City_vehicle03_Car") named no object - the kit never loaded, no vehicle was drawn
				if (!R.Kit.IsEmpty())
				{
					if (!R.Kit.Contains(TEXT("."))) R.Kit += TEXT(".") + FPackageName::GetShortName(R.Kit);
					KitsByType.Add(R.TypeId, TSoftObjectPtr<UHrotVehicleKit>(FSoftObjectPath(R.Kit)));
					if (UHrotVehicleKit* L = KitsByType[R.TypeId].LoadSynchronous()) Preloaded.Add(L);
				}
				// U-102: a hand weapon item, as its TkbType says it (its mount's WeaponType, a hand Look)
				if (O->HasField(TEXT("handWeapon"))) { HandWeaponTypes.Add(R.TypeId); MountWeaponTypes.Add(R.TypeId, { O->GetStringField(TEXT("handWeapon")) }); MountCategories.Add(R.TypeId, { TEXT("smallarms") }); }
				// U-104: a vehicle row's (an item's) mounts and its type name, as its TkbType gives them - a placed charge, an unknown category
				if (O->HasField(TEXT("mounts")))
				{
					TArray<FString> Cats, Names;
					for (const TSharedPtr<FJsonValue>& MV : O->GetArrayField(TEXT("mounts")))
					{
						const TSharedPtr<FJsonObject> M = MV->AsObject();
						Cats.Add(M->HasField(TEXT("category")) ? M->GetStringField(TEXT("category")).ToLower() : FString(TEXT("smallarms")));
						Names.Add(M->HasField(TEXT("weaponType")) ? M->GetStringField(TEXT("weaponType")) : FString());
					}
					MountCategories.Add(R.TypeId, Cats); MountWeaponTypes.Add(R.TypeId, Names);
				}
				if (O->HasField(TEXT("typeName"))) TypeNames.Add(R.TypeId, O->GetStringField(TEXT("typeName")));
				if (O->HasField(TEXT("doors")))
					for (const TPair<FString, TSharedPtr<FJsonValue>>& D : O->GetObjectField(TEXT("doors"))->Values)
						DoorSlots.FindOrAdd(R.TypeId).Add(FCString::Atoi(*D.Key), int32(D.Value->AsNumber()));
				R.Dis = O->HasField(TEXT("dis")) ? O->GetStringField(TEXT("dis")) : TEXT("1.1.0.81.10.0.0");
				// U-96: its light groups on, as HROT names them (DPS_TkbType) and switches them (VehicleLook.LightMask): {"lights": ["Nav", "AntiCollision"]}
				if (O->HasField(TEXT("lights")))
				{
					TArray<FName> Kinds; for (const TSharedPtr<FJsonValue>& L : O->GetArrayField(TEXT("lights"))) Kinds.Add(FName(*L->AsString()));
					LightGroupKinds.Add(R.TypeId, Kinds); R.LightMask = Kinds.Num() >= 32 ? 0xFFFFFFFFu : (1u << Kinds.Num()) - 1u;
				}
				const FVector3d At = Vec(O, TEXT("at")); R.P = FVector3d(At.X, At.Y, 0);
				R.Heading = FMath::DegreesToRadians(O->HasField(TEXT("heading")) ? O->GetNumberField(TEXT("heading")) : 0.0);
				FLabStep St; R.Steps.Add(St);
				// U-104: an animal ("animal": true, its DIS names the family) - walking at "speed" m/s from "walkAt" s, else standing
				R.bAnimal = O->HasField(TEXT("animal")) && O->GetBoolField(TEXT("animal"));
				if (R.bAnimal && O->HasField(TEXT("speed"))) { FLabStep W; W.At = O->HasField(TEXT("walkAt")) ? O->GetNumberField(TEXT("walkAt")) : 0.0; W.Speed = float(O->GetNumberField(TEXT("speed"))); R.Steps.Add(W); }
				LabRows.Add(R); ++I;
			}
		// U-97: rounds in flight - {"name", "type", "shape" (DPS MunitionShape number), "typeName" (as its TkbType record), "length" m, "at" [x, y, z above the ground], "vel" [vx, vy, vz]}
		if (J->HasField(TEXT("rounds")))
			for (const TSharedPtr<FJsonValue>& V : J->GetArrayField(TEXT("rounds")))
			{
				const TSharedPtr<FJsonObject> O = V->AsObject();
				FLabRow R; R.bRound = true;
				R.Name = O->GetStringField(TEXT("name")); R.Id = -3000 - I; R.TypeId = int64(O->GetNumberField(TEXT("type")));
				FRoundLook& L = RoundLooks.FindOrAdd(R.TypeId);
				L.Shape = uint8(O->HasField(TEXT("shape")) ? O->GetNumberField(TEXT("shape")) : 0);
				L.Length = float(O->HasField(TEXT("length")) ? O->GetNumberField(TEXT("length")) : 0);
				if (O->HasField(TEXT("typeName"))) TypeNames.Add(R.TypeId, O->GetStringField(TEXT("typeName")));
				R.P = Vec(O, TEXT("at")); R.RoundV = Vec(O, TEXT("vel"));
				R.Kit = TEXT("round"); R.Dis = TEXT("2.9.0.0.0.0.0");
				FLabStep St; R.Steps.Add(St);
				LabRows.Add(R); ++I;
			}
		if (J->HasField(TEXT("pictures")))
			for (const TSharedPtr<FJsonValue>& V : J->GetArrayField(TEXT("pictures")))
			{
				const TSharedPtr<FJsonObject> O = V->AsObject();
				FLabPicture P; P.At = O->GetNumberField(TEXT("at")); P.Name = O->GetStringField(TEXT("name"));
				P.Eye = Vec(O, TEXT("eye"), FVector3d(0, 0, 1.7)); P.Look = Vec(O, TEXT("look"), FVector3d(0, 0, 1.0));
				LabPictures.Add(P);
			}
		// ⚠ measured 2027-01-01: taken one at a time in FILE order, an idle picture waited behind a later walk one - the bodies had walked away
		LabPictures.StableSort([](const FLabPicture& A, const FLabPicture& B) { return A.At < B.At; });
		LabT0 = Real; LabLast = Real;
		UE_LOG(LogHrotLab, Display, TEXT("lab: %d rows, %d pictures, %.0f s, report %s"), LabRows.Num(), LabPictures.Num(), LabSeconds, *LabOut);
	}
	if (LabState < 0) return false;
	// ⚠ measured 2027-01-01: on the wall clock the whole 18 s passed in ~9 frames (the level and the bodies load) - the pictures and checks saw
	// bodies not yet spawned or not yet animated. ⇒ the lab's time runs on FRAMES: every body is spawned at t 0 and held there for LabWarmFrames,
	// then the time advances by the frame's delta, at most 1/30 s (a slow frame is not a jump in the script)
	const double Dt = ++LabFrames <= LabWarmFrames ? 0.0 : FMath::Clamp(Real - LabLast, 0.0, 1.0 / 30.0);
	LabLast = Real;
	LabTime += Dt;
	const double T = LabTime;
	Clock.OnSample(T, Real);   // the IG's clock runs on the lab's time (no HROT sample will come)
	for (FLabRow& R : LabRows)
	{
		const FLabStep* S = nullptr;
		for (const FLabStep& X : R.Steps) if (X.At <= T) S = &X;
		if (!S) continue;
		FEnt& E = Ents.FindOrAdd(R.Id);
		if (!E.bHasEntity)
		{
			// ⚠ measured 2027-01-01 (test town): the level's ground is not at z 0 - the bodies stood under it. On the ground under its start
			R.P.Z = LabGroundM(R.P.X, R.P.Y) + (R.bRound ? R.P.Z : 0.0);   // a round: its height above the ground
			UE_LOG(LogHrotLab, Display, TEXT("lab: %s at (%.1f, %.1f, %.2f) m"), *R.Name, R.P.X, R.P.Y, R.P.Z);
			if (bLabMarkers)   // a control: an engine cube beside the body's start - does the capture draw the place at all?
				if (UStaticMesh* Cube = LoadObject<UStaticMesh>(nullptr, TEXT("/Engine/BasicShapes/Cube.Cube")))
					if (AStaticMeshActor* M = GetWorld()->SpawnActor<AStaticMeshActor>(EnuMToUnreal(FVector(R.P.X, R.P.Y - 0.8, R.P.Z + 0.25)), FRotator::ZeroRotator))
					{ M->GetStaticMeshComponent()->SetMobility(EComponentMobility::Movable); M->GetStaticMeshComponent()->SetStaticMesh(Cube); M->SetActorScale3D(FVector(0.5)); }
			E.bHasEntity = true; E.Domain = R.bVehicle ? SimNetGateway_Protocol_DdsPlayer_DomainGround : SimNetGateway_Protocol_DdsPlayer_DomainPerson;
			if (R.bAnimal) { E.Domain = SimNetGateway_Protocol_DdsPlayer_DomainAnimal; E.bHasAnimal = true; }
			E.TypeId = R.TypeId; E.Dis = R.Dis; E.Name = R.Name;
			if (R.bSex) { E.Sex = R.Sex; E.bHasAppearance = true; }
			E.bHasPerson = !R.bVehicle;
		}
		if (R.bRound)
		{
			if (!E.bRound) { E.bRound = true; E.MunitionType = R.TypeId; E.Domain = SimNetGateway_Protocol_DdsPlayer_DomainMunition; E.bHasPerson = false; }
			R.P += R.RoundV * Dt;
			FHrotDpsTrackPoint K; K.T = Clock.Now(Real); K.P = R.P; K.Q = FQuat4d::Identity; K.V = R.RoundV;
			E.Track = K; E.Shown = HrotDpsMotion::Extrapolate(K, K.T); E.BlendStart = -1; E.bHasState = true;
			if (!E.Actor.IsValid()) SpawnIfReady(R.Id, E);
			continue;
		}
		if (R.bVehicle)
		{
			const FVector3d VFwd(FMath::Cos(R.Heading), FMath::Sin(R.Heading), 0);
			if (R.bAnimal && S->Speed > 0) R.P += VFwd * double(S->Speed) * Dt;   // U-104: an animal walks
			FHrotDpsTrackPoint K; K.T = Clock.Now(Real); K.P = R.P; K.Q = FQuat4d(FVector3d::UnitZ(), R.Heading); K.V = R.bAnimal ? VFwd * double(S->Speed) : FVector3d::ZeroVector;
			E.Track = K; E.Shown = HrotDpsMotion::Extrapolate(K, K.T); E.BlendStart = -1; E.bHasState = true;
			if (!E.Actor.IsValid()) SpawnIfReady(R.Id, E);
			if (E.Actor.IsValid() && E.LightMask != R.LightMask) { E.LightMask = R.LightMask; ApplyLights(E); }
			continue;
		}
		R.Heading += FMath::DegreesToRadians(double(S->TurnDegPerSec)) * Dt;   // U-104: a turn on the spot
		const FVector3d Fwd(FMath::Cos(R.Heading), FMath::Sin(R.Heading), 0);
		const FLabRow* With = nullptr;
		for (const FLabRow& O : LabRows) if (!S->With.IsEmpty() && O.Name == S->With) With = &O;
		if (With && S->Carry == HrotDpsPeople::CarryRoleCarried) R.P = With->P;   // HROT puts the carried man on his carrier
		else R.P += Fwd * double(S->Speed) * Dt;
		HrotDpsPeople::FIn& P = E.Person;
		// U-95: a crossing through a parked vehicle's door - started once (LinkStart on the IG clock, as HROT stamps it), its door opened with it
		const FLabRow* Veh = nullptr;
		for (const FLabRow& O : LabRows) if (S->Link && O.bVehicle && O.Name == S->LinkVehicle) Veh = &O;
		const int32 StepIndex = int32(S - R.Steps.GetData());
		if (Veh && R.LinkStep != StepIndex)
		{
			R.LinkStep = StepIndex;
			const FVector3d VF(FMath::Cos(Veh->Heading), FMath::Sin(Veh->Heading), 0), VL(-VF.Y, VF.X, 0);
			auto World = [&](const FVector3d& L) { return Veh->P + VF * L.X + VL * L.Y + FVector3d(0, 0, L.Z); };
			P.LinkKind = S->Link; P.LinkOpeningId = S->LinkOpening; P.LinkSide = S->LinkSide; P.LinkVehicleId = Veh->Id;
			P.LinkFrom = World(S->LinkFrom); P.LinkTo = World(S->LinkTo); P.LinkStart = Clock.Now(Real); P.LinkDuration = S->LinkDuration;
			R.P = S->Link == HrotDpsPeople::LinkEnterVehicle ? P.LinkFrom : P.LinkTo;
			if (FEnt* VE = Ents.Find(Veh->Id)) { FEnt::FOpenIn& Q = VE->Opens.FindOrAdd(S->LinkOpening); Q.Target = 1.f; Q.ChangedAt = P.LinkStart; Q.Seconds = 1.f; }
			UE_LOG(LogHrotLab, Display, TEXT("lab: %s crosses %s's door %d (%s) over %.1f s"), *R.Name, *Veh->Name, int32(S->LinkOpening),
				S->Link == HrotDpsPeople::LinkEnterVehicle ? TEXT("in") : TEXT("out"), S->LinkDuration);
		}
		else if (!Veh && S->Link != 0 && S->Link != HrotDpsPeople::LinkEnterVehicle && S->Link != HrotDpsPeople::LinkExitVehicle)
		{
			// U-104: a crossing in the WORLD (a ladder, a climb: "from" / "to" in world m) - as HROT sends it (measured live 2027-01-02, the window rescue: his
			// SimTransform moves along the path's line on the ground, z 0, while LinkTraversal carries its ends)
			if (R.LinkStep != StepIndex)
			{
				R.LinkStep = StepIndex;
				P.LinkKind = S->Link; P.LinkFrom = S->LinkFrom; P.LinkTo = S->LinkTo; P.LinkStart = Clock.Now(Real); P.LinkDuration = S->LinkDuration; P.LinkVehicleId = 0;
				UE_LOG(LogHrotLab, Display, TEXT("lab: %s crosses (kind %d) over %.1f s"), *R.Name, int32(S->Link), S->LinkDuration);
			}
			const double A = FMath::Clamp((Clock.Now(Real) - P.LinkStart) / FMath::Max(0.1, double(P.LinkDuration)), 0.0, 1.0);
			R.P = FVector3d(FMath::Lerp(P.LinkFrom.X, P.LinkTo.X, A), FMath::Lerp(P.LinkFrom.Y, P.LinkTo.Y, A), R.P.Z);
		}
		else if (!Veh && S->Link == 0 && P.LinkKind != 0) { P.LinkKind = 0; P.LinkOpeningId = 255; P.LinkSide = 0; P.LinkVehicleId = 0; P.LinkDuration = 0; R.LinkStep = -1; }
		// U-96: seated in a lab vehicle - on it, as HROT puts a seated man at his vehicle
		const FLabRow* SeatIn = nullptr;
		for (const FLabRow& O : LabRows) if (!S->SeatIn.IsEmpty() && O.bVehicle && O.Name == S->SeatIn) SeatIn = &O;
		E.SeatVehicleId = SeatIn ? SeatIn->Id : 0; E.SeatIndex = SeatIn ? S->Seat : 255;
		E.Person.bInSeat = SeatIn != nullptr;   // as HROT's PersonState says it (the live handler sets it from SeatVehicleId)
		if (SeatIn) R.P = SeatIn->P;
		if (E.Board) R.Boardings.Add(E.Board->Role);
		P.Stance = P.TargetStance = P.StanceFrom = S->Stance; P.StanceChangedAt = 0;
		P.Held = S->Held; P.HeldLook = S->HeldLook; P.Posture = S->Posture; P.Gesture = S->Gesture; P.Injury = S->Injury; P.CarryRole = S->Carry;
		E.CarryOtherId = With ? With->Id : 0;
		FHrotDpsTrackPoint K;
		// ⚠ measured 2027-01-01: stamped with the LAB's time, the track was extrapolated from the IG clock's time (anchored to real time, ~10 s ahead
		// after the warm-up) - the walkers were drawn 14 m on. Stamped with the IG clock's NOW: the pose is exactly the lab's
		const double Now = Clock.Now(Real);
		K.T = Now; K.P = R.P; K.Q = FQuat4d(FVector3d::UnitZ(), R.Heading); K.V = Fwd * double(S->Speed);
		E.Track = K; E.Shown = HrotDpsMotion::Extrapolate(K, Now); E.BlendStart = -1; E.bHasState = true;
		if (!E.Actor.IsValid()) SpawnIfReady(R.Id, E);
		// ⚠ measured 2027-01-01: a body the GAME camera does not render does not update its animation (the engine's default) - the lab's pictures are
		// scene captures, so bodies off the main view never took their first clip (the instance's clip NONE: the reference pose). Set EVERY frame: the
		// Mixamo bodies' parts are merged into a NEW mesh component after the spawn (ApplyPerson's MergeBodyParts), which a spawn-time setting missed
		if (AActor* A = E.Actor.Get())
		{
			TInlineComponentArray<USkeletalMeshComponent*> Sk(A);
			for (USkeletalMeshComponent* C : Sk) C->VisibilityBasedAnimTickOption = EVisibilityBasedAnimTickOption::AlwaysTickPoseAndRefreshBones;
		}
	}
	if (!LabPendingName.IsEmpty() && LabFrames >= LabPendingFrame && LabTarget)
	{
		UKismetRenderingLibrary::ExportRenderTarget(GetWorld(), LabTarget, LabShots, FString::Printf(TEXT("lab-%s.png"), *LabPendingName));
		LabPendingName.Reset();
	}
	// one picture at a time (the one render target): the next waits until the last is written
	if (LabPendingName.IsEmpty() && LabFrames > LabWarmFrames && LabPictureNext < LabPictures.Num() && LabPictures[LabPictureNext].At <= T)
		LabPicture(LabPictures[LabPictureNext++]);
	if (T >= LabSeconds && LabState == 1 && LabPendingName.IsEmpty() && LabPictureNext >= LabPictures.Num()) { LabState = 2; LabReport(); FPlatformMisc::RequestExit(false); }
	return true;
}

// what the live pose check measured on a lab body (PoseCheck calls this every 0.5 s while the lab runs)
void UHrotDpsWorld::LabRecord(const FEnt& E, const FString& Clip, bool bT, bool bTilt, float Tilt, const FVector& Pelvis)
{
	for (FLabRow& R : LabRows)
		if (Ents.Find(R.Id) == &E)
		{
			++R.Checks; R.TPose += bT; R.Tilted += bTilt; R.MaxTilt = FMath::Max(R.MaxTilt, Tilt); R.Clips.Add(Clip); R.Pelvis = Pelvis;
			if (E.Person.CarryRole == HrotDpsPeople::CarryRoleCarried && E.CarryOtherId != 0)
				for (const FLabRow& C : LabRows)
					if (C.Id == E.CarryOtherId && !C.Pelvis.IsZero()) R.MaxCarryGapCm = FMath::Max(R.MaxCarryGapCm, float(FVector::Dist2D(Pelvis, C.Pelvis)));
		}
}

void UHrotDpsWorld::LabPicture(const FLabPicture& P)
{
	UWorld* W = GetWorld();
	if (!W) return;
	if (!LabTarget)
	{
		LabTarget = UKismetRenderingLibrary::CreateRenderTarget2D(W, 1600, 900, RTF_RGBA8_SRGB);
		LabCapture = W->SpawnActor<ASceneCapture2D>();
		if (LabCapture)
		{
			USceneCaptureComponent2D* C = LabCapture->GetCaptureComponent2D();
			C->TextureTarget = LabTarget; C->bCaptureEveryFrame = false; C->bCaptureOnMovement = false;
			C->CaptureSource = ESceneCaptureSource::SCS_FinalColorLDR; C->FOVAngle = 60.f;
		}
	}
	if (!LabCapture || !LabTarget) return;
	const double G = LabGroundM(P.Look.X, P.Look.Y);   // eye and look heights are above the ground under the look point
	const FVector Eye = EnuMToUnreal(FVector(P.Eye.X, P.Eye.Y, P.Eye.Z + G)), Look = EnuMToUnreal(FVector(P.Look.X, P.Look.Y, P.Look.Z + G));
	LabCapture->SetActorLocationAndRotation(Eye, (Look - Eye).Rotation());
	// ⚠ measured 2027-01-01: exported in the same frame the capture was asked for, every picture was BLACK (the render thread draws it later;
	// a just-spawned capture is not registered yet) ⇒ captured now, exported LabExportDelay frames later (LabTick)
	LabCapture->GetCaptureComponent2D()->CaptureSceneDeferred();
	LabPendingName = P.Name; LabPendingFrame = LabFrames + 2;
	for (const FLabRow& R : LabRows)   // what the picture should see: each body where it is now
		if (const FEnt* E = Ents.Find(R.Id))
			if (const AActor* A = E->Actor.Get())
			{
				const FBox B = A->GetComponentsBoundingBox(true);
				UE_LOG(LogHrotLab, Display, TEXT("lab:   %s at %s hidden %d bounds %s .. %s, %.0f m from the eye"), *R.Name, *A->GetActorLocation().ToString(),
					int32(A->IsHidden()), *B.Min.ToString(), *B.Max.ToString(), FVector::Dist(A->GetActorLocation(), Eye) / 100.0);
			}
			else { const FEnt* NE = Ents.Find(R.Id); UE_LOG(LogHrotLab, Display, TEXT("lab:   %s has no body (%s)"), *R.Name, NE ? *NE->DrawnAs : TEXT("no entity")); }
	UE_LOG(LogHrotLab, Display, TEXT("lab: picture %s at %.1f s (frame %d)"), *P.Name, P.At, LabFrames);
}

void UHrotDpsWorld::LabReport()
{
	TSharedRef<FJsonObject> Root = MakeShared<FJsonObject>();
	TArray<TSharedPtr<FJsonValue>> Rows;
	int32 Bad = 0;
	for (const FLabRow& R : LabRows)
	{
		TSharedRef<FJsonObject> O = MakeShared<FJsonObject>();
		const FEnt* E = Ents.Find(R.Id);
		O->SetStringField(TEXT("name"), R.Name); O->SetStringField(TEXT("kit"), R.Kit);
		{ TArray<TSharedPtr<FJsonValue>> Bs; for (const FString& B : R.Boardings) Bs.Add(MakeShared<FJsonValueString>(B)); O->SetArrayField(TEXT("boardings"), Bs); }
		O->SetStringField(TEXT("drawnKit"), E && E->Kit.IsValid() ? E->Kit->GetName() : TEXT("none"));
		if (const AActor* A = E ? E->Actor.Get() : nullptr)   // where the body really is, and whether anything of it is drawn
		{
			int32 Shown = 0, Meshes = 0;
			TInlineComponentArray<UPrimitiveComponent*> Prims(A);
			for (const UPrimitiveComponent* C : Prims) { ++Meshes; Shown += C->IsVisible() && !C->bHiddenInGame; }
			O->SetStringField(TEXT("actorAt"), A->GetActorLocation().ToString());
			O->SetStringField(TEXT("wantAt"), EnuMToUnreal(FVector(R.P)).ToString());
			O->SetBoolField(TEXT("hidden"), A->IsHidden()); O->SetNumberField(TEXT("meshes"), Meshes); O->SetNumberField(TEXT("meshesShown"), Shown);
		}
		O->SetNumberField(TEXT("checks"), R.Checks); O->SetNumberField(TEXT("tpose"), R.TPose); O->SetNumberField(TEXT("tilted"), R.Tilted);
		O->SetNumberField(TEXT("maxTilt"), FMath::RoundToFloat(R.MaxTilt * 10.f) / 10.f);
		if (R.MaxCarryGapCm > 0) O->SetNumberField(TEXT("maxCarryGapCm"), FMath::RoundToFloat(R.MaxCarryGapCm));
		TArray<TSharedPtr<FJsonValue>> Clips;
		for (const FString& C : R.Clips) Clips.Add(MakeShared<FJsonValueString>(C));
		O->SetArrayField(TEXT("clips"), Clips);
		const bool bFail = R.Checks == 0 || R.TPose > 0;
		O->SetBoolField(TEXT("ok"), !bFail); Bad += bFail;
		Rows.Add(MakeShared<FJsonValueObject>(O));
	}
	Root->SetArrayField(TEXT("rows"), Rows);
	Root->SetNumberField(TEXT("failed"), Bad);
	FString Text;
	FJsonSerializer::Serialize(Root, TJsonWriterFactory<>::Create(&Text));
	FFileHelper::SaveStringToFile(Text, *LabOut);
	UE_LOG(LogHrotLab, Display, TEXT("lab: report %s - %d rows, %d failed"), *LabOut, LabRows.Num(), Bad);
}
