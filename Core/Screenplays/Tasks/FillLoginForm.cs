using WebAppTest.Core.Pages;
using WebAppTest.Core.Screenplays.Abstractions;
using WebAppTest.Core.Screenplays.Interactions;

namespace WebAppTest.Core.Screenplays.Tasks;

/// <summary>
/// Business task: type a username/password into the login form WITHOUT submitting.
/// Used on its own for "the form must not be submittable" scenarios, and by <see cref="LoginTask"/>.
/// </summary>
public sealed class FillLoginForm : ITask
{
    private readonly string _username;
    private readonly string _password;

    private FillLoginForm(string username, string password)
    {
        _username = username;
        _password = password;
    }

    public static FillLoginForm With(string username, string password) => new(username, password);

    public async Task PerformAsAsync(Actor actor)
    {
        var loginPage = new LoginPage(actor.Page);

        await actor.PerformsAsync(FillField.With(loginPage.UsernameField, _username));
        await actor.PerformsAsync(FillField.With(loginPage.PasswordField, _password));
    }
}
