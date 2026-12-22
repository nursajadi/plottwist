using Microsoft.Playwright;
using WebAppTest.Config;
using Xunit;

namespace WebAppTest.Specs.Infrastructure;

/// <summary>
/// xUnit class fixture: one browser per test class. Per-test contexts are created through
/// <see cref="StartSessionAsync"/> and owned (and closed) by <see cref="SpecBase"/>.
/// Hides ALL Playwright bootstrapping from specs.
/// </summary>
public sealed class PlaywrightFixture : IAsyncLifetime
{
    private IPlaywright? _playwright;
    private IBrowser? _browser;

    public TestSettings Settings => TestConfiguration.Settings;

    public async ValueTask InitializeAsync()
    {
        _playwright = await Playwright.CreateAsync();

        // Configure test-id attribute once, globally.
        _playwright.Selectors.SetTestIdAttribute("data-testid");

        _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = Settings.Browser.Headless,
            SlowMo = Settings.Browser.SlowMoMs,
            Channel = Settings.Browser.Channel   // "msedge" | "chrome" | "chromium"
        });
    }

    /// <summary>
    /// Opens a fresh, isolated context for the current test. Pass a saved storage-state file
    /// to start already logged in. The caller must <see cref="BrowserSession.FinishAsync"/> it.
    /// </summary>
    public Task<BrowserSession> StartSessionAsync(
        string label, string? storageStatePath = null, string? artifactName = null, bool recordVideo = true)
    {
        IBrowser browser = _browser
            ?? throw new InvalidOperationException("PlaywrightFixture has not been initialized.");
        return BrowserSession.StartAsync(
            browser, Settings, ArtifactLocations.ForCurrentTest(Settings, artifactName), label, storageStatePath, recordVideo);
    }

    public async ValueTask DisposeAsync()
    {
        if (_browser is not null)
            await _browser.DisposeAsync();

        _playwright?.Dispose();
    }
}
