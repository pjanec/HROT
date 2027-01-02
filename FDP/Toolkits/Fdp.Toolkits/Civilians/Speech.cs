using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;

namespace Fdp.Toolkit.Civilians
{
    /// <summary>
    /// ⭐ <c>CE-3264</c> (G1, SP-2; docs/DESIGN_Civilians_And_Crowd_Control.md §7.18) — WHAT a man says. G1's five (talk, insult, warning, order,
    /// chant) and Building Clearing CB-27's challenge, commands and calls (R-2033), appended in that order; it crosses as a byte.
    /// ⚠ Member names unique (one IDL scope).
    /// </summary>
    public enum UtteranceKind : byte
    {
        UtterNone = 0,
        Talk = 1,
        Insult = 2,
        Warning = 3,
        /// <summary>A police / forces order to a crowd ("disperse").</summary>
        Order = 4,
        Chant = 5,
        /// <summary>CB-27 — the challenge ("police, show me your hands").</summary>
        Challenge = 6,
        CmdDown = 7,
        CmdFreeze = 8,
        CmdHandsUp = 9,
        CmdDropIt = 10,
        CmdComeOut = 11,
        /// <summary>CB-27 — announcing at the door ("police, search warrant").</summary>
        Announce = 12,
        /// <summary>CB-27 — the team call "clear".</summary>
        CallClear = 13,
        /// <summary>CB-27 — the team call "man down".</summary>
        CallManDown = 14,
        // ⭐ CE-2372 (AQ105 A, R-2080, behaviors) — the squad's combat calls, written by behaviors' Callouts.Say; the IG plays a line per NAME
        //   (ui's VoiceTkbCatalog). ⚠ keep new values below 48 — 48–51 are ui's contact side lines.
        /// <summary>"Contact!" — with the contact as <see cref="Utterance.Target"/>, so the IG can say front / left.</summary>
        CallContact = 15,
        CallMoving = 16,
        CallCovering = 17,
        CallReloading = 18,
        /// <summary>"Frag out!" — he threw a grenade.</summary>
        CallFragOut = 19,
        /// <summary>"Grenade!" — one landed near.</summary>
        CallGrenade = 20,
        CallSuppress = 21,
        CmdMove = 22,
        CmdHold = 23,
        CmdFallBack = 24,
        CallAck = 25,
        // ⭐ CE-4623 AB-8 (docs/designs/animals/DESIGN_Animals.md AR-7) — ANIMAL calls on the same voice path (measured free on every lane 2026-11-16):
        //   heard at the call's own range (Fdp.Toolkit.Animals.AnimalCalls), the operator and the AI hear the same call
        /// <summary>A call at rest (a moo, a baa, a cluck) — heard, frightens nothing.</summary>
        AnimalCall = 26,
        /// <summary>An ALARM call (a bellow, a squeal, a bird's alarm) — other animals hear it as a fright.</summary>
        AnimalAlarm = 27,
        /// <summary>A guard dog's bark — far-carrying; a sentry hears it.</summary>
        Bark = 28,
        // ⭐⭐ CE-13494 — the police in the street. "Police!" is Challenge, "hands up" CmdHandsUp, "get down" CmdDown, "drop it" CmdDropIt, above; only these two were missing (APPENDED)
        /// <summary>"You're under arrest" — the cuffing starts.</summary>
        UnderArrest = 29,
        /// <summary>"Step back, everybody" — onlookers too close; they move on, as for a <see cref="Warning"/>.</summary>
        StepBack = 30,
    }

    /// <summary>
    /// ⭐ <c>CE-3264</c> (G1, SP-1 / SP-3) — what a man is SAYING now: on the speaker, Brain group, replicated as <c>dtUtterance</c> (152) with
    /// <see cref="Target"/> as a network id. One at a time (the newest replaces); over when sim time reaches <see cref="Until"/>. Written
    /// only through <see cref="Utterances.Say"/>.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.Utterance)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct Utterance
    {
        public UtteranceKind Kind;
        /// <summary>Whom he addresses (a command's target); <see cref="Entity.Null"/> = everyone around.</summary>
        public Entity Target;
        /// <summary>Sim time (s) the utterance is over.</summary>
        public SimInstant Until;
    }

