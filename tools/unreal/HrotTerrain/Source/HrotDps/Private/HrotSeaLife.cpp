// U-103 — ambient sea life around the view (IG-only). See HrotSeaLife.h.
#include "HrotSeaLife.h"
#include "HrotSoundscape.h"
#include "HrotShotRenderer.h"
#include "Animation/AnimSequence.h"
#include "Components/SkeletalMeshComponent.h"
#include "Engine/SkeletalMesh.h"
#include "Engine/World.h"
#include "GameFramework/Actor.h"
#include "AssetRegistry/AssetRegistryModule.h"
#include "Components/StaticMeshComponent.h"
#include "Engine/StaticMesh.h"
#include "UObject/UObjectIterator.h"

DEFINE_LOG_CATEGORY_STATIC(LogHrotSeaLife, Log, All);

namespace HrotSea
{
	// the "Fish (130)" pack's species by number (its own names: Fish_NNN_<species>) - measured on the pack's node names 2027-01-02
	EKind KindOf(int32 N)
	{
		if ((N >= 1 && N <= 30) || (N >= 65 && N <= 72)) return EKind::Reef;            // clownfish, damsels, tangs, angelfish, butterflyfish, triggerfish, wrasse, puffers, boxfish
		if (N == 52 || N == 108 || N == 109 || (N >= 115 && N <= 120)) return EKind::School;   // snapper, anchovy, sardine, hilsa, pomfret
		if (N == 49 || N == 50 || N == 51 || N == 53 || (N >= 73 && N <= 78)) return EKind::Big;   // tuna, mahi-mahi, barracuda, marlin, sailfish, swordfish, needlefish
		if (N >= 79 && N <= 84) return EKind::Shark;
		if (N >= 85 && N <= 90) return EKind::Ray;
		if (N >= 91 && N <= 94) return EKind::Eel;
		if (N >= 95 && N <= 100) return EKind::Deep;                                       // oarfish, anglerfish
		if ((N >= 101 && N <= 104) || (N >= 124 && N <= 126)) return EKind::Crawler;         // crabs, prawns, shrimp
		if (N >= 127 && N <= 130) return EKind::Cephalopod;                                  // squid, octopus
		return EKind::None;                                                                  // fresh water (koi, goldfish, trout, salmon, crayfish …), snails
	}

	void KindsAt(double D, TArray<EKind>& K, TArray<float>& W)
	{
		K.Reset(); W.Reset();
		auto Add = [&](EKind E, float Weight) { K.Add(E); W.Add(Weight); };
		if (D < -1.5) return;                                  // inland: nothing
		if (D < 0.3) { Add(EKind::Crawler, 1.f); return; }     // the beach and the surf line: crabs
		Add(EKind::Crawler, 1.5f); Add(EKind::Cephalopod, D < 30 ? 0.7f : 0.2f);
		if (D < 15) { Add(EKind::Reef, 5.f); Add(EKind::Eel, D > 1 ? 0.6f : 0.f); }
		if (D > 1) Add(EKind::Ray, 0.9f);
		if (D > 2) Add(EKind::School, 3.f);
		if (D > 6) { Add(EKind::Big, 0.8f); Add(EKind::Shark, 0.25f); }
		if (D > 40) Add(EKind::Deep, 1.f);
	}

	struct FKindLook { double MinM, MaxM, SpeedMS; bool bBottom; int32 Group; };
	static FKindLook LookOf(EKind K)
	{
		switch (K)
		{
		case EKind::Reef: return { 0.10, 0.30, 0.30, false, 1 };
		case EKind::School: return { 0.15, 0.35, 0.60, false, 9 };
		case EKind::Big: return { 1.00, 2.50, 1.40, false, 1 };
		case EKind::Shark: return { 1.50, 3.50, 0.90, false, 1 };
		case EKind::Ray: return { 0.80, 2.20, 0.50, true, 1 };
		case EKind::Eel: return { 0.80, 1.50, 0.20, true, 1 };
		case EKind::Deep: return { 0.20, 0.40, 0.20, false, 1 };
		case EKind::Crawler: return { 0.12, 0.30, 0.08, true, 1 };
		case EKind::Cephalopod: return { 0.30, 0.80, 0.20, true, 1 };
		default: return { 0.2, 0.3, 0.3, false, 1 };
		}
	}
}

