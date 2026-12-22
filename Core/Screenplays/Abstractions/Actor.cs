using Microsoft.Playwright;
using WebAppTest.Config;
using WebAppTest.Core.Navigation;
using WebAppTest.Core.Pages;
using WebAppTest.Core.Screenplays.Interactions;

namespace WebAppTest.Core.Screenplays.Abstractions;

/// <summary>
/// Base Screenplay actor. Owns the page + config, and is the ONLY component
/// that hands the live IPage to interactions. Credentials are injected from
/// configuration by the concrete actor subclasses.
/// </summary>
public abstract class Actor
{
    protected Actor(IPage page, TestSettings settings, Credential credentials)
    {
        Page = page ?? throw new ArgumentNullException(nameof(page));
        Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        Credentials = credentials ?? throw new ArgumentNullException(nameof(credentials));
    }

    /// <summary>Live Playwright page. Exposed to interactions only.</summary>
    public IPage Page { get; }

    public TestSettings Settings { get; }

    /// <summary>This actor's own username/password, from configuration.</summary>
    public Credential Credentials { get; }

    /// <summary>The portal URL this actor logs into. Subclasses derive it from config.</summary>
    public abstract string PortalUrl { get; }

    /// <summary>Which portal this actor works in.</summary>
    public abstract PortalRole Portal { get; }

    // ---- Fluent, spec-facing API ------------------------------------------

    /// <summary>Performs one or more business tasks in order.</summary>
    public async Task AttemptsToAsync(params ITask[] tasks)
    {
        foreach (ITask task in tasks)
            await task.PerformAsAsync(this);
    }

    /// <summary>Performs a value-producing task and returns its result.</summary>
    public Task<TResult> AttemptsToAsync<TResult>(ITask<TResult> task)
        => task.PerformAsAsync(this);

    /// <summary>Performs a single atomic interaction.</summary>
    public Task PerformsAsync(IInteraction interaction)
        => interaction.PerformAsAsync(this);

    /// <summary>Performs a value-producing interaction (e.g. GetText) and returns its result.</summary>
    public Task<TResult> AsksForAsync<TResult>(IInteraction<TResult> question)
        => question.PerformAsAsync(this);

    /// <summary>Navigates this actor to its portal entry point.</summary>
    public Task NavigatesToPortalAsync()
        => PerformsAsync(NavigateTo.Url(PortalUrl));

    /// <summary>
    /// Navigates to a page declared with <c>[AppPage]</c>, e.g. <c>admin.NavigatesToAsync&lt;KpisPage&gt;()</c>.
    /// The route comes from the page class itself; the page must belong to this actor's portal.
    /// </summary>
    public Task NavigatesToAsync<TPage>()
    {
        AppPageAttribute page = PageCatalog.AttributeOf<TPage>();
        if (page.Portal != Portal)
            throw new InvalidOperationException(
                $"{typeof(TPage).Name} belongs to the {page.Portal} portal, but this actor works in {Portal}.");
        return NavigatesToAsync(page.Route);
    }

    /// <summary>Navigates to a path of this actor's portal (relative, e.g. "/dashboard/workspace").</summary>
    public Task NavigatesToAsync(string route)
        => PerformsAsync(NavigateTo.Url(UrlFor(route)));

    /// <summary>Absolute URL of a route inside this actor's portal.</summary>
    public string UrlFor(string route) => $"{PortalUrl}/{route.TrimStart('/')}";
}
