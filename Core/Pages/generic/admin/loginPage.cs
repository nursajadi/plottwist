using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace WebAppTest.Core.Pages;

/// <summary>
/// EXAMPLE login page (Page Object). Contains ONLY locators, no behaviour.
/// The selectors assume an Angular + ng-zorro (Ant Design) form: replace them with yours.
/// Used by FillLoginForm / LoginTask (actions) and LoginScreen (assertions).
///
/// نمونه‌ی صفحه‌ی ورود (Page Object): فقط locatorها، بدون رفتار.
/// انتخاب‌گرها برای فرم Angular + ng-zorro نوشته شده‌اند؛ با انتخاب‌گرهای سامانه‌ی خودتان عوضشان کنید.
/// </summary>
[NotAPage("Login form; covered by LoginSpecs, not reachable while logged in.")]
public sealed class LoginPage
{
    private readonly IPage _page;

    public LoginPage(IPage page) => _page = page;

    // ---- Form fields | فیلدهای فرم ------------------------------------------

    // Prefer stable ids or data-testid; avoid auto-generated ids.
    // از id پایدار یا data-testid استفاده کنید، نه id تولیدشده‌ی خودکار.
    public ILocator UsernameField => _page.Locator("#username");

    public ILocator PasswordField => _page.Locator("#password");

    public ILocator SubmitButton => _page.Locator("button[type='submit']");

    // ---- Feedback | بازخورد سرور --------------------------------------------

    // Toast with the server error. It disappears by itself, so assert right after submit.
    // پیام خطای سرور؛ خودکار محو می‌شود، پس بلافاصله بررسی‌اش کنید.
    public ILocator ErrorMessage => _page.Locator(".ant-notification-notice-description");

    // Footer such as "Version 1.2.3": the parent of the label holds the word and the number.
    // پانویس نسخه؛ والد برچسب، هم کلمه و هم عدد را دارد.
    public ILocator VersionLabel =>
        _page.GetByText(new Regex("^(Version|نسخه)$")).First.Locator("..");

    // ---- Captcha | کپچا ------------------------------------------------------
    // Shown after Security:FailedLoginThreshold failures. | بعد از چند ورود ناموفق ظاهر می‌شود.

    public ILocator CaptchaImage => _page.Locator("img.captcha-img");

    public ILocator CaptchaInput => _page.Locator("nz-form-item:has(label[for='captcha']) input");

    public ILocator CaptchaReloadButton => _page.Locator(".anticon-reload");

    // ---- Field validation | اعتبارسنجی فیلدها --------------------------------
    // Scoped to the field's own form item, so the two messages never mix.
    // محدود به همان فیلد تا پیام دو فیلد اشتباه گرفته نشود.

    public ILocator UsernameValidationError =>
        _page.Locator("nz-form-item", new() { Has = UsernameField })
             .Locator(".ant-form-item-explain-error");

    public ILocator PasswordValidationError =>
        _page.Locator("nz-form-item", new() { Has = PasswordField })
             .Locator(".ant-form-item-explain-error");
}
