// CE-4651 (U-18d) — see HrotDpsPeople.h
#include "HrotDpsPeople.h"

namespace HrotDpsPeople
{
	static const TCHAR* StanceName(uint8 S) { return S == Crouched ? TEXT("Crouch") : S == Prone ? TEXT("Prone") : TEXT("Stand"); }
	static const TCHAR* GaitName(EGait G) { return G == EGait::Run ? TEXT("Run") : G == EGait::Walk ? TEXT("Walk") : TEXT("Idle"); }

	EGait GaitOf(float Speed, EGait Last)
	{
		// U-101 D (user: "they stop moving (idle) but slowly keep sliding forward"; measured live: 13 % of the steps creep at 0.02 - 0.3 m/s): a slow
		// step is a slow WALK (at its rate), not a sliding idle - and a hysteresis (starts above 0.12, stops below 0.06 m/s), so it does not flicker
		if (Speed < (Last == EGait::Idle ? IdleStartAbove : IdleBelow)) return EGait::Idle;
		if (Last == EGait::Run) return Speed < WalkBelow ? EGait::Walk : EGait::Run;
		return Speed > RunAbove ? EGait::Run : EGait::Walk;
	}

	FLook Look(const FIn& In)
	{
		FLook L;
		// the stance being drawn: a stated transition runs from StanceFrom to TargetStance over StanceSeconds
		const double Into = In.Now - In.StanceChangedAt;
		L.bTransition = In.StanceChangedAt > 0 && In.StanceSeconds > 0 && In.StanceFrom != In.TargetStance && Into >= 0 && Into < In.StanceSeconds;
		L.Stance = (In.StanceChangedAt > 0 && Into >= 0) ? In.TargetStance : In.Stance;
		if (L.bTransition) { L.TransitionLeft = In.StanceSeconds - Into; L.BlendTime = FMath::Clamp(In.StanceSeconds, 0.2f, 1.5f); }

		// U-89 (DD-053): getting in / out through a door - HROT's crossing 9 / 10 with its door and side, and the clip the world found for that
		// vehicle's door (the boarding table); played once over HROT's LinkDuration from LinkStart, before the seat hides him (HROT may seat him first)
		if ((In.LinkKind == LinkEnterVehicle || In.LinkKind == LinkExitVehicle) && In.LinkDuration > 0 && !In.BoardRole.IsNone())
		{
			L.bBoarding = true; L.Base = In.BoardRole; L.Stance = Standing; L.bLoops = false; L.bWeapon = false; L.BlendTime = 0.25f;
			L.WinFrom = 0.f; L.WinTo = 0.f; L.WinT0 = In.LinkStart; L.bWinLoop = false; L.WinRate = In.BoardRate;
			return L;
		}
		if (In.bInSeat && !In.bSeatExposed) { L.bHidden = true; L.Base = TEXT("Rifle.Stand.Idle"); return L; }   // inside a vehicle

		// U-75 (user 2026-12-30: "HROT supports a man carrying another man ... we do not have any such animation yet"): the Mixamo pair -
		// the CARRIER walks with the man in his arms (Carry.Walk; standing still, Carry.Stand), the CARRIED man lies in them (the first
		// part of Being Carried, looped) - he is placed on his carrier's pose (UHrotDpsWorld::Place), so the two clips' roots meet. Put down,
		// he plays the clip's laying-down part once, then lies as any casualty
		if (In.CarryRole == CarryRoleCarried && In.Injury != InjuryDead && CarriedLoopEnd > 0.f)
		{
			L.Base = TEXT("Carry.Carried"); L.Stance = Prone; L.BlendTime = 0.4f;
			L.WinFrom = 0.f; L.WinTo = CarriedLoopEnd; L.WinT0 = In.CarrySince; L.bWinLoop = false;   // 0.9 s held part drifts 8 cm at the head: played once and held, not looped
			return L;
		}
		if (In.CarryRole == CarryRoleCarrying)
		{
			// standing still he holds the man in place (the user's Carrying clip, U-75 b), walking he carries him along
			const bool bMoving = In.Speed > 0.2f;
			L.Base = bMoving ? FName(TEXT("Carry.Walk")) : FName(TEXT("Carry.Stand")); L.BlendTime = 0.4f; L.Gait = bMoving ? EGait::Walk : EGait::Idle;
			return L;
		}
		if (In.PutDownAt > 0 && In.Now - In.PutDownAt < PlaceEnd - PlaceFrom)
		{
			// U-75 b: put down - the carrier kneels and lays him down (Carry.PutDown), the casualty is laid (Carry.LaidDown): the matched pair, one clock
			const bool bCasualty = In.PutDownRole == CarryRoleCarried;
			if (!bCasualty || In.Injury != InjuryDead)
			{
				L.Base = bCasualty ? FName(TEXT("Carry.LaidDown")) : FName(TEXT("Carry.PutDown")); L.bLoops = false; L.BlendTime = 0.2f;
				if (bCasualty) L.Stance = Prone; else L.Gait = EGait::Idle;
				L.WinFrom = PlaceFrom; L.WinTo = PlaceEnd; L.WinT0 = In.PutDownAt; L.bWinLoop = false;
				return L;
			}
		}
		// U-69: on a STRETCHER he lies on it (the user: "the Laying Sleeping might fit also the laying on the medical stretcher") - before the injury:
		// a casualty on a stretcher is incapacitated too
		if (In.CarryMode == CarryStretcher && In.Injury != InjuryDead) { L.Base = TEXT("Wounded.Stretcher"); L.Stance = Prone; L.bLoops = true; L.BlendTime = 0.8f; return L; }
		// U-69: INCAPACITATED (down, alive): the fall first, as before; past FallSeconds he lies in a living loop - breathless, nodding, moaning,
		// writhing, picking at his shirt, lying still - one per man (his entity id), crossfaded slowly from the fall's last pose
		if (In.Injury == InjuryIncapacitated && In.DownSince > 0 && In.Now - In.DownSince >= FallSeconds)
		{
			// U-70: he fell forward (a trip while moving) or from prone: face down; otherwise on his back
			// U-104 (live 2027-01-02, lc-showcase-window-rescue: "placed down the carried man down to the ground face up, he then turned face down"): a man
			// LAID DOWN by his carrier (Carry.LaidDown ends on his back) stays on his back - how he first went down no longer decides it
			const bool bLaidOnBack = In.PutDownAt > 0 && In.PutDownRole == CarryRoleCarried;
			L.Base = (!bLaidOnBack && (In.bDownMoving || In.bDownProne)) ? FName(TEXT("Wounded.FaceDown"))
			       : FName(*FString::Printf(TEXT("Wounded.Lying.%d"), FMath::Abs(In.EntityId) % WoundedLyingClips));
			L.Stance = Prone; L.bLoops = true; L.BlendTime = 1.2f;
			return L;
		}
		if (In.Injury == InjuryIncapacitated && In.DownSince > 0)   // U-70: the fall itself, by how he went down
		{
			if (In.bDownMoving) { L.Base = TEXT("Fall.Trip"); L.bLoops = false; L.BlendTime = 0.2f; L.Stance = Prone; return L; }
			if (In.bDownCasualty && !In.bDownProne) { L.Base = TEXT("Transition.LieDown"); L.bLoops = false; L.bReverse = true; L.BlendTime = 0.4f; L.Stance = Prone; return L; }
		}
		// U-78: knocked down (alive, not incapacitated): the fall forward, face down and dazed, then the get-up ending on KnockedDownUntil (he stands then,
		// as HROT says), then unsteady on his feet for the clip's tail - while he stands still
		if (In.KnockedDownUntil > 0 && In.Injury != InjuryDead && In.Injury != InjuryIncapacitated && In.KnockAt > 0
			&& In.KnockedDownUntil - In.KnockAt >= KnockMinSeconds && !In.bInSeat)
		{
			const double Rise = FMath::Min(GetUpOnFeet, In.KnockedDownUntil - In.KnockAt - KnockFallSeconds);   // how much of the rise fits
			const double RiseFrom = In.KnockedDownUntil - Rise;
			if (In.Now < In.KnockAt + KnockFallSeconds)   // the fall always shows; a short knockdown shortens the rise, never the fall
			{ L.Base = TEXT("Fall.Trip"); L.bLoops = false; L.BlendTime = 0.15f; L.Stance = Prone; return L; }
			if (In.Now < RiseFrom)
			{ L.Base = TEXT("GetUp.Shocked"); L.Stance = Prone; L.BlendTime = 0.5f; L.WinFrom = 0.f; L.WinTo = 0.05f; L.WinT0 = 0; L.bWinLoop = false; return L; }
			if (In.Now < In.KnockedDownUntil + (GetUpEnd - GetUpOnFeet) && (In.Now < In.KnockedDownUntil || In.Speed < 0.2f))
			{
				L.Base = TEXT("GetUp.Shocked"); L.Stance = In.Now < In.KnockedDownUntil ? Prone : Standing; L.BlendTime = 0.3f; L.bLoops = false;
				L.WinFrom = float(GetUpOnFeet - Rise); L.WinTo = float(GetUpEnd); L.WinT0 = RiseFrom; L.bWinLoop = false;
				return L;
			}
		}
		// U-76: died where he lay - he stays on that side, STILL: the first frame of the face-down or the lying-still clip, held (no death clip: Death.Prone
		// is face down and turned him over), crossfaded slowly from his living lying loop
		if (In.Injury == InjuryDead && In.DeadLying != 0)
		{
			L.Base = In.DeadLying == LyingFaceDown ? FName(TEXT("Wounded.FaceDown")) : FName(TEXT("Wounded.Lying.5"));
			L.Stance = Prone; L.bLoops = false; L.BlendTime = 1.2f;
			L.WinFrom = 0.f; L.WinTo = 0.05f; L.WinT0 = 0; L.bWinLoop = false;
			return L;
		}
		if (In.Injury == InjuryDead && In.DeadAt > 0 && In.Now - In.DeadAt >= DeadSettleSeconds && FMath::Abs(In.EntityId) % 3 != 0)
		{
			const float F = DeadSettleFrames[FMath::Abs(In.EntityId) % 3 - 1];
			L.Base = TEXT("Wounded.Unconscious"); L.Stance = Prone; L.bLoops = false; L.BlendTime = 1.5f;
			L.WinFrom = F; L.WinTo = F + 0.05f; L.WinT0 = 0; L.bWinLoop = false;
			return L;
		}
		// down: dead plays its death ONCE and holds (by the stance he fell from); incapacitated lies dying
		if (In.Injury == InjuryDead || In.Injury == InjuryIncapacitated)
		{
			L.bLoops = false;
			// U-19g: a man shot while prone / crouched lies down in HIS stance (the standing "Dying" would jump him up to fall); standing keeps "Dying"
			// (no clip of its own: Fallback -> Death.Stand); dead from the same stance is the same base, so no fall replays
			L.Base = (In.Injury == InjuryIncapacitated && L.Stance == Standing) ? FName(TEXT("Dying"))
			       : FName(*FString::Printf(TEXT("Death.%s"), StanceName(L.Stance)));
			return L;
		}

		// U-49 (DD-047, the guide's pose table): COMING DOWN - the phase IS the animation key; no rifle, no aim. The ejected pilot SITS (one held
		// frame of the sitting clip: he does not steer his round canopy - user 2026-12-22), a jumper hangs with his hands up on the risers
		if (In.DescentKind != DescentNone && !(In.DescentKind == DescentFastRope && In.DescentPhase == PhaseLanded))
		{
			L.bDescent = true; L.Stance = Standing; L.bLoops = true; L.BlendTime = 0.3f;
			const uint8 Ph = In.DescentPhase;
			if (In.DescentKind == DescentFastRope) L.Base = Ph == PhaseFalling ? FName(TEXT("Descent.Arch")) : FName(TEXT("Descent.Rope"));
			else if (Ph == PhaseExit) { L.Base = In.DescentKind == DescentEjection ? FName(TEXT("Descent.Seated")) : In.DescentKind == DescentStaticLine ? FName(TEXT("Descent.Tuck")) : FName(TEXT("Descent.Arch")); }
			else if (Ph == PhaseFreeFalling || Ph == PhaseFalling) L.Base = TEXT("Descent.Arch");
			else if (Ph == PhaseDeploying || Ph == PhaseCanopy) { L.Base = In.DescentKind == DescentEjection ? FName(TEXT("Descent.Seated")) : FName(TEXT("Descent.Hang")); if (Ph == PhaseDeploying) L.BlendTime = FMath::Max(0.2f, In.CanopyOpenSeconds); }
			else if (Ph == PhaseFlare) L.Base = In.DescentKind == DescentEjection ? FName(TEXT("Descent.Seated")) : FName(TEXT("Descent.Flare"));
			else if (Ph == PhaseLanding) { L.Base = TEXT("Descent.Roll"); L.bLoops = false; L.BlendTime = 0.6f; }
			else L.Base = TEXT("Descent.SitOut");   // Landed: sitting out, the canopy behind him
			if (L.Base == TEXT("Descent.Seated") || L.Base == TEXT("Descent.SitOut") || L.Base == TEXT("Descent.Arch")) L.bLoops = false;   // a held frame (the arch: the prone death, lying face down)
			return L;
		}
		// U-42 (DD-045): on a crossing the KIND decides the pose (never his change of height): a ladder upright, facing the rungs, hands on it
		// (no rifle drawn in the hands, no aim); a climb LOW over the lip (HROT keeps him crouched and unable to fire) - out (up) or in (down)
		// U-43 (DD-045 §10): SWIMMING - no weapon, no aim; a stroke above a small speed, treading water below it (the guide: his speed tells which)
		// U-43: OVER THE SIDE of a boat into the water (a low vault over the gunwale, ~1.5 s down): the lowering clip, as a climb into a trench
		if ((In.LinkKind == LinkLadder || In.LinkKind == LinkClimb || In.LinkKind == LinkOverSide) && In.LinkDuration > 0)
		{
			L.bCrossing = true;
			L.CrossProgress = float(FMath::Clamp((In.Now - In.LinkStart) / In.LinkDuration, 0.0, 1.0));
			if (In.LinkKind == LinkLadder) { L.Stance = Standing; L.Base = TEXT("Cross.Ladder"); L.bLoops = true; }
			else { L.Stance = Crouched; L.Base = (In.LinkKind == LinkClimb && In.LinkTo.Z > In.LinkFrom.Z) ? FName(TEXT("Cross.ClimbOut")) : FName(TEXT("Cross.ClimbIn")); L.bLoops = false; }
			L.BlendTime = 0.15f;
			return L;
		}
		// ⚠ live 2026-12-21 (CE-3737, climbing aboard): HROT still flags him SWIMMING while he climbs the side up to his seat - the CROSSING decides the pose,
		// so it is read before the swim (a man is never both drawn)
		if (In.bSwimming)
		{
			L.bSwimming = true; L.Stance = Standing; L.bLoops = true; L.BlendTime = 0.4f;
			L.Base = In.Speed > 0.25f ? FName(TEXT("Swim.Move")) : FName(TEXT("Swim.Tread"));
			return L;
		}
		const bool bArmed = In.Held == HeldWeapon;
		const int32 Id = FMath::Abs(In.EntityId);   // U-83: a clip per man, so a crowd is not in step
		L.bWeapon = bArmed;
		// crouched → prone has its own clip, played once over the transition
		if (L.bTransition && L.Stance == Prone && In.StanceFrom != Prone)
		{
			L.Base = TEXT("Transition.CrouchToProne"); L.bLoops = false;
			// U-99 (user, live lc-showcase-buffalo: "the policeman when going prone shown the lyra rifle (instead of pistol) for a short time"): the
			// transition returned before the pistol's test - his pistol stays in his hand through it
			if (bArmed && In.HeldLook == HeldLookPistol) L.bPistol = true;
			return L;
		}
		// U-71 (user 2026-12-30: "on the boats, the soldiers standing at gunner or driver seats play running animation when the boat moves"): a man in an
		// exposed seat moves WITH his vehicle - his world speed is the boat's, not his legs'. In a seat he stands (or sits) still
		L.Gait = GaitOf(In.bInSeat ? 0.f : In.Speed, In.bInSeat ? EGait::Idle : In.LastGait);
		EGait G = L.Gait;
		if (L.Stance != Standing && G == EGait::Run) G = EGait::Walk;   // a crouched or prone figure has no run: its walk, faster
		L.Base = FName(*FString::Printf(TEXT("%s.%s.%s"), bArmed ? TEXT("Rifle") : TEXT("Unarmed"), StanceName(L.Stance), GaitName(G)));
		// U-76: standing still with his weapon and HROT turns him - he steps round (the turn loop of his stance and side), not a frozen pose spun
		// U-101 C (user: "the turning animations are not using any of provided standing-turning clips"): the unarmed man standing steps round too -
		// the user's Left / Right Turn 90 clips (Unarmed.Stand.TurnL / R)
		const bool bUnarmedStand = !bArmed && L.Stance == Standing && In.Held != HeldBag;
		if ((bArmed || bUnarmedStand) && G == EGait::Idle && !In.bInSeat && !L.bTransition && FMath::Abs(In.YawRate) > (In.bLastTurning ? TurnOffDegPerSec : TurnOnDegPerSec))
		{
			L.Base = FName(*FString::Printf(TEXT("%s.%s.Turn%s"), bArmed ? TEXT("Rifle") : TEXT("Unarmed"), StanceName(L.Stance), In.YawRate > 0 ? TEXT("R") : TEXT("L")));
			L.TurnRate = In.YawRate; L.BlendTime = 0.2f;
		}
		// U-70: walking hurt (HROT Wounded) limps; a civilian CASUALTY on his feet staggers in shock (one of three, by his id)
		if (L.Stance == Standing && G != EGait::Idle && In.Injury == InjuryWounded) L.Base = TEXT("Wounded.Walk");
		else if (L.Stance == Standing && G != EGait::Idle && In.CivilianMode == CivCasualty && !bArmed)
			L.Base = FName(*FString::Printf(TEXT("Shock.Walk.%d"), FMath::Abs(In.EntityId) % ShockWalkClips));

		// U-71 (CE-13308): running clear of a blast, hands over his head - one of the panic runs by his id (the plain run where the kit has none)
		if (In.Gesture == GesturePanicRun && L.Stance == Standing && G != EGait::Idle && !bArmed)
			L.Base = FName(*FString::Printf(TEXT("Panic.Run.%d"), FMath::Abs(In.EntityId) % PanicClips));
		// U-71 (CE-13308, Urban Incident §20.1): the medic treating - kneeling at the casualty, one of the two treatment clips by his id
		if (In.Gesture == GestureTreating && G == EGait::Idle && L.Stance != Prone)
		{
			L.Base = (FMath::Abs(In.EntityId) % MedicClips) == 0 ? FName(TEXT("Medic.Treat")) : FName(TEXT("Medic.Treat.1"));
			if (In.bCprNear) L.Base = TEXT("Medic.Cpr");   // U-84 (user: "for medics at laying body"): the casualty at his knees is down and not moving
			L.bWeapon = false; L.bLoops = true; L.BlendTime = 0.6f;
			return L;
		}
		// a still, standing figure's own business: the phone, a wave, a throw
		if (L.Stance == Standing && G == EGait::Idle && !bArmed)
		{
			// U-71 (CE-13333): the witness's call is the phone too; U-82: two phone calls, by his id (the user's "Talking On A Cell Phone")
			if (In.Held == HeldPhone || In.Gesture == GesturePhoneCall) L.Base = (In.EntityId & 1) ? FName(TEXT("Phone.1")) : FName(TEXT("Phone"));
			// U-83 (user 2026-12-31: "emotive gestures for civilians and crowd"): HROT's act (the gesture) first, then his MOOD (the mode and the
			// anger / fear quarters, 0..4) - the clip by his id so a crowd is not in step. Nothing here invents an act HROT does not send
			else if (In.Gesture == GestureWaving)   // frightened or alarmed: both hands, calling for help; else one of two waves
				L.Base = (In.Fear >= 3 || In.CivilianMode == CivAlarmed || In.CivilianMode == CivPanic) ? FName(TEXT("Gesture.WaveBoth"))
					: (Id & 1) ? FName(TEXT("Gesture.Wave.1")) : FName(TEXT("Gesture.Wave"));
			else if (In.Gesture == GestureFistRaised)   // the protest's fist, the street fight's argue: angry - yelling in anger; else shaking it, or yelling
				L.Base = In.Anger >= 3 ? FName(TEXT("Gesture.YellAngry")) : (Id & 1) ? FName(TEXT("Gesture.ShakeFist")) : FName(TEXT("Gesture.Yell"));
			else if (In.Gesture == GestureWarning) L.Base = TEXT("Gesture.Point");   // "drop it!" - an unarmed warner points (an armed one keeps his weapon)
			// U-104 (HROT CE-13405 / CE-13471, gateway T-126): the TALK - 15 his turn in a calm talk, 16 pointing at the man he argues with, 17 yelling at him
			else if (In.Gesture == GestureTalking || In.Gesture == GestureSittingTalking) L.Base = FName(*FString::Printf(TEXT("Talk.%d"), Id % TalkClips));
			else if (In.Gesture == GesturePointing) L.Base = In.Anger >= 3 ? FName(TEXT("Gesture.Point")) : FName(TEXT("Gesture.Argue"));
			else if (In.Gesture == GestureYelling) L.Base = In.Anger >= 3 ? FName(TEXT("Gesture.YellAngry")) : FName(TEXT("Gesture.Yell"));
			else if (In.Gesture == 0)
			{
				static const TCHAR* const Protest[] = { TEXT("Gesture.Cheer"), TEXT("Gesture.Yell"), TEXT("Gesture.ShakeFist") };
				if (In.CivilianMode == CivProtest) L.Base = Protest[Id % 3];   // a protest chants
				else if (In.CivilianMode == CivRiot) L.Base = (Id & 1) ? FName(TEXT("Gesture.YellAngry")) : FName(TEXT("Gesture.Point"));
				else if (In.CivilianMode == CivWatch && Id % 3 == 0) L.Base = TEXT("Gesture.PointForward");   // U-84: an onlooker points at it
				else if (In.CivilianMode == CivGather || In.CivilianMode == CivWatch) L.Base = FName(*FString::Printf(TEXT("Talk.%d"), Id % TalkClips));   // a group talks (U-84: one agrees)
				else if (In.CivilianMode == CivAlarmed && (Id & 1)) L.Base = TEXT("Gesture.PointBack");   // U-84: alarmed - pointing back at what scared him
				else if (In.Anger >= 2 && In.CivilianMode == CivRoutine) L.Base = TEXT("Gesture.Argue");   // cross, about his day
			}
		}
		// U-83: walking with a bag in his right hand (HeldItem Bag) - the shopping-bag walk; walking with his fist raised shakes it over the walk
		if (L.Stance == Standing && !bArmed && G == EGait::Walk && In.Held == HeldBag) L.Base = TEXT("Bag.Walk");
		if (L.Stance == Standing && !bArmed && G != EGait::Idle && In.Gesture == GestureFistRaised) L.Upper = TEXT("Gesture.ShakeFist");
		// U-86 (user 2026-12-31: entering / exiting a car): HROT's Embark / Disembark use action at a vehicle, while it RUNS (the gateway's guide: "HROT states
		// no duration on purpose, so Unreal animates climbing in or out for as long as it is Running") - the clip once from its start, held at its end
		// ⛔ (user: "The code cannot assume anything, it needs to come from the gateway, which side"): no side on the wire ⇒ no clip
		if (In.bActionOnVehicle && In.ActionSide != 0 && In.ActionState == ActionRunning && (In.Action == ActionEmbark || In.Action == ActionDisembark) && !In.bInSeat)
		{ L.Base = In.Action == ActionEmbark ? FName(TEXT("Car.Enter")) : FName(TEXT("Car.Exit")); L.WinFrom = 0.f; L.WinTo = 0.f; L.WinT0 = In.ActionSince; L.bWinLoop = false; L.BlendTime = 0.25f; L.bWeapon = false; return L; }
		// U-86 (user 2026-12-31: "for surrender ... the waving hands, 2 hands up ... cut just that part with hands up, not waving"): HROT's HandsUp gesture or
		// the Surrender mode, standing - the one frame of Waving both hands up with both hands raised, held (walking: his walk, as before)
		if (!bArmed && L.Stance == Standing && G == EGait::Idle && (In.Gesture == GestureHandsUp || (In.Gesture == 0 && In.CivilianMode == CivSurrender)))
		{ L.Base = TEXT("Gesture.HandsUp"); L.WinFrom = HandsUpFrame; L.WinTo = HandsUpFrame + 0.01f; L.WinT0 = 0; L.bWinLoop = false; L.BlendTime = 0.4f; return L; }
		// U-85 (coordinator 2026-12-31: the stone's pick-up is HeldItem None -> Throwable on the wire; the throw is the Fire): an unarmed man standing
		// plays the clip's pick-up from the moment the stone is in his hand (held at its end), its throw from his Fire
		if (!bArmed && L.Stance == Standing && In.ThrownAt > 0 && In.Now >= In.ThrownAt && In.Now < In.ThrownAt + (PickThrowLen - PickThrowFrom))
		{ L.Base = TEXT("Gesture.PickThrow"); L.WinFrom = float(PickThrowFrom); L.WinTo = float(PickThrowLen); L.WinT0 = In.ThrownAt; L.bWinLoop = false; L.BlendTime = 0.1f; return L; }
		if (!bArmed && L.Stance == Standing && G == EGait::Idle && In.Held == HeldThrowable && In.StoneAt > 0 && In.Now >= In.StoneAt)
		{ L.Base = TEXT("Gesture.PickThrow"); L.WinFrom = 0.f; L.WinTo = float(PickThrowSplit); L.WinT0 = In.StoneAt; L.bWinLoop = false; L.BlendTime = 0.2f; return L; }
		// U-85 (user 2026-12-31: "pick from ground and Throw" - riots): an unarmed man's throw picks the stone off the ground first; a soldier's is his grenade's
		if (In.Gesture == GestureThrowing && L.Stance == Standing) { L.Base = bArmed ? FName(TEXT("Gesture.Throw")) : FName(TEXT("Gesture.PickThrow")); L.bLoops = false; }
		// U-82 (user 2026-12-31, the arrest CE-13375): CUFFED - the hands behind his back; standing still the whole clip, walked to the car its upper
		// body over his walk. And a man on the phone who walks keeps it at his ear (the call's upper body over the walk)
		if (L.Stance == Standing && !bArmed)
		{
			if (In.Gesture == GestureCuffed) { if (G == EGait::Idle) L.Base = TEXT("Gesture.Cuffed"); else L.Upper = TEXT("Gesture.Cuffed"); }
			else if (G != EGait::Idle && (In.Held == HeldPhone || In.Gesture == GesturePhoneCall)) L.Upper = TEXT("Phone.1");
		}

		// U-77 (user 2026-12-30: the police officer with a pistol; "Pistol - lowered" - take just its first frame; walking with it down = a normal walk,
		// the pistol in one hand): HeldLook Pistol - aimed (crouched: the kneeling aim), ready (hip), at ease (lowered, the police low ready, held still);
		// moving: the walk (one-handed), the jog, the crouched walk. Prone: the rifle's prone clips (no prone pistol clip). No upper-body overlay
		if (bArmed && In.HeldLook == HeldLookPistol && L.Stance != Prone && L.TurnRate == 0.f && L.Base.ToString().StartsWith(TEXT("Rifle.")))
		{
			L.bPistol = true;
			// U-81: the pistol just came into his hand (HROT moves it from a station to his hands at once) - the draw, once, standing still
			if (G == EGait::Idle && L.Stance == Standing && In.DrawAt > 0 && In.Now >= In.DrawAt && In.Now < In.DrawAt + PistolDrawSeconds)
			{ L.Base = TEXT("Pistol.Stand.Draw"); L.BlendTime = 0.15f; L.WinFrom = 0.f; L.WinTo = float(PistolDrawSeconds); L.WinT0 = In.DrawAt; L.bWinLoop = false; return L; }
			if (G != EGait::Idle) L.Base = FName(*FString::Printf(TEXT("Pistol.%s.%s"), StanceName(L.Stance), GaitName(G)));
			else if (In.Posture == Aimed) { L.Base = FName(*FString::Printf(TEXT("Pistol.%s.Aimed"), StanceName(L.Stance))); L.bCanAim = true; }
			else if (In.Posture == Ready || L.Stance != Standing) L.Base = FName(*FString::Printf(TEXT("Pistol.%s.Idle"), StanceName(L.Stance)));
			else { L.Base = TEXT("Pistol.Stand.Lowered"); L.WinFrom = 0.f; L.WinTo = 0.05f; L.bWinLoop = false; }
			return L;
		}
		if (bArmed && In.HeldLook == HeldLookPistol) L.bPistol = true;   // prone or turning: the rifle's clip, the pistol in the hand
		// the weapon posture on the upper body (not prone: the prone clips hold the rifle themselves)
		if (bArmed && L.Stance != Prone)
		{
			if (In.Posture == Aimed) { L.Upper = TEXT("Upper.Aimed"); L.bCanAim = true; }
			else if (In.Posture == Ready) L.Upper = TEXT("Upper.Ready");
		}
		return L;
	}

