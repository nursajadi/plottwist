using WebAppTest.Core.Navigation;
using WebAppTest.Core.Pages;
using WebAppTest.Core.Screenplays.Abstractions;
using WebAppTest.Core.Screenplays.Interactions;

namespace WebAppTest.Specs.Infrastructure;

/// <summary>
/// Readable read-model over the login screen for assertions.
/// Specs say <c>await LoginScreen.CaptchaIsVisibleFor(admin)</c> — no locators leak.
/// Like every Screen, it goes through Interactions only; it never calls Playwright itself.
/// </summary>
public static class LoginScreen
{
    // ---- Positive checks: wait up to the element timeout -------------------

    public static Task<bool> CaptchaIsVisibleFor(Actor actor)
        => Screen.AppearsAsync(actor, WaitForElement.ToBeVisible(new LoginPage(actor.Page).CaptchaImage));

    public static Task<bool> ErrorIsVisibleFor(Actor actor)
        => Screen.AppearsAsync(actor, WaitForElement.ToBeVisible(new LoginPage(actor.Page).ErrorMessage));

    public static async Task<string> ErrorTextFor(Actor actor)
    {
        var page = new LoginPage(actor.Page);
        await actor.PerformsAsync(WaitForElement.ToBeVisible(page.ErrorMessage));
        return await actor.AsksForAsync(GetText.Of(page.ErrorMessage));
    }

    /// <summary>
    /// Application version from the login footer ("نسخه ۸.۴.۰" → "8.4.0"), or null if the
    /// footer didn't appear. Persian digits are converted so the value is greppable/sortable.
    /// </summary>
    public static async Task<string?> VersionFor(Actor actor)
    {
        var label = new LoginPage(actor.Page).VersionLabel;
        if (!await Screen.AppearsAsync(actor, WaitForElement.ToBeVisible(label)))
            return null;

        string text = await actor.AsksForAsync(GetText.Of(label));
        var digits = new System.Text.StringBuilder();
        foreach (char c in text)
            digits.Append(c is >= '۰' and <= '۹' ? (char)('0' + (c - '۰')) : c);
        var match = System.Text.RegularExpressions.Regex.Match(digits.ToString(), @"\d+(\.\d+)+");
        return match.Success ? match.Value : text.Trim();
    }

    public static async Task<bool> DashboardIsReachedFor(Actor actor)
    {
        try
        {
            await actor.AsksForAsync(WaitForUrl.Containing(AppRoutes.Dashboard));
            return true;
        }
        catch (TimeoutException)
        {
            return false;
        }
    }

    /// <summary>Client-side "required" message under the username field (shown once the field was touched).</summary>
    public static Task<bool> UsernameValidationIsVisibleFor(Actor actor)
        => Screen.AppearsAsync(actor, WaitForElement.ToBeVisible(new LoginPage(actor.Page).UsernameValidationError));

    /// <summary>Client-side "required" message under the password field.</summary>
    public static Task<bool> PasswordValidationIsVisibleFor(Actor actor)
        => Screen.AppearsAsync(actor, WaitForElement.ToBeVisible(new LoginPage(actor.Page).PasswordValidationError));

    // ---- Negative checks: immediate, never wait -----------------------------

    /// <summary>
    /// Immediate, non-blocking check — does NOT wait. Use for "should NOT be visible"
    /// assertions where waiting would both waste time and hide real failures.
    /// </summary>
    public static Task<bool> CaptchaIsCurrentlyVisibleFor(Actor actor)
        => actor.AsksForAsync(IsVisible.Of(new LoginPage(actor.Page).CaptchaImage));

    public static Task<bool> UsernameValidationIsCurrentlyVisibleFor(Actor actor)
        => actor.AsksForAsync(IsVisible.Of(new LoginPage(actor.Page).UsernameValidationError));

    public static Task<bool> PasswordValidationIsCurrentlyVisibleFor(Actor actor)
        => actor.AsksForAsync(IsVisible.Of(new LoginPage(actor.Page).PasswordValidationError));

    // ---- Synchronisation ----------------------------------------------------

    public static async Task WaitForAttemptProcessedAsync(Actor actor)
    {
        var page = new LoginPage(actor.Page);
        // Wait for the server-error toast to appear (the attempt was processed)...
        await actor.PerformsAsync(WaitForElement.ToBeVisible(page.ErrorMessage));
        // ...then wait for it to auto-dismiss, so the next attempt starts clean
        // and we don't match a stale toast.
        await actor.PerformsAsync(WaitForElement.ToBeHidden(page.ErrorMessage));
    }
}

/// <summary>Where a portal navigation ended up.</summary>
public enum PortalLanding
{
    Dashboard,
    Login,
    Unknown
}

/// <summary>Read-model over "which page of the portal am I on".</summary>
public static class PortalScreen
{
    /// <summary>
    /// After opening the portal root, the app routes a logged-in user to the dashboard and an
    /// anonymous one to the login page. One wait on both answers "is this session alive?".
    /// </summary>
    public static async Task<PortalLanding> LandingFor(Actor actor)
    {
        try
        {
            string matched = await actor.AsksForAsync(WaitForUrl.Containing(AppRoutes.Dashboard, AppRoutes.Login));
            return matched == AppRoutes.Dashboard ? PortalLanding.Dashboard : PortalLanding.Login;
        }
        catch (TimeoutException)
        {
            return PortalLanding.Unknown;
        }
    }
}

/// <summary>Shared helpers for Screen classes.</summary>
internal static class Screen
{
    /// <summary>Runs a waiting interaction and turns "timed out" into <c>false</c>.</summary>
    public static async Task<bool> AppearsAsync(Actor actor, IInteraction wait)
    {
        try
        {
            await actor.PerformsAsync(wait);
            return true;
        }
        catch (TimeoutException)
        {
            return false;
        }
    }
}
