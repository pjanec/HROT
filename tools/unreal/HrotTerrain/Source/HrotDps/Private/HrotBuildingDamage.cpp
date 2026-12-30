// U-20: building destruction - see HrotBuildingDamage.h and DRAFT_Unreal_Image_Generator.md "U-20 Building destruction in Unreal".
#include "HrotBuildingDamage.h"
#include "HrotShotRenderer.h"
#include "DynamicMesh/MeshNormals.h"
#include "HrotDpsHitMarks.h"

#include "Components/DynamicMeshComponent.h"
#include "Dom/JsonObject.h"
#include "DynamicMesh/DynamicMesh3.h"
#include "DynamicMesh/DynamicMeshAttributeSet.h"
#include "Engine/StaticMesh.h"
#include "Engine/StaticMeshActor.h"
#include "Engine/World.h"
#include "EngineUtils.h"
#include "GeometryScript/MeshBooleanFunctions.h"
#include "GeometryScript/MeshPrimitiveFunctions.h"
#include "GeometryScript/MeshNormalsFunctions.h"
#include "GeometryScript/MeshUVFunctions.h"
#include "HrotExplosionFx.h"
#include "HrotSoundscape.h"
#include "Sound/SoundBase.h"
#include "HrotRuntimeLibrary.h"
#include "Kismet/GameplayStatics.h"
#include "Components/DecalComponent.h"
#include "Materials/MaterialInterface.h"
#include "Materials/MaterialInstanceDynamic.h"
#include "Engine/Texture.h"
#include "Misc/FileHelper.h"
#include "Misc/Paths.h"
#include "Serialization/JsonReader.h"
#include "Serialization/JsonSerializer.h"
#include "StaticMeshResources.h"
#include "UDynamicMesh.h"

DEFINE_LOG_CATEGORY_STATIC(LogHrotBuildings, Log, All);

using namespace UE::Geometry;

namespace
{
	constexpr int32 SlotGlass = 5;   // scripts/terrain_look.py SLOT_GLASS
	constexpr int32 SlotDoor = 7;    // scripts/terrain_look.py SLOT_DOOR
	FVector Ue(double X, double Y, double Z) { return FVector(X * 100.0, -Y * 100.0, Z * 100.0); }   // HROT local m -> Unreal cm
	int32 HouseOf(const FVector2f& Uv1) { return FMath::RoundToInt(Uv1.X); }

	/** the tile's LOD0 render data (CPU access, U-20 BuildMesh) as a dynamic mesh: triangles whose house passes Keep, with UV0, UV1 (the ids),
	 *  normals and material ids. Returns false when the mesh has no CPU data or no id channel. */
	bool ToDynamic(const UStaticMesh* SM, TFunctionRef<bool(int32)> Keep, FDynamicMesh3& Out, int32* MostMaterial = nullptr)
	{
		if (!SM || !SM->GetRenderData() || SM->GetRenderData()->LODResources.Num() == 0) return false;
		const FStaticMeshLODResources& L = SM->GetRenderData()->LODResources[0];
		const FPositionVertexBuffer& PB = L.VertexBuffers.PositionVertexBuffer;
		const FStaticMeshVertexBuffer& VB = L.VertexBuffers.StaticMeshVertexBuffer;
		if (VB.GetNumTexCoords() < 2 || PB.GetNumVertices() == 0) return false;
		TArray<uint32> Idx; L.IndexBuffer.GetCopy(Idx);
		if (Idx.Num() == 0) return false;
		Out.Clear();
		Out.EnableAttributes(); Out.Attributes()->SetNumUVLayers(2); Out.Attributes()->EnableMaterialID();
		FDynamicMeshUVOverlay* U0 = Out.Attributes()->GetUVLayer(0);
		FDynamicMeshUVOverlay* U1 = Out.Attributes()->GetUVLayer(1);
		FDynamicMeshNormalOverlay* N = Out.Attributes()->PrimaryNormals();
		FDynamicMeshMaterialAttribute* Mat = Out.Attributes()->GetMaterialID();
		TMap<uint32, int32> VMap;
		TMap<int32, int32> MatCount;
		for (const FStaticMeshSection& S : L.Sections)
			for (uint32 T = 0; T < S.NumTriangles; ++T)
			{
				const uint32 I[3] = { Idx[S.FirstIndex + T * 3], Idx[S.FirstIndex + T * 3 + 1], Idx[S.FirstIndex + T * 3 + 2] };
				if (!Keep(HouseOf(VB.GetVertexUV(I[0], 1)))) continue;
				int32 V[3];
				for (int32 K = 0; K < 3; ++K)
				{
					if (const int32* Found = VMap.Find(I[K])) { V[K] = *Found; continue; }
					V[K] = Out.AppendVertex(FVector3d(PB.VertexPosition(I[K]))); VMap.Add(I[K], V[K]);
				}
				int32 Tid = Out.AppendTriangle(V[0], V[1], V[2]);
				if (Tid < 0)   // a non-manifold edge (overlapping panels): this triangle gets its own vertices
				{
					for (int32 K = 0; K < 3; ++K) V[K] = Out.AppendVertex(FVector3d(PB.VertexPosition(I[K])));
					Tid = Out.AppendTriangle(V[0], V[1], V[2]);
					if (Tid < 0) continue;
				}
				int32 E0[3], E1[3], En[3];
				for (int32 K = 0; K < 3; ++K)
				{
					E0[K] = U0->AppendElement(VB.GetVertexUV(I[K], 0)); E1[K] = U1->AppendElement(VB.GetVertexUV(I[K], 1));
					En[K] = N->AppendElement(FVector3f(VB.VertexTangentZ(I[K])));
				}
				U0->SetTriangle(Tid, FIndex3i(E0[0], E0[1], E0[2])); U1->SetTriangle(Tid, FIndex3i(E1[0], E1[1], E1[2]));
				N->SetTriangle(Tid, FIndex3i(En[0], En[1], En[2]));
				Mat->SetValue(Tid, S.MaterialIndex);
				if (S.MaterialIndex != SlotGlass) MatCount.FindOrAdd(S.MaterialIndex)++;
			}
		if (MostMaterial) { int32 Best = -1; for (const TPair<int32, int32>& P : MatCount) if (P.Value > Best) { Best = P.Value; *MostMaterial = P.Key; } }
		return true;
	}

	AActor* SpawnDynamic(UWorld* World, const FTransform& At, FDynamicMesh3&& Mesh, const UStaticMesh* Materials, const TCHAR* Name)
	{
		FActorSpawnParameters P; P.ObjectFlags |= RF_Transient;
		AActor* A = World->SpawnActor<AActor>(AActor::StaticClass(), At, P);
		if (!A) return nullptr;
		UDynamicMeshComponent* C = NewObject<UDynamicMeshComponent>(A, Name);
		A->SetRootComponent(C);
		C->SetMobility(EComponentMobility::Movable);
		C->RegisterComponent();
		C->SetWorldTransform(At);
		C->SetMesh(MoveTemp(Mesh));
		if (Materials)
		{
			const TArray<FStaticMaterial>& M = Materials->GetStaticMaterials();
			for (int32 I = 0; I < M.Num(); ++I) C->SetMaterial(I, M[I].MaterialInterface);
		}
		C->SetCollisionEnabled(ECollisionEnabled::NoCollision);
		return A;
	}

	UDynamicMeshComponent* DynOf(AActor* A) { return A ? Cast<UDynamicMeshComponent>(A->GetRootComponent()) : nullptr; }
}

namespace HrotDust
{
	/** the colour of a wall's dust (its material's surface) */
	FLinearColor ColourOf(const UMaterialInterface* WallMat)
	{
		const HrotMark::ESurface Sf = HrotMark::SurfaceOf(WallMat ? WallMat->GetName() : FString());
		return Sf == HrotMark::ESurface::Brick ? FLinearColor(0.50f, 0.36f, 0.28f) : Sf == HrotMark::ESurface::Concrete ? FLinearColor(0.58f, 0.57f, 0.53f)
			: Sf == HrotMark::ESurface::Wood ? FLinearColor(0.50f, 0.42f, 0.32f) : FLinearColor(0.60f, 0.57f, 0.52f);
	}

	/** one puff source: where it is released (world cm) and the horizontal direction it is thrown (unit, world) */
	struct FSource { FVector At; FVector Out; };

