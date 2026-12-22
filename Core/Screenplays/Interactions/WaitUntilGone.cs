using Microsoft.Playwright;
using WebAppTest.Core.Screenplays.Abstractions;

namespace WebAppTest.Core.Screenplays.Interactions;

/// <summary>
/// Waits until NO element matches the locator (e.g. every loading spinner has stopped) and
/// answers whether that happened within the element timeout. Unlike
/// <see cref="WaitForElement.ToBeHidden"/> it is fine with the locator matching several
/// elements, which spinners usually do.
/// </summary>
public sealed class WaitUntilGone : IInteraction<bool>
{
    private readonly ILocator _target;

    private WaitUntilGone(ILocator target) => _target = target;

    public static WaitUntilGone Of(ILocator target) => new(target);

    public async Task<bool> PerformAsAsync(Actor actor)
    {
        try
        {
            await Assertions.Expect(_target).ToHaveCountAsync(0, new LocatorAssertionsToHaveCountOptions
            {
                Timeout = actor.Settings.Timeouts.DefaultElementTimeoutMs
            });
            return true;
        }
        catch (PlaywrightException)
        {
            // Playwright's expect reports "still present after the timeout" as PlaywrightException.
            return false;
        }
    }
}
