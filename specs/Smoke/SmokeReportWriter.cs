using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using WebAppTest.Config;
using WebAppTest.Core.Pages;
using WebAppTest.Specs.Infrastructure;

namespace WebAppTest.Specs.Smoke;

/// <summary>
/// Writes the smoke report in two forms, under <c>Artifacts:ReportDir</c>:
///   smoke-{yyyyMMdd-HHmmss}.md   human-readable (Persian), pasteable into release notes
///   smoke-{yyyyMMdd-HHmmss}.json the same data for tooling / dashboards
///   smoke-latest.md / .json      copies of the newest, at a fixed path
/// </summary>
public static class SmokeReportWriter
{
    public static void Write(SmokeRunReport run, TestSettings settings, DateTime finishedAt)
    {
        string dir = ArtifactLocations.ReportDir(settings);
        Directory.CreateDirectory(dir);
        string stamp = run.StartedAt.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);

        var model = Build(run, settings, finishedAt);
        string md = ToMarkdown(model);
        string json = JsonSerializer.Serialize(model, JsonOptions);

        File.WriteAllText(Path.Combine(dir, $"smoke-{stamp}.md"), md, Encoding.UTF8);
        File.WriteAllText(Path.Combine(dir, $"smoke-{stamp}.json"), json, Encoding.UTF8);
        File.WriteAllText(Path.Combine(dir, "smoke-latest.md"), md, Encoding.UTF8);
        File.WriteAllText(Path.Combine(dir, "smoke-latest.json"), json, Encoding.UTF8);
    }

    // ---- Model (also the JSON shape) -----------------------------------------

    private sealed record ReportModel(
        bool Passed,
        string Environment,
        string Scope,
        string? AppVersion,
        string Browser,
        DateTime StartedAt,
        DateTime FinishedAt,
        Totals Totals,
        IReadOnlyList<GeneralCheckResult> GeneralChecks,
        IReadOnlyList<GlobalIssue> GlobalIssues,
        IReadOnlyList<FrequentIssue> FrequentIssues,
        IReadOnlyList<PageRow> Pages,
        IReadOnlyList<PendingPage> NotImplemented);

    private sealed record Totals(
        int PagesChecked, int PagesPassed, int PagesWithWarnings, int PagesFailed, int PagesSkipped,
        int PagesNotImplemented, int GeneralPassed, int GeneralFailed);

    private sealed record PageRow(
        int Sequence, string Module, string Portal, string Title, string Route, CheckStatus Status,
        double? LoadSeconds, string? FinalPath, IReadOnlyList<string> Errors, IReadOnlyList<string> Warnings,
        string? ArtifactDir);

    private sealed record PendingPage(string Module, string Portal, string Title, string Class);

    private sealed record GlobalIssue(string Portal, string Text, int Pages, int OfPages);

    private sealed record FrequentIssue(string Kind, string Text, int Pages, IReadOnlyList<string> Examples);

    private static ReportModel Build(SmokeRunReport run, TestSettings s, DateTime finishedAt)
    {
        // A warning that shows up on most pages of a portal is a property of the app shell, not of
        // each page: report it once under "app-wide issues" and don't let it turn every page yellow.
        var global = run.Pages
            .Where(p => p.Page.Portal is not null)
            .GroupBy(p => p.Page.PortalDisplayName)
            .SelectMany(portal =>
            {
                int n = portal.Count();
                int threshold = Math.Max(3, (int)Math.Ceiling(n * GlobalShare));
                return n < 5 ? [] : portal
                    .SelectMany(p => p.Warnings.Select(Base).Distinct())
                    .GroupBy(w => w)
                    .Where(g => g.Count() >= threshold)
                    .Select(g => new GlobalIssue(portal.Key, g.Key, g.Count(), n));
            })
            .ToList();
        bool IsGlobal(PageCheckResult p, string w)
            => global.Any(g => g.Portal == p.Page.PortalDisplayName && g.Text == Base(w));

        var pages = run.Pages
            .OrderBy(p => p.Page.Module, StringComparer.OrdinalIgnoreCase)
            .ThenBy(p => p.Page.Portal)
            .ThenBy(p => p.Sequence)
            .Select(p =>
            {
                var warnings = p.Warnings.Where(w => !IsGlobal(p, w)).ToList();
                CheckStatus status = p.Status is CheckStatus.Failed or CheckStatus.Skipped ? p.Status
                    : warnings.Count > 0 ? CheckStatus.PassedWithWarnings : CheckStatus.Passed;
                return new PageRow(
                    p.Sequence, p.Page.ModuleDisplayName, p.Page.PortalDisplayName, p.Page.Title,
                    p.Page.Route ?? "", status, p.LoadTime?.TotalSeconds is double d ? Math.Round(d, 1) : null,
                    p.FinalPath, p.Errors, warnings, p.ArtifactDir);
            })
            .ToList();

        // The same error on many pages usually has one cause: list it once with how often it occurred.
        var frequent = pages
            .SelectMany(p => p.Errors.Select(e => (Kind: p.Status == CheckStatus.Skipped ? "⏭️ بررسی نشد" : "❌ خطا", Text: Base(e), Page: p))
                .Concat(p.Warnings.Select(w => (Kind: "⚠️ هشدار", Text: Base(w), Page: p))))
            .GroupBy(x => (x.Kind, x.Text))
            .Select(g => new FrequentIssue(g.Key.Kind, g.Key.Text, g.Select(x => x.Page.Sequence).Distinct().Count(),
                g.Select(x => $"{x.Page.Portal} / {x.Page.Title}").Distinct().Take(3).ToList()))
            .Where(f => f.Pages >= 2)
            .OrderByDescending(f => f.Kind == "❌ خطا").ThenByDescending(f => f.Pages)
            .Take(20)
            .ToList();

        var general = run.General.OrderBy(g => g.Sequence).ToList();
        IReadOnlySet<string> only = s.Smoke.ModuleFilter;
        var pending = PageCatalog.NotImplemented
            .Where(p => only.Count == 0 || only.Contains(p.Module))
            .Select(p => new PendingPage(p.ModuleDisplayName, p.PortalDisplayName, p.Title, p.PageType.Name))
            .ToList();

        var totals = new Totals(
            pages.Count,
            pages.Count(p => p.Status == CheckStatus.Passed),
            pages.Count(p => p.Status == CheckStatus.PassedWithWarnings),
            pages.Count(p => p.Status == CheckStatus.Failed),
            pages.Count(p => p.Status == CheckStatus.Skipped),
            pending.Count,
            general.Count(g => g.Status is CheckStatus.Passed or CheckStatus.PassedWithWarnings),
            general.Count(g => g.Status == CheckStatus.Failed));

        bool passed = totals.PagesFailed == 0 && totals.GeneralFailed == 0;
        string browser = $"{s.Browser.Channel}{(s.Browser.Headless ? " (headless)" : "")}";
        string scope = only.Count == 0 ? "همه‌ی ماژول‌ها" : string.Join("، ", only.Select(Modules.DisplayName));
        return new ReportModel(passed, s.BaseUrl, scope, run.AppVersion, browser, run.StartedAt, finishedAt,
                               totals, general, global, frequent, pages, pending);
    }

    /// <summary>Share of a portal's pages a warning must appear on to count as app-wide.</summary>
    private const double GlobalShare = 0.4;

    /// <summary>
    /// Message reduced to its cause, for grouping: no "(×3)" repeat counter, and no trailing
    /// page-specific legacy URL (": /old-admin/login?returnUrl=...") — otherwise one root cause
    /// on 80 pages would look like 80 different problems.
    /// </summary>
    private static string Base(string message)
    {
        string s = System.Text.RegularExpressions.Regex.Replace(message, @" \(×\d+\)$", string.Empty);
        return System.Text.RegularExpressions.Regex.Replace(s, @":\s*/old-[^\s]*$", string.Empty);
    }

    // ---- Markdown --------------------------------------------------------------

    private static string ToMarkdown(ReportModel m)
    {
        var sb = new StringBuilder();
        Totals t = m.Totals;
        int failedTotal = t.PagesFailed + t.GeneralFailed;

        sb.AppendLine("# گزارش تست Smoke — سامانه‌ی هدف");
        sb.AppendLine();
        sb.AppendLine("| | |");
        sb.AppendLine("|---|---|");
        string verdict = !m.Passed ? $"❌ ناموفق — {failedTotal} مورد خطا"
            : t.PagesChecked == 0 ? "⚠️ ناقص — هیچ صفحه‌ای بررسی نشد"
            : t.PagesWithWarnings > 0 ? $"✅ موفق — {t.PagesWithWarnings} صفحه با هشدار"
            : "✅ موفق — هیچ خطایی دیده نشد";
        int knownPages = t.PagesChecked + t.PagesNotImplemented;
        sb.AppendLine($"| **نتیجه‌ی کلی** | {verdict} |");
        sb.AppendLine($"| پوشش صفحات | {t.PagesChecked} از {knownPages} صفحه‌ی شناخته‌شده" +
                      $"{(knownPages > 0 ? $" ({100 * t.PagesChecked / knownPages}٪)" : "")} |");
        sb.AppendLine($"| محیط | {m.Environment} |");
        sb.AppendLine($"| دامنه‌ی اجرا | {m.Scope} |");
        sb.AppendLine($"| نسخه‌ی سامانه | {m.AppVersion ?? "خوانده نشد"} |");
        sb.AppendLine($"| زمان اجرا | {Persian(m.StartedAt)} ({m.StartedAt:yyyy-MM-dd HH:mm}) |");
        sb.AppendLine($"| مدت اجرا | {Duration(m.FinishedAt - m.StartedAt)} |");
        sb.AppendLine($"| مرورگر | {m.Browser} |");
        sb.AppendLine();

        sb.AppendLine("## خلاصه");
        sb.AppendLine();
        sb.AppendLine("| شرح | تعداد |");
        sb.AppendLine("|---|---|");
        sb.AppendLine($"| صفحات بررسی‌شده | {t.PagesChecked} |");
        sb.AppendLine($"| ✅ صفحات موفق | {t.PagesPassed} |");
        sb.AppendLine($"| ⚠️ صفحات موفق با هشدار | {t.PagesWithWarnings} |");
        sb.AppendLine($"| ❌ صفحات ناموفق | {t.PagesFailed} |");
        if (t.PagesSkipped > 0)
            sb.AppendLine($"| ⏭️ بررسی‌نشده به‌دلیل مشکل محیط تست | {t.PagesSkipped} |");
        sb.AppendLine($"| ⏳ صفحات هنوز پیاده‌سازی‌نشده در تست | {t.PagesNotImplemented} |");
        if (m.GeneralChecks.Count > 0)
            sb.AppendLine($"| چک‌های عمومی (ورود و …) | {t.GeneralPassed} موفق از {m.GeneralChecks.Count} |");
        sb.AppendLine();

        if (m.GlobalIssues.Count > 0)
        {
            sb.AppendLine("## 🌐 مشکلات سراسری");
            sb.AppendLine();
            sb.AppendLine($"این هشدارها روی بیشتر صفحات یک پرتال (حداقل {GlobalShare:P0}) تکرار شدند، پس مربوط به پوسته‌ی " +
                          "مشترک برنامه‌اند نه صفحه‌ای خاص. یک‌بار اینجا آمده‌اند و وضعیت صفحات را زرد نکرده‌اند:");
            sb.AppendLine();
            sb.AppendLine("| پرتال | پیام | تعداد صفحات |");
            sb.AppendLine("|---|---|---|");
            foreach (GlobalIssue g in m.GlobalIssues.OrderBy(g => g.Portal).ThenByDescending(g => g.Pages))
                sb.AppendLine($"| {g.Portal} | {Cell(g.Text)} | {g.Pages} از {g.OfPages} |");
            sb.AppendLine();
        }

        if (m.FrequentIssues.Count > 0)
        {
            sb.AppendLine("## 🔁 خطاها و هشدارهای پرتکرار");
            sb.AppendLine();
            sb.AppendLine("مواردی که روی چند صفحه دیده شدند؛ معمولاً یک علت مشترک دارند:");
            sb.AppendLine();
            sb.AppendLine("| نوع | پیام | تعداد صفحات | نمونه‌ها |");
            sb.AppendLine("|---|---|---|---|");
            foreach (FrequentIssue f in m.FrequentIssues)
                sb.AppendLine($"| {f.Kind} | {Cell(f.Text)} | {f.Pages} | {Cell(string.Join("، ", f.Examples))} |");
            sb.AppendLine();
        }

        if (m.GeneralChecks.Count > 0)
        {
            sb.AppendLine("## چک‌های عمومی");
            sb.AppendLine();
            sb.AppendLine("| # | گروه | چک | نتیجه | مدت | توضیح |");
            sb.AppendLine("|---|---|---|---|---|---|");
            foreach (GeneralCheckResult g in m.GeneralChecks)
                sb.AppendLine($"| {g.Sequence} | {g.Group} | {Cell(g.Name)} | {Badge(g.Status)} | " +
                              $"{(g.Duration is { } d ? Duration(d) : "")} | {Cell(g.Error ?? "")} |");
            sb.AppendLine();
        }

        if (m.Pages.Count > 0)
        {
            sb.AppendLine("## نتیجه به تفکیک ماژول");
            foreach (var module in m.Pages.GroupBy(p => p.Module))
            {
                sb.AppendLine();
                sb.AppendLine($"### {module.Key}");
                sb.AppendLine();
                sb.AppendLine("| # | پرتال | صفحه | مسیر | نتیجه | زمان لود | خلاصه |");
                sb.AppendLine("|---|---|---|---|---|---|---|");
                foreach (PageRow p in module)
                {
                    string summary = p.Errors.Count > 0 ? p.Errors[0]
                        : p.Warnings.Count > 0 ? p.Warnings[0] : "";
                    int more = p.Errors.Count + p.Warnings.Count - (summary.Length > 0 ? 1 : 0);
                    if (more > 0) summary += $" (+{more} مورد دیگر)";
                    sb.AppendLine($"| {p.Sequence} | {p.Portal} | {Cell(p.Title)} | `{p.Route}` | {Badge(p.Status)} | " +
                                  $"{(p.LoadSeconds is { } s ? $"{s:0.0}s" : "—")} | {Cell(summary)} |");
                }
            }
            sb.AppendLine();
        }

        var failed = m.Pages.Where(p => p.Status == CheckStatus.Failed).ToList();
        if (failed.Count > 0)
        {
            sb.AppendLine("## ❌ جزئیات خطاها");
            foreach (PageRow p in failed)
            {
                sb.AppendLine();
                sb.AppendLine($"### {p.Module} / {p.Portal} / {p.Title}");
                sb.AppendLine();
                sb.AppendLine($"- مسیر: `{p.Route}` — آدرس نهایی: `{p.FinalPath ?? "—"}`");
                foreach (string e in p.Errors) sb.AppendLine($"- {e}");
                foreach (string w in p.Warnings) sb.AppendLine($"- ⚠️ {w}");
                if (p.ArtifactDir is not null)
                    sb.AppendLine($"- شواهد (اسکرین‌شات، ویدیو، trace، شبکه): `{p.ArtifactDir}`");
            }
            sb.AppendLine();
        }

        var warned = m.Pages.Where(p => p.Status == CheckStatus.PassedWithWarnings).ToList();
        if (warned.Count > 0)
        {
            sb.AppendLine("## ⚠️ هشدارها");
            sb.AppendLine();
            sb.AppendLine("صفحه باز و لود شد، ولی موارد زیر دیده شد (برای بررسی تیم توسعه):");
            foreach (PageRow p in warned)
            {
                sb.AppendLine();
                sb.AppendLine($"**{p.Module} / {p.Portal} / {p.Title}** (`{p.Route}`)");
                foreach (string w in p.Warnings) sb.AppendLine($"- {w}");
            }
            sb.AppendLine();
        }

        if (m.NotImplemented.Count > 0)
        {
            sb.AppendLine("## ⏳ صفحاتی که هنوز در تست تعریف نشده‌اند");
            sb.AppendLine();
            sb.AppendLine("این کلاس‌ها در `Core/Pages` هستند ولی هنوز `[AppPage]` (مسیر صفحه) ندارند، پس بررسی نشدند:");
            sb.AppendLine();
            sb.AppendLine("| ماژول | پرتال | صفحه | کلاس |");
            sb.AppendLine("|---|---|---|---|");
            foreach (PendingPage p in m.NotImplemented)
                sb.AppendLine($"| {p.Module} | {p.Portal} | {Cell(p.Title)} | `{p.Class}` |");
            sb.AppendLine();
        }

        sb.AppendLine("## معیارها");
        sb.AppendLine();
        sb.AppendLine("- **❌ ناموفق:** صفحه باز نشد یا در بودجه‌ی زمانی پاسخ نداد، به صفحه‌ی ورود یا آدرس دیگری هدایت شد، بخش قدیمی صفحه (old-admin) وارد سامانه نشد، لودینگ تمام نشد، محتوای اصلی نیامد، " +
                      "پیام خطا همراه با پاسخ HTTP 5xx، پاسخ HTTP 5xx، درخواست بی‌پاسخ، یا خطای JavaScript.");
        sb.AppendLine("- **⚠️ هشدار:** پاسخ HTTP 4xx، خطای console، شبکه‌ای که آرام نشد، یا پیام خطای سامانه بدون خطای سرور (معمولاً وابسته به داده یا سمت کاربر تست، مثل «نداشتن سمت در چارت دوره»).");
        sb.AppendLine("- اجرای دوباره: `dotnet test --filter-trait \"Category=Smoke\"`");
        return sb.ToString();
    }

    private static string Badge(CheckStatus s) => s switch
    {
        CheckStatus.Passed => "✅ موفق",
        CheckStatus.PassedWithWarnings => "⚠️ هشدار",
        CheckStatus.Failed => "❌ ناموفق",
        _ => "⏭️ رد شد"
    };

    /// <summary>Keeps a value inside one markdown table cell.</summary>
    private static string Cell(string s) => s.Replace("|", "\\|").Replace("\r", " ").Replace("\n", " ");

    private static string Duration(TimeSpan d)
        => d.TotalMinutes >= 1 ? $"{(int)d.TotalMinutes}m {d.Seconds}s" : $"{d.TotalSeconds:0.0}s";

    private static string Persian(DateTime d)
    {
        var pc = new PersianCalendar();
        return $"{pc.GetYear(d):0000}/{pc.GetMonth(d):00}/{pc.GetDayOfMonth(d):00} {d:HH:mm}";
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,   // keep Persian readable
        Converters = { new JsonStringEnumConverter() }
    };
}
