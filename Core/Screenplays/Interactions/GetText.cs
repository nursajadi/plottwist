using Microsoft.Playwright;
using WebAppTest.Core.Screenplays.Abstractions;

namespace WebAppTest.Core.Screenplays.Interactions;

/// <summary>Reads the inner text of an element. A Screenplay "question".</summary>
public sealed class GetText : IInteraction<string>
{
    private readonly ILocator _target;

    private GetText(ILocator target) => _target = target;

    public static GetText Of(ILocator target) => new(target);

    public async Task<string> PerformAsAsync(Actor actor)
    {
        return await _target.InnerTextAsync(new LocatorInnerTextOptions
        {
            Timeout = actor.Settings.Timeouts.DefaultElementTimeoutMs
        });
    }
}