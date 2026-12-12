// CE-11089 — marksmanship on DPS: the target faces, pop-ups and holes (see HrotDpsTargets.h)
#include "HrotDpsTargets.h"
#include "HrotDpsSubsystem.h"
#include "HrotDpsClient.h"
#include "HrotDpsNative.h"   // the DDS headers inside THIRD_PARTY_INCLUDES (a bare include broke a unity chunk, 2026-12-12)
#include "Engine/Engine.h"
#include "Engine/World.h"
#include "Engine/Canvas.h"
#include "Engine/StaticMesh.h"
#include "Engine/TextureRenderTarget2D.h"
#include "Components/StaticMeshComponent.h"
#include "ProceduralMeshComponent.h"
#include "Kismet/KismetRenderingLibrary.h"
#include "Materials/MaterialInterface.h"
#include "Materials/MaterialInstanceDynamic.h"
#include "CanvasItem.h"
#include "CanvasTypes.h"
#include "HAL/PlatformTime.h"

DEFINE_LOG_CATEGORY_STATIC(LogHrotTargets, Log, All);

namespace
{
	TSharedPtr<FJsonValue> TgField(const TSharedPtr<FJsonObject>& O, const TCHAR* Name)
	{
		if (!O.IsValid()) return nullptr;
		for (const auto& It : O->Values) if (FCString::Stricmp(*It.Key, Name) == 0) return It.Value;   // HROT's keys: any case (the guide)
		return nullptr;
	}
	double TgNum(const TSharedPtr<FJsonObject>& O, const TCHAR* Name, double Def = 0)
	{
		const TSharedPtr<FJsonValue> V = TgField(O, Name);
		return V.IsValid() && V->Type == EJson::Number ? V->AsNumber() : Def;
	}
	bool TgBool(const TSharedPtr<FJsonObject>& O, const TCHAR* Name)
	{
		const TSharedPtr<FJsonValue> V = TgField(O, Name);
		return V.IsValid() && V->Type == EJson::Boolean && V->AsBool();
	}
	TSharedPtr<FJsonObject> TgObj(const TSharedPtr<FJsonValue>& V) { return V.IsValid() && V->Type == EJson::Object ? V->AsObject() : nullptr; }

	/** ear clipping of a simple polygon (the silhouettes are concave): triangles as index triples into P */
	TArray<int32> TgTriangulate(const TArray<FVector2D>& P)
	{
		TArray<int32> Out, Idx;
		const int32 N = P.Num();
		if (N < 3) return Out;
		double Area = 0; for (int32 I = 0; I < N; ++I) Area += FVector2D::CrossProduct(P[I], P[(I + 1) % N]);
		for (int32 I = 0; I < N; ++I) Idx.Add(Area >= 0 ? I : N - 1 - I);   // counter-clockwise
		auto Inside = [](const FVector2D& Q, const FVector2D& A, const FVector2D& B, const FVector2D& C)
		{
			return FVector2D::CrossProduct(B - A, Q - A) > 0 && FVector2D::CrossProduct(C - B, Q - B) > 0 && FVector2D::CrossProduct(A - C, Q - C) > 0;
		};
		int32 Guard = 0;
		while (Idx.Num() > 3 && Guard++ < 4 * N * N)
		{
			bool bCut = false;
			for (int32 K = 0; K < Idx.Num(); ++K)
			{
				const int32 Ia = Idx[(K + Idx.Num() - 1) % Idx.Num()], Ib = Idx[K], Ic = Idx[(K + 1) % Idx.Num()];
				const FVector2D &A = P[Ia], &B = P[Ib], &C = P[Ic];
				if (FVector2D::CrossProduct(B - A, C - B) <= 0) continue;   // a reflex corner
				bool bEar = true;
				for (int32 J : Idx) if (J != Ia && J != Ib && J != Ic && Inside(P[J], A, B, C)) { bEar = false; break; }
				if (!bEar) continue;
				Out.Append({ Ia, Ib, Ic }); Idx.RemoveAt(K); bCut = true; break;
			}
			if (!bCut) break;   // degenerate: fan the rest
		}
		for (int32 K = 1; K + 1 < Idx.Num(); ++K) Out.Append({ Idx[0], Idx[K], Idx[K + 1] });
		return Out;
	}
}

