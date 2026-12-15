// CE-11110 / gateway DD-042: felled trees drawn - see HrotFelledTrees.h
#include "HrotFelledTrees.h"
#include "HrotRuntimeLibrary.h"
#include "HrotShotRenderer.h"
#include "Engine/World.h"
#include "Engine/StaticMesh.h"
#include "EngineUtils.h"
#include "Components/HierarchicalInstancedStaticMeshComponent.h"
#include "Components/StaticMeshComponent.h"
#include "Materials/MaterialInterface.h"
#include "Materials/MaterialInstanceDynamic.h"

DEFINE_LOG_CATEGORY_STATIC(LogHrotFelledTrees, Log, All);

namespace HrotFelled
{
	constexpr double GridCm = 400.0;
	constexpr float StumpCm = 45.f;      // the stump's height
	constexpr float StumpRadiusCm = 20.f;  // x the instance's XY scale
	constexpr float LieDeg = 84.f;        // the crown rests on its branches, not flat
	inline int64 KeyOf(int32 X, int32 Y) { return (int64(X) << 32) | uint32(Y); }
	inline FIntPoint CellOf(const FVector& U) { return FIntPoint(FMath::FloorToInt(U.X / GridCm), FMath::FloorToInt(U.Y / GridCm)); }
	/** HROT's trunk centre (cm, x east, y north) -> Unreal */
	inline FVector ToUnreal(int32 X, int32 Y, const FVector& O) { return FVector(double(X), -double(Y), 0.0) + O; }
	inline bool IsTrees(AActor* A, UHierarchicalInstancedStaticMeshComponent* H)
	{
		if (A->Tags.Contains(FName(TEXT("HrotTrees")))) return true;
#if WITH_EDITOR
		if (A->GetActorLabel().Contains(TEXT("Trees"))) return true;   // hrot_look.py: Trees_<i> (step_trees), LoneTrees_<i> (step_lone_trees - the trunks HROT fells)
#endif
		const FString M = H->GetStaticMesh() ? H->GetStaticMesh()->GetName() : FString();
		return M.Contains(TEXT("tree"), ESearchCase::IgnoreCase) || M.Contains(TEXT("beech"), ESearchCase::IgnoreCase);
	}
}

void UHrotFelledTrees::Index(UWorld* World)
{
	Instances.Reset(); Grid.Reset(); IndexedWorld = World;
	for (TActorIterator<AActor> It(World); It; ++It)
	{
		TArray<UHierarchicalInstancedStaticMeshComponent*> Hs; It->GetComponents(Hs);
		for (UHierarchicalInstancedStaticMeshComponent* H : Hs)
		{
			if (!H || !HrotFelled::IsTrees(*It, H)) continue;
			for (int32 I = 0; I < H->GetInstanceCount(); ++I)
			{
				FInst In; In.Hism = H; In.Index = I;
				H->GetInstanceTransform(I, In.Xf, true);
				Grid.FindOrAdd(HrotFelled::CellOf(In.Xf.GetLocation())).Add(Instances.Add(In));
			}
		}
	}
	UE_LOG(LogHrotFelledTrees, Display, TEXT("felled trees: %d tree instances indexed"), Instances.Num());
}

int32 UHrotFelledTrees::Nearest(const FVector& U, double MaxCm) const
{
	const FIntPoint C = HrotFelled::CellOf(U);
	int32 Best = -1; double BestD2 = MaxCm * MaxCm;
	for (int32 Dx = -1; Dx <= 1; ++Dx)
		for (int32 Dy = -1; Dy <= 1; ++Dy)
			if (const TArray<int32>* L = Grid.Find(C + FIntPoint(Dx, Dy)))
				for (int32 I : *L)
				{
					const double D2 = FVector::DistSquared2D(Instances[I].Xf.GetLocation(), U);
					if (D2 <= BestD2) { BestD2 = D2; Best = I; }
				}
	return Best;
}

void UHrotFelledTrees::Reset(UWorld* World)
{
	TArray<int64> Keys; Felled.GetKeys(Keys);
	for (int64 K : Keys) Stand(K);
	Lists.Reset(); Pending.Reset(); Unmatched = 0;
}

