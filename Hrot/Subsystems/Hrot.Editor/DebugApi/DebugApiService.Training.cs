using System;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using Hrot.Training.Contracts;
using Hrot.Training.Hosting;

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
    }
}
