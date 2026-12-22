using Microsoft.Playwright;
using WebAppTest.Config;
using WebAppTest.Core.Navigation;
using WebAppTest.Core.Screenplays.Abstractions;
using WebAppTest.Core.Screenplays.Actors;
using WebAppTest.Core.Screenplays.Tasks;
using WebAppTest.Specs.Smoke;
using Xunit;

namespace WebAppTest.Specs.Infrastructure;

/// <summary>
/// Base class for every spec. xUnit creates a new instance per test, so everything opened
/// here belongs to exactly one test and is closed in <see cref="DisposeAsync"/> — with
/// screenshots / trace / video / network kept when the test failed.
///
/// Two ways to get an actor:
///   <see cref="NewAdminAsync"/> / <see cref="NewClientAsync"/>
///       a clean, logged-OUT browser. Use for login specs.
///   <see cref="LoggedInAdminAsync"/> / <see cref="LoggedInClientAsync"/>
///       already logged in and on the dashboard, reusing a saved session (see
///       <see cref="AuthSessionStore"/>). Use for everything else.
/// </summary>
public abstract class SpecBase : IClassFixture<PlaywrightFixture>, IAsyncLifetime
{
    private readonly List<BrowserSession> _sessions = [];

    protected SpecBase(PlaywrightFixture fixture) => Fixture = fixture;

    protected PlaywrightFixture Fixture { get; }

    protected TestSettings Settings => Fixture.Settings;

    // ---- Logged-out actors (login specs) ------------------------------------

    protected async Task<AdminActor> NewAdminAsync()
        => (AdminActor)await NewActorAsync(PortalRole.Admin, storageState: null);

    protected async Task<ClientActor> NewClientAsync()
        => (ClientActor)await NewActorAsync(PortalRole.Client, storageState: null);

    // ---- Logged-in actors (everything else) ---------------------------------

    protected async Task<AdminActor> LoggedInAdminAsync()
        => (AdminActor)await LoggedInAsync(PortalRole.Admin);

    protected async Task<ClientActor> LoggedInClientAsync()
        => (ClientActor)await LoggedInAsync(PortalRole.Client);

    /// <summary>
    /// Logged-in actor for a portal chosen at runtime (e.g. by the page smoke test).
    /// <paramref name="verifyLanding"/> = false skips opening the dashboard to prove the session
    /// works (saves several seconds per test); the caller then owns detecting a login redirect,
    /// and can call <see cref="RenewSessionAsync"/> and retry.
    /// </summary>
    protected async Task<Actor> LoggedInAsync(PortalRole role, bool verifyLanding = true)
    {
        if (!Settings.Session.ReuseLogin)
        {
            Actor fresh = await NewActorAsync(role, storageState: null);
            await LogInAsync(fresh, role);
            return fresh;
        }

        Func<string, Task> loginAndSave = path => LoginAndSaveSessionAsync(role, path);
        AuthSessionStore.SavedSession saved = await AuthSessionStore.GetAsync(role, Settings, loginAndSave);
        _lastSession[role] = saved;
        if (!verifyLanding)
            return await NewActorAsync(role, saved.Path);

        for (int attempt = 1; ; attempt++)
        {
            Actor actor = await NewActorAsync(role, saved.Path);
            await actor.NavigatesToPortalAsync();

            PortalLanding landing = await PortalScreen.LandingFor(actor);
            if (landing == PortalLanding.Dashboard)
                return actor;

            if (attempt == 2)
                throw new InvalidOperationException(
                    $"A freshly saved {role} session still lands on '{landing}' instead of the dashboard " +
                    $"({actor.Page.Url}). Check the artifacts of this test.");

            // Saved session expired or was invalidated: throw this context away (it is not a
            // test failure) and log in again.
            await DiscardAsync(actor);
            saved = await AuthSessionStore.RefreshAsync(role, Settings, saved, loginAndSave);
            _lastSession[role] = saved;
        }
    }

    private readonly Dictionary<PortalRole, AuthSessionStore.SavedSession> _lastSession = [];

    /// <summary>
    /// The saved session this test used turned out to be dead (e.g. a page bounced to login):
    /// discard the actor's context without artifacts and return a fresh logged-in actor.
    /// </summary>
    protected async Task<Actor> RenewSessionAsync(Actor stale)
    {
        await DiscardAsync(stale);
        if (_lastSession.TryGetValue(stale.Portal, out AuthSessionStore.SavedSession used))
            _lastSession[stale.Portal] = await AuthSessionStore.RefreshAsync(
                stale.Portal, Settings, used, path => LoginAndSaveSessionAsync(stale.Portal, path));
        return await LoggedInAsync(stale.Portal, verifyLanding: true);
    }

    /// <summary>Logs in through the real form once, then saves the session to <paramref name="path"/>.</summary>
    private async Task LoginAndSaveSessionAsync(PortalRole role, string path)
    {
        BrowserSession session = await Fixture.StartSessionAsync($"login-{role.ToString().ToLowerInvariant()}", artifactName: ArtifactName, recordVideo: RecordVideo);
        bool ok = false;
        try
        {
            Actor actor = CreateActor(role, session.Page);
            await actor.NavigatesToPortalAsync();
            await LogInAsync(actor, role);
            await session.SaveStorageStateAsync(path);
            ok = true;
        }
        finally
        {
            // Keep artifacts of a failed login: that is exactly what you need to see.
            await ReportAsync(await session.FinishAsync(failed: !ok));
        }
    }

