// CE-4651 (U-19b) — see HrotVoiceLines.h; §9 (2026-12-12): the TTS radio lines (scripts/audio/radio_lines.json)
#include "HrotVoiceLines.h"

namespace
{
	FVoiceCue World(const TCHAR* Set) { FVoiceCue C; C.Set = FString(TEXT("vox/")) + Set; return C; }

	/** a radio body: `Set` (+ more), over / out, the addressee's answer (empty = none), the priority */
	FVoiceCue Radio(const TCHAR* Set, bool bOver, int32 Priority, const TCHAR* Answer = TEXT(""))
	{
		FVoiceCue C; C.Set = Set; C.bRadio = true; C.bOver = bOver; C.Priority = Priority; C.AnswerSet = Answer; return C;
	}

	/** the one equipment flag a report names, the most telling first */
	int32 MainEquipment(int32 E)
	{
		using namespace HrotVoiceLines;
		for (const int32 F : { int32(Equip::AntiTank), int32(Equip::Vehicle), int32(Equip::IndirectFire), int32(Equip::MachineGun), int32(Equip::Sniper), int32(Equip::AirDefence) })
			if (E & F) return F;
		return 0;
	}

	const TCHAR* EquipWord(int32 F)
	{
		using namespace HrotVoiceLines;
		switch (F)
		{
		case Equip::MachineGun: return TEXT("mg");
		case Equip::Sniper: return TEXT("sniper");
		case Equip::AntiTank: return TEXT("at");
		case Equip::Vehicle: return TEXT("vehicle");
		case Equip::IndirectFire: return TEXT("indirect");
		case Equip::AirDefence: return TEXT("air");
		default: return TEXT("");
		}
	}

	bool LowAmmo(int32 Ammo) { return Ammo == HrotVoiceLines::Colour::Red || Ammo == HrotVoiceLines::Colour::Black; }

	// the order families (§9.2): behaviour names (HROT BehaviorNames.cs) → the order line and the receiver's answer
	struct FFamily { const TCHAR* Name; const TCHAR* Line; const TCHAR* Ack; TArray<const TCHAR*> Orders; };   // a TArray: an initializer_list member would dangle once copied
	const TArray<FFamily>& Families()
	{
		static const TArray<FFamily> F = {
			{ TEXT("move"), TEXT("ord_move"), TEXT("ack_move"), { TEXT("AdvanceTo"), TEXT("MoveToLocation"), TEXT("FollowRoute"), TEXT("JoinFormation"), TEXT("SquadMarch"),
				TEXT("InfantrySquadMove"), TEXT("PersonMove"), TEXT("PlatformMove"), TEXT("UrbanMovement"), TEXT("ReachArea"), TEXT("AirPlatformMove"),
				TEXT("PlatoonConvoy"), TEXT("PlatformConvoy") } },
			{ TEXT("bound"), TEXT("ord_bound"), TEXT("ack_move"), { TEXT("BoundingOverwatch"), TEXT("PlatoonBound"), TEXT("FireAndMovement") } },
			{ TEXT("attack"), TEXT("ord_attack"), TEXT("ack_attack"), { TEXT("CombatPosture"), TEXT("InfantrySquadAttack"), TEXT("PlatoonAttack"), TEXT("CompanyAttack"),
				TEXT("PersonAttack"), TEXT("PlatformAttack"), TEXT("LandPlatformAttack"), TEXT("ClearArea"), TEXT("InfantryCombat") } },
			{ TEXT("clear"), TEXT("ord_clear"), TEXT("ack_attack"), { TEXT("ClearBuilding"), TEXT("ClearRoom"), TEXT("BreachDoor"), TEXT("Breach") } },
			{ TEXT("suppress"), TEXT("ord_suppress"), TEXT("ack_attack"), { TEXT("Suppress"), TEXT("SupportByFire"), TEXT("PlatoonSupportByFire"),
				TEXT("VehicleSupportByFire"), TEXT("SuppressAndManeuver") } },
			{ TEXT("hold"), TEXT("ord_hold"), TEXT("ack_hold"), { TEXT("SquadHold"), TEXT("SquadDefend"), TEXT("PlatoonHold"), TEXT("PlatoonDefend"), TEXT("CompanyDefend"),
				TEXT("DefendArea"), TEXT("HoldArea"), TEXT("InfantrySquadHold"), TEXT("HoldTheLine"), TEXT("PersonHold"), TEXT("PlatformHold"), TEXT("HoldStance") } },
			{ TEXT("fallback"), TEXT("ord_fallback"), TEXT("ack_fallback"), { TEXT("BreakContact"), TEXT("FallBack") } },
			{ TEXT("flank"), TEXT("ord_flank"), TEXT("ack_attack"), { TEXT("Flank") } },
			{ TEXT("recover"), TEXT("ord_recover"), TEXT("ack_generic"), { TEXT("SquadRecover"), TEXT("AssembleAfterDrop") } },
			{ TEXT("casualty"), TEXT("ord_casualty"), TEXT("ack_generic"), { TEXT("CasualtyCare"), TEXT("CarryCasualty"), TEXT("LoadCasualty") } },
			{ TEXT("mount"), TEXT("ord_mount"), TEXT("ack_move"), { TEXT("SquadEmbark"), TEXT("Embark"), TEXT("SquadRide") } },
			{ TEXT("dismount"), TEXT("ord_dismount"), TEXT("ack_move"), { TEXT("SquadDismount"), TEXT("Disembark") } },
			{ TEXT("air"), TEXT("ord_takecover_air"), TEXT("ack_fallback"), { TEXT("ShelterFromAir"), TEXT("SquadShelterFromAir") } },
			{ TEXT("crossing"), TEXT("ord_crossing"), TEXT("ack_move"), { TEXT("DangerCrossing"), TEXT("SquadDangerCrossing") } },
		};
		return F;
	}