namespace HrotTarget
{
	bool ParseFace(const TArray<TSharedPtr<FJsonValue>>& Ds, FFace& Out)
	{
		TSharedPtr<FJsonObject> Face, Archery; double Length = 0;
		for (const TSharedPtr<FJsonValue>& V : Ds)
		{
			const TSharedPtr<FJsonObject> O = TgObj(V);
			const TSharedPtr<FJsonValue> T = TgField(O, TEXT("type"));
			if (!T.IsValid() || T->Type != EJson::String) continue;
			const FString Ty = T->AsString();
			const TSharedPtr<FJsonObject> Data = TgObj(TgField(O, TEXT("data")));
			if (Ty == TEXT("ScoringFaceDto")) Face = Data;
			else if (Ty == TEXT("ArcheryTargetDto")) Archery = Data;
			else if (Ty == TEXT("BodyGeometryDto")) Length = TgNum(Data, TEXT("length"));
		}
		const double Front = Length * 0.5;
		Out = FFace();
		if (Face.IsValid())   // HROT's TargetScoring.FaceOf: a type carrying both uses the face
		{
			Out.CentreZ = TgNum(Face, TEXT("faceCentreZ"), 1.0); Out.Width = TgNum(Face, TEXT("width"), 1.0); Out.Height = TgNum(Face, TEXT("height"), 1.0);
			Out.Depth = TgNum(Face, TEXT("depth")); Out.bNoShoot = TgBool(Face, TEXT("noShoot"));
			const TSharedPtr<FJsonValue> Zs = TgField(Face, TEXT("zones"));
			if (Zs.IsValid() && Zs->Type == EJson::Array)
				for (const TSharedPtr<FJsonValue>& ZV : Zs->AsArray())
				{
					const TSharedPtr<FJsonObject> Z = TgObj(ZV);
					if (!Z.IsValid()) continue;
					FZone R;
					const TSharedPtr<FJsonValue> N = TgField(Z, TEXT("name")); if (N.IsValid() && N->Type == EJson::String) R.Name = N->AsString();
					const TSharedPtr<FJsonValue> S = TgField(Z, TEXT("shape"));
					static const TCHAR* Shapes[] = { TEXT("Circle"), TEXT("Ellipse"), TEXT("Rect"), TEXT("Polygon") };
					if (S.IsValid() && S->Type == EJson::Number) R.Shape = EShape(FMath::Clamp(int32(S->AsNumber()), 0, 3));
					else if (S.IsValid() && S->Type == EJson::String) for (int32 K = 0; K < 4; ++K) if (S->AsString().Equals(Shapes[K], ESearchCase::IgnoreCase)) R.Shape = EShape(K);
					R.Centre = FVector2D(TgNum(Z, TEXT("centreX")), TgNum(Z, TEXT("centreY")));
					R.Size = FVector2D(TgNum(Z, TEXT("sizeX")), TgNum(Z, TEXT("sizeY")));
					R.Score = int32(TgNum(Z, TEXT("score")));
					const TSharedPtr<FJsonValue> Ps = TgField(Z, TEXT("points"));
					if (Ps.IsValid() && Ps->Type == EJson::Array)
					{
						const TArray<TSharedPtr<FJsonValue>>& A = Ps->AsArray();
						for (int32 K = 0; K + 1 < A.Num(); K += 2) R.Points.Add(FVector2D(A[K]->AsNumber(), A[K + 1]->AsNumber()));
					}
					Out.Zones.Add(R);
				}
			Out.PlaneX = Front - Out.Depth;
			return true;
		}
		if (Archery.IsValid())   // HROT's TargetScoring.FromArchery: Rings circles of k x RingWidthM scoring Rings - k + 1, a square of the rim's diameter, the plane through the origin
		{
			const int32 Rings = FMath::Max(0, int32(TgNum(Archery, TEXT("rings"), 10)));
			const double Ring = TgNum(Archery, TEXT("ringWidthM"), 0.06);
			Out.CentreZ = TgNum(Archery, TEXT("faceCentreZ"), 1.0);
			Out.Width = Out.Height = 2.0 * Rings * Ring;
			Out.Depth = Front; Out.PlaneX = 0; Out.bArchery = true;
			for (int32 K = 1; K <= Rings; ++K)
			{
				FZone R; R.Name = FString::FromInt(Rings - K + 1); R.Shape = EShape::Circle; R.Size = FVector2D(K * Ring, 0); R.Score = Rings - K + 1;
				Out.Zones.Add(R);
			}
			return Rings > 0;
		}
		return false;
	}

