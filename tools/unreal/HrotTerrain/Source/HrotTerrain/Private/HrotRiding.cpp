// CE-4651 (U-17j) — see the header.
#include "HrotRiding.h"
#include "Misc/PackageName.h"
#include "Animation/AnimSequence.h"
#include "Components/SkeletalMeshComponent.h"
#include "Engine/SkeletalMesh.h"

#include "Components/SkeletalMeshComponent.h"
#include "GameFramework/Actor.h"
#include "HrotAnimal.h"
#include "HrotPersonAnimInstance.h"
#include "HrotVehicle.h"

TArray<FHrotSeat> UHrotRiding::SeatsOf(AActor* Mount)
{
	if (const AHrotAnimal* A = Cast<AHrotAnimal>(Mount); A && A->Kind) return A->Kind->Seats;
	if (const AHrotVehicle* V = Cast<AHrotVehicle>(Mount); V && V->Kit) return V->Kit->Seats;
	return {};
}

bool UHrotRiding::SitOn(AActor* Rider, AActor* Mount, int32 Seat, float BodyYawDeg, float BodyZCm)
{
	if (!Rider || !Mount) return false;
	const TArray<FHrotSeat> Seats = SeatsOf(Mount);
	if (!Seats.IsValidIndex(Seat)) return false;
	const FHrotSeat& S = Seats[Seat];
	// the component the seat rides on: the animal's skinned body at the bone, else the mount's root
	USceneComponent* Parent = Mount->GetRootComponent();
	if (AHrotVehicle* V = Cast<AHrotVehicle>(Mount); V && V->Lift) Parent = V->Lift;   // riders rise and fall with the beat
	FName Socket = NAME_None;
	if (const AHrotAnimal* A = Cast<AHrotAnimal>(Mount); A && !S.Bone.IsNone() && A->Body && A->Body->DoesSocketExist(S.Bone))
	{
		Parent = A->Body; Socket = S.Bone;
	}
	if (!Parent) return false;
	// ⭐ placed in the MOUNT's frame (upright, facing its way) at the bone's position, then attached keeping that world transform —
	// so it follows the bone (the stride) from there, whatever the bone's own axes are
	const FTransform MountX = Mount->GetActorTransform();
	// ⚠ measured (U-18i, live): a horse is the stag at ×1.15 (UHrotDpsWorld::AnimalScales) and the rider sat 15 % too low, legs under the
	// belly — the seat is part of the mount's BODY, so its offset scales with the mount (TransformVector, not …NoScale)
	const FVector At = (Socket.IsNone() ? MountX.GetLocation() : Parent->GetSocketLocation(Socket)) + MountX.TransformVector(S.Offset.GetLocation())
		+ MountX.GetRotation().RotateVector(FVector(0, 0, BodyZCm));   // U-75: his body's origin, unscaled (a body offset is not the mount's)
	const FQuat Rot = MountX.GetRotation() * S.Offset.GetRotation() * FQuat(FVector::UpVector, FMath::DegreesToRadians(BodyYawDeg));
	Rider->DetachFromActor(FDetachmentTransformRules::KeepWorldTransform);
	Rider->SetActorLocationAndRotation(At, Rot);
	Rider->AttachToComponent(Parent, FAttachmentTransformRules::KeepWorldTransform, Socket);
	if (S.Pose)
		if (UHrotPersonState* P = Rider->FindComponentByClass<UHrotPersonState>())
		{
			P->BaseAnim = OwnClip(Rider, S.Pose); P->bBaseLoops = true; P->UpperAnim = nullptr;   // U-71: his body's own copy (a foreign skeleton laid him flat)
			P->ApplyAnimation();
		}
	return true;
}

