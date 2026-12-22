using WebAppTest.Core.Pages.Generic.Admin;
using WebAppTest.Core.Screenplays.Actors;
using WebAppTest.Core.Screenplays.Interactions;
using WebAppTest.Core.Screenplays.Tasks.Crud;
using WebAppTest.Specs.Infrastructure;
using Xunit;

namespace WebAppTest.Specs.Crud;

/// <summary>
/// EXAMPLE CRUD scenario, skipped until UsersPage matches your application. Under development.
/// سناریوی نمونه‌ی CRUD؛ تا تنظیم UsersPage اجرا نمی‌شود. در حال توسعه.
/// </summary>
public sealed class UsersCrudSpecs(PlaywrightFixture fixture) : SpecBase(fixture)
{
    [Fact(Skip = "Example: adapt UsersPage to your application, then remove Skip.")]
    public async Task Admin_can_create_update_and_delete_a_user()
    {
        AdminActor admin = await LoggedInAdminAsync();
        await admin.NavigatesToAsync<UsersPage>();
        var users = new UsersPage(admin.Page);
        string name = $"demo-{Guid.NewGuid():N}";
        string renamed = $"renamed-{Guid.NewGuid():N}";

        await admin.AttemptsToAsync(Create.In(users, (users.NameField, name)));
        await admin.PerformsAsync(WaitForElement.ToBeVisible(users.Row(name)));

        await admin.AttemptsToAsync(Update.Row(users, name, (users.NameField, renamed)));
        await admin.PerformsAsync(WaitForElement.ToBeVisible(users.Row(renamed)));

        // Delete fails by itself if the row stays. | اگر ردیف بماند، خود Delete خطا می‌دهد.
        await admin.AttemptsToAsync(Delete.Row(users, renamed));
    }
}
