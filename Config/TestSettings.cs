namespace WebAppTest.Config;

/// <summary>
/// Strongly-typed configuration root. Bound from appsettings.json + appsettings.local.json
/// + environment overrides. Every URL in the suite is derived from <see cref="BaseUrl"/>,
/// so changing the environment under test means editing exactly one value.
/// </summary>
public sealed class TestSettings
{
    public string BaseUrl { get; init; } = string.Empty;
    public string AdminUrlSegment { get; init; } = "admin";

    public TimeoutSettings Timeouts { get; init; } = new();
    public BrowserSettings Browser { get; init; } = new();
    public SecuritySettings Security { get; init; } = new();
    public CredentialsSettings Credentials { get; init; } = new();
    public ArtifactSettings Artifacts { get; init; } = new();
    public SessionSettings Session { get; init; } = new();
    public SmokeSettings Smoke { get; init; } = new();

    /// <summary>Client portal lives at the root.</summary>
    public string ClientUrl => BaseUrl.TrimEnd('/');

    /// <summary>Admin portal is derived — never stored, never duplicated.</summary>
    public string AdminUrl => $"{BaseUrl.TrimEnd('/')}/{AdminUrlSegment.Trim('/')}";
}

public sealed class TimeoutSettings
{
    public int DefaultElementTimeoutMs { get; init; } = 10_000;
    public int NavigationTimeoutMs { get; init; } = 30_000;
}

public sealed class BrowserSettings
{
    public bool Headless { get; init; } = true;
    public int SlowMoMs { get; init; }
    public string Channel { get; init; } = "chromium";
}

public sealed class SecuritySettings
{
    /// <summary>Number of failed attempts after which a captcha is expected.</summary>
    public int FailedLoginThreshold { get; init; } = 3;
}

public sealed class CredentialsSettings
{
    public Credential Admin { get; init; } = new();
    public Credential Client { get; init; } = new();
    public Credential Invalid { get; init; } = new();
}

/// <summary>A single username/password pair.</summary>
public sealed class Credential
{
    public string Username { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
}

/// <summary>When a given kind of diagnostic artifact is kept.</summary>
public enum ArtifactMode
{
    Off,
    OnFailure,
    Always
}

public sealed class ArtifactSettings
{
    /// <summary>Root folder for run output. Relative paths resolve against the project folder.</summary>
    public string OutputDir { get; init; } = "TestResults/artifacts";

    /// <summary>Folder for run reports (smoke-latest.md, ...). Relative paths resolve against the project folder.</summary>
    public string ReportDir { get; init; } = "TestResults/reports";

    /// <summary>How many timestamped run folders to keep; older ones are deleted at run start. 0 = keep all.</summary>
    public int KeepRuns { get; init; } = 10;

    public ArtifactMode Screenshot { get; init; } = ArtifactMode.OnFailure;

    /// <summary>Playwright trace: DOM snapshots, screenshots, console and full network per step.</summary>
    public ArtifactMode Trace { get; init; } = ArtifactMode.OnFailure;

    public ArtifactMode Video { get; init; } = ArtifactMode.OnFailure;

    /// <summary>HAR file: every request/response header and timing, readable in browser dev tools.</summary>
    public ArtifactMode Har { get; init; } = ArtifactMode.OnFailure;
}

public sealed class SmokeSettings
{
    /// <summary>
    /// Comma-separated module keys to check (e.g. "okr,tms"); empty = every module.
    /// Run one module without editing files: TestSettings__Smoke__Modules=okr dotnet test ...
    /// </summary>
    public string Modules { get; init; } = string.Empty;

    /// <summary>
    /// Hard limit for checking one page. Some pages hang the browser well past every individual
    /// timeout (observed: 10+ minutes); past this budget the page is reported as not responding
    /// and the run moves on.
    /// </summary>
    public int PageBudgetSeconds { get; init; } = 90;

    /// <summary>
    /// Video for smoke pages. Off by default: hundreds of parallel recordings load the machine
    /// enough to distort the very load times being measured, and the trace already holds a
    /// screenshot per step. Artifacts:Video still applies to every other test.
    /// </summary>
    public bool RecordVideo { get; init; }

    public IReadOnlySet<string> ModuleFilter =>
        Modules.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
               .ToHashSet(StringComparer.OrdinalIgnoreCase);
}

public sealed class SessionSettings
{
    /// <summary>
    /// Log in once per role and reuse the saved browser session in tests that only need
    /// "an already logged-in user". Login specs always log in for real regardless.
    /// </summary>
    public bool ReuseLogin { get; init; } = true;
}
