using Microsoft.Playwright;
using WebAppTest.Core.Screenplays.Abstractions;

namespace WebAppTest.Core.Screenplays.Interactions;

/// <summary>Opens an absolute URL in the actor's page.</summary>
public sealed class NavigateTo : IInteraction
{
    private readonly string _url;

    private NavigateTo(string url) => _url = url;

    /// <summary>Fluent factory: <c>NavigateTo.Url(actor.UrlFor(AppRoutes.Dashboard))</c>.</summary>
    public static NavigateTo Url(string url) => new(url);

    public async Task PerformAsAsync(Actor actor)
    {
        // DOMContentLoaded, not Load: the Angular shell keeps long-lived requests open,
        // so "load" can lag far behind the page being usable.
        await actor.Page.GotoAsync(_url, new PageGotoOptions
        {
            Timeout = actor.Settings.Timeouts.NavigationTimeoutMs,
            WaitUntil = WaitUntilState.DOMContentLoaded
        });
    }
}
