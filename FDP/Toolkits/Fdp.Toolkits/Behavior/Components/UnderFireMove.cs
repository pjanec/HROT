using Fdp.Toolkit.Behavior.Components;
using System.Numerics;
using System.Runtime.InteropServices;
using Fdp.Core;

namespace Fdp.Toolkit.Behavior.Components
{
    /// <summary>Where a soldier's move under fire stands (AQ96 C).</summary>
    public enum UnderFirePhase : byte
    {
        /// <summary>On his way — the play's move, at the gait and speed the threat asks for.</summary>
        Moving = 0,
        /// <summary>Down: prone, the move halted, waiting for a lapse, cover from his half, or a cover point to crawl to.</summary>
        Down = 1,
        /// <summary>Crawling a step sideways before he rises — never up where he dropped.</summary>
        Shifting = 2,
        /// <summary>Crawling to a cover point near him; down again there.</summary>
        Crawling = 3,
        /// <summary>⭐ <c>CE-2363</c> (AQ102 R2-3) — pinned in the open with no cover near: a 2–4 m crawl sideways to the shooter; down again
        /// there.</summary>
        Scooting = 4,
    }

    /// <summary>
    /// ⭐⭐ <c>CE-2319</c> / <c>CE-2320</c> (AQ96, behaviors) — a soldier's move under fire, kept honest after the move is issued: stamped by the
    /// ONE move helper (<c>LocomotionMoveTo.Issue</c>, behaviors) and kept by <c>UnderFireMoveSystem</c> (the gait re-picked when the threat
    /// changes, the rush speed, the drop, the rise). Brain-local (NoScenario, never sent): the body learns it through the two components the
    /// brain already replicates, <c>StanceIntent</c> and <c>NavigationIntent</c>.
    /// ⭐ <see cref="HoldIntentId"/> is the one thing the move's executor reads: an intent the reflex wrote (a halt, a side step, a crawl) is
    /// not the play's move, so its result never ends the move — the play sees Running throughout.
    /// 📄 docs/blueprints/Architect_Question_96_Movement_Under_Fire.md §2a.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.UnderFireMove)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct UnderFireMove
    {
        /// <summary>The locomotion channel's move this tracks (its <c>ActionInstanceId</c>); 0 = none.</summary>
        public uint ActionInstanceId;
        /// <summary>The <c>NavigationIntent.IntentId</c> the reflex wrote, 0 = the intent is the move's own.</summary>
        public uint HoldIntentId;
        /// <summary>The gait the move was issued with (behaviors' <c>MoveGait</c>, as a byte).</summary>
        public byte Gait;
        /// <summary>1 = he was threatened when last checked (the gait and speed follow it).</summary>
        public byte Threatened;
        /// <summary>1 = he has crawled to cover since he went down (one crawl per drop).</summary>
        public byte Crawled;
        public UnderFirePhase Phase;
        /// <summary>The speed the play asked for (m/s) — the pace out of contact.</summary>
        public float AskedSpeed;
        /// <summary>Where the side step or the crawl goes.</summary>
        public Vector3 SubTarget;
        /// <summary>Sim time he went down / started the sub-move / last rose.</summary>
        public SimInstant DownSince, SubSince, UpSince;
        /// <summary>The time of the near miss or hit he last reacted to (so one round drops him once).</summary>
        public SimInstant ReactedFireAt;
        /// <summary>⭐ C3 — his half of the squad is covered by the other half's fire until then (stamped by the play that checks the gate).</summary>
        public SimInstant CoveredUntil;
        /// <summary>⭐ <c>CE-2343</c> (R-2066 C) — the way the cover he crawled to faces (toward its obstacle; zero = none).</summary>
        public Vector2 CoverFacing;
        /// <summary>⭐ <c>CE-2363</c> — sim time the fire first put him down on this drop (a scoot does not reset it; rising does).</summary>
        public SimInstant PinnedSince;
        /// <summary>⭐ <c>CE-2363</c> — how long (s) the side step, crawl or scoot in hand may take before he gives it up.</summary>
        public SimDuration SubSeconds;
        /// <summary>⭐ <c>CE-2363</c> — the scoots he has made on this drop (the side alternates, the seed moves on).</summary>
        public byte Scoots;
        /// <summary>⭐ <c>CE-2538</c> (R-2156) — 1 = he is RUSHING: a threatened move under way, on his feet (the reflex's Moving phase). Set by
        /// <c>UnderFireMoveSystem</c> each tick, cleared when the move ends or he goes down.</summary>
        public byte Rushing;
        /// <summary>⭐ <c>CE-2538</c> (R-2156) — 1 = he may fire on this rush: no friend near to cover him, or he is closing on the enemy (the
        /// assault through). Unaimed: his body keeps facing where he runs.</summary>
        public byte FiresOnTheRush;
        /// <summary>⭐ <c>CE-13015</c> (D-16; Squad Tactics §7.6.5) — 1 = this drop is a BOUND (up 3–5 s, exposed by his own knowledge ⇒ down): he rises
        /// again after 2–3 s even under fire. 0 = a reactive drop (a near miss), which keeps its own lapse rule.</summary>
        public byte Bounding;
        /// <summary>⭐ <c>CE-13015</c> — his last exposure answer for his own spot: 0 not known · 1 hidden from every known threat · 2 seen by one ·
        /// 3 no known threat (open ground decides).</summary>
        public byte Exposure;
        /// <summary>⭐ <c>CE-13015</c> — when his exposure was last asked (the ask is re-made every <c>ExposureAskSeconds</c>).</summary>
        public SimInstant ExposureAskedAt;
        /// <summary>⭐ <c>CE-13015</c> — the answer tick last read (an answered sensor is read once; its drop lands next tick).</summary>
        public uint ExposureTick;
        /// <summary>⭐ <c>CE-3810</c> (user: <i>"Crawl to it."</i>) — 1 = this move to cover would have kept him up in the fire longer than a rush, so he is PRONE and
        /// crawls it: the reflex leaves it alone (no drop, no bound, no rush, no re-stance) until the next move.</summary>
        public byte CoverCrawl;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-2538</c> (R-2156; user `2026-12-12`: "changing position in short fast runs not going slow like hell" · "unaimed shooting on the
    /// move if not having anyone to cover him … but still he does not aim much as he would be killed if moving slowly") — the ONE rule a man's
    /// weapon reads on a rush: between covers he does not fire (weapon down, full pace, he fires once there); a man with nobody to cover him,
    /// or one closing on the enemy, fires UNAIMED — his posture reads Ready, so the gait keeps him facing his way at full speed.
    /// </summary>
    public static class RushFire
    {
        /// <summary>He is rushing (<see cref="UnderFireMove.Rushing"/>).</summary>
        public static bool Rushing(Fdp.ModuleHost.Abstractions.ISimulationView view, Fdp.Core.Entity unit)
            => (view is not Fdp.Core.EntityRepository repo || repo.IsComponentTypeRegistered<UnderFireMove>())
               && view.HasComponent<UnderFireMove>(unit) && view.GetComponentRO<UnderFireMove>(unit).Rushing != 0;

        /// <summary>⭐ <c>CE-2538</c> — was SWITCHED OFF `2026-12-12` (user: "Okay, we can turn it off, Then rebuild it with 'covered = a stationary friend
        /// nearby'"): "covered" meant ANY friend within 30 m, moving or not, so a squad taking contact on the move held its fire entirely (📐 the final
        /// run: bounding-overwatch, ua-fire-distribution, uf-squad-under-fire, ia-area-clear, uf-corner-assault red; green with it off). The flags are
        /// still computed; the hold comes back when "covered" means a STATIONARY friend nearby.</summary>
        public static readonly bool HoldOnTheRush = true;   // ⭐ back ON with "covered = a stationary friend nearby" (UnderFire.FriendCovering)

        /// <summary>He is rushing and may not fire on this rush.</summary>
        public static bool HoldsFire(Fdp.ModuleHost.Abstractions.ISimulationView view, Fdp.Core.Entity unit)
            => HoldOnTheRush && Rushing(view, unit) && view.GetComponentRO<UnderFireMove>(unit).FiresOnTheRush == 0;
    }
}
