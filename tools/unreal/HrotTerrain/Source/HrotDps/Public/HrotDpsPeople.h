// CE-4651 (U-18d) — PEOPLE from DPS state, as pure rules (unit-tested in Private/Tests, no assets, no world).
//
// ① Look(): PersonState (+ the speed from EntityState) → which clip ROLE plays on the body and the upper body, looped or once, the
//    crossfade, the play rate — the roles are UHrotPersonKit::Clips' keys. ② Aim(): HROT's aim rule (the DPS client guide, "People
//    aiming", = Hrot.Look UpperBody.TryAim): from the shoulder to the aim point in the body's frame, twist ±75°, pitch ±35°, none under
//    0.1 m, none prone or dead. ③ Ease(): the 0.12 s time constant on SIM time.
//
// The contract's enums arrive as their numbers (the generated C enums are private to the module); the values are the IDL's order.
#pragma once

#include "CoreMinimal.h"

namespace HrotDpsPeople
{
	// the contract's enum values (DpsTypes.idl)
	enum : uint8 { Standing = 0, Crouched = 1, Prone = 2 };                                    // Stance
	enum : uint8 { AtEase = 0, Ready = 1, Aimed = 2 };                                         // WeaponPosture
	enum : uint8 { HeldNone = 0, HeldWeapon = 1, HeldThrowable = 2, HeldPhone = 3, HeldBinoculars = 4, HeldBag = 5 };   // HeldItem (U-81: Bag = HROT's HeldItemKind.Bag, CE-13381)
	enum : uint8 { InjuryOk = 0, InjuryWounded = 1, InjuryIncapacitated = 2, InjuryDead = 3 }; // Injury
	enum : uint8 { GestureFistRaised = 2, GestureWaving = 4, GestureThrowing = 5, GestureWarning = 6 };                                   // Gesture (the ones drawn so far)
	// U-71 (HANDOFF_Coordinator_To_Unreal_Ig_Living_City_Visuals row 2, CE-13335): HROT's GestureKind appended past the DPS enum's last (IdleLookAbout 10) -
	// PanicRun 11 (CE-13308: a civilian running clear of a blast, hands over his head), Treating 12 (the medic), PhoneCall 13 (CE-13333: a witness calling it in);
	// the gateway casts HROT's byte through ((D.Gesture)(byte)), so they arrive by HROT's numbers
	enum : uint8 { GesturePanicRun = 11, GestureTreating = 12, GesturePhoneCall = 13, GestureCuffed = 14 };
	enum : uint8 { GestureTalking = 15, GesturePointing = 16, GestureYelling = 17, GestureSitting = 18, GestureSittingTalking = 19 };   // U-104: the talk (gateway T-126, HROT's numbers)   // U-82: Cuffed (HROT CE-13375, the arrest)
	inline constexpr int32 PanicClips = 2;

	/** HROT's gait thresholds (LocomotionBlend: idle ≤ 0.1, walk 1.5, run ≥ 4.0 m/s) as discrete clips: the switch points, with
	 *  hysteresis so a speed on the line does not flicker */
	constexpr float IdleBelow = 0.06f, IdleStartAbove = 0.12f, RunAbove = 2.9f, WalkBelow = 2.6f;   // U-101 D: was 0.2 (creeping drawn as a sliding idle)
	/** the aim limits and timing (Hrot.Look UpperBody / PostureBlend, HumanGait.MaxAimTwist) */
	constexpr double MaxTwistDeg = 75.0, MaxPitchDeg = 35.0, AimTau = 0.12, MinAimDistance = 0.1;
	/** the shoulder above the feet when aimed: 1.31/1.8 of the 1.8 m body standing, 0.98/1.8 crouched (metres) */
	constexpr double ShoulderStanding = 1.31, ShoulderCrouched = 0.98;

