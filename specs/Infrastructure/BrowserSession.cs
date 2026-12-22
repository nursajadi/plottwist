using System.Collections.Concurrent;
using Microsoft.Playwright;
using WebAppTest.Config;

namespace WebAppTest.Specs.Infrastructure;

/// <summary>
/// One isolated browser context + page for one actor in one test, plus everything needed to
/// explain a failure afterwards. Infrastructure, like <see cref="PlaywrightFixture"/>: it is
/// allowed to talk to Playwright directly because it bootstraps the browser, it does not act
/// on the application.
///
/// Artifacts (per <see cref="ArtifactSettings"/>), written to the test's folder as
/// <c>{label}-*</c> so two actors in one test don't collide:
///   screenshot.png      full page at the moment the test ended
///   trace.zip           step-by-step DOM snapshots, screenshots, console and full network
///                       (open: pwsh bin/Debug/net9.0/playwright.ps1 show-trace &lt;file&gt;, or trace.playwright.dev)
///   video.webm          screen recording of the whole test
///   network.har         every request/response with headers + timings (dev tools → Network → import)
///   network-errors.log  HTTP >= 400 and failed requests, readable at a glance
///   console.log         browser console errors/warnings and uncaught page errors
/// </summary>
public sealed class BrowserSession
{
    private readonly TestSettings _settings;
    private readonly string _dir;
    private readonly string _label;
    private readonly string? _videoTempDir;
    private readonly string? _harPath;
    private readonly List<DiagnosticEvent> _events = [];
    private readonly object _eventsGate = new();
    private bool _finished;

    private BrowserSession(TestSettings settings, string dir, string label,
                           IBrowserContext context, IPage page, string? videoTempDir, string? harPath)
    {
        _settings = settings;
        _dir = dir;
        _label = label;
        Context = context;
        Page = page;
        _videoTempDir = videoTempDir;
        _harPath = harPath;
    }

    public IBrowserContext Context { get; }
    public IPage Page { get; }

    /// <summary>Prefix of this session's artifact files, e.g. "admin" or "client-2".</summary>
    public string Label => _label;

    /// <summary>The folder this session writes artifacts to (may not exist if nothing was kept).</summary>
    public string ArtifactDir => _dir;

    /// <summary>A position in the diagnostics stream; pass it to <see cref="DiagnosticsSince"/>.</summary>
    public int DiagnosticsMark
    {
        get { lock (_eventsGate) return _events.Count; }
    }

    /// <summary>Everything the browser reported since <paramref name="mark"/> (network, console, JS errors).</summary>
    public IReadOnlyList<DiagnosticEvent> DiagnosticsSince(int mark)
    {
        lock (_eventsGate) return _events.Skip(mark).ToList();
    }

    public static async Task<BrowserSession> StartAsync(
        IBrowser browser, TestSettings settings, string testDir, string label, string? storageStatePath, bool recordVideo = true)
    {
        ArtifactSettings a = settings.Artifacts;
        var options = new BrowserNewContextOptions { StorageStatePath = storageStatePath };

        // Video and HAR can only be requested when the context is created; whether they are
        // kept is decided at the end. They go to a temp folder so a passing test leaves nothing.
        string tempDir = Path.Combine(testDir, $".tmp-{label}");
        string? videoDir = null, harPath = null;
        if (recordVideo && a.Video != ArtifactMode.Off)
        {
            videoDir = Path.Combine(tempDir, "video");
            options.RecordVideoDir = videoDir;
        }
        if (a.Har != ArtifactMode.Off)
        {
            harPath = Path.Combine(tempDir, "network.har");
            options.RecordHarPath = harPath;
            // Bodies are in the trace already; omitting them keeps the HAR small enough to open.
            options.RecordHarContent = HarContentPolicy.Omit;
        }

        IBrowserContext context = await browser.NewContextAsync(options);
        context.SetDefaultTimeout(settings.Timeouts.DefaultElementTimeoutMs);
        context.SetDefaultNavigationTimeout(settings.Timeouts.NavigationTimeoutMs);

        if (a.Trace != ArtifactMode.Off)
        {
            await context.Tracing.StartAsync(new TracingStartOptions
            {
                Title = label,
                Screenshots = true,
                Snapshots = true
            });
        }

        IPage page = await context.NewPageAsync();
        var session = new BrowserSession(settings, testDir, label, context, page, videoDir, harPath);
        session.HookDiagnostics();
        return session;
    }

    /// <summary>Saves cookies + localStorage so later contexts start already logged in.</summary>
    public Task SaveStorageStateAsync(string path)
        => Context.StorageStateAsync(new BrowserContextStorageStateOptions { Path = path });

