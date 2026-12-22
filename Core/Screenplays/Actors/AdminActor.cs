using Microsoft.Playwright;
using WebAppTest.Config;
using WebAppTest.Core.Navigation;
using WebAppTest.Core.Screenplays.Abstractions;

namespace WebAppTest.Core.Screenplays.Actors;

/// <summary>Admin persona. Navigates to the derived admin portal URL.</summary>
public sealed class AdminActor : Actor
{
    public AdminActor(IPage page, TestSettings settings)
        : base(page, settings, settings.Credentials.Admin)
    {
    }

    public override string PortalUrl => Settings.AdminUrl;

    public override PortalRole Portal => PortalRole.Admin;
}