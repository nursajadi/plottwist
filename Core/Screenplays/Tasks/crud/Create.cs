using Microsoft.Playwright;
using WebAppTest.Core.Pages;
using WebAppTest.Core.Screenplays.Abstractions;
using WebAppTest.Core.Screenplays.Interactions;

namespace WebAppTest.Core.Screenplays.Tasks.Crud;

/// <summary>
/// Opens the "add" form, fills it and saves. Under development: text fields only.
/// فرم افزودن را باز، پر و ذخیره می‌کند. در حال توسعه: فقط فیلدهای متنی.
/// </summary>
public sealed class Create : ITask
{
    private readonly ICrudPage _page;
    private readonly (ILocator Field, string Value)[] _fields;

    private Create(ICrudPage page, (ILocator Field, string Value)[] fields)
    {
        _page = page;
        _fields = fields;
    }

    public static Create In(ICrudPage page, params (ILocator Field, string Value)[] fields)
        => new(page, fields);

    public async Task PerformAsAsync(Actor actor)
    {
        await actor.PerformsAsync(Click.On(_page.AddButton));
        foreach (var (field, value) in _fields)
            await actor.PerformsAsync(FillField.With(field, value));
        await actor.PerformsAsync(Click.On(_page.SaveButton));
        // The form closing means the save was accepted. | بسته‌شدن فرم یعنی ذخیره پذیرفته شد.
        await actor.PerformsAsync(WaitForElement.ToBeHidden(_page.SaveButton));
    }
}
