// CE-4651 (U-19b) — THE SQUAD'S RADIO PLAYER: HROT's shouts, reports and orders as recorded voice lines (docs/designs/IG/DESIGN_IG_Squad_Radio.md).
//
// FVoiceCue is WHAT to say (made by HrotDps's pure HrotVoiceLines from an Utterance / Report / Order); this subsystem owns WHO HEARS and WHEN:
//   * ⭐ §9 (2026-12-12): a radio cue is radio procedure in the SPEAKER's own TTS voice (a folder per callsign):
//       radio/keyup → <me>/to_<addressee> → <me>/this_is → <me>/<line> [→ <me>/<more>…] → <me>/over|out → radio/squelch
//     and, when the addressee answers, 0.8 s later in ITS voice: radio/keyup → <to>/to_<me> → <to>/this_is → <to>/<answer> → <to>/out → radio/squelch.
//     Pieces play back to back (each carries the channel hiss); a line's variants come from a no-repeat bag (R-3)
//   * one transmission at a time per net, ≥ NetGap s between two on a net (R-4), ≤ 2 waiting (a full queue drops the LEAST URGENT, the oldest
//     of them); a speaker's world shouts ≥ 2 s apart; ≤ 3 voices at once
//   * WORLD = at the speaker, UHrotSoundscape::Falloff(5, 40) (HROT's VoiceRange); EARPIECE = 2-D at full level (the listener's own net)
// The clips come from UHrotSoundscape::Pick (the private pack in /Game/Hrot/AudioPro) — no second loader. FHrotVoiceSched is the pure
// queue / spacing logic (no audio, no world), railed alone (Hrot.Dps.Voice.Player).
#pragma once

#include "CoreMinimal.h"
#include "Subsystems/WorldSubsystem.h"
#include "HrotVoicePlayer.generated.h"

class UHrotSoundscape;

/** what to say; an empty Set = say nothing */
struct FVoiceCue
{
	FString Set;          // world: "vox/cmd_move" (the pack's shout); radio: the body's first line key, "rep_spot_squad" (in the speaker's folder)
	TArray<FString> More; // radio: further body lines, "spot_eq_mg", "spot_act_moving"
	bool bRadio = false;  // false = a shout in the world
	bool bOver = false;   // radio: ends "over" (an answer is expected), else "out"
	FString AnswerSet;    // radio: the addressee answers with this line key ("ack_move", "hq_ack"), 0.8 s after
	FString Callsign;     // radio: the speaker's callsign ("Anvil")
	FString ToCallsign;   // radio: the addressee's ("Viper Six" = the HQ)
	int32 ToId = 0;       // the addressee (a unit / net); 0 = HQ / nobody
	int32 Priority = 0;   // radio: who survives a full queue (contact / casualties 5 … sitrep 0)
	FString Why;          // U-19f: the HROT meaning, for the sound log ("Report Contact from unit 12", "man 31 Utterance CmdMove")
	bool IsEmpty() const { return Set.IsEmpty(); }
};

/** the pure queue / spacing rules — Now is injected */
struct HROTTERRAIN_API FHrotVoiceSched
{
	static constexpr int32 MaxWaiting = 2;
	static constexpr int32 MaxVoices = 3;
	static constexpr double ShoutGap = 2.0;
	static constexpr double NetGap = 6.0;   // R-4: seconds of quiet on a net between two transmissions

	int32 Dropped = 0;   // transmissions dropped from a full queue + shouts refused (spacing / the voice cap)

	/** queue a transmission on `Net`; when the queue overflows the LEAST URGENT waiting one (the oldest of them) is dropped: its token is
	 *  returned (else -1) */
	int32 Offer(int32 Net, int32 Token, int32 Priority = 0);
	/** the next transmission that may start at `Now`: a net not busy, quiet for NetGap, with something waiting, while fewer than MaxVoices are active */
	bool PopStartable(int32 ActiveVoices, double Now, int32& OutNet, int32& OutToken);
	/** the net's transmission ended at `Now` */
	void Finish(int32 Net, double Now);
	int32 Waiting(int32 Net) const;
	bool Busy(int32 Net) const;
	/** a world shout of `Speaker` at `Now`: false (and Dropped++) when he shouted < ShoutGap ago or MaxVoices are active; else it is recorded */
	bool AllowShout(int32 Speaker, double Now, int32 ActiveVoices);