UHrotSeaLife* UHrotSeaLife::Get(const UObject* WorldContext)
{
	const UWorld* W = WorldContext ? WorldContext->GetWorld() : nullptr;
	return W ? W->GetSubsystem<UHrotSeaLife>() : nullptr;
}

void UHrotSeaLife::Catalogue()
{
	bCatalogued = true;
	// every species the split made: /Game/Hrot/Animals/Sea/<S>/<S>/SkeletalMeshes/<S> (+ <S>_Anim) - found by the registry, not a hard list
	IAssetRegistry& Reg = FModuleManager::LoadModuleChecked<FAssetRegistryModule>("AssetRegistry").Get();
	TArray<FAssetData> Found;
	Reg.GetAssetsByPath(TEXT("/Game/Hrot/Animals/Sea"), Found, true);
	for (const FAssetData& A : Found)
	{
		if (A.AssetClassPath.GetAssetName() != TEXT("SkeletalMesh")) continue;
		const FString Name = A.AssetName.ToString();
		if (!Name.StartsWith(TEXT("Fish_"))) continue;
		const HrotSea::EKind K = HrotSea::KindOf(FCString::Atoi(*Name.Mid(5, 3)));
		if (K == HrotSea::EKind::None) continue;
		USkeletalMesh* M = Cast<USkeletalMesh>(A.GetAsset());
		const FString AnimPath = A.PackagePath.ToString() + TEXT("/") + Name + TEXT("_Anim.") + Name + TEXT("_Anim");
		UAnimSequence* An = LoadObject<UAnimSequence>(nullptr, *AnimPath, nullptr, LOAD_NoWarn | LOAD_Quiet);
		if (!M) continue;
		const FVector E = M->GetBounds().BoxExtent;
		FSpecies S; S.Name = Name; S.Mesh = M; S.Anim = An; S.LengthCm = FMath::Max(1.0, 2.0 * FMath::Max3(E.X, E.Y, E.Z));
		HeldMeshes.Add(M); if (An) HeldAnims.Add(An);
		ByKind.FindOrAdd(uint8(K)).Add(Species.Add(S));
	}
	UE_LOG(LogHrotSeaLife, Display, TEXT("sea life: %d species catalogued in %d kinds"), Species.Num(), ByKind.Num());
}

bool UHrotSeaLife::GroundAt(const FVector2D& XY, double& OutZ) const
{
	// the seabed / the beach under a point: the water tiles answer no trace (the soundscape's own measurement), so the first hit is the ground
	UWorld* W = GetWorld();
	FHitResult H; FCollisionQueryParams Q(TEXT("HrotSeaLife"), false);
	if (!W || !W->LineTraceSingleByChannel(H, FVector(XY, 200000.0), FVector(XY, -200000.0), ECC_Visibility, Q)) return false;
	OutZ = H.ImpactPoint.Z;
	return true;
}