	const FFamily* FamilyOf(const FString& Name)
	{
		for (const FFamily& F : Families()) for (const TCHAR* O : F.Orders) if (Name.Equals(O, ESearchCase::IgnoreCase)) return &F;
		// a name not in the table (a test's "Move out", an authored order): by its keyword
		const FString L = Name.ToLower();
		auto Find = [](const TCHAR* N) { for (const FFamily& F : Families()) if (FCString::Strcmp(F.Name, N) == 0) return &F; return (const FFamily*)nullptr; };
		if (L.Contains(TEXT("attack")) || L.Contains(TEXT("assault"))) return Find(TEXT("attack"));
		if (L.Contains(TEXT("defen")) || L.Contains(TEXT("hold"))) return Find(TEXT("hold"));
		if (L.Contains(TEXT("flank"))) return Find(TEXT("flank"));
		if (L.Contains(TEXT("fall")) || L.Contains(TEXT("withdraw")) || L.Contains(TEXT("break"))) return Find(TEXT("fallback"));
		if (L.Contains(TEXT("clear"))) return Find(TEXT("clear"));
		if (L.Contains(TEXT("suppress"))) return Find(TEXT("suppress"));
		if (L.Contains(TEXT("move")) || L.Contains(TEXT("advance")) || L.Contains(TEXT("march"))) return Find(TEXT("move"));
		return nullptr;
	}
}

namespace HrotVoiceLines
{
	FVoiceCue ForUtterance(const FString& K)
	{
		struct FRow { const TCHAR* Kind; const TCHAR* Set; };
		static const FRow Rows[] = {
			{ TEXT("CmdMove"), TEXT("cmd_move") }, { TEXT("CmdHold"), TEXT("cmd_hold") }, { TEXT("CmdFallBack"), TEXT("cmd_fallback") },
			{ TEXT("CmdDown"), TEXT("cmd_down") }, { TEXT("CallCovering"), TEXT("call_cover") }, { TEXT("CallSuppress"), TEXT("call_suppress") },
			{ TEXT("CallReloading"), TEXT("call_reload") }, { TEXT("CallFragOut"), TEXT("call_fragout") }, { TEXT("CallContact"), TEXT("call_contact") },
			{ TEXT("CallGrenade"), TEXT("call_grenade") }, { TEXT("CallAck"), TEXT("ack") }, { TEXT("CallClear"), TEXT("call_clear") },
			{ TEXT("CallManDown"), TEXT("call_medic") },
		};
		for (const FRow& R : Rows) if (K.Equals(R.Kind, ESearchCase::IgnoreCase)) return World(R.Set);
		return FVoiceCue();   // civil, animal, anything else: not this file's
	}

