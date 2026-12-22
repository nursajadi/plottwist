using Microsoft.Playwright;
using WebAppTest.Core.Pages;
using WebAppTest.Core.Screenplays.Abstractions;
using WebAppTest.Core.Screenplays.Interactions;

namespace WebAppTest.Core.Screenplays.Tasks.Crud;

/// <summary>
/// Edits the row containing a text. Under development: text fields only.
/// ردیف دارای متن مشخص را ویرایش می‌کند. در حال توسعه: فقط فیلدهای متنی.
/// </summary>
public sealed class Update : ITask
{
    private readonly ICrudPage _page;
    private readonly string _rowText;
    private readonly (ILocator Field, string Value)[] _fields;

    private Update(ICrudPage page, string rowText, (ILocator Field, string Value)[] fields)
    {
        _page = page;
        _rowText = rowText;
        _fields = fields;
    }

    public static Update Row(ICrudPage page, string rowText, params (ILocator Field, string Value)[] fields)
        => new(page, rowText, fields);

    public async Task PerformAsAsync(Actor actor)
    {
        await actor.PerformsAsync(Click.On(_page.EditButton(_rowText)));
        foreach (var (field, value) in _fields)
            await actor.PerformsAsync(FillField.With(field, value));
        await actor.PerformsAsync(Click.On(_page.SaveButton));
        await actor.PerformsAsync(WaitForElement.ToBeHidden(_page.SaveButton));
    }
}