	/** ⭐ the ONE breaking-masonry dust surge (2026-12-15, the user: "most of the dust goes from the bottom level to the sides and up as there
	 *  most of the material breaking happens; only then the dust settles back") - a collapse (the footprint) and a hole (its area, smaller) alike.
	 *  Each puff is released within `Release` s, thrown along its source's Out up to `ReachM` and up to `LiftM` (most stay low), slowed by drag,
	 *  then it SETTLES to rest at `FloorZ`; the higher it went the sooner it thins - the cloud clears from the top down. `Scale` sizes the puffs
	 *  and their lives (1 = a building). */
	int32 Surge(UWorld* World, int32 Count, TFunctionRef<FSource()> Source, double ReachM, double LiftM, float FloorZ, const FLinearColor& Dust,
		float Scale, float Release)
	{
		UHrotShotRenderer* SR = UHrotShotRenderer::Get(World);
		if (!SR) return 0;
		for (int32 K = 0; K < Count; ++K)
		{
			const FSource S = Source();
			const float Up = FMath::Pow(FMath::FRand(), 1.6f);   // 0 hugging the ground .. 1 thrown to the top
			const float Drag = FMath::FRandRange(0.5f, 0.8f);
			const float Side = float(ReachM * 100.0) * FMath::Lerp(1.f, 0.45f, Up) * FMath::FRandRange(0.6f, 1.1f);   // cm travelled outward
			const float Lift = float(LiftM * 100.0) * FMath::Lerp(0.25f, 1.8f, Up) * FMath::FRandRange(0.8f, 1.1f);   // cm travelled up
			const FVector Vel(S.Out.X * Side * Drag, S.Out.Y * Side * Drag, Lift * Drag);
			const float LifeScale = FMath::Lerp(0.45f, 1.f, Scale);
			const float Life = FMath::Lerp(27.5f, 9.f, Up) * LifeScale * FMath::FRandRange(0.85f, 1.15f);   // U-71 (user 2026-12-30: "the dust after building destruction disperses way too slow, should 2 time faster"): was 55 .. 18 s
			const float Hold = FMath::Lerp(0.40f, 0.20f, Up);
			const float Grow = FMath::Lerp(1700.f, 1100.f, Up) * Scale * FMath::FRandRange(0.85f, 1.15f);
			SR->AddPuffTinted(S.At, FMath::FRandRange(250.f, 400.f) * Scale, Grow, Life, Dust * FMath::FRandRange(0.82f, 1.08f),
				-FMath::FRandRange(8.f, 18.f), 1.f, Hold, FloorZ, Vel, Drag, FMath::FRandRange(0.f, Release));
		}
		return Count;
	}
}

namespace
{
	// U-20 glass sounds (the user: "the sound of glass shattering or the bullet coming through the glass ... and please preload them"):
	// a round through a pane = HROT's own glass hit (hit/glass, preloaded with the library); a pane shattering = Lyra's falling-glass set
	USoundBase* GlassShatter(int32 I)
	{
		static USoundBase* S[7] = {};
		const int32 K = FMath::Abs(I) % 7;
		if (!S[K]) S[K] = HrotLoadRooted<USoundBase>(*FString::Printf(TEXT("/Game/Audio/Sounds/Impacts/Lyra_ImpactGlassDebris_%02d.Lyra_ImpactGlassDebris_%02d"), K + 1, K + 1));
		return S[K];
	}
	void PlayGlass(UWorld* World, USoundBase* S, const FVector& At, float Volume)
	{
		if (!S || !World) return;
		UHrotSoundscape* Snd = UHrotSoundscape::Get(World);
		UGameplayStatics::PlaySoundAtLocation(World, S, At, Volume, FMath::FRandRange(0.94f, 1.06f), 0.f, Snd ? Snd->Falloff(4.f, 160.f) : nullptr);
	}
}

int32 UHrotBuildingDamage::Preload()
{
	int32 N = 0;
	for (int32 I = 0; I < 7; ++I) N += GlassShatter(I) ? 1 : 0;
	for (int32 I = 0; I < 4; ++I) N += HrotLoadRooted<UTexture>(*FString::Printf(TEXT("/Game/Hrot/Fx/Cracks/T_HrotGlassCrack_%d.T_HrotGlassCrack_%d"), I, I)) ? 1 : 0;
	for (const TCHAR* P : { TEXT("/Game/Hrot/Fx/M_HrotGlassCrack.M_HrotGlassCrack"), TEXT("/Game/Hrot/Fx/M_HrotWallScorch.M_HrotWallScorch") })
		N += HrotLoadRooted<UMaterialInterface>(P) ? 1 : 0;
	for (const TCHAR* P : { TEXT("/Engine/BasicShapes/Plane.Plane"), TEXT("/Engine/BasicShapes/Cube.Cube") }) N += HrotLoadRooted<UStaticMesh>(P) ? 1 : 0;
	UE_LOG(LogHrotBuildings, Display, TEXT("buildings: %d damage assets preloaded"), N);
	return N;
}

void UHrotBuildingDamage::UseTerrain(UObject* WorldContext, const FString& Terrain)
{
	LastWorld = WorldContext ? WorldContext->GetWorld() : nullptr;
	LastTerrain = Terrain;
}

bool UHrotBuildingDamage::LoadIndex(const FString& Terrain)
{
	if (IndexTerrain == Terrain) return Index.Num() > 0;
	IndexTerrain = Terrain; Index.Reset(); Tiles.Reset(); Houses.Reset();
	for (TPair<FString, FDoor>& D : Doors) { if (AActor* A = D.Value.Leaf.Get()) A->Destroy(); if (AActor* B = D.Value.Leaf2.Get()) B->Destroy(); }   // DD-041: another terrain's doors
	Doors.Reset(); DoorsTerrain.Reset();
	const FString Path = FPaths::Combine(FPaths::ProjectDir(), TEXT("Data"), Terrain, Terrain + TEXT(".buildings-index.json"));
	FString Text;
	if (!FFileHelper::LoadFileToString(Text, *Path)) { UE_LOG(LogHrotBuildings, Warning, TEXT("buildings: no index %s - damage is not drawn"), *Path); return false; }
	TSharedPtr<FJsonObject> Root;
	if (!FJsonSerializer::Deserialize(TJsonReaderFactory<>::Create(Text), Root) || !Root.IsValid()) return false;
	const TSharedPtr<FJsonObject>* B = nullptr;
	if (!Root->TryGetObjectField(TEXT("buildings"), B)) return false;
	for (const TPair<FString, TSharedPtr<FJsonValue>>& It : (*B)->Values)
	{
		const TSharedPtr<FJsonObject> O = It.Value->AsObject();
		FIndexed H;
		const TArray<TSharedPtr<FJsonValue>>& T = O->GetArrayField(TEXT("tile"));
		H.Tile = FIntPoint(int32(T[0]->AsNumber()), int32(T[1]->AsNumber()));
		H.Index = int32(O->GetNumberField(TEXT("index")));
		H.bPanels = O->GetBoolField(TEXT("panels"));
		O->TryGetBoolField(TEXT("wallTile"), H.bWallTile);   // a free-standing wall line (cqb-village's compound, the low wall)
		H.Base = float(O->GetNumberField(TEXT("base"))); H.Top = float(O->GetNumberField(TEXT("top")));
		for (const TSharedPtr<FJsonValue>& P : O->GetArrayField(TEXT("footprint")))
		{
			const TArray<TSharedPtr<FJsonValue>>& Q = P->AsArray(); H.Footprint.Add(FVector2D(Q[0]->AsNumber(), Q[1]->AsNumber()));
		}
		const TArray<TSharedPtr<FJsonValue>>* Walls = nullptr;
		if (O->TryGetArrayField(TEXT("walls"), Walls))
			for (const TSharedPtr<FJsonValue>& W : *Walls)
			{
				const TArray<TSharedPtr<FJsonValue>>& Q = W->AsArray();
				FWall Wl; Wl.A = FVector2D(Q[0]->AsNumber(), Q[1]->AsNumber()); Wl.B = FVector2D(Q[2]->AsNumber(), Q[3]->AsNumber()); Wl.Thickness = float(Q[4]->AsNumber());
				if (Q.Num() >= 8)
				{
					Wl.Base = float(Q[5]->AsNumber()); Wl.Top = float(Q[6]->AsNumber());
					for (const TSharedPtr<FJsonValue>& Ov : Q[7]->AsArray())
					{
						const TArray<TSharedPtr<FJsonValue>>& Oa = Ov->AsArray();
						Wl.Openings.Add({ float(Oa[0]->AsNumber()), float(Oa[1]->AsNumber()), float(Oa[2]->AsNumber()), float(Oa[3]->AsNumber()), Oa[4]->AsNumber() > 0 });
					}
				}
				H.Walls.Add(MoveTemp(Wl));
			}
		const TArray<TSharedPtr<FJsonValue>>* Ds = nullptr;   // DD-041: [key, panel rank, opening, initial state, into]
		if (O->TryGetArrayField(TEXT("doors"), Ds))
			for (const TSharedPtr<FJsonValue>& Dv : *Ds)
			{
				const TArray<TSharedPtr<FJsonValue>>& Q = Dv->AsArray();
				if (Q.Num() >= 5) H.Doors.Add({ Q[0]->AsString(), int32(Q[1]->AsNumber()), int32(Q[2]->AsNumber()), uint8(Q[3]->AsNumber()), Q[4]->AsNumber() < 0 ? -1 : 1,
					uint8(Q.Num() >= 6 ? FMath::Clamp(int32(Q[5]->AsNumber()), 0, 2) : 0) });   // U-71: the door's kind (an older index: single)
			}
		Index.Add(It.Key, MoveTemp(H));
	}
	UE_LOG(LogHrotBuildings, Display, TEXT("buildings: %d houses indexed for %s"), Index.Num(), *Terrain);
	return Index.Num() > 0;
}

UHrotBuildingDamage::FTile* UHrotBuildingDamage::TileOf(UWorld* World, const FString& Terrain, FIntPoint T, bool bWallTile)
{
	FTile& Tile = Tiles.FindOrAdd(FIntVector(T.X, T.Y, bWallTile ? 1 : 0));
	if (Tile.Static.IsValid()) return &Tile;
	const FString Want = FString::Printf(TEXT("SM_%s_%s%d_%d"), *Terrain.Replace(TEXT("-"), TEXT("_")), bWallTile ? TEXT("walls_") : TEXT(""), T.X, T.Y);
	for (TActorIterator<AStaticMeshActor> It(World); It; ++It)
		if (const UStaticMesh* SM = It->GetStaticMeshComponent()->GetStaticMesh(); SM && SM->GetName() == Want) { Tile.Static = *It; return &Tile; }
	UE_LOG(LogHrotBuildings, Warning, TEXT("buildings: no tile mesh %s in the level"), *Want);
	return nullptr;
}

