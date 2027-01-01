// CE-11089 — HROT's HitMarks drawn on our skeleton (see HrotDpsHitMarks.h)
#include "HrotDpsHitMarks.h"
#include "HrotDpsSubsystem.h"
#include "HrotDpsClient.h"
#include "HrotDpsWorld.h"
#include "HrotDpsNative.h"   // the DDS headers inside THIRD_PARTY_INCLUDES (a bare include broke a unity chunk, 2026-12-12)
#include "Engine/Engine.h"
#include "Engine/World.h"
#include "Engine/StaticMesh.h"
#include "Components/SkinnedMeshComponent.h"
#include "Components/StaticMeshComponent.h"
#include "Components/DecalComponent.h"
#include "HrotRuntimeLibrary.h"
#include "Materials/MaterialInterface.h"
#include "Materials/MaterialInstanceDynamic.h"
#include "HrotVehicle.h"
#include "Components/PrimitiveComponent.h"

DEFINE_LOG_CATEGORY_STATIC(LogHrotHitMarks, Log, All);

/** a drawn mark and what hangs on it (a vehicle hole's dark centre on its ring) */
static void KillMark(USceneComponent* Cm)
{
	TArray<USceneComponent*> Kids; Cm->GetChildrenComponents(true, Kids);
	for (USceneComponent* K : Kids) if (K) K->DestroyComponent();
	Cm->DestroyComponent();
}

namespace HrotMark
{
	// HROT's standing figure (PersonBody.Tables.g.cs, StandingAtEase), metres: the half-extents across a limb (its Y, Z) and the torso / head boxes
	static const FVector TorsoHalf(0.12, 0.2, 0.28), HeadHalf(0.105, 0.1, 0.12);
	static double LimbRadiusM(EPart P)
	{
		switch (P)
		{
		case EPart::ThighL: case EPart::ThighR: return 0.07;
		case EPart::ShinL: case EPart::ShinR: return 0.065;
		case EPart::UpperArmL: case EPart::UpperArmR: return 0.055;
		default: return 0.05;   // a forearm
		}
	}
	// HROT's Facing (the armour model's faces, read in the BODY frame): Front, Side, Rear, Top, Bottom
	enum : uint8 { FaceFront = 0, FaceSide = 1, FaceRear = 2, FaceTop = 3, FaceBottom = 4 };

	const TArray<FName>& JointBones()
	{
		static const TArray<FName> B = { TEXT("pelvis"), TEXT("neck_01"), TEXT("head"), TEXT("thigh_l"), TEXT("thigh_r"), TEXT("calf_l"), TEXT("calf_r"), TEXT("foot_l"),
			TEXT("foot_r"), TEXT("upperarm_l"), TEXT("upperarm_r"), TEXT("lowerarm_l"), TEXT("lowerarm_r"), TEXT("hand_l"), TEXT("hand_r") };
		return B;
	}

	FName BoneOf(EPart P)
	{
		switch (P)
		{
		case EPart::Head: return TEXT("head");
		case EPart::Torso: return TEXT("spine_03");
		case EPart::UpperArmL: return TEXT("upperarm_l");
		case EPart::ForearmL: return TEXT("lowerarm_l");
		case EPart::UpperArmR: return TEXT("upperarm_r");
		case EPart::ForearmR: return TEXT("lowerarm_r");
		case EPart::ThighL: return TEXT("thigh_l");
		case EPart::ShinL: return TEXT("calf_l");
		case EPart::ThighR: return TEXT("thigh_r");
		case EPart::ShinR: return TEXT("calf_r");
		default: return NAME_None;
		}
	}