void UHrotSeaLife::ScanTiles()
{
	WaterTiles.Reset();
	const UWorld* W = GetWorld();
	for (TObjectIterator<UStaticMeshComponent> It; It; ++It)
	{
		const UStaticMeshComponent* C = *It;
		if (!C || C->GetWorld() != W || !C->IsRegistered()) continue;
		const UStaticMesh* M = C->GetStaticMesh();
		if (!M || !M->GetName().Contains(TEXT("_Water_"))) continue;
		const FBox B = C->Bounds.GetBox();
		WaterTiles.Add(FBox2D(FVector2D(B.Min.X, B.Min.Y), FVector2D(B.Max.X, B.Max.Y)));
	}
	double Km2 = 0;
	for (const FBox2D& B : WaterTiles) Km2 += B.GetArea() / 1e10;   // cm2 -> km2 (the tiles do not overlap: hrot_water_mesh.py's grid)
	const bool bWas = bSea;
	bSea = Km2 >= MinSeaKm2;
	if (bSea != bWas || !bSaidTiles) { bSaidTiles = true; UE_LOG(LogHrotSeaLife, Display, TEXT("sea life: %d water tiles, %.3f km2 - %s"), WaterTiles.Num(), Km2, bSea ? TEXT("a sea") : TEXT("no sea (a pond / a river): no sea life")); }
}

bool UHrotSeaLife::NearWater(const FVector2D& XY, double Cm) const
{
	for (const FBox2D& B : WaterTiles) if (B.ExpandBy(Cm).IsInside(XY)) return true;
	return false;
}

bool UHrotSeaLife::UnderWater(const FVector2D& XY) const
{
	for (const FBox2D& B : WaterTiles) if (B.IsInside(XY)) return true;
	return false;
}

void UHrotSeaLife::Spawn(const FVector& At, HrotSea::EKind Kind, double SeaZ, double GroundZ, int32 Count)
{
	const TArray<int32>* List = ByKind.Find(uint8(Kind));
	if (!List || List->Num() == 0) return;
	const FSpecies& S = Species[(*List)[Rng.RandRange(0, List->Num() - 1)]];
	const HrotSea::FKindLook L = HrotSea::LookOf(Kind);
	const double Yaw = Rng.FRandRange(-180.0, 180.0);
	const bool bLand = GroundZ > SeaZ - 30.0;   // the beach
	for (int32 I = 0; I < Count && Creatures.Num() < MaxAlive + 12; ++I)
	{
		const double LengthCm = Rng.FRandRange(L.MinM, L.MaxM) * 100.0;
		FVector P = At + (I == 0 ? FVector::ZeroVector : FVector(Rng.FRandRange(-250.0, 250.0), Rng.FRandRange(-250.0, 250.0), Rng.FRandRange(-80.0, 80.0)));
		double Z;
		if (bLand || L.bBottom) Z = GroundZ + 3.0;
		else Z = FMath::Clamp(P.Z, GroundZ + 60.0 + LengthCm * 0.3, SeaZ - 60.0);
		if (!bLand && Z > SeaZ - 30.0) continue;   // no room under the surface
		FActorSpawnParameters Sp; Sp.SpawnCollisionHandlingOverride = ESpawnActorCollisionHandlingMethod::AlwaysSpawn;
		AActor* A = GetWorld()->SpawnActor<AActor>(AActor::StaticClass(), FTransform(FRotator(0, Yaw, 0), FVector(P.X, P.Y, Z)), Sp);
		if (!A) continue;
		USkeletalMeshComponent* C = NewObject<USkeletalMeshComponent>(A);
		C->SetSkeletalMeshAsset(S.Mesh); C->SetCollisionEnabled(ECollisionEnabled::NoCollision); C->SetCastShadow(false);
		C->SetRelativeScale3D(FVector(LengthCm / S.LengthCm));
		A->SetRootComponent(C); C->RegisterComponent(); A->AddInstanceComponent(C);
		A->SetActorLocationAndRotation(FVector(P.X, P.Y, Z), FRotator(0, Yaw, 0));   // a bare actor has no root at spawn: its place is set once the mesh is it
		if (S.Anim) { C->PlayAnimation(S.Anim, true); C->SetPlayRate(Rng.FRandRange(0.8f, 1.2f)); C->SetPosition(Rng.FRandRange(0.f, S.Anim->GetPlayLength())); }
		FCreature Cr; Cr.Actor = A; Cr.Kind = Kind; Cr.Yaw = Cr.WantYaw = Yaw + Rng.FRandRange(-10.0, 10.0);
		Cr.Speed = L.SpeedMS * 100.0 * Rng.FRandRange(0.7, 1.3) * (bLand ? 0.6 : 1.0);
		Cr.Z = Cr.WantZ = Z; Cr.GroundZ = GroundZ; Cr.bBottom = L.bBottom || bLand; Cr.bLand = bLand;
		Cr.NextTurnAt = Now + Rng.FRandRange(2.0, 7.0);
		Creatures.Add(Cr);
	}
}

