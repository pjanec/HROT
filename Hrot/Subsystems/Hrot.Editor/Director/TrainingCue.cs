using Hrot.Training.Station;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Fdp.Toolkit.Orchestration;
using Hrot.Training;
using Hrot.Training.Contracts;
using Hrot.Training.Hosting;

namespace Hrot.Editor.Director
{
    /// <summary>⭐ CE-4723 part 1 (TG-4) — <c>who: "trainee:&lt;check-in row name&gt;"</c>: the man a trainee brings, resolved at run time through the world's seam.</summary>
    public static class TraineeRef
    {
        public const string Prefix = "trainee:";
        public static bool Is(string? who) => who is not null && who.StartsWith(Prefix, StringComparison.Ordinal);
        public static string CheckInOf(string who)
        {
            int slash = who.IndexOf(DeviceInfix, StringComparison.Ordinal);
            if (slash < 0 && who.EndsWith(SeatSuffix, StringComparison.Ordinal)) slash = who.Length - SeatSuffix.Length;
            if (slash < 0 && who.EndsWith(WeaponSuffix, StringComparison.Ordinal)) slash = who.Length - WeaponSuffix.Length;   // ⭐ CE-3510
            return slash < 0 ? who.Substring(Prefix.Length) : who.Substring(Prefix.Length, slash - Prefix.Length);
        }

        /// <summary>⭐ CE-4750 (backend) — <c>trainee:&lt;row&gt;/seat</c>: the device his CABIN position's seat operates (the vehicle's driver controls, designator …).</summary>
        public const string SeatSuffix = "/seat";
        public static bool IsSeat(string who) => who.EndsWith(SeatSuffix, StringComparison.Ordinal);

        /// <summary>⭐ CE-3510 (training §22.6 R-5; cross-lane: ui's check grammar) — <c>trainee:&lt;row&gt;/weapon</c>: his PRIMARY weapon — the weapon in his hands
        /// (<c>WeaponSystems.PrimaryMount</c>, the rule the executor fires by), or the man himself when he carries a weapon of his own (an armed kit).</summary>
        public const string WeaponSuffix = "/weapon";
        public static bool IsWeapon(string who) => who.EndsWith(WeaponSuffix, StringComparison.Ordinal);

        /// <summary>⭐ backend (LV-3) — <c>trainee:&lt;row&gt;/device:&lt;n&gt;</c>: the n-th device (1-based, the check-in's order) made with his man.</summary>
        public const string DeviceInfix = "/device:";

        /// <summary>The device's 1-based number, 0 when <paramref name="who"/> names the man himself; -1 when the number does not parse.</summary>
        public static int DeviceOf(string who)
        {
            int slash = who.IndexOf(DeviceInfix, StringComparison.Ordinal);
            if (slash < 0) return 0;
            return int.TryParse(who.AsSpan(slash + DeviceInfix.Length), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int n) && n > 0 ? n : -1;
        }
    }

    /// <summary>⭐ CE-4750 (FS-G8) — <c>who: "cabin:&lt;cabin id&gt;"</c>: the vehicle of a training cabin (<c>CabinOf</c>), resolved at run time — it exists only once a position checks in.</summary>
    public static class CabinRef
    {
        public const string Prefix = "cabin:";
        /// <summary><c>cabin:&lt;id&gt;/station:&lt;n&gt;</c> — the device in the vehicle's passenger slot n (a device station: the HMMWV cabin's driver controls 6, designator 7).</summary>
        public const string StationInfix = "/station:";
        public static bool Is(string? who) => who is not null && who.StartsWith(Prefix, StringComparison.Ordinal);
    }

    /// <summary>⭐⭐ <c>CE-2524</c> (CE-4866, the city battle's dynamism rows) — <c>who: "side:&lt;Force&gt;[:&lt;name or *part&gt;]"</c>: the units of a SIDE
    /// (<c>EntityInfo.ForceId</c>), optionally narrowed by a name or <c>*part</c> as any other <c>who</c> — <c>side:Friend</c> · <c>side:Hostile:*Rifleman</c>.
    /// 📌 Both sides' men are "Squad n Rifleman k": a name cannot tell them apart.</summary>
    public static class SideRef
    {
        public const string Prefix = "side:";
        public static bool Is(string? who) => who is not null && who.StartsWith(Prefix, StringComparison.Ordinal);

        /// <summary>The side and the narrowing pattern (<c>"*"</c> = every unit of the side); <c>false</c> for a side that is not a <see cref="Fdp.Core.ForceId"/>.</summary>
        public static bool TryParse(string who, out Fdp.Core.ForceId side, out string pattern)
        {
            string rest = who.Substring(Prefix.Length);
            int colon = rest.IndexOf(':');
            string name = colon < 0 ? rest : rest.Substring(0, colon);
            pattern = colon < 0 || colon == rest.Length - 1 ? "*" : rest.Substring(colon + 1);
            return Enum.TryParse(name, ignoreCase: true, out side) && Enum.IsDefined(side);
        }

        /// <summary>The name pattern a side selector narrows by — what the cast check validates (none for a bare side).</summary>
        public static string? NamePart(string who) => TryParse(who, out _, out var p) && p != "*" ? p : null;
    }

