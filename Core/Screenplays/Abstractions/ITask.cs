
namespace WebAppTest.Core.Screenplays.Abstractions;

/// <summary>A business-level action composed of one or more interactions.</summary>
public interface ITask
{
    Task PerformAsAsync(Actor actor);
}

/// <summary>A task that produces a value.</summary>
public interface ITask<TResult>
{
    Task<TResult> PerformAsAsync(Actor actor);
}