	/** U-19h 20: a gait clip's play rate so the feet do not slide: the person's ground speed over the clip's own (the kit's WalkSpeed / RunSpeed / ...,
	 *  measured from the clips - scripts/unreal/hrot_kit_speeds.py). The floor is low (a slow walker's legs move slowly; the old floor 0.6 made a 0.5 m/s walker's
	 *  feet run at 1.2x the ground - sliding), the ceiling covers a sprint. */
	constexpr float MinGaitRate = 0.15f, MaxGaitRate = 2.5f;
	inline float GaitRate(float GroundSpeed, float ClipSpeed) { return FMath::Clamp(GroundSpeed / FMath::Max(ClipSpeed, 0.1f), MinGaitRate, MaxGaitRate); }

	enum class EGait : uint8 { Idle, Walk, Run };

	struct FIn
	{
		uint8 Stance = Standing, TargetStance = Standing, StanceFrom = Standing;
		double StanceChangedAt = 0;   // sim s; 0 = no transition stated
		float StanceSeconds = 0;
		uint8 Posture = AtEase, Held = HeldNone, Injury = InjuryOk, Gesture = 0;
		uint8 Fear = 0, Anger = 0;
		bool bCprNear = false;
		double StoneAt = 0, ThrownAt = 0;
		// U-86: PersonState.Action (ActionKind: 1 Embark, 2 Disembark) while ActionState Running (1), since when (sim s), and whether its target is a vehicle
		uint8 Action = 0, ActionState = 0; double ActionSince = 0; bool bActionOnVehicle = false; int32 ActionTargetId = 0;
		uint8 ActionSide = 0;   // U-86: the vehicle's side he boards / leaves by - FROM THE GATEWAY (asked: NOTE-2026-12-31-Unreal-Embark-Side); 0 = not sent ⇒ no car clip   // U-85: a stone came into his hand (Held None -> Throwable) / he threw it (an unarmed man's grenade-category Fire), sim s   // U-84: a treating medic's casualty (within 1.6 m) is down INCAPACITATED - CPR, not a dressing (the IG's own read of HROT's two people)   // U-83: PersonState.Fear / Anger in quarters (0 calm .. 4)
		bool bInSeat = false, bSeatExposed = false;
		double Now = 0;               // sim s
		float Speed = 0;              // m/s over the ground
		EGait LastGait = EGait::Idle; // the gait shown last frame (hysteresis)
		float YawRate = 0;            // U-76: deg/s his heading turns (+ = to his right), smoothed
		bool bLastTurning = false;    // U-76: the turn clip was shown last frame (hysteresis)
		// U-42 (DD-045): the crossing he is on - PersonState.LinkKind (0 Walk = none, 2 Climb, 5 Ladder; any other = not animated), its ends
		// (sim frame), start (sim s) and length; HROT moves his body along it, the look takes the pose and the clip from it
		uint8 LinkKind = 0;
		// U-89 (DD-053, gateway 775ee8f): a boarding crossing's door (PersonState.LinkOpeningId, 255 = none) and the vehicle's side of it
		// (LinkSide: 0 None, 1 Left, 2 Right); BoardRole = the clip the IG found for it (the boarding table + the vehicle), None = no clip
		uint8 LinkOpeningId = 255, LinkSide = 0;
		int32 LinkVehicleId = 0;   // U-89 b: PersonState.LinkVehicleId - the crossing's vehicle (0 = not sent: a replica before HROT CE-13433)
		FName BoardRole;
		float BoardRate = 1.f;   // the clip's length / HROT's LinkDuration
		FVector3d LinkFrom = FVector3d::ZeroVector, LinkTo = FVector3d::ZeroVector;
		double LinkStart = 0;
		float LinkDuration = 0;
		// U-43 (DD-045 §10): HROT's StanceStatus.Swimming - deeper than 1.2 m; his position is his HEAD on the water's surface
		bool bSwimming = false;
		// U-49 (DD-047): coming down - PersonState.DescentKind (0 None, 1 FastRope, 2 StaticLine, 3 FreeFall, 4 Ejection), DescentPhase
		// (0 Exit, 1 Grip, 2 Slide, 3 Brake, 4 FreeFalling, 5 Deploying, 6 Canopy, 7 Flare, 8 Landing, 9 Landed, 10 Falling), Canopy (0 none, 1 Round, 2 RamAir)
		uint8 DescentKind = 0, DescentPhase = 0, Canopy = 0;
		float CanopyOpenSeconds = 0;
		// U-69 (user 2026-12-29: the wounded lying, the stretcher): PersonState.CarryMode (0 None, 1 Carried, 2 Dragged, 3 Stretcher), when he went
		// down INCAPACITATED (sim s, the client's first sample of it; 0 = not down) and his entity id (a lying loop per man, not all in step)
		uint8 CarryMode = 0;
		double DownSince = 0;
		int32 EntityId = 0;
		// U-70 (user 2026-12-29: shocked people walk out of a blast scene before they drop; an injured walk; a trip; face down): PersonState.CivilianMode
		// (7 = Casualty) and HOW he went down - moving (he trips forward, then lies face down), prone (face down), or a casualty standing still
		// (he lowers himself onto his back: Idle To Situp played backwards)
		uint8 CivilianMode = 0;
		bool bDownMoving = false, bDownProne = false, bDownCasualty = false;
		// U-75 (user 2026-12-30: a man carrying another, the Mixamo pair Carry Walking / Being Carried): PersonState.CarryRole (CarryRole* below),
		// since when he has it (sim s) and when he stopped being Carried (sim s, 0 = not just put down)
		uint8 CarryRole = 0;
		uint8 DeadLying = 0;
		uint8 HeldLook = 0;
		double DrawAt = 0;   // U-81: when the pistol came into his hand (sim s; 0 = not seen drawn) - the draw clip plays from then
		double KnockedDownUntil = 0, KnockAt = 0;
		double DeadAt = 0;   // U-79: when he died (sim s; 0 = alive)   // U-78: PersonState.KnockedDownUntil (sim s; he is on his feet then) and when this knockdown began    // U-77: PersonState.HeldLook (0 Rifle, 1 Pistol, ...): what the weapon in his hands looks like   // U-76: died while lying down (LyingFaceUp / LyingFaceDown) - he stays as he lay; 0 = died otherwise
		double CarrySince = 0, PutDownAt = 0; uint8 PutDownRole = 0;   // PutDownRole: the role he had (Carried / Carrying) when it ended
	};
	inline constexpr uint8 CivCasualty = 7;
	inline constexpr uint8 CivRoutine = 1, CivAlarmed = 2, CivPanic = 3, CivProtest = 8, CivRiot = 9, CivGather = 12, CivWatch = 14;   // U-83 (CivilianMode)
	inline constexpr int32 TalkClips = 5;   // U-84: Talking 1-4 and Agreeing
	// U-85: the user's "pick from ground and Throw" - its pick-up up to PickThrowSplit (the stone in hand), the throw after it, PickThrowLen long (measured)
	// measured (S/crowdfix/frames.py on the mannequin's copy): 4.87 s; the right hand lowest (the stone picked up) at 0.97 s, back up by 1.70 s; the
	// release (its fastest move) at 2.35 s ⇒ the pick-up plays 0 .. PickThrowSplit and holds; the throw from PickThrowFrom (the release ~0.35 s after HROT's Fire)
	inline constexpr double PickThrowSplit = 1.70, PickThrowFrom = 2.0, PickThrowLen = 4.87;
	// U-86: surrender - the frame of "Waving both hands up" where both hands are up and still (measured), held
	inline constexpr float HandsUpFrame = 1.636f;   // measured: both hands 34 cm over the head, the least hand motion of the clip
	inline constexpr uint8 GestureHandsUp = 1, CivSurrender = 13;
	inline constexpr uint8 ActionEmbark = 1, ActionDisembark = 2, ActionRunning = 1;   // U-86
	// U-86 (user: "support entering and exiting from both sides by mirroring the animation"): which way each car clip moves him AS AUTHORED
	// (+1 = to his right, measured: the pelvis's travel in the clip) - he is mirrored when the car's door is on his other side
	// measured (S/crowdfix/carside.py, the seated man's facing = the car's forward): BOTH clips use a door on the car's RIGHT (Entering: the start
	// 177 cm to the seat's right; Exiting: the end 143 cm to the right) - a property of the assets; the gateway's ActionSide Left ⇒ mirrored
	inline constexpr uint8 CarClipDoorSide = 1;   // SideLeft - measured in the boarding lab (U-87): the Mixamo car clips are a LEFT-door entry (the earlier "right" read a left-handed frame as right-handed)
	inline constexpr uint8 SideLeft = 1, SideRight = 2;
	inline constexpr int32 ShockWalkClips = 3, MedicClips = 2;
	inline constexpr uint8 CarryStretcher = 3;
	// U-75: PersonState.CarryRole (DpsTypes: None, Carried, Dragged, OnStretcher, Carrying, Dragging, ...) and the Being Carried clip's parts,
	// measured on the clip (S/carry): carried in the arms over [0, CarriedLoopEnd) s, laid down over [CarriedLoopEnd, CarriedLayDownEnd) s
	inline constexpr uint8 CarryRoleCarried = 1, CarryRoleCarrying = 4;
	inline constexpr uint8 LyingFaceUp = 1, LyingFaceDown = 2;
	// U-81 (user 2026-12-31: crime scenes - "drawing pistol (see ybot Drawing Gun.fbx)"): the draw's length on the clip (measured), played once from DrawAt
	inline constexpr double PistolDrawSeconds = 2.0;   // RTG_Drawing_Gun: 2.0 s (measured)
	inline constexpr uint8 HeldLookPistol = 1;
	// U-78 (HROT CE-3930 / CE-3931, gateway T-118): KNOCKED DOWN - the user's "Getting Up - shocked" (7.6 s: face down dazed, pushed up 1.5-4.5 s, on his
	// feet at 5.0 s, unsteady to 7.6 s) timed so its 5.0 s mark is KnockedDownUntil; HROT holds a shocked man down >= 5.0 s, then 2.6 s stunned.
	// Under KnockMinSeconds a knockdown is drawn as the hit's stagger (no fall)
	// U-79 (user 2026-12-30: "Sleeping Idle is also quite good for dead soldiers after a death fall face down - now we use just one laying face down
	// posture and it is repetitive"): past the fall, a dead man (not one who died lying) settles - by his id - into the death clip's own end, or one of
	// two held frames of Sleeping Idle (Wounded.Unconscious)
	inline constexpr double DeadSettleSeconds = 3.0; inline constexpr float DeadSettleFrames[2] = { 0.f, 1.5f };
	inline constexpr double GetUpOnFeet = 5.0, GetUpEnd = 7.6, KnockMinSeconds = 2.5, KnockFallSeconds = 1.2;   // U-77: SimNetGateway HeldLook (Rifle = 0, Pistol = 1, ...)
	// U-76 (user 2026-12-30: the Mixamo "turn - weapon aimed" set, standing / crouching / prone x left / right): in-place step loops of ~1 s (measured:
	// the pelvis keeps its heading - HROT does the turning); shown while he stands still and turns faster than TurnOnDegPerSec (off under
	// TurnOffDegPerSec), one cycle per TurnClipDegPerSec
	// U-104 (user 2027-01-02: "the soldiers with rifle, when prone or when crouched ... are still not using the turning left-right animations ... driven
	// just by yaw"): measured in the lab - at 20 deg/s no stance stepped (the clips started only above 30), at 60 the crouch and prone turns played.
	// HROT's turns while aiming are slower - the clips now start at 12 deg/s (stop below 6), played at >= 0.6x
	inline constexpr float TurnOnDegPerSec = 12.f, TurnOffDegPerSec = 6.f, TurnClipDegPerSec = 90.f;
	inline constexpr float CarriedForwardCm = 20.f;   // the carried man's root ahead of his carrier's - U-98 (user, live twice: "the patient is still too far from his hands", "~1 meter way too far"): the lab's pelvis gap 91 cm at 80, 20 cm at 20, 45 cm (behind) at 0
	inline constexpr float CarriedLoopEnd = 0.9f, CarriedLayDownEnd = 7.5f;
	// U-75 b (user 2026-12-30: the Mixamo "Tender Placement" pair, carrier + carried, 9.27 s, one take): played from PlaceFrom (the walk-in before
	// the kneel cut: HROT has stopped him) to its end - kneel and lower 2-4 s, he lies still by 6.4 s, the carrier stands by 8.4 s (S/carry, measured).
	// The carried clip's root sits 20 cm further back against the carrier's hands than Being Carried's ⇒ PlacedForwardCm = CarriedForwardCm - 20
	inline constexpr float PlaceFrom = 1.8f, PlaceEnd = 9.25f, PlacedForwardCm = 0.f;   // measured 2026-12-30: pelvis 97 cm steady to 0.9 s, down to 16 cm by 4.2 s, still by 7.5 s
	inline constexpr int32 WoundedLyingClips = 7;   // Wounded.Lying.0 .. 6 (hrot_person_kit ROLES; U-70 added 6)
	inline constexpr double FallSeconds = 3.0;      // the fall (Dying / Death.<stance>) before he lies in a living loop
	inline constexpr uint8 LinkClimb = 2, LinkLadder = 5, LinkOverSide = 8;
	inline constexpr uint8 LinkEnterVehicle = 9, LinkExitVehicle = 10, LinkNoOpening = 255;   // U-89 (DD-053)