    /// <summary>⭐ <c>CE-13151</c> (aero lane; docs/DESIGN_Scenario_Regression.md §3) — <c>who: "type:&lt;TKB type number&gt;"</c>: every unit of a TYPE, a unit born during the run and carrying no name included
    /// (📌 the pilot an <c>EjectionSystem</c> spawns: <c>type:206</c>). Read from the world at every sample, so it finds a unit the moment it exists; the cast check asks nothing of it.</summary>
    public static class TypeRef
    {
        public const string Prefix = "type:";
        public static bool Is(string? who) => who is not null && who.StartsWith(Prefix, StringComparison.Ordinal);
        public static bool TryParse(string who, out long type)
            => long.TryParse(who.AsSpan(Prefix.Length), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out type);
    }

    /// <summary>The answers a run's training do-rows got, by the row's name — what the training cue and a check-out read.</summary>
    public sealed class TrainingAnswers
    {
        public Dictionary<string, Result<CheckInInfo>> CheckIns { get; } = new(StringComparer.Ordinal);
        public Dictionary<string, Result<CheckOutResult>> CheckOuts { get; } = new(StringComparer.Ordinal);
        /// <summary>⭐ CE-3567 — an <c>instructor</c> row's answer by the row's name: <c>ok</c> or the refusal code (camelCase).</summary>
        public Dictionary<string, string> Instructor { get; } = new(StringComparer.Ordinal);
    }

    /// <summary>One parsed <c>training</c> cue path (TG-3).</summary>
    public readonly record struct TrainingPathParse(bool Ok, string Kind, string Arg1 = "", string Arg2 = "", string Arg3 = "");

    /// <summary>
    /// ⭐ CE-4723 part 1 (docs/DESIGN_Scenario_Regression.md §13 TG-3) — the <c>on: "training"</c> cue's path grammar, parsed at load, and the READ of each form
    /// THROUGH THE SERVICE (the core's queries): ⛔ never the files.
    /// </summary>
    public static class TrainingPath
    {
        public static readonly IReadOnlyList<string> Forms = new[]
        {
            "clock.utc", "instructor(<row>).result", "plan(<id>).version", "plan(<id>).errors", "checkIn(<n>).state", "refusal(<n>).code", "replica(<id>).heldBy", "replica(<id>).lost", "trainee(<key>).attempts", "trainee(<key>).lastAttempt.outcome", "trainee(<key>).step(<id>).state",
            "flow(<n>).state", "flow(<n>).review", "flow(<n>).review.state", "flow(<n>).review.at", "flow(<n>).review.lead", "flow(<n>).debrief.state", "flow(<n>).debrief.targets", "flow(<n>).debrief.rounds", "flow(<n>).debrief.hits", "flow(<n>).debrief.points", "flow(<n>).debrief.target(<i>).points", "flow(<n>).debrief.target(<i>).holes", "flow(<n>).debrief.target(<i>).hits", "flow(<n>).debrief.target(<i>).group", "flow(<n>).debrief.target(<i>).holeError", "flow(<n>).debrief.target(<i>).zoomed", "flow(<n>).debrief.kind", "flow(<n>).debrief.malfunctions", "flow(<n>).debrief.pathPoints", "flow(<n>).debrief.runLine", "flow(<n>).debrief.malfunction(<i>).number", "flow(<n>).debrief.malfunction(<i>).kind", "flow(<n>).debrief.malfunction(<i>).verdict", "flow(<n>).debrief.malfunction(<i>).reacted", "flow(<n>).debrief.malfunction(<i>).seconds", "flow(<n>).debrief.malfunction(<i>).title", "flow(<n>).debrief.openFigure", "flow(<n>).debrief.figure(<i>).name", "flow(<n>).debrief.figure(<i>).noShoot", "flow(<n>).debrief.figure(<i>).outcome", "flow(<n>).debrief.figure(<i>).rounds", "flow(<n>).debrief.figure(<i>).hits", "flow(<n>).debrief.figure(<i>).marks", "flow(<n>).debrief.figure(<i>).markError", "flow(<n>).debrief.figure(<i>).bursts", "flow(<n>).debrief.figure(<i>).trackMeanMrad", "flow(<n>).debrief.figure(<i>).windows", "flow(<n>).debrief.figure(<i>).exposureUsed", "flow(<n>).debrief.indicator(<id>).value", "flow(<n>).debrief.indicator(<id>).text", "flow(<n>).verdict", "flow(<n>).attempt", "flow(<n>).refusal.code", "lastAttempt.outcome", "lastAttempt.step", "lastAttempt.endReason", "lastAttempt.input", "lastAttempt.malfunctions", "lastAttempt.uncounted",
            "trainee(<key>).recommended", "trainee(<key>).step(<id>).proficiency", "trainee(<key>).level(<area>)", "flow(<n>).refusal.reason", "deploy(<n>).state", "deploy(<n>).refusal", "trainee(<key>).lastAttempt.indicator(<id>).score",
            "trainee(<key>).lastAttempt.indicator(<id>).value", "trainee(<key>).lastAttempt.indicator(<id>).state",   // ⭐ CH-1 (CE-4800, CH1-7): the indicator's measured Value (a group of 57 mm cannot be read from a ratio) and its state
            "episode(<name>).phase", "episode(<name>).root.state", "episode(<name>).root.score", "episode(<name>).entities", "rule(<title>).need", "rule(<title>).cur", "rule(<title>).state",   // ⭐ CE-4796 — a rule read by its title, from the world (RuleCue); // ⭐ CE-4767 (§18 ED-3) — read by EpisodeCue, from the world
            // ⭐ CE-4776 (§43 OS-3 / OS-5, the episode path): the n-th attempt of a trainee (oldest first, 1-based) and how the flow stands on the site
            "trainee(<key>).attempt(<n>).runId", "trainee(<key>).attempt(<n>).runKey", "trainee(<key>).attempt(<n>).outcome", "trainee(<key>).attempt(<n>).endReason",
            "trainee(<key>).attempt(<n>).recording", "trainee(<key>).attempt(<n>).recording.windowStart", "trainee(<key>).attempt(<n>).recording.windowEnd", "trainee(<key>).attempt(<n>).joinedAt", "trainee(<key>).attempt(<n>).indicator(<id>).state", "flow(<n>).episodes", "flow(<n>).pairing", "flow(<n>).episode(<i>).phase",
            "flow(<n>).runId", "flow(<n>).episode(<i>).entities", "flow(<n>).episode(<i>).faults", "flow(<n>).episode(<i>).faultsSameAs(<j>)",   // ⭐ CE-6510 (§47): the run id the flow shows (epi-… for a self episode) and the count of an attempt's course entities still in the world (read from the WORLD)
        };

