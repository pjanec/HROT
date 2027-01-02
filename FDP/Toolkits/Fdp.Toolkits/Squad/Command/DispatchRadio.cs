using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.Toolkit.Behavior.Components;

namespace Fdp.Toolkit.Squad.Command
{
    /// <summary>⭐ <c>CE-13499</c> (DR-5) — the word of a civil callsign; on the wire in <see cref="CommandReport.Phase"/>, its number in <see cref="CommandReport.Count"/>. ⚠ Member names unique (one IDL scope).</summary>
    public enum RadioCall : byte { NoCallsign = 0, Patrol = 1, AmbulanceCall = 2, EngineCall = 3, RescueCall = 4 }

    /// <summary>
    /// ⭐⭐ <c>CE-13499</c> (📄 docs/designs/city-life/DESIGN_Dispatch_Radio.md) — the dispatch radio's words: which reports are radio lines, how long each is on air, the callsigns, and the line as text
    /// (the instructor's log and the checks' <c>radio</c> cue read the same one). Pure. WHO speaks WHEN is <c>IncidentRadio</c>'s. ⛔ Never a place name (DR-3, the user).
    /// </summary>
    public static class DispatchRadio
    {
        /// <summary>The silence between two lines (s): the channel is free this long after the last one ended. An answer comes 1–2 s after what it answers (DR-7).</summary>
        public const double GapSeconds = 1.2;

        public static bool IsRadio(ReportKind kind) => kind is >= ReportKind.CallReceived and <= ReportKind.UnitClear;

        /// <summary>How long the line is on air (s), by its number of phrases.</summary>
        public static double SecondsOf(ReportKind kind) => kind switch
        {
            ReportKind.CallReceived => 4.0,
            ReportKind.UnitDispatched => 3.5,
            ReportKind.HelpRequested => 3.0,
            _ => 2.0,
        };

        /// <summary>The callsign as said: "Patrol 1".</summary>
        public static string Callsign(RadioCall word, int number) => word == RadioCall.NoCallsign || number <= 0 ? "unit" : WordOf(word) + " " + number.ToString(System.Globalization.CultureInfo.InvariantCulture);

        public static string WordOf(RadioCall word) => word switch
        {
            RadioCall.Patrol => "Patrol", RadioCall.AmbulanceCall => "Ambulance", RadioCall.EngineCall => "Engine", RadioCall.RescueCall => "Rescue", _ => "",
        };

        /// <summary>The incident in the words of the radio.</summary>
        public static string Said(IncidentKind kind) => kind switch
        {
            IncidentKind.TrafficAccident => "a traffic accident",
            IncidentKind.Arrest => "a suspect held",
            IncidentKind.ArmedMan => "a man with a gun",
            IncidentKind.Disturbance => "a fight",
            IncidentKind.DangerousAnimal => "a dangerous animal",
            IncidentKind.Theft => "a theft",
            IncidentKind.ManDown => "a man down",
            _ => "a major incident",
        };

        /// <summary>The line as text, or null when <paramref name="r"/> is no radio line.</summary>
        public static string? Line(in CommandReport r)
        {
            if (!IsRadio(r.Kind)) return null;
            string unit = Callsign((RadioCall)r.Phase, r.Count), what = Said((IncidentKind)r.Subtype);
            return r.Kind switch
            {
                ReportKind.CallReceived => $"Call to Control: {what}.",
                ReportKind.UnitDispatched => $"Control to {unit}: respond, {what}.",
                ReportKind.DispatchAck => $"{unit} to Control: copy, en route.",
                ReportKind.UnitOnScene => $"{unit} to Control: on scene.",
                ReportKind.HelpRequested => $"{unit} to Control: requesting {((RequestKind)r.Subtype switch { RequestKind.FireService => "the fire service", RequestKind.Police => "backup", _ => "an ambulance" })}.",
                _ => $"{unit} to Control: clear.",
            };
        }

        /// <summary>
        /// The number in <paramref name="name"/> when it is the callsign itself ("Patrol 2" ⇒ 2), else 0: a car its author named so is called so. Allocation-free.
        /// </summary>
        public static int NumberInName(System.ReadOnlySpan<char> name, RadioCall word)
        {
            string w = WordOf(word);
            if (w.Length == 0 || name.Length < w.Length + 2 || !name.StartsWith(w, System.StringComparison.OrdinalIgnoreCase) || name[w.Length] != ' ') return 0;
            int n = 0;
            for (int i = w.Length + 1; i < name.Length; i++)
            {
                if (name[i] is < '0' or > '9') return 0;
                n = n * 10 + (name[i] - '0');
                if (n > byte.MaxValue) return 0;
            }
            return n;
        }

        /// <summary>A call that joined an open incident: when one of <paramref name="hq"/>'s own units made it, the radio says that it asked for more. Serial code only (the staff's inbox).</summary>
        internal static void NoteAsked(EntityRepository repo, Entity hq, ref IncidentPicture p, RequestKind kind, Entity from)
        {
            var help = kind switch
            {
                RequestKind.Casevac or RequestKind.ManDown => RadioHelp.AskedAmbulance,
                RequestKind.FireService => RadioHelp.AskedFire,
                RequestKind.Police or RequestKind.ShotsFired => RadioHelp.AskedPolice,
                _ => RadioHelp.NoHelp,
            };
            if (help == RadioHelp.NoHelp || (p.HelpAsked & help) != 0 || !IsItsOwn(repo, hq, from)) return;
            Asked(ref p, help, CommandPictureOps.NetIdOf(repo, from));
        }

        /// <summary><paramref name="by"/> (a network id: the unit, its group or one of its men) asked for <paramref name="help"/>; said once per incident.</summary>
        public static void Asked(ref IncidentPicture p, RadioHelp help, int by)
        {
            if ((p.HelpAsked & help) != 0 || by == 0) return;
            p.HelpAsked |= help;
            if (help == RadioHelp.AskedAmbulance) p.AmbulanceAskedBy = by;
            else if (help == RadioHelp.AskedFire) p.FireAskedBy = by;
            else p.PoliceAskedBy = by;
        }

        /// <summary>In the HQ's roster, or a man of one who is (by his unit, or by the car he sits in).</summary>
        private static bool IsItsOwn(EntityRepository repo, Entity hq, Entity from)
        {
            if (from.IsNull || !repo.IsAlive(from) || !repo.IsComponentTypeRegistered<UnitRoster>() || !repo.HasComponent<UnitRoster>(hq)) return false;
            ref readonly var roster = ref repo.GetComponentRO<UnitRoster>(hq);
            var unit = repo.IsComponentTypeRegistered<UnitSubordinate>() && repo.HasComponent<UnitSubordinate>(from) ? repo.GetComponentRO<UnitSubordinate>(from).Commander : Entity.Null;
            var car = repo.IsComponentTypeRegistered<IsEmbarkedTag>() && repo.HasComponent<IsEmbarkedTag>(from) ? repo.GetComponentRO<IsEmbarkedTag>(from).VehicleEntity : Entity.Null;
            for (int i = 0; i < roster.Count; i++)
                if (roster.SubordinateEntities[i] is var g && !g.IsNull && (g == from || g == unit || g == car)) return true;
            return false;
        }
    }
}
