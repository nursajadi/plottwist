using WebAppTest.Core.Pages;

namespace WebAppTest.Specs.Smoke;

public enum CheckStatus
{
    Passed,
    PassedWithWarnings,
    Failed,
    Skipped
}

/// <summary>Outcome of opening one page.</summary>
/// <param name="FinalPath">Path (and query) the browser ended on.</param>
public sealed record PageCheckResult(
    PageEntry Page,
    CheckStatus Status,
    TimeSpan? LoadTime,
    IReadOnlyList<string> Errors,
    IReadOnlyList<string> Warnings,
    string? FinalPath,
    string? ArtifactDir)
{
    /// <summary>Execution order within the run ("how far did it get").</summary>
    public int Sequence { get; init; }

    public DateTime FinishedAt { get; init; } = DateTime.Now;

    /// <summary>The page ended on the login screen (dead session or no permission).</summary>
    public bool LandedOnLogin { get; init; }
}

/// <summary>Outcome of any other test tagged [Smoke] (e.g. login), recorded automatically by SpecBase.</summary>
public sealed record GeneralCheckResult(
    string Group,
    string Name,
    CheckStatus Status,
    TimeSpan? Duration,
    string? Error)
{
    public int Sequence { get; init; }

    public DateTime FinishedAt { get; init; } = DateTime.Now;
}
