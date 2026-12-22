using WebAppTest.Core.Screenplays.Abstractions;

namespace WebAppTest.Core.Screenplays.Interactions;

/// <summary>Answers the page's current URL. Does not wait.</summary>
public sealed class CurrentUrl : IInteraction<string>
{
    private CurrentUrl() { }

    public static CurrentUrl OfPage() => new();

    public Task<string> PerformAsAsync(Actor actor) => Task.FromResult(actor.Page.Url);
}
