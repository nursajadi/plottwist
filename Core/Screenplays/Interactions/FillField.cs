using Microsoft.Playwright;
using WebAppTest.Core.Screenplays.Abstractions;

namespace WebAppTest.Core.Screenplays.Interactions;

/// <summary>Fills a text field with a value. Reusable across any page.</summary>
public sealed class FillField : IInteraction
{
    private readonly ILocator _target;
    private readonly string _value;

    private FillField(ILocator target, string value)
    {
        _target = target;
        _value = value;
    }

    /// <summary>Fluent factory: <c>FillField.With(page.UsernameField, username)</c>.</summary>
    public static FillField With(ILocator target, string value) => new(target, value);

    public async Task PerformAsAsync(Actor actor)
    {
        await _target.FillAsync(_value, new LocatorFillOptions
        {
            Timeout = actor.Settings.Timeouts.DefaultElementTimeoutMs
        });
    }
}