void UHrotBuildingDamage::RebuildTile(UWorld* World, FTile& Tile)
{
	AStaticMeshActor* S = Cast<AStaticMeshActor>(Tile.Static.Get());
	if (!S) return;
	const UStaticMesh* SM = S->GetStaticMeshComponent()->GetStaticMesh();
	FDynamicMesh3 M;
	const TSet<int32>& Out = Tile.Out;
	if (!ToDynamic(SM, [&](int32 H) { return !Out.Contains(H); }, M)) { UE_LOG(LogHrotBuildings, Warning, TEXT("buildings: %s has no CPU data / ids"), *SM->GetName()); return; }
	if (AActor* Old = Tile.Dynamic.Get()) { if (UDynamicMeshComponent* C = DynOf(Old)) { C->SetMesh(MoveTemp(M)); return; } }
	Tile.Dynamic = SpawnDynamic(World, S->GetActorTransform(), MoveTemp(M), SM, TEXT("HrotTileRest"));
	S->SetActorHiddenInGame(true);
	S->GetStaticMeshComponent()->SetVisibility(false);
}

UHrotBuildingDamage::FHouse* UHrotBuildingDamage::TakeOut(UWorld* World, const FString& Terrain, const FString& Key, const FIndexed& H)
{
	if (FHouse* Have = Houses.Find(Key)) return Have;
	FTile* Tile = TileOf(World, Terrain, H.Tile, H.bWallTile);
	AStaticMeshActor* S = Tile ? Cast<AStaticMeshActor>(Tile->Static.Get()) : nullptr;
	if (!S) { UE_LOG(LogHrotBuildings, Warning, TEXT("buildings: %s - no tile actor for tile %d,%d"), *Key, H.Tile.X, H.Tile.Y); return nullptr; }
	const UStaticMesh* SM = S->GetStaticMeshComponent()->GetStaticMesh();
	FDynamicMesh3 M; int32 Wall = 0;
	if (!ToDynamic(SM, [&](int32 X) { return X == H.Index; }, M, &Wall))
	{
		UE_LOG(LogHrotBuildings, Warning, TEXT("buildings: %s - tile mesh %s has no CPU data / house ids, not taken out"), *Key, SM ? *SM->GetName() : TEXT("(none)"));
		return nullptr;
	}
	if (M.TriangleCount() == 0)
	{
		TMap<int32, int32> Ids;   // which house ids the tile DOES hold (a stale or rebuilt asset shows here)
		ToDynamic(SM, [&](int32 X) { Ids.FindOrAdd(X)++; return false; }, M);
		FString List; for (const TPair<int32, int32>& P : Ids) List += FString::Printf(TEXT(" %d:%d"), P.Key, P.Value);
		UE_LOG(LogHrotBuildings, Warning, TEXT("buildings: %s - house %d has no triangles in %s (ids:triangles%s)"), *Key, H.Index, *SM->GetName(), *List);
		return nullptr;
	}
	FHouse& House = Houses.Add(Key);
	House.WallMaterial = Wall;
	House.WallMat = SM->GetMaterial(Wall);
	House.GlassMat = SM->GetMaterial(SlotGlass);
	House.TileOrigin = S->GetActorLocation();
	House.Actor = SpawnDynamic(World, S->GetActorTransform(), MoveTemp(M), SM, TEXT("HrotHouse"));
	Tile->Out.Add(H.Index);
	RebuildTile(World, *Tile);
	UE_LOG(LogHrotBuildings, Display, TEXT("buildings: %s taken out of tile %d,%d (house %d)"), *Key, H.Tile.X, H.Tile.Y, H.Index);
	return &House;
}

void UHrotBuildingDamage::Cut(FHouse& House, const FIndexed& H, const FHrotBreachIn& B, bool bLive, UWorld* World)
{
	UDynamicMeshComponent* C = DynOf(House.Actor.Get());
	if (!C || !H.Walls.IsValidIndex(B.Panel)) return;
	const FWall& W = H.Walls[B.Panel];
	const FVector A = Ue(W.A.X, W.A.Y, 0), Bp = Ue(W.B.X, W.B.Y, 0);
	const FVector Dir = (Bp - A).GetSafeNormal2D();
	const float Mid = (B.From + B.To) * 0.5f;
	// the user (2026-12-13): "the small walls and fences when a tank or animal breaches them they should not have the top thin line shown" -
	// on a free-standing wall line a strip left above the hole cannot stand unsupported: a breach reaching near the top goes THROUGH it
	const float WallH = FMath::Max(W.Top - W.Base, 0.1f);
	const bool bThroughTop = H.bWallTile && W.Top - B.Top < FMath::Max(0.5f, 0.35f * WallH);
	const float BTop = bThroughTop ? W.Top + 0.5f : B.Top;
	const FVector Centre = A + Dir * (Mid * 100.0) + FVector(0, 0, (B.Bottom + BTop) * 50.0) - House.TileOrigin;   // tile-local cm
	// a RAGGED outline (the breach's rectangle, its edge jittered - seeded by the breach, so every client cuts the same), extruded through the wall
	UDynamicMesh* Tool = NewObject<UDynamicMesh>(this);
	const float HalfW = FMath::Max(B.To - B.From, 0.1f) * 50.f, HalfH = FMath::Max(BTop - B.Bottom, 0.1f) * 50.f;
	const bool bFloor = B.Bottom <= H.Base + 0.05f;   // a passage from the floor keeps a straight bottom
	FRandomStream Rand(GetTypeHash(FString::Printf(TEXT("%d:%.2f:%.2f"), B.Panel, B.From, B.Bottom)));
	TArray<FVector2D> Poly;
	const int32 Steps = 6;
	const float J = FMath::Min(HalfW, HalfH) * 0.18f;
	auto Edge = [&](FVector2D P0, FVector2D P1, bool bStraight)
	{
		for (int32 K = 0; K < Steps; ++K)
		{
			const FVector2D P = FMath::Lerp(P0, P1, float(K) / Steps);
			const FVector2D Nrm = FVector2D(P1.Y - P0.Y, P0.X - P1.X).GetSafeNormal();   // outward for a counter-clockwise outline
			Poly.Add(bStraight || K == 0 ? P : P + Nrm * Rand.FRandRange(-J, J));
		}
	};
	Edge(FVector2D(-HalfW, -HalfH), FVector2D(HalfW, -HalfH), bFloor);
	Edge(FVector2D(HalfW, -HalfH), FVector2D(HalfW, HalfH), false);
	Edge(FVector2D(HalfW, HalfH), FVector2D(-HalfW, HalfH), bThroughTop);
	Edge(FVector2D(-HalfW, HalfH), FVector2D(-HalfW, -HalfH), false);
	const FVector Normal = FVector::CrossProduct(Dir, FVector::UpVector).GetSafeNormal();
	const FRotator Rot = FRotationMatrix::MakeFromXZ(Dir, Normal).Rotator();   // local X along the wall, Z through it, Y up
	const float Depth = (W.Thickness + 0.4f) * 100.f;
	UGeometryScriptLibrary_MeshPrimitiveFunctions::AppendSimpleExtrudePolygon(Tool, FGeometryScriptPrimitiveOptions(),
		FTransform(Rot, Centre - Normal * (Depth * 0.5f)), Poly, Depth, 0, true, EGeometryScriptPrimitiveOriginMode::Base);
	// TrimInside: our walls are open shells (two faces per panel), so a Subtract's inside / outside is not defined - trim removes what the hole covers
	UGeometryScriptLibrary_MeshBooleanFunctions::ApplyMeshBoolean(C->GetDynamicMesh(), FTransform::Identity, Tool, FTransform::Identity,
		EGeometryScriptBooleanOperation::TrimInside, FGeometryScriptMeshBooleanOptions());
	Tool->MarkAsGarbage();
	// the user: "scorched sides if the hole comes from explosion (and not from bulldozer)" - one decal through the wall (both faces), kept with the
	// house. ⏳ HROT does not yet say what made a breach (a ram / blade reports the hull's centre as its Blast) - asked; until then every hole is scorched
	static UMaterialInterface* Scorch = HrotLoadRooted<UMaterialInterface>(TEXT("/Game/Hrot/Fx/M_HrotWallScorch.M_HrotWallScorch"));
	if (Scorch && B.bExplosion)   // M_HrotWallScorch is darkest inside ~0.45 of its radius: sized so that band lies on the hole's edge
	{
		const float R = FMath::Max(HalfW, HalfH) * 2.2f;
		UGameplayStatics::SpawnDecalAtLocation(World, Scorch, FVector((W.Thickness * 100.f) * 0.5f + 25.f, R, R), Centre + House.TileOrigin,
			FRotator((-Normal).Rotation().Pitch, (-Normal).Rotation().Yaw, Rand.FRandRange(0.f, 360.f)), 0.f);
	}
	if (bLive)
	{
		// away from the blast: the side of the wall the blast was on (Blast in HROT's frame; zero = unknown -> the wall's +normal)
		FVector Away = Normal;
		if (!B.Blast.IsNearlyZero())
		{
			const FVector BlastW = Ue(B.Blast.X, B.Blast.Y, B.Blast.Z);
			if (FVector::DotProduct(BlastW - (Centre + House.TileOrigin), Normal) > 0) Away = -Normal;
		}
		const float Area = (HalfW * HalfH * 4.f) / 10000.f;
		SpawnDebris(World, Centre + House.TileOrigin, Away, FMath::Clamp(int32(Area * 14.f), 10, 40), 6.f, 22.f, 900.f, House.WallMat.Get(), HalfW);
		// ⭐ 2026-12-15 (the user: "such dust but smaller (sized a bit larger than the hole dimension) ... when we ram/hit the building and the hole
		// appears"): the same surge (HrotDust::Surge) from the hole's area - mostly thrown out on the far side of the blow, some back - reaching
		// ~1.5x the hole's size and settling to the wall's foot. Mixed with the blast for a shell, alone for a ram
		const FVector HoleC = Centre + House.TileOrigin;
		const double HoleM = FMath::Max(HalfW, HalfH) * 2.0 / 100.0;
		const int32 Puffs = HrotDust::Surge(World, FMath::Clamp(int32(Area * 10.f) + 12, 16, 70), [&]()
		{
			const FVector DSide = FMath::FRand() < 0.75f ? Away : -Away;
			const FVector DAt = HoleC + Dir * FMath::FRandRange(-HalfW, HalfW) + FVector(0, 0, FMath::FRandRange(-HalfH, HalfH));
			const FVector DOut = (DSide + Dir * FMath::FRandRange(-0.7f, 0.7f)).GetSafeNormal2D();
			return HrotDust::FSource{ DAt, DOut };
		}, FMath::Clamp(HoleM * 1.5, 1.5, 6.0), FMath::Clamp(HoleM * 0.8, 0.8, 4.0), float(Ue(0, 0, H.Base).Z) + 60.f,
			HrotDust::ColourOf(House.WallMat.Get()), float(FMath::Clamp(HoleM / 8.0, 0.25, 0.6)), 0.4f);
		UE_LOG(LogHrotBuildings, Display, TEXT("buildings: house %d hole dust - %d puffs, the hole %.1f m"), H.Index, Puffs, HoleM);
	}
}