    private static async Task LogInAsync(Actor actor, PortalRole role)
    {
        await actor.AttemptsToAsync(LoginTask.WithValidCredentials(actor));

        // One wait on both outcomes: the dashboard, or the "too many active sessions" page.
        string landed;
        try
        {
            landed = await actor.AsksForAsync(
                Core.Screenplays.Interactions.WaitForUrl.Containing(AppRoutes.Dashboard, AppRoutes.SessionsCapacityFull));
        }
        catch (TimeoutException)
        {
            landed = string.Empty;
        }
        if (landed == AppRoutes.Dashboard)
            return;
        if (landed == AppRoutes.SessionsCapacityFull)
            throw new InvalidOperationException(PageHealthScreen.SessionCapacityMessage(actor));

        string reason = await LoginScreen.CaptchaIsCurrentlyVisibleFor(actor)
            ? "The server is asking for a captcha: too many failed logins from this machine recently " +
              "(HTTP 423). Wait for the lockout to expire, or ask the dev team to disable the captcha for the test environment."
            : "The dashboard was not reached; see the login-* artifacts of this test.";
        throw new InvalidOperationException($"Could not log in as {role} ({actor.Credentials.Username}). {reason}");
    }

    // ---- Session plumbing ---------------------------------------------------

    private async Task<Actor> NewActorAsync(PortalRole role, string? storageState)
    {
        string label = role.ToString().ToLowerInvariant();
        int sameRole = _sessions.Count(s => s.Label == label || s.Label.StartsWith(label + "-", StringComparison.Ordinal));
        BrowserSession session = await Fixture.StartSessionAsync(
            sameRole == 0 ? label : $"{label}-{sameRole + 1}", storageState, ArtifactName, RecordVideo);
        _sessions.Add(session);
        return CreateActor(role, session.Page);
    }

    private Actor CreateActor(PortalRole role, IPage page) => role switch
    {
        PortalRole.Admin => new AdminActor(page, Settings),
        PortalRole.Client => new ClientActor(page, Settings),
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, null)
    };

    private async Task DiscardAsync(Actor actor)
    {
        BrowserSession? session = _sessions.FirstOrDefault(s => s.Page == actor.Page);
        if (session is null) return;
        _sessions.Remove(session);
        await session.FinishAsync(failed: false);
    }

    /// <summary>The browser session behind an actor (diagnostics, artifact folder).</summary>
    protected BrowserSession SessionOf(Actor actor)
        => _sessions.FirstOrDefault(s => s.Page == actor.Page)
           ?? throw new InvalidOperationException("This actor was not created by this spec.");

    // ---- Smoke report integration -------------------------------------------

    /// <summary>Group name for this class's [Smoke] tests in the smoke report.</summary>
    protected virtual string SmokeReportGroup => GetType().Name;

    /// <summary>
    /// Set by a test that records a richer result itself (the page smoke test), so the generic
    /// "test passed/failed" line isn't added on top.
    /// </summary>
    protected bool RecordedOwnSmokeResult { get; set; }

    /// <summary>Optional short folder name for this test's artifacts (default: method + arguments).</summary>
    protected string? ArtifactName { get; set; }

    /// <summary>Whether this spec's browser sessions record video (still subject to Artifacts:Video).</summary>
    protected virtual bool RecordVideo => true;

    private readonly System.Diagnostics.Stopwatch _clock = new();

    public ValueTask InitializeAsync()
    {
        _clock.Start();
        return ValueTask.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        // Only known once the test body has finished — which is exactly now.
        TestResultState? state = TestContext.Current.TestState;
        bool failed = state?.Result == TestResult.Failed;

        foreach (BrowserSession session in _sessions)
            await ReportAsync(await session.FinishAsync(failed));
        _sessions.Clear();

        RecordGeneralSmokeResult(state);
        GC.SuppressFinalize(this);
    }

    /// <summary>Every [Smoke] test lands in the smoke report automatically.</summary>
    private void RecordGeneralSmokeResult(TestResultState? state)
    {
        ITestContext ctx = TestContext.Current;
        if (RecordedOwnSmokeResult || state is null || SmokeRunReport.Current is not { } report)
            return;
        bool isSmoke = ctx.TestCase?.Traits.TryGetValue(TestCategories.Key, out var values) == true
                       && values.Contains(TestCategories.Smoke);
        if (!isSmoke)
            return;

        CheckStatus status = state.Result switch
        {
            TestResult.Passed => CheckStatus.Passed,
            TestResult.Failed => CheckStatus.Failed,
            _ => CheckStatus.Skipped
        };
        string name = (ctx.TestMethod?.MethodName ?? "?").Replace('_', ' ');
        string? error = state.ExceptionMessages?.FirstOrDefault()?.Split('\n', 2)[0].Trim();
        report.Add(new GeneralCheckResult(SmokeReportGroup, name, status, _clock.Elapsed, error));
    }

    /// <summary>Prints kept artifact paths into the failing test's output.</summary>
    private static Task ReportAsync(IReadOnlyList<string> paths)
    {
        if (paths.Count == 0) return Task.CompletedTask;
        ITestOutputHelper? output = TestContext.Current.TestOutputHelper;
        try
        {
            output?.WriteLine("Artifacts:");
            foreach (string p in paths)
                output?.WriteLine("  " + p);
        }
        catch (InvalidOperationException)
        {
            // Output can be closed already during cleanup; the files are on disk regardless.
        }
        return Task.CompletedTask;
    }
}
