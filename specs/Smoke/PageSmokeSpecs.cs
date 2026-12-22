using WebAppTest.Core.Pages;
using WebAppTest.Core.Screenplays.Abstractions;
using WebAppTest.Specs.Infrastructure;
using Xunit;

namespace WebAppTest.Specs.Smoke;

/// <summary>
/// Smoke: every page under Core/Pages opens and loads without errors, in both portals.
///
/// One theory row per page (read from <see cref="PageCatalog"/>), so a broken page fails only
/// its own row and the run carries on with the rest. Each row records a detailed result in the
/// smoke report (TestResults/reports/smoke-latest.md). Pages without [AppPage] appear as
/// skipped rows and as "not implemented" in the report.
///
/// Speed: xUnit runs test CLASSES in parallel but the rows of one class one after another, so
/// the pages are dealt round-robin over <see cref="ShardCount"/> identical classes, each with its
/// own browser. New pages/modules land in a shard automatically.
///
/// Run: dotnet test --filter-trait "Category=Smoke"   (one module: TestSettings__Smoke__Modules=okr)
/// </summary>
public abstract class PageSmokeSpecs(PlaywrightFixture fixture) : SpecBase(fixture)
{
    /// <summary>Number of shard classes below. Adding one = add a class + bump this.</summary>
    public const int ShardCount = 6;

    protected override string SmokeReportGroup => "دسترسی به سامانه";

    /// <summary>Theory rows for one shard, named "module / portal / title" in Test Explorer.</summary>
    protected static IEnumerable<TheoryDataRow<string>> PagesOfShard(int shard)
    {
        IReadOnlySet<string> only = Config.TestConfiguration.Settings.Smoke.ModuleFilter;
        return PageCatalog.All
            .Where((_, index) => index % ShardCount == shard)
            .Select(p => new TheoryDataRow<string>(p.Key)
            {
                TestDisplayName = $"Page loads: {p.DisplayName}",
                Skip = !p.IsImplemented ? "این صفحه هنوز [AppPage] (مسیر) ندارد."
                     : only.Count > 0 && !only.Contains(p.Module) ? "ماژول در Smoke:Modules انتخاب نشده."
                     : null
            });
    }

    protected async Task CheckPageAsync(string page)
    {
        PageEntry entry = PageCatalog.Get(page);
        RecordedOwnSmokeResult = true;
        ArtifactName = $"{entry.Module}-{entry.Portal}-{entry.PageType.Name}";

        // Given a logged-in user of the page's portal
        // (no dashboard round-trip: the token's expiry is checked up front, and a page that still
        // bounces to login gets one retry with a renewed session below)
        Actor actor;
        PageCheckResult result;
        try
        {
            actor = await LoggedInAsync(entry.Portal!.Value, verifyLanding: false);

            // When they open the page
            result = await CheckWithinBudgetAsync(actor, entry);
            if (result.LandedOnLogin)
            {
                actor = await RenewSessionAsync(actor);
                result = await CheckWithinBudgetAsync(actor, entry);
            }
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains(SessionCapacityMarker, StringComparison.Ordinal))
        {
            // The test user's session limit is full: an environment problem, the page wasn't checked.
            Record(new PageCheckResult(entry, CheckStatus.Skipped, null, [ex.Message], [], null, null));
            Assert.Skip(ex.Message);
            return;
        }
        catch (InvalidOperationException ex)
        {
            Record(new PageCheckResult(entry, CheckStatus.Failed, null,
                [$"ورود به سامانه ممکن نشد، صفحه بررسی نشد: {ex.Message}"], [], null, null));
            throw;
        }

        Record(result with { ArtifactDir = result.Status == CheckStatus.Failed ? SessionOf(actor).ArtifactDir : null });
        if (result.Status == CheckStatus.Skipped)
            Assert.Skip(result.Errors.FirstOrDefault() ?? "بررسی نشد.");

        // Then it loaded without errors (warnings are reported, not failed)
        Assert.True(result.Status != CheckStatus.Failed,
            $"{entry.DisplayName} ({entry.Route}) did not load cleanly:\n- " + string.Join("\n- ", result.Errors));
    }

