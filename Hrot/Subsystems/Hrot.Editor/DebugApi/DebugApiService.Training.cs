using Hrot.Training.Station;
using System;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using Hrot.Training.Contracts;
using Hrot.Training.Hosting;
using Hrot.Editor.Director;

namespace Hrot.Editor.DebugApi
{
    /// <summary>
    /// ⭐ CE-4722 (DESIGN_Training_Data_And_Rules §24 ED-3) — <c>/training/*</c>: the service clock and a read-only view of the training store, for the
    /// regression suite and for an agent. ⛔ Never a credential: the store view has no salt or hash to show (the store does not hand them out). Only the editor
    /// owns a <see cref="TrainingHost"/>; every other host answers "training is not hosted here".
    /// </summary>
    public sealed partial class DebugApiService
    {
        private Func<TrainingHost?>? _training;

        /// <summary>The training host this service reads (null: none). A rail reads it to prove the editor passed its own.</summary>
        internal TrainingHost? TrainingHostInUse => _training?.Invoke();

        // ═══════ ⭐ CE-3525 (DESIGN_Scenario_Regression §11.6) — the multi-process tier: a checks.json judged ON THIS node over its live world ═══════

        /// <summary>The live verify driver the editor frame ticks (null on a host that has none). ⛔ The editor HOLDS it.</summary>
        public Hrot.Editor.Director.LiveVerifyDriver? LiveVerify { get; set; }

        /// <summary>This host's sim time (what <c>GET /status</c> calls simTime) — the live verify run's clock.</summary>
        public double SimTimeNow => _time.TotalTime;

        /// <summary>⭐ CE-3536 — the cluster's pause DECISION as this node's transport sees it (<c>ITimeTransportFacade.IsPaused</c>): the live verify driver pauses a
        /// clock only when it is running, and resumes only the pause it made (a user's pause outlives the run's).</summary>
        public bool TimePaused => _time.IsPaused;

        /// <summary>POST /verify/live — begins judging <paramref name="scenario"/>'s checks.json at the node's sim time.</summary>
        public (JsonNode? Result, string? Error, int Status) StartLiveVerify(string? scenario, int? musclePort = null)
        {
            if (LiveVerify is not { } d) return (null, "this host has no live verify driver.", 404);
            var why = d.Start(scenario ?? "", musclePort);
            return why is null ? (d.Status(), null, 200) : (null, why, 409);
        }

        /// <summary>GET /verify/live — the run's state and, when done, its verdicts.</summary>
        public (JsonNode? Result, string? Error, int Status) GetLiveVerify()
            => LiveVerify is { } d ? (d.Status(), null, 200) : (null, "this host has no live verify driver.", 404);

        private const string NotHosted = "training is not hosted here (only the editor owns the training service).";

        private static JsonNode? Json<T>(T value) => JsonNode.Parse(TrainingJson.Serialize(value));

        /// <summary><c>GET /training/clock</c> — the service's now, and how far it is from the system's.</summary>
        public (JsonNode? Result, string? Error, int Status) GetTrainingClock()
        {
            if (TrainingHostInUse is not { } h) return (null, NotHosted, 404);
            return (ClockNode(h), null, 200);
        }

        private static JsonObject ClockNode(TrainingHost h) => new()
        {
            ["utc"] = Json(h.Clock.UtcNow), ["systemUtc"] = Json(DateTime.UtcNow), ["offsetSeconds"] = Math.Round(h.Clock.Offset.TotalSeconds, 3),
        };