void UHrotSeaLife::Move(FCreature& C, float Dt, double SeaZ)
{
	AActor* A = C.Actor.Get();
	if (!A) return;
	if (Now >= C.NextTurnAt) { C.WantYaw = C.Yaw + Rng.FRandRange(-70.0, 70.0); C.NextTurnAt = Now + Rng.FRandRange(3.0, 8.0);
		if (!C.bBottom) C.WantZ = FMath::Clamp(C.Z + Rng.FRandRange(-120.0, 120.0), C.GroundZ + 60.0, SeaZ - 60.0); }
	const double Turn = 35.0 * Dt;   // deg/s: a fish turns smoothly
	C.Yaw += FMath::Clamp(FMath::FindDeltaAngleDegrees(C.Yaw, C.WantYaw), -Turn, Turn);
	const FVector Fwd = FRotator(0, C.Yaw, 0).Vector();
	FVector P = A->GetActorLocation() + Fwd * C.Speed * Dt;
	if (Now >= C.NextGroundAt)
	{
		C.NextGroundAt = Now + 0.5;
		double G;
		if (GroundAt(FVector2D(P.X, P.Y), G))
		{
			const bool bWater = G < SeaZ - 30.0 && UnderWater(FVector2D(P.X, P.Y));
			// a swimmer turns back from the shallows, a crab from deep water or inland - never out of its habitat
			const bool bOut = C.bLand ? (G < SeaZ - 60.0 || G > SeaZ + 150.0 || !NearWater(FVector2D(P.X, P.Y), 2500.0)) : (!bWater || G > SeaZ - (C.bBottom ? 40.0 : 120.0));
			if (bOut) { C.WantYaw = C.Yaw + 180.0 + Rng.FRandRange(-40.0, 40.0); C.Yaw += 90.0 * Dt; P = A->GetActorLocation(); }
			else C.GroundZ = G;
		}
	}
	if (C.bBottom) C.Z = C.GroundZ + 3.0;
	else { C.Z += FMath::Clamp(C.WantZ - C.Z, -20.0 * Dt, 20.0 * Dt); C.Z = FMath::Clamp(C.Z, C.GroundZ + 40.0, SeaZ - 40.0); }
	P.Z = C.Z;
	A->SetActorLocationAndRotation(P, FRotator(0, C.Yaw, 0));
}