	TArray<FVector2D> Outline(const FZone& Z, int32 Segments)
	{
		TArray<FVector2D> P;
		switch (Z.Shape)
		{
		case EShape::Circle: case EShape::Ellipse:
		{
			const FVector2D R(Z.Size.X, Z.Shape == EShape::Circle ? Z.Size.X : Z.Size.Y);
			for (int32 K = 0; K < Segments; ++K) { const double A = 2.0 * PI * K / Segments; P.Add(Z.Centre + FVector2D(R.X * FMath::Cos(A), R.Y * FMath::Sin(A))); }
			break;
		}
		case EShape::Rect:
			P = { Z.Centre + FVector2D(-Z.Size.X, -Z.Size.Y), Z.Centre + FVector2D(Z.Size.X, -Z.Size.Y), Z.Centre + FVector2D(Z.Size.X, Z.Size.Y), Z.Centre + FVector2D(-Z.Size.X, Z.Size.Y) };
			break;
		case EShape::Polygon:
			for (const FVector2D& Q : Z.Points) P.Add(Z.Centre + Q);   // the corners are about the zone's centre
			break;
		}
		return P;
	}

	FVector2D ToTexel(const FFace& F, const FVector2D& M, const FIntPoint& Res)
	{
		return FVector2D((M.X / F.Width + 0.5) * Res.X, (0.5 - M.Y / F.Height) * Res.Y);
	}

	FIntPoint PaperSize(const FFace& F)
	{
		const int32 W = 512;
		return FIntPoint(W, FMath::Clamp(int32(FMath::RoundToInt(W * F.Height / FMath::Max(0.01, F.Width))), 64, 1024));
	}

	float Fold(float Was, bool bUp, double Since, double Seconds)
	{
		const float To = bUp ? 0.f : 1.f;
		if (Since < 0 || Seconds <= 0) return To;
		const float T = float(FMath::Clamp(Since / Seconds, 0.0, 1.0));
		return FMath::Lerp(Was, To, T * T * (3.f - 2.f * T));   // smoothstep
	}
}

using namespace HrotTarget;

UHrotDpsTargets* UHrotDpsTargets::Get(const UObject* WorldContext)
{
	const UWorld* W = WorldContext ? WorldContext->GetWorld() : nullptr;
	return W ? W->GetSubsystem<UHrotDpsTargets>() : nullptr;
}

