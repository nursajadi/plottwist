using Microsoft.Playwright;
using WebAppTest.Config;
using WebAppTest.Core.Navigation;
using WebAppTest.Core.Screenplays.Abstractions;

namespace WebAppTest.Core.Screenplays.Actors;

/// <summary>Client persona. Navigates to the base (client) portal URL.</summary>
public sealed class ClientActor : Actor
{
    public ClientActor(IPage page, TestSettings settings)
        : base(page, settings, settings.Credentials.Client)
    {
    }

    public override string PortalUrl => Settings.ClientUrl;

    public override PortalRole Portal => PortalRole.Client;
}