    private static void Record(PageCheckResult result) => SmokeRunReport.Current?.Add(result);

    /// <summary>Text SpecBase puts in the login exception when the session limit is full.</summary>
    internal const string SessionCapacityMarker = "سقف نشست‌های فعال";

    protected override bool RecordVideo => Settings.Smoke.RecordVideo;

    /// <summary>
    /// Runs the page check with a hard time limit. A page that hangs the browser keeps its
    /// check running in the background; the test's context is closed at cleanup, which ends it.
    /// </summary>
    private async Task<PageCheckResult> CheckWithinBudgetAsync(Actor actor, PageEntry entry)
    {
        var budget = TimeSpan.FromSeconds(Settings.Smoke.PageBudgetSeconds);
        Task<PageCheckResult> check = PageHealthScreen.CheckAsync(actor, entry, SessionOf(actor));
        if (await Task.WhenAny(check, Task.Delay(budget)) == check)
            return await check;

        // Observe the abandoned task's eventual exception (context closed under it).
        _ = check.ContinueWith(t => _ = t.Exception, TaskContinuationOptions.OnlyOnFaulted);
        return new PageCheckResult(entry, CheckStatus.Failed, budget,
            [$"صفحه در {budget.TotalSeconds:0} ثانیه پاسخ نداد (مرورگر روی این صفحه گیر کرد)."], [], null, null);
    }
}

// ---- Shards: identical apart from which rows they take ------------------------------

[Smoke]
public sealed class PageSmokeShard1(PlaywrightFixture f) : PageSmokeSpecs(f)
{
    public static IEnumerable<TheoryDataRow<string>> Pages() => PagesOfShard(0);
    [Theory(SkipTestWithoutData = true), MemberData(nameof(Pages))] public Task Page_loads_without_errors(string page) => CheckPageAsync(page);
}

[Smoke]
public sealed class PageSmokeShard2(PlaywrightFixture f) : PageSmokeSpecs(f)
{
    public static IEnumerable<TheoryDataRow<string>> Pages() => PagesOfShard(1);
    [Theory(SkipTestWithoutData = true), MemberData(nameof(Pages))] public Task Page_loads_without_errors(string page) => CheckPageAsync(page);
}

[Smoke]
public sealed class PageSmokeShard3(PlaywrightFixture f) : PageSmokeSpecs(f)
{
    public static IEnumerable<TheoryDataRow<string>> Pages() => PagesOfShard(2);
    [Theory(SkipTestWithoutData = true), MemberData(nameof(Pages))] public Task Page_loads_without_errors(string page) => CheckPageAsync(page);
}

[Smoke]
public sealed class PageSmokeShard4(PlaywrightFixture f) : PageSmokeSpecs(f)
{
    public static IEnumerable<TheoryDataRow<string>> Pages() => PagesOfShard(3);
    [Theory(SkipTestWithoutData = true), MemberData(nameof(Pages))] public Task Page_loads_without_errors(string page) => CheckPageAsync(page);
}

[Smoke]
public sealed class PageSmokeShard5(PlaywrightFixture f) : PageSmokeSpecs(f)
{
    public static IEnumerable<TheoryDataRow<string>> Pages() => PagesOfShard(4);
    [Theory(SkipTestWithoutData = true), MemberData(nameof(Pages))] public Task Page_loads_without_errors(string page) => CheckPageAsync(page);
}

[Smoke]
public sealed class PageSmokeShard6(PlaywrightFixture f) : PageSmokeSpecs(f)
{
    public static IEnumerable<TheoryDataRow<string>> Pages() => PagesOfShard(5);
    [Theory(SkipTestWithoutData = true), MemberData(nameof(Pages))] public Task Page_loads_without_errors(string page) => CheckPageAsync(page);
}