bool UHrotBuildingDamage::Pane(const FIndexed& H, const FHouse& House, int32 Panel, int32 Opening, FVector& Corner, FVector& Along, FVector& Up, FVector& Normal, float& Wd, float& Ht) const
{
	if (!H.Walls.IsValidIndex(Panel) || !H.Walls[Panel].Openings.IsValidIndex(Opening)) return false;
	const FWall& W = H.Walls[Panel]; const FOpening& O = W.Openings[Opening];
	const FVector A = Ue(W.A.X, W.A.Y, 0), B = Ue(W.B.X, W.B.Y, 0);
	Along = (B - A).GetSafeNormal2D(); Up = FVector::UpVector; Normal = FVector::CrossProduct(Along, Up).GetSafeNormal();
	const float F = 6.f;   // the frame (terrain_look.py build_panels: 0.06 m)
	Corner = A + Along * (O.At * 100.f + F) + FVector(0, 0, O.Sill * 100.f + F);
	Wd = O.Width * 100.f - 2 * F; Ht = (O.Head - O.Sill) * 100.f - 2 * F;
	return Wd > 1.f && Ht > 1.f;
}

void UHrotBuildingDamage::Crack(FHouse& House, const FIndexed& H, const FHrotWindowIn& Wd, int32 Which, UWorld* World, bool bLive)
{
	static UMaterialInterface* CrackMat = HrotLoadRooted<UMaterialInterface>(TEXT("/Game/Hrot/Fx/M_HrotGlassCrack.M_HrotGlassCrack"));
	static UStaticMesh* Plane = HrotLoadRooted<UStaticMesh>(TEXT("/Engine/BasicShapes/Plane.Plane"));
	FVector Corner, Along, Up, Normal; float W, Ht;
	if (!CrackMat || !Plane || !Pane(H, House, Wd.Panel, Wd.Opening, Corner, Along, Up, Normal, W, Ht)) return;
	const float U = (Which == 0 ? Wd.U0 : Wd.U1) / 255.f, V = (Which == 0 ? Wd.V0 : Wd.V1) / 255.f;
	// a bullet hole (hrot_glass_crack_tex.py): one of four variants, turned at random; its cracks reach the quad's edge - sized to the nearer frame
	const float Pu = U * W, Pv = V * Ht;
	const float Size = FMath::Clamp(2.f * FMath::Min(FMath::Min(Pu, W - Pu), FMath::Min(Pv, Ht - Pv)) + 8.f, 14.f, 60.f) / 100.f;
	FRandomStream Pick(int32(Wd.Panel * 7919 + Wd.Opening * 131 + Which * 17 + H.Index));
	static UTexture* Tex[4] = { nullptr, nullptr, nullptr, nullptr };
	for (int32 I = 0; I < 4; ++I) if (!Tex[I]) Tex[I] = HrotLoadRooted<UTexture>(*FString::Printf(TEXT("/Game/Hrot/Fx/Cracks/T_HrotGlassCrack_%d.T_HrotGlassCrack_%d"), I, I));
	UMaterialInstanceDynamic* Mi = UMaterialInstanceDynamic::Create(CrackMat, this);
	if (UTexture* T = Tex[Pick.RandRange(0, 3)]) Mi->SetTextureParameterValue(TEXT("Crack"), T);
	const FVector Spin = Along.RotateAngleAxis(Pick.FRandRange(0.f, 360.f), Normal);
	if (bLive)   // the round through the pane
		if (UHrotSoundscape* Snd = UHrotSoundscape::Get(World)) PlayGlass(World, Snd->Pick(TEXT("hit/glass")), Corner + Along * Pu + Up * Pv, 0.9f);
	// measured: one quad on the inner face sat BEHIND the translucent pane and only its tips showed - one on each face, drawn after the glass
	for (const float Side : { 1.f, -1.f })
	{
		const FVector At = Corner + Along * (U * W) + Up * (V * Ht) + Normal * (0.8f * Side);
		FActorSpawnParameters SP; SP.ObjectFlags |= RF_Transient;
		AStaticMeshActor* A = World->SpawnActor<AStaticMeshActor>(AStaticMeshActor::StaticClass(), FTransform(FRotationMatrix::MakeFromZX(Normal * Side, Spin).Rotator(), At, FVector(Size)), SP);
		if (!A) continue;
		UStaticMeshComponent* C = A->GetStaticMeshComponent();
		C->SetMobility(EComponentMobility::Movable);
		C->SetStaticMesh(Plane);
		C->SetMaterial(0, Mi);
		C->SetCollisionEnabled(ECollisionEnabled::NoCollision);
		C->SetCastShadow(false);
		C->SetTranslucentSortPriority(10);
		House.Cracks.Add(int64(Wd.Panel) * 100000 + Wd.Opening, A);
	}
}

