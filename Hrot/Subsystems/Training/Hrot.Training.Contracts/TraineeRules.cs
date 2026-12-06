using System.Text.RegularExpressions;

namespace Hrot.Training.Contracts;

/// <summary>⭐ IA-4 — the new-trainee rules, ONE copy: the web form runs them in the browser and <c>TrainingService.CreateTrainee</c> runs them again.</summary>
public static class TraineeRules
{
    public const int MaxName = 60;
    private static readonly Regex MilitaryId = new(@"^[A-Za-z0-9][A-Za-z0-9\-]{2,19}$", RegexOptions.Compiled);

    /// <summary>The problems, one sentence each; empty = acceptable. <paramref name="knownUnits"/>: when given, the unit must be one of them.</summary>
    public static string[] Validate(NewTrainee t, IReadOnlyCollection<string>? knownUnits = null)
    {
        var problems = new List<string>();
        if (string.IsNullOrWhiteSpace(t.MilitaryId) || !MilitaryId.IsMatch(t.MilitaryId))
            problems.Add("The military id is 3–20 letters, digits or hyphens, starting with a letter or digit.");
        if (string.IsNullOrWhiteSpace(t.FirstName)) problems.Add("The first name is required.");
        if (string.IsNullOrWhiteSpace(t.LastName)) problems.Add("The last name is required.");
        if (t.FirstName?.Length > MaxName || t.LastName?.Length > MaxName || t.MiddleName?.Length > MaxName) problems.Add($"A name is at most {MaxName} characters.");
        if (string.IsNullOrWhiteSpace(t.Unit)) problems.Add("The unit is required.");
        else if (knownUnits is not null && !knownUnits.Contains(t.Unit)) problems.Add($"The unit '{t.Unit}' is not known.");
        return problems.ToArray();
    }
}
