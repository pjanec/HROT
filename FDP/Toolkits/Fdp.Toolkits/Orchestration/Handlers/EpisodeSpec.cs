namespace Fdp.Toolkit.Orchestration.Handlers
{
    /// <summary>⭐ CE-2515 B (drone §9.8/§9.9 DB-1) — the RANDOM DRAW of a course episode: the variant and the salt every Pick / <c>$between</c> of its expansion uses. A start carrying one repeats an earlier episode's draw ("Repeat — same"); null = the fresh draw (the host's variant, the derived instance GUID).</summary>
    public readonly record struct EpisodeDraw(int Variant, System.Guid Salt)
    {
        /// <summary>The variant of "the host's own" (the station could not see it): the owner then draws under its host scenario's variant.</summary>
        public const int HostVariant = -1;
    }

    /// <summary>⭐ CE-2515 B — the ONE derivation of a course episode's instance GUID (and so of its default draw salt): the owner's handler and the station's stamp both call it.</summary>
    public static class EpisodeCourseIdentity
    {
        public static System.Guid InstanceGuid(System.Guid episodeId, string course) => Fdp.Toolkit.Scenario.EntityGuidDerivation.Derive(episodeId, "episode-course:" + course);
    }

    /// <summary>
    /// ⭐ CE-4764 / CE-4765 (DESIGN_Training_Data_And_Rules §40 EP-11) — the ONE shape of an episode op's payload, at every site that carries it (the intent, the request and node DTOs, the UI cache,
    /// the handlers). Two kinds of START: a SCENARIO episode (<see cref="ScenarioId"/>) and a COURSE episode (<see cref="Course"/> = a macro path, <see cref="At"/> = the <c>RefKey</c> of a place
    /// on the node, <see cref="ArgsJson"/> = the macro's args). A STOP needs only <see cref="EpisodeId"/>; ⭐ CE-4766 (§42 EP-21) <see cref="Keep"/> on a stop = close and judge the course but REMOVE nothing (the debrief reads the frozen statuses; a second stop without it removes them). Replaces <c>EpisodeSpec</c>.
    /// </summary>
    public record struct EpisodeSpec(Fdp.Core.EpisodeId EpisodeId, string? ScenarioId, string? Course, string? At, string? ArgsJson, bool IsStart, bool Keep = false, EpisodeDraw? Draw = null)
    {
        /// <summary>A scenario episode's (or a stop's) spec — the pre-course shape.</summary>
        public EpisodeSpec(Fdp.Core.EpisodeId episodeId, string? scenarioId, bool IsStart) : this(episodeId, scenarioId, null, null, null, IsStart) { }

        /// <summary>True for a course episode: a macro at a place, no scenario.</summary>
        public readonly bool IsCourse => !string.IsNullOrWhiteSpace(Course);

        /// <summary>
        /// EP-14 — null when acceptable, else the reason. A start needs the id and EXACTLY one of {scenario} / {course + at}; a course episode has no scenario id (and so no prefetch).
        /// A stop needs only the id.
        /// </summary>
        public readonly string? Validate()
        {
            if (EpisodeId == System.Guid.Empty) return "an episode op needs an EpisodeId";
            if (!IsStart) return null;
            bool scenario = !string.IsNullOrWhiteSpace(ScenarioId), course = IsCourse, place = !string.IsNullOrWhiteSpace(At);
            if (scenario && (course || place)) return "an episode is a scenario OR a course at a place, not both";
            if (scenario) return null;
            if (!course) return "a start needs a ScenarioId, or a Course and an At";
            if (!place) return "a course episode needs At (the RefKey of the place)";
            return null;
        }
    }
}