void UHrotBuildingDamage::BreakGlass(FHouse& House, const FIndexed& H, int32 Panel, int32 Opening, bool bLive, UWorld* World)
{
	UDynamicMeshComponent* C = DynOf(House.Actor.Get());
	if (!C) return;
	const int32 Part = Panel * 256 + Opening + 1;
	int32 Removed = 0;
	C->GetDynamicMesh()->EditMesh([&](FDynamicMesh3& M)
	{
		const FDynamicMeshUVOverlay* U1 = M.Attributes()->GetUVLayer(1);
		const FDynamicMeshMaterialAttribute* Mat = M.Attributes()->GetMaterialID();
		TArray<int32> Doomed;
		for (int32 Tid : M.TriangleIndicesItr())
		{
			if (Mat->GetValue(Tid) != SlotGlass || !U1->IsSetTriangle(Tid)) continue;
			if (FMath::RoundToInt(U1->GetElement(U1->GetTriangle(Tid).A).Y) == Part) Doomed.Add(Tid);
		}
		for (int32 Tid : Doomed) if (M.RemoveTriangle(Tid) == EMeshResult::Ok) ++Removed;
	});
	UE_LOG(LogHrotBuildings, Display, TEXT("buildings: window %d/%d broken (%d glass triangles)"), Panel, Opening, Removed);
	const int64 Id = int64(Panel) * 100000 + Opening;
	TArray<TWeakObjectPtr<AActor>> Old; House.Cracks.MultiFind(Id, Old); for (const TWeakObjectPtr<AActor>& A : Old) if (A.IsValid()) A->Destroy();
	House.Cracks.Remove(Id);
	FVector Corner, Along, Up, Normal; float W, Ht;
	if (!Pane(H, House, Panel, Opening, Corner, Along, Up, Normal, W, Ht)) return;
	// shards left in the frame (HROT's own look: an open hole with shards left in the frame): jagged triangles from each edge inward
	FDynamicMesh3 M; M.EnableAttributes(); M.Attributes()->EnableMaterialID();
	FRandomStream R(int32(Id) * 31 + H.Index);
	auto L = [&](float U, float V) { return FVector3d(Corner + Along * U + Up * V - House.TileOrigin); };
	const FVector2f Edges[4][2] = { { {0, 0}, {1, 0} }, { {1, 0}, {1, 1} }, { {1, 1}, {0, 1} }, { {0, 1}, {0, 0} } };
	for (const auto& E : Edges)
	{
		const int32 N = R.RandRange(1, 3);
		for (int32 K = 0; K < N; ++K)
		{
			const float S0 = R.FRandRange(0.f, 0.7f), S1 = FMath::Min(S0 + R.FRandRange(0.15f, 0.35f), 1.f), Sm = (S0 + S1) * 0.5f;
			const FVector2f P0 = FMath::Lerp(E[0], E[1], S0), P1 = FMath::Lerp(E[0], E[1], S1), Pm = FMath::Lerp(E[0], E[1], Sm);
			const FVector2f In = FVector2f(0.5f, 0.5f) - Pm;
			const FVector2f Tip = Pm + In * R.FRandRange(0.25f, 0.7f);
			const int32 Va = M.AppendVertex(L(P0.X * W, P0.Y * Ht)), Vb = M.AppendVertex(L(P1.X * W, P1.Y * Ht)), Vc = M.AppendVertex(L(Tip.X * W, Tip.Y * Ht));
			const int32 Tid = M.AppendTriangle(Va, Vb, Vc);
			if (Tid >= 0) M.Attributes()->GetMaterialID()->SetValue(Tid, 0);
		}
	}
	if (AActor* Sh = SpawnDynamic(World, FTransform(House.TileOrigin), MoveTemp(M), nullptr, TEXT("HrotShards")))
		if (UDynamicMeshComponent* Sc = DynOf(Sh))
		{
			UGeometryScriptLibrary_MeshNormalsFunctions::RecomputeNormals(Sc->GetDynamicMesh(), FGeometryScriptCalculateNormalsOptions());
			Sc->SetMaterial(0, House.GlassMat.Get());
		}
	if (bLive)   // the pane shattering: its glass falling out
	{
		const FVector Mid = Corner + Along * (W * 0.5f) + Up * (Ht * 0.5f);
		PlayGlass(World, GlassShatter(R.RandRange(0, 6)), Mid, 1.0f);
		if (UHrotSoundscape* Snd = UHrotSoundscape::Get(World)) PlayGlass(World, Snd->Pick(TEXT("hit/glass")), Mid, 0.8f);
	}
	if (bLive)   // the burst: glass flies out of the frame and fades like the wall debris
		SpawnDebris(World, Corner + Along * (W * 0.5f) + Up * (Ht * 0.5f), Normal * (R.FRand() < 0.5f ? 1.f : -1.f), 18, 3.f, 9.f, 450.f, House.GlassMat.Get(),
			FMath::Min(W, Ht) * 0.4f, true);
}

