using Microsoft.Playwright;
using WebAppTest.Core.Screenplays.Abstractions;

namespace WebAppTest.Core.Screenplays.Interactions;

/// <summary>
/// Waits until the page URL contains one of the given path fragments and answers which
/// one matched. Waiting on several at once lets a caller tell "landed on the dashboard"
/// apart from "bounced back to login" in a single wait instead of two sequential timeouts.
/// Throws <see cref="TimeoutException"/> if none matches in time.
/// </summary>
public sealed class WaitForUrl : IInteraction<string>
{
    private readonly string[] _fragments;

    private WaitForUrl(string[] fragments) => _fragments = fragments;

    public static WaitForUrl Containing(params string[] fragments)
    {
        if (fragments.Length == 0)
            throw new ArgumentException("At least one URL fragment is required.", nameof(fragments));
        return new(fragments);
    }

    public async Task<string> PerformAsAsync(Actor actor)
    {
        await actor.Page.WaitForURLAsync(
            url => _fragments.Any(f => url.Contains(f, StringComparison.OrdinalIgnoreCase)),
            new PageWaitForURLOptions
            {
                Timeout = actor.Settings.Timeouts.NavigationTimeoutMs,
                // The SPA changes routes client-side; don't wait for a full page load event.
                WaitUntil = WaitUntilState.Commit
            });

        string current = actor.Page.Url;
        return _fragments.First(f => current.Contains(f, StringComparison.OrdinalIgnoreCase));
    }
}