	FPlace Place(EPart Part, const FVector& Local, uint8 Face, const FJoints& J, double Scale)
	{
		FPlace Out;
		const double M = 100.0 * Scale;   // HROT metres -> our cm
		// the body's frame from the bones (any pose): up pelvis -> neck, left hip to hip, front = up x left
		const FVector Up = (J.Neck - J.Pelvis).GetSafeNormal();
		FVector Left = J.ThighL - J.ThighR; Left -= Up * (Left | Up); Left = Left.GetSafeNormal();
		if (Up.IsNearlyZero() || Left.IsNearlyZero()) return Out;
		const FVector Front = Up ^ Left;
		const FVector X = FVector(FMath::Clamp(Local.X, -0.5, 0.5), FMath::Clamp(Local.Y, -0.5, 0.5), FMath::Clamp(Local.Z, -0.5, 0.5));
		auto Dominant = [&X](const FVector& Ax, const FVector& Ay, const FVector& Az)   // the face the point lies on (the axis nearest ±0.5)
		{
			const FVector A = X.GetAbs();
			return A.X >= A.Y && A.X >= A.Z ? Ax * FMath::Sign(X.X) : A.Y >= A.Z ? Ay * FMath::Sign(X.Y) : Az * FMath::Sign(X.Z);
		};
		if (Part == EPart::Torso || Part == EPart::Head)
		{
			// the body frame (x front, y left, z up): the torso box from the hips to the neck's base, the head's centred a little above the head bone
			const FVector& H = Part == EPart::Torso ? TorsoHalf : HeadHalf;
			const FVector Centre = Part == EPart::Torso ? FMath::Lerp(J.Pelvis, J.Neck, 0.5) : J.Head + Up * (0.04 * M);
			const FVector Along = Part == EPart::Torso ? (J.Neck - J.Pelvis) * X.Z : Up * (X.Z * 2.0 * H.Z * M);
			Out.Point = Centre + Front * (X.X * 2.0 * H.X * M) + Left * (X.Y * 2.0 * H.Y * M) + Along;
			Out.Normal = Dominant(Front, Left, Up);
			if (Out.Normal.IsNearlyZero()) Out.Normal = Front;
			Out.bOk = true;
			return Out;
		}
		// a limb: along it by x (from the joint to the next); round it on the side the round ENTERED (HROT's face, the body frame) - the arm's box turns
		// with the pose (its Y / Z are not the body's), the face is stated in the body's frame
		FVector A, B; bool bLeft = true;
		switch (Part)
		{
		case EPart::ThighL: A = J.ThighL; B = J.CalfL; break;
		case EPart::ShinL: A = J.CalfL; B = J.FootL; break;
		case EPart::ThighR: A = J.ThighR; B = J.CalfR; bLeft = false; break;
		case EPart::ShinR: A = J.CalfR; B = J.FootR; bLeft = false; break;
		case EPart::UpperArmL: A = J.UpperArmL; B = J.LowerArmL; break;
		case EPart::ForearmL: A = J.LowerArmL; B = J.HandL; break;
		case EPart::UpperArmR: A = J.UpperArmR; B = J.LowerArmR; bLeft = false; break;
		case EPart::ForearmR: A = J.LowerArmR; B = J.HandR; bLeft = false; break;
		default: return Out;
		}
		const FVector U = (B - A).GetSafeNormal();
		if (U.IsNearlyZero()) return Out;
		const FVector Axis = FMath::Lerp(A, B, X.X + 0.5);
		const FVector Outer = bLeft ? Left : -Left;   // "Side": the limb's outer side
		FVector Dir = Face == FaceFront ? Front : Face == FaceRear ? -Front : Face == FaceTop ? Up : Face == FaceBottom ? -Up : Outer;
		FVector N = Dir - U * (Dir | U);
		if (N.SizeSquared() < 0.04) { N = Outer - U * (Outer | U); }   // the face runs along the limb (a raised arm hit from above): its outer side
		if (N.IsNearlyZero()) N = Front - U * (Front | U);
		if (N.IsNearlyZero()) return Out;
		N.Normalize();
		Out.Point = Axis + N * (LimbRadiusM(Part) * M); Out.Normal = N; Out.bOk = true;
		return Out;
	}

	FMarkLook LookOf(EKind Kind, bool bFresh)
	{
		FMarkLook L;
		const FLinearColor Fresh(0.42f, 0.015f, 0.015f), Old(0.16f, 0.02f, 0.015f);
		switch (Kind)
		{
		case EKind::Fragment: L.SizeCm = 6; L.Colour = bFresh ? Fresh : Old; break;
		case EKind::Burn: L.SizeCm = 16; L.Colour = FLinearColor(0.035f, 0.03f, 0.025f); break;
		case EKind::Arrow: L.SizeCm = 45; L.Colour = FLinearColor(0.25f, 0.17f, 0.08f); L.bShaft = true; break;
		case EKind::Bolt: L.SizeCm = 28; L.Colour = FLinearColor(0.12f, 0.1f, 0.08f); L.bShaft = true; break;
		default: L.SizeCm = 9; L.Colour = bFresh ? Fresh : Old; break;   // a bullet, a penetration
		}
		return L;
	}
}



UHrotDpsHitMarks* UHrotDpsHitMarks::Get(const UObject* WorldContext)
{
	const UWorld* W = WorldContext ? WorldContext->GetWorld() : nullptr;
	return W ? W->GetSubsystem<UHrotDpsHitMarks>() : nullptr;
}