	/** the clip sets of a transmission, in order (a step with a leading "+<seconds>/" is delayed that long first) - see the header comment;
	 *  a world shout = the line alone */
	static TArray<FString> BuildChain(const FVoiceCue& Cue);
	/** a callsign's clip folder: "Viper Six" -> "viper_six" */
	static FString Folder(const FString& Callsign);
	/** R-3: the next variant (1..N) from a shuffled bag that is refilled when empty, never the same as `Last` twice in a row */
	static int32 NextFromBag(TArray<int32>& Bag, int32 N, int32 Last, FRandomStream& Rng);
	/** the listener's earpiece: a radio cue from or to his own net (0 = he has none) */
	static bool IsEarpiece(const FVoiceCue& Cue, int32 NetId, int32 ListenerNet);

private:
	struct FWait { int32 Token = 0, Priority = 0; };
	struct FNet { bool bBusy = false; double FreeAt = -1e9; TArray<FWait> Waiting; };
	TMap<int32, FNet> Nets;
	TMap<int32, double> LastShout;
};

UCLASS()
class HROTTERRAIN_API UHrotVoicePlayer : public UTickableWorldSubsystem
{
	GENERATED_BODY()

public:
	static UHrotVoicePlayer* Get(const UObject* WorldContext);
	UFUNCTION(BlueprintCallable, Category = "HROT|Sound", meta = (WorldContext = "WorldContext"))
	static UHrotVoicePlayer* ForWorld(UObject* WorldContext) { return Get(WorldContext); }

	/** a cue heard from `SpeakerId` (a world shout's spacing key) on net `NetId` (the sender's unit: the queue key), at `At` (Unreal cm); `bEarpiece` = the
	 *  listener is on this net (2-D, full level) */
	void Play(const FVoiceCue& Cue, int32 NetId, int32 SpeakerId, const FVector& At, bool bEarpiece);

	/** ⭐ probes — the rails and the scene read these */
	UPROPERTY(VisibleAnywhere, BlueprintReadOnly, Category = "HROT|Sound") int32 Played = 0;          // clips started
	UPROPERTY(VisibleAnywhere, BlueprintReadOnly, Category = "HROT|Sound") int32 Transmissions = 0;   // transmissions / shouts started
	UPROPERTY(VisibleAnywhere, BlueprintReadOnly, Category = "HROT|Sound") int32 Dropped = 0;         // queue overflow, shout spacing, the voice cap
	UPROPERTY(VisibleAnywhere, BlueprintReadOnly, Category = "HROT|Sound") int32 Earpiece = 0;        // transmissions heard 2-D
	/** the last transmission's chain, "radio/beep > vox/sgt_cooper > vox/rep_losses > radio/squelch" */
	UPROPERTY(VisibleAnywhere, BlueprintReadOnly, Category = "HROT|Sound") FString LastChain;
	/** every clip started, in order (capped at 64) — a scene check reads the whole sequence */
	TArray<FString> PlayedLog;

	UFUNCTION(BlueprintCallable, Category = "HROT|Sound") FString Describe() const;
	/** every clip started, in order, "radio/beep > vox/sgt_brown > ..." (the last 64) */
	UFUNCTION(BlueprintCallable, Category = "HROT|Sound") FString PlayedText() const { return FString::Join(PlayedLog, TEXT(" > ")); }

	virtual void Tick(float DeltaTime) override;
	virtual TStatId GetStatId() const override;
	virtual bool IsTickableInEditor() const override { return true; }

private:
	struct FTx
	{
		FVoiceCue Cue; int32 NetId = 0, SpeakerId = 0; FVector At = FVector::ZeroVector; bool bEarpiece = false;
		TArray<FString> Chain; int32 Next = 0, DelayDone = -1; double NextAt = 0;
	};
	FHrotVoiceSched Sched;
	TMap<int32, FTx> Pending;   // by token: waiting for its net, or playing
	TArray<int32> Active;       // tokens playing
	int32 NextToken = 1;
	TMap<FString, TArray<int32>> Bags;   // R-3: per clip set, the variants not yet played this round
	TMap<FString, int32> LastVariant;
	FRandomStream BagRng{ 9203 };
	USoundBase* PickNoRepeat(UHrotSoundscape* Snd, const FString& Set);
	void StartTx(int32 Token, double Now);
	void Pump(double Now);
	void PlayClip(const FTx& T, const FString& Set, double& OutSeconds);
	/** the sched's Dropped mirrored into the probe */
	void Sync() { Dropped = Sched.Dropped; }
};
