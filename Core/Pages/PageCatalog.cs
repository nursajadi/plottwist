using System.Reflection;
using System.Runtime.CompilerServices;
using WebAppTest.Core.Navigation;

namespace WebAppTest.Core.Pages;

/// <summary>One page found under Core/Pages.</summary>
/// <param name="Key">Stable id (the class's full name); used as the smoke theory argument.</param>
/// <param name="IsImplemented">True when the class carries <see cref="AppPageAttribute"/>.</param>
public sealed record PageEntry(
    string Key,
    string Module,
    PortalRole? Portal,
    string Title,
    string? Route,
    Type PageType,
    bool IsImplemented)
{
    public string ModuleDisplayName => Modules.DisplayName(Module);

    public string PortalDisplayName => Portal switch
    {
        PortalRole.Admin => "ادمین",
        PortalRole.Client => "کلاینت",
        _ => "نامشخص"
    };

    /// <summary>"OKR / ادمین / شاخص‌ها" — used as test display name and in reports.</summary>
    public string DisplayName => $"{ModuleDisplayName} / {PortalDisplayName} / {Title}";
}

/// <summary>
/// Discovers every page class under the <c>WebAppTest.Core.Pages</c> namespace (i.e. the
/// Core/Pages folder) by reflection. Adding a page = adding a class; nothing else to register.
///
/// Classes without <see cref="AppPageAttribute"/> are still listed (as not implemented), with
/// module/portal inferred from their folder, e.g. <c>...pages.okr.admin.goals.Results</c> →
/// module "okr", portal Admin.
/// </summary>
public static class PageCatalog
{
    private const string PagesNamespace = "WebAppTest.Core.Pages";

    private static readonly Lazy<IReadOnlyList<PageEntry>> _all = new(Discover);

    public static IReadOnlyList<PageEntry> All => _all.Value;

    public static IEnumerable<PageEntry> Implemented => All.Where(p => p.IsImplemented);

    public static IEnumerable<PageEntry> NotImplemented => All.Where(p => !p.IsImplemented);

    public static PageEntry Get(string key)
        => All.FirstOrDefault(p => p.Key == key)
           ?? throw new KeyNotFoundException($"No page with key '{key}' under Core/Pages.");

    public static AppPageAttribute AttributeOf<TPage>()
        => typeof(TPage).GetCustomAttribute<AppPageAttribute>()
           ?? throw new InvalidOperationException(
               $"{typeof(TPage).Name} has no [AppPage] attribute, so its route is unknown.");

    private static IReadOnlyList<PageEntry> Discover()
    {
        return typeof(PageCatalog).Assembly.GetTypes()
            .Where(IsPageCandidate)
            .Select(ToEntry)
            .OrderBy(p => p.Module, StringComparer.OrdinalIgnoreCase)
            .ThenBy(p => p.Portal)
            .ThenBy(p => p.IsImplemented ? 0 : 1)
            .ThenBy(p => p.Title, StringComparer.CurrentCulture)
            .ToList();
    }

    private static bool IsPageCandidate(Type t)
    {
        // Stub files still use the lowercase "WebAppTest.core.pages..." namespace; match both.
        string ns = t.Namespace ?? string.Empty;
        bool inPages = ns.Equals(PagesNamespace, StringComparison.OrdinalIgnoreCase)
                       || ns.StartsWith(PagesNamespace + ".", StringComparison.OrdinalIgnoreCase);

        return inPages
               && t.IsClass
               && !t.IsAbstract                              // also excludes static classes
               && !t.IsNested
               && !typeof(Attribute).IsAssignableFrom(t)
               && !t.IsDefined(typeof(CompilerGeneratedAttribute), false)
               && !t.IsDefined(typeof(NotAPageAttribute), false)
               && t != typeof(PageEntry);
    }

    private static PageEntry ToEntry(Type t)
    {
        string key = t.FullName ?? t.Name;
        AppPageAttribute? page = t.GetCustomAttribute<AppPageAttribute>();
        if (page is not null)
            return new PageEntry(key, page.Module, page.Portal, page.Title, page.Route, t, IsImplemented: true);

        // Not implemented yet: infer from the folder-shaped namespace.
        string[] parts = (t.Namespace ?? string.Empty)
            .Substring(Math.Min(PagesNamespace.Length, t.Namespace?.Length ?? 0))
            .Split('.', StringSplitOptions.RemoveEmptyEntries);
        string module = parts.Length > 0 ? parts[0] : "unknown";
        PortalRole? portal = parts.Length > 1
            ? parts[1].ToLowerInvariant() switch
            {
                "admin" => PortalRole.Admin,
                "client" => PortalRole.Client,
                _ => null
            }
            : null;
        string section = parts.Length > 2 ? string.Join(" / ", parts.Skip(2)) + " / " : string.Empty;
        return new PageEntry(key, module.ToLowerInvariant(), portal, section + t.Name, Route: null, t, IsImplemented: false);
    }
}
