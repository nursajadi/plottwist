using Microsoft.Playwright;
using WebAppTest.Core.Screenplays.Abstractions;

namespace WebAppTest.Core.Screenplays.Interactions;

/// <summary>
/// Waits until the page has had no network traffic for 500 ms, and answers whether that
/// happened within the element timeout. Best-effort by nature: a page that polls the server
/// never goes idle, which is worth reporting but is not by itself a broken page.
/// (WebSockets don't count as traffic.)
/// </summary>
public sealed class WaitForNetworkIdle : IInteraction<bool>
{
    private WaitForNetworkIdle() { }

    public static WaitForNetworkIdle Now() => new();

    public async Task<bool> PerformAsAsync(Actor actor)
    {
        try
        {
            await actor.Page.WaitForLoadStateAsync(LoadState.NetworkIdle, new PageWaitForLoadStateOptions
            {
                Timeout = actor.Settings.Timeouts.DefaultElementTimeoutMs
            });
            return true;
        }
        catch (TimeoutException)
        {
            return false;
        }
    }
}
