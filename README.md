# PARADISE — Backend API (`api/`)

Серверна частина (REST API) для фірмового мобільного застосунку бренду вуличного одягу **PARADISE**. Забезпечує бізнес-логіку, роботу з каталогом, замовленнями, бонусами та є єдиним джерелом OpenAPI-контракту для мобільного клієнта.

---

## Технології

- **Платформа:** C#, ASP.NET Core Web API (`.NET 10` / `net10.0`, Controllers)
- **API-документація:** `Microsoft.AspNetCore.OpenApi` (`10.0.15`) — генерація OpenAPI v1 специфікації в середовищі Development
- **База даних та ORM:** PostgreSQL + Entity Framework Core (`Npgsql.EntityFrameworkCore.PostgreSQL` `10.0.0`, `AppDbContext` у `Shared/Persistence/`)
- **Автентифікація:** JWT Bearer (`Microsoft.AspNetCore.Authentication.JwtBearer`), Google ID Token (`Google.Apis.Auth`), Apple Sign-In OIDC (`Microsoft.IdentityModel.Protocols.OpenIdConnect`)
- **Зовнішні інтеграції (заплановано):** Cloudinary для медіафайлів

---

## Архітектура та структура

Проєкт побудований за модульним принципом (*Vertical Slice / Feature Modules*) із тонкою точкою входу та спільним базовим шаром:

```text
api/
├── Program.cs                        # Конфігурація DI, middleware, OpenAPI та маршрутів
├── Api.csproj                        # Конфігурація .NET 10 проєкту та залежностей
├── Api.http                          # HTTP-запити для швидкого локального тестування
├── appsettings.json                  # Базові налаштування
├── appsettings.Development.json      # Налаштування для розробки
├── Properties/
│   └── launchSettings.json           # Профіль запуску (http://localhost:5095)
├── Shared/                           # Спільна інфраструктура
│   ├── Api/                          # ApiControllerBase, GlobalExceptionHandler (RFC 7807 ProblemDetails)
│   ├── Domain/                       # BaseEntity, AuditableEntity, DomainException (NotFound, Conflict, BusinessRule)
│   ├── Extensions/                   # SharedServiceCollectionExtensions (AddSharedServices, UseSharedPipeline)
│   ├── Persistence/                  # Підготовлено під AppDbContext, конфігурації та міграції EF Core
│   └── Storage/                      # Підготовлено під абстракції медіасховища (Local / Cloudinary)
└── Features/                         # Ізольовані продуктові модулі
    ├── FeatureModulesExtensions.cs   # Реєстрація всіх модулів (AddFeatureModules)
    ├── Health/                       # GET /api/health
    ├── Auth/                         # Авторизація та реєстрація
    ├── Catalog/                      # Товари, категорії, фільтри, розміри, дропи
    ├── Cart/                         # Кошик та промокоди
    ├── Favorites/                    # Обрані товари
    ├── Orders/                       # Оформлення, трекінг і повернення замовлень
    └── Profile/                      # Профіль, бонуси та сертифікати
```

Кожен модуль у `Features/<FeatureName>/` містить власні піддиректорії `Controllers/`, `Dtos/`, `Services/`, `Entities/` та файл `<FeatureName>Module.cs`.

---

## Конвенції та контракти

- **Формат JSON:** стандартний `camelCase` без ручних маперів на клієнті.
- **DTO:** для запитів і відповідей використовуються незмінні `sealed record` у `Dtos/`, сутності БД напряму не експонуються.
- **Обробка помилок:** `GlobalExceptionHandler` перетворює доменні та непередбачені винятки на стандартні відповіді RFC 7807 `ProblemDetails` (із опційним полем `errorCode`).
- **Локалізація та валюта:** `uk-UA`, `UAH` (`₴`).

---

## Реалізовані ендпоінти

- `GET /api/health` — перевірка працездатності API (повертає `200 OK` зі статусом `status` та `timestampUtc`).
- `GET /openapi/v1.json` — OpenAPI-специфікація (доступна в режимі `Development`, використовується мобільним клієнтом для генерації TypeScript-типів).
- **Auth (`/api/auth/*`):**
  - `POST /api/auth/register` — реєстрація за email і паролем (з опційним мерджем `guestToken`)
  - `POST /api/auth/login` — вхід за email і паролем (з опційним мерджем `guestToken`)
  - `POST /api/auth/oauth/google` — вхід / реєстрація через Google ID Token
  - `POST /api/auth/oauth/apple` — вхід / реєстрація через Apple ID Token
  - `POST /api/auth/refresh` — ротація refresh-токена (з виявленням повторного використання)
  - `POST /api/auth/logout` та `POST /api/auth/logout-all` — відкликання поточної або всіх сесій
  - `GET /api/auth/me` — дані поточного авторизованого користувача
  - `POST /api/auth/change-password` — зміна або встановлення пароля
  - `POST /api/auth/guest` та `POST /api/auth/guest/merge` — створення та мердж гостьової сесії
- **Currencies (`/api/currencies`):**
  - `GET /api/currencies` — підтримувані валюти та актуальні курси НБУ (синхронізуються фоновою задачею)
- **Categories (`/api/categories`):**
  - `GET /api/categories` — дерево активних категорій / дропів
- **Drops (`/api/drops`):**
  - `GET /api/drops` — список активних дропів (відсортовано за `ReleaseDateUtc` DESC)
  - `GET /api/drops/current` — поточний активний дроп (останній за `ReleaseDateUtc` DESC серед `IsActive = true`)
  - `GET /api/drops/{idOrSlug}` — детальна інформація про дроп за `id` або `slug`
- **Catalog (`/api/catalog/*`):**
  - `GET /api/catalog/products` — пагінований список товарів із фільтраціями (категорія, дроп, пошук, розміри, кольори, діапазон цін, наявність) і сортуванням; підтримує заголовок `X-Currency`
  - `GET /api/catalog/products/best-sellers` — бестселери з кешуванням на 20 хв (поки рандомно з поточного дропу + добір із загального каталогу; стратегія винесена в `IBestSellersStrategy`); підтримує `limit` та `X-Currency`
  - `GET /api/catalog/products/{idOrSlug}` — детальна інформація про товар за `id` або `slug` (з кольорами, зображеннями, розмірами та ціною в `X-Currency`)
  - `GET /api/catalog/products/{idOrSlug}/price` та `GET /api/catalog/prices` — легковісне отримання лише цін (у т.ч. перевизначень для кольорів) при зміні валюти без повторного завантаження товарів

---

## Передумови та запуск

### Передумови
- [.NET 10 SDK](https://dotnet.microsoft.com/download)

### Встановлення та локальний запуск

```bash
cd api
dotnet restore
dotnet watch run
```

За замовчуванням (згідно з `Properties/launchSettings.json`) сервер запускається на:
- **HTTP:** `http://localhost:5095`

Для звичайного запуску без hot-reload або перевірки збірки:

```bash
dotnet run
dotnet build
```

### Робота з міграціями EF Core *(після налаштування `AppDbContext`)*

```bash
dotnet ef migrations add <MigrationName>
dotnet ef database update
```