        private static readonly (string Kind, Regex Pattern)[] Patterns =
        {
            ("clock", new Regex(@"^clock\.utc$", RegexOptions.Compiled)),
            ("instructorResult", new Regex(@"^instructor\((?<a>[^()]+)\)\.result$", RegexOptions.Compiled)),   // ⭐ CE-3567 (training §50) — an instructor do-row's answer
            ("planVersion", new Regex(@"^plan\((?<a>[^()]+)\)\.version$", RegexOptions.Compiled)),
            ("planErrors", new Regex(@"^plan\((?<a>[^()]+)\)\.errors$", RegexOptions.Compiled)),
            ("checkIn", new Regex(@"^checkIn\((?<a>[^()]+)\)\.state$", RegexOptions.Compiled)),
            ("refusal", new Regex(@"^refusal\((?<a>[^()]+)\)\.code$", RegexOptions.Compiled)),
            ("replica", new Regex(@"^replica\((?<a>[^()]+)\)\.heldBy$", RegexOptions.Compiled)),
            ("replicaLost", new Regex(@"^replica\((?<a>[^()]+)\)\.lost$", RegexOptions.Compiled)),
            ("attempts", new Regex(@"^trainee\((?<a>[^()]+)\)\.attempts$", RegexOptions.Compiled)),
            ("lastOutcome", new Regex(@"^trainee\((?<a>[^()]+)\)\.lastAttempt\.outcome$", RegexOptions.Compiled)),
            ("flowState", new Regex(@"^flow\((?<a>\d+)\)\.state$", RegexOptions.Compiled)),
            ("flowVerdict", new Regex(@"^flow\((?<a>\d+)\)\.verdict$", RegexOptions.Compiled)),
            ("flowReview", new Regex(@"^flow\((?<a>\d+)\)\.review$", RegexOptions.Compiled)),   // ⭐ U-4: the cluster shows a review (the editor's time facade — the ONE source the station reads)
            ("flowReviewState", new Regex(@"^flow\((?<a>\d+)\)\.review\.state$", RegexOptions.Compiled)),   // ⭐ U-4: the flow's state WHILE the cluster shows a review (null otherwise) — a time-free proof the flow waits in the review
            ("flowReviewLead", new Regex(@"^flow\((?<a>\d+)\)\.review\.lead$", RegexOptions.Compiled)),   // ⭐ U-4: the seeked shot's FiredAt − the time the review was asked to open at (2 s for a Seek) — in ONE time axis, so independent of when the run began
            ("flowReviewAt", new Regex(@"^flow\((?<a>\d+)\)\.review\.at$", RegexOptions.Compiled)),   // ⭐ U-4: the sim time the review was asked to open at (the shot's FiredAt − 2 s for a Seek)
            ("flowDebrief", new Regex(@"^flow\((?<a>\d+)\)\.debrief\.(?<c>state|targets|rounds|hits|points|kind|openFigure|malfunctions|pathPoints|runLine)$", RegexOptions.Compiled)),   // ⭐ U-2: the debrief controller's summary (the station adapter holds it)
            ("flowDebriefTarget", new Regex(@"^flow\((?<a>\d+)\)\.debrief\.target\((?<b>\d+)\)\.(?<c>points|holes|hits|group|holeError|zoomed)$", RegexOptions.Compiled)),
            ("flowDebriefFigure", new Regex(@"^flow\((?<a>\d+)\)\.debrief\.figure\((?<b>\d+)\)\.(?<c>name|noShoot|outcome|rounds|hits|marks|markError|bursts|trackMeanMrad|windows|exposureUsed)$", RegexOptions.Compiled)),   // ⭐ CE-4817 E9-5: one FIGURE of the engagement debrief (§9a)
            ("flowDebriefMalfunction", new Regex(@"^flow\((?<a>\d+)\)\.debrief\.malfunction\((?<b>\d+)\)\.(?<c>number|kind|verdict|reacted|seconds|title)$", RegexOptions.Compiled)),   // ⭐ CE-4851: the drone debrief's cards, 1-based
            ("flowDebriefIndicator", new Regex(@"^flow\((?<a>\d+)\)\.debrief\.indicator\((?<b>[^()]+)\)\.(?<c>value|text)$", RegexOptions.Compiled)),   // ⭐ U2-7: an indicator of the overview's table — its value / its text as shown   // ⭐ U-2 / U2-8: one target's points, holes (rounds), hits, group (mm) — 1-based
            ("flowAttempt", new Regex(@"^flow\((?<a>\d+)\)\.attempt$", RegexOptions.Compiled)),
            ("flowRefusal", new Regex(@"^flow\((?<a>\d+)\)\.refusal\.code$", RegexOptions.Compiled)),
            ("lastAttemptOutcome", new Regex(@"^lastAttempt\.outcome$", RegexOptions.Compiled)),
            ("lastAttemptStep", new Regex(@"^lastAttempt\.step$", RegexOptions.Compiled)),
            ("lastAttemptEndReason", new Regex(@"^lastAttempt\.endReason$", RegexOptions.Compiled)),
            ("lastAttemptInput", new Regex(@"^lastAttempt\.input$", RegexOptions.Compiled)),
            ("lastAttemptMalfunctions", new Regex(@"^lastAttempt\.malfunctions$", RegexOptions.Compiled)),   // ⭐ CE-2515 C — the kinds met, sorted, ';'-joined
            ("lastAttemptUncounted", new Regex(@"^lastAttempt\.uncounted$", RegexOptions.Compiled)),   // ⭐ CE-2514 DT4-6 — why it does not count ("" = it counts)   // ⭐ CE-2514 (DT4-5) — how the last attempt was flown: gamepad | keyboard | ""
            ("recommended", new Regex(@"^trainee\((?<a>[^()]+)\)\.recommended$", RegexOptions.Compiled)),
            ("proficiency", new Regex(@"^trainee\((?<a>[^()]+)\)\.step\((?<b>[^()]+)\)\.proficiency$", RegexOptions.Compiled)),
            ("level", new Regex(@"^trainee\((?<a>[^()]+)\)\.level\((?<b>[^()]+)\)$", RegexOptions.Compiled)),
            ("flowReason", new Regex(@"^flow\((?<a>\d+)\)\.refusal\.reason$", RegexOptions.Compiled)),
            ("indicatorScore", new Regex(@"^trainee\((?<a>[^()]+)\)\.lastAttempt\.indicator\((?<b>[^()]+)\)\.score$", RegexOptions.Compiled)),
            ("indicatorField", new Regex(@"^trainee\((?<a>[^()]+)\)\.lastAttempt\.indicator\((?<b>[^()]+)\)\.(?<c>value|state)$", RegexOptions.Compiled)),   // ⭐ CH-1 CH1-7
            ("episodePhase", new Regex(@"^episode\((?<a>[^()]+)\)\.phase$", RegexOptions.Compiled)),
            ("episodeRootState", new Regex(@"^episode\((?<a>[^()]+)\)\.root\.state$", RegexOptions.Compiled)),
            ("episodeRootScore", new Regex(@"^episode\((?<a>[^()]+)\)\.root\.score$", RegexOptions.Compiled)),
            ("episodeEntities", new Regex(@"^episode\((?<a>[^()]+)\)\.entities$", RegexOptions.Compiled)),
            ("ruleNeed", new Regex(@"^rule\((?<a>[^()]+)\)\.need$", RegexOptions.Compiled)),   // ⭐ CE-4796 — read from the WORLD by RuleCue (a rule is made at run time: no unit name exists at load)
            ("ruleCur", new Regex(@"^rule\((?<a>[^()]+)\)\.cur$", RegexOptions.Compiled)),
            ("ruleState", new Regex(@"^rule\((?<a>[^()]+)\)\.state$", RegexOptions.Compiled)),
            ("step", new Regex(@"^trainee\((?<a>[^()]+)\)\.step\((?<b>[^()]+)\)\.state$", RegexOptions.Compiled)),
            ("attemptField", new Regex(@"^trainee\((?<a>[^()]+)\)\.attempt\((?<b>\d+)\)\.(?<c>runId|runKey|outcome|endReason|recording|recording\.windowStart|recording\.windowEnd|joinedAt|drawSeed|drawVariant|indicator\([^()]+\)\.state)$", RegexOptions.Compiled)),
            ("flowEpisodePhase", new Regex(@"^flow\((?<a>\d+)\)\.episode\((?<b>\d+)\)\.phase$", RegexOptions.Compiled)),
            ("flowRun", new Regex(@"^flow\((?<a>\d+)\)\.runId$", RegexOptions.Compiled)),
            ("flowEpisodeEntities", new Regex(@"^flow\((?<a>\d+)\)\.episode\((?<b>\d+)\)\.entities$", RegexOptions.Compiled)),
            ("flowEpisodes", new Regex(@"^flow\((?<a>\d+)\)\.episodes$", RegexOptions.Compiled)),
            // ⭐ CE-2515 B (drone §9.9, SUCCESS ④) — what the run SAW of an episode's malfunctions (EpisodeFaultLog: the drone dies with its episode): `kind@delay;…` after take-off, and whether two episodes' lists agree (kinds + delays ± 0.05 s)
            ("flowEpisodeFaults", new Regex(@"^flow\((?<a>\d+)\)\.episode\((?<b>\d+)\)\.faults$", RegexOptions.Compiled)),
            ("flowEpisodeFaultsSame", new Regex(@"^flow\((?<a>\d+)\)\.episode\((?<b>\d+)\)\.faultsSameAs\((?<c>\d+)\)$", RegexOptions.Compiled)),
            ("flowPairing", new Regex(@"^flow\((?<a>\d+)\)\.pairing$", RegexOptions.Compiled)),   // ⭐ CE-2522 (stations §24 PK-1e) — his drone station's pairing line, read from the world
            // ⭐ backend (CE-4732 / CE-4733 scenarios) — a SCRIPTED `deploy` row's request, read from the station's seat: where its deploy client stands (choosing · requesting · takingControl · playing …) and the server's refusal sentence (its code first, e.g. "NoCheckIn: …"); null while none
            ("deployState", new Regex(@"^deploy\((?<a>\d+)\)\.state$", RegexOptions.Compiled)),
            ("deployRefusal", new Regex(@"^deploy\((?<a>\d+)\)\.refusal$", RegexOptions.Compiled)),
        };

