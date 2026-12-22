using WebAppTest.Core.Pages;
using WebAppTest.Core.Screenplays.Abstractions;
using WebAppTest.Core.Screenplays.Interactions;

namespace WebAppTest.Core.Screenplays.Tasks.Crud;

/// <summary>
/// Deletes the row containing a text and confirms. Under development.
/// ردیف دارای متن مشخص را حذف و تأیید می‌کند. در حال توسعه.
/// </summary>
public sealed class Delete : ITask
{
    private readonly ICrudPage _page;
    private readonly string _rowText;

    private Delete(ICrudPage page, string rowText)
    {
        _page = page;
        _rowText = rowText;
    }

    public static Delete Row(ICrudPage page, string rowText) => new(page, rowText);

    public async Task PerformAsAsync(Actor actor)
    {
        await actor.PerformsAsync(Click.On(_page.DeleteButton(_rowText)));
        await actor.PerformsAsync(Click.On(_page.ConfirmDeleteButton));
        if (!await actor.AsksForAsync(WaitUntilGone.Of(_page.Row(_rowText))))
            throw new TimeoutException($"Row '{_rowText}' is still shown after delete.");
    }
}
