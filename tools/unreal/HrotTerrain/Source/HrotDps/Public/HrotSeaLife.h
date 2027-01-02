// U-103 (user 2027-01-02: "the fish130 - please break into individual animated models, please create randomly around the camera in the sea/beach
// ... once placed and until camera flies it moves like a fish (unreal visual only, no hrot involved)"): AMBIENT sea life - IG-only decoration around
// the view, never on the wire and never in a recording. Up to MaxAlive creatures within Radius of the camera, placed by HABITAT from the seabed depth
// under the point (the soundscape's sea level, a trace to the ground), each a species of its KIND at random (the 130-species pack, split per species
// by scripts/unreal/gltf_split_species.py), scaled to a real length, wandering at its kind's speed; recycled when the view leaves them.
#pragma once

#include "CoreMinimal.h"
#include "Subsystems/WorldSubsystem.h"
#include "HrotSeaLife.generated.h"

class USkeletalMeshComponent;
class USkeletalMesh;
class UAnimSequence;

namespace HrotSea
{
	enum class EKind : uint8 { Reef, School, Big, Shark, Ray, Eel, Deep, Crawler, Cephalopod, None };
	/** the pack's species number (Fish_NNN_…) -> its kind (None: fresh water or too small for the sea - not placed) */
	HROTDPS_API EKind KindOf(int32 Number);
	/** the kinds that live where the seabed is DepthM below the sea surface (negative: dry ground that high above it - the beach) */
	HROTDPS_API void KindsAt(double DepthM, TArray<EKind>& Out, TArray<float>& Weights);
}

UCLASS()
class HROTDPS_API UHrotSeaLife : public UTickableWorldSubsystem
{
	GENERATED_BODY()
public:
	static UHrotSeaLife* Get(const UObject* WorldContext);
	virtual void Tick(float DeltaTime) override;
	virtual TStatId GetStatId() const override { RETURN_QUICK_DECLARE_CYCLE_STAT(UHrotSeaLife, STATGROUP_Tickables); }
	virtual bool DoesSupportWorldType(const EWorldType::Type T) const override { return T == EWorldType::Game || T == EWorldType::PIE; }
	int32 Alive() const { return Creatures.Num(); }

	int32 MaxAlive = 40;
	double RadiusCm = 4500.0, KeepCm = 6500.0;

private:
	struct FCreature
	{
		TWeakObjectPtr<AActor> Actor; HrotSea::EKind Kind = HrotSea::EKind::None;
		double Yaw = 0, WantYaw = 0, Speed = 0, NextTurnAt = 0, Z = 0, WantZ = 0, NextGroundAt = 0, GroundZ = 0; bool bBottom = false, bLand = false;
	};
	struct FSpecies { FString Name; TObjectPtr<USkeletalMesh> Mesh; TObjectPtr<UAnimSequence> Anim; double LengthCm = 100; };
	TArray<FCreature> Creatures;
	TMap<uint8, TArray<int32>> ByKind;   // kind -> indices into Species
	UPROPERTY(Transient) TArray<TObjectPtr<USkeletalMesh>> HeldMeshes;
	UPROPERTY(Transient) TArray<TObjectPtr<UAnimSequence>> HeldAnims;
	TArray<FSpecies> Species;
	bool bCatalogued = false, bSaid = false, bSaidTiles = false;
	double NextSpawnAt = 0, Now = 0;
	FRandomStream Rng{ 20270102 };
	void Catalogue();
	bool GroundAt(const FVector2D& XY, double& OutZ) const;
	/** the sea / lake tiles' XY boxes (the "_Water_" meshes, hrot_water_mesh.py) - a point is water only under one: a seabed below the sea level
	 *  with no tile over it is dry lowland (measured 2027-01-02 on beach_yard: fish hung in the air there) */
	TArray<FBox2D> WaterTiles; double NextTilesAt = 0;
	void ScanTiles();
	bool UnderWater(const FVector2D& XY) const;
	/** within Cm of a water tile (the shore) */
	bool NearWater(const FVector2D& XY, double Cm) const;
	/** U-104 (live 2027-01-02, demo-city-green: "seashore animals are in city park"): a SEA - the tiles cover at least MinSeaKm2; a pond or a river is none */
	bool bSea = false; double MinSeaKm2 = 0.25;
	void Spawn(const FVector& At, HrotSea::EKind Kind, double SeaZ, double GroundZ, int32 Count);
	void Move(FCreature& C, float Dt, double SeaZ);
};