void UHrotFelledTrees::Stand(int64 Key)
{
	FFelled F;
	if (!Felled.RemoveAndCopyValue(Key, F)) return;
	if (Instances.IsValidIndex(F.Inst))
		if (UHierarchicalInstancedStaticMeshComponent* H = Instances[F.Inst].Hism.Get())
			H->UpdateInstanceTransform(Instances[F.Inst].Index, Instances[F.Inst].Xf, true, true, true);
	if (UStaticMeshComponent* S = F.Stump.Get()) S->DestroyComponent();
	if (UStaticMeshComponent* L = F.Lying.Get()) L->DestroyComponent();
}

void UHrotFelledTrees::Fell(UWorld* World, int64 Key, const FString& Cell, const FHrotFelledIn& T)
{
	const int32 I = Nearest(HrotFelled::ToUnreal(T.X, T.Y, Origin), MatchCm);
	if (I < 0)
	{
		++Unmatched;
		UE_LOG(LogHrotFelledTrees, Warning, TEXT("felled trunk (%.2f, %.2f) m in cell %s: no tree of ours within %.2f m - not drawn"), T.X / 100.0, T.Y / 100.0, *Cell, MatchCm / 100.0);
		return;
	}
	UHierarchicalInstancedStaticMeshComponent* H = Instances[I].Hism.Get();
	if (!H) return;
	if (!Owner.IsValid())
	{
		AActor* A = World->SpawnActor<AActor>(AActor::StaticClass(), FTransform::Identity);
		USceneComponent* Root = NewObject<USceneComponent>(A, TEXT("Root"));
		A->SetRootComponent(Root); Root->RegisterComponent();
#if WITH_EDITOR
		A->SetActorLabel(TEXT("HrotFelledTrees"));
#endif
		Owner = A;
	}
	AActor* A = Owner.Get();
	const FTransform& Xf = Instances[I].Xf;
	FFelled F; F.Cell = Cell; F.Inst = I; F.FelledAt = T.FelledAt;
	// HROT's direction (ENU ccw from east) -> Unreal yaw (Y is flipped); a fall HROT does not know (a loaded save) gets one hashed from the key
	F.YawDeg = T.bHasFall ? -FMath::RadiansToDegrees(T.FallYaw) : float(uint32(GetTypeHash(Key)) % 360u);
	F.bAnimate = T.bHasFall && Now - T.FelledAt > -1.0 && Now - T.FelledAt < FreshSeconds;

	// the standing tree goes (moved under the ground, shrunk - instance indices stay as they are)
	FTransform Gone = Xf; Gone.SetScale3D(FVector(0.001)); Gone.AddToTranslation(FVector(0, 0, -5000));
	H->UpdateInstanceTransform(Instances[I].Index, Gone, true, true, true);

	// the stump: bark-dark, the trunk's width
	static UStaticMesh* Cyl = HrotLoadRooted<UStaticMesh>(TEXT("/Engine/BasicShapes/Cylinder.Cylinder"));   // 100 cm across and tall, centred, axis Z
	static UMaterialInterface* Plain = HrotLoadRooted<UMaterialInterface>(TEXT("/Engine/BasicShapes/BasicShapeMaterial.BasicShapeMaterial"));
	if (Cyl)
	{
		UStaticMeshComponent* S = NewObject<UStaticMeshComponent>(A);
		S->SetStaticMesh(Cyl); S->SetMobility(EComponentMobility::Movable); S->SetCollisionEnabled(ECollisionEnabled::NoCollision);
		if (Plain) { UMaterialInstanceDynamic* Mi = UMaterialInstanceDynamic::Create(Plain, S); Mi->SetVectorParameterValue(TEXT("Color"), FLinearColor(0.16f, 0.11f, 0.07f)); S->SetMaterial(0, Mi); }
		S->SetupAttachment(A->GetRootComponent()); S->RegisterComponent();
		F.Stump = S;
	}
	// the tree itself, laid from the stump's top along the fall
	UStaticMeshComponent* L = NewObject<UStaticMeshComponent>(A);
	L->SetStaticMesh(H->GetStaticMesh()); L->SetMobility(EComponentMobility::Movable); L->SetCollisionEnabled(ECollisionEnabled::NoCollision);
	for (int32 M = 0; M < H->GetNumMaterials(); ++M) L->SetMaterial(M, H->GetMaterial(M));
	L->SetCullDistance(H->InstanceEndCullDistance > 0 ? float(H->InstanceEndCullDistance) : 0.f);
	L->SetupAttachment(A->GetRootComponent()); L->RegisterComponent();
	F.Lying = L;
	F.DropCm = GroundCm ? GroundCm(Xf.GetLocation()) : 0.f;
	FFelled& Held = Felled.Add(Key, F);
	PlaceStump(Held);
	Pose(Held, F.bAnimate ? 0.f : 1.f);
	Held.bDown = !F.bAnimate;
	UE_LOG(LogHrotFelledTrees, Display, TEXT("felled tree (%.2f, %.2f) m, cell %s: matched %.2f m off, yaw %.0f deg (%s), %s"), T.X / 100.0, T.Y / 100.0, *Cell,
		FVector::Dist2D(Xf.GetLocation(), HrotFelled::ToUnreal(T.X, T.Y, Origin)) / 100.0, F.YawDeg, T.bHasFall ? TEXT("HROT's") : TEXT("hashed, no fall known"),
		F.bAnimate ? TEXT("falling") : TEXT("laid at once"));
}