        /// <summary><c>POST /training/clock {utc}</c> or <c>{addHours}</c> — moves ONLY the service's clock; the simulation's time is untouched.</summary>
        public (JsonNode? Result, string? Error, int Status) SetTrainingClock(JsonNode? utc, JsonNode? addHours)
        {
            if (TrainingHostInUse is not { } h) return (null, NotHosted, 404);
            if ((utc is null) == (addHours is null)) return (null, "give exactly one of: utc (an ISO-8601 time ending in Z) or addHours (a number).", 400);
            if (utc is not null)
            {
                string? text = utc is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;
                if (text is null || !DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var parsed))
                    return (null, "utc must be an ISO-8601 time such as 2026-12-01T08:00:00Z.", 400);
                h.Clock.Set(DateTime.SpecifyKind(parsed, DateTimeKind.Utc));
            }
            else
            {
                if (addHours is not JsonValue v || !v.TryGetValue<double>(out var hours) || double.IsNaN(hours) || double.IsInfinity(hours))
                    return (null, "addHours must be a number.", 400);
                h.Clock.Add(TimeSpan.FromHours(hours));
            }
            return (ClockNode(h), null, 200);
        }

        /// <summary><c>GET /training/store/trainees</c> — every trainee, the deleted ones flagged.</summary>
        public (JsonNode? Result, string? Error, int Status) GetTrainingTrainees()
        {
            if (TrainingHostInUse is not { } h) return (null, NotHosted, 404);
            var list = new JsonArray();
            foreach (var t in h.Store.Trainees(includeDeleted: true))
            {
                var node = (JsonObject)Json(t)!;
                node["isDeleted"] = t.Deleted is not null;
                list.Add(node);
            }
            return (new JsonObject { ["count"] = list.Count, ["trainees"] = list }, null, 200);
        }

        /// <summary><c>GET /training/store/trainee?key=</c> — the record, his attempts and his events.</summary>
        public (JsonNode? Result, string? Error, int Status) GetTrainingTrainee(string? key)
        {
            if (TrainingHostInUse is not { } h) return (null, NotHosted, 404);
            if (string.IsNullOrWhiteSpace(key)) return (null, "key is required (GET /training/store/trainees lists them).", 400);
            var t = h.Store.Trainee(key);
            if (!t.Ok) return (null, t.Refusal!.Message, t.Refusal.Code == RefusalCode.InvalidInput ? 400 : 404);
            return (new JsonObject
            {
                ["trainee"] = Json(t.Value),
                ["attempts"] = Json(h.Store.Attempts(key).Value ?? Array.Empty<AttemptRecord>()),
                ["events"] = Json(h.Store.Events(key).Value ?? Array.Empty<ProgressEventRecord>()),
            }, null, 200);
        }

        /// <summary><c>GET /training/store/plans</c> — every plan.</summary>
        public (JsonNode? Result, string? Error, int Status) GetTrainingPlans()
        {
            if (TrainingHostInUse is not { } h) return (null, NotHosted, 404);
            var plans = h.Store.Plans();
            return (new JsonObject { ["count"] = plans.Length, ["plans"] = Json(plans) }, null, 200);
        }

        /// <summary><c>GET /training/store/progress?key=</c> — his progress, computed by the service core with no session.</summary>
        public (JsonNode? Result, string? Error, int Status) GetTrainingProgress(string? key)
        {
            if (TrainingHostInUse is not { } h) return (null, NotHosted, 404);
            if (string.IsNullOrWhiteSpace(key)) return (null, "key is required (GET /training/store/trainees lists them).", 400);
            var p = h.Core.ProgressOf(key);
            if (!p.Ok) return (null, p.Refusal!.Message, p.Refusal.Code == RefusalCode.InvalidInput ? 400 : 404);
            return (new JsonObject { ["trainee"] = key, ["progress"] = Json(p.Value) }, null, 200);
        }
        // ═══════ ⭐ CE-4726c (§34 FC-1) — the station flow, driven EXACTLY as a screen's buttons would (D-1: the agent never calls the service itself) ═══════

        private Func<TrainingSeats?>? _trainingSeats;

        /// <summary>The seats this service drives (null: none). A rail reads it to prove the editor passed its own.</summary>
        internal TrainingSeats? TrainingSeatsInUse => _trainingSeats?.Invoke();

        /// <summary>The flow of station <paramref name="n"/> (1-based), or why there is none.</summary>
        private (TrainingFlow? Flow, string? Error, int Status) FlowOfStation(int n)
        {
            if (TrainingHostInUse is null || TrainingSeatsInUse is not { } seats) return (null, NotHosted, 404);
            if (n < 1) return (null, "station must be a number ≥ 1.", 400);
            try { return (seats.FlowOf(n), null, 200); }
            catch (InvalidOperationException e) { return (null, e.Message + " (POST /training/station {n, id}).", 409); }
        }

