# Project overview | نمای کلی پروژه

> Under development | در حال توسعه

## Layers | لایه‌ها

Spec → Screen / Actor → Task → Interaction → Playwright

| Folder | English | فارسی |
|---|---|---|
| `Config/` | Settings; `BaseUrl` is the only address | تنظیمات؛ آدرس فقط در `BaseUrl` |
| `Core/Navigation/` | Shared routes and portal roles | مسیرهای مشترک و نقش پرتال |
| `Core/Pages/` | Locators only; `[AppPage]` declares a page | فقط locator؛ معرفی صفحه با `[AppPage]` |
| `Core/Screenplays/` | Actors, tasks, interactions | بازیگرها، وظیفه‌ها، تعامل‌ها |
| `specs/` | Login, smoke and CRUD scenarios, infrastructure | سناریوها و زیرساخت |

## Rules | قواعد

- Pages have no behaviour. | صفحه‌ها رفتار ندارند.
- Tasks are composed of interactions and do not call Playwright directly. | وظیفه‌ها مستقیم Playwright صدا نمی‌زنند.

## Infrastructure | زیرساخت

- One browser per test class, one isolated context per actor. | هر کلاس یک مرورگر، هر بازیگر یک context جدا.
- Login sessions are saved per role and renewed when the token is about to expire. | سشن هر نقش ذخیره و نزدیک انقضا تازه می‌شود.
- On failure: screenshot, trace, video, HAR and logs in `TestResults/artifacts`. | هنگام شکست، خروجی‌ها آنجا ذخیره می‌شوند.
- Smoke: one row per page, split over 6 parallel classes; report in `TestResults/reports`. | هر صفحه یک ردیف، در ۶ کلاس موازی.

## Status | وضعیت

| Part | Status |
|---|---|
| Login specs, page smoke | Implemented, adapt to your app · پیاده‌شده |
| CRUD tasks | Under development, not run against a real app · در حال توسعه |
| Demo application | Not included · ندارد |