void UHrotDpsHitMarks::Connect()
{
	if (Subs.Num()) return;
	UHrotDpsSubsystem* Dps = GEngine ? GEngine->GetEngineSubsystem<UHrotDpsSubsystem>() : nullptr;
	if (!Dps || !Dps->IsRunning()) return;
	FHrotDpsClient& C = Dps->Client();
	C.Refresh(TEXT("DPS_HitMarks"));   // TransientLocal STATE: a fresh reader per world, so a joiner gets every body's ring (U-18r)
	Subs.Add({ TEXT("DPS_HitMarks"), C.Subscribe(TEXT("DPS_HitMarks"), [this](const FHrotDpsSample& S)
	{
		const auto& D = *static_cast<const SimNetGateway_Protocol_DdsPlayer_HitMarks*>(S.Data);
		if (!S.bValid) { if (FBody* B = Bodies.Find(D.EntityId)) { Clear(*B); Bodies.Remove(D.EntityId); } return; }   // disposed with the entity
		FBody& B = Bodies.FindOrAdd(D.EntityId);
		B.Marks.Reset();
		for (uint32 I = 0; I < D.Marks._length; ++I)
		{
			const auto& M = D.Marks._buffer[I];
			B.Marks.Add({ M.Seq, HrotMark::EPart(M.Part), FVector(M.X, M.Y, M.Z), M.Face, HrotMark::EKind(M.Kind), uint8(M.Frame), FVector(M.BodyX, M.BodyY, M.BodyZ),
				FVector(M.DirX, M.DirY, M.DirZ) });
		}
		B.bDirty = true;
		UE_LOG(LogHrotHitMarks, Display, TEXT("entity %d: %d marks (next %d)"), D.EntityId, B.Marks.Num(), D.NextSeq);
	}) });
	// CE-11113: a round that struck a unit is a Detonation with its TargetId - its direction is the ray a vehicle's new hole is snapped along
	Subs.Add({ TEXT("DPS_Detonation"), C.Subscribe(TEXT("DPS_Detonation"), [this](const FHrotDpsSample& S)
	{
		if (!S.bValid) return;
		const auto& D = *static_cast<const SimNetGateway_Protocol_DdsPlayer_Detonation*>(S.Data);
		const FVector Along = FVector(D.Velocity.X, -D.Velocity.Y, D.Velocity.Z).GetSafeNormal();   // HROT (x, y left, z) -> UE (x, y right, z)
		if (D.TargetId && !Along.IsNearlyZero()) LastShot.Add(D.TargetId, { Along, FPlatformTime::Seconds() });
	}) });
}

void UHrotDpsHitMarks::Clear(FBody& B)
{
	for (TPair<int32, FDrawn>& It : B.Drawn) if (USceneComponent* Cm = It.Value.Comp.Get()) KillMark(Cm);
	B.Drawn.Reset();
}

void UHrotDpsHitMarks::Tick(float)
{
	for (TPair<int32, FBody>& It : Bodies)
	{
		FBody& B = It.Value;
		if (B.Drawn.Num() && !B.On.IsValid()) B.bDirty = true;   // the actor went (a kit swap, a respawn): draw them again on the new one
		if (B.bDirty) Apply(It.Key, B);
	}
}

