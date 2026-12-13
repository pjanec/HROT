// CE-4651 (U-19b) — rails for the squad's radio: the line map (HrotVoiceLines, every row of DESIGN_IG_Squad_Radio.md §2) and the player's pure
// queue / spacing / earpiece rules (FHrotVoiceSched) — no world, no audio.
// Run: UnrealEditor-Cmd <project> -ExecCmds="Automation RunTests Hrot.Dps.Voice; Quit" -nullrhi -unattended
#include "Misc/AutomationTest.h"
#include "HrotVoiceLines.h"
#include "HrotVoicePlayer.h"

#if WITH_DEV_AUTOMATION_TESTS

using namespace HrotVoiceLines;

IMPLEMENT_SIMPLE_AUTOMATION_TEST(FHrotVoiceLinesTest, "Hrot.Dps.Voice.Lines", EAutomationTestFlags::EditorContext | EAutomationTestFlags::EngineFilter)
bool FHrotVoiceLinesTest::RunTest(const FString&)
{
	auto Rep = [](int32 Kind, int32 Sub = 0, int32 Count = 0, int32 Act = 0, int32 Str = 0, int32 Wia = 0, int32 Kia = 0)
	{ FReportFields R; R.Kind = Kind; R.Sub = Sub; R.Count = Count; R.Activity = Act; R.Strength = Str; R.Wia = Wia; R.Kia = Kia; return ForReport(R); };

	// utterances: shouts in the world
	const TCHAR* Utt[][2] = { { TEXT("CmdMove"), TEXT("vox/cmd_move") }, { TEXT("CmdHold"), TEXT("vox/cmd_hold") }, { TEXT("CmdFallBack"), TEXT("vox/cmd_fallback") },
		{ TEXT("CmdDown"), TEXT("vox/cmd_down") }, { TEXT("CallCovering"), TEXT("vox/call_cover") }, { TEXT("CallSuppress"), TEXT("vox/call_suppress") },
		{ TEXT("CallReloading"), TEXT("vox/call_reload") }, { TEXT("CallFragOut"), TEXT("vox/call_fragout") }, { TEXT("CallContact"), TEXT("vox/call_contact") },
		{ TEXT("CallGrenade"), TEXT("vox/call_grenade") }, { TEXT("CallAck"), TEXT("vox/ack") }, { TEXT("CallClear"), TEXT("vox/call_clear") },
		{ TEXT("CallManDown"), TEXT("vox/call_medic") } };
	for (const auto& U : Utt)
	{
		const FVoiceCue C = ForUtterance(U[0]);
		TestEqual(FString(U[0]), C.Set, FString(U[1]));
		TestFalse(FString(U[0]) + TEXT(" is heard in the world"), C.bRadio);
	}
	TestTrue(TEXT("a civil kind says nothing"), ForUtterance(TEXT("CivilScream")).IsEmpty());
	TestTrue(TEXT("an animal kind says nothing"), ForUtterance(TEXT("AnimalBark")).IsEmpty());
	TestTrue(TEXT("an empty kind says nothing"), ForUtterance(TEXT("")).IsEmpty());

	// reports: all on the radio - the TTS keys of scripts/audio/radio_lines.json (§9.2)
	auto RepF = [](FReportFields R) { return ForReport(R); };
	FReportFields F;
	F.Kind = ReportKind::Contact; TestEqual(TEXT("Contact"), RepF(F).Set, FString(TEXT("rep_contact")));
	F.Equipment = Equip::MachineGun | Equip::Sniper; TestEqual(TEXT("Contact MG+sniper: the MG is named"), RepF(F).Set, FString(TEXT("rep_contact_mg")));
	F.Equipment = Equip::AntiTank | Equip::MachineGun; TestEqual(TEXT("Contact AT+MG: anti-tank first"), RepF(F).Set, FString(TEXT("rep_contact_at")));
	TestTrue(TEXT("  contact expects an answer: over"), RepF(F).bOver);
	F = FReportFields(); F.Kind = ReportKind::Spot; F.Count = 9; F.Size = Size::Squad; F.Equipment = Equip::MachineGun; F.Activity = Activity::Moving;
	{
		const FVoiceCue C = RepF(F);
		TestEqual(TEXT("Spot squad"), C.Set, FString(TEXT("rep_spot_squad")));
		TestEqual(TEXT("  + MG, moving"), FString::Join(C.More, TEXT(",")), FString(TEXT("spot_eq_mg,spot_act_moving")));
		TestFalse(TEXT("  a spot ends out"), C.bOver);
	}
	F.Count = 0; TestEqual(TEXT("Spot Count 0: lost"), RepF(F).Set, FString(TEXT("rep_spot_lost")));
	F = FReportFields(); F.Kind = ReportKind::Spot; F.Count = 1; TestEqual(TEXT("Spot size unknown"), RepF(F).Set, FString(TEXT("rep_spot_unknown")));
	TestEqual(TEXT("  nothing more"), RepF(F).More.Num(), 0);
	const TCHAR* Prog[] = { TEXT("rep_set"), TEXT("rep_phaseline"), TEXT("rep_foothold"), TEXT("rep_roomclear"), TEXT("rep_roomblocked"), TEXT("rep_buildingclear"),
		TEXT("rep_objective"), TEXT("rep_detained"), TEXT("rep_displacing"), TEXT("rep_fallback"), TEXT("rep_firelifted"), TEXT("rep_failed"), TEXT("rep_targetsdown") };
	for (int32 Sub = 1; Sub <= 13; ++Sub) { F = FReportFields(); F.Kind = ReportKind::Progress; F.Sub = Sub; TestEqual(FString::Printf(TEXT("Progress %d"), Sub), RepF(F).Set, FString(Prog[Sub - 1])); }
	F.Sub = 14; TestTrue(TEXT("Progress 14 (unknown): no line"), RepF(F).IsEmpty());
	F = FReportFields(); F.Kind = ReportKind::Lace; TestEqual(TEXT("Lace none"), RepF(F).Set, FString(TEXT("rep_lace_none")));
	F.Wia = 1; TestEqual(TEXT("Lace wounded"), RepF(F).Set, FString(TEXT("rep_lace_wounded")));
	F.Kia = 1; TestEqual(TEXT("Lace killed"), RepF(F).Set, FString(TEXT("rep_lace_killed")));
	F.Wia = 2; TestEqual(TEXT("Lace 3 lost: heavy"), RepF(F).Set, FString(TEXT("rep_lace_heavy")));
	TestEqual(TEXT("  heavy losses: the HQ answers"), RepF(F).AnswerSet, FString(TEXT("hq_ack")));
	F.Ammo = Colour::Red; TestEqual(TEXT("  + low ammo"), FString::Join(RepF(F).More, TEXT(",")), FString(TEXT("rep_ammo_low")));
	const TCHAR* Sit[] = { TEXT("rep_sitrep_green"), TEXT("rep_sitrep_amber"), TEXT("rep_sitrep_red"), TEXT("rep_sitrep_black") };
	for (int32 Col = 1; Col <= 4; ++Col) { F = FReportFields(); F.Kind = ReportKind::Sitrep; F.Strength = Col; TestEqual(FString::Printf(TEXT("Sitrep %d"), Col), RepF(F).Set, FString(Sit[Col - 1])); }
	F.Strength = Colour::Unknown; TestTrue(TEXT("Sitrep unknown: no line"), RepF(F).IsEmpty());
	const TCHAR* Req[] = { TEXT("req_casevac"), TEXT("req_fires"), TEXT("req_resupply"), TEXT("req_reinforce"), TEXT("req_permission"), TEXT("req_engineers") };
	for (int32 Sub = 1; Sub <= 6; ++Sub)
	{
		F = FReportFields(); F.Kind = ReportKind::Request; F.Sub = Sub;
		const FVoiceCue C = RepF(F);
		TestEqual(FString::Printf(TEXT("Request %d"), Sub), C.Set, FString(Req[Sub - 1]));
		TestTrue(TEXT("  over, the HQ answers"), C.bOver && C.AnswerSet == TEXT("hq_ack"));
	}
	F = FReportFields(); F.Kind = ReportKind::Request; F.Sub = Request::FireSupport; F.Equipment = Equip::Smoke; TestEqual(TEXT("Request smoke"), RepF(F).Set, FString(TEXT("req_smoke")));
	F = FReportFields(); F.Kind = ReportKind::Request; F.Sub = Request::Casevac; F.Wia = 2;
	TestTrue(TEXT("a casevac outranks a spot"), RepF(F).Priority > ([&]{ FReportFields S; S.Kind = ReportKind::Spot; S.Count = 2; return ForReport(S).Priority; })());
	F = FReportFields(); TestTrue(TEXT("ReportKind None: no line"), RepF(F).IsEmpty());

	// orders: by the behaviour name's family, with the matching answer
	const TCHAR* Ord[][3] = { { TEXT("AdvanceTo"), TEXT("ord_move"), TEXT("ack_move") }, { TEXT("CombatPosture"), TEXT("ord_attack"), TEXT("ack_attack") },
		{ TEXT("BoundingOverwatch"), TEXT("ord_bound"), TEXT("ack_move") }, { TEXT("SquadRecover"), TEXT("ord_recover"), TEXT("ack_generic") },
		{ TEXT("Suppress"), TEXT("ord_suppress"), TEXT("ack_attack") }, { TEXT("SquadDefend"), TEXT("ord_hold"), TEXT("ack_hold") },
		{ TEXT("ClearBuilding"), TEXT("ord_clear"), TEXT("ack_attack") }, { TEXT("BreakContact"), TEXT("ord_fallback"), TEXT("ack_fallback") },
		{ TEXT("SquadDismount"), TEXT("ord_dismount"), TEXT("ack_move") }, { TEXT("Move out"), TEXT("ord_move"), TEXT("ack_move") },
		{ TEXT("Attack the ridge"), TEXT("ord_attack"), TEXT("ack_attack") }, { TEXT("Flank left"), TEXT("ord_flank"), TEXT("ack_attack") } };
	for (const auto& O : Ord)
	{
		const FVoiceCue C = ForOrder(O[0]);
		TestEqual(FString::Printf(TEXT("order '%s'"), O[0]), C.Set, FString(O[1]));
		TestTrue(TEXT("  on the radio, over"), C.bRadio && C.bOver);
		TestEqual(TEXT("  the receiver answers"), C.AnswerSet, FString(O[2]));
	}
	TestTrue(TEXT("an unknown order says nothing"), ForOrder(TEXT("Orbit")).IsEmpty());
	TestTrue(TEXT("AdvanceTo and CombatPosture are DIFFERENT families (a flip-flop is not hidden as one)"), OrderFamily(TEXT("AdvanceTo")) != OrderFamily(TEXT("CombatPosture")));

	// the repeat gate (R-1 / R-2): HROT's 15-s SPOT refresh is silent; a change, or the hold running out, speaks
	{
		FHrotVoiceGate G;
		FReportFields S; S.Kind = ReportKind::Spot; S.Count = 8; S.Size = Size::Squad; S.Activity = Activity::Moving;
		FString K, Sig; double Hold = 0;
		ReportGate(S, K, Sig, Hold);
		TestTrue(TEXT("the first spot speaks"), G.Allow(12, K, Sig, 100.0, Hold));
		TestFalse(TEXT("the same spot 15 s later: silent"), G.Allow(12, K, Sig, 115.0, Hold));
		TestFalse(TEXT("and 30 s later: silent"), G.Allow(12, K, Sig, 130.0, Hold));
		TestTrue(TEXT("another unit's same spot speaks"), G.Allow(13, K, Sig, 130.0, Hold));
		S.Activity = Activity::Firing; FString Sig2; ReportGate(S, K, Sig2, Hold);
		TestTrue(TEXT("the element starts firing: speaks"), G.Allow(12, K, Sig2, 145.0, Hold));
		TestTrue(TEXT("after the hold the same news speaks again"), G.Allow(12, K, Sig2, 145.0 + Hold, Hold));
		TestEqual(TEXT("two silenced"), G.Silenced, 2);
		const FString Ord1 = OrderFamily(TEXT("AdvanceTo"));
		TestTrue(TEXT("an order speaks"), G.Allow(22, TEXT("order>25"), Ord1, 0.0, OrderHold));
		TestFalse(TEXT("the same family re-issued 7.7 s later: silent"), G.Allow(22, TEXT("order>25"), Ord1, 7.7, OrderHold));
		TestTrue(TEXT("a different family speaks"), G.Allow(22, TEXT("order>25"), OrderFamily(TEXT("SquadDefend")), 15.0, OrderHold));
	}

	// callsigns: stable, distinct, the 13th wraps; the HQ for 0
	FHrotCallsigns Cs;
	TArray<FString> Names;
	for (int32 U = 100; U < 112; ++U) Names.Add(Cs.For(U));
	TestEqual(TEXT("the first unit is Anvil"), Names[0], FString(TEXT("Anvil")));
	TestEqual(TEXT("the twelfth is Lancer"), Names[11], FString(TEXT("Lancer")));
	TestEqual(TEXT("twelve distinct names"), TSet<FString>(Names).Num(), 12);
	TestEqual(TEXT("stable: unit 103 again"), Cs.For(103), Names[3]);
	TestEqual(TEXT("the thirteenth unit wraps to the first name"), Cs.For(999), Names[0]);
	TestEqual(TEXT("the addressee 0 is the HQ"), Cs.ForAddressee(0), FString(TEXT("Viper Six")));
	return true;
}