void UHrotSeaLife::Tick(float Dt)
{
	Now += Dt;
	UHrotSoundscape* Sc = UHrotSoundscape::Get(this);
	const UHrotShotRenderer* R = UHrotShotRenderer::Get(GetWorld());
	double SeaZ = 0;
	if (!Sc || !R || !Sc->SeaLevel(SeaZ)) return;   // a level with no sea: nothing
	if (!bCatalogued)
	{
		Catalogue();
		// the lab's close-up: HROT_SEA_NEAR=<m> puts the life within that range of the view (a picture can only judge what it is near)
		const FString Near = FPlatformMisc::GetEnvironmentVariable(TEXT("HROT_SEA_NEAR"));
		if (!Near.IsEmpty()) { RadiusCm = FMath::Max(200.0, FCString::Atod(*Near) * 100.0); KeepCm = RadiusCm * 2.0; }
	}
	if (Species.Num() == 0) return;
	if (Now >= NextTilesAt) { ScanTiles(); NextTilesAt = Now + (WaterTiles.Num() ? 30.0 : 5.0); }   // (streaming can add tiles)
	if (WaterTiles.Num() == 0 || !bSea) { for (FCreature& C : Creatures) if (C.Actor.IsValid()) C.Actor->Destroy(); Creatures.Reset(); return; }
	const FVector View = R->ViewLocation();
	// recycle what the view has left; move the rest
	for (int32 I = Creatures.Num() - 1; I >= 0; --I)
	{
		AActor* A = Creatures[I].Actor.Get();
		if (!A || FVector::DistSquared2D(A->GetActorLocation(), View) > KeepCm * KeepCm) { if (A) A->Destroy(); Creatures.RemoveAtSwap(I); continue; }
		Move(Creatures[I], Dt, SeaZ);
	}
	// top up: a few tries a tick at random points around the view (not right under it: they appear out of sight)
	if (Now < NextSpawnAt || Creatures.Num() >= MaxAlive) return;
	NextSpawnAt = Now + 0.2;
	TArray<HrotSea::EKind> Kinds; TArray<float> Weights;
	for (int32 Try = 0; Try < 4 && Creatures.Num() < MaxAlive; ++Try)
	{
		const double Ang = Rng.FRandRange(0.0, 2.0 * PI), Dist = Rng.FRandRange(RadiusCm * 0.35, RadiusCm);
		const FVector2D XY(View.X + FMath::Cos(Ang) * Dist, View.Y + FMath::Sin(Ang) * Dist);
		double G;
		if (!GroundAt(XY, G)) continue;
		if (G < SeaZ - 30.0 && !UnderWater(XY)) continue;   // dry lowland below the sea level: no water over it
		if (G >= SeaZ - 30.0 && !NearWater(XY, 2500.0)) continue;   // U-104: the beach is only a shore - within 25 m of the water
		HrotSea::KindsAt((SeaZ - G) / 100.0, Kinds, Weights);
		if (Kinds.Num() == 0) continue;
		float Sum = 0; for (float W : Weights) Sum += W;
		float Pick = Rng.FRandRange(0.f, Sum); int32 K = 0;
		for (; K < Kinds.Num() - 1 && Pick > Weights[K]; ++K) Pick -= Weights[K];
		const HrotSea::FKindLook L = HrotSea::LookOf(Kinds[K]);
		const double Z = FMath::Lerp(G, SeaZ, Rng.FRandRange(0.2, 0.8));
		Spawn(FVector(XY, Z), Kinds[K], SeaZ, G, L.Group > 1 ? Rng.RandRange(L.Group - 3, L.Group + 3) : 1);
	}
	if (!bSaid && Creatures.Num() >= 10)
	{
		bSaid = true;
		int32 OnBeach = 0, Playing = 0;
		for (const FCreature& C : Creatures)
		{
			OnBeach += C.bLand ? 1 : 0;
			const USkeletalMeshComponent* K = C.Actor.IsValid() ? Cast<USkeletalMeshComponent>(C.Actor->GetRootComponent()) : nullptr;
			Playing += (K && K->IsPlaying()) ? 1 : 0;
		}
		UE_LOG(LogHrotSeaLife, Display, TEXT("sea life: %d creatures around the view %s (sea level %.0f cm, %d water tiles): %d on the beach, %d playing their swim"),
			Creatures.Num(), *View.ToCompactString(), SeaZ, WaterTiles.Num(), OnBeach, Playing);
		for (int32 I = 0; I < FMath::Min(6, Creatures.Num()); ++I)
			if (const AActor* A = Creatures[I].Actor.Get())
				UE_LOG(LogHrotSeaLife, Display, TEXT("sea life:   kind %d at %s, seabed %.0f cm"), int32(Creatures[I].Kind), *A->GetActorLocation().ToCompactString(), Creatures[I].GroundZ);
	}
}