void UHrotDpsHitMarks::Apply(int32 EntityId, FBody& B)
{
	const UHrotDpsWorld* W = UHrotDpsWorld::Get(this);
	AActor* A = W ? W->ActorOf(EntityId) : nullptr;
	if (!A) return;   // not spawned yet - stays dirty, drawn when it is
	if (B.On.Get() != A) { Clear(B); B.On = A; }
	B.bDirty = false;
	for (const FMark& M : B.Marks) if (M.Frame != 0 || uint8(M.Part) > uint8(HrotMark::EPart::ShinR)) { ApplyVehicle(EntityId, B, A); return; }   // CE-11113
	// the figure: a skinned mesh with the mannequin's joints (a soldier's merged "Base", a crowd figure's body)
	USkinnedMeshComponent* K = nullptr;
	TInlineComponentArray<USkinnedMeshComponent*> Ks(A);
	for (USkinnedMeshComponent* C : Ks)
		if (C && C->GetBoneIndex(TEXT("pelvis")) != INDEX_NONE && C->GetBoneIndex(TEXT("neck_01")) != INDEX_NONE && C->GetBoneIndex(TEXT("thigh_l")) != INDEX_NONE) { K = C; break; }
	if (!K)
	{
		if (!B.bLoggedNoBones) { B.bLoggedNoBones = true; UE_LOG(LogHrotHitMarks, Warning, TEXT("entity %d (%s): no figure with the mannequin's joints - its %d marks are not drawn"), EntityId, *A->GetName(), B.Marks.Num()); }
		return;
	}
	HrotMark::FJoints J;
	FVector* Slots[] = { &J.Pelvis, &J.Neck, &J.Head, &J.ThighL, &J.ThighR, &J.CalfL, &J.CalfR, &J.FootL, &J.FootR, &J.UpperArmL, &J.UpperArmR, &J.LowerArmL, &J.LowerArmR, &J.HandL, &J.HandR };
	const TArray<FName>& Names = HrotMark::JointBones();
	for (int32 I = 0; I < Names.Num(); ++I) *Slots[I] = K->GetBoneLocation(Names[I]);   // world space (a missing bone reads the component's origin)
	// the newest three are fresh (HM-2)
	TArray<int32> Seqs; for (const FMark& M : B.Marks) Seqs.Add(M.Seq);
	Seqs.Sort([](int32 X, int32 Y) { return X > Y; });
	TSet<int32> Fresh; for (int32 I = 0; I < FMath::Min(3, Seqs.Num()); ++I) Fresh.Add(Seqs[I]);
	// gone from the ring: removed
	for (auto It = B.Drawn.CreateIterator(); It; ++It)
		if (!Seqs.Contains(It.Key())) { if (USceneComponent* Cm = It.Value().Comp.Get()) KillMark(Cm); It.RemoveCurrent(); }
	static UMaterialInterface* Plain = HrotLoadRooted<UMaterialInterface>(TEXT("/Engine/BasicShapes/BasicShapeMaterial.BasicShapeMaterial"));   // rooted (a plain static dangles)
	static UMaterialInterface* Spot = HrotLoadRooted<UMaterialInterface>(TEXT("/Game/Hrot/Fx/M_HrotBloodMark.M_HrotBloodMark"));   // scripts/unreal/hrot_shotfx_assets.py
	static UStaticMesh* Cyl = HrotLoadRooted<UStaticMesh>(TEXT("/Engine/BasicShapes/Cylinder.Cylinder"));
	const double Scale = FMath::Max(0.1, K->GetComponentScale().Z);
	for (const FMark& M : B.Marks)
	{
		const bool bFresh = Fresh.Contains(M.Seq);
		const HrotMark::FMarkLook L = HrotMark::LookOf(M.Kind, bFresh);
		if (FDrawn* Was = B.Drawn.Find(M.Seq); Was && Was->Comp.IsValid())
		{
			if (Was->bFresh != bFresh)   // aged: darker
			{
				UMaterialInstanceDynamic* Mi = nullptr;
				if (UDecalComponent* Dc = Cast<UDecalComponent>(Was->Comp.Get())) Mi = Cast<UMaterialInstanceDynamic>(Dc->GetDecalMaterial());
				else if (UStaticMeshComponent* Sm = Cast<UStaticMeshComponent>(Was->Comp.Get())) Mi = Cast<UMaterialInstanceDynamic>(Sm->GetMaterial(0));
				if (Mi) Mi->SetVectorParameterValue(TEXT("Color"), L.Colour);
				Was->bFresh = bFresh;
			}
			continue;
		}
		const FName Bone = HrotMark::BoneOf(M.Part);
		if (Bone.IsNone() || K->GetBoneIndex(Bone) == INDEX_NONE) continue;
		const HrotMark::FPlace P = HrotMark::Place(M.Part, M.Local, M.Face, J, Scale);
		if (!P.bOk) continue;
		USceneComponent* Made = nullptr;
		if (!L.bShaft)
		{
			// a spot: a DECAL projected into the body along the hit, so it lands on whatever the figure wears there (the vest, the pack, the sleeve
			// stand 5-15 cm outside HROT's part box - a flat disc on the box was hidden inside them, measured live 2026-12-05). The projection box
			// reaches from 4 cm inside the part's surface to 20 cm outside it: short of the part's far side (>= 11 cm away), so it marks one side only
			if (!Spot) continue;
			UDecalComponent* Dc = NewObject<UDecalComponent>(A);
			Dc->SetupAttachment(K, Bone);
			UMaterialInstanceDynamic* Mi = UMaterialInstanceDynamic::Create(Spot, Dc);
			Mi->SetVectorParameterValue(TEXT("Color"), L.Colour);
			Dc->SetDecalMaterial(Mi);
			const double Half = L.SizeCm * Scale * 0.5;
			Dc->DecalSize = FVector(12.0, Half, Half);   // X = the projection's half-depth
			Dc->SetFadeScreenSize(0.f);                  // a small spot is not culled at distance
			Dc->RegisterComponent();
			Dc->SetWorldLocationAndRotation(P.Point + P.Normal * 8.0, FRotationMatrix::MakeFromX(-P.Normal).ToQuat());   // X points INTO the body
			Made = Dc;
		}
		else
		{
			// an arrow / a bolt: a shaft standing out of the surface along the hit (the cylinder: 100 cm across and tall, its axis Z)
			UStaticMesh* Arrow = HrotMark::ArrowMesh();
			if (!Cyl && !Arrow) continue;
			UStaticMeshComponent* Cm = NewObject<UStaticMeshComponent>(A);
			Cm->SetMobility(EComponentMobility::Movable);
			Cm->SetStaticMesh(Arrow ? Arrow : Cyl);
			Cm->SetCollisionEnabled(ECollisionEnabled::NoCollision);
			Cm->SetCastShadow(false);
			Cm->SetupAttachment(K, Bone);
			Cm->RegisterComponent();
			if (Arrow)   // U-97 (user: "some rods when arrow is poking from body - replace please"): the arrow, its point in, SizeCm of it standing out
				Cm->SetWorldLocationAndRotation(P.Point + P.Normal * (L.SizeCm - HrotMark::ArrowLengthCm * 0.5), FRotationMatrix::MakeFromX(-P.Normal).ToQuat());
			else
			{
				Cm->SetWorldLocationAndRotation(P.Point + P.Normal * (L.SizeCm * 0.5), FRotationMatrix::MakeFromZ(P.Normal).ToQuat());
				Cm->SetWorldScale3D(FVector(0.009, 0.009, L.SizeCm / 100.0));
				if (Plain) { UMaterialInstanceDynamic* Mi = UMaterialInstanceDynamic::Create(Plain, Cm); Mi->SetVectorParameterValue(TEXT("Color"), L.Colour); Cm->SetMaterial(0, Mi); }
			}
			Made = Cm;
		}
		B.Drawn.Add(M.Seq, { Made, bFresh });
		UE_LOG(LogHrotHitMarks, Display, TEXT("entity %d: drew mark %d (part %u, kind %u, face %u) on %s at %s, normal %s"), EntityId, M.Seq, uint8(M.Part), uint8(M.Kind), M.Face, *Bone.ToString(), *P.Point.ToString(), *P.Normal.ToString());
	}
}

