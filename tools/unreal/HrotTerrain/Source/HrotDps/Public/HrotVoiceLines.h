// CE-4651 (U-19b) — THE LINE MAP: HROT's Utterance / Report / Order → the voice lines to play (docs/designs/IG/DESIGN_IG_Squad_Radio.md §2, §9).
// PURE: plain fields in, an FVoiceCue out (empty Set = say nothing) — no UObject, no world, railed alone (Hrot.Dps.Voice.Lines). The numbers
// below are HROT's own (Report.Sub is a ProgressKind or a RequestKind by Report.Kind); ReportKind / StatusColour / ElementActivity /
// ElementSize are the contract's enums, passed as their numbers so this header needs no generated type.
// ⭐ §9 (2026-12-12): the radio lines are the TTS set (scripts/audio/radio_lines.json — the keys below ARE its keys), spoken in the speaker's
// callsign voice; FHrotVoiceGate keeps a repeat of the same news silent (R-1, R-2) and says why in the sound log.
#pragma once

#include "CoreMinimal.h"
#include "HrotVoicePlayer.h"

namespace HrotVoiceLines
{
	// the contract's enum numbers (DpsTypes.h)
	namespace ReportKind { enum : int32 { None = 0, Contact, Spot, Sitrep, Lace, Progress, Request }; }
	namespace Colour { enum : int32 { Unknown = 0, Green, Amber, Red, Black }; }
	namespace Activity { enum : int32 { Unknown = 0, Firing, Moving, Static, Withdrawing, Surrendering }; }
	namespace Size { enum : int32 { Unknown = 0, Individual, Team, Squad, Platoon }; }
	// HROT's ElementEquipment flags (Report.Equipment)
	namespace Equip { enum : int32 { MachineGun = 1, Sniper = 2, AntiTank = 4, Vehicle = 8, IndirectFire = 16, AirDefence = 32, Smoke = 64 }; }
	// HROT's ProgressKind / RequestKind numbers (Report.Sub)
	namespace Progress { enum : int32 { Set = 1, PhaseLine, Foothold, RoomClear, RoomBlocked, BuildingClear, ObjectiveSecure, Detained, Displacing, FallingBack, FireLifted, TaskFailed, TargetsDown }; }
	namespace Request { enum : int32 { Casevac = 1, FireSupport, Resupply, Reinforce, Permission, Engineers }; }

	struct FReportFields
	{
		int32 Kind = 0, Sub = 0, Count = 0, Activity = 0, Strength = 0, Wia = 0, Kia = 0, Size = 0, Equipment = 0, Ammo = 0;
	};

	/** a man's shout (Utterance.Kind): world; civil / animal kinds ⇒ an empty cue */
	HROTDPS_API FVoiceCue ForUtterance(const FString& Kind);
	/** a unit's report: radio — the body line(s), over / out, the addressee's answer (HQ's "roger, wait out" to a request or bad news), the priority */
	HROTDPS_API FVoiceCue ForReport(const FReportFields& R);
	/** an order (Order.Name, a behaviour name) by its family, plus the receiver's matching answer: radio; an unknown name ⇒ an empty cue */
	HROTDPS_API FVoiceCue ForOrder(const FString& Name);
	/** an order's family ("move", "attack", "hold" …; empty = unknown) — the order gate's content */
	HROTDPS_API FString OrderFamily(const FString& Name);

	/** R-1 / R-2: what a report IS for the repeat gate — Key (per unit), Sig (its content), Hold (s a same-content repeat stays silent) */
	HROTDPS_API void ReportGate(const FReportFields& R, FString& OutKey, FString& OutSig, double& OutHold);
	/** the order gate's hold (s): the same family to the same receiver again within it is silent */
	constexpr double OrderHold = 120.0;
}

/** ⭐ §9.3 R-1 / R-2 — the REPEAT GATE: a report or order with the same content as the last one spoken for the same key stays silent for its hold.
 *  Pure; Now is HROT's sim time (a replay gates the same way). A silenced repeat does NOT restart the hold — after it, the news is said again. */
class HROTDPS_API FHrotVoiceGate
{
public:
	/** true = speak (and remember it); false = a repeat to keep silent */
	bool Allow(int32 Unit, const FString& Key, const FString& Sig, double Now, double Hold);
	void Reset() { Last.Reset(); }
	int32 Silenced = 0;
private:
	struct FLast { FString Sig; double At = -1e18; };
	TMap<FString, FLast> Last;
};

/** the callsigns (§9.2): a unit's first transmission takes the next unused of the twelve, kept for the session; the 13th wraps to the first.
 *  The HQ (ToId 0) is Hq(). Each callsign is a TTS voice folder (radio_voices.py renders the same list, from radio_lines.json). */
class HROTDPS_API FHrotCallsigns
{
public:
	static constexpr int32 Count = 12;
	/** "Anvil" … "Lancer" */
	FString For(int32 UnitId);
	/** the addressee's callsign: the HQ for 0, else the unit's */
	FString ForAddressee(int32 UnitId) { return UnitId == 0 ? FString(Hq()) : For(UnitId); }
	void Reset() { Assigned.Reset(); }
	static const TCHAR* NameAt(int32 Index);
	static const TCHAR* Hq() { return TEXT("Viper Six"); }
private:
	TMap<int32, int32> Assigned;
};
