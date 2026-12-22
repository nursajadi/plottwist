# Tester guide | راهنمای تستر

## Run | اجرا

```bash
dotnet test
dotnet test --filter-trait "Category=Smoke"
dotnet test --filter-class "*LoginSpecs"
```

Credentials go in `Config/appsettings.local.json` (git-ignored).
نام کاربری و رمز در این فایل قرار می‌گیرد و commit نمی‌شود.

## Add a page | افزودن صفحه

1. Create a class in `Core/Pages/{module}/{admin|client}/`. | کلاس صفحه را بسازید.
2. Add `[AppPage(module, portal, title, route)]` and a constructor taking `IPage`. The smoke test finds it automatically. | تست Smoke آن را خودکار پیدا می‌کند.
3. Optionally implement `IHasReadyIndicator`. | در صورت نیاز نشانه‌ی آماده‌بودن اضافه کنید.

## Add a CRUD test (under development) | افزودن تست CRUD (در حال توسعه)

1. Implement `ICrudPage` on the page (see `users.cs`). | مثل `users.cs` پیاده کنید.
2. Copy `specs/Crud/UsersCrudSpecs.cs` and remove `Skip`. | نمونه را کپی و `Skip` را بردارید.

Use a test environment: these tests change data. | فقط روی محیط تست؛ این تست‌ها داده را تغییر می‌دهند.

## Login lockout | قفل ورود

Failed-login tests can trigger a server captcha and affect later logins. | تست‌های ورود ناموفق ممکن است کپچا را فعال کنند.