	static const FBoardRow BoardRows[] = {
#include "HrotBoardClips.gen.inl"   // committed (Generated/ is the DDS code, gitignored)
	};

	const FBoardRow* BoardRow(const FString& Kit, int32 Opening, bool bEnter, bool bCuffed)
	{
		const FBoardRow* Plain = nullptr;
		for (const FBoardRow& R : BoardRows)
			if (R.Opening == Opening && R.bEnter == bEnter && Kit == R.Kit)
			{
				if (R.bCuffed == bCuffed) return &R;
				if (!R.bCuffed) Plain = &R;   // a cuffed man without a cuffed row: the plain one; a plain man never takes a cuffed one
			}
		return bCuffed ? Plain : nullptr;
	}

	// U-95: the City Sample cars (hrot_city_doors.py, labs/city_doors.json) - the low ones board as the police cruiser (its front and rear rows), the
	// high ones (the SUV, the pickup) by the Defender's front rows and the cruiser's rear rows (the Defender has no rear rows), the van's cab as the
	// ambulance's cab (its openings 2 / 3 are the cab doors)
	static const TCHAR* Cr = TEXT("DA_Car_PoliceCruiser");
	static const TCHAR* Df = TEXT("DA_Car_DefenderPolice");
	static const TCHAR* Am = TEXT("DA_Car_Ambulance");
	static const FBoardDonor Donors[] = {
		{ TEXT("DA_City_vehicle02_Car"), { Cr, Cr, Cr, Cr }, { 0, 1, 2, 3 } },
		{ TEXT("DA_City_vehicle03_Car"), { Cr, Cr, Cr, Cr }, { 0, 1, 2, 3 } },
		{ TEXT("DA_City_vehicle06_Car"), { Cr, Cr, nullptr, nullptr }, { 0, 1, -1, -1 } },   // the coupe: two doors
		{ TEXT("DA_City_vehicle05_Car"), { Df, Df, Cr, Cr }, { 0, 1, 2, 3 } },
		{ TEXT("DA_City_vehicle04_Truck"), { Df, Df, Cr, Cr }, { 0, 1, 2, 3 } },
		{ TEXT("DA_City_vehicle01_Van"), { Am, Am, nullptr, nullptr }, { 2, 3, -1, -1 } },   // the sliding side door: no clip yet
	};

