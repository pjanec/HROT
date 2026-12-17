// CE-4651 (U-28) - HROT's small DRONES (DIS 1.2.<country>.50.200-202: the FPV, recon and bomber drones, HROT DisCodes.Hrot) are drawn as a small
// quadcopter built from engine shapes. Measured live 2026-12-17 (front-foxhole-vs-fpv, city-battle): they fell to the "any other aircraft" kit - a full-size
// F-16 diving onto a rifleman. The project has no drone mesh; a job's own kit for the type or DIS still wins (KitsByType / KitsByDis come first).
#pragma once
#include "CoreMinimal.h"
#include "HrotDisCodes.g.h"

namespace HrotDpsDrone
{
	/** the span (m, rotor tip to rotor tip) to draw for an HROT drone DIS, 0 when it is not one: kind 1 platform, domain 2 air, category 50 unmanned,
	 *  subcategory 200 FPV (a 7-inch racing frame, ~0.35 m), 201 recon (a Mavic-class quad, ~0.5 m), 202 bomber (a heavy hexa / octo, ~1.2 m) */
	inline float SpanM(const FString& Dis)
	{
		TArray<FString> P; Dis.ParseIntoArray(P, TEXT("."));
		if (P.Num() < 5 || P[0] != FString::FromInt(HrotDisCodes::Kind::Platform) || P[1] != FString::FromInt(HrotDisCodes::Domain::Air)
			|| P[3] != FString::FromInt(HrotDisCodes::AirCategory::Unmanned)) return 0.f;
		const int32 Sub = FCString::Atoi(*P[4]);
		if (Sub == HrotDisCodes::Hrot::FpvDroneSub) return 0.35f;
		if (Sub == HrotDisCodes::Hrot::ReconDroneSub) return 0.5f;
		if (Sub == HrotDisCodes::Hrot::BomberDroneSub) return 1.2f;
		return 0.f;
	}
}
