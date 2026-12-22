using Microsoft.Playwright;
using WebAppTest.Core.Navigation;

namespace WebAppTest.Core.Pages.Generic.Client;

/// <summary>
/// EXAMPLE dashboard page. [AppPage] declares module, portal, title and route once;
/// navigation and the smoke test discover the page from it.
/// ReadyIndicator proves the content loaded: change it to match your application.
///
/// نمونه‌ی صفحه‌ی داشبورد. [AppPage] ماژول، پرتال، عنوان و مسیر را یک‌جا تعریف می‌کند
/// و تست Smoke صفحه را خودکار پیدا می‌کند. ReadyIndicator را مطابق سامانه‌ی خودتان تغییر دهید.
/// </summary>
[AppPage(Modules.Generic, PortalRole.Client, "Dashboard | داشبورد", AppRoutes.Dashboard)]
public sealed class ClientDashboardPage : IHasReadyIndicator
{
    private readonly IPage _page;

    // The smoke test creates pages with this constructor. | تست Smoke از همین سازنده استفاده می‌کند.
    public ClientDashboardPage(IPage page) => _page = page;

    public ILocator PageTitle => _page.GetByTestId("page-title");

    public ILocator UserMenu => _page.GetByTestId("user-menu");

    public ILocator ReadyIndicator => _page.Locator("main, nz-content").First;
}
