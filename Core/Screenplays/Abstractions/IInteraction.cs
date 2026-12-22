
namespace WebAppTest.Core.Screenplays.Abstractions;

/// <summary>An atomic, reusable UI action (Click, Fill, Wait...).</summary>
public interface IInteraction
{
    Task PerformAsAsync(Actor actor);
}

/// <summary>An interaction that produces a value (e.g. GetText returns string).</summary>
public interface IInteraction<TResult>
{
    Task<TResult> PerformAsAsync(Actor actor);
}