	FVoiceCue ForReport(const FReportFields& R)
	{
		FVoiceCue C;
		switch (R.Kind)
		{
		case ReportKind::Contact:
		{
			const int32 E = MainEquipment(R.Equipment);
			C = Radio(E ? *(FString(TEXT("rep_contact_")) + EquipWord(E)) : TEXT("rep_contact"), true, 5);
			break;
		}
		case ReportKind::Spot:
		{
			if (R.Count == 0) { C = Radio(TEXT("rep_spot_lost"), false, 1); break; }   // the element is lost
			static const TCHAR* Sizes[] = { TEXT("rep_spot_unknown"), TEXT("rep_spot_single"), TEXT("rep_spot_team"), TEXT("rep_spot_squad"), TEXT("rep_spot_platoon") };
			C = Radio(Sizes[(R.Size >= 0 && R.Size <= 4) ? R.Size : 0], false, 1);
			if (const int32 E = MainEquipment(R.Equipment)) C.More.Add(FString(TEXT("spot_eq_")) + EquipWord(E));
			static const TCHAR* Acts[] = { nullptr, TEXT("spot_act_firing"), TEXT("spot_act_moving"), TEXT("spot_act_static"), TEXT("spot_act_withdrawing"), TEXT("spot_act_surrendering") };
			if (R.Activity >= 1 && R.Activity <= 5) C.More.Add(Acts[R.Activity]);
			break;
		}
		case ReportKind::Sitrep:
			switch (R.Strength)
			{
			case Colour::Green: C = Radio(TEXT("rep_sitrep_green"), false, 0); break;
			case Colour::Amber: C = Radio(TEXT("rep_sitrep_amber"), false, 0); break;
			case Colour::Red: C = Radio(TEXT("rep_sitrep_red"), true, 4, TEXT("hq_ack")); break;
			case Colour::Black: C = Radio(TEXT("rep_sitrep_black"), true, 4, TEXT("hq_ack")); break;
			default: return FVoiceCue();
			}
			if (LowAmmo(R.Ammo)) C.More.Add(TEXT("rep_ammo_low"));
			break;
		case ReportKind::Lace:
			if (int32(R.Kia) + int32(R.Wia) >= 3) C = Radio(TEXT("rep_lace_heavy"), true, 5, TEXT("hq_ack"));
			else if (R.Kia > 0) C = Radio(TEXT("rep_lace_killed"), false, 3);
			else if (R.Wia > 0) C = Radio(TEXT("rep_lace_wounded"), false, 3);
			else C = Radio(TEXT("rep_lace_none"), false, 0);
			if (LowAmmo(R.Ammo)) C.More.Add(TEXT("rep_ammo_low"));
			break;
		case ReportKind::Progress:
		{
			static const TCHAR* P[] = { nullptr, TEXT("rep_set"), TEXT("rep_phaseline"), TEXT("rep_foothold"), TEXT("rep_roomclear"), TEXT("rep_roomblocked"),
				TEXT("rep_buildingclear"), TEXT("rep_objective"), TEXT("rep_detained"), TEXT("rep_displacing"), TEXT("rep_fallback"), TEXT("rep_firelifted"),
				TEXT("rep_failed"), TEXT("rep_targetsdown") };
			if (R.Sub < 1 || R.Sub > 13) return FVoiceCue();
			const bool bBad = R.Sub == Progress::FallingBack || R.Sub == Progress::TaskFailed;
			C = Radio(P[R.Sub], bBad, bBad ? 3 : 2);
			break;
		}
		case ReportKind::Request:
			switch (R.Sub)
			{
			case Request::Casevac: C = Radio(TEXT("req_casevac"), true, 5, TEXT("hq_ack")); break;
			case Request::FireSupport: C = Radio((R.Equipment & Equip::Smoke) ? TEXT("req_smoke") : TEXT("req_fires"), true, 4, TEXT("hq_ack")); break;
			case Request::Resupply: C = Radio(TEXT("req_resupply"), true, 4, TEXT("hq_ack")); break;
			case Request::Reinforce: C = Radio(TEXT("req_reinforce"), true, 4, TEXT("hq_ack")); break;
			case Request::Permission: C = Radio(TEXT("req_permission"), true, 4, TEXT("hq_ack")); break;
			case Request::Engineers: C = Radio(TEXT("req_engineers"), true, 4, TEXT("hq_ack")); break;
			default: return FVoiceCue();
			}
			break;
		default: return FVoiceCue();
		}
		return C;
	}

