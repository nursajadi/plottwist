using Microsoft.Playwright;
using WebAppTest.Core.Navigation;

namespace WebAppTest.Core.Pages.Generic.Admin;

/// <summary>
/// EXAMPLE list page for CRUD. Replace the route and selectors with yours.
/// نمونه‌ی صفحه‌ی فهرست برای CRUD؛ مسیر و انتخاب‌گرها را عوض کنید.
/// </summary>
[AppPage(Modules.Generic, PortalRole.Admin, "Users | کاربران", "/users")]
public sealed class UsersPage : ICrudPage
{
    private readonly IPage _page;

    public UsersPage(IPage page) => _page = page;

    public ILocator NameField => _page.GetByTestId("user-name");

    public ILocator AddButton => _page.GetByTestId("add");
    public ILocator SaveButton => _page.GetByTestId("save");
    public ILocator ConfirmDeleteButton => _page.GetByTestId("confirm-delete");

    public ILocator Row(string text) => _page.Locator("tbody tr").Filter(new() { HasText = text });
    public ILocator EditButton(string rowText) => Row(rowText).GetByTestId("edit");
    public ILocator DeleteButton(string rowText) => Row(rowText).GetByTestId("delete");
}