void UHrotFelledTrees::PlaceStump(FFelled& F)
{
	UStaticMeshComponent* S = F.Stump.Get();
	if (!S || !Instances.IsValidIndex(F.Inst)) return;
	const FTransform& Xf = Instances[F.Inst].Xf;
	const float D = 2.f * HrotFelled::StumpRadiusCm * float(FMath::Max(0.3, Xf.GetScale3D().X)) / 100.f;
	S->SetWorldTransform(FTransform(FRotator::ZeroRotator, Xf.GetLocation() + FVector(0, 0, F.DropCm + HrotFelled::StumpCm * 0.5f - 5.f), FVector(D, D, (HrotFelled::StumpCm + 10.f) / 100.f)));
}

void UHrotFelledTrees::Pose(FFelled& F, float Alpha)
{
	UStaticMeshComponent* L = F.Lying.Get();
	if (!L || !Instances.IsValidIndex(F.Inst)) return;
	const FTransform& Xf = Instances[F.Inst].Xf;
	const FVector Dir = FRotator(0.f, F.YawDeg, 0.f).Vector();
	const FVector Axis = FVector::CrossProduct(FVector::UpVector, Dir).GetSafeNormal();   // turning Z about Z x D brings it toward D
	const float Deg = HrotFelled::LieDeg * Alpha * Alpha;   // accelerating, as a tree falls
	const FQuat Q = FQuat(Axis, FMath::DegreesToRadians(Deg)) * Xf.GetRotation();
	L->SetWorldTransform(FTransform(Q, Xf.GetLocation() + FVector(0, 0, F.DropCm + HrotFelled::StumpCm), Xf.GetScale3D()));
}

