using System.Diagnostics;
using WebAppTest.Core.Navigation;
using WebAppTest.Core.Pages;
using WebAppTest.Core.Screenplays.Abstractions;
using WebAppTest.Core.Screenplays.Interactions;
using WebAppTest.Specs.Infrastructure;

namespace WebAppTest.Specs.Smoke;

/// <summary>
/// "Did this page open and load cleanly?" — the per-page smoke check. A read-model like every
/// Screen: it acts only through Interactions, and reads browser diagnostics (network, console,
/// JS errors) from the test's <see cref="BrowserSession"/>.
///
/// A page FAILS when any of these happen:
///   • navigation throws or times out
///   • it ends on the login page (session/permission) or on a different route (redirected away)
///   • a loading spinner is still spinning after the element timeout
///   • its own ready indicator (<see cref="IHasReadyIndicator"/>) never appears
///   • the embedded legacy system (/old-admin iframe) stays on its own login page
///   • an error notification is on screen AND the server answered 5xx
///   • any HTTP 5xx, a request that got no response, or an uncaught JavaScript error
/// It PASSES WITH WARNINGS on HTTP 4xx, console errors, a network that never went idle, or an
/// error notification without a server failure (a business refusal tied to the test user's data).
/// </summary>
public static class PageHealthScreen
{
    public static async Task<PageCheckResult> CheckAsync(Actor actor, PageEntry page, BrowserSession session)
    {
        string route = page.Route
            ?? throw new ArgumentException($"{page.DisplayName} has no route.", nameof(page));
        var errors = new List<string>();
        var warnings = new List<string>();
        var shell = new AppShell(actor.Page);
        int mark = session.DiagnosticsMark;
        var clock = Stopwatch.StartNew();

        // 1) Open the page.
        try
        {
            await actor.NavigatesToAsync(route);
        }
        catch (TimeoutException)
        {
            errors.Add($"صفحه در {actor.Settings.Timeouts.NavigationTimeoutMs / 1000} ثانیه باز نشد (navigation timeout).");
            return await FinishAsync(actor, page, session, mark, clock, errors, warnings);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            errors.Add($"خطا در باز کردن صفحه: {FirstLine(ex.Message)}");
            return await FinishAsync(actor, page, session, mark, clock, errors, warnings);
        }

        // 2) Let it load: network settles, spinners stop, the page's own content shows.
        if (!await actor.AsksForAsync(WaitForNetworkIdle.Now()))
            warnings.Add($"ترافیک شبکه در {Seconds(actor)} ثانیه آرام نشد (درخواست‌های پشت‌سرهم یا کند).");

        // Legacy (/old-admin) content in an iframe that never got signed in shows a spinner forever;
        // name that cause directly instead of waiting out the spinner and blaming "slow loading".
        IReadOnlyList<string> frames = await actor.AsksForAsync(FrameUrls.AfterLeaving(AppRoutes.LegacySsoStep));
        string? stuck = frames.FirstOrDefault(u => Contains(PathOf(u), AppRoutes.LegacyLogin)
                                                   && !Contains(u, AppRoutes.LegacySsoStep));
        if (stuck is not null)
            errors.Add("بخش قدیمی صفحه (old-admin داخل iframe) وارد سامانه نشد و روی صفحه‌ی ورودِ سامانه‌ی قدیم ماند " +
                       $"(«برای ورود، از سامانه ادمین اقدام فرمایید»): {PathOf(stuck)}");
        else if (!await actor.AsksForAsync(WaitUntilGone.Of(shell.LoadingSpinner)))
            errors.Add($"لودینگ صفحه بعد از {Seconds(actor)} ثانیه هنوز تمام نشده بود.");

        if (Activator.CreateInstance(page.PageType, actor.Page) is IHasReadyIndicator ready
            && !await Screen.AppearsAsync(actor, WaitForElement.ToBeVisible(ready.ReadyIndicator)))
            errors.Add("محتوای اصلی صفحه (ReadyIndicator) نمایش داده نشد.");

        clock.Stop();
        return await FinishAsync(actor, page, session, mark, clock, errors, warnings);
    }

    private static async Task<PageCheckResult> FinishAsync(
        Actor actor, PageEntry page, BrowserSession session, int mark, Stopwatch clock,
        List<string> errors, List<string> warnings)
    {
        clock.Stop();
        var shell = new AppShell(actor.Page);

        // 3) Where did we end up?
        string finalUrl = await actor.AsksForAsync(CurrentUrl.OfPage());
        string path = PathOf(finalUrl);
        bool onLogin = Contains(path, AppRoutes.Login) && !Contains(page.Route, AppRoutes.Login);
        if (Contains(path, AppRoutes.SessionsCapacityFull))
            return new PageCheckResult(page, CheckStatus.Skipped, clock.Elapsed,
                [SessionCapacityMessage(actor)], [], path, ArtifactDir: null);
        if (onLogin)
            errors.Add("به صفحه‌ی ورود برگشت داده شد (سشن نامعتبر است یا کاربر به این صفحه دسترسی ندارد).");
        else if (errors.Count == 0 && !Contains(path, page.Route!))
            errors.Add($"به آدرس دیگری هدایت شد: {path} (مسیر صفحه اشتباه است یا دسترسی ندارد).");

        // 4) What did the browser report while the page loaded?
        IReadOnlyList<DiagnosticEvent> events = session.DiagnosticsSince(mark);
        Classify(events, actor, errors, warnings);

        // 5) Is the app showing an error? With a server failure behind it, that's a broken page.
        // Without one, the server deliberately refused (observed: "no position in the current
        // period's chart", "budget not active", "manager has no subordinates") — the page works,
        // the test user's data/role doesn't fit; report it, don't fail the page for it.
        var toast = shell.ErrorNotification.First;
        if (await actor.AsksForAsync(IsVisible.Of(toast)))
        {
            string text = await SafeTextAsync(actor, toast);
            bool serverFailed = events.Any(e => e.Kind == DiagnosticKind.HttpError && e.Status >= 500);
            if (serverFailed)
                errors.Add($"پیام خطا روی صفحه: «{text}»");
            else
                warnings.Add($"پیام سامانه (بدون خطای سرور؛ وابسته به داده یا سمتِ کاربر تست): «{text}»");
        }

        CheckStatus status = errors.Count > 0 ? CheckStatus.Failed
            : warnings.Count > 0 ? CheckStatus.PassedWithWarnings
            : CheckStatus.Passed;

        return new PageCheckResult(page, status, clock.Elapsed, Dedupe(errors), Dedupe(warnings),
                                   path, ArtifactDir: null) { LandedOnLogin = onLogin };
    }