namespace HrotMark
{
	/** a hole on a vehicle (CE-11113), drawn by M_HrotHole: the plane's size (cm), the hole's share of its radius (0 = a scorch, no hole), the look
	 *  (M_HrotHole's Style: 0 tin - the paint flaked off round a bent bare-steel lip, 1 glass - a crushed star with cracks, 3 scorch) and its tint.
	 *  The user, 2026-12-15: "make them bigger ... where the paint goes off when the tin is bent", and a different hole in the glass */
	struct FHoleLook { double SizeCm = 7.0, HoleFrac = 0.15; int32 Style = 0; FLinearColor Tint = FLinearColor(0.42f, 0.41f, 0.39f); bool bShaft = false; };
	static FHoleLook HoleOf(EKind Kind, bool bGlass)
	{
		FHoleLook L;
		switch (Kind)
		{
		case EKind::Fragment: L.SizeCm = 5.0; L.HoleFrac = 0.17; break;
		case EKind::Penetration: L.SizeCm = 22; L.HoleFrac = 0.35; L.Style = 3; L.Tint = FLinearColor(0.05f, 0.045f, 0.04f); return L;   // an AT round: a scorched crater
		case EKind::Burn: L.SizeCm = 30; L.HoleFrac = 0; L.Style = 3; L.Tint = FLinearColor(0.025f, 0.022f, 0.02f); return L;
		case EKind::Arrow: case EKind::Bolt: L.bShaft = true; return L;
		default: break;
		}
		if (bGlass) { L.Style = 1; L.SizeCm = Kind == EKind::Fragment ? 12.0 : 20.0; L.HoleFrac = 0.07; }
		return L;
	}
}

