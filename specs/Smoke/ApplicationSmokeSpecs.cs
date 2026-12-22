using WebAppTest.Specs.Infrastructure;
using Xunit;

namespace WebAppTest.Specs.Smoke;

/// <summary>Application-level smoke checks that don't belong to a single page.</summary>
[Smoke]
public sealed class ApplicationSmokeSpecs(PlaywrightFixture fixture) : SpecBase(fixture)
{
    protected override string SmokeReportGroup => "دسترسی به سامانه";

    [Fact]
    public async Task Login_page_is_reachable_and_shows_the_version()
    {
        // Given / When an anonymous visitor opens the admin portal
        var visitor = await NewAdminAsync();
        await visitor.NavigatesToPortalAsync();

        // Then the login page is shown, and its footer tells us which build is under test
        string? version = await LoginScreen.VersionFor(visitor);
        if (SmokeRunReport.Current is { } report && version is not null)
            report.AppVersion = version;

        Assert.True(version is not null, "The login page should load and show the application version.");
    }
}
