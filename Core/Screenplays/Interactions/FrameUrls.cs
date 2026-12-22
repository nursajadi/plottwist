using WebAppTest.Core.Screenplays.Abstractions;

namespace WebAppTest.Core.Screenplays.Interactions;

/// <summary>
/// Answers the URLs of the page's iframes (not the main frame). TargetApp embeds its legacy
/// system (/old-admin) in iframes, which sign in through a short redirect chain; passing a
/// "transit" fragment waits (up to the element timeout) until no frame is still on that step,
/// so the answer reflects where the frames settled.
/// </summary>
public sealed class FrameUrls : IInteraction<IReadOnlyList<string>>
{
    private readonly string? _transit;

    private FrameUrls(string? transit) => _transit = transit;

    /// <summary>Current iframe URLs, immediately.</summary>
    public static FrameUrls Now() => new(null);

    /// <summary>Iframe URLs once none of them contains <paramref name="transitFragment"/> any more.</summary>
    public static FrameUrls AfterLeaving(string transitFragment) => new(transitFragment);

    public async Task<IReadOnlyList<string>> PerformAsAsync(Actor actor)
    {
        DateTime deadline = DateTime.UtcNow.AddMilliseconds(actor.Settings.Timeouts.DefaultElementTimeoutMs);
        while (true)
        {
            var urls = actor.Page.Frames
                .Where(f => f != actor.Page.MainFrame)
                .Select(f => f.Url)
                .Where(u => !string.IsNullOrEmpty(u) && u != "about:blank")
                .ToList();

            bool inTransit = _transit is not null
                             && urls.Any(u => u.Contains(_transit, StringComparison.OrdinalIgnoreCase));
            if (!inTransit || DateTime.UtcNow >= deadline)
                return urls;

            // Polling is the only option: frame navigations raise no single awaitable event here.
            await Task.Delay(250);
        }
    }
}