void UHrotDpsHitMarks::ApplyVehicle(int32 EntityId, FBody& B, AActor* A)
{
	// gone from the ring: removed
	TSet<int32> Seqs; for (const FMark& M : B.Marks) Seqs.Add(M.Seq);
	for (auto It = B.Drawn.CreateIterator(); It; ++It)
		if (!Seqs.Contains(It.Key())) { if (USceneComponent* Cm = It.Value().Comp.Get()) KillMark(Cm); It.RemoveCurrent(); }
	static UMaterialInterface* Plain = HrotLoadRooted<UMaterialInterface>(TEXT("/Engine/BasicShapes/BasicShapeMaterial.BasicShapeMaterial"));
	static UStaticMesh* Cyl = HrotLoadRooted<UStaticMesh>(TEXT("/Engine/BasicShapes/Cylinder.Cylinder"));   // 100 cm across and tall, centred, axis Z
	static UStaticMesh* Sheet = HrotLoadRooted<UStaticMesh>(TEXT("/Engine/BasicShapes/Plane.Plane"));      // 100 x 100 cm, facing +Z
	static UMaterialInterface* HoleMat = HrotLoadRooted<UMaterialInterface>(TEXT("/Game/Hrot/Fx/M_HrotHole.M_HrotHole"));   // scripts/unreal/hrot_shotfx_assets.py
	if (!Cyl || !Plain || !Sheet || !HoleMat) return;
	const AHrotVehicle* V = Cast<AHrotVehicle>(A);
	// the frames, unscaled: the body (the actor: HROT's position, on the ground), the turret (its pivot, turned) and the gun (its trunnion, turned + elevated)
	const FTransform Body(A->GetActorQuat(), A->GetActorLocation());
	auto Frame = [&](uint8 F) -> FTransform
	{
		const USceneComponent* T = V ? V->Turret.Get() : nullptr;
		const USceneComponent* G = V ? V->Gun.Get() : nullptr;
		if (F == 3 && G) return FTransform(G->GetComponentQuat(), G->GetComponentLocation());
		if ((F == 2 || F == 3) && T)   // HROT's turret origin is its pivot ON THE GROUND PLANE: ours is at the turret ring - drop it to the body's ground
		{
			const double Up = Body.InverseTransformPosition(T->GetComponentLocation()).Z;
			return FTransform(T->GetComponentQuat(), T->GetComponentLocation() - T->GetComponentQuat().GetUpVector() * Up);
		}
		return Body;
	};
	TArray<UPrimitiveComponent*> Prims; SurfacesOf(A, Prims);   // T-100: a parked car's mesh is a child actor's (the obstacle draws it as the traffic kit)
	FBox Bounds(ForceInit); for (const UPrimitiveComponent* C : Prims) if (C->IsVisible()) Bounds += C->Bounds.GetBox();
	if (!Bounds.IsValid) Bounds = A->GetComponentsBoundingBox(false, true);
	const FShot* Shot = LastShot.Find(EntityId);
	const bool bShotFresh = Shot && FPlatformTime::Seconds() - Shot->At < 5.0;
	FCollisionQueryParams Q(TEXT("HrotHole"), true); Q.bReturnFaceIndex = true;
	for (const FMark& M : B.Marks)
	{
		if (B.Drawn.Contains(M.Seq)) continue;
		if (M.Frame == 0) { B.Drawn.Add(M.Seq, { nullptr, false }); continue; }   // a part the plan has no point for: nothing to place (HROT sent no metres)
		const FTransform F = Frame(M.Frame);
		const FVector P = F.TransformPosition(FVector(M.Metres.X, -M.Metres.Y, M.Metres.Z) * 100.0);
		// T-100 (CE-11119): HROT states the round's travel in the mark's frame - the hole goes where that ray meets our mesh (from 0.5 m before HROT's
		// point, up to 1 m along). No surface on it: drawn at HROT's point, as the guide says (its warning shows where HROT's car and ours differ)
		const FVector Dir = F.TransformVectorNoScale(FVector(M.Dir.X, -M.Dir.Y, M.Dir.Z)).GetSafeNormal();
		FHitResult Best; double BestD = TNumericLimits<double>::Max();
		bool bAlong = false, bAtPoint = false;
		if (!Dir.IsNearlyZero())
		{
			if (ProjectAlong(Prims, P, Dir, Best)) { bAlong = true; BestD = FVector::Dist(Best.ImpactPoint, P); }
			else bAtPoint = true;   // a grazing round (along a car's side) runs past our surface: the nearest surface within 20 cm below, else HROT's point
		}
		// an older mark (no direction): the round's own direction (a mark just made), then from outside toward the vehicle's centre, then straight down
		TArray<FVector, TInlineAllocator<3>> Rays;
		const bool bGrazing = bAtPoint;
		if (!bAlong)
		{
			if (bShotFresh && M.Seq == B.Marks.Last().Seq) Rays.Add(Shot->Along);
			FVector In = Bounds.GetCenter() - P; In.Z *= 0.35;   // mostly sideways: a car is long and low
			if (!In.IsNearlyZero()) Rays.Add(In.GetSafeNormal());
			Rays.Add(FVector(0, 0, -1));
			for (const FVector& Along : Rays)
			{
				const FVector From = P - Along * 300.0, To = P + Along * 300.0;
				for (UPrimitiveComponent* C : Prims)
				{
					if (!C || !C->IsVisible() || C->GetCollisionEnabled() == ECollisionEnabled::NoCollision) continue;
					FHitResult H;
					if (!C->LineTraceComponent(H, From, To, Q)) continue;
					const double D = FVector::Dist(H.ImpactPoint, P);
					if (D < BestD) { BestD = D; Best = H; }
				}
				if (BestD < 60.0) break;   // a surface near HROT's point: taken; else the next ray
			}
			if (bGrazing)
			{
				if (Best.GetComponent() && BestD <= 20.0) bAtPoint = false;   // snapped onto our paint
				else
				{
					BestD = 0; Best = FHitResult(); Best.ImpactPoint = P; Best.ImpactNormal = -Dir;
					UE_LOG(LogHrotHitMarks, Warning, TEXT("entity %d (%s): mark %d (frame %u at %s m, along %s) met no surface of ours along the round nor within 20 cm - drawn at HROT's point"),
						EntityId, *A->GetName(), M.Seq, M.Frame, *M.Metres.ToString(), *M.Dir.ToString());
				}
			}
		}
		if (!bAtPoint && (BestD > 150.0 || !Best.GetComponent()))
		{
			++Unplaced; B.Drawn.Add(M.Seq, { nullptr, false });
			UE_LOG(LogHrotHitMarks, Warning, TEXT("entity %d (%s): mark %d (part %u, frame %u at %s m) found no surface of ours within 1.5 m - not drawn"), EntityId, *A->GetName(), M.Seq,
				uint8(M.Part), M.Frame, *M.Metres.ToString());
			continue;
		}
		USceneComponent* On = bAtPoint ? A->GetRootComponent() : Best.GetComponent();
		FString MatName;
		if (!bAtPoint) MatName = HrotMark::HitMaterialName(Best);
		const bool bGlass = HrotMark::SurfaceOf(MatName) == HrotMark::ESurface::Glass;
		const HrotMark::FHoleLook L = HrotMark::HoleOf(M.Kind, bGlass);
		const FVector N = Best.ImpactNormal.GetSafeNormal();
		const FQuat Rot = FRotationMatrix::MakeFromZ(N).ToQuat();
		auto Part = [&](UStaticMesh* Mesh, const FVector& Scale, double Proud) -> UStaticMeshComponent*
		{
			UStaticMeshComponent* C = NewObject<UStaticMeshComponent>(A);
			C->SetMobility(EComponentMobility::Movable);
			C->SetStaticMesh(Mesh);
			C->SetCollisionEnabled(ECollisionEnabled::NoCollision);
			C->SetCastShadow(false);
			C->bReceivesDecals = false;
			C->SetupAttachment(On);
			C->RegisterComponent();
			C->SetWorldLocationAndRotation(Best.ImpactPoint + N * Proud, Rot);
			C->SetWorldScale3D(Scale);
			return C;
		};
		USceneComponent* Made = nullptr;
		if (L.bShaft)   // an arrow / a bolt stuck in the body, along the surface normal
		{
			const HrotMark::FMarkLook S = HrotMark::LookOf(M.Kind, false);
			if (UStaticMesh* Arrow = HrotMark::ArrowMesh())   // U-97: the arrow model, its point into the surface
			{
				UStaticMeshComponent* C = Part(Arrow, FVector::OneVector, 0.0);
				C->SetWorldLocationAndRotation(Best.ImpactPoint + N * (S.SizeCm - HrotMark::ArrowLengthCm * 0.5), FRotationMatrix::MakeFromX(-N).ToQuat());
				Made = C;
			}
			else
			{
				UStaticMeshComponent* C = Part(Cyl, FVector(0.01, 0.01, S.SizeCm / 100.0), S.SizeCm * 0.5);
				UMaterialInstanceDynamic* Mi = UMaterialInstanceDynamic::Create(Plain, C); Mi->SetVectorParameterValue(TEXT("Color"), S.Colour); C->SetMaterial(0, Mi);
				Made = C;
			}
		}
		else   // the hole: a Plane just proud of the surface, M_HrotHole's ragged centre and chipped ring
		{
			UStaticMeshComponent* C = Part(Sheet, FVector(L.SizeCm / 100.0, L.SizeCm / 100.0, 1.0), 0.15);
			UMaterialInstanceDynamic* Mi = UMaterialInstanceDynamic::Create(HoleMat, C);
			Mi->SetVectorParameterValue(TEXT("Color"), L.Tint);
			Mi->SetScalarParameterValue(TEXT("HoleFrac"), L.HoleFrac);
			Mi->SetScalarParameterValue(TEXT("Style"), float(L.Style));
			C->SetMaterial(0, Mi);
			C->SetRelativeRotation(C->GetRelativeRotation().Quaternion() * FQuat(FVector::UpVector, FMath::FRandRange(0.0, 2.0 * PI)));   // turned at random: no two alike
			Made = C;
		}
		B.Drawn.Add(M.Seq, { Made, false });
		UE_LOG(LogHrotHitMarks, Display, TEXT("entity %d: hole %d (part %u, kind %u, frame %u at %s m%s) on %s (%s) %.0f cm from HROT's point%s"), EntityId, M.Seq, uint8(M.Part), uint8(M.Kind), M.Frame,
			*M.Metres.ToString(), bAlong ? TEXT(", projected along HROT's direction") : bGrazing && !bAtPoint ? TEXT(", grazing: snapped to the nearest surface") : bAtPoint ? TEXT(", at HROT's point") : Rays.Num() == 3 ? TEXT(", along the round") : TEXT(""), *On->GetName(), *MatName, BestD, bGlass ? TEXT(" (glass)") : TEXT(""));
	}
}