        public static TrainingPathParse Parse(string? path)
        {
            if (path is null) return new TrainingPathParse(false, "");
            foreach (var (kind, re) in Patterns)
                if (re.Match(path) is { Success: true } m) return new TrainingPathParse(true, kind, m.Groups["a"].Value, m.Groups["b"].Value, m.Groups["c"].Value);
            return new TrainingPathParse(false, "");
        }

        /// <summary>The last attempt the flows recorded in this run — read through the service core (the run's host is fresh, so every attempt is the run's).</summary>
        private static AttemptRecord? LastAttempt(TrainingHost host)
        {
            AttemptRecord? best = null;
            foreach (var t in host.Store.Trainees(includeDeleted: true))
                foreach (var a in host.Core.AttemptsOf(t.Key))
                    if (best is null || a.StartedUtc > best.StartedUtc || (a.StartedUtc == best.StartedUtc && string.CompareOrdinal(a.Id, best.Id) > 0)) best = a;
            return best;
        }

        private static AttemptRecord? LastAttemptOf(TrainingHost host, string trainee) =>
            host.Core.AttemptsOf(trainee).OrderBy(a => a.StartedUtc).ThenBy(a => a.Id, StringComparer.Ordinal).LastOrDefault();

        private static string Camel(object value) => JsonNamingPolicy.CamelCase.ConvertName(value.ToString()!);