void UHrotBuildingDamage::Collapse(UWorld* World, FHouse& House, const FIndexed& H, bool bLive)
{
	House.bCollapsed = true;
	const UStaticMesh* SM = nullptr;
	if (FTile* T = Tiles.Find(FIntVector(H.Tile.X, H.Tile.Y, H.bWallTile ? 1 : 0))) if (AStaticMeshActor* S = Cast<AStaticMeshActor>(T->Static.Get())) SM = S->GetStaticMeshComponent()->GetStaticMesh();
	if (AActor* A = House.Actor.Get()) A->Destroy();
	if (H.Footprint.Num() < 3) return;
	// HROT's own rubble rule (RubbleMound): a heap whose top is 55 % of the footprint, blocks on it
	FVector2D C2(0, 0); for (const FVector2D& P : H.Footprint) C2 += P; C2 /= H.Footprint.Num();
	// T-101: a solid's heap height is HROT's (SolidCollapse.RubbleHeight, 18 % of its height: a tank drives over it); a house's is our own rule
	const float Height = House.RubbleHeight > 0.f ? FMath::Max(House.RubbleHeight, 0.3f) : FMath::Clamp((H.Top - H.Base) * 0.4f + 0.6f, 1.2f, 5.0f);
	auto L = [&](double X, double Y, double Z) { return FVector3d(Ue(X, Y, Z) - House.TileOrigin); };
	const int32 N = H.Footprint.Num();
	// the heap's height at a point: rising over a 2.5 m ramp from the footprint's edge (signed distance, inside > 0) to Height, rough
	auto Inside = [&](const FVector2D& P)
	{
		bool In = false;
		for (int32 I = 0, J = N - 1; I < N; J = I++)
			if (((H.Footprint[I].Y > P.Y) != (H.Footprint[J].Y > P.Y)) &&
				(P.X < (H.Footprint[J].X - H.Footprint[I].X) * (P.Y - H.Footprint[I].Y) / (H.Footprint[J].Y - H.Footprint[I].Y) + H.Footprint[I].X)) In = !In;
		return In;
	};
	auto EdgeDist = [&](const FVector2D& P)
	{
		double Best = TNumericLimits<double>::Max();
		for (int32 I = 0; I < N; ++I)
		{
			const FVector2D A = H.Footprint[I], B2 = H.Footprint[(I + 1) % N];
			const FVector2D AB = B2 - A; const double T = FMath::Clamp(FVector2D::DotProduct(P - A, AB) / FMath::Max(AB.SizeSquared(), 1e-6), 0.0, 1.0);
			Best = FMath::Min(Best, FVector2D::Distance(P, A + AB * T));
		}
		return Inside(P) ? Best : -Best;
	};
	auto HeapZ = [&](const FVector2D& P)
	{
		// a ragged outline (2026-12-15: the heap followed the footprint's straight edges - a square plate on the yard)
		const double D = EdgeDist(P) + 0.9 * FMath::PerlinNoise2D(FVector2D(P.X * 0.55, P.Y * 0.55)) + 0.35 * FMath::PerlinNoise2D(FVector2D(P.X * 1.9, P.Y * 1.9));
		if (D < -1.2) return double(H.Base) - 0.05;
		const double Ramp = FMath::Clamp((D + 1.2) / 3.7, 0.0, 1.0);
		const double Noise = 0.75 + 0.35 * FMath::PerlinNoise2D(FVector2D(P.X * 0.45, P.Y * 0.45)) + 0.15 * FMath::PerlinNoise2D(FVector2D(P.X * 1.7, P.Y * 1.7));
		return double(H.Base) + Height * FMath::Sqrt(Ramp) * Noise;
	};
	FBox2D Bb(H.Footprint); Bb = Bb.ExpandBy(2.5);
	const double Cell = 0.5;
	const int32 Nx = FMath::Clamp(int32(Bb.GetSize().X / Cell) + 1, 2, 200), Ny = FMath::Clamp(int32(Bb.GetSize().Y / Cell) + 1, 2, 200);
	FDynamicMesh3 M; M.EnableAttributes(); M.Attributes()->EnableMaterialID();
	TArray<int32> G; G.SetNum(Nx * Ny); TArray<double> Gz; Gz.SetNum(Nx * Ny);
	for (int32 Y = 0; Y < Ny; ++Y) for (int32 X = 0; X < Nx; ++X)
	{
		const FVector2D P = Bb.Min + FVector2D(X * Bb.GetSize().X / (Nx - 1), Y * Bb.GetSize().Y / (Ny - 1));
		Gz[Y * Nx + X] = HeapZ(P);
		G[Y * Nx + X] = M.AppendVertex(L(P.X, P.Y, Gz[Y * Nx + X]));
	}
	for (int32 Y = 0; Y + 1 < Ny; ++Y) for (int32 X = 0; X + 1 < Nx; ++X)
	{
		const int32 A = G[Y * Nx + X], B2 = G[Y * Nx + X + 1], C = G[(Y + 1) * Nx + X + 1], D = G[(Y + 1) * Nx + X];
		// no flat skirt on the ground round the heap (it showed as a sharp-edged plate): a cell lying wholly at the base is left out - the dust
		// decal below covers the ground there and blends it into the terrain
		const double Flat = double(H.Base) + 0.01;
		if (Gz[Y * Nx + X] <= Flat && Gz[Y * Nx + X + 1] <= Flat && Gz[(Y + 1) * Nx + X + 1] <= Flat && Gz[(Y + 1) * Nx + X] <= Flat) continue;
		for (const FIndex3i& T : { FIndex3i(A, B2, C), FIndex3i(A, C, D) })   // up-facing (measured: the other winding drew the heap black from above)
		{
			const int32 Tid = M.AppendTriangle(T);
			if (Tid >= 0) M.Attributes()->GetMaterialID()->SetValue(Tid, House.WallMaterial);
		}
	}
	// the heap's own normals: the grid is built by hand, so its normal overlay is EMPTY, and RecomputeNormals below only refreshes elements that
	// exist ⇒ zero normals, drawn unlit (black) - measured on solid-yard 2026-12-15 (the blocks, from AppendBox, carry their own)
	UE::Geometry::FMeshNormals::InitializeOverlayToPerVertexNormals(M.Attributes()->PrimaryNormals(), false);
	FTransform At(House.TileOrigin);
	AActor* R = SpawnDynamic(World, At, MoveTemp(M), SM, TEXT("HrotRubble"));
	if (UDynamicMeshComponent* RC = DynOf(R))
	{
		FRandomStream Rand(GetTypeHash(H.Index) ^ GetTypeHash(H.Tile));
		FGeometryScriptPrimitiveOptions O;
		const int32 Blocks = FMath::Clamp(int32(H.Footprint.Num() * 6), 30, 60);
		for (int32 K = 0; K < Blocks; ++K)   // blocks and broken wall slabs, lying on the heap (lower ones larger, the outer ones on the slope)
		{
			const float Rr = FMath::Sqrt(Rand.FRand());
			const FVector2D P = C2 + (H.Footprint[Rand.RandRange(0, N - 1)] - C2) * (Rr * 0.95f);
			const float Z = float(HeapZ(P));
			const bool bSlab = Rand.FRand() < 0.3f;
			const float S = bSlab ? Rand.FRandRange(120.f, 260.f) : Rand.FRandRange(30.f, 90.f);
			UGeometryScriptLibrary_MeshPrimitiveFunctions::AppendBox(RC->GetDynamicMesh(), O,
				FTransform(FRotator(Rand.FRandRange(-40, 40), Rand.FRandRange(0, 360), Rand.FRandRange(-40, 40)), L(P.X, P.Y, Z)),
				S, bSlab ? S * Rand.FRandRange(0.5f, 0.9f) : S * Rand.FRandRange(0.6f, 1.4f), bSlab ? 25.f : S * 0.7f, 0, 0, 0, EGeometryScriptPrimitiveOriginMode::Center);
		}

		RC->GetDynamicMesh()->EditMesh([&](FDynamicMesh3& D) { if (D.HasAttributes() && D.Attributes()->HasMaterialID()) for (int32 Tid : D.TriangleIndicesItr()) D.Attributes()->GetMaterialID()->SetValue(Tid, House.WallMaterial); });
		UGeometryScriptLibrary_MeshUVFunctions::SetMeshUVsFromBoxProjection(RC->GetDynamicMesh(), 0, FTransform(FQuat::Identity, FVector(L(C2.X, C2.Y, H.Base)), FVector(3.0)),
			FGeometryScriptMeshSelection());
		UGeometryScriptLibrary_MeshNormalsFunctions::RecomputeNormals(RC->GetDynamicMesh(), FGeometryScriptCalculateNormalsOptions());
	}
	House.Rubble = R;
	// the dust and grit of the walls settled round the heap, thinning out into the terrain: a decal on the rubble actor (it goes with the heap on a
	// restore). Full under the heap, fading over ~4 m beyond it; the colour of the walls' dust
	static UMaterialInterface* DustMat = HrotLoadRooted<UMaterialInterface>(TEXT("/Game/Hrot/Fx/M_HrotRubbleDust.M_HrotRubbleDust"));
	if (R && DustMat && R->GetRootComponent())
	{
		const FBox2D Fp(H.Footprint);
		const double Rin = Fp.GetExtent().Size(), Rout = Rin + 5.0;
		const HrotMark::ESurface Sf = HrotMark::SurfaceOf(House.WallMat.IsValid() ? House.WallMat->GetName() : FString());
		const FLinearColor Dust = Sf == HrotMark::ESurface::Brick ? FLinearColor(0.42f, 0.27f, 0.20f) : Sf == HrotMark::ESurface::Concrete ? FLinearColor(0.50f, 0.49f, 0.46f)
			: Sf == HrotMark::ESurface::Wood ? FLinearColor(0.45f, 0.36f, 0.26f) : FLinearColor(0.50f, 0.48f, 0.44f);
		UMaterialInstanceDynamic* Mi = UMaterialInstanceDynamic::Create(DustMat, R);
		Mi->SetScalarParameterValue(TEXT("Inner"), float(Rin / Rout) * 0.85f);
		Mi->SetVectorParameterValue(TEXT("Color"), Dust);
		UDecalComponent* Dc = NewObject<UDecalComponent>(R);
		Dc->SetDecalMaterial(Mi);
		Dc->DecalSize = FVector(150.0, Rout * 100.0, Rout * 100.0);   // 1.5 m up and down: the ground and the heap, not a neighbour's wall
		Dc->SetupAttachment(R->GetRootComponent());
		Dc->RegisterComponent();
		Dc->SetWorldLocationAndRotation(Ue(C2.X, C2.Y, H.Base), FRotator(-90.f, 0.f, 0.f));
		UE_LOG(LogHrotBuildings, Display, TEXT("buildings: house %d rubble dust %.1f m round (heap %.1f m)"), H.Index, Rout, Rin);
	}
	if (bLive)
	{
		if (House.bBlastCollapse) UHrotExplosionFx::Explode(World, Ue(C2.X, C2.Y, H.Base + 1.0), FVector::UpVector, EHrotBlast::TankHE);   // the blast
		// ⭐ 2026-12-15 (the user: "a temporary dust cloud around the building in the color of the debris and the size of the area affected, so that
		// it hides the collapse for a while"): a billowing cloud over the footprint + 3 m, as high as the building stood, in the walls' dust colour -
		// dense for ~12 s (the heap appears inside it), settling and thinning from the top down, the ground layer lingering ~55 s. For a blast and a ram alike
		{
			// the dust surge from the base: released over ~2 s (the building coming down), from the footprint and mostly its walls, thrown out from
			// the centre ~4-9 m past the walls and up to the building's height, then settling; the ground layer lingers ~55 s
			const FBox2D DArea(H.Footprint);
			const double Tall = FMath::Clamp(double(H.Top - H.Base), 2.5, 12.0);
			const FVector2D DSz = DArea.GetSize();
			const int32 Count = FMath::Clamp(int32(DSz.X * DSz.Y / 2.0) + 40, 60, 260);
			const int32 Puffs = HrotDust::Surge(World, Count, [&]()
			{
				FVector2D DP = DArea.Min + FVector2D(DSz.X * FMath::FRand(), DSz.Y * FMath::FRand());
				if (FMath::FRand() < 0.6f) { const int32 E = FMath::RandRange(0, N - 1); DP = FMath::Lerp(H.Footprint[E], H.Footprint[(E + 1) % N], FMath::FRand()); }   // most break out along the walls
				FVector2D DOut = DP - C2; if (DOut.SizeSquared() < 0.01) DOut = FVector2D(FMath::FRandRange(-1.f, 1.f), FMath::FRandRange(-1.f, 1.f));
				DOut = DOut.GetSafeNormal().GetRotated(FMath::FRandRange(-25.f, 25.f));
				return HrotDust::FSource{ Ue(DP.X, DP.Y, H.Base + 0.7), FVector(DOut.X, -DOut.Y, 0) };   // Unreal's Y is HROT's -Y (Ue)
			}, FMath::Clamp(FMath::Max(DSz.X, DSz.Y) * 0.6, 4.0, 9.0), Tall, float(Ue(C2.X, C2.Y, H.Base).Z) + 120.f, HrotDust::ColourOf(House.WallMat.Get()), 1.f, 2.f);
			UE_LOG(LogHrotBuildings, Display, TEXT("buildings: house %d collapse dust cloud - %d puffs over %.0f x %.0f m, %.0f m high"), H.Index, Puffs, DSz.X, DSz.Y, Tall);
		}
		SpawnDebris(World, Ue(C2.X, C2.Y, H.Base + Height), FVector::UpVector, 50, 15.f, 55.f, 700.f, House.WallMat.Get(), 300.f);
	}
	UE_LOG(LogHrotBuildings, Display, TEXT("buildings: house %d collapsed to rubble%s"), H.Index, bLive ? TEXT(" (live)") : TEXT(""));
}

void UHrotBuildingDamage::SpawnDebris(UWorld* World, const FVector& At, const FVector& Away, int32 Count, float MinCm, float MaxCm, float Speed, UMaterialInterface* Mat, float Spread, bool bFlat)
{
	static UStaticMesh* Cube = HrotLoadRooted<UStaticMesh>(TEXT("/Engine/BasicShapes/Cube.Cube"));
	if (!Cube || !World) return;
	FRandomStream R(int32(At.X * 7 + At.Y * 13 + At.Z));
	for (int32 I = 0; I < Count; ++I)
	{
		const FVector P = At + FVector(R.FRandRange(-Spread, Spread), R.FRandRange(-Spread, Spread), R.FRandRange(-Spread * 0.5f, Spread * 0.5f)) * 0.6f;
		FActorSpawnParameters SP; SP.ObjectFlags |= RF_Transient; SP.SpawnCollisionHandlingOverride = ESpawnActorCollisionHandlingMethod::AlwaysSpawn;
		AStaticMeshActor* A = World->SpawnActor<AStaticMeshActor>(AStaticMeshActor::StaticClass(), FTransform(FRotator(R.FRandRange(0, 360), R.FRandRange(0, 360), R.FRandRange(0, 360)), P), SP);
		if (!A) continue;
		UStaticMeshComponent* C = A->GetStaticMeshComponent();
		C->SetMobility(EComponentMobility::Movable);
		C->SetStaticMesh(Cube);
		if (Mat) C->SetMaterial(0, Mat);
		const float S = R.FRandRange(MinCm, MaxCm) / 100.f;   // the cube is 1 m
		const FVector Scale(S, S * R.FRandRange(0.5f, 1.3f), bFlat ? 0.006f : S * R.FRandRange(0.4f, 1.0f));
		A->SetActorScale3D(Scale);
		C->SetCollisionProfileName(TEXT("PhysicsActor"));
		C->SetCastShadow(S > 0.25f);
		C->SetSimulatePhysics(true);
		const FVector V = (Away + FVector(R.FRandRange(-0.6f, 0.6f), R.FRandRange(-0.6f, 0.6f), R.FRandRange(0.1f, 0.9f))).GetSafeNormal() * Speed * R.FRandRange(0.4f, 1.0f);
		C->SetPhysicsLinearVelocity(V);
		C->SetPhysicsAngularVelocityInDegrees(FVector(R.FRandRange(-720, 720), R.FRandRange(-720, 720), R.FRandRange(-720, 720)));
		Debris.Add({ A, World->GetTimeSeconds(), R.FRandRange(5.0, 8.0), Scale });
	}
}