	FVoiceCue ForOrder(const FString& Name)
	{
		const FFamily* F = FamilyOf(Name);
		if (!F) return FVoiceCue();   // an order this map does not know: silent (the sound log says so)
		return Radio(F->Line, true, 3, F->Ack);
	}

	FString OrderFamily(const FString& Name) { const FFamily* F = FamilyOf(Name); return F ? FString(F->Name) : FString(); }

	void ReportGate(const FReportFields& R, FString& OutKey, FString& OutSig, double& OutHold)
	{
		switch (R.Kind)
		{
		case ReportKind::Contact: OutKey = TEXT("contact"); OutSig = FString::FromInt(MainEquipment(R.Equipment)); OutHold = 20; return;
		case ReportKind::Spot:   // R-1: HROT re-sends a SPOT every 15 s (SpotRefreshSeconds); a refresh of the same element is not news
			OutKey = TEXT("spot");
			OutSig = R.Count == 0 ? FString(TEXT("lost")) : FString::Printf(TEXT("%d|%d|%d"), R.Size, MainEquipment(R.Equipment), R.Activity);
			OutHold = 120; return;
		case ReportKind::Sitrep: OutKey = TEXT("sitrep"); OutSig = FString::Printf(TEXT("%d|%d"), R.Strength, LowAmmo(R.Ammo) ? 1 : 0); OutHold = 180; return;
		case ReportKind::Lace:
			OutKey = TEXT("lace");
			OutSig = FString::Printf(TEXT("%d|%d|%d"), R.Kia, R.Wia, LowAmmo(R.Ammo) ? 1 : 0); OutHold = 120; return;
		case ReportKind::Progress: OutKey = TEXT("progress"); OutSig = FString::FromInt(R.Sub); OutHold = 30; return;
		case ReportKind::Request: OutKey = TEXT("request"); OutSig = FString::FromInt(R.Sub); OutHold = 60; return;
		default: OutKey = TEXT("other"); OutSig = FString::FromInt(R.Kind); OutHold = 0; return;
		}
	}
}

bool FHrotVoiceGate::Allow(int32 Unit, const FString& Key, const FString& Sig, double Now, double Hold)
{
	const FString K = FString::Printf(TEXT("%d:%s"), Unit, *Key);
	FLast& L = Last.FindOrAdd(K);
	if (L.Sig == Sig && Now - L.At < Hold) { ++Silenced; return false; }
	L.Sig = Sig; L.At = Now;
	return true;
}

const TCHAR* FHrotCallsigns::NameAt(int32 I)
{
	static const TCHAR* N[Count] = { TEXT("Anvil"), TEXT("Bulldog"), TEXT("Cobra"), TEXT("Dagger"), TEXT("Eagle"), TEXT("Falcon"), TEXT("Granite"),
		TEXT("Hammer"), TEXT("Iron"), TEXT("Javelin"), TEXT("Kodiak"), TEXT("Lancer") };
	return N[((I % Count) + Count) % Count];
}

FString FHrotCallsigns::For(int32 UnitId)
{
	if (const int32* I = Assigned.Find(UnitId)) return NameAt(*I);
	const int32 I = Assigned.Num();   // the next unused; beyond Count the names repeat
	Assigned.Add(UnitId, I);
	return NameAt(I);
}
