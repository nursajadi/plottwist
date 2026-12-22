# WebAppTest

[![build](https://github.com/nursajadi/plottwist/actions/workflows/build.yml/badge.svg)](https://github.com/nursajadi/plottwist/actions/workflows/build.yml)

**Playwright .NET UI test automation starter: Page Object Model + Screenplay, with xUnit v3.**

> 🚧 **Under development | در حال توسعه**

[English](#english) · [فارسی](#فارسی)

## English

An end-to-end UI test template for web applications with two portals (admin and client). It was built against an Angular + ng-zorro (Ant Design) UI. The included pages are **examples only**: adapt the selectors, routes and URL to your own application.

### Architecture

Several approaches, customised for maintainability and extensibility as technical requirements keep changing:

- **Page Object Model:** pages hold only locators and routes.
- **Screenplay:** actors perform tasks made of small interactions.
- **BDD style:** tests read as Given / When / Then. No Gherkin or Cucumber.
- **Data-driven:** one smoke scenario runs for every discovered page.

Background reading: [Playwright Test Automation: POM, BDD & DDT Architectures](https://senanurkorkmaz.medium.com/playwright-test-automation-pom-bdd-ddt-architectures-96d41d8b2f5f) by Senanur Korkmaz.

### Quick start

Requires the .NET 9 SDK (or newer), PowerShell 7 and Microsoft Edge.

```bash
cp Config/appsettings.local.example.json Config/appsettings.local.json   # add test credentials
dotnet build
pwsh bin/Debug/net9.0/playwright.ps1 install ffmpeg
```

Set `BaseUrl` in `Config/appsettings.json`, then run `dotnet test`, or only smoke tests with `dotnet test --filter-trait "Category=Smoke"`.

### Make it yours

1. Update the selectors in `Core/Pages/generic/admin/loginPage.cs`.
2. Update routes in `Core/Navigation/AppRoutes.cs`.
3. Copy a dashboard page to add your own, and register new modules in `Core/Pages/Modules.cs`.

**Status:** generic Create / Update / Delete tasks and an example scenario are under development and have not been run against a real application. No demo application is included. Some test messages and reports are still in Persian.

More: [Project overview](PROJECT_OVERVIEW.md) · [Tester guide](TESTER_GUIDE.md)

## فارسی

<div dir="rtl">

قالبی برای تست خودکار رابط کاربری (End-to-End) برنامه‌های وب با دو پرتال ادمین و کاربر. صفحه‌های داخل مخزن **فقط نمونه** هستند؛ انتخاب‌گرها، مسیرها و آدرس را مطابق سامانه‌ی خودتان تنظیم کنید.

### معماری

ترکیبی از چند روش که برای نگهداری و توسعه‌پذیری در برابر نیازهای همیشه درحال تغییر فنی شخصی‌سازی شده است:

- **Page Object Model:** هر صفحه فقط locator و مسیر دارد.
- **Screenplay:** بازیگرها وظیفه‌هایی متشکل از تعامل‌های کوچک را انجام می‌دهند.
- **سبک BDD:** تست‌ها به شکل سناریو خوانده می‌شوند (بدون Gherkin).
- **تست داده‌محور:** یک سناریوی Smoke برای همه‌ی صفحات اجرا می‌شود.

**وضعیت:** وظیفه‌های CRUD و سناریوی نمونه‌ی آن در حال توسعه‌اند و روی سامانه‌ی واقعی اجرا نشده‌اند. برنامه‌ی دمو ندارد.

دستورهای راه‌اندازی در بخش انگلیسی آمده است. راهنماهای کامل‌تر: [PROJECT_OVERVIEW.md](PROJECT_OVERVIEW.md) و [TESTER_GUIDE.md](TESTER_GUIDE.md).

</div>

## Keywords | کلمات کلیدی

playwright, dotnet, csharp, xunit, ui-testing, e2e-testing, test-automation, page-object-model, screenplay-pattern, bdd, data-driven-testing, angular, ng-zorro, smoke-testing, rtl, تست خودکار, اتوماسیون تست, تست رابط کاربری
