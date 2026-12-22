using Microsoft.Playwright;
using WebAppTest.Core.Screenplays.Abstractions;

namespace WebAppTest.Core.Screenplays.Interactions;

/// <summary>Answers whether an element is currently visible.</summary>
public sealed class IsVisible : IInteraction<bool>
{
    private readonly ILocator _target;

    private IsVisible(ILocator target) => _target = target;

    public static IsVisible Of(ILocator target) => new(target);

    public Task<bool> PerformAsAsync(Actor actor) => _target.IsVisibleAsync();
}