	// U-89: the boarding table - GENERATED from the boarding lab (scripts/unreal/hrot_board_table.py -> Private/HrotBoardClips.gen.inl):
	// per vehicle kit and opening, in or out, the clip's person-kit role and the man's BODY transforms in the vehicle's frame (Unreal cm, deg) -
	// standing (feet on the ground) and seated (hips on the cushion) - blended by the lab's keys [t, w] over the clip's own time
	struct FBoardRow
	{
		const TCHAR* Kit; int32 Opening; bool bEnter, bCuffed; const TCHAR* Role; float Length; bool bMirror;
		float Stand[3]; float StandYaw; float Seated[3]; float SeatedRot[3];   // roll, pitch, yaw
		int32 NumKeys; float Keys[4][2];
		float Hips[3];   // the seated hips in HROT's vehicle frame (m, +y left): HROT's seat point must lie there
		uint8 Side;      // 1 left, 2 right
	};
	// the row for this door, or null. A cuffed man takes the cuffed row when there is one, else the plain one; a plain man never a cuffed one
	HROTDPS_API const FBoardRow* BoardRow(const FString& Kit, int32 Opening, bool bEnter, bool bCuffed);

	// U-95 (user 2027-01-01: "we cannot have animation for every single vehicle type ... We can accept some visual artifacts"): a kit with no tuned
	// clips of its own BORROWS a tuned vehicle's, per door SLOT (FL 0, FR 1, RL 2, RR 3) - the donor's row, moved to HROT's seat point
	// (ResolveBoarding). A kit's door part for slot S is opening DoorSlotOpening + S, set from the wire opening of that NAME (OnTkbType)
	constexpr int32 DoorSlotOpening = 100;
	struct FBoardDonor { const TCHAR* Kit; const TCHAR* Donor[4]; int32 Opening[4]; };
	HROTDPS_API const FBoardDonor* BoardDonor(const FString& Kit);