void UHrotDpsTargets::Connect()
{
	if (Subs.Num()) return;
	UHrotDpsSubsystem* Dps = GEngine ? GEngine->GetEngineSubsystem<UHrotDpsSubsystem>() : nullptr;
	if (!Dps || !Dps->IsRunning()) return;
	FHrotDpsClient& C = Dps->Client();
	// TransientLocal STATE (a joiner gets the current set): a fresh reader per world, so this world's handlers see the history (U-18r)
	for (const TCHAR* T : { TEXT("DPS_TargetState"), TEXT("DPS_TargetHoles") }) C.Refresh(T);
	Subs.Add({ TEXT("DPS_TargetState"), C.Subscribe(TEXT("DPS_TargetState"), [this](const FHrotDpsSample& S)
	{
		const auto& D = *static_cast<const SimNetGateway_Protocol_DdsPlayer_TargetState*>(S.Data);
		FTarget& T = Targets.FindOrAdd(D.EntityId);
		if (!S.bValid) { T.bState = false; T.bUp = true; T.ChangedAt = FPlatformTime::Seconds(); T.FoldFrom = T.FoldShown; return; }   // gone: shown up (a plain target)
		const bool bPopUp = D.Kind == SimNetGateway_Protocol_DdsPlayer_TargetKindPopUp;
		const bool bUp = !bPopUp || D.Up;
		if (T.bState && bUp != T.bUp) { T.FoldFrom = T.FoldShown; T.ChangedAt = FPlatformTime::Seconds(); }   // a rise / a fall: animated
		else if (!T.bState) { T.ChangedAt = -1; }                                                              // a joiner: at once (the guide)
		if (!T.bState || bUp != T.bUp)
			UE_LOG(LogHrotTargets, Display, TEXT("target %d: %s %s (exposure %u, reason %d, up since %.1f)"), D.EntityId, bPopUp ? TEXT("pop-up") : TEXT("static"), bUp ? TEXT("UP") : TEXT("DOWN"), D.Exposure, int32(D.DownReason), D.UpSince);
		T.bState = true; T.bPopUp = bPopUp; T.bUp = bUp; T.Exposure = D.Exposure; T.DownReason = uint8(D.DownReason);
	}) });
	Subs.Add({ TEXT("DPS_TargetHoles"), C.Subscribe(TEXT("DPS_TargetHoles"), [this](const FHrotDpsSample& S)
	{
		const auto& D = *static_cast<const SimNetGateway_Protocol_DdsPlayer_TargetHoles*>(S.Data);
		FTarget& T = Targets.FindOrAdd(D.TargetId);
		T.Holes.Reset(); T.bDirty = true;
		if (!S.bValid) return;   // disposed: no holes left
		UE_LOG(LogHrotTargets, Display, TEXT("target %d: %u holes"), D.TargetId, D.Holes._length);
		for (uint32 I = 0; I < D.Holes._length; ++I)
		{
			const auto& H = D.Holes._buffer[I];
			T.Holes.Add({ H.Seq, H.FaceXMm, H.FaceYMm, UTF8_TO_TCHAR(H.Zone), H.Score });
		}
	}) });
}

bool UHrotDpsTargets::OnType(int64 TypeId, const TArray<TSharedPtr<FJsonValue>>& Ds)
{
	FFace F;
	if (!ParseFace(Ds, F)) { Faces.Remove(TypeId); return false; }
	const bool bNew = !Faces.Contains(TypeId);
	Faces.Add(TypeId, F);
	UE_LOG(LogHrotTargets, Display, TEXT("type %lld: a %s face %.2f x %.2f m, centre %.2f m up, plane %.2f m in front, %d zones%s"), TypeId, F.bArchery ? TEXT("archery") : TEXT("scoring"),
		F.Width, F.Height, F.CentreZ, F.PlaneX, F.Zones.Num(), F.bNoShoot ? TEXT(", no-shoot") : TEXT(""));
	return bNew;
}

