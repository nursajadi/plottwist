using WebAppTest.Core.Navigation;

namespace WebAppTest.Core.Pages;

/// <summary>
/// Declares that a Page class is a navigable screen of the application. This is the ONE place
/// a page's module, portal, title and route are written; navigation
/// (<c>actor.NavigatesToAsync&lt;TPage&gt;()</c>) and the page smoke test both read it.
///
/// <code>
/// [AppPage(Modules.Generic, PortalRole.Admin, "Users", "/users")]
/// public sealed class UsersPage { ... }
/// </code>
///
/// Every class under <c>Core/Pages</c> without this attribute shows up in the smoke report as
/// "not implemented yet", so the report doubles as a coverage list.
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class AppPageAttribute : Attribute
{
    public AppPageAttribute(string module, PortalRole portal, string title, string route)
    {
        Module = module;
        Portal = portal;
        Title = title;
        Route = route;
    }

    /// <summary>Module key, one of <see cref="Modules"/> (matches the folder name under Core/Pages).</summary>
    public string Module { get; }

    public PortalRole Portal { get; }

    /// <summary>Human-readable page name as the menu shows it.</summary>
    public string Title { get; }

    /// <summary>Path relative to the portal URL, e.g. "/okr/kpis". Never a full URL.</summary>
    public string Route { get; }
}

/// <summary>
/// Marks a locator map that is NOT a navigable page (login form, app shell, dialogs), so the
/// page scan ignores it instead of reporting it as unimplemented.
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class NotAPageAttribute : Attribute
{
    public NotAPageAttribute(string reason) => Reason = reason;

    public string Reason { get; }
}

/// <summary>
/// Optional: a page that knows which element proves it finished loading (its main table,
/// chart or form). The smoke test waits for it in addition to the generic checks.
/// </summary>
public interface IHasReadyIndicator
{
    Microsoft.Playwright.ILocator ReadyIndicator { get; }
}