namespace HrotMark
{
	UStaticMesh* ArrowMesh()
	{
		static UStaticMesh* M = HrotLoadRooted<UStaticMesh>(TEXT("/Game/Hrot/Munitions/Arrow/SM_Arrow_Gun.SM_Arrow_Gun"));   // U-97: 75 cm, point +X, centred
		return M;
	}

	FString HitMaterialName(const FHitResult& H)
	{
		UPrimitiveComponent* C = H.GetComponent();
		if (!C) return FString();
		int32 Section = 0;
		UMaterialInterface* M = H.FaceIndex >= 0 ? C->GetMaterialFromCollisionFaceIndex(H.FaceIndex, Section) : nullptr;
		if (!M) M = C->GetMaterial(0);
		if (!M) return FString();
		// the SLOT's name too: the city cars' instances are numbered (MI_vehCar_vehicle02_6), their slots say what they are (veh_windshield)
		const TArray<FName> Slots = C->GetMaterialSlotNames();
		for (int32 I = 0; I < C->GetNumMaterials() && I < Slots.Num(); ++I)
			if (C->GetMaterial(I) == M) return Slots[I].ToString() + TEXT("/") + M->GetName();
		return M->GetName();
	}

	ESurface SurfaceOf(const FString& N)
	{
		auto Has = [&N](const TCHAR* W) { return N.Contains(W, ESearchCase::IgnoreCase); };
		if (Has(TEXT("glass")) || Has(TEXT("window")) || Has(TEXT("windshield")) || Has(TEXT("windscreen"))) return ESurface::Glass;
		if (Has(TEXT("brick"))) return ESurface::Brick;
		if (Has(TEXT("wood")) || Has(TEXT("door")) || Has(TEXT("frame")) || Has(TEXT("plank"))) return ESurface::Wood;
		if (Has(TEXT("concrete")) || Has(TEXT("cement"))) return ESurface::Concrete;
		if (Has(TEXT("plaster")) || Has(TEXT("stucco"))) return ESurface::Plaster;
		return ESurface::Other;
	}
}