	// U-97: checked in order - a longer name before one it contains (M249 before M24, M1014 before M4)
	static const FGunLook Guns[] = {
		{ TEXT("M1014"), { TEXT("M1014"), TEXT("SHOTGUN"), nullptr }, TEXT("/Game/Hrot/Weapons/M1014/SM_M1014_Gun.SM_M1014_Gun"), FVector(-20, 0, 5), false },
		{ TEXT("M249"), { TEXT("M249"), nullptr, nullptr }, TEXT("/Game/Hrot/Weapons/M249/SM_M249_Gun.SM_M249_Gun"), FVector(-19, 0, 10), false },
		{ TEXT("M110"), { TEXT("M110"), nullptr, nullptr }, TEXT("/Game/Hrot/Weapons/M110/SM_M110_Gun.SM_M110_Gun"), FVector(-27, 0, 6), false },
		{ TEXT("M24"), { TEXT("M24"), nullptr, nullptr }, TEXT("/Game/Hrot/Weapons/M24/SM_M24_Gun.SM_M24_Gun"), FVector(-26, 0, 6), false },
		{ TEXT("PKM"), { TEXT("PKM"), TEXT("PKP"), nullptr }, TEXT("/Game/Hrot/Weapons/NC/PKM/SM_PKM_Gun.SM_PKM_Gun"), FVector(-30, 0, 12), false },   // CC-BY-NC
		{ TEXT("SVD"), { TEXT("SVD"), TEXT("DRAGUNOV"), nullptr }, TEXT("/Game/Hrot/Weapons/SVD/SM_SVD_Gun.SM_SVD_Gun"), FVector(-30, 0, 6), false },
		{ TEXT("AK"), { TEXT("AK"), nullptr, nullptr }, TEXT("/Game/Hrot/Weapons/AK47/SM_AK47_Gun.SM_AK47_Gun"), FVector(-20, 0, 12), false },
		{ TEXT("Glock17"), { TEXT("GLOCK"), TEXT("9MM"), TEXT("PISTOL") }, TEXT("/Game/Hrot/Weapons/Glock17/SM_Glock17_Gun.SM_Glock17_Gun"), FVector(-6.5, 0, 6), true },
		{ TEXT("M4"), { TEXT("M4"), TEXT("M16"), nullptr }, TEXT("/Game/Hrot/Weapons/M4/SM_M4_Gun.SM_M4_Gun"), FVector(-16, 0, 7), false },
	};
	const FGunLook* GunLookFor(const FString& WeaponType)
	{
		if (WeaponType.IsEmpty()) return nullptr;
		const FString U = WeaponType.ToUpper();
		for (const FGunLook& G : Guns) for (const TCHAR* K : G.Keys) if (K && U.Contains(K)) return &G;
		return nullptr;
	}
	// the kit rifle's grip in ITS frame (SK_Rifle: barrel +Y, up +Z, origin at the grip) and the kit 9 mm's (converted like ours: barrel +X) - measured
	static const FVector RifleGrip(0, -2, -5), PistolGrip(-6, 0, 5.5);
	FTransform GunToKitWeapon(const FGunLook& G)
	{
		if (G.bPistol) return FTransform(PistolGrip - G.Grip);
		const FQuat Yaw(FVector::UpVector, FMath::DegreesToRadians(90.0));   // our +X (the barrel) onto the rifle's +Y
		return FTransform(Yaw, RifleGrip - Yaw.RotateVector(G.Grip));
	}