    private static void Classify(IReadOnlyList<DiagnosticEvent> events, Actor actor,
                                 List<string> errors, List<string> warnings)
    {
        string origin = new Uri(actor.Settings.BaseUrl).GetLeftPart(UriPartial.Authority);
        foreach (DiagnosticEvent e in events)
        {
            switch (e.Kind)
            {
                case DiagnosticKind.HttpError when e.Status >= 500:
                    errors.Add($"HTTP {e.Status} — {e.Method} {Short(e.Url, origin)}");
                    break;
                case DiagnosticKind.HttpError:
                    warnings.Add($"HTTP {e.Status} — {e.Method} {Short(e.Url, origin)}");
                    break;
                // ERR_ABORTED = the browser cancelled the request itself (e.g. navigated on); not a fault.
                case DiagnosticKind.RequestFailed when !e.Message.Contains("ERR_ABORTED", StringComparison.Ordinal):
                    errors.Add($"درخواست بی‌پاسخ ماند — {e.Method} {Short(e.Url, origin)} ({e.Message})");
                    break;
                case DiagnosticKind.PageError:
                    errors.Add($"خطای JavaScript: {Clean(e.Message)}");
                    break;
                // The browser's own "Failed to load resource: 4xx/5xx" lines duplicate the HTTP entries above.
                case DiagnosticKind.ConsoleError when !e.Message.StartsWith("Failed to load resource", StringComparison.Ordinal):
                    warnings.Add($"خطای console: {Clean(e.Message)}");
                    break;
            }
        }
    }

    /// <summary>Identical lines collapse into one with a count, so a retry storm doesn't flood the report.</summary>
    private static IReadOnlyList<string> Dedupe(List<string> lines)
        => lines.GroupBy(l => l)
                .Select(g => g.Count() == 1 ? g.Key : $"{g.Key} (×{g.Count()})")
                .ToList();

    private static async Task<string> SafeTextAsync(Actor actor, Microsoft.Playwright.ILocator toast)
    {
        try
        {
            // Title ("خطا") and description are separate lines; keep both, on one line.
            string text = await actor.AsksForAsync(GetText.Of(toast));
            return Truncate(System.Text.RegularExpressions.Regex.Replace(text, @"\s*\n\s*", " — ").Trim(' ', '—'), 200);
        }
        catch (TimeoutException)
        {
            return "(متن پیام قابل خواندن نبود — قبل از خواندن بسته شد)";
        }
    }

    /// <summary>Explains the "too many active sessions" redirect as a test-environment problem.</summary>
    public static string SessionCapacityMessage(Actor actor)
        => $"بررسی نشد: سقف نشست‌های فعالِ کاربر تست «{actor.Credentials.Username}» پر شده و سامانه به صفحه‌ی " +
           "«نشست‌های جاری» هدایت کرد. مشکل محیط تست است نه این صفحه؛ نشست‌های قدیمی (معمولاً HeadlessChrome " +
           "از اجراهای قبلی تست) را از همان صفحه حذف کنید.";

    private static string PathOf(string url)
        => Uri.TryCreate(url, UriKind.Absolute, out Uri? u) ? u.PathAndQuery : url;

    private static string Short(string? url, string origin)
        => Truncate((url ?? string.Empty).Replace(origin, string.Empty, StringComparison.OrdinalIgnoreCase), 160);

    private static bool Contains(string? haystack, string needle)
        => haystack?.Contains(needle.TrimEnd('/'), StringComparison.OrdinalIgnoreCase) == true;

    private static int Seconds(Actor actor) => actor.Settings.Timeouts.DefaultElementTimeoutMs / 1000;

    private static string FirstLine(string s)
        => s.Split('\n', 2)[0].Trim();

    private static string Truncate(string s, int max) => s.Length <= max ? s : s[..max] + "…";

    /// <summary>
    /// One readable line per console message: first line only, no terminal colour codes
    /// (the app logs "\e[31m[ERROR]...\e[0m"), no leading "[2026-...Z]" timestamp — so the same
    /// problem on two pages produces the same text and can be grouped in the report.
    /// </summary>
    private static string Clean(string message)
    {
        string line = FirstLine(message);
        line = System.Text.RegularExpressions.Regex.Replace(line, @"\x1B\[[0-9;]*m|\[[0-9;]*m", string.Empty);
        line = System.Text.RegularExpressions.Regex.Replace(line, @"^\[\d{4}-\d\d-\d\dT[\d:.]+Z\]\s*", string.Empty);
        return Truncate(line.Trim(), 200);
    }

}