    /// <summary>⭐ <c>CE-3264</c> — the one writer and the readers of <see cref="Utterance"/>. The POLICY (who says what, when) is behaviors'
    /// (§5o, <c>CE-2249</c>); this is the data's single door.</summary>
    public static class Utterances
    {
        /// <summary><paramref name="man"/> says <paramref name="kind"/> to <paramref name="target"/> for <paramref name="seconds"/> from
        /// <paramref name="now"/>; call it on the node that owns his brain (and so <c>dtUtterance</c>). False when the type is not registered
        /// or he is gone.</summary>
        public static bool Say(EntityRepository repo, Entity man, UtteranceKind kind, Entity target, double now, float seconds)
        {
            if (!repo.IsAlive(man) || !repo.IsComponentTypeRegistered<Utterance>()) return false;
            var u = new Utterance { Kind = kind, Target = target, Until = (SimInstant)(now + System.Math.Max(0f, seconds)) };
            if (repo.HasComponent<Utterance>(man)) repo.GetComponentRW<Utterance>(man) = u;
            else repo.AddComponent(man, u);
            return true;
        }

        /// <summary>⭐ <c>CE-13494</c> — a soldiers' SQUAD call (<see cref="UtteranceKind.CallContact"/> … <see cref="UtteranceKind.CallAck"/>, "clear", "man down"): ⛔ never said by a policeman.</summary>
        public static bool IsSquadCall(UtteranceKind kind) => kind is >= UtteranceKind.CallContact and <= UtteranceKind.CallAck or UtteranceKind.CallClear or UtteranceKind.CallManDown;

        /// <summary>⭐ AQ105 D (R-2080) — is <paramref name="kind"/> SHOUTED, so an enemy in earshot hears it (the voice sound,
        /// <c>AcousticPerception.VoiceRange</c>)? Everything but talk: a challenge, a command, a team call, an insult, a chant — and any call
        /// appended later (behaviors' squad calls, <c>CE-2372</c>), unless it is added here as quiet.</summary>
        public static bool IsShouted(UtteranceKind kind) => kind is not (UtteranceKind.UtterNone or UtteranceKind.Talk);

        /// <summary>What <paramref name="man"/> is saying at <paramref name="now"/>; <see cref="UtteranceKind.UtterNone"/> when nothing (or it
        /// is over).</summary>
        public static UtteranceKind Of(ISimulationView view, Entity man, double now, out Entity target)
        {
            target = Entity.Null;
            if (view is EntityRepository repo && !repo.IsComponentTypeRegistered<Utterance>()) return UtteranceKind.UtterNone;
            if (!view.IsAlive(man) || !view.HasComponent<Utterance>(man)) return UtteranceKind.UtterNone;
            ref readonly var u = ref view.GetComponentRO<Utterance>(man);
            if (now >= u.Until) return UtteranceKind.UtterNone;
            target = u.Target;
            return u.Kind;
        }

