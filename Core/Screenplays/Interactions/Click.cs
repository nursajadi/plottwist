using Microsoft.Playwright;
using WebAppTest.Core.Screenplays.Abstractions;

namespace WebAppTest.Core.Screenplays.Interactions;

/// <summary>Clicks a target element. Reusable across any page.</summary>
public sealed class Click : IInteraction
{
    private readonly ILocator _target;

    private Click(ILocator target) => _target = target;

    /// <summary>Fluent factory: <c>Click.On(page.SubmitButton)</c>.</summary>
    public static Click On(ILocator target) => new(target);

    public async Task PerformAsAsync(Actor actor)
    {
        await _target.ClickAsync(new LocatorClickOptions
        {
            Timeout = actor.Settings.Timeouts.DefaultElementTimeoutMs
        });
    }
}