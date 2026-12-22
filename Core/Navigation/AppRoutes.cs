namespace WebAppTest.Core.Navigation;

/// <summary>
/// Paths that exist under BOTH portals, relative to the portal URL
/// (<c>Settings.AdminUrl</c> or <c>Settings.ClientUrl</c>), used by the infrastructure itself.
///
/// A page's own route is NOT added here: it is declared once, on the page class, with
/// <c>[AppPage(..., route)]</c>. Only the host (<c>BaseUrl</c>) lives in configuration.
/// </summary>
public static class AppRoutes
{
    public const string Login = "/auth/login";
    public const string Dashboard = "/dashboard/workspace";

    /// <summary>
    /// Legacy system embedded in iframes on many admin pages. It signs in through
    /// <see cref="LegacySsoStep"/> and, when that works, lands on the requested legacy page.
    /// Ending on <see cref="LegacyLogin"/> means the hand-over failed.
    /// </summary>
    public const string LegacyLogin = "/old-admin/login";

    /// <summary>
    /// Where the app sends a user who already has the maximum number of active sessions (20 in
    /// 8.4.0). Every test login opens a session, so frequent runs can fill this up.
    /// </summary>
    public const string SessionsCapacityFull = "/sessions?capacity=full";
    public const string LegacySsoStep = "/login/ExternalLogin";
}