	/** U-97 (user 2027-01-01: "It would be nice to have different weapon type which looks as what it should be"): the gun in his hands by HROT's
	 *  name for it - the active mount's WeaponMountDto.WeaponType (TkbType) - matched by keyword, case ignored ("M4_Carbine", "PKM_LMG", "SVD_DMR" ...).
	 *  Each model is converted barrel +X, up +Z, standing on z 0 (hrot_gltf_kit.py + gun_obj_fix.py); Grip = where the right hand holds it (cm). A
	 *  long gun is placed where the kit's rifle (Lyra's SK_Rifle: barrel +Y, its origin at the grip) sits, a pistol where the kit's 9 mm sits -
	 *  so every body's own hand offset holds every gun. None = the kit's own (an unnamed rifle keeps the Lyra rifle: the wire did not say) */
	struct FGunLook { const TCHAR* Name; const TCHAR* Keys[3]; const TCHAR* Mesh; FVector Grip; bool bPistol; };
	HROTDPS_API const FGunLook* GunLookFor(const FString& WeaponType);
	/** the gun's transform in the kit weapon's own frame (then the kit's WeaponOffset / PistolOffset puts it in the hand) */
	HROTDPS_API FTransform GunToKitWeapon(const FGunLook& G);
	// the seated weight (0 standing .. 1 seated) at the clip's time T, the lab's keys linearly
	HROTDPS_API float BoardWeight(const FBoardRow& R, float T);
	inline constexpr uint8 DescentNone = 0, DescentFastRope = 1, DescentStaticLine = 2, DescentFreeFall = 3, DescentEjection = 4;
	inline constexpr uint8 PhaseExit = 0, PhaseGrip = 1, PhaseSlide = 2, PhaseBrake = 3, PhaseFreeFalling = 4, PhaseDeploying = 5, PhaseCanopy = 6,
		PhaseFlare = 7, PhaseLanding = 8, PhaseLanded = 9, PhaseFalling = 10;