    /// <summary>
    /// Closes the context (always — this is what releases the browser window and memory) and
    /// keeps the artifacts the settings ask for. Never throws: a broken artifact must not mask
    /// the real test result. Returns the paths that were kept.
    /// </summary>
    public async Task<IReadOnlyList<string>> FinishAsync(bool failed)
    {
        if (_finished) return [];
        _finished = true;

        ArtifactSettings a = _settings.Artifacts;
        bool Keep(ArtifactMode m) => m == ArtifactMode.Always || (m == ArtifactMode.OnFailure && failed);
        var kept = new List<string>();

        if (Keep(a.Screenshot) || Keep(a.Trace) || Keep(a.Video) || Keep(a.Har) || failed)
            Directory.CreateDirectory(_dir);

        if (Keep(a.Screenshot) && !Page.IsClosed)
        {
            string path = FileFor("screenshot.png");
            await TryAsync(() => Page.ScreenshotAsync(new PageScreenshotOptions { Path = path, FullPage = true }),
                           () => kept.Add(path));
        }

        if (a.Trace != ArtifactMode.Off)
        {
            string? path = Keep(a.Trace) ? FileFor("trace.zip") : null;
            await TryAsync(() => Context.Tracing.StopAsync(new TracingStopOptions { Path = path }),
                           () => { if (path is not null) kept.Add(path); });
        }

        if (failed)
        {
            IReadOnlyList<DiagnosticEvent> all = DiagnosticsSince(0);
            WriteLog(all.Where(e => e.Kind is DiagnosticKind.HttpError or DiagnosticKind.RequestFailed),
                     "network-errors.log", kept);
            WriteLog(all.Where(e => e.Kind is DiagnosticKind.PageError or DiagnosticKind.ConsoleError
                                             or DiagnosticKind.ConsoleWarning),
                     "console.log", kept);
        }

        // Videos are only finalized when the context closes, so grab the handles first.
        IVideo?[] videos = Context.Pages.Select(p => p.Video).ToArray();
        await TryAsync(() => Context.CloseAsync());

        if (Keep(a.Video))
        {
            for (int i = 0; i < videos.Length; i++)
            {
                if (videos[i] is not { } video) continue;
                string path = FileFor(videos.Length == 1 ? "video.webm" : $"video-{i + 1}.webm");
                await TryAsync(() => video.SaveAsAsync(path), () => kept.Add(path));
            }
        }

        if (Keep(a.Har) && _harPath is not null && File.Exists(_harPath))
        {
            string path = FileFor("network.har");
            TryRun(() => File.Move(_harPath, path, overwrite: true), () => kept.Add(path));
        }

        TryRun(() =>
        {
            string tmp = Path.Combine(_dir, $".tmp-{_label}");
            if (Directory.Exists(tmp)) Directory.Delete(tmp, recursive: true);
            // A passing test leaves no empty folders behind (test → class → run), never above the root.
            string root = Path.TrimEndingDirectorySeparator(ArtifactLocations.Root(_settings));
            for (var dir = new DirectoryInfo(_dir);
                 dir is not null && dir.FullName.Length > root.Length && dir.Exists
                     && !dir.EnumerateFileSystemInfos().Any();
                 dir = dir.Parent)
                dir.Delete();
        });

        return kept;
    }

    private void HookDiagnostics()
    {
        Context.Response += (_, r) =>
        {
            if (r.Status >= 400)
                Record(new(DateTime.Now, DiagnosticKind.HttpError, r.StatusText, r.Request.Method, r.Url, r.Status));
        };
        Context.RequestFailed += (_, req) =>
            Record(new(DateTime.Now, DiagnosticKind.RequestFailed, req.Failure ?? "unknown", req.Method, req.Url));
        Context.Console += (_, msg) =>
        {
            if (msg.Type == "error")
                Record(new(DateTime.Now, DiagnosticKind.ConsoleError, msg.Text));
            else if (msg.Type == "warning")
                Record(new(DateTime.Now, DiagnosticKind.ConsoleWarning, msg.Text));
        };
        Context.WebError += (_, e) =>
            Record(new(DateTime.Now, DiagnosticKind.PageError, e.Error));
    }

    private void Record(DiagnosticEvent e)
    {
        lock (_eventsGate) _events.Add(e);
    }

    private void WriteLog(IEnumerable<DiagnosticEvent> events, string name, List<string> kept)
    {
        string[] lines = events.Select(e => e.ToString()).ToArray();
        if (lines.Length == 0) return;
        string path = FileFor(name);
        TryRun(() => File.WriteAllLines(path, lines), () => kept.Add(path));
    }

    private string FileFor(string name) => Path.Combine(_dir, $"{_label}-{name}");

    private static async Task TryAsync(Func<Task> action, Action? onSuccess = null)
    {
        try
        {
            await action();
            onSuccess?.Invoke();
        }
        catch (Exception ex) when (ex is PlaywrightException or IOException or TimeoutException
                                       or UnauthorizedAccessException or ObjectDisposedException)
        {
            // Swallowed on purpose: see FinishAsync.
        }
    }

    private static void TryRun(Action action, Action? onSuccess = null)
    {
        try
        {
            action();
            onSuccess?.Invoke();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
}
