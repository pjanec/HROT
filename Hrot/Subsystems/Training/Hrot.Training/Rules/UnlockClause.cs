namespace Hrot.Training.Rules;

/// <summary>A parsed <c>unlock</c> clause (§4.2). One record per form; parsed ONCE per plan read (RE-6).</summary>
public abstract record UnlockClause;

public sealed record Always : UnlockClause;
public sealed record LevelHeld(string Area, int Level) : UnlockClause;
public sealed record StepPassed(string Step) : UnlockClause;
/// <summary>Every named skill's proficiency ≥ the mark. <c>SkillsOf</c> (a step id) or <c>Skills</c> (explicit ids).</summary>
public sealed record ProficiencyAtLeast(string? SkillsOf, string[] Skills, ProficiencyMark AtLeast) : UnlockClause;
public sealed record PartComplete(string Part) : UnlockClause;
/// <summary>⭐ CE-2515 C (drone §9.10 DC-4, Q-2) — met when the union of the malfunction kinds of this trainee's COUNTED attempts covers every kind named.</summary>
public sealed record MetMalfunctions(string[] Kinds) : UnlockClause;
public sealed record Released : UnlockClause;
public sealed record AllOf(UnlockClause[] Clauses) : UnlockClause;
public sealed record AnyOf(UnlockClause[] Clauses) : UnlockClause;

/// <summary><c>atLeast</c>: "ready" · "nearly" (read from the area) or a number.</summary>
public sealed record ProficiencyMark(string? Band, double? Number)
{
    public double Threshold(Hrot.Training.Contracts.AreaParams p) => Number ?? (Band == "nearly" ? p.Nearly : p.Ready);
}