	struct FLook
	{
		FName Base;              // the body clip's role
		bool bLoops = true;      // false: plays once and holds its last frame (a death, a transition)
		FName Upper;             // the upper-body clip's role (None = none)
		bool bWeapon = false;    // the rifle in the hand
		bool bHidden = false;    // inside a vehicle
		bool bCanAim = false;    // the upper body may twist to the aim
		float BlendTime = 0.25f; // the crossfade into this look
		EGait Gait = EGait::Idle;
		uint8 Stance = Standing; // the stance drawn (the transition's target once it has begun)
		bool bTransition = false;// inside a stated stance transition
		double TransitionLeft = 0; // its seconds still to run
		bool bSwimming = false;  // U-43: in the water - his head at the entity's z (the body hangs below)
		bool bDescent = false;   // U-49: coming down (a rope, a canopy, a seat) - the base is HROT's phase's pose
		bool bCrossing = false;  // U-42: on a ladder / over a lip — CrossProgress 0..1 of HROT's crossing
		float CrossProgress = 0;
		bool bReverse = false;   // U-70: the base clip played BACKWARDS once from DownSince (Transition.LieDown = Idle To Situp reversed)
		// U-75: a WINDOW of the base clip [WinFrom, WinTo) (s; WinTo 0 = its end) played from sim time WinT0 - looped (bWinLoop) or once and held;
		// WinFrom < 0 = none. The carried casualty loops the first part of Being Carried, then plays its laying-down part once
		float WinFrom = -1.f, WinTo = 0.f; double WinT0 = 0; bool bWinLoop = false;
		float WinRate = 1.f;      // U-89: clip seconds per sim second (a boarding clip stretched to HROT's LinkDuration)
		bool bBoarding = false;   // U-89: getting in / out through a door - the world places him by the boarding table
		bool bPistol = false;    // U-77: the weapon drawn is the kit's PISTOL (HeldLook Pistol), not the rifle
		float TurnRate = 0.f;    // U-76: turning on the spot (deg/s, + = right) - the base is a Rifle.<stance>.TurnL/R loop played by this rate; 0 = not turning
	};

