using WebAppTest.Core.Screenplays.Actors;
using WebAppTest.Core.Screenplays.Tasks;
using WebAppTest.Specs.Infrastructure;
using Xunit;

namespace WebAppTest.Specs.Authentication;

/// <summary>
/// Login feature specifications.
/// Reads as business scenarios: Given an actor on the login page,
/// When they attempt to log in, Then the expected outcome is asserted.
///
/// These specs deliberately use logged-OUT actors (<c>NewAdminAsync</c>), never the saved
/// session: the login form itself is what's under test.
///
/// NOTE on the real TargetApp login behavior (ng-zorro / Ant Design form):
///  * A wrong username/password produces an Error as an auto-dismissing
///    ant-notification toast  -> LoginScreen.ErrorIsVisibleFor.
///  * A required field the user filled and then CLEARED shows "این فیلد الزامی است" under it
///    -> LoginScreen.UsernameValidationIsVisibleFor / PasswordValidationIsVisibleFor.
///    (The login button itself is never disabled; an untouched empty field shows nothing.)
///  * The captcha appears after Security:FailedLoginThreshold failed attempts (see config).
///    The counter is kept per machine, not per username, and the lockout lasts a while:
///    failed-login specs can therefore make the valid-login specs hit a captcha (HTTP 423).
///  * The browser may auto-fill credentials, so every scenario explicitly
///    replaces the field values (FillField uses FillAsync, which clears first).
/// </summary>
public sealed class LoginSpecs(PlaywrightFixture fixture) : SpecBase(fixture)
{
    protected override string SmokeReportGroup => "ورود به سامانه";

    // ---- Scenario 1: Valid Admin Login ------------------------------------

    [Fact, Smoke]
    public async Task Admin_login_with_valid_credentials()
    {
        // Given an Admin user is on the Login page
        AdminActor admin = await NewAdminAsync();
        await admin.NavigatesToPortalAsync();

        // When the user logs in with valid credentials
        await admin.AttemptsToAsync(LoginTask.WithValidCredentials(admin));

        // Then the actor reaches the dashboard (success is positively asserted,
        // not merely inferred from the absence of an error).
        Assert.True(await LoginScreen.DashboardIsReachedFor(admin),
            "Valid admin login should land on the dashboard.");
    }

    // ---- Scenario 2: Invalid Admin Login ----------------------------------

    [Fact]
    public async Task Admin_login_with_invalid_credentials()
    {
        // Given an Admin user is on the Login page
        AdminActor admin = await NewAdminAsync();
        await admin.NavigatesToPortalAsync();

        // When the user logs in with invalid credentials
        await admin.AttemptsToAsync(LoginTask.WithInvalidCredentials(Settings));

        // Then a server-side login error (notification toast) is displayed
        Assert.True(await LoginScreen.ErrorIsVisibleFor(admin),
            "Invalid admin login should surface a server error notification.");
    }

    // ---- Scenario 3: Valid Client Login -----------------------------------

    [Fact, Smoke]
    public async Task Client_login_with_valid_credentials()
    {
        // Given a Client user is on the Login page
        ClientActor client = await NewClientAsync();
        await client.NavigatesToPortalAsync();

        // When the user logs in with valid credentials
        await client.AttemptsToAsync(LoginTask.WithValidCredentials(client));

        // Then the actor reaches the dashboard
        Assert.True(await LoginScreen.DashboardIsReachedFor(client),
            "Valid client login should land on the dashboard.");
    }

    // ---- Scenario 4: Invalid Client Login ---------------------------------

    [Fact]
    public async Task Client_login_with_invalid_credentials()
    {
        // Given a Client user is on the Login page
        ClientActor client = await NewClientAsync();
        await client.NavigatesToPortalAsync();

        // When the user logs in with invalid credentials
        await client.AttemptsToAsync(LoginTask.WithInvalidCredentials(Settings));

        // Then a server-side login error (notification toast) is displayed
        Assert.True(await LoginScreen.ErrorIsVisibleFor(client),
            "Invalid client login should surface a server error notification.");
    }

    // ---- Scenario 5: Captcha appears after threshold failures -------------

    [Fact]
    public async Task Captcha_appears_after_failed_logins()
    {
        // Given an Admin user is on the Login page
        AdminActor admin = await NewAdminAsync();
        await admin.NavigatesToPortalAsync();

        int threshold = Settings.Security.FailedLoginThreshold;

        // And the captcha is NOT visible before any failed attempt.
        // Immediate check — must fail loudly if the selector breaks, and must
        // not waste 10s waiting for something we expect to be absent.
        Assert.False(await LoginScreen.CaptchaIsCurrentlyVisibleFor(admin),
            "Captcha should not appear before any failed attempt.");

        // When the user fails to log in 'threshold' times.
        for (int attempt = 1; attempt <= threshold; attempt++)
        {
            await admin.AttemptsToAsync(LoginTask.WithInvalidCredentials(Settings));

            // Confirm THIS attempt was actually processed by the server before
            // firing the next one. Without this the loop races ahead and the
            // server may count fewer attempts than we submitted.
            await LoginScreen.WaitForAttemptProcessedAsync(admin);
        }

        // Then the captcha should now be displayed (positive wait — correct here).
        Assert.True(await LoginScreen.CaptchaIsVisibleFor(admin),
            $"Captcha should appear after {threshold} failed attempts.");
    }

    // ---- Scenario 6: Clearing the username shows the required message -----
    // These two never submit the form, so they cannot trip the captcha lockout.

    [Fact]
    public async Task Clearing_username_shows_required_validation()
    {
        // Given an Admin user has filled in the login form
        AdminActor admin = await NewAdminAsync();
        await admin.NavigatesToPortalAsync();
        await admin.AttemptsToAsync(FillLoginForm.With(admin.Credentials.Username, admin.Credentials.Password));

        // When the user clears the username
        await admin.AttemptsToAsync(FillLoginForm.With(string.Empty, admin.Credentials.Password));

        // Then the username field shows the required-field message
        Assert.True(await LoginScreen.UsernameValidationIsVisibleFor(admin),
            "A cleared username should show the client-side required-field message.");

        // And the still-filled password field does not (immediate check — nothing to wait for)
        Assert.False(await LoginScreen.PasswordValidationIsCurrentlyVisibleFor(admin),
            "The filled password field should not show a validation message.");
    }

    // ---- Scenario 7: Clearing the password shows the required message -----

    [Fact]
    public async Task Clearing_password_shows_required_validation()
    {
        // Given an Admin user has filled in the login form
        AdminActor admin = await NewAdminAsync();
        await admin.NavigatesToPortalAsync();
        await admin.AttemptsToAsync(FillLoginForm.With(admin.Credentials.Username, admin.Credentials.Password));

        // When the user clears the password
        await admin.AttemptsToAsync(FillLoginForm.With(admin.Credentials.Username, string.Empty));

        // Then the password field shows the required-field message
        Assert.True(await LoginScreen.PasswordValidationIsVisibleFor(admin),
            "A cleared password should show the client-side required-field message.");

        // And the still-filled username field does not
        Assert.False(await LoginScreen.UsernameValidationIsCurrentlyVisibleFor(admin),
            "The filled username field should not show a validation message.");
    }
}