void UHrotBuildingDamage::TickDebris(UWorld* World)
{
	if (!World) return;
	const double Now = World->GetTimeSeconds();
	for (int32 I = Debris.Num() - 1; I >= 0; --I)
	{
		FDebris& D = Debris[I];
		AActor* A = D.A.Get();
		const double Age = Now - D.Born;
		if (!A || Age > D.Life + 1.5) { if (A) A->Destroy(); Debris.RemoveAtSwap(I); continue; }
		if (Age > D.Life) A->SetActorScale3D(D.Scale * float(1.0 - (Age - D.Life) / 1.5));   // shrink away, then gone
	}
}

void UHrotBuildingDamage::Apply(UWorld* World, const FString& Terrain, const FHrotBuildingDamageIn& In, double SimNow)
{
	// U-71 (user 2026-12-30: "in preview mode when i press STOP the world rewinds to initial but unreal keeps the building destructions"): the gateway
	// DISPOSES a house's damage when HROT's world goes back (STOP, a seek back, a reload - measured: "alive 0" for every damaged house at each epoch) -
	// the house is put back whole into its tile (was: "restoring it is later work")
	if (!In.bAlive) { PutBack(World, Terrain, In.Key); return; }
	if (!LoadIndex(Terrain)) return;
	const FIndexed* H = Index.Find(In.Key);
	if (!H) { UE_LOG(LogHrotBuildings, Warning, TEXT("buildings: %s is not in the index"), *In.Key); return; }
	FHouse* House = TakeOut(World, Terrain, In.Key, *H);
	if (!House || House->bCollapsed) return;
	auto Live = [&](double At) { return At > 0 && SimNow - At < 3.0; };   // the gateway's rule: 0 = from a save; an old stamp = state at join
	for (const FHrotBreachIn& B : In.Breaches)
	{
		const FString Id = FString::Printf(TEXT("%d:%.2f:%.2f:%.2f:%.2f"), B.Panel, B.From, B.To, B.Bottom, B.Top);
		if (House->Cuts.Contains(Id)) continue;
		House->Cuts.Add(Id);
		Cut(*House, *H, B, Live(B.MadeAt), World);
	}
	for (const FHrotWindowIn& Wd : In.Windows)
	{
		const int64 Id = int64(Wd.Panel) * 100000 + Wd.Opening;
		if (House->Broken.Contains(Id)) continue;
		int32& Had = House->Hits.FindOrAdd(Id);
		if (Wd.Hits >= 3) { House->Broken.Add(Id); BreakGlass(*House, *H, Wd.Panel, Wd.Opening, Live(Wd.HitAt), World); continue; }
		for (int32 K = Had; K < FMath::Min<int32>(Wd.Hits, 2); ++K) Crack(*House, *H, Wd, K, World, Live(Wd.HitAt));   // the first hit cracks at (U0, V0), the second at (U1, V1)
		Had = FMath::Max<int32>(Had, Wd.Hits);
	}
	if (In.bCollapsed)
	{
		House->RubbleHeight = In.RubbleHeight; House->bBlastCollapse = In.bBlastCollapse;
		Collapse(World, *House, *H, Live(In.CollapsedAt));
		for (TPair<FString, FDoor>& D : Doors) if (D.Value.House == In.Key) { if (AActor* A = D.Value.Leaf.Get()) A->SetActorHiddenInGame(true); if (AActor* B = D.Value.Leaf2.Get()) B->SetActorHiddenInGame(true); }   // DD-041: under the rubble
	}
}

void UHrotBuildingDamage::PutBack(UWorld* World, const FString& Terrain, const FString& Key)
{
	FHouse* House = Houses.Find(Key);
	if (!House) return;   // never taken out: nothing drawn differs
	if (AActor* A = House->Actor.Get()) A->Destroy();
	if (AActor* R = House->Rubble.Get()) R->Destroy();
	for (const TPair<int64, TWeakObjectPtr<AActor>>& C : House->Cracks) if (AActor* A = C.Value.Get()) A->Destroy();
	Houses.Remove(Key);
	for (TPair<FString, FDoor>& D : Doors) if (D.Value.House == Key) { if (AActor* A = D.Value.Leaf.Get()) A->SetActorHiddenInGame(D.Value.State == 3); if (AActor* B = D.Value.Leaf2.Get()) B->SetActorHiddenInGame(D.Value.State == 3); }   // out from under the rubble
	const FIndexed* H = LoadIndex(Terrain) ? Index.Find(Key) : nullptr;
	FTile* Tile = H ? Tiles.Find(FIntVector(H->Tile.X, H->Tile.Y, H->bWallTile ? 1 : 0)) : nullptr;
	if (!Tile) { UE_LOG(LogHrotBuildings, Warning, TEXT("buildings: %s put back - no tile of it known"), *Key); return; }
	Tile->Out.Remove(H->Index);
	if (Tile->Out.Num() == 0)   // the tile is whole again: its own static mesh, the stand-in rest gone
	{
		if (AActor* Dyn = Tile->Dynamic.Get()) Dyn->Destroy();
		Tile->Dynamic = nullptr;
		if (AStaticMeshActor* S = Cast<AStaticMeshActor>(Tile->Static.Get())) { S->SetActorHiddenInGame(false); S->GetStaticMeshComponent()->SetVisibility(true); }
	}
	else RebuildTile(World, *Tile);
	UE_LOG(LogHrotBuildings, Display, TEXT("buildings: %s put back whole (HROT's damage gone)"), *Key);
}

void UHrotBuildingDamage::Tick(UWorld* World, const FString& Terrain, double SimNow)
{
	if (World && !Terrain.IsEmpty()) { LastWorld = World; LastTerrain = Terrain; LastSimNow = SimNow; }   // no station yet: the Test* terrain stays
	if (Debris.Num()) TickDebris(World ? World : LastWorld.Get());
	if (World && !Terrain.IsEmpty()) TickDoors(World, SimNow);   // DD-041
	if (Pending.Num() == 0 || !World || Terrain.IsEmpty()) return;
	TArray<FHrotBuildingDamageIn> Now = MoveTemp(Pending); Pending.Reset();
	for (const FHrotBuildingDamageIn& In : Now) Apply(World, Terrain, In, SimNow);
}

bool UHrotBuildingDamage::HouseShape(const FString& Terrain, const FString& Key, TArray<FVector2D>& OutFootprint, float& OutBase, float& OutTop)
{
	if (!LoadIndex(Terrain)) return false;
	const FIndexed* H = Index.Find(Key);
	if (!H) return false;
	OutFootprint = H->Footprint; OutBase = H->Base; OutTop = H->Top;
	return true;
}

void UHrotBuildingDamage::Char(UWorld* World, const FString& Terrain, const FString& Key)
{
	if (!World || !LoadIndex(Terrain)) return;
	const FIndexed* H = Index.Find(Key);
	if (!H) return;
	FHouse* House = TakeOut(World, Terrain, Key, *H);
	if (!House || House->bCollapsed) return;
	static UMaterialInterface* Burnt = HrotLoadRooted<UMaterialInterface>(TEXT("/Game/Hrot/Fx/M_HrotBurnt.M_HrotBurnt"));
	if (UDynamicMeshComponent* C = DynOf(House->Actor.Get()); C && Burnt)
		for (int32 I = 0; I < C->GetNumMaterials(); ++I) if (I != SlotGlass) C->SetMaterial(I, Burnt);
	UE_LOG(LogHrotBuildings, Display, TEXT("buildings: %s burnt out (charred)"), *Key);
}

bool UHrotBuildingDamage::TestDamage(const FString& Key, int32 Panel, float From, float To, float Bottom, float Top, bool bCollapse, bool bLive)
{
	UWorld* W = LastWorld.Get();
	if (!W || !LoadIndex(LastTerrain) || !Index.Contains(Key)) return false;
	FHrotBuildingDamageIn In; In.Key = Key; In.bAlive = true;
	const double Now = 1000.0;
	if (Panel >= 0) In.Breaches.Add({ Panel, From, To, Bottom, Top, bLive ? Now : 0.0, FVector::ZeroVector });
	In.bCollapsed = bCollapse; In.CollapsedAt = bLive ? Now : 0.0;
	Apply(W, LastTerrain, In, Now);
	return Houses.Contains(Key);
}

bool UHrotBuildingDamage::TestHitWindow(const FString& Key, int32 Panel, int32 Opening, int32 Hits, int32 U0, int32 V0, int32 U1, int32 V1, bool bLive)
{
	UWorld* W = LastWorld.Get();
	if (!W || !LoadIndex(LastTerrain) || !Index.Contains(Key)) return false;
	FHrotBuildingDamageIn In; In.Key = Key; In.bAlive = true;
	FHrotWindowIn Wd; Wd.Panel = Panel; Wd.Opening = Opening; Wd.Hits = uint8(Hits); Wd.HitAt = bLive ? 1000.0 : 0.0;
	Wd.U0 = uint8(U0); Wd.V0 = uint8(V0); Wd.U1 = uint8(U1); Wd.V1 = uint8(V1);
	In.Windows.Add(Wd);
	Apply(W, LastTerrain, In, 1000.0);
	return Houses.Contains(Key);
}

