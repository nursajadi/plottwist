using System.Text;
using System.Text.RegularExpressions;
using WebAppTest.Config;
using Xunit;

namespace WebAppTest.Specs.Infrastructure;

/// <summary>
/// Where run output goes:
/// <code>
/// {OutputDir}/
///   .auth/{role}.json                     saved login sessions (git-ignored, contain tokens)
///   {yyyyMMdd-HHmmss}/{Class}/{Test}/     one folder per test, only created when something is kept
/// </code>
/// Relative <c>OutputDir</c> resolves against the project folder (not bin/), so artifacts are
/// easy to find next to the sources.
/// </summary>
public static partial class ArtifactLocations
{
    private static readonly object _gate = new();
    private static string? _runDir;

    public static string Root(TestSettings settings)
    {
        string dir = settings.Artifacts.OutputDir;
        return Path.IsPathRooted(dir) ? dir : Path.GetFullPath(Path.Combine(ProjectDir(), dir));
    }

    public static string AuthDir(TestSettings settings) => Path.Combine(Root(settings), ".auth");

    /// <summary>Where run reports (e.g. the smoke report) are written.</summary>
    public static string ReportDir(TestSettings settings)
    {
        string dir = settings.Artifacts.ReportDir;
        return Path.IsPathRooted(dir) ? dir : Path.GetFullPath(Path.Combine(ProjectDir(), dir));
    }

    /// <summary>One timestamped folder per test-run process; old runs beyond KeepRuns are pruned.</summary>
    public static string RunDir(TestSettings settings)
    {
        lock (_gate)
        {
            if (_runDir is not null) return _runDir;

            string root = Root(settings);
            _runDir = Path.Combine(root, DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            PruneOldRuns(root, settings.Artifacts.KeepRuns);
            return _runDir;
        }
    }

    /// <summary>
    /// Folder for the currently running test (path only; created lazily by the writer).
    /// <paramref name="name"/> replaces the method+arguments part, for theory rows whose display
    /// names are long (keeps paths short and ASCII; Windows tooling chokes on long paths).
    /// </summary>
    public static string ForCurrentTest(TestSettings settings, string? name = null)
    {
        ITestContext ctx = TestContext.Current;
        string cls = ctx.TestClass?.TestClassSimpleName ?? "UnknownClass";
        if (name is not null)
            return Path.Combine(RunDir(settings), Sanitize(cls), Sanitize(name));

        string method = ctx.TestMethod?.MethodName ?? "UnknownTest";

        // Theory rows share a method name; keep their arguments so rows don't overwrite each other.
        string display = ctx.Test?.TestDisplayName ?? string.Empty;
        int paren = display.IndexOf('(');
        string args = paren >= 0 ? display[paren..] : string.Empty;

        return Path.Combine(RunDir(settings), Sanitize(cls), Sanitize(method + args));
    }

    private static string Sanitize(string name)
    {
        var sb = new StringBuilder(name.Length);
        char[] invalid = Path.GetInvalidFileNameChars();
        foreach (char c in name)
            sb.Append(invalid.Contains(c) || char.IsWhiteSpace(c) ? '_' : c);
        string s = Underscores().Replace(sb.ToString(), "_").Trim('_', '.');
        return s.Length <= 100 ? s : s[..100];
    }

    private static void PruneOldRuns(string root, int keep)
    {
        if (keep <= 0 || !Directory.Exists(root)) return;
        try
        {
            // Run folders are timestamp-named, so ordinal order is chronological.
            var runs = Directory.GetDirectories(root)
                .Where(d => RunFolder().IsMatch(Path.GetFileName(d)))
                .OrderByDescending(d => Path.GetFileName(d), StringComparer.Ordinal)
                .Skip(keep - 1); // -1: the run starting now counts toward the limit.
            foreach (string old in runs)
                Directory.Delete(old, recursive: true);
        }
        catch (IOException) { /* a viewer may hold a file open; pruning is best-effort */ }
        catch (UnauthorizedAccessException) { }
    }

    private static string ProjectDir()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (dir.EnumerateFiles("*.csproj").Any())
                return dir.FullName;
        return AppContext.BaseDirectory;
    }

    [GeneratedRegex("_+")]
    private static partial Regex Underscores();

    [GeneratedRegex(@"^\d{8}-\d{6}$")]
    private static partial Regex RunFolder();
}