UAnimSequence* UHrotRiding::OwnClip(AActor* Rider, UAnimSequence* Clip)
{
	if (!Rider || !Clip) return Clip;
	TArray<USkeletalMeshComponent*> Bodies; Rider->GetComponents<USkeletalMeshComponent>(Bodies);
	const USkeletalMesh* Mesh = nullptr;
	for (const USkeletalMeshComponent* B : Bodies) if (B && B->GetSkeletalMeshAsset()) { Mesh = B->GetSkeletalMeshAsset(); break; }
	const USkeleton* Skel = Mesh ? Mesh->GetSkeleton() : nullptr;
	if (!Skel || Clip->GetSkeleton() == Skel) return Clip;
	// /Game/Hrot/People/Doctor/SK_Doctor -> /Game/Hrot/People/Anims_Doctor/<clip>
	const FString MeshDir = FPackageName::GetLongPackagePath(Mesh->GetPackage()->GetName());
	const FString Parent = FPackageName::GetLongPackagePath(MeshDir), Leaf = FPackageName::GetShortName(MeshDir);
	const FString Path = FString::Printf(TEXT("%s/Anims_%s/%s.%s"), *Parent, *Leaf, *Clip->GetName(), *Clip->GetName());
	UAnimSequence* Own = LoadObject<UAnimSequence>(nullptr, *Path, nullptr, LOAD_NoWarn | LOAD_Quiet);
	if (Own && Own->GetSkeleton() == Skel) return Own;
	// U-96 (live 2027-01-01, the air ambulance: "weird location & orientation of seats" - the civilians lay flat in the EC 135): the crowd bodies'
	// own clips are in /Game/Hrot/People/Anims (their meshes live in the crowd pack, no Anims_<folder> beside them)
	const FString Shared = FString::Printf(TEXT("/Game/Hrot/People/Anims/%s.%s"), *Clip->GetName(), *Clip->GetName());
	Own = LoadObject<UAnimSequence>(nullptr, *Shared, nullptr, LOAD_NoWarn | LOAD_Quiet);
	// U-102 (measured, the lab: a seated crowd body played the SOLDIER's clip - "skel clip SK_US_Soldier_Base_Skeleton mesh SK_Base", its root rolled
	// 180 deg, the body lying flat): the crowd's copies are on metahuman_base_skel, a skeleton COMPATIBLE with the crowd meshes' SK_Base (how every
	// other crowd clip plays on them) - not the same one, so they were refused
	if (!Own || !Own->GetSkeleton()) return Clip;
	if (Own->GetSkeleton() == Skel) return Own;
#if WITH_EDITOR
	if (Skel->IsCompatibleForEditor(Own->GetSkeleton())) return Own;
#endif
	return Own->GetSkeleton() != Clip->GetSkeleton() ? Own : Clip;   // any body's own copy beats another body's clip
}

bool UHrotRiding::Embark(AActor* Person, AActor* Vehicle)
{
	if (!Person || !Vehicle || !Vehicle->GetRootComponent()) return false;
	Person->AttachToComponent(Vehicle->GetRootComponent(), FAttachmentTransformRules::KeepWorldTransform);
	Person->SetActorHiddenInGame(true);
	TArray<USkeletalMeshComponent*> Bodies;
	Person->GetComponents<USkeletalMeshComponent>(Bodies);
	for (USkeletalMeshComponent* B : Bodies) { B->SetComponentTickEnabled(false); B->bNoSkeletonUpdate = true; }   // no pose while unseen
	return true;
}

void UHrotRiding::Disembark(AActor* Person)
{
	if (!Person) return;
	Person->DetachFromActor(FDetachmentTransformRules::KeepWorldTransform);
	TArray<USkeletalMeshComponent*> Bodies;
	Person->GetComponents<USkeletalMeshComponent>(Bodies);
	for (USkeletalMeshComponent* B : Bodies) { B->bNoSkeletonUpdate = false; B->SetComponentTickEnabled(true); }
	Person->SetActorHiddenInGame(false);
}

void UHrotRiding::GetOff(AActor* Rider)
{
	if (Rider) Rider->DetachFromActor(FDetachmentTransformRules::KeepWorldTransform);
}