bool UHrotBuildingDamage::TestBreakWindow(const FString& Key, int32 Panel, int32 Opening, bool bLive)
{
	UWorld* W = LastWorld.Get();
	if (!W || !LoadIndex(LastTerrain) || !Index.Contains(Key)) return false;
	FHrotBuildingDamageIn In; In.Key = Key; In.bAlive = true;
	FHrotWindowIn Wd; Wd.Panel = Panel; Wd.Opening = Opening; Wd.Hits = 3; Wd.HitAt = bLive ? 1000.0 : 0.0; In.Windows.Add(Wd);
	Apply(W, LastTerrain, In, 1000.0);
	return Houses.Contains(Key);
}

// ── DD-041: doors ── every door leaf of a panel house is a hinged actor (the house mesh has none); HROT's DoorState swings it.

void UHrotBuildingDamage::SpawnDoors(UWorld* World, const FString& Terrain)
{
	DoorsRetryAt = World->GetRealTimeSeconds() + 2.0;
	if (!LoadIndex(Terrain)) { DoorsTerrain = Terrain; return; }   // no index: no doors drawn (nothing to retry)
	static UStaticMesh* Cube = HrotLoadRooted<UStaticMesh>(TEXT("/Engine/BasicShapes/Cube.Cube"));
	int32 N = 0;
	for (const TPair<FString, FIndexed>& It : Index)
	{
		const FIndexed& H = It.Value;
		if (H.Doors.Num() == 0) continue;
		FTile* Tile = TileOf(World, Terrain, H.Tile);
		AStaticMeshActor* S = Tile ? Cast<AStaticMeshActor>(Tile->Static.Get()) : nullptr;
		if (!S) return;   // the level is not up yet: try again later
		UMaterialInterface* Mat = S->GetStaticMeshComponent()->GetStaticMesh()->GetMaterial(SlotDoor);
		for (const FDoorRef& R : H.Doors)
		{
			if (Doors.Contains(R.Key) || !H.Walls.IsValidIndex(R.Panel) || !H.Walls[R.Panel].Openings.IsValidIndex(R.Opening)) continue;
			const FWall& W = H.Walls[R.Panel]; const FOpening& O = W.Openings[R.Opening];
			const FVector2D E = (W.B - W.A).GetSafeNormal(), Nn = FVector2D(E.Y, -E.X) * R.Into;
			FDoor D; D.House = It.Key; D.Initial = R.Initial;
			D.Along = Ue(E.X, E.Y, 0).GetSafeNormal(); D.Into = Ue(Nn.X, Nn.Y, 0).GetSafeNormal();
			const FVector2D Hg = W.A + E * (O.At + 0.02f);
			D.Hinge = Ue(Hg.X, Hg.Y, O.Sill + 0.005f);
			D.Width = (O.Width - 0.04f) * 100.f; D.Height = (O.Head - O.Sill - 0.015f) * 100.f;
			D.Kind = R.Kind;
			auto Leaf = [&](const FVector& At) -> AStaticMeshActor*
			{
				FActorSpawnParameters P; P.ObjectFlags |= RF_Transient;
				AStaticMeshActor* A = World->SpawnActor<AStaticMeshActor>(AStaticMeshActor::StaticClass(), FTransform(At), P);
				if (!A) return nullptr;
				UStaticMeshComponent* C = A->GetStaticMeshComponent();
				C->SetMobility(EComponentMobility::Movable);
				C->SetStaticMesh(Cube);
				if (Mat) C->SetMaterial(0, Mat);
				C->SetCollisionEnabled(ECollisionEnabled::NoCollision);
				return A;
			};
			AStaticMeshActor* A = Leaf(D.Hinge);
			if (!A) continue;
			D.Leaf = A;
			if (D.Kind == 1)   // U-71: a DOUBLE door - two half leaves, the second hinged at the far jamb, both swinging into the house
			{
				D.Width *= 0.5f;
				D.Hinge2 = D.Hinge + D.Along * (O.Width - 0.04f) * 100.f;
				D.Leaf2 = Leaf(D.Hinge2);
			}
			SetDoor(D, R.Initial, false);
			Doors.Add(R.Key, MoveTemp(D));
			++N;
		}
	}
	DoorsTerrain = Terrain;
	UE_LOG(LogHrotBuildings, Display, TEXT("doors: %d leaves drawn for %s"), N, *Terrain);
}

void UHrotBuildingDamage::SetDoor(FDoor& D, uint8 State, bool bLive)
{
	D.State = State;
	D.Target = State == 1 ? 90.f : 0.f;   // Open swung into the house (a garage's: rolled up); Closed / Locked in the opening; Destroyed = no leaf (a breach)
	if (AActor* A = D.Leaf.Get()) A->SetActorHiddenInGame(State == 3);
	if (AActor* A = D.Leaf2.Get()) A->SetActorHiddenInGame(State == 3);
	if (!bLive) D.Angle = D.Target;
	PoseDoor(D);
}

void UHrotBuildingDamage::PoseDoor(FDoor& D)
{
	AActor* A = D.Leaf.Get();
	if (!A) return;
	if (D.Kind == 2)   // U-71: a GARAGE door - one panel the opening's width ROLLING UP: open, it is a 15 cm roll under the head
	{
		const float Up = D.Angle / 90.f, H = FMath::Max(D.Height * (1.f - Up), 15.f);
		A->SetActorTransform(FTransform(FRotationMatrix::MakeFromXZ(D.Along, FVector::UpVector).Rotator(), D.Hinge + D.Along * (D.Width * 0.5f) + FVector(0, 0, D.Height - H * 0.5f),
			FVector(D.Width / 100.f, Up >= 1.f ? 0.3f : 0.04f, H / 100.f)));
		return;
	}
	if (AActor* B = D.Leaf2.Get())   // U-71: a double door's second leaf mirrors the first from the far jamb
	{
		const float R2 = FMath::DegreesToRadians(D.Angle);
		const FVector Dir2 = -D.Along * FMath::Cos(R2) + D.Into * FMath::Sin(R2);
		B->SetActorTransform(FTransform(FRotationMatrix::MakeFromXZ(Dir2, FVector::UpVector).Rotator(), D.Hinge2 + Dir2 * (D.Width * 0.5f) + FVector(0, 0, D.Height * 0.5f),
			FVector(D.Width / 100.f, 0.04f, D.Height / 100.f)));
	}
	const float R = FMath::DegreesToRadians(D.Angle);
	const FVector Dir = D.Along * FMath::Cos(R) + D.Into * FMath::Sin(R);
	A->SetActorTransform(FTransform(FRotationMatrix::MakeFromXZ(Dir, FVector::UpVector).Rotator(), D.Hinge + Dir * (D.Width * 0.5f) + FVector(0, 0, D.Height * 0.5f),
		FVector(D.Width / 100.f, 0.04f, D.Height / 100.f)));
}

void UHrotBuildingDamage::TickDoors(UWorld* World, double SimNow)
{
	if (DoorsTerrain != LastTerrain && World->GetRealTimeSeconds() >= DoorsRetryAt) SpawnDoors(World, LastTerrain);
	if (DoorsTerrain != LastTerrain) return;   // the samples wait for the leaves
	if (PendingDoors.Num())
	{
		TArray<FDoorIn> Now = MoveTemp(PendingDoors); PendingDoors.Reset();
		for (const FDoorIn& In : Now)
		{
			FDoor* D = Doors.Find(In.Key);
			if (!D) { UE_LOG(LogHrotBuildings, Verbose, TEXT("doors: %s is not on this terrain"), *In.Key); continue; }   // DD-041: ignore an unknown key
			if (D->State == In.State) continue;
			const bool bLive = In.SimTime > 0 && SimNow - In.SimTime < 3.0;
			UE_LOG(LogHrotBuildings, Display, TEXT("doors: %s %d -> %d%s"), *In.Key, D->State, In.State, bLive ? TEXT(" (live)") : TEXT(""));
			SetDoor(*D, In.State, bLive);
		}
	}
	const float Step = 150.f * World->GetDeltaSeconds();   // a door swings in about 0.6 s
	for (TPair<FString, FDoor>& It : Doors)
	{
		FDoor& D = It.Value;
		if (D.Angle == D.Target) continue;
		D.Angle = D.Angle < D.Target ? FMath::Min(D.Angle + Step, D.Target) : FMath::Max(D.Angle - Step, D.Target);
		PoseDoor(D);
	}
}

void UHrotBuildingDamage::ResetDoors()
{
	PendingDoors.Reset();
	for (TPair<FString, FDoor>& It : Doors) SetDoor(It.Value, It.Value.Initial, false);
}

bool UHrotBuildingDamage::TestDoor(const FString& Key, int32 State, bool bLive)
{
	UWorld* W = LastWorld.Get();
	if (!W) return false;
	if (DoorsTerrain != LastTerrain) SpawnDoors(W, LastTerrain);
	FDoor* D = Doors.Find(Key);
	if (!D) return false;
	SetDoor(*D, uint8(FMath::Clamp(State, 0, 3)), bLive);
	return true;
}
