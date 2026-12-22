using Microsoft.Playwright;

namespace WebAppTest.Core.Pages;

/// <summary>
/// Locators a page needs so the generic CRUD tasks can work with it. Under development.
/// locatorهای لازم برای وظیفه‌های CRUD. در حال توسعه.
/// </summary>
public interface ICrudPage
{
    ILocator AddButton { get; }
    ILocator SaveButton { get; }
    ILocator ConfirmDeleteButton { get; }

    ILocator Row(string text);
    ILocator EditButton(string rowText);
    ILocator DeleteButton(string rowText);
}
