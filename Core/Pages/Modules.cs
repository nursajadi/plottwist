namespace WebAppTest.Core.Pages;

/// <summary>
/// Application modules. The key equals the folder name under Core/Pages
/// (Core/Pages/{module}/{admin|client}/...). Add your own modules here.
///
/// ماژول‌های سامانه. کلید برابر نام پوشه زیر Core/Pages است؛ ماژول‌های خودتان را اضافه کنید.
/// </summary>
public static class Modules
{
    public const string Generic = "generic";

    private static readonly Dictionary<string, string> _displayNames = new(StringComparer.OrdinalIgnoreCase)
    {
        [Generic] = "General | عمومی",
    };

    /// <summary>Name used in reports; falls back to the key. | نام نمایشی در گزارش‌ها.</summary>
    public static string DisplayName(string module)
        => _displayNames.TryGetValue(module, out string? name) ? name : module;
}
