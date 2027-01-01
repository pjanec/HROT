// CE-4651 (U-16) — see the header.
#include "HrotPeopleLod.h"

#include "ProfilingDebugging/CsvProfiler.h"
#include "Components/SkeletalMeshComponent.h"
#include "SkeletalRenderPublic.h"   // FSkeletalMeshObject::MinDesiredLODLevel (U-90)
#include "Engine/World.h"
#include "HrotPersonAnimInstance.h"
#include "HrotShotRenderer.h"

UHrotPeopleLod* UHrotPeopleLod::Get(const UObject* WorldContext)
{
	UWorld* W = WorldContext ? WorldContext->GetWorld() : nullptr;
	return W ? W->GetSubsystem<UHrotPeopleLod>() : nullptr;
}

TStatId UHrotPeopleLod::GetStatId() const { RETURN_QUICK_DECLARE_CYCLE_STAT(UHrotPeopleLod, STATGROUP_Tickables); }

void UHrotPeopleLod::Add(UHrotPersonState* Person)
{
	if (Person) Persons.AddUnique(Person);
	People = Persons.Num();
}

CSV_DECLARE_CATEGORY_EXTERN(HrotTerrain);

void UHrotPeopleLod::Tick(float DeltaTime)
{
	CSV_SCOPED_TIMING_STAT(HrotTerrain, PeopleLod);
	const UHrotShotRenderer* R = UHrotShotRenderer::Get(this);
	if (Persons.Num() == 0 || !R) return;
	const FVector View = R->ViewLocation();
	const int32 N = FMath::Min(SlicePerFrame, Persons.Num());
	for (int32 K = 0; K < N; ++K)
	{
		Cursor = (Cursor + 1) % Persons.Num();
		UHrotPersonState* P = Persons[Cursor].Get();
		USkeletalMeshComponent* Body = P ? P->FindLeader() : nullptr;
		if (!Body) continue;
		float Interval = 0.f;
		if (bEnabled)
		{
			const float D = FVector::Dist(Body->GetComponentLocation(), View);
			Interval = D < NearCm ? 0.f : (D < MidCm ? 1.f / MidHz : 1.f / FarHz);
		}
		// ⭐ changed on THIS frame only for this slice: the person's first tick at the new rate falls on its own frame (staggered)
		if (!FMath::IsNearlyEqual(Body->PrimaryComponentTick.TickInterval, Interval)) Body->SetComponentTickInterval(Interval);
		// U-90 (live 2027-01-01, lc-showcase-square: civilians "sliding in T pose"): measured - every T-posed body was a City Sample crowd body whose
		// HIDDEN leader (the *_base mesh the visible parts copy their pose from) sat at LOD 3 while its parts were drawn near. The engine
		// (SkinnedMeshComponent.cpp UpdateLODStatus_Internal) gives every follower the LEADER's LOD, and the leader its renderer's wish of last frame -
		// a hidden mesh is never rendered, so it never wishes better than its worst. ⇒ the leader is forced to the best LOD the renderer wanted for
		// any of its SHOWN parts (their own MinDesiredLODLevel, which the engine otherwise ignores for a follower)
		if (const AActor* A = Body->GetOwner(); A && !Body->IsVisible())
		{
			int32 Best = INT32_MAX;
			TInlineComponentArray<USkinnedMeshComponent*> Parts(A);
			for (const USkinnedMeshComponent* C : Parts)
				if (C != Body && C->IsVisible() && C->LeaderPoseComponent.Get() == Body && C->MeshObject) Best = FMath::Min(Best, C->MeshObject->MinDesiredLODLevel);
			const int32 Forced = Best == INT32_MAX ? 0 : Best + 1;   // SetForcedLOD: 0 = automatic, N = LOD N-1
			if (Body->GetForcedLOD() != Forced) Body->SetForcedLOD(Forced);
		}
	}
	Persons.RemoveAll([](const TWeakObjectPtr<UHrotPersonState>& W) { return !W.IsValid(); });
	People = Persons.Num();
}