IMPLEMENT_SIMPLE_AUTOMATION_TEST(FHrotVoicePlayerTest, "Hrot.Dps.Voice.Player", EAutomationTestFlags::EditorContext | EAutomationTestFlags::EngineFilter)
bool FHrotVoicePlayerTest::RunTest(const FString&)
{
	// one transmission at a time per net, NetGap s apart; <= 2 waiting, a full queue drops the least urgent (the oldest of them)
	{
		FHrotVoiceSched S;
		TestEqual(TEXT("A offered on an idle net: nothing dropped"), S.Offer(7, 1), -1);
		int32 Net = 0, Tok = 0;
		TestTrue(TEXT("A starts"), S.PopStartable(0, 0.0, Net, Tok));
		TestTrue(TEXT("  on net 7 as token 1"), Net == 7 && Tok == 1);
		TestTrue(TEXT("the net is busy"), S.Busy(7));
		TestEqual(TEXT("B waits"), S.Offer(7, 2), -1);
		TestEqual(TEXT("C waits"), S.Offer(7, 3), -1);
		TestEqual(TEXT("the third waiting one drops the OLDEST (B)"), S.Offer(7, 4), 2);
		TestEqual(TEXT("two waiting"), S.Waiting(7), 2);
		TestEqual(TEXT("one dropped"), S.Dropped, 1);
		TestFalse(TEXT("nothing starts while A talks"), S.PopStartable(0, 1.0, Net, Tok));
		S.Finish(7, 3.0);
		TestFalse(TEXT("A ended at 3 s: the net is quiet until 3 + NetGap"), S.PopStartable(0, 3.0 + FHrotVoiceSched::NetGap - 0.1, Net, Tok));
		TestTrue(TEXT("after the gap the older survivor (C) starts"), S.PopStartable(0, 3.0 + FHrotVoiceSched::NetGap, Net, Tok) && Tok == 3);
		S.Finish(7, 20.0);
		TestTrue(TEXT("then D"), S.PopStartable(0, 30.0, Net, Tok) && Tok == 4);
		// another net is independent
		S.Offer(8, 10);
		TestTrue(TEXT("net 8 talks while 7 does"), S.PopStartable(1, 30.0, Net, Tok) && Net == 8);
		// the voice cap holds a transmission back
		FHrotVoiceSched V;
		V.Offer(1, 1);
		TestFalse(TEXT("3 voices active: it waits"), V.PopStartable(FHrotVoiceSched::MaxVoices, 0.0, Net, Tok));
		TestTrue(TEXT("a slot frees: it starts"), V.PopStartable(FHrotVoiceSched::MaxVoices - 1, 0.0, Net, Tok));
		// priorities: a full queue drops the least urgent, and the most urgent starts first
		FHrotVoiceSched P;
		P.Offer(3, 1, 0); P.PopStartable(0, 0.0, Net, Tok);   // token 1 talks
		P.Offer(3, 2, 5); P.Offer(3, 3, 1);
		TestEqual(TEXT("a third waiting one (priority 3) drops the least urgent (token 3, priority 1)"), P.Offer(3, 4, 3), 3);
		P.Finish(3, 0.0);
		TestTrue(TEXT("the most urgent (token 2) starts first"), P.PopStartable(0, 100.0, Net, Tok) && Tok == 2);
	}

	// a speaker's world shouts are >= 2 s apart; <= 3 voices overall
	{
		FHrotVoiceSched S;
		TestTrue(TEXT("first shout"), S.AllowShout(5, 10.0, 0));
		TestFalse(TEXT("1 s later: refused"), S.AllowShout(5, 11.0, 0));
		TestTrue(TEXT("another speaker is free"), S.AllowShout(6, 11.0, 0));
		TestTrue(TEXT("2 s after the first: allowed"), S.AllowShout(5, 12.0, 0));
		TestFalse(TEXT("3 voices playing: refused"), S.AllowShout(7, 20.0, 3));
		TestEqual(TEXT("two refusals counted"), S.Dropped, 2);
	}

	// earpiece vs world by the listener's net
	{
		FVoiceCue Rad; Rad.Set = TEXT("vox/rep_losses"); Rad.bRadio = true; Rad.ToId = 40;
		TestTrue(TEXT("his own unit's report: earpiece"), FHrotVoiceSched::IsEarpiece(Rad, 12, 12));
		TestTrue(TEXT("a report TO his unit: earpiece"), FHrotVoiceSched::IsEarpiece(Rad, 12, 40));
		TestFalse(TEXT("another unit's: world"), FHrotVoiceSched::IsEarpiece(Rad, 12, 13));
		TestFalse(TEXT("he follows nobody: world"), FHrotVoiceSched::IsEarpiece(Rad, 12, 0));
		FVoiceCue Shout; Shout.Set = TEXT("vox/cmd_move");
		TestFalse(TEXT("a shout is always the world"), FHrotVoiceSched::IsEarpiece(Shout, 12, 12));
	}

	// the chain (§9): radio procedure in the speaker's voice folder; the addressee answers 0.8 s later in its own
	{
		FVoiceCue C; C.Set = TEXT("rep_spot_squad"); C.More = { TEXT("spot_eq_mg") }; C.bRadio = true; C.Callsign = TEXT("Anvil"); C.ToCallsign = TEXT("Viper Six");
		TestEqual(TEXT("a report, out"), FString::Join(FHrotVoiceSched::BuildChain(C), TEXT(",")),
			FString(TEXT("radio/keyup,anvil/to_viper_six,anvil/this_is,anvil/rep_spot_squad,anvil/spot_eq_mg,anvil/out,radio/squelch")));
		FVoiceCue O; O.Set = TEXT("ord_move"); O.bRadio = true; O.bOver = true; O.AnswerSet = TEXT("ack_move"); O.Callsign = TEXT("Anvil"); O.ToCallsign = TEXT("Bulldog");
		TestEqual(TEXT("an order, over, and the answer"), FString::Join(FHrotVoiceSched::BuildChain(O), TEXT(",")),
			FString(TEXT("radio/keyup,anvil/to_bulldog,anvil/this_is,anvil/ord_move,anvil/over,radio/squelch,+0.8/radio/keyup,bulldog/to_anvil,bulldog/this_is,bulldog/ack_move,bulldog/out,radio/squelch")));
		FVoiceCue W; W.Set = TEXT("vox/cmd_move");
		TestEqual(TEXT("a shout is the line alone"), FString::Join(FHrotVoiceSched::BuildChain(W), TEXT(",")), FString(TEXT("vox/cmd_move")));
		TestEqual(TEXT("the HQ's folder"), FHrotVoiceSched::Folder(TEXT("Viper Six")), FString(TEXT("viper_six")));
	}

	// R-3: the no-repeat bag - every variant once per round, never the same twice in a row across rounds
	{
		TArray<int32> Bag; FRandomStream Rng(1); int32 Last = 0;
		bool bOk = true; TArray<int32> Seen;
		for (int32 i = 0; i < 60; ++i)
		{
			const int32 V = FHrotVoiceSched::NextFromBag(Bag, 5, Last, Rng);
			if (V == Last || V < 1 || V > 5) bOk = false;
			Seen.Add(V); Last = V;
			if (Seen.Num() == 5) { Seen.Sort(); if (Seen != TArray<int32>{ 1, 2, 3, 4, 5 }) bOk = false; Seen.Reset(); }
		}
		TestTrue(TEXT("60 picks of 5: each round all five, never a repeat in a row"), bOk);
		TestEqual(TEXT("a single variant is 1"), FHrotVoiceSched::NextFromBag(Bag, 1, 1, Rng), 1);
	}
	return true;
}

#endif