        private static JsonNode? FlowNode(int n, TrainingFlow f)
        {
            var s = f.Snapshot();
            var node = new JsonObject
            {
                ["station"] = n, ["stationId"] = s.Station, ["state"] = s.State.ToString(), ["mode"] = s.Mode.ToString(), ["checkIn"] = s.CheckIn, ["session"] = s.Session, ["trainee"] = s.Trainee,
                ["scenario"] = s.Scenario, ["runId"] = s.RunId, ["attemptId"] = s.AttemptId, ["lastRefusal"] = s.LastRefusal, ["step"] = f.Step?.Step, ["manNetId"] = f.ManNetId,   // ⭐ CE-4815 C-3 — the deployed man (0 until spawned): what a script reads his ownership by
            };
            if (s.Verdict is { } v) node["verdict"] = new JsonObject { ["outcome"] = v.Outcome.ToString(), ["score"] = v.Score, ["endReason"] = v.EndReason, ["recorded"] = v.Recorded, ["saveNote"] = v.SaveNote };
            return node;
        }

        private static (int N, string? Error) StationNumber(string? station)
        {
            if (string.IsNullOrWhiteSpace(station)) return (1, null);
            return int.TryParse(station, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) && n >= 1 ? (n, null) : (0, "station must be a number ≥ 1.");
        }

        /// <summary><c>GET /training/state?station=n</c> — where station n's flow stands.</summary>
        public (JsonNode? Result, string? Error, int Status) GetTrainingState(string? station)
        {
            var (n, bad) = StationNumber(station); if (bad is not null) return (null, bad, 400);
            var (f, e, st) = FlowOfStation(n);
            return f is null ? (null, e, st) : (FlowNode(n, f), null, 200);
        }

        /// <summary>One flow action: <paramref name="act"/> returns null when the flow asked, else why not (409).</summary>
        public (JsonNode? Result, string? Error, int Status) DriveTrainingFlow(string? station, Func<TrainingFlow, string?> act)
        {
            var (n, bad) = StationNumber(station); if (bad is not null) return (null, bad, 400);
            var (f, e, st) = FlowOfStation(n);
            if (f is null) return (null, e, st);
            var why = act(f);
            return why is null ? (new JsonObject { ["asked"] = true, ["flow"] = FlowNode(n, f) }, null, 200) : (null, why, 409);
        }

        /// <summary><c>POST /training/login {station, militaryId, pin}</c>.</summary>
        public (JsonNode? Result, string? Error, int Status) TrainingLogin(string? station, string? militaryId, string? pin)
        {
            if (string.IsNullOrWhiteSpace(militaryId) || pin is null) return (null, "militaryId and pin are required.", 400);
            return DriveTrainingFlow(station, f => f.LogIn(militaryId, pin));
        }

        /// <summary><c>POST /training/choose {station, step}</c> — the step by id (<c>"N-1"</c>).</summary>
        public (JsonNode? Result, string? Error, int Status) TrainingChoose(string? station, string? step)
        {
            if (string.IsNullOrWhiteSpace(step)) return (null, "step is required (a plan step id such as N-1).", 400);
            return DriveTrainingFlow(station, f => f.Choose(step));
        }

        /// <summary><c>POST /training/station {n, id}</c> — binds station n to a stations.json id (what the check-in screen's station setting does).</summary>
        public (JsonNode? Result, string? Error, int Status) BindTrainingStation(int n, string? id)
        {
            if (TrainingHostInUse is null || TrainingSeatsInUse is not { } seats) return (null, NotHosted, 404);
            if (n < 1 || string.IsNullOrWhiteSpace(id)) return (null, "n (≥ 1) and id (a stations.json id) are required.", 400);
            seats.Bind(n, id);
            return (new JsonObject { ["station"] = n, ["id"] = id }, null, 200);
        }
    }
}
