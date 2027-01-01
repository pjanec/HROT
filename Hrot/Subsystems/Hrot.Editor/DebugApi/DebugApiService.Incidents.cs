using System.Globalization;
using System.Text.Json.Nodes;

namespace Hrot.Editor.DebugApi
{
    public sealed partial class DebugApiService
    {
        /// <summary>
        /// ⭐ CE-13428 (<c>docs/DESIGN_Scenario_Macros.md</c> §1.1) — <c>GET /incidents</c>: the incidents the instructor may insert into the running
        /// exercise (the macros under <c>macros/inject/</c>, the SAME list the Game master's Incidents row shows).
        /// </summary>
        public JsonNode Incidents()
        {
            var arr = new JsonArray();
            foreach (var i in Hrot.Editor.AiShared.Browser.IncidentCatalog.Injects())
                arr.Add(new JsonObject { ["macro"] = i.Macro, ["label"] = i.Label, ["what"] = i.What });
            return new JsonObject { ["incidents"] = arr, ["refusal"] = IncidentRefusal() };
        }

        /// <summary>Why an incident cannot be inserted now, or null: the instructor's End rule (a running Live exercise — <c>InstructorEnd.RunRefusal</c>).</summary>
        private string? IncidentRefusal() => Hrot.UI.Common.Rules.InstructorEnd.RunRefusalFor("an incident is inserted into", _time);

        /// <summary>
        /// ⭐ CE-13428 — <c>POST /incidents/insert {"macro": "inject/incident-car-bomb", "at": [x, y(, z)], "heading": deg?}</c>: the instructor inserts an
        /// incident into the RUNNING exercise — an <c>InsertMacro</c> one-shot rule through the node's creation path (<c>GmOneShot.Create</c>, the Game
        /// master's own path: it shows under Rules ▸ Game master (live)). ⛔ No second insertion path. Refused outside a running Live exercise.
        /// </summary>
        public (JsonNode? result, string? error) InsertIncident(JsonObject? body)
        {
            if (body is null) return (null, "the body is {\"macro\": \"inject/…\", \"at\": [x, y(, z)], \"heading\": deg?}");
            string? macro = body["macro"] is JsonValue mv && mv.TryGetValue<string>(out var m) ? m : null;
            if (string.IsNullOrWhiteSpace(macro)) return (null, "macro is required (GET /incidents lists them)");
            if (body["at"] is not JsonArray at || at.Count < 2) return (null, "at is required: [x, y] or [x, y, z] in scenario metres");
            float Num(JsonNode? n) => n is JsonValue v && v.TryGetValue<double>(out var d) ? (float)d : float.NaN;
            var where = new System.Numerics.Vector3(Num(at[0]), Num(at[1]), at.Count > 2 ? Num(at[2]) : 0f);
            if (float.IsNaN(where.X) || float.IsNaN(where.Y) || float.IsNaN(where.Z)) return (null, "at must hold numbers");
            float heading = body["heading"] is null ? 0f : Num(body["heading"]);
            if (float.IsNaN(heading)) return (null, "heading must be a number (degrees)");
            if (IncidentRefusal() is { } refused) return (null, "not inserted: " + refused);
            var (creation, error) = ResolveEntityCreation();
            if (creation is null) return (null, error);
            var step = Hrot.UI.Common.Rules.GmOneShot.IncidentStep(macro, where, heading);
            Hrot.UI.Common.Rules.GmOneShot.Create(creation, Hrot.UI.Common.Rules.GmOneShot.TriggerParamsJson(step));
            return (new JsonObject
            {
                ["inserted"] = macro,
                ["at"] = new JsonArray(where.X, where.Y, where.Z),
                ["heading"] = heading,
                ["rule"] = Hrot.UI.Common.Rules.GmOneShot.TitleOf(step.Act),
                ["note"] = "a one-shot rule runs InsertMacro on its next tick; the macro expands through the creation path (see Rules ▸ "
                           + Hrot.UI.Common.Rules.GmOneShot.GroupName + ")",
            }, null);
        }
    }
}