AActor* UHrotDpsTargets::Spawn(int32 EntityId, int64 TypeId, const FTransform& At)
{
	const FFace* F = Faces.Find(TypeId);
	UWorld* W = GetWorld();
	if (!F || !W) return nullptr;
	FActorSpawnParameters P; P.SpawnCollisionHandlingOverride = ESpawnActorCollisionHandlingMethod::AlwaysSpawn;
	AActor* A = W->SpawnActor<AActor>(AActor::StaticClass(), At, P);
	if (!A) return nullptr;
	USceneComponent* Root = NewObject<USceneComponent>(A, TEXT("Root"));
	Root->SetMobility(EComponentMobility::Movable);
	A->SetRootComponent(Root); Root->RegisterComponent(); A->SetActorTransform(At);
	// the pivot: on the ground, in the face plane - a pop-up folds back about it, posts and paper together (a range's pop-up mechanism)
	USceneComponent* Pivot = NewObject<USceneComponent>(A, TEXT("Pivot"));
	Pivot->SetMobility(EComponentMobility::Movable);
	Pivot->SetupAttachment(Root); Pivot->SetRelativeLocation(FVector(F->PlaneX * 100.0, 0, 0)); Pivot->RegisterComponent();
	const double Bottom = F->CentreZ - F->Height * 0.5, Top = F->CentreZ + F->Height * 0.5, HalfW = F->Width * 0.5;
	if (Bottom > 0.02)   // two posts from the ground to the face's bottom, just behind the paper
		if (UStaticMesh* Cube = LoadObject<UStaticMesh>(nullptr, TEXT("/Engine/BasicShapes/Cube.Cube")))
			for (const double Y : { -HalfW + 0.04, HalfW - 0.04 })
			{
				UStaticMeshComponent* Post = NewObject<UStaticMeshComponent>(A);
				Post->SetMobility(EComponentMobility::Movable);
				Post->SetStaticMesh(Cube); Post->SetupAttachment(Pivot);
				Post->SetRelativeLocation(FVector(-3.0, Y * 100.0, (Bottom + 0.03) * 50.0)); Post->SetRelativeScale3D(FVector(0.04, 0.04, Bottom + 0.03));
				Post->SetCollisionEnabled(ECollisionEnabled::NoCollision); Post->RegisterComponent();
			}
	// the paper: a quad in the face plane; u runs to the SHOOTER's right (Unreal local -Y), v down. Front and back faces with their own normals
	UProceduralMeshComponent* Paper = NewObject<UProceduralMeshComponent>(A, TEXT("Paper"));
	Paper->SetMobility(EComponentMobility::Movable);
	Paper->SetupAttachment(Pivot);
	const double L = HalfW * 100.0, R = -HalfW * 100.0, B = Bottom * 100.0, Tp = Top * 100.0;
	TArray<FVector> V = { { 0.3, L, B }, { 0.3, R, B }, { 0.3, R, Tp }, { 0.3, L, Tp }, { -0.3, L, B }, { -0.3, R, B }, { -0.3, R, Tp }, { -0.3, L, Tp } };
	TArray<FVector2D> UV = { { 0, 1 }, { 1, 1 }, { 1, 0 }, { 0, 0 }, { 0, 1 }, { 1, 1 }, { 1, 0 }, { 0, 0 } };
	TArray<FVector> N = { FVector::XAxisVector, FVector::XAxisVector, FVector::XAxisVector, FVector::XAxisVector, -FVector::XAxisVector, -FVector::XAxisVector, -FVector::XAxisVector, -FVector::XAxisVector };
	TArray<int32> Tri = { 0, 2, 1, 0, 3, 2, 4, 5, 6, 4, 6, 7 };   // both windings: the front seen from +X, the back from -X
	Paper->CreateMeshSection_LinearColor(0, V, Tri, N, UV, {}, {}, false);
	Paper->SetCollisionEnabled(ECollisionEnabled::NoCollision);
	Paper->RegisterComponent();
	FTarget& T = Targets.FindOrAdd(EntityId);
	T.Actor = A; T.Type = TypeId; T.Pivot = Pivot; T.bDirty = true;
	const FIntPoint Res = PaperSize(*F);
	if (UTextureRenderTarget2D* RT = UKismetRenderingLibrary::CreateRenderTarget2D(W, Res.X, Res.Y, RTF_RGBA8))
	{
		Keep.Add(RT); T.Paper = RT;
		UMaterialInterface* Base = LoadObject<UMaterialInterface>(nullptr, TEXT("/Game/Hrot/Fx/Targets/M_HrotTargetFace.M_HrotTargetFace"), nullptr, LOAD_NoWarn | LOAD_Quiet);
		if (Base)
		{
			UMaterialInstanceDynamic* M = UMaterialInstanceDynamic::Create(Base, A);
			M->SetTextureParameterValue(TEXT("Face"), RT);
			Paper->SetMaterial(0, M); Keep.Add(M);
		}
		else UE_LOG(LogHrotTargets, Warning, TEXT("no M_HrotTargetFace - run scripts/unreal/hrot_target_face_material.py"));
	}
	ApplyFold(T);
	Paint(T);
	return A;
}

