using Fdp.Toolkit.Behavior.Components;
using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Kernel;
using FDP.Eqs;
using Fdp.Core;
using Fdp.Toolkit.ScenarioRules.Actions;
using Fdp.Toolkit.Squad.Command;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Civilians;
using Fdp.Toolkit.Creatures;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Determinism;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Spatial.Eqs;
using Fdp.Toolkit.Tkb.Domain;
using Fhsm.Compiler;
using Fhsm.Compiler.Graph;
using Fhsm.Kernel.Attributes;
using Hrot.Map.Definitions.Behavior;
using Hrot.MuscleCharacter.Animation.Stance;
using Fdp.Toolkit.Behavior.Diagnostics;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-2235</c> (civilians CIV-1, CV-3, R-3013; 📄 docs/DESIGN_Civilians_And_Crowd_Control.md §2.2, §5d) — <c>CivilianHsm</c>, a
    /// civilian's ONE behaviour. Slice 1: <b>Routine</b> (he wanders about his home, lingering), <b>Alarmed</b> (what he heard frightened
    /// him: he stops and crouches until his fear fades) and <b>Casualty</b> (wounded: he lies where he fell). His fear is
    /// <see cref="CivilianState.Fear"/>, raised by <see cref="CivilianFearSystem"/> from what he hears; this machine only reads it.
    /// ⭐ <c>CE-2236</c> (CV-7, R-4035; §5e): <b>Panic</b> (he runs from the fright and looks for a building he can enter —
    /// <see cref="FindEnterableShelter"/>), <b>Shelter</b> (he runs in through a door that is not locked), <b>Inside</b> (he hides a while,
    /// then deletes himself — he is gone from every node) and <b>Cower</b> (no shelter in reach: he crouches where he is, cowering, until
    /// the fear falls below panic). Protest and riot are states of this same machine in the later slices (CE-2240, CE-2238).
    /// ⭐ <c>CE-2237</c> (CV-5; §5f): <b>Gather</b> — calm, he walks over to an incident (a person hurt nearby,
    /// <see cref="CivilianState.Focus"/>, found by <see cref="CrowdSystem"/>) and stands looking on, on a ring round it; walking there is
    /// what makes the onlookers one crowd.
    /// ⭐ <c>CE-2240</c> (CV-13; §5g): <b>Protest</b> — told to protest at a point, he stands on a ring round it, milling, his fist raised
    /// or a sign held (<see cref="Gestures"/>, replicated — every map draws it); only fear past panic ends it.
    /// </summary>
    public static class CivilianBehavior
    {
        public const float DefaultWanderRadius = 12f;
        public const float DefaultWalkSpeed = 1.4f;
        public const float DefaultPauseMinSeconds = 3f;
        public const float DefaultPauseMaxSeconds = 10f;
        public const float DefaultAlarmAt = 0.3f;
        public const float DefaultCalmBelow = 0.1f;
        public const float DefaultPanicAt = 0.6f;
        public const float DefaultPanicSpeed = 3.5f;
        public const float DefaultShelterSearchRadius = 80f;
        public const float DefaultFleeMetres = 20f;
        public const float DefaultHideMinSeconds = 60f;
        public const float DefaultHideMaxSeconds = 180f;
        /// <summary>How long a panicking man waits for the shelter query's answer before he cowers instead (s).</summary>
        public const float ShelterWaitSeconds = 3f;
        /// <summary>The site his shelter query lives under (one EQS child sensor per site).</summary>
        public const int ShelterSite = 0x22360001;
        /// <summary>⭐ <c>CE-13313</c> — the collection-point ask's child-sensor site.</summary>
        public const int CollectionSite = 0x13313001;
        /// <summary>⭐ <c>CE-13313</c> (SD-5 / SD-3) — a walking wounded's pace (m/s), the collection point's search radius and the clear-of-blast distance (m).</summary>
        public const float DefaultWoundedWalkSpeed = 0.8f, DefaultCollectionSearchMetres = 300f, DefaultClearOfBlastMetres = 60f;
        /// <summary>⭐ <c>CE-13312</c> (SD-1 / SD-2) — the freeze share and the drop after a blast (s).</summary>
        public const float DefaultFreezeShare = 0.2f, DefaultDropMinSeconds = 2f, DefaultDropMaxSeconds = 4f;

        /// <summary>⭐ <c>CE-13333</c> (PL-8, WC-1) — the witness call: he must have heard the blast from within 150 m, and he phones after his own 20–90 s of shock.</summary>
        /// <summary>⭐⭐ <c>CE-13372</c> — how near a man must be to SEE something worth phoning (m). ⚠ Much shorter than the heard radius: a bang
        /// carries 150 m, a man going down does not. ⛔ 0 turns the seen cue off for that civilian.</summary>
        /// ⛔⛔ A CONSTANT, NOT A PER-CIVILIAN FIELD, and that is measured, not a preference: <c>CivilianParams</c> rides in the
        /// 256-byte blackboard, and adding one float to it broke <c>CE13312_AFrozenMan_CowersAfterTheDrop_NeverPanics</c> — ⭐ with the new cue arm
        /// DISABLED and the stamper restored to its original shape, which is what proved the STRUCT was the cause and not the logic.
        /// ⚠ So a civilian cannot yet be authored with his own seen radius; if that is ever wanted it needs room in the blackboard, not another field.</summary>
        public const float WitnessSeenWithinM = 25f;

        public const float DefaultWitnessHeardWithinM = 150f, DefaultCallAfterMinSeconds = 20f, DefaultCallAfterMaxSeconds = 90f;

        /// <summary>⭐ <c>CE-13333</c> (WC-4) — how long he STANDS THERE TALKING (s). ⚠ Not cosmetic: the call was one tick long, so no map or IG ever saw the phone
        /// — 📐 measured on `pl-witness`, the gesture row could not hold.</summary>
        public const float CallSecondsDefault = 8f;
        /// <summary>⭐ <c>CE-13312</c> — a heard blast is fresh this long (s): the drop's entry window.</summary>
        public const double BlastFreshSeconds = 0.5;
        public const float CrouchSeconds = 0.4f;
        public const float FallSeconds = 0.8f;
        // ⭐ CE-2240 — the protest (§5g)
        public const float ProtestRingMetres = 8f, ProtestRingJitterMetres = 7f, MillMetres = 3f, MillSpeed = 0.8f;
        public const float MillMinSeconds = 8f, MillMaxSeconds = 15f, FistMinSeconds = 3f, FistMaxSeconds = 6f, RestMinSeconds = 2f, RestMaxSeconds = 5f;
        /// <summary>The share of protesters who carry a sign the whole protest.</summary>
        public const float SignShare = 0.4f;
        // ⭐ CE-2238 — the riot (§5i)
        public const float DefaultRiotAt = 0.6f;
        /// <summary>How far a rioter looks for a forces person to go for, m.</summary>
        public const float RiotReachMetres = 30f;
        /// <summary>How fast a rioter closes, m/s (a jog).</summary>
        public const float RiotSpeed = 2.5f;
        /// <summary>How often a rioter looks again for the nearest forces person, s.</summary>
        public const float RiotLookSeconds = 1f;
        /// <summary>⭐ <c>CE-2238</c> part 2 (§5i.2) — a stone is thrown at a forces person between these ranges (m); closer, he uses his fist.</summary>
        public const float ThrowMinMetres = 4f, ThrowMaxMetres = 20f;
        /// <summary>⭐ <c>CE-2238</c> part 2 — one stone every this many seconds.</summary>
        public const float ThrowCooldownSeconds = 3f;
        /// <summary>⭐ <c>CE-2238</c> part 2 — the bend for stones at a stone source (s), crouched (AW-8's 1.5 s).</summary>
        public const float BendSeconds = 1.5f;
        /// <summary>⭐ <c>CE-2241</c> ① — a surrendered man lowers his hands after this long with nobody covering him (s).</summary>
        public const float SurrenderHoldSeconds = 5f;
        /// <summary>⭐ <c>CE-2248</c> (§5n HD-1) — the share of his Routine pauses he takes his phone out for.</summary>
        public const float PhoneShare = 0.3f;
        /// <summary>⭐ <c>CE-7030</c> / <c>CE-7031</c> (City Battle §3c) — watching: no nearer than this (m; a bold man's own); a hearing this
        /// fresh (s) keeps him watching; the default film share; a bold man's alarm is this many times the ordinary.</summary>
        public const float WatchMinMetres = 150f, BoldWatchMinMetres = 50f, DefaultFilmShare = 0.4f, BoldAlarmFactor = 2f;
        public const double WatchFreshSeconds = 20.0;

        [StructLayout(LayoutKind.Sequential)]
        public struct CivilianParams
        {
            public float WanderRadius, WalkSpeed;
            public SimDuration PauseMinSeconds, PauseMaxSeconds;
            public float AlarmAt, CalmBelow;
            // ⭐ CE-2236
            public float PanicAt, PanicSpeed, ShelterSearchRadius, FleeMetres;
            public SimDuration HideMinSeconds, HideMaxSeconds;
            // ⭐ CE-2240
            public Vector3 ProtestAt;
            public byte HasProtest;
            // ⭐ CE-2238
            public byte Instigator;
            public float RiotAt;
            // ⭐ CE-2241 ② (§5m PV-3)
            public float Attitude;
            /// <summary>⭐ <c>CE-7030</c> / <c>CE-7031</c> — 0 = watching off.</summary>
            public float WatchMaxMetres, FilmShare, BoldShare;
            /// <summary>⭐ <c>CE-13313</c> (SD-3 / SD-5) — the walking wounded: his pace, how far a collection point is looked for, and how far from the
            /// fright he walks when there is none.</summary>
            public float WoundedWalkSpeed, CollectionSearchMetres, ClearOfBlastMetres;
            /// <summary>⭐ <c>CE-13312</c> (SD-1 / SD-2) — the share of civilians who freeze instead of fleeing, and how long a man lies flat after a blast.</summary>
            public float FreezeShare, DropMinSeconds, DropMaxSeconds;

            /// <summary>⭐ <c>CE-13333</c> (PL-8, WC-1 / WC-2; 📄 docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §9) — the WITNESS CALL: how near the blast he must have
            /// been to call it in (m; 0 ⇒ he never calls), and the shock before he does (s, a seeded span per man).</summary>
            public float WitnessHeardWithinM;
            public SimDuration CallAfterMinSeconds, CallAfterMaxSeconds;

        }

        /// <summary>⭐ <c>CE-13312</c> — the drop after a blast: when he gets up again (0 = not dropping).</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct DropState
        {
            public SimInstant Until;
            /// <summary>The highest fear he reached while down — what he gets up with (fear fades while he lies flat; the blast's fright does not).</summary>
            public float Peak;
        }

        /// <summary>⭐ <c>CE-13313</c> (§21.2) — the walking wounded's memory: the collection-point ask (made once), its answer and the walk to it.</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct WoundedState
        {
            public EqsSensorHandle Sensor;
            public SimInstant Since;
            public byte Asked, Answered, Moving, Arrived;
            public Vector3 Goal;
            /// <summary>⭐ <c>CE-13361</c> — 1 once a medic has sent him to the collection point (he asks again once, never on every call).</summary>
            public byte Told;
            /// <summary>⭐ <c>CE-15056</c> — a medic has claimed him (1: he stays where he is), the ambulance he was told to get into, his way there, and when he looks again.</summary>
            public byte Claimed;
            public Entity Ambulance;
            public EmbarkNodeParams Board;
            public SimInstant NextLookAt;
            /// <summary>⭐ <c>CE-13470</c> — he sits hurt in a car: since when, and his way out of it.</summary>
            public SimInstant SeatedSince;
            /// <summary>The car he has got out of: he waits beside the road there.</summary>
            public Entity LeftCar;
            public DisembarkNodeParams Out;
        }

        /// <summary>⭐ <c>CE-15056</c> — how often a hurt man looks whether a medic comes for him (s), and his pace to the ambulance (m/s).</summary>
        public const float LookForMedicSeconds = 0.5f, ToAmbulanceMps = 1.2f;

        /// <summary>⭐ <c>CE-2238</c> — the rioter's working memory: the forces person he goes for, the point he last ran at, his blow's clock.</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct RiotState
        {
            public Entity Target;
            public byte Moving;
            public Vector3 Goal;
            public SimInstant NextLookAt, NextStrikeAt;
            public SimInstant NextThrowAt;   // ⭐ CE-2238 part 2
            public SimInstant BendUntil;     // ⭐ CE-2238 part 2 — 0 = not bending
            public Entity Pickup;        // ⭐ CE-2238 part 3 (§5i.3) — the lying throwable he goes for, Null = none
        }

        /// <summary>⭐ <c>CE-2241</c> ① — when someone last covered him (sim seconds).</summary>
        public struct SurrenderState
        {
            public SimInstant CoveredAt;
        }

        /// <summary>⭐ <c>CE-2236</c> — the panic's working memory, shared by Panic, Shelter and Inside: the shelter query, its answer,
        /// the run to it and the hide time.</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct PanicState
        {
            public EqsSensorHandle Sensor;
            public SimInstant Since;
            public byte Answered, Found, Moving, Arrived, Failed, Deleted, Occupant;   // ⭐ CE-2337 Occupant — panicked already indoors (fits the padding before Shelter)
            /// <summary>⭐ <c>CE-13404</c> — his flight move is issued (the last byte of the padding before Shelter: the size is unchanged).</summary>
            public byte Fled;
            public Vector3 Shelter;
            public SimInstant HideUntil;
            /// <summary>⭐ <c>CE-13419</c> — his way out of the car he sits in.</summary>
            public DisembarkNodeParams Out;
            /// <summary>⭐ <c>CE-13481</c> — frightened in the water: 1 he makes for the shore (<see cref="Shelter"/>), 2 he is out of it, or cannot get there.</summary>
            public byte Ashore;
        }

        /// <summary>⭐ <c>CE-2240</c> — the protester's working memory: his spot on the ring, when he steps again, and his gesture's clock.</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct ProtestState
        {
            public byte Started, Moving, Sign, FistUp;
            public int Steps;
            public Vector3 Spot;
            public SimInstant NextMillAt, NextGestureAt;
        }

        /// <summary>⭐ <c>CE-13320</c> — the dispersal a policeman's WARNING started: where he was told to go away from, and when.</summary>
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        public struct DisperseState
        {
            /// <summary>Where the warning came from; valid when <see cref="Has"/> is 1.</summary>
            public System.Numerics.Vector3 From;
            public byte Has;
            /// <summary>When he was last warned — a fresh warning restarts the clock.</summary>
            public SimInstant Since;
        }

        /// <summary>⭐ <c>CE-2237</c> — the onlooker's working memory: the ring point he walks to round <see cref="FocusAt"/>.</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct GatherState
        {
            public byte Moving, Arrived;
            public Vector3 Target, FocusAt;
        }

        /// <summary>⭐ <c>CE-13395</c> — the way to his own bag, lying on the ground.</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct FetchState
        {
            public Entity Bag;
            public byte Moving, Asked;
        }

        /// <summary>⭐ <c>CE-13405</c> — where his talk stands.</summary>
        public enum TalkPhase : byte { Start = 0, Seek = 1, Over = 2, Out = 3, Chat = 4, Goodbye = 5 }

        /// <summary>⭐ <c>CE-13405</c> (docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §10) — his talk: whether he talks at all, and the one under way.</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct TalkState
        {
            /// <summary>The chance, per <see cref="TalkSlotSeconds"/>, that he wants to talk while he stands (0 = never; authored <c>talkShare</c>).</summary>
            public float Share;
            public byte Phase;
            /// <summary>His place in the talk (where he walks to, and stands).</summary>
            public Vector3 Anchor;
            public SimInstant Until;
            public SimInstant LastEnded;
        }

        /// <summary>⭐ <c>CE-13406</c> — where his sit on a bench stands.</summary>
        public enum BenchPhase : byte { Ask = 0, Walk = 1, Settle = 2, Sit = 3, Over = 4 }

        /// <summary>⭐ <c>CE-13406</c> (docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §11) — whether he sits on benches, and the sit under way.</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct BenchState
        {
            /// <summary>The chance, per <see cref="BenchSlotSeconds"/>, that he wants to sit while he stands (0 = never).</summary>
            public float Share, TalkShare, MinSeconds, MaxSeconds, SearchM;
            public byte Phase, Asked;
            public EqsSensorHandle Sensor;
            /// <summary>The seat place he claimed, and the point in front of it.</summary>
            public Vector3 Seat, Front;
            public SimInstant Until, LastEnded;
            /// <summary>⭐ Seated talk: 0 none, 1 looking for somebody on the bench, 2 talking; and until when (seeking / talking / before the next one).</summary>
            public byte Talking;
            public SimInstant TalkUntil;
        }

        /// <summary>The routine's working memory: walking to <see cref="Target"/>, or lingering until <see cref="PauseUntil"/>.</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct RoutineState
        {
            public byte Walking;
            public int Legs;
            public SimInstant PauseUntil;
            public Vector3 Target;
        }

        [StructLayout(LayoutKind.Sequential)]
        /// <summary>⭐ <c>CE-13333</c> (PL-8, WC-1) — the witness call: when this man's shock is over (0 = he is not due to call), and whether he has called.</summary>
        public struct CallState
        {
            public SimInstant Due;
            public byte Called;
            /// <summary>⭐ WC-4 — when he puts the phone down (0 = he has not picked it up).</summary>
            public SimInstant Until;
        }

        public struct CivilianBlackboard
        {
            public CivilianParams Params;
            public CallState Call;   // ⭐ CE-13333
            public RoutineState Routine;
            public PanicState Panic;   // ⭐ CE-2236
            public GatherState Gather;   // ⭐ CE-2237
            public DisperseState Disperse;   // ⭐ CE-13320
            public ProtestState Protest;   // ⭐ CE-2240
            public RiotState Riot;   // ⭐ CE-2238
            public SurrenderState Surrender;   // ⭐ CE-2241
            public WoundedState Wounded;   // ⭐ CE-13313
            public DropState Drop;   // ⭐ CE-13312
            public FetchState Fetch;   // ⭐ CE-13395
            public TalkState Talk;   // ⭐ CE-13405 — appended, so no byte before it moves
            public BenchState Bench;   // ⭐ CE-13406
            public TaxiRideState Taxi;   // ⭐ CE-13444 — appended last
        }

        public static CivilianParams Defaults() => new CivilianParams
        {
            WanderRadius = DefaultWanderRadius, WalkSpeed = DefaultWalkSpeed,
            PauseMinSeconds = DefaultPauseMinSeconds, PauseMaxSeconds = DefaultPauseMaxSeconds,
            AlarmAt = DefaultAlarmAt, CalmBelow = DefaultCalmBelow,
            PanicAt = DefaultPanicAt, PanicSpeed = DefaultPanicSpeed, ShelterSearchRadius = DefaultShelterSearchRadius,
            FleeMetres = DefaultFleeMetres, HideMinSeconds = DefaultHideMinSeconds, HideMaxSeconds = DefaultHideMaxSeconds,
            RiotAt = DefaultRiotAt,
            WoundedWalkSpeed = DefaultWoundedWalkSpeed, CollectionSearchMetres = DefaultCollectionSearchMetres, ClearOfBlastMetres = DefaultClearOfBlastMetres,
            FreezeShare = DefaultFreezeShare, DropMinSeconds = DefaultDropMinSeconds, DropMaxSeconds = DefaultDropMaxSeconds,
            WitnessHeardWithinM = DefaultWitnessHeardWithinM,   // ⭐ CE-13333
            CallAfterMinSeconds = (SimDuration)DefaultCallAfterMinSeconds, CallAfterMaxSeconds = (SimDuration)DefaultCallAfterMaxSeconds,
        };

        /// <summary>⭐ The defaults, then the authored values — a zero field keeps its default (a TKB-started civilian authors nothing).</summary>
        [BehaviorResolver(BehaviorNames.CivilianHsm)]
        public static void Resolve(in CivilianParamsJsonDto authored, ref CivilianBlackboard block, EntityRepository world, Entity self)
        {
            var p = Defaults();
            if (authored.WanderRadius > 0f) p.WanderRadius = authored.WanderRadius;
            if (authored.WalkSpeed > 0f) p.WalkSpeed = authored.WalkSpeed;
            if (authored.PauseMinSeconds > 0f) p.PauseMinSeconds = authored.PauseMinSeconds;
            if (authored.PauseMaxSeconds > 0f) p.PauseMaxSeconds = authored.PauseMaxSeconds;
            if (p.PauseMaxSeconds < p.PauseMinSeconds) p.PauseMaxSeconds = p.PauseMinSeconds;
            if (authored.AlarmAt > 0f) p.AlarmAt = authored.AlarmAt;
            if (authored.CalmBelow > 0f) p.CalmBelow = authored.CalmBelow;
            if (authored.PanicAt > 0f) p.PanicAt = authored.PanicAt;
            if (authored.PanicSpeed > 0f) p.PanicSpeed = authored.PanicSpeed;
            if (authored.ShelterSearchRadius > 0f) p.ShelterSearchRadius = authored.ShelterSearchRadius;
            if (authored.HideMinSeconds > 0f) p.HideMinSeconds = authored.HideMinSeconds;
            if (authored.HideMaxSeconds > 0f) p.HideMaxSeconds = authored.HideMaxSeconds;
            if (p.HideMaxSeconds < p.HideMinSeconds) p.HideMaxSeconds = p.HideMinSeconds;
            if (authored.Protest) { p.ProtestAt = authored.ProtestAt; p.HasProtest = 1; }   // ⭐ CE-2240
            if (authored.Instigator) p.Instigator = 1;   // ⭐ CE-2238
            if (authored.RiotAt > 0f) p.RiotAt = authored.RiotAt;
            p.Attitude = Math.Clamp(authored.Attitude, -1f, 1f);   // ⭐ CE-2241 ② — 0 (the default) is a real value
            p.WatchMaxMetres = Math.Max(0f, authored.WatchMaxMetres);                                       // ⭐ CE-7030
            p.FilmShare = authored.FilmShare > 0f ? Math.Clamp(authored.FilmShare, 0f, 1f) : DefaultFilmShare;
            p.BoldShare = Math.Clamp(authored.BoldShare, 0f, 1f);                                           // ⭐ CE-7031
            // ⭐ CE-13333 (WC-1) — the witness call's three numbers, authorable like the rest; a NEGATIVE radius switches it off
            if (authored.WitnessHeardWithinM != 0f) p.WitnessHeardWithinM = MathF.Max(0f, authored.WitnessHeardWithinM);
            if (authored.CallAfterMinSeconds > 0f) p.CallAfterMinSeconds = (SimDuration)authored.CallAfterMinSeconds;
            if (authored.CallAfterMaxSeconds > 0f) p.CallAfterMaxSeconds = (SimDuration)authored.CallAfterMaxSeconds;
            if ((double)p.CallAfterMaxSeconds < (double)p.CallAfterMinSeconds) p.CallAfterMaxSeconds = p.CallAfterMinSeconds;
            float talk = Math.Clamp(authored.TalkShare, 0f, 1f), sitLow = authored.BenchMinSeconds > 0f ? authored.BenchMinSeconds : DefaultBenchMinSeconds;
            block = new CivilianBlackboard
            {
                Params = p, Talk = { Share = talk },   // ⭐ CE-13405
                Bench = { Share = Math.Clamp(authored.BenchShare, 0f, 1f), TalkShare = talk, MinSeconds = sitLow,   // ⭐ CE-13406
                          MaxSeconds = MathF.Max(sitLow, authored.BenchMaxSeconds > 0f ? authored.BenchMaxSeconds : DefaultBenchMaxSeconds),
                          SearchM = authored.BenchSearchM > 0f ? authored.BenchSearchM : DefaultBenchSearchM },
                Taxi = { Share = Math.Clamp(authored.TaxiShare, 0f, 1f),   // ⭐ CE-13444
                         MinMetres = authored.TaxiMinMetres > 0f ? authored.TaxiMinMetres : TaxiRide.DefaultMinMetres, MaxMetres = authored.TaxiMaxMetres > 0f ? authored.TaxiMaxMetres : TaxiRide.DefaultMaxMetres },
            };
        }

        /// <summary>📄 §5d / §5e / §5f: Routine ⇄ Alarmed on his fear; Routine ⇄ Gather on an incident nearby (fear first); Alarmed ⇒ Panic past <c>PanicAt</c>; Panic ⇒ Shelter (a building he can
        /// enter) or Cower (none); Shelter ⇒ Inside on arrival (or Cower when the way fails); Cower ⇒ Alarmed once his fear falls below
        /// panic. Wounded ⇒ Casualty from every state but Inside, first (priority) — a frightened wounded man lies down. Casualty and
        /// Inside have no way out (Inside ends in his deletion).</summary>
        [Behavior(BehaviorNames.CivilianHsm, Classes = new[] { "Civilian" } /* CE-6558 */, Params = typeof(CivilianParamsJsonDto), Categories = BehaviorCategory.Civilian)]
        [HsmDefinition(BehaviorNames.CivilianHsm, Curated = true, Group = "Library/Crowd and surrender", ParamsType = typeof(CivilianBlackboard))]
        public static StateMachineGraph BuildCivilianMachine()
        {
            var builder = new HsmBuilder("CivilianHsm_HSM");
            var routine = builder.State("Routine").Initial()
                .Activity<CivilianBlackboard, CivilianParams, RoutineState>(bb => bb.Params, bb => bb.Routine, Routine);
            var alarmed = builder.State("Alarmed")
                .Activity<CivilianBlackboard, CivilianParams>(bb => bb.Params, Alarmed);
            var panic = builder.State("Panic")
                .Activity<CivilianBlackboard, CivilianParams, PanicState>(bb => bb.Params, bb => bb.Panic, Panic);
            var shelter = builder.State("Shelter")
                .Activity<CivilianBlackboard, CivilianParams, PanicState>(bb => bb.Params, bb => bb.Panic, Shelter);
            var inside = builder.State("Inside")
                .Activity<CivilianBlackboard, CivilianParams, PanicState>(bb => bb.Params, bb => bb.Panic, Inside);
            var cower = builder.State("Cower")
                .Activity<CivilianBlackboard, CivilianParams>(bb => bb.Params, Cower);
            builder.State("Casualty")
                .Activity<CivilianBlackboard, CivilianParams, WoundedState>(bb => bb.Params, bb => bb.Wounded, Casualty);
            var watch = builder.State("Watch")   // ⭐ CE-7030
                .Activity<CivilianBlackboard, CivilianParams>(bb => bb.Params, Watch);
            var gather = builder.State("Gather")
                .Activity<CivilianBlackboard, CivilianParams, GatherState>(bb => bb.Params, bb => bb.Gather, Gather);
            var protest = builder.State("Protest")
                .Activity<CivilianBlackboard, CivilianParams, ProtestState>(bb => bb.Params, bb => bb.Protest, Protest);
            var riot = builder.State("Riot")
                .Activity<CivilianBlackboard, CivilianParams, RiotState>(bb => bb.Params, bb => bb.Riot, Riot);   // ⭐ CE-2238
            var surrender = builder.State("Surrender")
                .Activity<CivilianBlackboard, CivilianParams, SurrenderState>(bb => bb.Params, bb => bb.Surrender, Surrender);   // ⭐ CE-2241
            var calling = builder.State("Calling")   // ⭐ CE-13333 (PL-8, WC-1)
                .Activity<CivilianBlackboard, CivilianParams, CallState>(bb => bb.Params, bb => bb.Call, Calling);
            var dispersing = builder.State("Dispersing")   // ⭐ CE-13320
                .Activity<CivilianBlackboard, CivilianParams, DisperseState>(bb => bb.Params, bb => bb.Disperse, Dispersing);
            var drop = builder.State("Drop")   // ⭐ CE-13312
                .Activity<CivilianBlackboard, CivilianParams, DropState>(bb => bb.Params, bb => bb.Drop, Drop);

            var fetch = builder.State("Fetch")   // ⭐ CE-13395
                .Activity<CivilianBlackboard, CivilianParams, FetchState>(bb => bb.Params, bb => bb.Fetch, Fetch);
            var talk = builder.State("Talk")   // ⭐ CE-13405 — declared LAST (no state id moves); it carries every way out his routine has
                .Activity<CivilianBlackboard, CivilianParams, TalkState>(bb => bb.Params, bb => bb.Talk, Talk);
            var bench = builder.State("Bench")   // ⭐ CE-13406 — declared LAST (no state id moves); it carries every way out Talk has
                .Activity<CivilianBlackboard, CivilianParams, BenchState>(bb => bb.Params, bb => bb.Bench, Bench);
            var taxi = builder.State("Taxi")   // ⭐ CE-13444 — declared LAST (no state id moves)
                .Activity<CivilianBlackboard, CivilianParams, TaxiRideState>(bb => bb.Params, bb => bb.Taxi, TaxiRide.Ride);
            var ashore = builder.State("SwimAshore")   // ⭐ CE-13481 — declared LAST (no state id moves)
                .Activity<CivilianBlackboard, CivilianParams, PanicState>(bb => bb.Params, bb => bb.Panic, SwimAshore);

            foreach (var s in new[] { routine, alarmed, panic, shelter, cower, gather, protest, riot, surrender, watch, drop, fetch, talk, bench, taxi, ashore })
            {
                s.On(0).GoTo("Casualty").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, Wounded).Polled().Priority(2);
                // ⭐⭐ CE-13333 (PL-8, WC-1) — WHEREVER HE IS, when his call is due he makes it. 📐 Measured on living-town (CE-15037): per-STATE
                //   edges never fire, because a man leaves every state that carries one long before his 20–90 s of shock is over. Casualty keeps
                //   Priority(2), so a man who is DOWN still never phones; `Calling` is not in this list, so the call never restarts on itself.
                s.On(0).GoTo("Calling").Guard<CivilianBlackboard, CivilianParams, CallState>(bb => bb.Params, bb => bb.Call, WitnessDue).Polled().Priority(1);
            }
            // ⭐ CE-15049 — hidden in a building he phones from in there too (📐 pl-witness: he never called and was then taken out of the world); after it he is alarmed, no longer hiding
            inside.On(0).GoTo("Calling").Guard<CivilianBlackboard, CivilianParams, CallState>(bb => bb.Params, bb => bb.Call, WitnessDue).Polled().Priority(1);
            // ⭐ CE-2241 ① (§5h.3) — a man who committed a hostile act raises his hands while the forces cover him: ahead of every other
            //    way out (a wound still wins, priority 2)
            foreach (var s in new[] { routine, alarmed, panic, shelter, cower, gather, protest, riot, drop, talk, bench, taxi })
                s.On(0).GoTo("Surrender").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, Covered).Polled().Priority(1);
            // ⭐⭐ CE-13380 (Everyday Calls §11) — a weapon in view: calm, he keeps away from it; aimed at HIM he stands with his hands up. ⛔ Not a man already running, protesting or rioting
            foreach (var s in new[] { routine, watch, gather, alarmed, fetch, talk, bench, taxi })   // alarmed: he has phoned, or it is no longer aimed: he does not crouch there for as long as he sees it
                s.On(0).GoTo("Dispersing").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, KeepsAway).Polled();
            foreach (var s in new[] { routine, alarmed, shelter, cower, gather, watch, dispersing, fetch, talk, bench, taxi })
                s.On(0).GoTo("Surrender").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, Threatened).Polled().Priority(1);
            dispersing.On(0).GoTo("Casualty").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, Wounded).Polled().Priority(2);
            dispersing.On(0).GoTo("Alarmed").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, Frightened).Polled();
            // ⭐ CE-13312 (SD-2) — a fresh blast drops him flat from wherever fear would have alarmed him; after it: freeze, flee or alarm
            foreach (var s in new[] { routine, watch, gather, alarmed, protest, riot, fetch, talk, bench, taxi })   // ⭐ a blast ends a protest too
                s.On(0).GoTo("Drop").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, BlastFright).Polled().Priority(1);
            drop.On(0).GoTo("Cower").Guard<CivilianBlackboard, CivilianParams, DropState>(bb => bb.Params, bb => bb.Drop, DroppedFrozen).Polled();
            drop.On(0).GoTo("Panic").Guard<CivilianBlackboard, CivilianParams, DropState>(bb => bb.Params, bb => bb.Drop, DroppedPanicked).Polled();
            drop.On(0).GoTo("Alarmed").Guard<CivilianBlackboard, CivilianParams, DropState>(bb => bb.Params, bb => bb.Drop, DroppedAlarmed).Polled();
            // ⭐ CE-13333 (PL-8, WC-1) — a witness phones it in from wherever the blast left him: his alarm, his cower, or still watching.
            //   ⭐ The states where he is NOT running: Routine (he calmed down and walked on — 📐 measured on pl-witness: a civilian 10 m from a
            //   blast is calm again by ~120 s and back in his routine, so WITHOUT this edge nobody ever phones), Alarmed, Cower, Watch and
            //   Shelter (the cover he ran to — a man 20 m from a blast panics and runs first).
            //   ⛔ Never from Panic (he is running), Casualty (he is down), Surrender or Riot.
            calling.On(0).GoTo("Alarmed").Guard<CivilianBlackboard, CivilianParams, CallState>(bb => bb.Params, bb => bb.Call, Called).Polled();

            surrender.On(0).GoTo("Alarmed").Guard<CivilianBlackboard, CivilianParams, SurrenderState>(bb => bb.Params, bb => bb.Surrender, Uncovered).Polled();
            routine.On(0).GoTo("Alarmed").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, Frightened).Polled();
            // ⭐⭐ CE-13395 (§7.14c DP-7) — calm again, she goes and takes back her own bag where it lies
            routine.On(0).GoTo("Fetch").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, HisBagLies).Polled();
            fetch.On(0).GoTo("Alarmed").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, Frightened).Polled();
            fetch.On(0).GoTo("Routine").Guard<CivilianBlackboard, CivilianParams, FetchState>(bb => bb.Params, bb => bb.Fetch, FetchOver).Polled();
            routine.On(0).GoTo("Watch").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, Curious).Polled();       // ⭐ CE-7030
            watch.On(0).GoTo("Alarmed").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, Frightened).Polled();
            watch.On(0).GoTo("Routine").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, NotCurious).Polled();
            routine.On(0).GoTo("Protest").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, Protesting).Polled();   // ⭐ CE-2240
            protest.On(0).GoTo("Panic").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, Panicked).Polled();
            protest.On(0).GoTo("Riot").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, Rioting).Polled();   // ⭐ CE-2238
            riot.On(0).GoTo("Panic").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, FearBeatsAnger).Polled();   // ⭐ CE-2241 ② — §2.2 "fear beats anger"
            riot.On(0).GoTo("Protest").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, Calmed).Polled();
            routine.On(0).GoTo("Gather").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, Attracted).Polled();   // ⭐ CE-2237
            // ⭐ CE-13405 — the rest of his routine's ways out, then the talk itself: in from a standing routine, back when it is over
            talk.On(0).GoTo("Alarmed").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, Frightened).Polled();
            talk.On(0).GoTo("Fetch").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, HisBagLies).Polled();
            talk.On(0).GoTo("Watch").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, Curious).Polled();
            talk.On(0).GoTo("Protest").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, Protesting).Polled();
            talk.On(0).GoTo("Gather").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, Attracted).Polled();
            // ⭐ a man who wants to sit sits first, and talks there: declared before the standing talk
            routine.On(0).GoTo("Bench").Guard<CivilianBlackboard, CivilianParams, BenchState>(bb => bb.Params, bb => bb.Bench, BenchDue).Polled();
            routine.On(0).GoTo("Talk").Guard<CivilianBlackboard, CivilianParams, TalkState>(bb => bb.Params, bb => bb.Talk, TalkDue).Polled();
            talk.On(0).GoTo("Routine").Guard<CivilianBlackboard, CivilianParams, TalkState>(bb => bb.Params, bb => bb.Talk, TalkOver).Polled();
            // ⭐ CE-13406 — the bench: the ways out Talk has, in from a standing routine, back when he has sat
            bench.On(0).GoTo("Alarmed").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, Frightened).Polled();
            bench.On(0).GoTo("Fetch").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, HisBagLies).Polled();
            bench.On(0).GoTo("Watch").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, Curious).Polled();
            bench.On(0).GoTo("Protest").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, Protesting).Polled();
            bench.On(0).GoTo("Gather").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, Attracted).Polled();
            bench.On(0).GoTo("Routine").Guard<CivilianBlackboard, CivilianParams, BenchState>(bb => bb.Params, bb => bb.Bench, BenchOver).Polled();
            // ⭐ CE-13444 — a taxi ride: fear, a wound, a weapon and a policeman's warning end it; ⛔ not what is merely interesting (a man whose taxi comes does not join a crowd)
            routine.On(0).GoTo("Taxi").Guard<CivilianBlackboard, CivilianParams, TaxiRideState>(bb => bb.Params, bb => bb.Taxi, TaxiRide.Due).Polled();
            taxi.On(0).GoTo("Alarmed").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, Frightened).Polled();
            taxi.On(0).GoTo("Routine").Guard<CivilianBlackboard, CivilianParams, TaxiRideState>(bb => bb.Params, bb => bb.Taxi, TaxiRide.Done).Polled();
            // ⭐⭐ CE-13320 — A POLICEMAN'S WARNING MOVES THE ONLOOKERS ON, from the modes a man is in while he stands about an incident.
            //   ⛔ NOT from Panic, Shelter, Cower, Casualty, Surrender or Riot: a man already running, hiding, hurt or fighting is not an
            //   onlooker to be moved on, and a shout would not reach him anyway.
            foreach (var s2 in new[] { routine, watch, gather, protest, talk, bench, taxi })
                s2.On(0).GoTo("Dispersing").Guard<CivilianBlackboard, CivilianParams, DisperseState>(bb => bb.Params, bb => bb.Disperse, WarnedOff).Polled();
            dispersing.On(0).GoTo("Routine").Guard<CivilianBlackboard, CivilianParams, DisperseState>(bb => bb.Params, bb => bb.Disperse, Dispersed).Polled();
            gather.On(0).GoTo("Alarmed").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, Frightened).Polled();
            gather.On(0).GoTo("Routine").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, NotAttracted).Polled();
            alarmed.On(0).GoTo("Panic").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, PanickedAndFlees).Polled();
            alarmed.On(0).GoTo("Cower").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, PanickedAndFrozen).Polled();   // ⭐ CE-13312 (SD-1)
            alarmed.On(0).GoTo("Panic").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, CalmsByTheBlast).Polled();   // ⭐ CE-13483
            alarmed.On(0).GoTo("Routine").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, Calm).Polled();
            panic.On(0).GoTo("Shelter").Guard<CivilianBlackboard, CivilianParams, PanicState>(bb => bb.Params, bb => bb.Panic, ShelterFound).Polled();
            panic.On(0).GoTo("SwimAshore").Guard<CivilianBlackboard, CivilianParams, PanicState>(bb => bb.Params, bb => bb.Panic, MakesForTheShore).Polled();   // ⭐ CE-13481
            ashore.On(0).GoTo("Alarmed").Guard<CivilianBlackboard, CivilianParams, PanicState>(bb => bb.Params, bb => bb.Panic, OutOfTheWater).Polled();
            panic.On(0).GoTo("Cower").Guard<CivilianBlackboard, CivilianParams, PanicState>(bb => bb.Params, bb => bb.Panic, NoShelter).Polled();
            shelter.On(0).GoTo("Inside").Guard<CivilianBlackboard, CivilianParams, PanicState>(bb => bb.Params, bb => bb.Panic, InsideNow).Polled();
            shelter.On(0).GoTo("Cower").Guard<CivilianBlackboard, CivilianParams, PanicState>(bb => bb.Params, bb => bb.Panic, ShelterFailed).Polled();
            cower.On(0).GoTo("Panic").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, ThawsByTheBlast).Polled();   // ⭐ CE-13483 — before the next line: the first that holds
            cower.On(0).GoTo("Alarmed").Guard<CivilianBlackboard, CivilianParams>(bb => bb.Params, BelowPanic).Polled();
            return builder.Build();
        }

        // ── ⭐ CE-2322 (AQ97 D, R-2062) — the same fear, on any task ─────────────────────────────────────────

        /// <summary>The reaction's blackboard: the civilian defaults (the ONE table, <see cref="Defaults"/>) and the panic's memory.</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct CivilianReactBlackboard
        {
            public CivilianParams Params;
            public PanicState Panic;
            public WoundedState Wounded;   // ⭐ CE-13313
            public DropState Drop;   // ⭐ CE-13312
        }

        [BehaviorResolver(BehaviorNames.CivilianReact)]
        public static void ResolveReact(in NoParams authored, ref CivilianReactBlackboard block, EntityRepository world, Entity self)
            => block = new CivilianReactBlackboard { Params = Defaults() };

        /// <summary>
        /// ⭐ <c>CE-2322</c> (AQ97 D3) — a civilian's fear when his task is NOT <see cref="BehaviorNames.CivilianHsm"/> (he was ordered
        /// somewhere): the HSM's own fear states and guards — Alarmed ⇒ Panic past panic ⇒ Shelter (a door near) or Cower ⇒ Inside; Cower ⇒
        /// Alarmed below panic; wounded ⇒ Casualty first — and DONE once he is calm (his task restarts, R-199). ⛔ Not a copy of their logic:
        /// every activity and guard is the HSM's; only the edges are drawn again, and a rail holds them to the HSM's
        /// (<c>CE2322_TheReaction_HasTheHsmsFearEdges</c>).
        /// </summary>
        [Behavior(BehaviorNames.CivilianReact, Classes = new[] { "Civilian" } /* CE-6558 */, Params = typeof(NoParams), Categories = BehaviorCategory.Civilian)]
        [HsmDefinition(BehaviorNames.CivilianReact, Curated = true, Group = "Library/Crowd and surrender", ParamsType = typeof(CivilianReactBlackboard))]
        public static StateMachineGraph BuildCivilianReact()
        {
            var builder = new HsmBuilder("CivilianReact_HSM");
            var alarmed = builder.State("Alarmed").Initial()
                .Activity<CivilianReactBlackboard, CivilianParams>(bb => bb.Params, Alarmed);
            var panic = builder.State("Panic")
                .Activity<CivilianReactBlackboard, CivilianParams, PanicState>(bb => bb.Params, bb => bb.Panic, Panic);
            var shelter = builder.State("Shelter")
                .Activity<CivilianReactBlackboard, CivilianParams, PanicState>(bb => bb.Params, bb => bb.Panic, Shelter);
            builder.State("Inside")
                .Activity<CivilianReactBlackboard, CivilianParams, PanicState>(bb => bb.Params, bb => bb.Panic, Inside);
            var cower = builder.State("Cower")
                .Activity<CivilianReactBlackboard, CivilianParams>(bb => bb.Params, Cower);
            builder.State("Casualty")
                .Activity<CivilianReactBlackboard, CivilianParams, WoundedState>(bb => bb.Params, bb => bb.Wounded, Casualty);
            var drop = builder.State("Drop")   // ⭐ CE-13312
                .Activity<CivilianReactBlackboard, CivilianParams, DropState>(bb => bb.Params, bb => bb.Drop, Drop);
            builder.State("Done").Final();

            foreach (var s in new[] { alarmed, panic, shelter, cower, drop })
                s.On(0).GoTo("Casualty").Guard<CivilianReactBlackboard, CivilianParams>(bb => bb.Params, Wounded).Polled().Priority(2);
            alarmed.On(0).GoTo("Drop").Guard<CivilianReactBlackboard, CivilianParams>(bb => bb.Params, BlastFright).Polled().Priority(1);   // ⭐ CE-13312
            drop.On(0).GoTo("Cower").Guard<CivilianReactBlackboard, CivilianParams, DropState>(bb => bb.Params, bb => bb.Drop, DroppedFrozen).Polled();
            drop.On(0).GoTo("Panic").Guard<CivilianReactBlackboard, CivilianParams, DropState>(bb => bb.Params, bb => bb.Drop, DroppedPanicked).Polled();
            drop.On(0).GoTo("Alarmed").Guard<CivilianReactBlackboard, CivilianParams, DropState>(bb => bb.Params, bb => bb.Drop, DroppedAlarmed).Polled();
            alarmed.On(0).GoTo("Panic").Guard<CivilianReactBlackboard, CivilianParams>(bb => bb.Params, PanickedAndFlees).Polled();
            alarmed.On(0).GoTo("Cower").Guard<CivilianReactBlackboard, CivilianParams>(bb => bb.Params, PanickedAndFrozen).Polled();
            alarmed.On(0).GoTo("Panic").Guard<CivilianReactBlackboard, CivilianParams>(bb => bb.Params, CalmsByTheBlast).Polled();   // ⭐ CE-13483
            alarmed.On(0).GoTo("Done").Guard<CivilianReactBlackboard, CivilianParams>(bb => bb.Params, Calm).Polled();
            panic.On(0).GoTo("Shelter").Guard<CivilianReactBlackboard, CivilianParams, PanicState>(bb => bb.Params, bb => bb.Panic, ShelterFound).Polled();
            panic.On(0).GoTo("Cower").Guard<CivilianReactBlackboard, CivilianParams, PanicState>(bb => bb.Params, bb => bb.Panic, NoShelter).Polled();
            shelter.On(0).GoTo("Inside").Guard<CivilianReactBlackboard, CivilianParams, PanicState>(bb => bb.Params, bb => bb.Panic, InsideNow).Polled();
            shelter.On(0).GoTo("Cower").Guard<CivilianReactBlackboard, CivilianParams, PanicState>(bb => bb.Params, bb => bb.Panic, ShelterFailed).Polled();
            cower.On(0).GoTo("Panic").Guard<CivilianReactBlackboard, CivilianParams>(bb => bb.Params, ThawsByTheBlast).Polled();   // ⭐ CE-13483 — before the next line: the first that holds
            cower.On(0).GoTo("Alarmed").Guard<CivilianReactBlackboard, CivilianParams>(bb => bb.Params, BelowPanic).Polled();
            return builder.Build();
        }

        /// <summary>⭐ <c>CE-2322</c> (AQ97 D2) — his task is not his HSM (the HSM keeps his fear itself: the SOP never reacts twice).</summary>
        [SharedAiCondition]
        public static bool NotOnHisRoutine(Entity self, EntityRepository world)
            => !world.HasComponent<Fdp.Toolkit.Behavior.Components.BehaviorState>(self)
               || world.GetComponentRO<Fdp.Toolkit.Behavior.Components.BehaviorState>(self).ActiveBehaviorHash != BehaviorHash.FromName(BehaviorNames.CivilianHsm);

        /// <summary>⭐ <c>CE-2322</c> (AQ97 D2) — wounded, or frightened past the alarm (the defaults' thresholds — the ONE table).</summary>
        [SharedAiCondition]
        public static bool FrightenedOrHurt(Entity self, EntityRepository world)
        {
            var p = Defaults();
            // ⭐ CE-13396 — a man at a crime keeps his nerve in the panic he makes: only shots or a blast turn him. 📐 s6-background-crime: sixteen people round him, their fear came back to him, and
            //   he crouched among them with the pistol in his hand
            if (AtACrime(world, self)) return Wounded(ref p, self, world) || Frightened(ref p, self, world) && (HearsShots(world, self) || BlastFright(ref p, self, world));
            return Wounded(ref p, self, world) || Frightened(ref p, self, world);
        }

        private static readonly int s_robs = BehaviorHash.FromName(BehaviorNames.StreetRobbery), s_steals = BehaviorHash.FromName(BehaviorNames.StealCar);

        private static bool AtACrime(EntityRepository world, Entity self)
            => world.HasComponent<Fdp.Toolkit.Behavior.Components.BehaviorState>(self)
               && world.GetComponentRO<Fdp.Toolkit.Behavior.Components.BehaviorState>(self).ActiveBehaviorHash is var running && (running == s_robs || running == s_steals);

        // ── states ───────────────────────────────────────────────────────────────────────────────────────────────────

        /// <summary>He wanders about his home: walks to a random spot within <see cref="CivilianParams.WanderRadius"/>, lingers a random
        /// while, walks on. A man with no locomotion just stands. Running.</summary>
        [SharedAiAction]
        public static NodeStatus Routine(ref CivilianParams p, ref RoutineState ws, Entity self, EntityRepository world)
        {
            CivilianMind.SetMode(world, self, CivilianMode.Routine);
            // ⭐⭐⭐ CE-13372 (S6 §4 row 1) — AND HE NOTICES WHAT HE SEES, from his routine, with no bang at all.
            //   📐 Measured while building this row: `RememberBlast` had FOUR call sites and every one was an ALARMED path (a crash heard, the blast
            //   that put him there, a man the blast hit) ⇒ a calm civilian never reached the noticing pipeline, so a cue table alone could not have
            //   worked. ⭐ `CE-13364` had already opened this door for a crash — the seen cue goes through the same one.
            // ⭐ CE-13384 (S6 §14) — or a crime done near him (a car taken, a door forced, a bag snatched): the same door, the same one stamper
            if (HeardACrash(world, self) || SeesAWeaponWorthCalling(world, self) || SeesAFightWorthCalling(world, self) || SeesSomethingWorthCalling(world, self)
                || SeesACrimeWorthCalling(world, self) || SeesAnAnimalWorthCalling(world, self, out _, out _))   // ⭐ CE-13379
                RememberBlast(in p, self, world);
            double now = world.SimulationTime;
            if (ws.Walking != 0)
            {
                if (LocomotionMoveTo.Status(world, self) == NodeStatus.Running) return NodeStatus.Running;
                ws.Walking = 0;
                var rng = SimRng.FromSim((int)self.Index, 0x2235 + ws.Legs, (float)now);
                ws.PauseUntil = (SimInstant)(now + p.PauseMinSeconds + rng.NextSingle() * (p.PauseMaxSeconds - p.PauseMinSeconds));
                if (rng.NextSingle() < PhoneShare) Hold(world, self, HeldItemKind.Phone);   // ⭐ CE-2248 HD-1 — a share of his pauses, his own draw
                return NodeStatus.Running;
            }
            if (now < ws.PauseUntil) return NodeStatus.Running;
            if (!world.HasComponent<CivilianState>(self) || !world.HasComponent<Home>(self)) return NodeStatus.Running;   // ⭐ CE-4628 — his home is the shared Home, added with his mind
            PutAway(world, self, HeldItemKind.Phone);   // he walks on
            ws.Target = WanderPoint(world.GetComponentRO<Home>(self).Centre, p.WanderRadius, (int)self.Index, ws.Legs, now);
            ws.Legs++;
            if (LocomotionMoveTo.Issue(world, self, ws.Target, p.WalkSpeed, 1f, MoveGait.Upright, onSurface: true, source: MoveSource.Wander)) ws.Walking = 1;
            else ws.PauseUntil = (SimInstant)(now + p.PauseMaxSeconds);   // nothing to walk with: look again later
            return NodeStatus.Running;
        }

        /// <summary>Leaving the routine: he stops where he is; the next routine starts with a walk.</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.CivilianBehavior.Routine")]
        public static void Deactivate_Routine(ref CivilianParams p, ref RoutineState ws, Entity self, EntityRepository world)
        {
            LocomotionMoveTo.Stop(world, self);
            PutAway(world, self, HeldItemKind.Phone);
            ws.Walking = 0;
            ws.PauseUntil = (SimInstant)0;
        }

        /// <summary>⭐ <c>CE-2248</c> (§5n HD-3) — he takes <paramref name="kind"/> (his phone, a stone) in his hand — unless a drawn weapon or
        /// binoculars are there (not his HSM's to put away).</summary>
        private static void Hold(EntityRepository world, Entity self, HeldItemKind kind)
        {
            var held = HeldItems.Of(world, self);
            if (held == kind || held == HeldItemKind.Weapon || held == HeldItemKind.Binoculars || held == HeldItemKind.Bag) return;
            HeldItems.Set(world, self, kind);
        }

        /// <summary>⭐ <c>CE-2248</c> (§5n HD-3) — he puts <paramref name="kind"/> away: only what his HSM took, never a drawn weapon.</summary>
        private static void PutAway(EntityRepository world, Entity self, HeldItemKind kind)
        {
            if (HeldItems.Of(world, self) == kind) HeldItems.Set(world, self, HeldItemKind.None);
        }

        /// <summary>⭐ <c>CE-13405</c> — how often a standing man draws whether he wants to talk (s), how long he stays off it after a talk, and how long he looks for a partner.</summary>
        public const float TalkSlotSeconds = 20f, TalkCooldownSeconds = 60f, TalkSeekSeconds = 20f;

        /// <summary>⭐ <c>CE-13405</c> — he wants to talk now: a talker (<c>talkShare</c>), standing, rested from the last talk, and his draw for this slot says so. Reads only.</summary>
        [SharedAiCondition]
        public static bool TalkDue(ref CivilianParams p, ref TalkState ws, Entity self, EntityRepository world)
        {
            if (ws.Share <= 0f || !world.IsComponentTypeRegistered<Fdp.Toolkit.Civilians.Partner>() || LocomotionMoveTo.Status(world, self) == NodeStatus.Running) return false;
            double now = world.SimulationTime;
            if (ws.LastEnded != (SimInstant)0 && now - ws.LastEnded < TalkCooldownSeconds) return false;
            float slot = (float)(Math.Floor(now / TalkSlotSeconds) * TalkSlotSeconds);
            return SimRng.FromSim((int)self.Index, 0x13405, slot).NextSingle() < ws.Share;
        }

        /// <summary>⭐ <c>CE-13405</c> — his talk is over.</summary>
        [SharedAiCondition]
        public static bool TalkOver(ref CivilianParams p, ref TalkState ws, Entity self, EntityRepository world) => ws.Phase == (byte)TalkPhase.Over;

        /// <summary>
        /// ⭐ <c>CE-13405</c> — his talk (📄 DESIGN_City_Pattern_Of_Life §10; the rules in <see cref="Conversation"/>): he stops and looks for somebody, walks to his place
        /// facing him, takes turns talking, and says goodbye. Nobody in <see cref="TalkSeekSeconds"/>, or nobody left ⇒ back to his day.
        /// </summary>
        [SharedAiAction]
        public static NodeStatus Talk(ref CivilianParams p, ref TalkState ws, Entity self, EntityRepository world)
        {
            CivilianMind.SetMode(world, self, CivilianMode.Routine);
            double now = world.SimulationTime;
            switch ((TalkPhase)ws.Phase)
            {
                case TalkPhase.Start:
                    LocomotionMoveTo.Stop(world, self);
                    Partners.Seek(world, self);
                    ws.Until = (SimInstant)(now + TalkSeekSeconds);
                    ws.Phase = (byte)TalkPhase.Seek;
                    break;

                case TalkPhase.Seek:
                {
                    if (!world.HasComponent<SimTransform>(self) || now >= ws.Until) { ws.Phase = (byte)TalkPhase.Over; break; }
                    var me = world.GetComponentRO<SimTransform>(self).Position.AsVector3;
                    // ⭐ CE-13453 — whoever already attends to him first, and only then a mutual seeker: one answers the man who came up to him. The other order left that man
                    //   unanswered when brains run one after another (he no longer seeks, so a third man became the "mutual" one).
                    var other = Conversation.ChosenBy(world, self);
                    if (other.IsNull) other = Conversation.MutualSeeker(world, self);
                    Vector3 place;
                    if (!other.IsNull)
                        place = self.Index < other.Index ? me : Conversation.Beside(world.GetComponentRO<SimTransform>(other).Position.AsVector3, me);   // the lower index waits where he is
                    else
                    {
                        other = Conversation.PairToJoin(world, self);
                        if (other.IsNull) break;
                        var a = world.GetComponentRO<SimTransform>(other).Position.AsVector3;
                        var b = world.GetComponentRO<SimTransform>(Partners.Of(world, other)).Position.AsVector3;
                        place = Conversation.Third(a, b, me);
                    }
                    Partners.Set(world, self, other);
                    ws.Until = (SimInstant)(now + Conversation.GatherSeconds);
                    Conversation.SetOff(ref ws, self, world, place);
                    break;
                }

                case TalkPhase.Out:
                {
                    var whom = Partners.Of(world, self);
                    if (whom.IsNull || !world.IsAlive(whom) || now >= ws.Until) { Goodbye(ref ws, self, world, now); break; }
                    Conversation.Face(world, self, whom);
                    if (LocomotionMoveTo.Status(world, self) == NodeStatus.Running) break;
                    var rng = SimRng.FromSim((int)self.Index, 0x13408, (float)now);
                    ws.Until = (SimInstant)(now + Conversation.LongMinSeconds + rng.NextSingle() * (Conversation.LongMaxSeconds - Conversation.LongMinSeconds));
                    ws.Phase = (byte)TalkPhase.Chat;
                    break;
                }

                case TalkPhase.Chat:
                    if (!Conversation.Chat(self, world, ws.Until, now)) Goodbye(ref ws, self, world, now);
                    break;

                case TalkPhase.Goodbye:
                    if (now >= ws.Until) ws.Phase = (byte)TalkPhase.Over;
                    break;
            }
            return NodeStatus.Running;
        }

        private static void Goodbye(ref TalkState ws, Entity self, EntityRepository world, double now)
        {
            LocomotionMoveTo.Stop(world, self);
            Partners.Clear(world, self);
            Hrot.MuscleCharacter.Animation.Look.LookRequest.Release(world, self);
            Gestures.Set(world, self, GestureKind.Waving);
            ws.Until = (SimInstant)(now + Conversation.GoodbyeSeconds);
            ws.Phase = (byte)TalkPhase.Goodbye;
        }

        /// <summary>Leaving the talk, however it ends: he attends to nobody, his hands come down, and he rests from talking.</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.CivilianBehavior.Talk")]
        public static void Deactivate_Talk(ref CivilianParams p, ref TalkState ws, Entity self, EntityRepository world)
        {
            if (ws.Phase == (byte)TalkPhase.Out) LocomotionMoveTo.Stop(world, self);
            if (!Partners.Of(world, self).IsNull) Hrot.MuscleCharacter.Animation.Look.LookRequest.Release(world, self);
            Partners.Clear(world, self);
            if (Gestures.Of(world, self) is GestureKind.Talking or GestureKind.Waving) Gestures.Set(world, self, GestureKind.None);
            ws.Phase = (byte)TalkPhase.Start;
            ws.LastEnded = (SimInstant)world.SimulationTime;
        }

        /// <summary>⭐ <c>CE-13406</c> — how often a standing man draws whether he wants to sit (s), how long he stays off benches after one, and the defaults of the authored values.</summary>
        public const float BenchSlotSeconds = 30f, BenchCooldownSeconds = 120f, DefaultBenchMinSeconds = 60f, DefaultBenchMaxSeconds = 240f, DefaultBenchSearchM = 40f;
        private const float BenchAnswerSeconds = 5f, TurnSeconds = 3f, AtFrontM = 1.2f;
        private const float StepOnSeconds = 8f, AtSeatM = 0.2f, NearSeatM = 0.35f;
        /// <summary>The place in the world where the seat search asks from (one child sensor per man).</summary>
        public const int BenchSite = 0x13406001;

        /// <summary>⭐ <c>CE-13406</c> — he wants to sit now: a man with <c>benchShare</c>, standing, rested from the last bench, and his draw for this slot says so. Reads only.</summary>
        [SharedAiCondition]
        public static bool BenchDue(ref CivilianParams p, ref BenchState ws, Entity self, EntityRepository world)
        {
            if (ws.Share <= 0f || LocomotionMoveTo.Status(world, self) == NodeStatus.Running) return false;
            double now = world.SimulationTime;
            if (ws.LastEnded != (SimInstant)0 && now - ws.LastEnded < BenchCooldownSeconds) return false;
            float slot = (float)(Math.Floor(now / BenchSlotSeconds) * BenchSlotSeconds);
            return SimRng.FromSim((int)self.Index, 0x134060, slot).NextSingle() < ws.Share;
        }

        /// <summary>⭐ <c>CE-13406</c> — he has done with the bench.</summary>
        [SharedAiCondition]
        public static bool BenchOver(ref CivilianParams p, ref BenchState ws, Entity self, EntityRepository world) => ws.Phase == (byte)BenchPhase.Over;

        /// <summary>
        /// ⭐⭐ <c>CE-13406</c> (📄 DESIGN_City_Pattern_Of_Life §11) — he asks which seats are near, claims a free one (<see cref="SeatClaims"/>: one person per place), walks to the
        /// point in front of it, steps onto it, turns the way the bench faces and sits a while. Lost a tie ⇒ another seat; none ⇒ back to his day.
        /// </summary>
        [SharedAiAction]
        public static NodeStatus Bench(ref CivilianParams p, ref BenchState ws, Entity self, EntityRepository world)
        {
            CivilianMind.SetMode(world, self, CivilianMode.Routine);
            double now = world.SimulationTime;
            switch ((BenchPhase)ws.Phase)
            {
                case BenchPhase.Ask:
                {
                    if (ws.Asked == 0) { LocomotionMoveTo.Stop(world, self); ws.Asked = 1; ws.Until = (SimInstant)(now + BenchAnswerSeconds); }
                    var cfg = new PostureSensorsParams { SearchRadius = ws.SearchM, ScoreDeltaThreshold = 0.05f };
                    ws.Sensor = PostureNodes.Keep(ws.Sensor, world, self, BenchSite, FindBenchSeats.BlueprintId, in cfg, new ThreatAim(Entity.Null, 0, default), retarget: false);
                    var pick = PickSeat(ref ws, self, world, now);
                    if (pick == SeatPick.Taken) WalkToFront(ref ws, self, world);
                    else if (pick == SeatPick.NoneFree || now >= ws.Until) ws.Phase = (byte)BenchPhase.Over;
                    break;
                }

                case BenchPhase.Walk:
                {
                    if (!SeatClaims.Holds(world, self, now))
                    {
                        SeatClaims.Release(world, self);
                        if (PickSeat(ref ws, self, world, now) == SeatPick.Taken) WalkToFront(ref ws, self, world);
                        else ws.Phase = (byte)BenchPhase.Over;
                        break;
                    }
                    SeatClaims.Refresh(world, self, now);
                    if (LocomotionMoveTo.Status(world, self) == NodeStatus.Running) break;
                    if (Flat(world, self, ws.Front) > AtFrontM) { ws.Phase = (byte)BenchPhase.Over; break; }   // the way failed
                    if (LocomotionMoveTo.Issue(world, self, ws.Seat, p.WalkSpeed, 0.15f, MoveGait.Upright, onSurface: true, source: MoveSource.Wander))
                    {
                        ws.Phase = (byte)BenchPhase.Settle;
                        ws.Until = (SimInstant)(now + StepOnSeconds + TurnSeconds);
                    }
                    else ws.Phase = (byte)BenchPhase.Over;
                    break;
                }

                case BenchPhase.Settle:
                {
                    SeatClaims.Refresh(world, self, now);
                    // ⭐ CE-13480 — he steps ON to his place before he sits: a neighbour already seated makes the avoidance walk him round, and he used to sit
                    //   up to a metre off the bench and slide on to it seated
                    float off = Flat(world, self, ws.Seat);
                    if (off > AtSeatM && LocomotionMoveTo.Status(world, self) == NodeStatus.Running && now < ws.Until - TurnSeconds) break;
                    LocomotionMoveTo.Stop(world, self);
                    if (off > NearSeatM) { SeatClaims.Release(world, self); ws.Phase = (byte)BenchPhase.Over; break; }   // he could not get to it
                    var facing = ws.Front - ws.Seat;
                    var look = ws.Front + facing * 5f;
                    Hrot.MuscleCharacter.Animation.Look.LookRequest.AtPoint(world, self, look);
                    if (!Facing(world, self, facing) && now < ws.Until) break;
                    Hrot.MuscleCharacter.Animation.Look.LookRequest.Release(world, self);
                    if (!SeatClaims.Holds(world, self, now)) { SeatClaims.Release(world, self); ws.Phase = (byte)BenchPhase.Ask; ws.Asked = 0; break; }
                    Gestures.Set(world, self, GestureKind.Sitting);
                    var rng = SimRng.FromSim((int)self.Index, 0x134061, (float)now);
                    ws.Until = (SimInstant)(now + ws.MinSeconds + rng.NextSingle() * (ws.MaxSeconds - ws.MinSeconds));
                    ws.Phase = (byte)BenchPhase.Sit;
                    break;
                }

                case BenchPhase.Sit:
                    SeatClaims.Refresh(world, self, now);
                    if (now < ws.Until && SeatClaims.Holds(world, self, now)) { if (ws.TalkShare > 0f) SeatedTalk(ref ws, self, world, now); break; }
                    Partners.Clear(world, self);
                    Gestures.Set(world, self, GestureKind.None);
                    SeatClaims.Release(world, self);
                    ws.Phase = (byte)BenchPhase.Over;
                    break;
            }
            return NodeStatus.Running;
        }

        /// <summary>
        /// ⭐ <c>CE-13406</c> (§11, PB-6) — the talk on the bench: now and then a sitting talker looks for another one beside him, and they talk by the same
        /// <see cref="Conversation"/> rules (taking turns, one at a time) without getting up or turning their bodies.
        /// </summary>
        private static void SeatedTalk(ref BenchState ws, Entity self, EntityRepository world, double now)
        {
            switch (ws.Talking)
            {
                case 0:
                {
                    if (now < ws.TalkUntil) return;
                    float slot = (float)(Math.Floor(now / TalkSlotSeconds) * TalkSlotSeconds);
                    if (SimRng.FromSim((int)self.Index, 0x134062, slot).NextSingle() >= ws.TalkShare) { ws.TalkUntil = (SimInstant)(slot + TalkSlotSeconds); return; }
                    Partners.Seek(world, self);
                    ws.Talking = 1;
                    ws.TalkUntil = (SimInstant)(now + TalkSeekSeconds);
                    return;
                }
                case 1:
                {
                    var other = Conversation.ChosenBy(world, self);
                    if (other.IsNull) other = Conversation.MutualSeeker(world, self);
                    if (other.IsNull) other = Conversation.PairToJoin(world, self);
                    if (other.IsNull) { if (now >= ws.TalkUntil) EndSeatedTalk(ref ws, self, world, now); return; }
                    Partners.Set(world, self, other);
                    var rng = SimRng.FromSim((int)self.Index, 0x134063, (float)now);
                    ws.Talking = 2;
                    ws.TalkUntil = (SimInstant)(now + Conversation.LongMinSeconds + rng.NextSingle() * (Conversation.LongMaxSeconds - Conversation.LongMinSeconds));
                    return;
                }
                default:
                    if (!Conversation.Chat(self, world, ws.TalkUntil, now)) EndSeatedTalk(ref ws, self, world, now);
                    return;
            }
        }

        private static void EndSeatedTalk(ref BenchState ws, Entity self, EntityRepository world, double now)
        {
            Partners.Clear(world, self);
            if (Gestures.Of(world, self) == GestureKind.SittingTalking) Gestures.Set(world, self, GestureKind.Sitting);
            ws.Talking = 0;
            ws.TalkUntil = (SimInstant)(now + TalkCooldownSeconds);
        }

        private enum SeatPick : byte { Waiting, NoneFree, Taken }

        /// <summary>The nearest free seat of the answer, claimed; Waiting while there is no answer yet.</summary>
        private static SeatPick PickSeat(ref BenchState ws, Entity self, EntityRepository world, double now)
        {
            if (!ws.Sensor.IsValid || !world.IsAlive(ws.Sensor.ChildId) || !world.HasComponent<EqsCognitiveBuffer>(ws.Sensor.ChildId)) return SeatPick.Waiting;
            ref readonly var buffer = ref world.GetComponentRO<EqsCognitiveBuffer>(ws.Sensor.ChildId);
            if (!buffer.IsReady) return SeatPick.Waiting;
            var answer = buffer.GetSpanRO();
            for (int i = 0; i + 1 < buffer.Count; i++)
            {
                if (!EqsBench.TryReadSeat(answer, i, out var seat, out var front) || SeatClaims.Taken(world, self, seat, now)) continue;
                SeatClaims.Claim(world, self, seat, front, now);
                ws.Seat = seat; ws.Front = front;
                return SeatPick.Taken;
            }
            return SeatPick.NoneFree;
        }

        private static void WalkToFront(ref BenchState ws, Entity self, EntityRepository world)
            => ws.Phase = LocomotionMoveTo.Issue(world, self, ws.Front, BenchWalkSpeed, 0.25f, MoveGait.Upright, onSurface: true, source: MoveSource.Wander)
                ? (byte)BenchPhase.Walk : (byte)BenchPhase.Over;

        private const float BenchWalkSpeed = 1.2f;

        private static float Flat(EntityRepository world, Entity self, Vector3 to)
        {
            if (!world.HasComponent<SimTransform>(self)) return float.MaxValue;
            var at = world.GetComponentRO<SimTransform>(self).Position.AsVector3;
            return Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(to.X, to.Y));
        }

        /// <summary>Is his body turned within 15 degrees of <paramref name="facing"/>?</summary>
        private static bool Facing(EntityRepository world, Entity self, Vector3 facing)
        {
            if (!world.HasComponent<SimTransform>(self)) return true;
            var ahead = Vector3.Transform(Vector3.UnitX, world.GetComponentRO<SimTransform>(self).Rotation);
            var a = new Vector2(ahead.X, ahead.Y); var b = new Vector2(facing.X, facing.Y);
            return a.LengthSquared() > 1e-6f && b.LengthSquared() > 1e-6f && Vector2.Dot(Vector2.Normalize(a), Vector2.Normalize(b)) > 0.966f;
        }

        /// <summary>Leaving the bench, however it ends (a fright too): he stops, stands, gives the seat up and drops the search.</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.CivilianBehavior.Bench")]
        public static void Deactivate_Bench(ref CivilianParams p, ref BenchState ws, Entity self, EntityRepository world)
        {
            if (ws.Phase is (byte)BenchPhase.Walk or (byte)BenchPhase.Settle) LocomotionMoveTo.Stop(world, self);
            if (ws.Phase == (byte)BenchPhase.Settle) Hrot.MuscleCharacter.Animation.Look.LookRequest.Release(world, self);
            if (Gestures.Of(world, self) is GestureKind.Sitting or GestureKind.SittingTalking) Gestures.Set(world, self, GestureKind.None);
            SeatClaims.Release(world, self);
            Partners.Clear(world, self);
            ws.Talking = 0;
            ws.TalkUntil = default;
            if (ws.Sensor.IsValid) PostureNodes.Drop(world, ws.Sensor);
            ws.Sensor = default;
            ws.Phase = (byte)BenchPhase.Ask;
            ws.Asked = 0;
            ws.LastEnded = (SimInstant)world.SimulationTime;
        }

        /// <summary>⭐ <c>CE-13395</c> — how far off his own bag he sees it lie (m).</summary>
        public const float OwnBagMetres = 15f;

        /// <summary>⭐ <c>CE-13395</c> — his own bag was taken, and one lies near him.</summary>
        [SharedAiCondition]
        public static bool HisBagLies(ref CivilianParams p, Entity self, EntityRepository world)
            => Bags.LostHis(world, self) && Bags.CanHold(world, self) && world.HasComponent<SimTransform>(self)
               && !Bags.Nearest(world, world.GetComponentRO<SimTransform>(self).Position, OwnBagMetres).IsNull;

        /// <summary>He has a bag in his hand again, or it does not lie there any more.</summary>
        [SharedAiCondition]
        public static bool FetchOver(ref CivilianParams p, ref FetchState ws, Entity self, EntityRepository world)
            => !Bags.CanHold(world, self) || (!ws.Bag.IsNull && ws.Asked == 0 && !RoundPickUp.IsLying(world, ws.Bag));

        /// <summary>⭐⭐ <c>CE-13395</c> (📄 §7.14c DP-7) — he walks to his bag, bends and picks it up. Running until the machine takes him back to his day.</summary>
        [SharedAiAction]
        public static NodeStatus Fetch(ref CivilianParams p, ref FetchState ws, Entity self, EntityRepository world)
        {
            CivilianMind.SetMode(world, self, CivilianMode.Routine);
            if (!world.HasComponent<SimTransform>(self)) return NodeStatus.Running;
            if (ws.Bag.IsNull) ws.Bag = Bags.Nearest(world, world.GetComponentRO<SimTransform>(self).Position, OwnBagMetres);
            if (ws.Bag.IsNull || !world.IsAlive(ws.Bag)) return NodeStatus.Running;
            if (RoundPickUp.CanAsk(world, self, ws.Bag))
            {
                if (ws.Moving != 0) { LocomotionMoveTo.Stop(world, self); ws.Moving = 0; }
                StanceRequest.Set(world, self, StanceId.Crouched, CrouchSeconds);
                if (RoundPickUp.Ask(world, self, ws.Bag)) ws.Asked = 1;
                return NodeStatus.Running;
            }
            if (ws.Moving == 0 && LocomotionMoveTo.Issue(world, self, world.GetComponentRO<SimTransform>(ws.Bag).Position, p.WalkSpeed, 0.5f, MoveGait.Upright, onSurface: true, source: MoveSource.Wander)) ws.Moving = 1;
            return NodeStatus.Running;
        }

        /// <summary>He has it, or was frightened off: he stands up.</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.CivilianBehavior.Fetch")]
        public static void Deactivate_Fetch(ref CivilianParams p, ref FetchState ws, Entity self, EntityRepository world)
        {
            LocomotionMoveTo.Stop(world, self);
            StanceRequest.Set(world, self, StanceId.Standing, CrouchSeconds);
            ws = default;
        }

        /// <summary>Alarmed: he stops and crouches where he is. Running until his fear fades (the machine's guard).</summary>
        [SharedAiAction]
        public static NodeStatus Alarmed(ref CivilianParams p, Entity self, EntityRepository world)
        {
            CivilianMind.SetMode(world, self, CivilianMode.Alarmed);
            LocomotionMoveTo.Stop(world, self);
            StanceRequest.Set(world, self, StanceId.Crouched, CrouchSeconds);
            if (HearsShots(world, self)) RememberBlast(in p, self, world);   // ⭐ CE-13391 — shots he hears without panicking are phoned in too
            return NodeStatus.Running;
        }

        /// <summary>Leaving the alarm: he stands up.</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.CivilianBehavior.Alarmed")]
        public static void Deactivate_Alarmed(ref CivilianParams p, Entity self, EntityRepository world)
            => StanceRequest.Set(world, self, StanceId.Standing, CrouchSeconds);

        /// <summary>⭐ <c>CE-13312</c> (SD-2) — a blast: he drops flat where he is for his own 2–4 s, counted from the blast. Running; the machine's
        /// guards take him on when it is over.</summary>
        [SharedAiAction]
        public static NodeStatus Drop(ref CivilianParams p, ref DropState ws, Entity self, EntityRepository world)
        {
            RememberBlast(in p, self, world);   // ⭐ CE-13333 (WC-1) — the blast that put him here is the one he will report
            CivilianMind.SetMode(world, self, CivilianMode.Alarmed);
            LocomotionMoveTo.Stop(world, self);
            StanceRequest.Set(world, self, StanceId.Prone, FallSeconds);
            ws.Peak = MathF.Max(ws.Peak, CivilianMind.FearOf(world, self));
            if (ws.Until == 0)
            {
                double from = world.HasComponent<Fear>(self) && world.GetComponentRO<Fear>(self).HeardAt > 0
                    ? (double)world.GetComponentRO<Fear>(self).HeardAt : world.SimulationTime;
                var rng = SimRng.FromSim((int)self.Index, 0x13312D, 0f);
                ws.Until = (SimInstant)(from + p.DropMinSeconds + rng.NextSingle() * (p.DropMaxSeconds - p.DropMinSeconds));
            }
            return NodeStatus.Running;
        }

        /// <summary>Getting up: he stands (what comes next sets its own stance).</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.CivilianBehavior.Drop")]
        public static void Deactivate_Drop(ref CivilianParams p, ref DropState ws, Entity self, EntityRepository world)
        {
            StanceRequest.Set(world, self, StanceId.Standing, CrouchSeconds);
            ws = default;
        }

        /// <summary>⭐ <c>CE-13470</c> — a hurt man sits this long in his car before he gets out (s).</summary>
        public const double CollectsHimselfSeconds = 6.0;

        /// <summary>A casualty. ⭐ <c>CE-13313</c> (§21.2, SD-5): a WOUNDED one walks, standing, to the nearest collection point (<see cref="FindCollectionPoint"/>,
        /// asked once) — none, clear of the blast (<see cref="CivilianParams.ClearOfBlastMetres"/> from the fright) — and waits there crouched. An
        /// incapacitated or dead one lies where he is, also if he gets worse on the way. Running.</summary>
        [SharedAiAction]
        public static NodeStatus Casualty(ref CivilianParams p, ref WoundedState ws, Entity self, EntityRepository world)
        {
            CivilianMind.SetMode(world, self, CivilianMode.Casualty);
            // ⭐ CE-13472 ⑥ — hurt in a fight, he does not stand there with his fists up: the fight is only PAUSED by this reaction, so nothing else took them down, and the officer took him for the one who keeps on
            if (Gestures.Of(world, self) == GestureKind.FistRaised) Gestures.Set(world, self, GestureKind.None);
            if (Injury.StateOf(world, self) != InjuryState.Wounded)
            {
                DropAsk(world, ref ws);
                ws.Moving = 0;
                LocomotionMoveTo.Stop(world, self);
                StanceRequest.Set(world, self, StanceId.Prone, FallSeconds);
                return NodeStatus.Running;
            }
            if (InMedicsHands(ref ws, self, world)) return NodeStatus.Running;   // ⭐ CE-15056
            // ⭐⭐ CE-13470 (unreal-ig, lc-showcase-traffic-accident) — a hurt man who can walk does not stay in the wreck: he collects himself, then gets out by his door. ⛔ Before, he sat in it for good unless a medic happened to
            //   call him into the ambulance. Who cannot walk waits for the medics, as above
            if (world.HasComponent<IsEmbarkedTag>(self) && ws.Out.Started == 0)
            {
                if (ws.SeatedSince == 0) ws.SeatedSince = (SimInstant)world.SimulationTime;
                if (world.SimulationTime - (double)ws.SeatedSince < CollectsHimselfSeconds) return NodeStatus.Running;
            }
            if (GetsOutOfTheCar(ref ws.Out, self, world)) { if (world.HasComponent<IsEmbarkedTag>(self)) ws.LeftCar = world.GetComponentRO<IsEmbarkedTag>(self).VehicleEntity; return NodeStatus.Running; }
            // ⭐⭐ CE-13361 (C4, IR-14) — a medic TOLD him to go to the collection point (CmdMove addressed to him): he asks for one again, ONCE — the
            //   incident has published its CCS by now (IncidentScene.PublishCcs) — and walks there; ⛔ never a walk to a medic
            if (ws.Told == 0 && (ws.Arrived != 0 || ws.Moving != 0)
                && Utterances.Addressed(world, self, world.SimulationTime, out _, out var heard) && heard == UtteranceKind.CmdMove)
            {
                ws.Told = 1;
                DropAsk(world, ref ws);
                LocomotionMoveTo.Stop(world, self);
                ws.Arrived = 0; ws.Moving = 0; ws.Answered = 0; ws.Asked = 0;
            }
            if (ws.Arrived != 0) return Wait(world, self);
            if (ws.Moving != 0)
            {
                if (LocomotionMoveTo.Status(world, self) == NodeStatus.Running) return NodeStatus.Running;
                ws.Moving = 0;
                ws.Arrived = 1;   // there — or the way failed: he waits where he is
                return Wait(world, self);
            }
            if (ws.Answered == 0 && !AskCollectionPoint(in p, ref ws, self, world)) return NodeStatus.Running;
            if (ws.Moving == 0 && ws.Arrived == 0)
            {
                StanceRequest.Set(world, self, StanceId.Standing, CrouchSeconds);
                // ⭐ CE-13361 — he is AT the collection point within CollectionArriveMetres: 📐 a CCS is a crowded spot (the lying, a medic, the bodies); with 1 m he
                //   never "arrived", kept shuffling round it, and the medic shuffled after him and never treated him (ir-incident-medics)
                if (LocomotionMoveTo.Issue(world, self, ws.Goal, p.WoundedWalkSpeed, CollectionArriveMetres, MoveGait.Upright, onSurface: true, source: MoveSource.Wander)) ws.Moving = 1;
                else ws.Arrived = 1;   // nothing to walk with
            }
            return NodeStatus.Running;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-15056</c> (📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §21.6i) — a hurt man whom a medic has CLAIMED stays where he is and waits for him; told to get into
        /// the ambulance (<see cref="CasualtyClaim.Boards"/>) he walks there and takes a seat; aboard an ambulance he sits. ⛔ Not an <c>Embark</c> order: his SOP answers "hurt, on another task" with
        /// this very state and took the order away 0.1 s later. 📐 <c>ir-traffic-accident</c>: a medic walked 60 m behind a hurt man who would not stand still, the other man wandered off untransported.
        /// </summary>
        private static bool InMedicsHands(ref WoundedState ws, Entity self, EntityRepository world)
        {
            if (world.IsComponentTypeRegistered<IsEmbarkedTag>() && world.HasComponent<IsEmbarkedTag>(self))
            {
                var carrier = world.GetComponentRO<IsEmbarkedTag>(self).VehicleEntity;
                if (!carrier.IsNull && world.IsAlive(carrier) && SupportCommandBehavior.ServiceOf(world, carrier)?.Service == Fdp.Toolkit.Tkb.Domain.EmergencyService.Ambulance) return true;
            }
            if (!world.IsComponentTypeRegistered<CasualtyClaim>()) return false;
            double now = world.SimulationTime;
            if (now >= ws.NextLookAt)   // ⭐ now and then: the query allocates (R-2084)
            {
                ws.NextLookAt = (SimInstant)(now + LookForMedicSeconds);
                bool was = ws.Claimed != 0;
                ws.Claimed = 0;
                var boards = Entity.Null;
                long me = (long)self.PackedValue;
                foreach (var medic in world.Query().With<CasualtyClaim>().Build())
                {
                    ref readonly var claim = ref world.GetComponentRO<CasualtyClaim>(medic);
                    if (claim.Casualty != me || claim.Until <= now) continue;
                    ws.Claimed = 1;
                    if (!claim.Boards.IsNull && world.IsAlive(claim.Boards)) boards = claim.Boards;
                }
                if (!boards.Equals(ws.Ambulance)) { ws.Ambulance = boards; ws.Board = new EmbarkNodeParams { Vehicle = boards, Speed = ToAmbulanceMps, Gait = MoveGait.Upright }; }
                if (ws.Claimed != 0 && !was)   // whatever he was walking to, he stops
                {
                    DropAsk(world, ref ws);
                    ws.Moving = 0; ws.Arrived = 1; ws.Answered = 1; ws.Asked = 1;
                }
            }
            if (ws.Claimed == 0) return false;
            if (ws.Ambulance.IsNull) { Wait(world, self); return true; }
            StanceRequest.Set(world, self, StanceId.Standing, CrouchSeconds);
            EmbarkNodes.Embark(ref ws.Board, self, world);   // refused (no seat yet, a door taken) ⇒ asked again
            return true;
        }

        /// <summary>⭐ <c>CE-13361</c> — how near the collection point a walking casualty has arrived (m).</summary>
        public const float CollectionArriveMetres = 3f;

        /// <summary>Leaving the casualty (his behaviour replaced): the walk and the ask are dropped.</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.CivilianBehavior.Casualty")]
        public static void Deactivate_Casualty(ref CivilianParams p, ref WoundedState ws, Entity self, EntityRepository world)
        {
            LocomotionMoveTo.Stop(world, self);
            DropAsk(world, ref ws);
            ws = default;
        }

        private static NodeStatus Wait(EntityRepository world, Entity self)
        {
            LocomotionMoveTo.Stop(world, self);
            StanceRequest.Set(world, self, StanceId.Crouched, CrouchSeconds);
            return NodeStatus.Running;
        }

        private static void DropAsk(EntityRepository world, ref WoundedState ws)
        {
            PostureNodes.Drop(world, ws.Sensor);
            ws.Sensor = default;
        }

        /// <summary>Asks once for a collection point; true when answered (or not in time) with <see cref="WoundedState.Goal"/> set, or
        /// <see cref="WoundedState.Arrived"/> when there is nowhere to go.</summary>
        private static bool AskCollectionPoint(in CivilianParams p, ref WoundedState ws, Entity self, EntityRepository world)
        {
            double now = world.SimulationTime;
            if (ws.Asked == 0)
            {
                ws.Asked = 1;
                ws.Since = (SimInstant)now;
                LocomotionMoveTo.Stop(world, self);
            }
            var cfg = new PostureSensorsParams { SearchRadius = p.CollectionSearchMetres, ScoreDeltaThreshold = 0.05f };
            ws.Sensor = PostureNodes.Keep(ws.Sensor, world, self, CollectionSite, FindCollectionPoint.BlueprintId, in cfg,
                                          new ThreatAim(Entity.Null, 0, default), retarget: false);
            bool found = false, ready = false;
            if (ws.Sensor.IsValid && world.IsAlive(ws.Sensor.ChildId) && world.HasComponent<EqsCognitiveBuffer>(ws.Sensor.ChildId))
            {
                ref readonly var buffer = ref world.GetComponentRO<EqsCognitiveBuffer>(ws.Sensor.ChildId);
                ready = buffer.IsReady;
                if (ready && buffer.Count > 0)
                {
                    var r = buffer.GetSpanRO()[0];
                    ws.Goal = new Vector3(r.PositionX, r.PositionY, r.PositionZ);
                    found = true;
                }
            }
            if (!ready && now - ws.Since < ShelterWaitSeconds) return false;
            ws.Answered = 1;
            DropAsk(world, ref ws);
            // ⭐ CE-13470 — the driver of a crashed car stays by it, off the road: 📐 ir-traffic-accident, he walked 60 m down the street from "the fright" (the crash itself), before the police car, which stopped behind him.
            //   After a real blast he still goes clear of it
            if (!found && world.IsAlive(ws.LeftCar) && !(world.HasComponent<Fear>(self) && world.GetComponentRO<Fear>(self).LastClass == (byte)SoundSourceClass.Explosion) && BesideTheRoad(self, ws.LeftCar, world, out ws.Goal)) return true;
            if (!found && !ClearOfBlast(in p, self, world, out ws.Goal)) ws.Arrived = 1;
            return true;
        }

        /// <summary>⭐ <c>CE-13470</c> — the place beside the road straight out from the side of <paramref name="car"/> he got out on, clear of the lanes; false with no road near.</summary>
        private static bool BesideTheRoad(Entity self, Entity car, EntityRepository world, out Vector3 goal)
        {
            goal = default;
            if (!world.HasComponent<SimTransform>(self) || !world.HasComponent<SimTransform>(car) || Fdp.Toolkit.Spatial.Eqs.RoadWalk.HolderOf(world) is not { } holder) return false;
            var me = world.GetComponentRO<SimTransform>(self).Position;
            var at = new Vector2(me.X, me.Y);
            using var lease = holder.Borrow();
            if (!Fdp.Toolkit.Spatial.Eqs.TripSpots.TryKerb(lease.Value, at, Fdp.Toolkit.Spatial.Eqs.TripSpots.KerbMetres, out var kerb, out float half)) return false;
            ref readonly var stands = ref world.GetComponentRO<SimTransform>(car);
            var left3 = Vector3.Transform(Vector3.UnitY, stands.Rotation);
            var aside = Vector2.Normalize(new Vector2(left3.X, left3.Y));
            if (Vector2.Dot(at - new Vector2(stands.Position.X, stands.Position.Y), aside) < 0f) aside = -aside;
            // ⛔ not away from the nearest point of the road: on the road that is along it
            var place = at + aside * MathF.Max(0f, half + Fdp.Toolkit.Spatial.Eqs.TripSpots.BesideRoadMetres - Vector2.Dot(at - kerb, aside));
            goal = new Vector3(place.X, place.Y, me.Z);
            return true;
        }

        /// <summary>⭐ SD-3 — the point <see cref="CivilianParams.ClearOfBlastMetres"/> from the fright, straight away from it past him; false with no fright,
        /// or when he is already that far.</summary>
        private static bool ClearOfBlast(in CivilianParams p, Entity self, EntityRepository world, out Vector3 goal)
        {
            goal = default;
            if (!world.HasComponent<SimTransform>(self) || !world.HasComponent<Fear>(self)) return false;
            ref readonly var fear = ref world.GetComponentRO<Fear>(self);
            if (fear.HasFrightFrom == 0) return false;
            var me = world.GetComponentRO<SimTransform>(self).Position;
            var away = new Vector2(me.X - fear.FrightFrom.X, me.Y - fear.FrightFrom.Y);
            float d = away.Length();
            if (d < 1e-2f || d >= p.ClearOfBlastMetres) return false;
            away *= p.ClearOfBlastMetres / d;
            goal = new Vector3(fear.FrightFrom.X + away.X, fear.FrightFrom.Y + away.Y, me.Z);
            return true;
        }

        /// <summary>⭐ <c>CE-2236</c> — Panic: he runs <see cref="CivilianParams.FleeMetres"/> away from where the fright came from and asks
        /// for a building he can enter (<see cref="FindEnterableShelter"/>). The answer — a point inside, or none — waits in his working
        /// state for the machine's guards. Running.</summary>
        [SharedAiAction]
        public static NodeStatus Panic(ref CivilianParams p, ref PanicState ws, Entity self, EntityRepository world)
        {
            CivilianMind.SetMode(world, self, CivilianMode.Panic);
            RememberBlast(in p, self, world);   // ⭐ CE-15049 — a man the blast HIT panics before he "hears" it: he never drops, and must still remember what he will report
            if (GetsOutOfTheCar(ref ws.Out, self, world)) return NodeStatus.Running;   // ⭐ CE-13419 — first out by his door; then he runs
            double now = world.SimulationTime;
            if (ws.Since == 0)
            {
                var sensor = ws.Sensor;
                ws = default;
                ws.Sensor = sensor;
                ws.Since = (SimInstant)(now > 0 ? now : 1e-6);
                // ⭐⭐ CE-2337 (AQ99, Building Clearing §6a) — an OCCUPANT (panicked already indoors) has his shelter: he neither runs out
                //   nor searches — no shelter is asked for, so NoShelter sends him to COWER where he is, and he stays (never Inside, never
                //   deleted). R-4035's hide-then-disappear is the panicking PEDESTRIAN's; 📌 bc-house-clear: the occupant of room C hid,
                //   then deleted himself before the squad reached him.
                if (IsIndoors(world, self)) { ws.Answered = 1; ws.Occupant = 1; return NodeStatus.Running; }
                if (Fdp.Toolkit.Terrain.Swim.IsSwimming(world, self) && NearestShore(self, world, out ws.Shelter)) { ws.Ashore = 1; return NodeStatus.Running; }   // ⭐ CE-13481 (SA-5)
                StanceRequest.Set(world, self, StanceId.Standing, CrouchSeconds);
                if (Flee(in p, self, world)) { Gestures.Set(world, self, GestureKind.PanicRun); ws.Fled = 1; }   // ⭐ CE-13312 — every map sees him run
            }
            if (ws.Occupant != 0 || ws.Ashore != 0) return NodeStatus.Running;
            // ⭐⭐ CE-13404 — a man the blast's EFFECT panicked before his HEARING placed it (📐 lc-showcase-crowd-panic: Panic at 5.07 s, the bang's
            //   direction stamped at 5.133 s) found nothing to flee from on his first tick, never ran, and cowered 0.2 s later — 80 of 196 at the concert.
            //   He flees as soon as he knows where from.
            if (ws.Fled == 0 && Flee(in p, self, world)) { Gestures.Set(world, self, GestureKind.PanicRun); ws.Fled = 1; }
            if (Gestures.Of(world, self) == GestureKind.PanicRun && LocomotionMoveTo.Status(world, self) != NodeStatus.Running)
                Gestures.Set(world, self, GestureKind.None);   // he got there
            var cfg = new PostureSensorsParams { SearchRadius = p.ShelterSearchRadius, ScoreDeltaThreshold = 0.05f };
            // ⭐ CE-13312 (SD-4; backend's CE-13310 NOTE) — after a blast the shelter query is asked AWAY from it: the blast is the query's point
            //   (context slot 1), and a new blast that moves it re-asks
            var aim = BlastAim(self, world);
            bool moved = ws.Sensor.IsValid && world.IsAlive(ws.Sensor.ChildId) && world.HasComponent<EqsSensor>(ws.Sensor.ChildId)
                      && !EqsTacticsNodes.PointsAt(world.GetComponentRO<EqsSensor>(ws.Sensor.ChildId), in aim);
            ws.Sensor = PostureNodes.Keep(ws.Sensor, world, self, ShelterSite, FindEnterableShelter.BlueprintId, in cfg, in aim, retarget: moved);
            if (ws.Answered == 0 && ws.Sensor.IsValid && world.IsAlive(ws.Sensor.ChildId) && world.HasComponent<EqsCognitiveBuffer>(ws.Sensor.ChildId))
            {
                ref readonly var buffer = ref world.GetComponentRO<EqsCognitiveBuffer>(ws.Sensor.ChildId);
                if (buffer.IsReady)
                {
                    ws.Answered = 1;
                    if (buffer.Count > 0)
                    {
                        var r = buffer.GetSpanRO()[0];
                        ws.Shelter = new Vector3(r.PositionX, r.PositionY, r.PositionZ);
                        ws.Found = 1;
                    }
                }
            }
            if (ws.Answered == 0 && now - ws.Since >= ShelterWaitSeconds) ws.Answered = 1;   // no answer in time: none
            return NodeStatus.Running;
        }

        /// <summary>⭐⭐ <c>CE-13419</c> (🔒 user: "panicked drivers … can now open vehicle door") — in a civilian vehicle that STANDS he gets out by his seat's door (<see cref="EmbarkNodes.Disembark"/>; a bus's driver by
        /// the bus's). True while he is still in it, or in its doorway. ⛔ Not while it moves or flies, not a passenger with no door of his own (a coach full of people), not a man in custody, not one in
        /// a police or an army vehicle: he is safer in it.</summary>
        private static bool GetsOutOfTheCar(ref DisembarkNodeParams @out, Entity self, EntityRepository world)
        {
            if (BoardingDoors.On(world, self, Fdp.Toolkit.Navigation.TraversalKind.ExitVehicle)) return true;
            if (!world.HasComponent<IsEmbarkedTag>(self) || !world.HasComponent<InteractionChannel>(self))
            {
                if (@out.Started != 0 && world.HasComponent<InteractionChannel>(self)) return EmbarkNodes.Disembark(ref @out, self, world) == NodeStatus.Running;   // out of the seat: the rest of the way (a cabin's door), or the end
                return false;
            }
            var tag = world.GetComponentRO<IsEmbarkedTag>(self);
            var car = tag.VehicleEntity;
            if (!world.IsAlive(car) || !Fdp.Toolkit.Motion.Locomotions.IsVehicle(world, car) || Fdp.Toolkit.Motion.Locomotions.Of(world, car) != Fdp.Toolkit.Tkb.Domain.LocomotionClass.Wheeled
                || Fdp.Toolkit.Motion.Locomotions.SpeedOf(world, car) >= BoardingDoors.StandsMps || CustodyRules.IsRestrained(world, self)
                || !world.HasComponent<EntityInfo>(car) || world.GetComponentRO<EntityInfo>(car).ForceId != ForceId.Neutral
                || tag.Seat != 0 && !BoardingDoors.Of(world, car, tag.Seat, out _, out _)) return false;
            EmbarkNodes.Disembark(ref @out, self, world);   // refused: asked again
            return true;
        }

        /// <summary>Leaving the panic: the shelter query is dropped; the answer stays for Shelter.</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.CivilianBehavior.Panic")]
        public static void Deactivate_Panic(ref CivilianParams p, ref PanicState ws, Entity self, EntityRepository world)
        {
            if (Gestures.Of(world, self) == GestureKind.PanicRun) Gestures.Set(world, self, GestureKind.None);
            PostureNodes.Drop(world, ws.Sensor);
            ws.Sensor = default;
            ws.Since = (SimInstant)0;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13481</c> (📄 docs/designs/animals/DESIGN_Sea_Animals.md SA-5) — SWIM ASHORE: frightened in the water (a fin), he swims for the nearest shore and does not stop until he is out, however soon his fright fades.
        /// ⛔ Before, he cowered where he was and, calm again, went on bathing beside the shark. Running.
        /// </summary>
        [SharedAiAction]
        public static NodeStatus SwimAshore(ref CivilianParams p, ref PanicState ws, Entity self, EntityRepository world)
        {
            CivilianMind.SetMode(world, self, CivilianMode.Panic);
            if (ws.Ashore != 1) return NodeStatus.Running;
            if (ws.Moving == 0)
            {
                if (LocomotionMoveTo.Issue(world, self, ws.Shelter, p.PanicSpeed, 1.5f, MoveGait.Upright, onSurface: true, source: MoveSource.Flee)) ws.Moving = 1;
                else ws.Ashore = 2;
                return NodeStatus.Running;
            }
            if (LocomotionMoveTo.Status(world, self) != NodeStatus.Running) { ws.Ashore = 2; ws.Moving = 0; }
            return NodeStatus.Running;
        }

        [SharedAiCondition] public static bool MakesForTheShore(ref CivilianParams p, ref PanicState ws, Entity self, EntityRepository world) => ws.Ashore == 1;
        [SharedAiCondition] public static bool OutOfTheWater(ref CivilianParams p, ref PanicState ws, Entity self, EntityRepository world) => ws.Ashore == 2;

        /// <summary>How far he looks for a shore (m), in steps of this (m); a few metres up the beach he stops.</summary>
        public const float ShoreWithinM = 400f, ShoreStepM = 4f, UpTheBeachM = 6f;

        /// <summary>The nearest dry ground across the water, not past what frightens him when that is near. Asked once, as he panics.</summary>
        private static bool NearestShore(Entity self, EntityRepository world, out Vector3 goal)
        {
            goal = default;
            if (!world.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() || world.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() is not { } terrain) return false;
            var water = Fdp.Toolkit.Terrain.TerrainWater.Of(terrain);
            var me = world.GetComponentRO<SimTransform>(self).Position.AsVector3;
            var threat = Vector2.Zero;
            if (world.HasComponent<Fear>(self) && world.GetComponentRO<Fear>(self) is { HasFrightFrom: not 0 } fear)
            {
                threat = new Vector2(fear.FrightFrom.X - me.X, fear.FrightFrom.Y - me.Y);
                threat = threat.Length() is > 0.5f and < 40f ? Vector2.Normalize(threat) : Vector2.Zero;
            }
            for (float d = ShoreStepM; d <= ShoreWithinM; d += ShoreStepM)
                for (int i = 0; i < 32; i++)
                {
                    float a = i * MathF.Tau / 32f;
                    var way = new Vector2(MathF.Cos(a), MathF.Sin(a));
                    if (Vector2.Dot(way, threat) > 0.7f) continue;
                    var at = new Vector2(me.X, me.Y) + way * d;
                    if (water.DepthAt(terrain, at) > 0.05f || water.DepthAt(terrain, at + way * UpTheBeachM) > 0.05f || !Inside(terrain, at + way * UpTheBeachM)) continue;
                    at += way * UpTheBeachM;
                    goal = new Vector3(at, terrain.GroundHeightAt(at.X, at.Y));
                    return true;
                }
            return false;
        }

        /// <summary>⛔ Past the terrain's edge there is no water either, and no beach.</summary>
        private static bool Inside(Fdp.Toolkit.Terrain.TerrainWorld terrain, Vector2 at)
            => at.X > terrain.BoundsMin.X && at.Y > terrain.BoundsMin.Y && at.X < terrain.BoundsMax.X && at.Y < terrain.BoundsMax.Y;

        /// <summary>⭐ <c>CE-2236</c> — Shelter: he runs upright to the point inside; the mover opens a closed door on the way
        /// (<c>DoorPassageSystem</c>). Arrived — or inside the footprint and clear of the doorway — he is in; the way failing sends him to cower. Running.</summary>
        [SharedAiAction]
        public static NodeStatus Shelter(ref CivilianParams p, ref PanicState ws, Entity self, EntityRepository world)
        {
            CivilianMind.SetMode(world, self, CivilianMode.Shelter);
            if (SeesAnAnimalWorthCalling(world, self, out _, out _)) RememberBlast(in p, self, world);   // ⭐ CE-13379 — running from it, he takes note of it
            if (ws.Arrived != 0 || ws.Failed != 0) return NodeStatus.Running;
            if (ClearOfTheDoorway(world, self, ws.Shelter)) { ws.Arrived = 1; LocomotionMoveTo.Stop(world, self); return NodeStatus.Running; }
            if (ws.Moving == 0)
            {
                if (LocomotionMoveTo.Issue(world, self, ws.Shelter, p.PanicSpeed, 1f, MoveGait.Upright, onSurface: true, source: MoveSource.Flee)) ws.Moving = 1;
                else ws.Failed = 1;
                return NodeStatus.Running;
            }
            var status = LocomotionMoveTo.Status(world, self);
            if (status == NodeStatus.Success) ws.Arrived = 1;
            else if (status == NodeStatus.Failure) ws.Failed = 1;
            return NodeStatus.Running;
        }

        /// <summary>⭐ <c>CE-13469</c> — he is inside, and so is the spot this far behind him on his way to the shelter: out of the doorway. ⛔ Inside by a hair was enough: 📐 lc-showcase-crowd-panic and lc-showcase-dog-attack, people
        /// "hid" standing IN the doorway, in the way of the next one, the door shut on them, and walked off through it.</summary>
        private static bool ClearOfTheDoorway(EntityRepository world, Entity self, Vector3 shelter)
        {
            if (!IsIndoors(world, self)) return false;
            var me = world.GetComponentRO<SimTransform>(self).Position.AsVector3;
            var way = new Vector2(shelter.X - me.X, shelter.Y - me.Y);
            return way.LengthSquared() < 1e-4f || IsIndoors(world, me - new Vector3(Vector2.Normalize(way) * InFromTheDoorM, 0f));
        }

        private const float InFromTheDoorM = 1.2f;

        /// <summary>Leaving the run (in, or failed): he stops.</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.CivilianBehavior.Shelter")]
        public static void Deactivate_Shelter(ref CivilianParams p, ref PanicState ws, Entity self, EntityRepository world)
        {
            LocomotionMoveTo.Stop(world, self);
            ws.Moving = 0;
        }

        /// <summary>⭐ <c>CE-2236</c> (R-4035) — Inside: he stays where he is for a random hide time, then deletes himself
        /// (<see cref="DestroyEntityCommand"/> — CGF created him, so the delete goes out on the wire, §5a M-1). Running.</summary>
        [SharedAiAction]
        public static NodeStatus Inside(ref CivilianParams p, ref PanicState ws, Entity self, EntityRepository world)
        {
            CivilianMind.SetMode(world, self, CivilianMode.Inside);
            if (SeesAnAnimalWorthCalling(world, self, out _, out _)) RememberBlast(in p, self, world);   // ⭐ CE-13379 — it came in after him
            LocomotionMoveTo.Stop(world, self);
            double now = world.SimulationTime;
            if (ws.HideUntil == 0)
            {
                var rng = SimRng.FromSim((int)self.Index, 0x22361, (float)now);
                ws.HideUntil = (SimInstant)(now + p.HideMinSeconds + rng.NextSingle() * (p.HideMaxSeconds - p.HideMinSeconds));
            }
            if (ws.Deleted == 0 && now >= ws.HideUntil && !OwesACall(world, self) && world.HasComponent<NetworkIdentity>(self))
            {
                world.Bus.PublishManaged(new DestroyEntityCommand
                {
                    NetworkId = world.GetComponentRO<NetworkIdentity>(self).Value,
                    Reason = "civilian hid inside a building (CE-2236)",
                });
                ws.Deleted = 1;
            }
            return NodeStatus.Running;
        }

        /// <summary>⭐ <c>CE-2236</c> — Cower: no shelter in reach, he crouches where he is and cowers (<see cref="Effects.SetCowering"/>,
        /// replicated — every map draws it). Running until his fear falls below panic.</summary>
        [SharedAiAction]
        public static NodeStatus Cower(ref CivilianParams p, Entity self, EntityRepository world)
        {
            CivilianMind.SetMode(world, self, CivilianMode.Cower);
            RememberBlast(in p, self, world);   // ⭐ CE-15049
            LocomotionMoveTo.Stop(world, self);
            StanceRequest.Set(world, self, StanceId.Crouched, CrouchSeconds);
            Effects.SetCowering(world, self, true);
            return NodeStatus.Running;
        }

        /// <summary>Leaving the cower: he stops cowering and stands up.</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.CivilianBehavior.Cower")]
        public static void Deactivate_Cower(ref CivilianParams p, Entity self, EntityRepository world)
        {
            Effects.SetCowering(world, self, false);
            StanceRequest.Set(world, self, StanceId.Standing, CrouchSeconds);
        }

        // ───────────────────────── CE-13320 — the cordon's explicit warning ─────────────────────────

        /// <summary>⛔ How far a policeman's warning carries (m) — the same ear as every other shout.</summary>
        public const float WarningEarshotM = 25f;

        /// <summary>⭐ How far he walks away before he is satisfied he has complied (m).</summary>
        public const float DisperseMetres = 35f;

        /// <summary>⛔ He stops dispersing this long after the LAST warning, even if he has not made the distance (a wall, a crowd).</summary>
        public const float DisperseSeconds = 20f;

        /// <summary>
        /// ⭐⭐ <c>CE-13320</c> (Living City S4; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §22.3) — DISPERSING: he was
        /// told to move away by a policeman, and he does — ⭐ straight away from the man who warned him, not to a shelter and not in panic.
        /// He is not afraid; he is COMPLYING, which is why this is its own mode and not <c>Panic</c>.
        /// </summary>
        [SharedAiAction]
        public static NodeStatus Dispersing(ref CivilianParams p, ref DisperseState ws, Entity self, EntityRepository world)
        {
            CivilianMind.SetMode(world, self, CivilianMode.Dispersing);
            if (!world.HasComponent<SimTransform>(self)) return NodeStatus.Running;
            if (WeaponInView.Now(world, self))   // ⭐ CE-13380 — away from the man with the weapon, wherever he walks
            {
                if (SeesAWeaponWorthCalling(world, self) || HearsShots(world, self)) RememberBlast(in p, self, world);
                var from = (Vector3)world.GetComponentRO<Fear>(self).FrightFrom;
                bool again = ws.Has == 0 || Vector3.DistanceSquared(from, ws.From) > WeaponMovedMetres * WeaponMovedMetres;
                if (again)
                {
                    var walks = ws.Has != 0 ? from - ws.From : Vector3.Zero;   // how far he has walked since the last turn: his heading
                    ws.From = from;
                    ws.Has = 1;
                    ws.Since = (SimInstant)world.SimulationTime;
                    var here = (Vector3)world.GetComponentRO<SimTransform>(self).Position;
                    LocomotionMoveTo.Issue(world, self, here + OutOfHisWay(here, from, walks, self) * DisperseMetres, p.WalkSpeed > 0f ? p.WalkSpeed : 1.4f, 1.5f);
                    return NodeStatus.Running;
                }
                ws.Since = (SimInstant)world.SimulationTime;
            }
            if (ws.Has == 0) return NodeStatus.Running;
            var me = world.GetComponentRO<SimTransform>(self).Position;
            var away = new Vector3(me.X - ws.From.X, me.Y - ws.From.Y, 0f);
            float len = away.Length();
            away = len > 0.01f ? away / len : new Vector3(1f, 0f, 0f);   // ⛔ standing ON him: any way out beats none
            if (LocomotionMoveTo.Status(world, self) != NodeStatus.Running)
                LocomotionMoveTo.Issue(world, self, me + away * DisperseMetres, p.WalkSpeed > 0f ? p.WalkSpeed : 1.4f, 1.5f);
            return NodeStatus.Running;
        }

        /// <summary>Leaving the dispersal: the walk stops and the mark is cleared.</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.CivilianBehavior.Dispersing")]
        public static void Deactivate_Dispersing(ref CivilianParams p, ref DisperseState ws, Entity self, EntityRepository world)
        {
            LocomotionMoveTo.Stop(world, self);
            ws = default;
        }

        /// <summary>⭐ <c>CE-13380</c> — he turns away anew once the man with the weapon has moved this far (m).</summary>
        public const float WeaponMovedMetres = 4f;

        /// <summary>⭐ <c>CE-13380</c> — which way out of the way of a man at <paramref name="man"/> who has just walked <paramref name="walks"/>: straight away from him, or, when he is coming this way, to the SIDE and a
        /// little on, so he can pass. 📐 s6-weapon-in-view: straight away, six people walked up the street in front of him the whole way.</summary>
        public static Vector3 OutOfHisWay(Vector3 me, Vector3 man, Vector3 walks, Entity self)
        {
            var away = new Vector2(me.X - man.X, me.Y - man.Y);
            away = away.LengthSquared() > 1e-4f ? Vector2.Normalize(away) : Vector2.UnitX;
            var heading = new Vector2(walks.X, walks.Y);
            if (heading.LengthSquared() < 1f) return new Vector3(away, 0f);
            heading = Vector2.Normalize(heading);
            if (Vector2.Dot(away, heading) < 0.5f) return new Vector3(away, 0f);   // he is not coming this way
            var side = new Vector2(-heading.Y, heading.X);
            float at = Vector2.Dot(away, side);
            if (at < -0.02f || MathF.Abs(at) <= 0.02f && (self.Index & 1) == 0) side = -side;   // the side he is on already; straight ahead of him, his own
            return new Vector3(Vector2.Normalize(side + heading * 0.3f), 0f);
        }

        /// <summary>⭐⭐ <c>CE-13380</c> — he sees a man with a weapon (<see cref="WeaponInView"/>) and is not frightened enough to stop: he keeps away.</summary>
        [SharedAiCondition]
        public static bool KeepsAway(ref CivilianParams p, Entity self, EntityRepository world)
            => WeaponInView.Now(world, self) && !Frightened(ref p, self, world);

        /// <summary>⭐⭐ <c>CE-13380</c> — a weapon is aimed at HIM: he freezes with his hands up.</summary>
        [SharedAiCondition]
        public static bool Threatened(ref CivilianParams p, Entity self, EntityRepository world) => WeaponInView.Now(world, self, WeaponInView.AimedAtHim);

        /// <summary>⭐ <c>CE-13380</c> — the share of those who see a weapon who phone the police: one or two, never the whole street.</summary>
        public const float WeaponCallShare = 0.3f;

        private static bool SeesAWeaponWorthCalling(EntityRepository world, Entity self)
            => WeaponInView.Now(world, self) && Share(self, 0x13380Cu) < WeaponCallShare || WeaponInView.Now(world, self, WeaponInView.AimedAtHim);   // ⭐ CE-13381 — the man it is aimed at always calls, once he can

        /// <summary>
        /// ⭐⭐ <c>CE-13320</c> — WAS HE JUST WARNED OFF? A policeman within earshot is saying <c>UtteranceKind.Warning</c>.
        /// ⭐ The guard also STAMPS where it came from, so the dispersal knows which way is away and a fresh warning restarts the clock.
        /// ⛔ Hearing is SHARED (<c>Utterances.HeardWithin</c>), never a civilian-only copy.
        /// </summary>
        public static bool WarnedOff(ref CivilianParams p, ref DisperseState ws, Entity self, EntityRepository world)
        {
            double now = world.SimulationTime;
            if (!Utterances.HeardWithin(world, self, UtteranceKind.StepBack, WarningEarshotM, now, out var speaker)   // ⭐ CE-13494 — the cordon's own words
                && !Utterances.HeardWithin(world, self, UtteranceKind.Warning, WarningEarshotM, now, out speaker)) return false;
            if (!world.HasComponent<SimTransform>(speaker)) return false;
            ws.From = world.GetComponentRO<SimTransform>(speaker).Position;
            ws.Has = 1;
            ws.Since = (SimInstant)now;
            return true;
        }

        /// <summary>
        /// ⭐ <c>CE-13320</c> — HAS HE COMPLIED? He is <see cref="DisperseMetres"/> from where he was warned, or <see cref="DisperseSeconds"/>
        /// have passed since the last warning — a wall or a crowd can stop a man making the distance, and he does not walk for ever.
        /// </summary>
        public static bool Dispersed(ref CivilianParams p, ref DisperseState ws, Entity self, EntityRepository world)
        {
            if (ws.Has == 0) return true;
            if (world.SimulationTime - (double)ws.Since > DisperseSeconds) return true;
            if (!world.HasComponent<SimTransform>(self)) return false;
            var me = world.GetComponentRO<SimTransform>(self).Position;
            float dx = me.X - ws.From.X, dy = me.Y - ws.From.Y;
            return dx * dx + dy * dy >= DisperseMetres * DisperseMetres;
        }

        /// <summary>⭐ <c>CE-2237</c> — Gather: he walks to a spot on a ring round the incident (his own bearing from it, the ring
        /// <see cref="CrowdRules.RingMetres"/> plus a jitter that is his) and stands there looking on. A focus that moved sends him again. Running.</summary>
        [SharedAiAction]
        public static NodeStatus Gather(ref CivilianParams p, ref GatherState ws, Entity self, EntityRepository world)
        {
            CivilianMind.SetMode(world, self, CivilianMode.Gather);
            if (HeardACrash(world, self) || SeesAFightWorthCalling(world, self)) RememberBlast(in p, self, world);   // ⭐ CE-13364, CE-13378
            if (!world.HasComponent<CivilianState>(self) || !world.HasComponent<SimTransform>(self)) return NodeStatus.Running;
            ref readonly var mind = ref world.GetComponentRO<CivilianState>(self);
            if (mind.HasFocus == 0) return NodeStatus.Running;
            if (ws.Moving != 0 || ws.Arrived != 0)
            {
                if (Vector3.DistanceSquared(ws.FocusAt, mind.Focus) > 9f) { ws.Moving = 0; ws.Arrived = 0; }   // the focus moved: go again
                else if (ws.Moving != 0)
                {
                    var status = LocomotionMoveTo.Status(world, self);
                    if (status != NodeStatus.Running) { ws.Moving = 0; ws.Arrived = 1; }
                    return NodeStatus.Running;
                }
                else return NodeStatus.Running;
            }
            ws.FocusAt = mind.Focus;
            ws.Target = RingPoint(mind.Focus, world.GetComponentRO<SimTransform>(self).Position, (int)self.Index);
            if (LocomotionMoveTo.Issue(world, self, ws.Target, p.WalkSpeed, 1f, MoveGait.Upright, onSurface: true, source: MoveSource.Wander)) ws.Moving = 1;
            else ws.Arrived = 1;   // nothing to walk with: he looks on from where he is
            return NodeStatus.Running;
        }

        /// <summary>⭐ <c>CE-7030</c> (City Battle §3c) — Watch: he stops where he is and looks on; a share of the watchers (fixed by who he is)
        /// holds his phone up to film it. ⚠ He does not turn to face it: there is no facing request for a standing man (§5f ③'s limit).</summary>
        [SharedAiAction]
        public static NodeStatus Watch(ref CivilianParams p, Entity self, EntityRepository world)
        {
            CivilianMind.SetMode(world, self, CivilianMode.Watch);
            LocomotionMoveTo.Stop(world, self);
            if (Share(self, 0x27d4eb2fu) < p.FilmShare) Hold(world, self, HeldItemKind.Phone);
            return NodeStatus.Running;
        }

        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.CivilianBehavior.Watch")]
        public static void Deactivate_Watch(ref CivilianParams p, Entity self, EntityRepository world)
            => PutAway(world, self, HeldItemKind.Phone);

        /// <summary>Leaving the onlookers: he stops; a next gathering starts with a walk.</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.CivilianBehavior.Gather")]
        public static void Deactivate_Gather(ref CivilianParams p, ref GatherState ws, Entity self, EntityRepository world)
        {
            LocomotionMoveTo.Stop(world, self);
            ws = default;
        }

        /// <summary>⭐ <c>CE-2240</c> — Protest: he walks to his spot on a ring round the protest point, then mills — a short slow step
        /// every few seconds — with a sign held the whole time or his fist raised now and then (<see cref="Gestures"/>). Running until fear
        /// past panic (or a wound) takes him out.</summary>
        [SharedAiAction]
        public static NodeStatus Protest(ref CivilianParams p, ref ProtestState ws, Entity self, EntityRepository world)
        {
            CivilianMind.SetMode(world, self, CivilianMode.Protest);
            MarkInstigator(in p, self, world);   // ⭐ CE-2238
            double now = world.SimulationTime;
            if (ws.Started == 0)
            {
                if (!world.HasComponent<SimTransform>(self)) return NodeStatus.Running;
                ws = default;
                ws.Started = 1;
                var rng = SimRng.FromSim((int)self.Index, 0x22400, 0f);
                ws.Sign = rng.NextSingle() < SignShare ? (byte)1 : (byte)0;
                ws.Spot = RingPoint(p.ProtestAt, world.GetComponentRO<SimTransform>(self).Position, (int)self.Index, ProtestRingMetres, ProtestRingJitterMetres);
                ws.Moving = LocomotionMoveTo.Issue(world, self, ws.Spot, p.WalkSpeed, 1f, MoveGait.Upright, onSurface: true, source: MoveSource.Wander) ? (byte)1 : (byte)0;
                Gestures.Set(world, self, ws.Sign != 0 ? GestureKind.HoldSign : GestureKind.None);
            }
            if (ws.Moving != 0)
            {
                if (LocomotionMoveTo.Status(world, self) == NodeStatus.Running) return Gesture(ref ws, self, world, now);
                ws.Moving = 0;
                var rng = SimRng.FromSim((int)self.Index, 0x22401 + ws.Steps, (float)now);
                ws.NextMillAt = (SimInstant)(now + MillMinSeconds + rng.NextSingle() * (MillMaxSeconds - MillMinSeconds));
            }
            else if (now >= ws.NextMillAt && ws.NextMillAt > 0)
            {
                var rng = SimRng.FromSim((int)self.Index, 0x22402 + ws.Steps, (float)now);
                float a = rng.NextSingle() * MathF.PI * 2f, r = MillMetres * MathF.Sqrt(rng.NextSingle());
                var step = new Vector3(ws.Spot.X + r * MathF.Cos(a), ws.Spot.Y + r * MathF.Sin(a), ws.Spot.Z);
                ws.Steps++;
                if (LocomotionMoveTo.Issue(world, self, step, MillSpeed, 0.5f, MoveGait.Upright, onSurface: true, source: MoveSource.Wander)) ws.Moving = 1;
                else ws.NextMillAt = (SimInstant)(now + MillMaxSeconds);
            }
            return Gesture(ref ws, self, world, now);
        }

        /// <summary>A sign carrier holds it; the others raise a fist a few seconds, then rest a few, on their own clock.</summary>
        private static NodeStatus Gesture(ref ProtestState ws, Entity self, EntityRepository world, double now)
        {
            if (ws.Sign != 0 || now < ws.NextGestureAt) return NodeStatus.Running;
            var rng = SimRng.FromSim((int)self.Index, 0x22403 + ws.Steps * 7 + ws.FistUp, (float)now);
            ws.FistUp = ws.FistUp != 0 ? (byte)0 : (byte)1;
            ws.NextGestureAt = (SimInstant)(now + (ws.FistUp != 0
                ? FistMinSeconds + rng.NextSingle() * (FistMaxSeconds - FistMinSeconds)
                : RestMinSeconds + rng.NextSingle() * (RestMaxSeconds - RestMinSeconds)));
            Gestures.Set(world, self, ws.FistUp != 0 ? GestureKind.FistRaised : GestureKind.None);
            return NodeStatus.Running;
        }

        /// <summary>Leaving the protest: he stops, lowers his arms (the gesture goes out as None) and a next protest starts afresh.</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.CivilianBehavior.Protest")]
        public static void Deactivate_Protest(ref CivilianParams p, ref ProtestState ws, Entity self, EntityRepository world)
        {
            LocomotionMoveTo.Stop(world, self);
            Gestures.Set(world, self, GestureKind.None);
            ws = default;
        }

        /// <summary>⭐ <c>CE-2238</c> (§5i) — Riot: fist raised, he goes for the nearest forces person within <see cref="RiotReachMetres"/> and,
        /// within <see cref="Melee.ReachMetres"/>, strikes him every <see cref="Melee.CooldownSeconds"/> (not while he is down). His first
        /// blow is his HOSTILE ACT (<see cref="HostileActs.Commit"/>: his side flips to Hostile). With nobody in reach he stands. Running
        /// until his anger falls, his fear passes panic, or a wound.</summary>
        [SharedAiAction]
        public static NodeStatus Riot(ref CivilianParams p, ref RiotState ws, Entity self, EntityRepository world)
        {
            CivilianMind.SetMode(world, self, CivilianMode.Riot);
            MarkInstigator(in p, self, world);
            if (Gestures.Of(world, self) != GestureKind.FistRaised) Gestures.Set(world, self, GestureKind.FistRaised);
            if (Stones.InHand(world, self)) Hold(world, self, HeldItemKind.Throwable);   // ⭐ CE-2248 HD-2 — a stone in his hand shows
            else PutAway(world, self, HeldItemKind.Throwable);
            double now = world.SimulationTime;
            if (now >= ws.NextLookAt || !Standing(world, ws.Target))
            {
                ws.Target = NearestForces(world, self, RiotReachMetres);
                ws.NextLookAt = (SimInstant)(now + RiotLookSeconds);
            }
            // ⭐ CE-2238 part 2 (§5i.2) — empty hands in a stone source: bend for stones first
            if (ws.BendUntil > 0)
            {
                if (now < ws.BendUntil) return NodeStatus.Running;
                ws.BendUntil = (SimInstant)0;
                ItemSources.Refill(world, self);
                StanceRequest.Set(world, self, StanceId.Standing, CrouchSeconds);
            }
            else if (!Stones.InHand(world, self) && CanFill(world, self))
            {
                if (ws.Moving != 0) { LocomotionMoveTo.Stop(world, self); ws.Moving = 0; }
                StanceRequest.Set(world, self, StanceId.Crouched, CrouchSeconds);
                ws.BendUntil = (SimInstant)(now + BendSeconds);
                return NodeStatus.Running;
            }
            if (ws.Target.IsNull)
            {
                if (ws.Moving != 0) { LocomotionMoveTo.Stop(world, self); ws.Moving = 0; }
                return NodeStatus.Running;
            }
            var target = world.GetComponentRO<SimTransform>(ws.Target).Position;
            float range = Vector2.Distance(new Vector2(target.X, target.Y), new Vector2(world.GetComponentRO<SimTransform>(self).Position.X, world.GetComponentRO<SimTransform>(self).Position.Y));
            if (range >= ThrowMinMetres && range <= ThrowMaxMetres && Stones.InHand(world, self))
            {
                if (ws.Moving != 0) { LocomotionMoveTo.Stop(world, self); ws.Moving = 0; }
                if (now >= ws.NextThrowAt && Stones.Throw(world, self, target))
                {
                    HostileActs.Commit(world, self, HostileActKind.NonLethal);   // the first stone is his act, as the blow is
                    ws.NextThrowAt = (SimInstant)(now + ThrowCooldownSeconds);
                }
                return NodeStatus.Running;
            }
            if (Melee.InReach(world, self, ws.Target))
            {
                if (ws.Moving != 0) { LocomotionMoveTo.Stop(world, self); ws.Moving = 0; }
                if (now >= ws.NextStrikeAt && !Effects.IsKnockedDown(world, ws.Target) && Melee.Strike(world, self, ws.Target))
                {
                    HostileActs.Commit(world, self, HostileActKind.NonLethal);
                    ws.NextStrikeAt = (SimInstant)(now + Melee.CooldownSeconds);
                }
                return NodeStatus.Running;
            }
            // ⭐ CE-2238 part 3 (§5i.3 PK-1, PK-2) — empty hands, someone to throw at, nobody in reach: the nearest LYING throwable (a stone
            //   that missed, a venting canister); in reach, crouch and ask once (backend's RoundPickUp) — the grant lands during the bend
            if (!Stones.InHand(world, self) && Scavenge(world, self, ref ws, now)) return NodeStatus.Running;
            var at = world.GetComponentRO<SimTransform>(ws.Target).Position;
            if (ws.Moving == 0 || Vector2.Distance(new Vector2(ws.Goal.X, ws.Goal.Y), new Vector2(at.X, at.Y)) > 1f)
                if (LocomotionMoveTo.Issue(world, self, at, RiotSpeed, 0.8f, MoveGait.Upright, onSurface: true, source: MoveSource.Attack)) { ws.Moving = 1; ws.Goal = at; }
            return NodeStatus.Running;
        }

        /// <summary>⭐ <c>CE-2238</c> part 3 (§5i.3) — goes for the nearest lying throwable within <see cref="Throwables.SearchMetres"/>: walks
        /// to it, and in reach crouches and asks for it (the bend that follows is the stone source's). False when there is none.</summary>
        private static bool Scavenge(EntityRepository world, Entity self, ref RiotState ws, double now)
        {
            if (ws.Pickup.IsNull || !RoundPickUp.IsLying(world, ws.Pickup))   // a round someone else took is gone: look again
                ws.Pickup = Throwables.Nearest(world, self, Throwables.SearchMetres, out var round) ? round : Entity.Null;
            if (ws.Pickup.IsNull) return false;
            if (RoundPickUp.CanAsk(world, self, ws.Pickup))
            {
                if (ws.Moving != 0) { LocomotionMoveTo.Stop(world, self); ws.Moving = 0; }
                RoundPickUp.Ask(world, self, ws.Pickup);
                ws.Pickup = Entity.Null;
                StanceRequest.Set(world, self, StanceId.Crouched, CrouchSeconds);
                ws.BendUntil = (SimInstant)(now + BendSeconds);
                return true;
            }
            var at = world.GetComponentRO<SimTransform>(ws.Pickup).Position;
            if (ws.Moving == 0 || Vector2.Distance(new Vector2(ws.Goal.X, ws.Goal.Y), new Vector2(at.X, at.Y)) > 0.5f)
                if (LocomotionMoveTo.Issue(world, self, at, RiotSpeed, 0.5f, MoveGait.Upright, onSurface: true, source: MoveSource.Attack)) { ws.Moving = 1; ws.Goal = at; }
            return true;
        }

        /// <summary>Leaving the riot: he stops and lowers his fist; a next riot looks afresh.</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.CivilianBehavior.Riot")]
        public static void Deactivate_Riot(ref CivilianParams p, ref RiotState ws, Entity self, EntityRepository world)
        {
            LocomotionMoveTo.Stop(world, self);
            if (ws.BendUntil > 0) StanceRequest.Set(world, self, StanceId.Standing, CrouchSeconds);   // left mid-bend: he stands up
            Gestures.Set(world, self, GestureKind.None);
            PutAway(world, self, HeldItemKind.Throwable);
            ws = default;
        }

        /// <summary>⭐ <c>CE-2241</c> ① (§5h.3, CV-13a) — Surrender: covered by the forces after his hostile act, he stops and raises his
        /// hands (<see cref="GestureKind.HandsUp"/> — the AI holds its fire at him, <c>HoldSurrender</c>). His side stays Hostile. Running
        /// until nobody has covered him for <see cref="SurrenderHoldSeconds"/>, or a wound.</summary>
        [SharedAiAction]
        public static NodeStatus Surrender(ref CivilianParams p, ref SurrenderState ws, Entity self, EntityRepository world)
        {
            CivilianMind.SetMode(world, self, CivilianMode.Surrender);
            double now = world.SimulationTime;
            if (ws.CoveredAt <= 0 || Threatened(ref p, self, world) || !Covering.By(world, self).IsNull) ws.CoveredAt = (SimInstant)now;
            LocomotionMoveTo.Stop(world, self);
            OnHisFeet.Stand(world, self);   // ⭐ CE-13472
            if (Gestures.Of(world, self) != GestureKind.HandsUp) Gestures.Set(world, self, GestureKind.HandsUp);
            if (Threatened(ref p, self, world)) RememberBlast(in p, self, world);   // ⭐ CE-13381 — the victim will phone
            return NodeStatus.Running;
        }

        /// <summary>Leaving the surrender: his hands come down.</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.CivilianBehavior.Surrender")]
        public static void Deactivate_Surrender(ref CivilianParams p, ref SurrenderState ws, Entity self, EntityRepository world)
        {
            Gestures.Set(world, self, GestureKind.None);
            ws = default;
        }

        /// <summary>⭐ <c>CE-2238</c> — the nearest living, standing PERSON of the forces (Friend and not of the Civilian class,
        /// <see cref="Armament.IsCombatant"/>) within <paramref name="reach"/> of <paramref name="self"/>, or <see cref="Entity.Null"/>.</summary>
        public static Entity NearestForces(EntityRepository world, Entity self, float reach)
        {
            if (!world.HasComponent<SimTransform>(self) || !world.IsComponentTypeRegistered<EntityInfo>()) return Entity.Null;
            var me = world.GetComponentRO<SimTransform>(self).Position;
            float best = reach * reach;
            var found = Entity.Null;
            foreach (var e in world.Query().With<EntityInfo>().With<SimTransform>().Build())
            {
                if (e == self || world.GetComponentRO<EntityInfo>(e).ForceId != ForceId.Friend) continue;
                if (!Standing(world, e) || !Fdp.Toolkit.Physics.Components.PhysicsColliderReaders.IsPerson(world, e) || !Armament.IsCombatant(world, e)) continue;
                var at = world.GetComponentRO<SimTransform>(e).Position;
                float d2 = (at.X - me.X) * (at.X - me.X) + (at.Y - me.Y) * (at.Y - me.Y);
                if (d2 >= best) continue;
                best = d2;
                found = e;
            }
            return found;
        }

        /// <summary>⭐ <c>CE-2238</c> part 2 — he stands in a stone source and his hands have room for what it gives.</summary>
        private static bool CanFill(EntityRepository world, Entity self)
            => world.HasComponent<SimTransform>(self)
               && ItemSources.At(world, world.GetComponentRO<SimTransform>(self).Position, out var source, out _)
               && PersonHands.HasRoom(world, self, source.Ammo);

        /// <summary>Alive, with health left, and not out of the fight.</summary>
        private static bool Standing(EntityRepository world, Entity e)
            => !e.IsNull && world.IsAlive(e) && !(world.HasComponent<Health>(e) && world.GetComponentRO<Health>(e).Current <= 0f)
               && !Fdp.Toolkit.Perception.ThreatDanger.IsOutOfTheFight(world, e);

        /// <summary>⭐ <c>CE-2238</c> — an instigator says so on his mind, where the <see cref="CrowdSystem"/> reads it (and, <c>CE-2241</c> ②,
        /// every protester his attitude).</summary>
        private static void MarkInstigator(in CivilianParams p, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<CivilianState>(self)) return;
            ref var mind = ref world.GetComponentRW<CivilianState>(self);
            mind.Attitude = p.Attitude;   // ⭐ CE-2241 ② (§5m PV-3) — his hidden attitude, on his mind for a reader that is not the HSM
            if (p.Instigator == 0) return;
            if (mind.Instigator == 0) { mind.Instigator = 1; mind.Anger = 1f; }
        }

        /// <summary>⭐ <c>CE-2237</c> — where an onlooker stands: on his own bearing from the focus, <see cref="CrowdRules.RingMetres"/> out plus
        /// a jitter of up to <see cref="CrowdRules.RingJitterMetres"/> in distance and ±30° in bearing, the same for the same man on every run.</summary>
        public static Vector3 RingPoint(Vector3 focus, Vector3 me, int entityIndex)
            => RingPoint(focus, me, entityIndex, CrowdRules.RingMetres, CrowdRules.RingJitterMetres);

        /// <summary>A spot on a ring <paramref name="ring"/> + up to <paramref name="jitter"/> m round <paramref name="focus"/>, on his own bearing ±30°.</summary>
        public static Vector3 RingPoint(Vector3 focus, Vector3 me, int entityIndex, float ring, float jitter)
        {
            var rng = SimRng.FromSim(entityIndex, 0x22370, 0f);
            float bearing = MathF.Atan2(me.Y - focus.Y, me.X - focus.X);
            if (float.IsNaN(bearing)) bearing = 0f;
            bearing += (rng.NextSingle() - 0.5f) * (MathF.PI / 3f);
            float r = ring + rng.NextSingle() * jitter;
            return new Vector3(focus.X + r * MathF.Cos(bearing), focus.Y + r * MathF.Sin(bearing), focus.Z);
        }

        /// <summary>One leg away from where the fright came from (or straight on when it is unknown), upright, at panic speed. ⭐ <c>CE-13312</c> (SD-3):
        /// after a blast, to the point clear of it (<see cref="ClearOfBlast"/>). True when he set off.</summary>
        private static bool Flee(in CivilianParams p, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<SimTransform>(self) || !world.HasComponent<Fear>(self)) return false;
            ref readonly var fear = ref world.GetComponentRO<Fear>(self);
            if (fear.HasFrightFrom == 0) return false;
            if (fear.LastClass != (byte)SoundSourceClass.Explosion || !ClearOfBlast(in p, self, world, out var goal))
            {
                if (p.FleeMetres <= 0f) return false;
                var me = world.GetComponentRO<SimTransform>(self).Position;
                var away = new Vector2(me.X - fear.FrightFrom.X, me.Y - fear.FrightFrom.Y);
                if (away.LengthSquared() < 1e-4f) return false;
                away = Vector2.Normalize(away) * p.FleeMetres;
                goal = new Vector3(me.X + away.X, me.Y + away.Y, me.Z);
            }
            return LocomotionMoveTo.Issue(world, self, goal, p.PanicSpeed, 2f, MoveGait.Upright, onSurface: true, source: MoveSource.Flee);
        }

        /// <summary>He stands inside a building he could hide in (the shelter query's <see cref="InsideTest"/> question).</summary>
        public static bool IsIndoors(EntityRepository world, Entity self)
            => world.HasComponent<SimTransform>(self) && IsIndoors(world, world.GetComponentRO<SimTransform>(self).Position.AsVector3);

        private static bool IsIndoors(EntityRepository world, Vector3 at)
        {
            if (!world.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>()) return false;
            return InsideTest.IsInside(world.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>()!, new Vector2(at.X, at.Y), out _);
        }

        // ── guards ───────────────────────────────────────────────────────────────────────────────────────────────────

        /// <summary>His fear has reached <see cref="CivilianParams.AlarmAt"/>.</summary>
        [SharedAiCondition]
        public static bool Frightened(ref CivilianParams p, Entity self, EntityRepository world)
            => CivilianMind.FearOf(world, self) >= p.AlarmAt * (Bold(in p, self) ? BoldAlarmFactor : 1f);   // ⭐ CE-7031 — a bold man holds longer

        /// <summary>⭐ <c>CE-7031</c> — he is one of the bold share (fixed by who he is: the same man is bold every run and on every node).</summary>
        public static bool Bold(in CivilianParams p, Entity self) => p.BoldShare > 0f && Share(self, 0x5bd1e995u) < p.BoldShare;

        /// <summary>A fixed share in [0, 1) for <paramref name="self"/> and a salt — per man, never random per tick, the same on every node.</summary>
        private static float Share(Entity self, uint salt) => (((uint)self.Index * 2654435761u) ^ salt) * 2654435761u / 4294967296f;

        /// <summary>⭐ <c>CE-7030</c> (City Battle §3c) — CURIOUS: watching is on, he heard fighting within <see cref="WatchFreshSeconds"/>, it
        /// came from no nearer than <see cref="WatchMinMetres"/> (a bold man <see cref="BoldWatchMinMetres"/>) and no farther than
        /// <see cref="CivilianParams.WatchMaxMetres"/>, and it has not frightened him.</summary>
        [SharedAiCondition]
        public static bool Curious(ref CivilianParams p, Entity self, EntityRepository world)
        {
            if (p.WatchMaxMetres <= 0f || !world.HasComponent<Fear>(self) || !world.HasComponent<SimTransform>(self)) return false;
            ref readonly var fear = ref world.GetComponentRO<Fear>(self);
            if (fear.HasFrightFrom == 0 || fear.HeardAt <= 0d || world.SimulationTime - fear.HeardAt > WatchFreshSeconds) return false;
            var at = world.GetComponentRO<SimTransform>(self).Position;
            float d = Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(fear.FrightFrom.X, fear.FrightFrom.Y));
            float min = Bold(in p, self) ? BoldWatchMinMetres : WatchMinMetres;
            return d >= min && d <= p.WatchMaxMetres && !Frightened(ref p, self, world);
        }

        [SharedAiCondition]
        public static bool NotCurious(ref CivilianParams p, Entity self, EntityRepository world) => !Curious(ref p, self, world);

        /// <summary>His fear has fallen below <see cref="CivilianParams.CalmBelow"/>.</summary>
        [SharedAiCondition]
        public static bool Calm(ref CivilianParams p, Entity self, EntityRepository world)
            => CivilianMind.FearOf(world, self) < p.CalmBelow;

        /// <summary>⭐ <c>CE-13312</c> (SD-2) — he has just HEARD an explosion (<see cref="BlastFreshSeconds"/>).</summary>
        [SharedAiCondition]
        public static bool BlastFright(ref CivilianParams p, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<Fear>(self)) return false;
            ref readonly var fear = ref world.GetComponentRO<Fear>(self);
            return fear.LastClass == (byte)SoundSourceClass.Explosion && fear.HeardAt > 0 && world.SimulationTime - (double)fear.HeardAt <= BlastFreshSeconds;
        }

        /// <summary>⭐ <c>CE-15049</c> — he remembers a blast or a crash he has not phoned in yet.</summary>
        private static bool OwesACall(EntityRepository world, Entity self)
            => world.IsComponentTypeRegistered<Hrot.Map.Common.Components.WitnessCall>() && world.HasComponent<Hrot.Map.Common.Components.WitnessCall>(self)
               && world.GetComponentRO<Hrot.Map.Common.Components.WitnessCall>(self).Called == 0;

        /// <summary>
        /// ⭐⭐ <c>CE-13333</c> (PL-8, WC-1; 📄 docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §9) — IS HE A WITNESS WITH A CALL DUE? He heard an
        /// Explosion-class sound from within <see cref="CivilianParams.WitnessHeardWithinM"/>, he is not incapacitated, he has not called yet, and his own
        /// seeded shock (<see cref="CivilianParams.CallAfterMinSeconds"/>…<see cref="CivilianParams.CallAfterMaxSeconds"/>) is over.
        /// <para>⭐ The delay is seeded from the MAN, never the time (as <see cref="Frozen"/> is), so the same scenario calls at the same moments.</para>
        /// </summary>
        [SharedAiCondition]
        public static bool WitnessDue(ref CivilianParams p, ref CallState ws, Entity self, EntityRepository world)
        {
            if (Fdp.Toolkit.Terrain.Swim.IsSwimming(world, self)) return false;   // ⭐ CE-13481 — nobody phones while he swims
            if (p.WitnessHeardWithinM <= 0f) return false;
            if (!world.IsComponentTypeRegistered<Hrot.Map.Common.Components.WitnessCall>()
                || !world.HasComponent<Hrot.Map.Common.Components.WitnessCall>(self)) return false;   // he remembers no blast
            if (Fdp.Toolkit.Combat.Injury.IsIncapacitated(world, self)) return false;                  // ⛔ WC-1 — a man who is down never calls
            if (Threatened(ref p, self, world)) return false;                                          // ⛔ CE-13381 — nor one with a weapon held on him
            ref readonly var call = ref world.GetComponentRO<Hrot.Map.Common.Components.WitnessCall>(self);
            return call.Called == 0 && world.SimulationTime >= (double)call.Due;
        }


        /// <summary>⭐ <c>CE-13333</c> (WC-1) — this man's own shock before he phones (s), drawn from WHO HE IS: the same every run.</summary>
        public static float CallDelayOf(in CivilianParams p, Entity self)
        {
            float lo = (float)(double)p.CallAfterMinSeconds, hi = (float)(double)p.CallAfterMaxSeconds;
            if (hi < lo) hi = lo;
            return lo + SimRng.FromSim((int)self.Index, 0x13333, 0f).NextSingle() * (hi - lo);
        }

        /// <summary>⭐ <c>CE-13333</c> (WC-1) — he has made his call: the machine takes him back to his alarm.</summary>
        [SharedAiCondition]
        public static bool Called(ref CivilianParams p, ref CallState ws, Entity self, EntityRepository world)
            => world.IsComponentTypeRegistered<Hrot.Map.Common.Components.WitnessCall>() && world.HasComponent<Hrot.Map.Common.Components.WitnessCall>(self)
               && world.GetComponentRO<Hrot.Map.Common.Components.WitnessCall>(self).Called != 0
               && world.SimulationTime >= (double)world.GetComponentRO<Hrot.Map.Common.Components.WitnessCall>(self).Until;   // ⭐ WC-4 — he has hung up

        /// <summary>
        /// ⭐⭐ <c>CE-13333</c> (PL-8, WC-2 / WC-4) — THE CALL: he stands still with the phone to his ear and reports what HE knows to the dispatch HQ —
        /// the place is the sound's source (<see cref="Fear.FrightFrom"/>), not the true blast point. ⭐ Sent through the ONE report path
        /// (<c>ReportInjection.InjectTo</c>), the same one <c>RaiseRequest</c> uses, so it lands in the HQ's picture and crosses the wire as any request does.
        /// <para>⭐ Parallel (R-4212): he writes his own gesture and his own call state; the report goes in the serial follow-up.</para>
        /// </summary>
        [SharedAiAction]
        public static NodeStatus Calling(ref CivilianParams p, ref CallState ws, Entity self, EntityRepository world)
        {
            CivilianMind.SetMode(world, self, CivilianMode.Alarmed);
            LocomotionMoveTo.Stop(world, self);                       // WC-4 — he stands still while he calls
            Gestures.Set(world, self, GestureKind.PhoneCall);
            if (ws.Called != 0) return world.SimulationTime >= (double)ws.Until ? NodeStatus.Success : NodeStatus.Running;
            ws.Called = 1;
            ws.Until = (SimInstant)(world.SimulationTime + CallSecondsDefault);   // ⭐ WC-4 — he is on the phone long enough to be seen on it
            if (world.HasComponent<Hrot.Map.Common.Components.WitnessCall>(self))
            {
                ref var mem = ref world.GetComponentRW<Hrot.Map.Common.Components.WitnessCall>(self);
                mem.Called = 1;                                                     // ⭐ he calls ONCE (an activity's write persists)
                mem.Until = (SimInstant)(world.SimulationTime + CallSecondsDefault);   // ⭐ WC-4 — and he stays on the phone
            }
            var hq = EmergencyDispatch.HqFor(world, self);
            if (hq.IsNull) return NodeStatus.Success;                  // nobody to call: he still stood and tried (a city with no HQ)
            var from = world.IsComponentTypeRegistered<Hrot.Map.Common.Components.WitnessCall>() && world.HasComponent<Hrot.Map.Common.Components.WitnessCall>(self)
                     ? world.GetComponentRO<Hrot.Map.Common.Components.WitnessCall>(self).From      // ⭐ the place HE remembers
                     : world.HasComponent<Fear>(self) ? (Vector3)world.GetComponentRO<Fear>(self).FrightFrom : default;
            byte wia = EmergencyDispatch.WoundedHeNoticed(world, self, from, p.WitnessHeardWithinM);
            // ⭐ CE-13364 (Everyday Calls §9) — a car crash is ONE call of its own kind, with how many are hurt: the HQ sizes the response from it
            if (world.HasComponent<Hrot.Map.Common.Components.WitnessCall>(self) && world.GetComponentRO<Hrot.Map.Common.Components.WitnessCall>(self).Cue == (byte)Hrot.Map.Common.Components.WitnessCue.Crash)   // ⭐ CE-13372 — one cue among many now
            {
                EmergencyDispatch.Call(world, self, RequestKind.TrafficAccident, from, EmergencyDispatch.HurtHeNoticed(world, self, from, AccidentSightM));
                return NodeStatus.Success;
            }
            // ⭐⭐ CE-13381 (Everyday Calls §12) — a man with a gun is a call of its own kind: the police alone, and they look for HIM. ⛔ As a plain Police call it brought the whole response to a bomb
            if (world.HasComponent<Hrot.Map.Common.Components.WitnessCall>(self) && world.GetComponentRO<Hrot.Map.Common.Components.WitnessCall>(self) is { Cue: (byte)Hrot.Map.Common.Components.WitnessCue.Weapon } saw)
            {
                EmergencyDispatch.Call(world, self, RequestKind.ArmedMan, from, subject: saw.Who);
                return NodeStatus.Success;
            }
            // ⭐⭐ CE-13391 (Everyday Calls §15) — "they are shooting": the police, an armed response team, and an ambulance when he can see somebody down
            if (world.HasComponent<Hrot.Map.Common.Components.WitnessCall>(self) && world.GetComponentRO<Hrot.Map.Common.Components.WitnessCall>(self).Cue == (byte)Hrot.Map.Common.Components.WitnessCue.Gunfire)
            {
                EmergencyDispatch.Call(world, self, RequestKind.ShotsFired, from);
                if (wia > 0) EmergencyDispatch.Call(world, self, RequestKind.Casevac, from, wia);
                return NodeStatus.Success;
            }
            // ⭐⭐ CE-13379 (Everyday Calls §17) — "an animal is attacking people": a small call, one police car
            if (world.HasComponent<Hrot.Map.Common.Components.WitnessCall>(self) && world.GetComponentRO<Hrot.Map.Common.Components.WitnessCall>(self).Cue == (byte)Hrot.Map.Common.Components.WitnessCue.Animal)
            {
                EmergencyDispatch.Call(world, self, RequestKind.DangerousAnimal, from);
                return NodeStatus.Success;
            }
            // ⭐ CE-13378 — "two men are fighting": the police only, unless he sees somebody down
            if (world.HasComponent<Hrot.Map.Common.Components.WitnessCall>(self) && world.GetComponentRO<Hrot.Map.Common.Components.WitnessCall>(self).Cue == (byte)Hrot.Map.Common.Components.WitnessCue.CloseAct)
            {
                // ⭐ CE-13396 — a crime names its man (CE-13384), a fight does not
                var who = world.GetComponentRO<Hrot.Map.Common.Components.WitnessCall>(self).Who;
                EmergencyDispatch.Call(world, self, who.IsNull ? RequestKind.Disturbance : RequestKind.Theft, from, subject: who);
                return NodeStatus.Success;
            }
            // ⭐⭐ CE-16046 — "a man is lying here": he SAW him and nothing else, so he asks for an ambulance. ⛔ As a Police call it was taken for a bomb: 📐 lc-showcase-patrol-notices, the ambulance
            //   waited for the cordon to report the scene safe and the man bled to death 100 s after it set out
            if (wia > 0 && world.HasComponent<Hrot.Map.Common.Components.WitnessCall>(self) && world.GetComponentRO<Hrot.Map.Common.Components.WitnessCall>(self).Cue == (byte)Hrot.Map.Common.Components.WitnessCue.Seen)
            {
                EmergencyDispatch.Call(world, self, RequestKind.ManDown, from, wia);
                return NodeStatus.Success;
            }
            // ⭐ WC-2 — what a man actually says: "there has been an explosion" (the POLICE call), and "people are hurt" when he can see them
            //   (the CASEVAC). 📐 The LC-2 bomb macro's own scripted trigger raises exactly this pair; a witness is not more use than that.
            EmergencyDispatch.Call(world, self, RequestKind.Police, from);
            if (wia > 0) EmergencyDispatch.Call(world, self, RequestKind.Casevac, from, wia);
            return NodeStatus.Success;
        }

        /// <summary>⭐ <c>CE-13364</c> — a crash is no bomb: nobody has to get over a shock first, he calls after this share of his delay.</summary>
        public const float CrashCallDelayShare = 0.25f;

        /// <summary>⭐⭐ <c>CE-13372</c> — the share of his shock a man waits before phoning something he SAW happen beside him: sooner than a far bang.</summary>
        public const float SeenCallDelayShare = 0.4f;

        private static bool HeardACrash(EntityRepository world, Entity self)
            => world.HasComponent<Fear>(self) && world.GetComponentRO<Fear>(self).LastClass == (byte)SoundSourceClass.Crash;

        /// <summary>⭐ <c>CE-13364</c> — how near the crash a hurt person belongs to it (m).</summary>
        public const float AccidentSightM = 15f;

        /// <summary>He hangs up: the phone goes away.</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.CivilianBehavior.Calling")]
        public static void Deactivate_Calling(ref CivilianParams p, ref CallState ws, Entity self, EntityRepository world)
        {
            if (Gestures.Of(world, self) == GestureKind.PhoneCall) Gestures.Set(world, self, GestureKind.None);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13333</c> (PL-8, WC-1) — REMEMBER a blast he has just heard, so he can report it once his shock is over. ⚠ Called from the
        /// ACTIVITIES, never from a guard: 📐 measured (CE-15037) an HSM guard is handed its state BY VALUE and a component it adds is dropped, so a
        /// witness can remember nothing from inside one. ⛔ And his live <c>Fear</c> cannot be re-read later — <c>LastClass</c> falls back to 0 as he
        /// calms, long before 20–90 s of shock are over.
        /// </summary>
        /// <summary>⭐⭐ <c>CE-13372</c> — is there something HE CAN SEE worth phoning: a man down within <see cref="WitnessSeenWithinM"/>.
        /// ⛔ Not a perception system — it is <c>EmergencyDispatch.WoundedHeNoticed</c>, the radius scan that already answers "what he noticed".</summary>
        public static bool SeesSomethingWorthCalling(EntityRepository world, Entity self)
            => world.HasComponent<SimTransform>(self)
               && EmergencyDispatch.WoundedHeNoticed(world, self, (Vector3)world.GetComponentRO<SimTransform>(self).Position, WitnessSeenWithinM) > 0;

        /// <summary>⭐ <c>CE-13384</c> (S6 §14) — is a crime being done within <see cref="WitnessSeenWithinM"/> of him (<see cref="CrimeActs.SeenBy"/>, the radius scan, no
        /// allocation)? ⛔ Not a perception system (the CE-13372 fence).</summary>
        public static bool SeesACrimeWorthCalling(EntityRepository world, Entity self)
            => world.HasComponent<SimTransform>(self)
               && CrimeActs.SeenBy(world, self, (Vector3)world.GetComponentRO<SimTransform>(self).Position, WitnessSeenWithinM, out _, out _);

        /// <summary>⭐ <c>CE-13378</c> — the share of a fight's onlookers who phone it in (the others look on, or film).</summary>
        public const float FightCallShare = 0.35f;

        /// <summary>⭐ <c>CE-13378</c> — he looks on at a fight (<see cref="CivilianState.FocusFight"/>) and is one who calls: drawn from who he is.</summary>
        public static bool SeesAFightWorthCalling(EntityRepository world, Entity self)
            => world.HasComponent<CivilianState>(self) && world.GetComponentRO<CivilianState>(self) is { HasFocus: not 0, FocusFight: not 0 } && Share(self, 0x13378u) < FightCallShare;

        /// <summary>⭐ <c>CE-13379</c> — one of those who phone about an animal, fixed by who he is.</summary>
        public static bool CallsAboutAnAnimal(Entity self) => Share(self, 0x13379u) < AnimalCallShare;

        /// <summary>⭐ <c>CE-13379</c> — the share of those who see an animal attack who phone: more than at a fight, it is nobody's private quarrel (📐 s6-buffalo: five saw it, nobody called).</summary>
        public const float AnimalCallShare = 0.6f;

        /// <summary>⭐ <c>CE-13379</c> — he sees an animal attacking (<see cref="AnimalInView"/>) and is one who calls (<see cref="AnimalCallShare"/>, or it hurt him): which, and where.</summary>
        public static bool SeesAnAnimalWorthCalling(EntityRepository world, Entity self, out Entity animal, out Vector3 at)
        {
            animal = Entity.Null; at = default;
            if (!CallsAboutAnAnimal(self) && !IsHurt(world, self)) return false;   // ⭐ whoever it hurt calls, 📐 s6-dog-attack: seven saw it, one was bitten, and none of them was of the share
            animal = AnimalInView.SeenBy(world, self, out at);
            return !animal.IsNull;
        }

        private static bool IsHurt(EntityRepository world, Entity self)
            => world.HasComponent<Health>(self) && world.GetComponentRO<Health>(self) is var h && h.Current < h.Max;

        /// <summary>⭐ <c>CE-13391</c> — the last thing that frightened him was gunfire.</summary>
        private static bool HearsShots(EntityRepository world, Entity self)
            => world.HasComponent<Fear>(self) && world.GetComponentRO<Fear>(self).LastClass is (byte)SoundSourceClass.SmallArms or (byte)SoundSourceClass.HeavyWeapon;

        /// <summary>⭐ <c>CE-16046</c> — the last thing that frightened him was an explosion he HEARD, near enough to report (<see cref="CivilianParams.WitnessHeardWithinM"/>).</summary>
        private static bool HeardABlastNear(in CivilianParams p, EntityRepository world, Entity self)
        {
            if (!world.HasComponent<Fear>(self) || !world.HasComponent<SimTransform>(self)) return false;
            ref readonly var fear = ref world.GetComponentRO<Fear>(self);
            if (fear.LastClass != (byte)SoundSourceClass.Explosion || fear.HeardAt <= 0 || fear.HasFrightFrom == 0 || fear.Seen != 0) return false;
            var at = world.GetComponentRO<SimTransform>(self).Position;
            return new System.Numerics.Vector2(at.X - fear.FrightFrom.X, at.Y - fear.FrightFrom.Y).Length() <= p.WitnessHeardWithinM;
        }

        public static void RememberBlast(in CivilianParams p, Entity self, EntityRepository world)
        {
            if (p.WitnessHeardWithinM <= 0f) return;
            if (!world.IsComponentTypeRegistered<Hrot.Map.Common.Components.WitnessCall>()) return;
            if (world.HasComponent<Hrot.Map.Common.Components.WitnessCall>(self))   // he remembers the FIRST one
            {
                // ⭐ CE-13391 — but a man with a gun who has begun to SHOOT is another call, if he has not made it yet
                if (world.GetComponentRO<Hrot.Map.Common.Components.WitnessCall>(self) is { Called: 0, Cue: (byte)Hrot.Map.Common.Components.WitnessCue.Weapon } && HearsShots(world, self))
                    world.GetComponentRW<Hrot.Map.Common.Components.WitnessCall>(self).Cue = (byte)Hrot.Map.Common.Components.WitnessCue.Gunfire;
                // ⭐ CE-16046 — and one who saw a man go down and THEN heard the bang (it reaches him a tick after it hurt people) says "there has been an explosion", not "a man is lying here".
                //   📐 lc-showcase-square, ir-incident-medics: the first caller at a bombing reported one man down, and its scene was planned round that man
                if (world.GetComponentRO<Hrot.Map.Common.Components.WitnessCall>(self) is { Called: 0, Cue: (byte)Hrot.Map.Common.Components.WitnessCue.Seen } && HeardABlastNear(in p, world, self))
                    world.GetComponentRW<Hrot.Map.Common.Components.WitnessCall>(self).Cue = (byte)Hrot.Map.Common.Components.WitnessCue.Explosion;
                return;
            }
            if (!world.HasComponent<SimTransform>(self)) return;
            // ⛔ `Fear` is the HEARD arm's own requirement, NOT the function's. 📐 Found by CE13372_AManWhoSEESSomeoneDownBesideHim: a man who
            //   merely SEES has no Fear at all, so the old guard returned before the seen arm could ever run.
            bool hasFear = world.HasComponent<Fear>(self);
            bool crash = hasFear && world.GetComponentRO<Fear>(self).LastClass == (byte)SoundSourceClass.Crash;   // ⭐ CE-13364 (Everyday Calls §9)
            var at = (Vector3)world.GetComponentRO<SimTransform>(self).Position;
            bool heard = false, shots = false;
            var from = at;
            double heardAt = 0.0;
            if (hasFear)
            {
                ref readonly var fear = ref world.GetComponentRO<Fear>(self);
                shots = HearsShots(world, self);   // ⭐ CE-13391
                heard = (fear.LastClass == (byte)SoundSourceClass.Explosion || crash || shots) && fear.HeardAt > 0 && fear.HasFrightFrom != 0 && fear.Seen == 0;   // ⭐ CE-13380 — a place he HEARD
                if (heard)
                {
                    from = (Vector3)fear.FrightFrom;
                    heardAt = (double)fear.HeardAt;
                }
            }
            if (heard && new System.Numerics.Vector2(at.X - from.X, at.Y - from.Y).Length() > p.WitnessHeardWithinM) { heard = false; from = at; }
            // ⭐⭐⭐ CE-13372 (S6 §4 row 1) — THE BLAST IS ONE CUE AMONG MANY. Before this the ONLY arrow into WitnessCall started at `Fear.LastClass`,
            //   a HEARD sound, so a civilian who SAW a man go down beside him had no path to a call at all.
            // ⭐ The SEEN arm reuses what already decides "what he noticed" — `EmergencyDispatch.WoundedHeNoticed`, a radius scan with its own cached
            //   query — ⛔ deliberately NOT a new perception system, which this row's design fences out.
            // ⚠ He reports where HE stands: that is what he can honestly say — he saw it here.
            // ⭐ CE-13379 — an animal that attacks, before the people it hurt: "a dog is biting people", not "somebody is hurt"
            bool beast = SeesAnAnimalWorthCalling(world, self, out var animal, out var animalAt) && !heard;
            if (beast) from = animalAt;
            bool seen = beast || !heard && EmergencyDispatch.WoundedHeNoticed(world, self, at, WitnessSeenWithinM) > 0;
            // ⭐ CE-13380 — or a man with a weapon: he reports where THAT man was
            bool weapon = !heard && !seen && SeesAWeaponWorthCalling(world, self);
            if (weapon) { from = (Vector3)world.GetComponentRO<Fear>(self).FrightFrom; seen = true; }
            // ⭐ CE-13378 — or two men fighting (the crowd step showed him where)
            bool fight = !heard && !seen && SeesAFightWorthCalling(world, self);
            if (fight) { from = world.GetComponentRO<CivilianState>(self).Focus; seen = true; }
            // ⭐⭐ CE-13384 (S6 §14) — or a CRIME done near him (a car taken, a door forced, a bag snatched): he reports where it was done, and the man.
            //   📐 Before: drone measured (CE-13377) a possessed civilian take a parked car beside six civilians — nobody reacted, nobody called
            var thief = Entity.Null;
            var actAt = at;
            bool act = !heard && !seen && CrimeActs.SeenBy(world, self, at, WitnessSeenWithinM, out actAt, out thief);
            if (act) { from = actAt; seen = true; }
            if (!heard && !seen) return;
            // ⭐ added WITH its final value (the parallel rule, D-31): an add inside the brain phase lands next tick
            world.AddComponent(self, new Hrot.Map.Common.Components.WitnessCall
            {
                From = from, HasFrom = 1, Called = 0, Who = weapon ? WeaponInView.SeenAt(world, self, from) : act ? thief : beast ? animal : Entity.Null,
                Cue = (byte)(beast ? Hrot.Map.Common.Components.WitnessCue.Animal : fight || act ? Hrot.Map.Common.Components.WitnessCue.CloseAct   // ⭐ CE-13378 a fight · CE-13384 a crime: an act under his nose
                                 : weapon ? Hrot.Map.Common.Components.WitnessCue.Weapon : seen ? Hrot.Map.Common.Components.WitnessCue.Seen
                                  : crash ? Hrot.Map.Common.Components.WitnessCue.Crash
                                  : shots ? Hrot.Map.Common.Components.WitnessCue.Gunfire   // ⭐ CE-13391
                                          : Hrot.Map.Common.Components.WitnessCue.Explosion),   // ⭐ CE-13372
                // ⭐ the delay stays per-cue, as CE-13364's crash share already did: a thing seen under his nose is phoned sooner than a far bang
                Due = (SimInstant)((seen ? world.SimulationTime : heardAt)
                                   + CallDelayOf(in p, self) * (seen ? SeenCallDelayShare : crash ? CrashCallDelayShare : 1f)),
            });
        }

        /// <summary>⭐ <c>CE-13312</c> (SD-1) — he is one who freezes: drawn from who he is, the same every time (no time in the seed).</summary>
        public static bool Frozen(in CivilianParams p, Entity self) => SimRng.FromSim((int)self.Index, 0x13312, 0f).NextSingle() < p.FreezeShare;

        [SharedAiCondition]
        public static bool PanickedAndFlees(ref CivilianParams p, Entity self, EntityRepository world)
            => Panicked(ref p, self, world) && (!Frozen(in p, self) || Fdp.Toolkit.Terrain.Swim.IsSwimming(world, self));   // ⭐ CE-13481 — nobody freezes out of his depth

        [SharedAiCondition]
        public static bool PanickedAndFrozen(ref CivilianParams p, Entity self, EntityRepository world)
            => Panicked(ref p, self, world) && Frozen(in p, self) && !Fdp.Toolkit.Terrain.Swim.IsSwimming(world, self);

        /// <summary>⭐ <c>CE-13312</c> — his drop is over.</summary>
        private static bool Dropped(in DropState ws, EntityRepository world) => ws.Until != 0 && world.SimulationTime >= (double)ws.Until;

        [SharedAiCondition]
        public static bool DroppedFrozen(ref CivilianParams p, ref DropState ws, Entity self, EntityRepository world)
            => Dropped(in ws, world) && Frozen(in p, self);

        [SharedAiCondition]
        public static bool DroppedPanicked(ref CivilianParams p, ref DropState ws, Entity self, EntityRepository world)
            => Dropped(in ws, world) && !Frozen(in p, self) && PanickedWhileDown(in p, in ws, self, world);

        [SharedAiCondition]
        public static bool DroppedAlarmed(ref CivilianParams p, ref DropState ws, Entity self, EntityRepository world)
            => Dropped(in ws, world) && !Frozen(in p, self) && !PanickedWhileDown(in p, in ws, self, world);

        /// <summary>⭐ <c>CE-13312</c> (SD-1 / SD-3) — he gets up panicked when his fear reached panic while he lay flat, not only when it still
        /// stands there: the 2–4 s drop fades a blast's 0.66 at 35 m below 0.6. 🔴 Before: most men 30–36 m from the bomb got up Alarmed and
        /// stayed crouched beside it (ir-blast-civilians).</summary>
        private static bool PanickedWhileDown(in CivilianParams p, in DropState ws, Entity self, EntityRepository world)
            => MathF.Max(ws.Peak, CivilianMind.FearOf(world, self)) >= p.PanicAt;

        /// <summary>⭐ <c>CE-2236</c> — his fear has reached <see cref="CivilianParams.PanicAt"/>.</summary>
        [SharedAiCondition]
        public static bool Panicked(ref CivilianParams p, Entity self, EntityRepository world)
            => CivilianMind.FearOf(world, self) >= p.PanicAt;

        /// <summary>⭐ <c>CE-2241</c> ② (§2.2 "Riot → Panic : fear beats anger", §5m PV-6) — a RIOTER panics only when his fear is past panic
        /// AND at least his anger: the crowd's fright (contagion, at most 0.9 of what he caught it from) does not turn a man angrier than
        /// it; force on HIM (a hit, a stun, gas — fear 1) still does.</summary>
        [SharedAiCondition]
        public static bool FearBeatsAnger(ref CivilianParams p, Entity self, EntityRepository world)
        {
            float fear = CivilianMind.FearOf(world, self);
            return fear >= p.PanicAt && (!world.HasComponent<CivilianState>(self) || fear >= world.GetComponentRO<CivilianState>(self).Anger);
        }

        /// <summary>⭐ <c>CE-2236</c> — his fear has fallen below panic (the cowering ends).</summary>
        [SharedAiCondition]
        public static bool BelowPanic(ref CivilianParams p, Entity self, EntityRepository world)
            => CivilianMind.FearOf(world, self) < p.PanicAt;

        /// <summary>⭐ <c>CE-2241</c> ① — he has committed a hostile act and a forces person covers him (<see cref="Covering.By"/>).</summary>
        [SharedAiCondition]
        public static bool Covered(ref CivilianParams p, Entity self, EntityRepository world)
            => HostileActs.Committed(world, self) && !Covering.By(world, self).IsNull;

        /// <summary>⭐ <c>CE-2241</c> ① — nobody has covered him for <see cref="SurrenderHoldSeconds"/>: his hands come down.</summary>
        [SharedAiCondition]
        public static bool Uncovered(ref CivilianParams p, ref SurrenderState ws, Entity self, EntityRepository world)
            => ws.CoveredAt > 0 && world.SimulationTime - ws.CoveredAt >= SurrenderHoldSeconds && Covering.By(world, self).IsNull;

        /// <summary>⭐ <c>CE-2238</c> — a protester whose anger has reached <see cref="CivilianParams.RiotAt"/> riots — ⭐ <c>CE-2241</c> ②:
        /// HIS threshold, moved by his attitude (<see cref="CrowdRules.RiotAtFor"/>).</summary>
        [SharedAiCondition]
        public static bool Rioting(ref CivilianParams p, Entity self, EntityRepository world)
            => p.HasProtest != 0 && world.HasComponent<CivilianState>(self) && world.GetComponentRO<CivilianState>(self).Anger >= CrowdRules.RiotAtFor(p.RiotAt, p.Attitude);   // ⭐ CE-2241 ② — HIS threshold (PV-3)

        /// <summary>⭐ <c>CE-2238</c> — his anger has fallen below half of his threshold (<see cref="CrowdRules.RiotAtFor"/>): back to the protest.</summary>
        [SharedAiCondition]
        public static bool Calmed(ref CivilianParams p, Entity self, EntityRepository world)
            => !world.HasComponent<CivilianState>(self) || world.GetComponentRO<CivilianState>(self).Anger < CrowdRules.RiotAtFor(p.RiotAt, p.Attitude) * 0.5f;

        /// <summary>⭐ <c>CE-2240</c> — he was told to protest.</summary>
        [SharedAiCondition]
        public static bool Protesting(ref CivilianParams p, Entity self, EntityRepository world) => p.HasProtest != 0;

        /// <summary>⭐ <c>CE-2237</c> — an incident draws him (<see cref="CrowdSystem"/> set his focus).</summary>
        [SharedAiCondition]
        public static bool Attracted(ref CivilianParams p, Entity self, EntityRepository world)
            => world.HasComponent<CivilianState>(self) && world.GetComponentRO<CivilianState>(self).HasFocus != 0;

        /// <summary>⭐ <c>CE-2237</c> — nothing draws him any more (the incident is gone, or out of reach).</summary>
        [SharedAiCondition]
        public static bool NotAttracted(ref CivilianParams p, Entity self, EntityRepository world)
            => !Attracted(ref p, self, world);

        /// <summary>⭐ <c>CE-13312</c> (SD-3) — how much short of <see cref="CivilianParams.ClearOfBlastMetres"/> still counts as clear (m).</summary>
        public const float ClearToleranceMetres = 1f;

        /// <summary>⭐ <c>CE-13312</c> (SD-4) — the shelter query's aim: the blast he heard (a point, context slot 1), else none.</summary>
        private static ThreatAim BlastAim(Entity self, EntityRepository world)
        {
            if (!world.HasComponent<Fear>(self)) return default;
            ref readonly var fear = ref world.GetComponentRO<Fear>(self);
            return fear.LastClass == (byte)SoundSourceClass.Explosion && fear.HasFrightFrom != 0
                ? new ThreatAim(Entity.Null, 1, fear.FrightFrom) : default;
        }

        /// <summary>After a blast a man who froze, or only crouched, still runs clear of it once he can move: this long after his fright (s), no longer.</summary>
        public const double LeavesTheBlastSeconds = 30;

        /// <summary>⭐⭐ <c>CE-13483</c> — he is still within <see cref="CivilianParams.ClearOfBlastMetres"/> of a blast of the last <see cref="LeavesTheBlastSeconds"/>, out in the open. 📐 <c>lc-showcase-crowd-panic</c>: those who
        /// froze (39 of 196) came round 8–12 s after the bomb, crept about beside it and never left.</summary>
        private static bool StillByTheBlast(in CivilianParams p, Entity self, EntityRepository world)
        {
            if (p.ClearOfBlastMetres <= 0f || !world.HasComponent<Fear>(self) || !world.HasComponent<SimTransform>(self)) return false;
            ref readonly var fear = ref world.GetComponentRO<Fear>(self);
            if (fear.LastClass != (byte)SoundSourceClass.Explosion || fear.HasFrightFrom == 0 || world.SimulationTime - (double)fear.LastFrightAt > LeavesTheBlastSeconds) return false;
            var me = world.GetComponentRO<SimTransform>(self).Position;
            float dx = me.X - fear.FrightFrom.X, dy = me.Y - fear.FrightFrom.Y, clear = p.ClearOfBlastMetres - StoppedShortMetres;
            return dx * dx + dy * dy < clear * clear && !IsIndoors(world, self);
        }

        /// <summary>He ran and stopped this near the end of it (m): he has left.</summary>
        private const float StoppedShortMetres = 8f;

        /// <summary>⭐ <c>CE-13483</c> — the freeze is over and he is still beside the blast: now he runs.</summary>
        [SharedAiCondition]
        public static bool ThawsByTheBlast(ref CivilianParams p, Entity self, EntityRepository world) => BelowPanic(ref p, self, world) && StillByTheBlast(in p, self, world);

        /// <summary>⭐ <c>CE-13483</c> — he only crouched at the blast; calm enough to move, he leaves it too.</summary>
        [SharedAiCondition]
        public static bool CalmsByTheBlast(ref CivilianParams p, Entity self, EntityRepository world) => Calm(ref p, self, world) && StillByTheBlast(in p, self, world);

        /// <summary>⭐ <c>CE-13312</c> (SD-3, §21.1) — after a blast he runs until clear of it before the panic ends in a shelter or a cower. True also when the
        /// fright was no blast, when he has nowhere to run from, when he is indoors (an occupant never runs), and when his run has ended — there, or the way
        /// failed: a man who cannot get clear is never held running.</summary>
        private static bool ClearOfTheBlastOrNotRunning(in CivilianParams p, in PanicState ws, Entity self, EntityRepository world)
        {
            if (ws.Occupant != 0 || !world.HasComponent<Fear>(self) || !world.HasComponent<SimTransform>(self)) return true;
            ref readonly var fear = ref world.GetComponentRO<Fear>(self);
            if (fear.LastClass != (byte)SoundSourceClass.Explosion || fear.HasFrightFrom == 0) return true;
            var me = world.GetComponentRO<SimTransform>(self).Position;
            var from = new Vector2(fear.FrightFrom.X, fear.FrightFrom.Y);
            if (Vector2.Distance(new Vector2(me.X, me.Y), from) >= p.ClearOfBlastMetres - ClearToleranceMetres) return true;
            return LocomotionMoveTo.Status(world, self) != NodeStatus.Running;
        }

        /// <summary>⭐ <c>CE-2236</c> — the shelter query found a building he can enter (and he is clear of a blast).</summary>
        [SharedAiCondition]
        public static bool ShelterFound(ref CivilianParams p, ref PanicState ws, Entity self, EntityRepository world)
            => ws.Answered != 0 && ws.Found != 0 && ClearOfTheBlastOrNotRunning(in p, in ws, self, world);

        /// <summary>⭐ <c>CE-2236</c> — the shelter query answered none (or not in time).</summary>
        [SharedAiCondition]
        public static bool NoShelter(ref CivilianParams p, ref PanicState ws, Entity self, EntityRepository world)
            => ws.Answered != 0 && ws.Found == 0 && ClearOfTheBlastOrNotRunning(in p, in ws, self, world);

        /// <summary>⭐ <c>CE-2236</c> — he is in.</summary>
        [SharedAiCondition]
        public static bool InsideNow(ref CivilianParams p, ref PanicState ws, Entity self, EntityRepository world)
            => ws.Arrived != 0;

        /// <summary>⭐ <c>CE-2236</c> — the way in failed (no path, the door locked under him).</summary>
        [SharedAiCondition]
        public static bool ShelterFailed(ref CivilianParams p, ref PanicState ws, Entity self, EntityRepository world)
            => ws.Failed != 0 && ws.Arrived == 0;

        /// <summary>He is hurt: his injury is past <see cref="InjuryState.Ok"/> (wounded, incapacitated or dead — the type's thresholds).</summary>
        [SharedAiCondition]
        public static bool Wounded(ref CivilianParams p, Entity self, EntityRepository world)
            => world.HasComponent<Health>(self) && Injury.StateOf(world, self) != InjuryState.Ok;

        /// <summary>A spot within <paramref name="radius"/> of <paramref name="home"/>, uniform over the disc, the same for the same
        /// man, leg and time on every run.</summary>
        public static Vector3 WanderPoint(Vector3 home, float radius, int entityIndex, int leg, double now)
        {
            var rng = SimRng.FromSim(entityIndex, 0x22350 + leg, (float)now);
            float angle = rng.NextSingle() * MathF.PI * 2f;
            float r = radius * MathF.Sqrt(rng.NextSingle());
            return new Vector3(home.X + r * MathF.Cos(angle), home.Y + r * MathF.Sin(angle), home.Z);
        }
    }
}