	const FBoardDonor* BoardDonor(const FString& Kit)
	{
		for (const FBoardDonor& D : Donors) if (Kit == D.Kit) return &D;
		return nullptr;
	}

	float BoardWeight(const FBoardRow& R, float T)
	{
		const int32 N = FMath::Clamp(R.NumKeys, 1, 4);
		if (T <= R.Keys[0][0]) return R.Keys[0][1];
		for (int32 I = 1; I < N; ++I)
			if (T < R.Keys[I][0])
			{
				const float Span = R.Keys[I][0] - R.Keys[I - 1][0];
				return Span > 1e-4f ? FMath::Lerp(R.Keys[I - 1][1], R.Keys[I][1], (T - R.Keys[I - 1][0]) / Span) : R.Keys[I][1];
			}
		return R.Keys[N - 1][1];
	}

	FName Fallback(FName Role)
	{
		FString S = Role.ToString();
		// U-19h: a death falls back Death.Crouch / Death.Prone -> Death.Stand -> Dying (the civilian kits have only Dying: no clip = the bare reference pose, arms out);
		// Dying -> Death.Stand (the soldier kit has no Dying). The two point at each other: the caller stops on a role it has already tried (FallbackChain)
		if (S.StartsWith(TEXT("Death.")) && S != TEXT("Death.Stand")) return TEXT("Death.Stand");
		if (S == TEXT("Death.Stand")) return TEXT("Dying");
		if (S == TEXT("Dying")) return TEXT("Death.Stand");
		// U-69: a kit without the lying set holds the fall as before (Dying); the stretcher lies as a lying wounded man; a medic kneels
		if (S.StartsWith(TEXT("Wounded.Lying.")) && S != TEXT("Wounded.Lying.5")) return TEXT("Wounded.Lying.5");
		if (S == TEXT("Wounded.Lying.5") || S == TEXT("Wounded.Seizure") || S == TEXT("Wounded.Unconscious") || S == TEXT("Wounded.Dying")) return TEXT("Dying");
		if (S == TEXT("Wounded.Stretcher")) return TEXT("Wounded.Unconscious");
		if (S == TEXT("Medic.Treat")) return TEXT("Unarmed.Crouch.Idle");
		if (S == TEXT("Medic.Treat.1")) return TEXT("Medic.Treat");                 // U-70
		if (S == TEXT("Wounded.FaceDown")) return TEXT("Death.Prone");               // U-70: face down, held
		if (S == TEXT("Fall.Trip")) return TEXT("Death.Prone");
		if (S == TEXT("Transition.LieDown")) return TEXT("Dying");
		if (S == TEXT("Wounded.Walk")) return TEXT("Unarmed.Stand.Walk");
		if (S.StartsWith(TEXT("Shock.Walk.")) && S != TEXT("Shock.Walk.0")) return TEXT("Shock.Walk.0");
		if (S == TEXT("Shock.Walk.0")) return TEXT("Unarmed.Stand.Walk");
		if (S.EndsWith(TEXT(".Run"))) return FName(*(S.LeftChop(4) + TEXT(".Walk")));
		if (S.StartsWith(TEXT("Rifle."))) return FName(*(TEXT("Unarmed.") + S.RightChop(6)));
		if (S == TEXT("Phone.1")) return TEXT("Phone");   // U-82
		if (S == TEXT("Gesture.Wave.1") || S == TEXT("Gesture.WaveBoth")) return TEXT("Gesture.Wave");   // U-83
		if (S.StartsWith(TEXT("Talk."))) return TEXT("Unarmed.Stand.Idle");
		if (S == TEXT("Medic.Cpr")) return TEXT("Medic.Treat");   // U-84
		if (S == TEXT("Gesture.PickThrow")) return TEXT("Gesture.Throw");   // U-85
		if (S == TEXT("Car.Enter") || S == TEXT("Car.Exit")) return TEXT("Unarmed.Stand.Idle");   // U-86
		if (S == TEXT("Bag.Walk")) return TEXT("Unarmed.Stand.Walk");
		if (S == TEXT("Phone") || S.StartsWith(TEXT("Gesture."))) return TEXT("Unarmed.Stand.Idle");
		if (S.StartsWith(TEXT("Panic.Run."))) return S == TEXT("Panic.Run.0") ? FName(TEXT("Unarmed.Stand.Run")) : FName(TEXT("Panic.Run.0"));   // U-71
		if (S == TEXT("Transition.CrouchToProne")) return TEXT("Rifle.Prone.Idle");
		if (S == TEXT("Cross.Ladder")) return TEXT("Unarmed.Stand.Idle");   // U-42: until the kit has a climbing clip
		if (S == TEXT("Cross.ClimbOut") || S == TEXT("Cross.ClimbIn")) return TEXT("Rifle.Crouch.Idle");
		// U-49: the descent poses with no clip of their own - the nearest one the kit has
		if (S == TEXT("Descent.Arch") || S == TEXT("Descent.Flare")) return TEXT("Descent.Hang");
		if (S == TEXT("Descent.SitOut")) return TEXT("Descent.Seated");
		if (S == TEXT("Descent.Tuck") || S == TEXT("Descent.Roll")) return TEXT("Unarmed.Crouch.Idle");
		if (S == TEXT("Descent.Hang") || S == TEXT("Descent.Rope") || S == TEXT("Descent.Seated")) return TEXT("Unarmed.Stand.Idle");
		if (S == TEXT("Swim.Move")) return TEXT("Swim.Tread");   // U-43
		if (S == TEXT("Swim.Tread")) return TEXT("Unarmed.Stand.Idle");
		if ((S.StartsWith(TEXT("Rifle.")) || S.StartsWith(TEXT("Unarmed."))) && (S.EndsWith(TEXT(".TurnL")) || S.EndsWith(TEXT(".TurnR")))) return FName(*(S.LeftChop(5) + TEXT("Idle")));   // U-101 C: the unarmed turn too   // U-76: a kit without the turn
		// U-77: a kit without a pistol clip: lowered / aimed -> its hip idle -> the rifle's clip of that stance and gait
		if (S == TEXT("Pistol.Stand.Draw")) return TEXT("Pistol.Stand.Idle");   // U-81
		if (S.StartsWith(TEXT("Pistol.")) && (S.EndsWith(TEXT(".Lowered")) || S.EndsWith(TEXT(".Aimed")))) return FName(*(S.Left(S.Find(TEXT("."), ESearchCase::CaseSensitive, ESearchDir::FromEnd)) + TEXT(".Idle")));
		if (S.StartsWith(TEXT("Pistol."))) return FName(*(TEXT("Rifle.") + S.Mid(7)));
		if (S.StartsWith(TEXT("Unarmed.")) && !S.EndsWith(TEXT(".Idle"))) return FName(*(S.Left(S.Find(TEXT("."), ESearchCase::CaseSensitive, ESearchDir::FromEnd)) + TEXT(".Idle")));
		if (S.StartsWith(TEXT("Unarmed.")) && S != TEXT("Unarmed.Stand.Idle")) return TEXT("Unarmed.Stand.Idle");
		return NAME_None;
	}

	bool Aim(const FVector3d& Feet, const FQuat4d& Body, uint8 Stance, const FVector3d& AimPoint, double& TwistDeg, double& PitchDeg)
	{
		TwistDeg = PitchDeg = 0;
		if (Stance == Prone) return false;
		const FVector3d Shoulder = Feet + FVector3d(0, 0, Stance == Crouched ? ShoulderCrouched : ShoulderStanding);
		const FVector3d L = Body.UnrotateVector(AimPoint - Shoulder);   // the body's frame: x forward, y left, z up
		const double Horizontal = FMath::Sqrt(L.X * L.X + L.Y * L.Y);
		if (Horizontal < MinAimDistance) return false;
		TwistDeg = FMath::Clamp(FMath::RadiansToDegrees(FMath::Atan2(L.Y, L.X)), -MaxTwistDeg, MaxTwistDeg);
		PitchDeg = FMath::Clamp(FMath::RadiansToDegrees(FMath::Atan2(L.Z, Horizontal)), -MaxPitchDeg, MaxPitchDeg);
		return true;
	}

	double Ease(double Current, double Target, double Dt, double Tau)
	{
		return Dt <= 0 ? Current : Current + (Target - Current) * (1.0 - FMath::Exp(-Dt / Tau));
	}
}
