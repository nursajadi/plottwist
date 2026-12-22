using WebAppTest.Core.Pages;
using WebAppTest.Config;
using WebAppTest.Core.Screenplays.Abstractions;
using WebAppTest.Core.Screenplays.Interactions;

namespace WebAppTest.Core.Screenplays.Tasks;

/// <summary>
/// Business task: submit the login form with a given username/password.
/// Composed purely of interactions — no Playwright APIs appear here.
/// </summary>
public sealed class LoginTask : ITask
{
    private readonly string _username;
    private readonly string _password;

    private LoginTask(string username, string password)
    {
        _username = username;
        _password = password;
    }

    // ---- Expressive, business-readable factories --------------------------

    /// <summary>Explicit credentials (used by empty-field and custom scenarios).</summary>
    public static LoginTask With(string username, string password)
        => new(username, password);

    /// <summary>Logs in using the actor's own configured credentials.</summary>
    public static LoginTask WithValidCredentials(Actor actor)
        => new(actor.Credentials.Username, actor.Credentials.Password);

    /// <summary>Logs in with the deliberately-invalid credentials from config.</summary>
    public static LoginTask WithInvalidCredentials(TestSettings settings)
        => new(settings.Credentials.Invalid.Username,
               settings.Credentials.Invalid.Password);

    public async Task PerformAsAsync(Actor actor)
    {
        await actor.AttemptsToAsync(FillLoginForm.With(_username, _password));
        await actor.PerformsAsync(Click.On(new LoginPage(actor.Page).SubmitButton));
    }
}