void UHrotFelledTrees::Tick(UWorld* World, const FVector& OriginCm, double SimNow, TFunction<float(const FVector&)> InGroundCm)
{
	Now = SimNow; GroundCm = MoveTemp(InGroundCm);
	const double Real = FPlatformTime::Seconds();
	if (GroundCm && Real >= NextGroundCheck)   // a crater drawn after the tree fell (or gone on a seek): the stump follows the drawn ground
	{
		NextGroundCheck = Real + 1.0;
		for (TPair<int64, FFelled>& It : Felled)
		{
			FFelled& F = It.Value;
			if (!Instances.IsValidIndex(F.Inst)) continue;
			const float Drop = GroundCm(Instances[F.Inst].Xf.GetLocation());
			if (FMath::Abs(Drop - F.DropCm) < 2.f) continue;
			F.DropCm = Drop; PlaceStump(F);
			if (F.bDown) Pose(F, 1.f);
		}
	}
	if (Pending.Num())
	{
		if (IndexedWorld.Get() != World || Instances.Num() == 0) Index(World);
		if (!Origin.Equals(OriginCm, 0.01) && Lists.Num())   // the frame moved: everything held is laid again where it now lands
		{
			TArray<FCellIn> Again;
			for (TPair<FString, TArray<FHrotFelledIn>>& It : Lists) Again.Add({ It.Key, It.Value });
			TArray<int64> Keys; Felled.GetKeys(Keys); for (int64 K : Keys) Stand(K);
			Lists.Reset();
			Again.Append(MoveTemp(Pending)); Pending = MoveTemp(Again);
			UE_LOG(LogHrotFelledTrees, Warning, TEXT("felled trees: the DPS origin moved - every cell laid again"));
		}
		Origin = OriginCm;
		TArray<FCellIn> Work = MoveTemp(Pending); Pending.Reset();
		for (FCellIn& C : Work)
		{
			TArray<int64> NewKeys;
			for (const FHrotFelledIn& T : C.Trees) NewKeys.Add(HrotFelled::KeyOf(T.X, T.Y));
			if (TArray<FHrotFelledIn>* Old = Lists.Find(C.Cell))
				for (const FHrotFelledIn& T : *Old) if (!NewKeys.Contains(HrotFelled::KeyOf(T.X, T.Y))) Stand(HrotFelled::KeyOf(T.X, T.Y));   // gone from the list (a seek back): it stands again
			for (const FHrotFelledIn& T : C.Trees)
			{
				const int64 K = HrotFelled::KeyOf(T.X, T.Y);
				if (!Felled.Contains(K)) Fell(World, K, C.Cell, T);
			}
			if (C.Trees.Num()) Lists.Add(C.Cell, MoveTemp(C.Trees)); else Lists.Remove(C.Cell);
		}
	}
	for (TPair<int64, FFelled>& It : Felled)
	{
		FFelled& F = It.Value;
		if (F.bDown) continue;
		const float A = float(FMath::Clamp((Now - F.FelledAt) / FallSeconds, 0.0, 1.0));
		Pose(F, A);
		if (A < 1.f) continue;
		F.bDown = true;
		// it lands: a little dust and leaves along where the crown hit
		if (UHrotShotRenderer* SR = UHrotShotRenderer::Get(World))
			if (UStaticMeshComponent* L = F.Lying.Get(); L && L->GetStaticMesh() && Instances.IsValidIndex(F.Inst))
			{
				const FTransform& Xf = Instances[F.Inst].Xf;
				const float Tall = float(L->GetStaticMesh()->GetBounds().BoxExtent.Z * 2.0 * Xf.GetScale3D().Z);
				const FVector Dir = FRotator(0.f, F.YawDeg, 0.f).Vector();
				for (int32 P = 0; P < 6; ++P)
				{
					const float T = FMath::Lerp(0.45f, 0.95f, P / 5.f);
					SR->AddPuffTinted(Xf.GetLocation() + Dir * Tall * T + FVector(0, 0, 60), 180.f, 650.f, 7.f, FLinearColor(0.46f, 0.42f, 0.33f), -6.f, 0.45f, 0.2f);
				}
			}
	}
}

bool UHrotFelledTrees::TestFell(double X, double Y, float Yaw, bool bFresh)
{
	UWorld* World = GetWorld() ? GetWorld() : (GetOuter() ? GetOuter()->GetWorld() : nullptr);
	if (!World) return false;
	if (IndexedWorld.Get() != World || Instances.Num() == 0) Index(World);
	const int32 I = Nearest(HrotFelled::ToUnreal(int32(X * 100.0), int32(Y * 100.0), Origin), 300.0);
	if (I < 0) return false;
	const FVector U = Instances[I].Xf.GetLocation() - Origin;
	FHrotFelledIn T; T.X = int32(FMath::RoundToDouble(U.X)); T.Y = int32(FMath::RoundToDouble(-U.Y)); T.FallYaw = Yaw; T.bHasFall = true;
	T.FelledAt = bFresh ? Now : Now - 100.0;
	QueueCell(FString::Printf(TEXT("test:%d"), TestCells++), { T });
	return true;
}

FVector2D UHrotFelledTrees::TreeAt(int32 N) const
{
	if (!Instances.IsValidIndex(N)) return FVector2D::ZeroVector;
	const FVector U = (Instances[N].Xf.GetLocation() - Origin) / 100.0;
	return FVector2D(U.X, -U.Y);
}
