using Microsoft.Playwright;
using WebAppTest.Core.Screenplays.Abstractions;

namespace WebAppTest.Core.Screenplays.Interactions;

/// <summary>Waits for an element to reach a desired state (Visible by default).</summary>
public sealed class WaitForElement : IInteraction
{
    private readonly ILocator _target;
    private readonly WaitForSelectorState _state;

    private WaitForElement(ILocator target, WaitForSelectorState state)
    {
        _target = target;
        _state = state;
    }

    public static WaitForElement ToBeVisible(ILocator target)
        => new(target, WaitForSelectorState.Visible);

    public static WaitForElement ToBeHidden(ILocator target)
        => new(target, WaitForSelectorState.Hidden);

    public async Task PerformAsAsync(Actor actor)
    {
        await _target.WaitForAsync(new LocatorWaitForOptions
        {
            State = _state,
            Timeout = actor.Settings.Timeouts.DefaultElementTimeoutMs
        });
    }
}