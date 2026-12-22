using Microsoft.Playwright;

namespace WebAppTest.Core.Pages;

/// <summary>
/// Locators shared by every page of both portals (ng-zorro app shell): loading spinners and
/// error notifications. Used by the page smoke check to decide "did this page load cleanly?".
/// </summary>
[NotAPage("Shared shell elements, present on every page.")]
public sealed class AppShell
{
    private readonly IPage _page;

    public AppShell(IPage page) => _page = page;

    // An ng-zorro spinner that is still spinning means data hasn't arrived yet.
    // nz-spin keeps the element after loading and only drops the -spinning class.
    public ILocator LoadingSpinner => _page.Locator(".ant-spin-spinning");

    // Error-type notification (corner toast) or error message (top bar). The app reports
    // failed API calls with one of these. The icon class is what distinguishes "error" from
    // info/success toasts, which share the container class.
    public ILocator ErrorNotification => _page.Locator(
        ".ant-notification-notice:has(.ant-notification-notice-icon-error), " +
        ".ant-message-notice:has(.ant-message-error)");
}
