using System;

namespace Hrot.Training.Contracts;

/// <summary>
/// ⭐ CE-4739 / CE-4776 (DESIGN_Training_Data_And_Rules §43 OS-4) — THE ONE TABLE of run ids, one place for both load paths: a SCENARIO run is <c>scn-&lt;ExerciseId&gt;</c> (the load's exercise), an
/// EPISODE run is <c>epi-&lt;EpisodeId&gt;</c>. The stored <c>runKey</c> is <c>&lt;runId&gt;@&lt;role&gt;</c> (<c>TrainingService.RunKey</c>, the host's <c>TrainingServiceOptions.HostRole</c>), so the editor and a
/// cluster node of the same run never share one (§18.1). Invariant-formatted ("D": 36 characters, no braces).
/// </summary>
public static class RunIds
{
    public const string ScenarioPrefix = "scn-", EpisodePrefix = "epi-";

    /// <summary>The run id of a scenario load: <c>scn-&lt;exerciseId&gt;</c>.</summary>
    public static string Scenario(Guid exerciseId) => ScenarioPrefix + exerciseId.ToString("D");

    /// <summary>The run id of an episode: <c>epi-&lt;episodeId&gt;</c>.</summary>
    public static string Episode(Guid episodeId) => EpisodePrefix + episodeId.ToString("D");

    /// <summary>The stored run key: the run id and the host's role.</summary>
    public static string Key(string runId, string role) => runId + "@" + role;
}