void UHrotDpsTargets::Paint(FTarget& T)
{
	UTextureRenderTarget2D* RT = T.Paper.Get();
	const FFace* F = Faces.Find(T.Type);
	if (!RT || !F) return;
	T.bDirty = false;
	UCanvas* Canvas = nullptr; FVector2D Size; FDrawToRenderTargetContext Ctx;
	UKismetRenderingLibrary::BeginDrawCanvasToRenderTarget(GetWorld(), RT, Canvas, Size, Ctx);
	if (!Canvas) return;
	const FIntPoint Res(RT->SizeX, RT->SizeY);
	auto Fill = [&](const TArray<FVector2D>& Px, const FLinearColor& C)
	{
		const TArray<int32> Tr = TgTriangulate(Px);
		for (int32 K = 0; K + 2 < Tr.Num(); K += 3)
		{
			FCanvasTriangleItem Item(Px[Tr[K]], Px[Tr[K + 1]], Px[Tr[K + 2]], GWhiteTexture);
			Item.SetColor(C); Canvas->DrawItem(Item);
		}
	};
	auto Line = [&](const TArray<FVector2D>& Px, const FLinearColor& C, float W)
	{
		for (int32 K = 0; K < Px.Num(); ++K) Canvas->K2_DrawLine(Px[K], Px[(K + 1) % Px.Num()], W, C);
	};
	auto ToPx = [&](const TArray<FVector2D>& M) { TArray<FVector2D> Px; for (const FVector2D& Q : M) Px.Add(ToTexel(*F, Q, Res)); return Px; };
	// the paper (our look, R-146: buff card), the zones OUTER first so an inner one lies on top - two tones by depth, a dark outline, the score
	Fill({ FVector2D(0, 0), FVector2D(Res.X, 0), FVector2D(Res.X, Res.Y), FVector2D(0, Res.Y) }, FLinearColor(0.80f, 0.74f, 0.58f));
	const FLinearColor Ink(0.06f, 0.06f, 0.06f), Light(0.93f, 0.91f, 0.84f), Dark = F->bNoShoot ? FLinearColor(0.45f, 0.55f, 0.70f) : FLinearColor(0.18f, 0.18f, 0.16f);
	const int32 NZ = F->Zones.Num();
	for (int32 I = NZ - 1; I >= 0; --I)
	{
		const TArray<FVector2D> Px = ToPx(Outline(F->Zones[I]));
		// ISSF-like: the inner third dark with light lines, the outer zones light with dark lines; a no-shoot face pale blue
		const bool bDark = F->bNoShoot || (F->bArchery ? I < (NZ + 1) / 2 : I < FMath::Max(1, NZ / 3)) ;
		Fill(Px, bDark ? Dark : Light);
		Line(Px, bDark ? Light : Ink, 1.5f);
	}
	if (F->bNoShoot) for (int32 I = 0; I < NZ; ++I) Line(ToPx(Outline(F->Zones[I])), FLinearColor(0.75f, 0.1f, 0.1f), 3.f);
	// HROT's holes: a dark disc of the round's size (5.56 mm when unknown) with a pale rim so it shows on a dark zone too
	const double MmPerPx = F->Width * 1000.0 / Res.X;
	const float Rad = float(FMath::Max(2.0, 2.8 / MmPerPx));
	for (const FHole& H : T.Holes)
	{
		const FVector2D C = ToTexel(*F, FVector2D(H.XMm / 1000.0, H.YMm / 1000.0), Res);
		TArray<FVector2D> Rim, Core;
		for (int32 K = 0; K < 12; ++K) { const double A = 2.0 * PI * K / 12; const FVector2D D(FMath::Cos(A), FMath::Sin(A)); Rim.Add(C + D * (Rad + 1.5f)); Core.Add(C + D * Rad); }
		Fill(Rim, FLinearColor(0.95f, 0.95f, 0.9f)); Fill(Core, FLinearColor(0.02f, 0.02f, 0.02f));
	}
	UKismetRenderingLibrary::EndDrawCanvasToRenderTarget(GetWorld(), Ctx);
}