        /// <summary>
        /// ⭐ CB-27 — the newest live utterance ADDRESSED to <paramref name="target"/> (its <see cref="Utterance.Target"/> is him): what the
        /// target's brain answers. False when nobody is speaking to him.
        /// </summary>
        public static bool Addressed(ISimulationView view, Entity target, double now, out Entity speaker, out UtteranceKind kind)
        {
            speaker = Entity.Null; kind = UtteranceKind.UtterNone;
            if (view is EntityRepository repo && !repo.IsComponentTypeRegistered<Utterance>()) return false;
            double best = double.MinValue;
            foreach (var e in view.Query().With<Utterance>().Build())
            {
                ref readonly var u = ref view.GetComponentRO<Utterance>(e);
                if (now >= u.Until || u.Target != target || u.Until <= best) continue;
                best = u.Until; speaker = e; kind = u.Kind;
            }
            return kind != UtteranceKind.UtterNone;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13320</c> (aero, 2026-12-29; Living City S4, the cordon's explicit warning — 📄 docs/designs/urban-incident/
        /// DESIGN_Urban_Incident_Response.md §22.3) — IS ANYBODY WITHIN EARSHOT SAYING <paramref name="kind"/>? The nearest such speaker wins,
        /// so a man warned by two policemen turns away from the closer one.
        ///
        /// <para>⭐ It lives HERE, beside <see cref="Of"/> and <see cref="Addressed"/>, because hearing a shout is not a civilian idea: a
        /// soldier, a rioter or a bystander all hear the same way. ⛔ A private copy in one brain would be the second implementation.</para>
        ///
        /// <para>⚠ An utterance ADDRESSED to somebody else is still HEARD — a warning shouted at the crowd is heard by all of it; that is why
        /// this does not filter on <see cref="Utterance.Target"/> the way <see cref="Addressed"/> does.</para>
        /// </summary>
        public static bool HeardWithin(ISimulationView view, Entity listener, UtteranceKind kind, float metres, double now, out Entity speaker)
        {
            speaker = Entity.Null;
            if (view is EntityRepository repo && !repo.IsComponentTypeRegistered<Utterance>()) return false;
            if (!view.IsAlive(listener) || !view.HasComponent<SimTransform>(listener)) return false;
            var ear = view.GetComponentRO<SimTransform>(listener).Position;
            float best = metres * metres;
            foreach (var e in view.Query().With<Utterance>().With<SimTransform>().Build())
            {
                if (e == listener) continue;   // ⛔ his own shout is not news to him
                ref readonly var u = ref view.GetComponentRO<Utterance>(e);
                if (u.Kind != kind || now >= u.Until) continue;
                var at = view.GetComponentRO<SimTransform>(e).Position;
                float d2 = (at.X - ear.X) * (at.X - ear.X) + (at.Y - ear.Y) * (at.Y - ear.Y);
                if (d2 > best) continue;
                best = d2; speaker = e;
            }
            return !speaker.IsNull;
        }
    }

    /// <summary>
    /// ⭐ <c>CE-13405</c> (docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §10, TA-4 / TA-5) — WHOM a person attends to in a talk or an argument: the man he faces
    /// and addresses (a speaker his addressee, a listener the speaker, an arguer his opponent). On the man himself, Brain group, replicated as <c>dtPartner</c> (286).
    /// Written only through <see cref="Partners"/>, on the node that owns his brain.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.Partner)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct Partner
    {
        /// <summary>Whom he attends to; <see cref="Entity.Null"/> = nobody.</summary>
        public Entity Other;
        /// <summary>1 while he stands looking for somebody to talk to. ⚠ Not replicated: only the brains on his own node pair.</summary>
        public byte Seeking;
    }

    /// <summary>⭐ <c>CE-13405</c> — the one writer and reader of <see cref="Partner"/>. Each writes only when something changes, and only the man's own component.</summary>
    public static class Partners
    {
        /// <summary><paramref name="man"/> starts looking for somebody to talk to.</summary>
        public static bool Seek(EntityRepository repo, Entity man) => Write(repo, man, new Partner { Seeking = 1 });

        /// <summary><paramref name="man"/> now attends to <paramref name="other"/>.</summary>
        public static bool Set(EntityRepository repo, Entity man, Entity other) => Write(repo, man, new Partner { Other = other });

        /// <summary>He attends to nobody and seeks nobody (the component stays; one never added is not added).</summary>
        public static bool Clear(EntityRepository repo, Entity man)
            => repo.IsAlive(man) && repo.IsComponentTypeRegistered<Partner>() && (!repo.HasComponent<Partner>(man) || Write(repo, man, default));

        /// <summary>Whom <paramref name="man"/> attends to; <see cref="Entity.Null"/> when nobody.</summary>
        public static Entity Of(ISimulationView view, Entity man)
        {
            if (view is EntityRepository repo && !repo.IsComponentTypeRegistered<Partner>()) return Entity.Null;
            return view.IsAlive(man) && view.HasComponent<Partner>(man) ? view.GetComponentRO<Partner>(man).Other : Entity.Null;
        }

        private static bool Write(EntityRepository repo, Entity man, in Partner value)
        {
            if (!repo.IsAlive(man) || !repo.IsComponentTypeRegistered<Partner>()) return false;
            if (!repo.HasComponent<Partner>(man)) { repo.AddComponent(man, value); return true; }
            ref readonly var now = ref repo.GetComponentRO<Partner>(man);
            if (now.Other != value.Other || now.Seeking != value.Seeking) repo.GetComponentRW<Partner>(man) = value;
            return true;
        }
    }
}