	HROTDPS_API EGait GaitOf(float Speed, EGait Last);
	/** the look for this frame */
	HROTDPS_API FLook Look(const FIn& In);
	/** `Role` with a fallback when the kit has no clip for it: Rifle.* → Unarmed.*, *.Run → *.Walk, a death → Death.Stand */
	HROTDPS_API FName Fallback(FName Role);
	/** the first role of Role's fallback chain (Role itself first) for which Has(role) is true, or NAME_None; never loops (a role already tried ends the chain) */
	template <typename THas> FName ResolveRole(FName Role, THas Has)
	{
		TArray<FName, TInlineAllocator<8>> Tried;
		for (; !Role.IsNone() && !Tried.Contains(Role); Role = Fallback(Role)) { if (Has(Role)) return Role; Tried.Add(Role); }
		return NAME_None;
	}

	/** the twist (deg, + = to the body's LEFT, the contract's sense) and pitch (deg, + = up) from `Feet` (m, ENU) with orientation `Body`
	 *  to `AimPoint`; false = no aim (under 0.1 m horizontally). Clamped to the limits. */
	HROTDPS_API bool Aim(const FVector3d& Feet, const FQuat4d& Body, uint8 Stance, const FVector3d& AimPoint, double& TwistDeg, double& PitchDeg);
	/** `Current` eased toward `Target` over `Dt` seconds with time constant `Tau` */
	HROTDPS_API double Ease(double Current, double Target, double Dt, double Tau = AimTau);
}
