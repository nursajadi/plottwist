using System.Collections.Concurrent;
using WebAppTest.Config;
using WebAppTest.Specs.Smoke;
using Xunit;

[assembly: AssemblyFixture(typeof(SmokeRunReport))]

namespace WebAppTest.Specs.Smoke;

/// <summary>
/// Collects smoke results from every test in the run and writes the report once, when the
/// whole test assembly has finished (xUnit v3 assembly fixture). Thread-safe: test classes run
/// in parallel.
///
/// Nothing is written if no smoke test ran, so a plain login-spec run leaves no report behind.
/// </summary>
public sealed class SmokeRunReport : IAsyncDisposable
{
    private static SmokeRunReport? _current;
    private readonly ConcurrentQueue<PageCheckResult> _pages = new();
    private readonly ConcurrentQueue<GeneralCheckResult> _general = new();
    private int _sequence;

    public SmokeRunReport()
    {
        StartedAt = DateTime.Now;
        _current = this;
    }

    /// <summary>The run's collector. Null only outside a test run.</summary>
    public static SmokeRunReport? Current => _current;

    public DateTime StartedAt { get; }

    /// <summary>Application version as shown on the login page, if a smoke test read it.</summary>
    public string? AppVersion { get; set; }

    public IReadOnlyCollection<PageCheckResult> Pages => _pages;

    public IReadOnlyCollection<GeneralCheckResult> General => _general;

    public void Add(PageCheckResult result)
        => _pages.Enqueue(result with { Sequence = Interlocked.Increment(ref _sequence) });

    public void Add(GeneralCheckResult result)
        => _general.Enqueue(result with { Sequence = Interlocked.Increment(ref _sequence) });

    public ValueTask DisposeAsync()
    {
        if (!_pages.IsEmpty || !_general.IsEmpty)
            SmokeReportWriter.Write(this, TestConfiguration.Settings, finishedAt: DateTime.Now);
        return ValueTask.CompletedTask;
    }
}