void UHrotDpsHitMarks::SurfacesOf(AActor* A, TArray<UPrimitiveComponent*>& Out)
{
	if (!A) return;
	TArray<AActor*> Actors{ A };
	A->GetAllChildActors(Actors, true);
	for (AActor* X : Actors)
	{
		if (!X) continue;
		TInlineComponentArray<UPrimitiveComponent*> Ps(X);
		for (UPrimitiveComponent* C : Ps) if (C) Out.Add(C);
	}
}

bool UHrotDpsHitMarks::ProjectAlong(const TArray<UPrimitiveComponent*>& Prims, const FVector& At, const FVector& Dir, FHitResult& Out)
{
	const FVector From = At - Dir * 50.0, To = From + Dir * 100.0;   // the guide: 0.5 m before, up to 1 m along
	FCollisionQueryParams Q(TEXT("HrotHoleAlong"), true); Q.bReturnFaceIndex = true;
	double BestT = TNumericLimits<double>::Max();
	for (UPrimitiveComponent* C : Prims)
	{
		if (!C || !C->IsVisible() || C->GetCollisionEnabled() == ECollisionEnabled::NoCollision) continue;
		FHitResult H;
		if (!C->LineTraceComponent(H, From, To, Q) || H.bStartPenetrating) continue;   // started INSIDE a collision shape: no surface met (a hull's hit at the start floats the hole)
		const double T = FVector::Dist(H.ImpactPoint, From);   // the FIRST surface the round meets, not the one nearest HROT's point
		if (T < BestT) { BestT = T; Out = H; }
	}
	return BestT < TNumericLimits<double>::Max();
}

FString UHrotDpsHitMarks::Describe(int32 EntityId) const
{
	const FBody* B = Bodies.Find(EntityId);
	if (!B) return TEXT("no marks");
	static const TCHAR* Parts[] = { TEXT("?"), TEXT("Head"), TEXT("Torso"), TEXT("UpperArmL"), TEXT("ForearmL"), TEXT("UpperArmR"), TEXT("ForearmR"), TEXT("ThighL"), TEXT("ShinL"), TEXT("ThighR"), TEXT("ShinR") };
	static const TCHAR* Kinds[] = { TEXT("?"), TEXT("bullet"), TEXT("fragment"), TEXT("burn"), TEXT("penetration"), TEXT("arrow"), TEXT("bolt") };
	FString S = FString::Printf(TEXT("%d marks, %d drawn%s:"), B->Marks.Num(), B->Drawn.Num(), B->On.IsValid() ? TEXT("") : TEXT(" (no actor)"));
	for (const FMark& M : B->Marks)
		S += M.Frame ? FString::Printf(TEXT(" [%d part %u %s frame %u (%.2f %.2f %.2f) m]"), M.Seq, uint8(M.Part), uint8(M.Kind) <= 6 ? Kinds[uint8(M.Kind)] : TEXT("?"), M.Frame, M.Metres.X, M.Metres.Y, M.Metres.Z)
			: FString::Printf(TEXT(" [%d %s %s (%.2f %.2f %.2f) face %u]"), M.Seq, uint8(M.Part) <= 10 ? Parts[uint8(M.Part)] : TEXT("?"), uint8(M.Kind) <= 6 ? Kinds[uint8(M.Kind)] : TEXT("?"),
			M.Local.X, M.Local.Y, M.Local.Z, M.Face);
	return S;
}

TArray<int32> UHrotDpsHitMarks::MarkedIds() const { TArray<int32> Out; Bodies.GetKeys(Out); return Out; }
TArray<FVector> UHrotDpsHitMarks::HolePoses(int32 EntityId) const
{
	TArray<FVector> Out;
	if (const FBody* B = Bodies.Find(EntityId))
		for (const FMark& M : B->Marks)
			if (const FDrawn* D = M.Frame ? B->Drawn.Find(M.Seq) : nullptr)
				if (const USceneComponent* C = D->Comp.Get()) { Out.Add(C->GetComponentLocation()); Out.Add(C->GetUpVector()); }
	return Out;
}

int32 UHrotDpsHitMarks::DrawnCount(int32 EntityId) const { const FBody* B = Bodies.Find(EntityId); return B ? B->Drawn.Num() : 0; }

void UHrotDpsHitMarks::Deinitialize()
{
	if (GEngine)
		if (UHrotDpsSubsystem* Dps = GEngine->GetEngineSubsystem<UHrotDpsSubsystem>())
			for (const TPair<FString, int32>& S : Subs) Dps->Client().Unsubscribe(S.Key, S.Value);
	Subs.Reset();
	for (TPair<int32, FBody>& It : Bodies) Clear(It.Value);
	Bodies.Reset();
	Super::Deinitialize();
}