        /// <summary>The value the path names, read through <paramref name="host"/>'s service core; null when it names nothing (yet).</summary>
        public static JsonNode? Read(TrainingHost host, TrainingAnswers answers, TrainingPathParse p, TrainingSeats? seats = null, bool inReview = false, Func<int, Hrot.UI.Common.Panels.IDebriefController?>? debriefs = null)
        {
            switch (p.Kind)
            {
                case "flowDebrief": case "flowDebriefTarget": case "flowDebriefIndicator": case "flowDebriefFigure": case "flowDebriefMalfunction":
                {
                    // ⭐ U-2 (U2-8) — read from the debrief controller the station adapter holds (the ONE source the screen draws from); null while there is none (outside Debriefing / Saving)
                    if (debriefs?.Invoke(int.TryParse(p.Arg1, out int dn) ? dn : -1) is not { } dc) return null;
                    var sum = dc.Summary();
                    if (p.Kind == "flowDebriefIndicator")
                        return sum.Indicators.FirstOrDefault(i => i.Id == p.Arg2) is { } di ? (p.Arg3 == "text" ? JsonValue.Create(di.ValueText) : JsonValue.Create(Math.Round(di.Value, 1))) : null;
                    if (p.Kind == "flowDebriefMalfunction")   // ⭐ CE-4851 — malfunction(i).number · kind · verdict (met · missed · pending) · reacted (a reaction was recorded) · seconds · title (null for a body with no cards)
                    {
                        if (sum.Malfunctions is not { } ms || !int.TryParse(p.Arg2, out int mi) || mi < 1 || mi > ms.Length) return null;
                        var mf = ms[mi - 1];
                        return p.Arg3 switch { "number" => JsonValue.Create(mf.Number), "kind" => JsonValue.Create(mf.Kind), "verdict" => JsonValue.Create(mf.Verdict), "reacted" => JsonValue.Create(mf.Reacted),
                            "seconds" => JsonValue.Create(Math.Round(mf.Seconds, 2)), _ => JsonValue.Create(mf.Title) };
                    }
                    if (p.Kind == "flowDebrief")
                        return p.Arg3 switch { "malfunctions" => sum.Malfunctions is { } mc ? JsonValue.Create(mc.Length) : null,
                            "pathPoints" => sum.PathPoints >= 0 ? JsonValue.Create(sum.PathPoints) : null,   // ⭐ CE-4851 — the points of the flown path the drone map drew (null = not a drone page)
                            "runLine" => sum.RunLine is { } rl ? JsonValue.Create(rl) : null,                // ⭐ CE-4851 — the header's run line (variant · input · uncounted)
                            "state" => JsonValue.Create(sum.State), "targets" => JsonValue.Create(sum.Targets.Length), "rounds" => JsonValue.Create(sum.Rounds), "hits" => JsonValue.Create(sum.Hits),
                            "kind" => sum.Kind is { } kd ? JsonValue.Create(kd) : null, "openFigure" => sum.OpenFigure is { } of ? JsonValue.Create(of) : null, _ => JsonValue.Create(sum.Points) };   // ⭐ CE-4817: which body, which figure is open
                    if (p.Kind == "flowDebriefFigure")   // ⭐ CE-4817 E9-5 — figure(i).name · noShoot · outcome · rounds · hits · marks · markError (px; null until the figure was drawn) · bursts · trackMeanMrad · windows · exposureUsed (fire-control)
                    {
                        if (sum.Figures is not { } figs || !int.TryParse(p.Arg2, out int fi) || fi < 1 || fi > figs.Length) return null;
                        var fg = figs[fi - 1];
                        return p.Arg3 switch { "name" => JsonValue.Create(fg.Name), "noShoot" => JsonValue.Create(fg.NoShoot), "outcome" => JsonValue.Create(fg.Outcome), "rounds" => JsonValue.Create(fg.Rounds), "hits" => JsonValue.Create(fg.Hits),
                            "marks" => JsonValue.Create(fg.Marks),
                            "bursts" => fg.Bursts < 0 ? null : JsonValue.Create(fg.Bursts), "windows" => fg.Windows < 0 ? null : JsonValue.Create(fg.Windows),   // ⭐ CE-4825 FC-S2 — the fire-control debrief's per-target series (null for the engagement debrief)
                            "trackMeanMrad" => fg.TrackMeanMrad < 0f ? null : JsonValue.Create(Math.Round(fg.TrackMeanMrad, 2)), "exposureUsed" => fg.ExposureUsed < 0f ? null : JsonValue.Create(Math.Round(fg.ExposureUsed, 3)),
                            _ => fg.MarkErrorPx < 0f ? null : JsonValue.Create(Math.Round(fg.MarkErrorPx, 2)) };
                    }
                    if (!int.TryParse(p.Arg2, out int ti) || ti < 1 || ti > sum.Targets.Length) return null;
                    var tr = sum.Targets[ti - 1];
                    return p.Arg3 switch { "points" => JsonValue.Create(tr.Points), "holes" => JsonValue.Create(tr.Rounds), "hits" => JsonValue.Create(tr.Hits), "holeError" => tr.HoleErrorPx < 0f ? null : JsonValue.Create(Math.Round(tr.HoleErrorPx, 2)), "zoomed" => tr.HoleErrorPx < 0f ? null : JsonValue.Create(tr.Zoomed), _ => JsonValue.Create(Math.Round(tr.GroupMm, 1)) };
                }
                case "instructorResult":
                    return answers.Instructor.TryGetValue(p.Arg1, out var ir) ? JsonValue.Create(ir) : null;
                case "planVersion":
                    return JsonValue.Create(host.Store.Plan(p.Arg1).Value?.Version ?? 0);   // 0 = none published
                case "planErrors":
                {
                    // the plan check's errors on what the grid shows (the draft when there is one, else the published plan) — the ONE check (PE-4), as PlanSummary counts them
                    var published = host.Store.Plan(p.Arg1).Value; var draft = host.Store.Draft(p.Arg1).Value;
                    var shown = draft ?? published;
                    if (shown is null) return null;
                    return JsonValue.Create(Hrot.Training.Rules.PlanCheck.Check(shown, host.Catalogue, host.Store.Areas().Value ?? new AreasRecord(), null, draft is null ? null : published).Count(x => x.IsError));
                }
                case "recommended":
                {
                    var offer = host.Core.OfferOf(p.Arg1);
                    return offer.Ok && offer.Value!.Recommended.Length > 0 ? JsonValue.Create(offer.Value.Recommended[0].Step.Step) : null;
                }
                case "proficiency":
                {
                    // ⭐ CE-4727 MR-4 — the MIN of the step's skills (an untrained skill = 0, as the recommender reads it), faded to the run's clock
                    var offer = host.Core.OfferOf(p.Arg1);
                    if (!offer.Ok || offer.Value!.Steps.FirstOrDefault(x => x.Step.Step == p.Arg2) is not { } os) return null;
                    if (host.Catalogue.Step(os.Step.Plan, p.Arg2) is not { } info) return null;
                    var area = host.Store.Areas().Value?.Areas.FirstOrDefault(a => a.Id == info.Area);
                    if (area is null) return null;
                    var mine = host.Core.AttemptsOf(p.Arg1).Where(a => a.Area == info.Area).ToList();
                    double min = info.Skills.Length == 0 ? 0 : info.Skills.Min(sk => Hrot.Training.Rules.Proficiency.Skill(area.Params, mine, sk, host.Clock.UtcNow) ?? 0);
                    return JsonValue.Create(Math.Round(min, 4));
                }
                case "level":
                {
                    var attempts = host.Core.AttemptsOf(p.Arg1);
                    var events = host.Store.Events(p.Arg1).Value ?? Array.Empty<ProgressEventRecord>();
                    return JsonValue.Create(Hrot.Training.Rules.Levels.Held(p.Arg2, attempts, events).Level);
                }
                case "attemptField":
                {
                    var all = host.Core.AttemptsOf(p.Arg1).OrderBy(a => a.StartedUtc).ThenBy(a => a.Id, StringComparer.Ordinal).ToList();
                    if (!int.TryParse(p.Arg2, out int nth) || nth < 1 || nth > all.Count) return null;
                    var at = all[nth - 1];
                    if (p.Arg3.StartsWith("indicator(", StringComparison.Ordinal))   // ⭐ CE-4744 B-8 — one indicator's state, camelCase ("notObserved")
                    {
                        string id = p.Arg3.Substring(10, p.Arg3.IndexOf(')') - 10);
                        return at.Indicators.FirstOrDefault(i => i.Id == id) is { } iv ? JsonValue.Create(JsonNamingPolicy.CamelCase.ConvertName(iv.State)) : null;
                    }
                    return p.Arg3 switch
                    {
                        "drawSeed" => at.Run is EpisodeRunStamp { DrawSeed: { } seed } ? JsonValue.Create(seed.ToString("D")) : null,   // ⭐ CE-2515 B — the draw the episode attempt RAN (null on a scenario run / a record from before)
                        "drawVariant" => at.Run is EpisodeRunStamp { Variant: { } dv } ? JsonValue.Create(dv) : null,
                        "joinedAt" => at.JoinedAtSimTime is { } ja ? JsonValue.Create(Math.Round(ja, 4)) : null,
                        "runId" => JsonValue.Create(at.Run.RunId),
                        "runKey" => JsonValue.Create(at.RunKey),
                        "outcome" => JsonValue.Create(Camel(at.Outcome)),
                        "endReason" => JsonValue.Create(at.EndReason),
                        "recording" => at.Recording is null ? null : JsonValue.Create(at.Recording is EpisodeRecordingRef ? "episode" : "run"),
                        "recording.windowStart" => at.Recording is EpisodeRecordingRef er ? JsonValue.Create(Math.Round(er.WindowStart, 4)) : null,
                        _ => at.Recording is EpisodeRecordingRef ew ? JsonValue.Create(Math.Round(ew.WindowEnd, 4)) : null,
                    };
                }
                case "flowEpisodePhase":
                {
                    var eps = seats?.ExistingFlow(int.TryParse(p.Arg1, out int pn) ? pn : -1)?.Episodes;
                    return eps is not null && int.TryParse(p.Arg2, out int ix) && ix >= 1 && ix <= eps.Count ? JsonValue.Create(Camel(eps[ix - 1].Phase)) : null;
                }
                case "flowEpisodes":
                    return seats?.ExistingFlow(int.TryParse(p.Arg1, out int en) ? en : -1) is { } ef ? JsonValue.Create(ef.EpisodesSeen) : null;
                case "flowPairing":   // ⭐ CE-2522 — null when the station is not a drone station (or no flow); else "paired: <drone>" / "unpaired: …"
                    return seats?.ExistingFlow(int.TryParse(p.Arg1, out int pn2) ? pn2 : -1)?.Pairing is { Length: > 0 } pairing ? JsonValue.Create(pairing) : null;
                case "flowReview":
                    return seats?.ExistingFlow(int.TryParse(p.Arg1, out int vn) ? vn : -1) is not null ? JsonValue.Create(inReview) : null;   // false / true while that station's flow exists
                case "flowReviewLead":
                    return inReview && seats?.ExistingFlow(int.TryParse(p.Arg1, out int vl) ? vl : -1) is { ReviewAt: { } at1 } && debriefs?.Invoke(vl) is { } dl && dl.Summary().SeekShotAt is { } shotAt ? JsonValue.Create(Math.Round(shotAt - at1, 3)) : null;
                case "flowReviewAt":
                    return inReview && seats?.ExistingFlow(int.TryParse(p.Arg1, out int va) ? va : -1) is { ReviewAt: { } at0 } ? JsonValue.Create(Math.Round(at0, 3)) : null;
                case "flowReviewState":
                    return inReview && seats?.ExistingFlow(int.TryParse(p.Arg1, out int vs) ? vs : -1) is { } rf2 ? JsonValue.Create(Camel(rf2.State)) : null;
                case "deployState": case "deployRefusal":
                {
                    if (seats is null || !int.TryParse(p.Arg1, out int dn) || seats.Existing(dn) is not { } seat) return null;
                    return p.Kind == "deployState" ? JsonValue.Create(Camel(seat.Flow.State)) : seat.Flow.LastRefusal.Length > 0 ? JsonValue.Create(seat.Flow.LastRefusal) : null;
                }
                case "flowReason":
                    return seats?.ExistingFlow(int.TryParse(p.Arg1, out int rn) ? rn : -1) is { LastRefusal.Length: > 0 } rf ? JsonValue.Create(rf.LastRefusal) : null;
                case "indicatorField":
                {
                    var last = LastAttemptOf(host, p.Arg1);
                    if (last?.Indicators.FirstOrDefault(i => i.Id == p.Arg2) is not { } iv) return null;
                    return p.Arg3 == "value" ? JsonValue.Create(Math.Round(iv.Value, 4)) : JsonValue.Create(JsonNamingPolicy.CamelCase.ConvertName(iv.State));   // state camelCase, as attempt(n).indicator(id).state
                }
                case "indicatorScore":
                {
                    var last = LastAttemptOf(host, p.Arg1);
                    return last?.Indicators.FirstOrDefault(i => i.Id == p.Arg2) is { } iv ? JsonValue.Create(Math.Round(iv.Score, 4)) : null;
                }
                case "flowState": case "flowVerdict": case "flowAttempt": case "flowRefusal": case "flowRun":
                {
                    if (seats is null || !int.TryParse(p.Arg1, out int n) || seats.ExistingFlow(n) is not { } flow) return null;
                    return p.Kind switch
                    {
                        "flowState" => JsonValue.Create(Camel(flow.State)),
                        "flowVerdict" => flow.Verdict is { } v ? JsonValue.Create(Camel(v.Outcome)) : null,
                        "flowAttempt" => flow.AttemptId is { } id ? JsonValue.Create(id) : null,
                        "flowRun" => flow.RunId is { } run ? JsonValue.Create(run) : null,
                        _ => flow.LastRefusalCode.Length > 0 ? JsonValue.Create(Camel(flow.LastRefusalCode)) : null,
                    };
                }
                case "lastAttemptOutcome": case "lastAttemptStep": case "lastAttemptEndReason": case "lastAttemptInput": case "lastAttemptMalfunctions": case "lastAttemptUncounted":
                {
                    var last = LastAttempt(host);
                    if (last is null) return null;
                    return p.Kind switch
                    {
                        "lastAttemptOutcome" => JsonValue.Create(Camel(last.Outcome)),
                        "lastAttemptStep" => JsonValue.Create(last.Plan.Step),
                        "lastAttemptInput" => JsonValue.Create(last.Input),
                        "lastAttemptMalfunctions" => JsonValue.Create(string.Join(";", last.Malfunctions)),
                        "lastAttemptUncounted" => JsonValue.Create(last.Uncounted),
                        _ => JsonValue.Create(last.EndReason),
                    };
                }
                case "clock":
                    return JsonValue.Create(host.Clock.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'", System.Globalization.CultureInfo.InvariantCulture));
                case "checkIn":
                    return answers.CheckIns.TryGetValue(p.Arg1, out var ci) && ci.Ok && host.Core.PhaseOf(ci.Value!.CheckIn) is { } phase
                        ? JsonValue.Create(phase switch { CheckInPhase.Open => "ready", CheckInPhase.Playing => "playing", CheckInPhase.CheckedOut => "checkedOut", _ => "refused" })
                        : null;
                case "refusal":
                    return answers.CheckIns.TryGetValue(p.Arg1, out var rc) && !rc.Ok ? JsonValue.Create(Camel(rc.Refusal!.Code))
                         : answers.CheckOuts.TryGetValue(p.Arg1, out var ro) && !ro.Ok ? JsonValue.Create(Camel(ro.Refusal!.Code)) : null;
                case "replica":
                    return host.Core.ReplicaHolder(p.Arg1) is { } holder ? JsonValue.Create(holder) : null;
                case "replicaLost":
                    return host.Core.ReplicaLost(p.Arg1) is { } lost ? JsonValue.Create(lost) : null;   // ⭐ FS-G6 FR-4 — null while nobody holds it
                case "attempts":
                    return JsonValue.Create(host.Core.AttemptsOf(p.Arg1).Length);
                case "lastOutcome":
                {
                    var last = host.Core.AttemptsOf(p.Arg1).OrderBy(a => a.StartedUtc).ThenBy(a => a.Id, StringComparer.Ordinal).LastOrDefault();
                    return last is null ? null : JsonValue.Create(Camel(last.Outcome));
                }
                case "step":
                {
                    var offer = host.Core.OfferOf(p.Arg1);
                    if (!offer.Ok || offer.Value!.Steps.FirstOrDefault(s => s.Step.Step == p.Arg2) is not { } step) return null;
                    // ⭐ CE-2514 DT4-6 — what the STATION offers: a step that needs sticks reads locked while seat 1 has no pad (the service cannot know)
                    if (step.NeedsSticks && seats?.ExistingFlow(1) is { NoPad: true }) return JsonValue.Create("locked");
                    return JsonValue.Create(Camel(step.Open));
                }
                default: return null;
            }
        }
    }
}