void UHrotDpsTargets::ApplyFold(FTarget& T)
{
	USceneComponent* Pivot = T.Pivot.Get();
	if (!Pivot) return;
	const double Since = T.ChangedAt < 0 ? -1.0 : FPlatformTime::Seconds() - T.ChangedAt;
	T.FoldShown = Fold(T.FoldFrom, T.bUp, Since);
	Pivot->SetRelativeRotation(FRotator(90.f * T.FoldShown, 0.f, 0.f));   // +pitch: the top goes to -X, away from the shooter (he stands at +X)
}

void UHrotDpsTargets::Tick(float)
{
	if (Subs.Num() == 0) Connect();
	for (auto It = Targets.CreateIterator(); It; ++It)
	{
		FTarget& T = It.Value();
		if (T.Type != 0 && !T.Actor.IsValid()) { It.RemoveCurrent(); continue; }   // the entity left (its actor is the world's)
		if (!T.Actor.IsValid()) continue;   // state for a target not drawn (yet)
		ApplyFold(T);
		if (T.bDirty) Paint(T);
	}
}

void UHrotDpsTargets::Deinitialize()
{
	if (GEngine)
		if (UHrotDpsSubsystem* Dps = GEngine->GetEngineSubsystem<UHrotDpsSubsystem>())
			for (const TPair<FString, int32>& S : Subs) Dps->Client().Unsubscribe(S.Key, S.Value);
	Subs.Reset();
	Super::Deinitialize();
}

FString UHrotDpsTargets::Describe(int32 Id) const
{
	const FTarget* T = Targets.Find(Id);
	if (!T) return TEXT("(no target)");
	const FFace* F = Faces.Find(T->Type);
	FString H;
	for (int32 K = FMath::Max(0, T->Holes.Num() - 5); K < T->Holes.Num(); ++K)
		H += FString::Printf(TEXT(" #%d(%.0f,%.0f %s %d)"), T->Holes[K].Seq, T->Holes[K].XMm, T->Holes[K].YMm, *T->Holes[K].Zone, T->Holes[K].Score);
	return FString::Printf(TEXT("type %lld %s %s%s fold %.2f exposure %u reason %d; %d holes%s"), T->Type, F ? *FString::Printf(TEXT("%.2fx%.2f m %d zones"), F->Width, F->Height, F->Zones.Num()) : TEXT("(no face)"),
		!T->bState ? TEXT("(no state)") : T->bPopUp ? TEXT("pop-up") : TEXT("static"), T->bState ? (T->bUp ? TEXT(" UP") : TEXT(" DOWN")) : TEXT(""), T->FoldShown, T->Exposure, int32(T->DownReason), T->Holes.Num(), *H);
}

TArray<int32> UHrotDpsTargets::TargetIds() const
{
	TArray<int32> Ids;
	for (const auto& It : Targets) if (It.Value.Actor.IsValid()) Ids.Add(It.Key);
	return Ids;
}

int32 UHrotDpsTargets::HoleCount(int32 Id) const { const FTarget* T = Targets.Find(Id); return T ? T->Holes.Num() : 0; }
float UHrotDpsTargets::FoldOf(int32 Id) const { const FTarget* T = Targets.Find(Id); return T ? T->FoldShown : 0.f; }
