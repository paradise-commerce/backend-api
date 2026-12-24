# Backend API Instructions (`api/`)

> **Rule:** The user's direct prompt is always the highest source of truth, followed by these `AGENTS.md` instructions.

## Project Overview

This is a **standalone repository** for the backend REST API (api) of a monobrand clothing & fashion e-commerce mobile application (Sinsay-like) built for Android and iOS.
- **Role in System**: Single source of truth (**contract owner**) for all business logic, validation, calculations, state transitions, DTOs, and Swagger/OpenAPI specifications consumed by the **separate mobile client repository** (Expo / React Native / TypeScript).

## AI Execution & Token Optimization Workflow

- **Plan Before Coding:** Before creating or modifying any feature module (`Features/<FeatureName>/`), always begin with a concise text plan. List the files to be created or changed (`Entities/`, `Dtos/`, `Services/`, `Controllers/`, `<FeatureName>Module.cs`, migrations) with a single-line summary of each file's responsibility. **Do not generate code until the user explicitly approves the plan.**
- **Single-Pass Generation:** Once the plan is approved, generate all planned files, register the module, and update `AGENTS.md` in a single continuous execution cycle without mid-task pauses.
- **Concise Completion Summary:** After generating the code, output only a brief bulleted list of created/modified files and key reminders (e.g., pending EF Core migration commands). Do not write line-by-line code explanations unless explicitly requested.

## Living Documentation Rules

- **Self-Updating Documentation:** AI agents are encouraged and expected to update this `AGENTS.md` whenever architectural decisions change, new libraries, database schemas, or integrations are introduced, or important conventions are established.
- **Tracking Implemented Features:** Do not list planned or hypothetical features as completed. Whenever a feature module, integration, or endpoint is implemented, document its actual behavior, domain rules, folder path, and key endpoints/entities inside the **Implemented Features Log** below.

## Tech Stack & Core Libraries

- **Framework:** C#, ASP.NET Core Web API (`.NET 10`, `net10.0`, Controllers).
- **Database & ORM:** PostgreSQL with Entity Framework Core (`Npgsql.EntityFrameworkCore.PostgreSQL`), configured via `AppDbContext` and `AuditableEntitySaveChangesInterceptor` in `Shared/Persistence/`.
- **API Documentation:** ASP.NET Core OpenAPI (`Microsoft.AspNetCore.OpenApi`) / Swagger (enabled in Development; consumed by `mobile/` via `openapi-typescript`).
- **Media Storage & Auth:** ASP.NET Core Identity (`Microsoft.AspNetCore.Identity.EntityFrameworkCore` via `AddIdentityCore<User>`), JWT Bearer (`Microsoft.AspNetCore.Authentication.JwtBearer`), Google ID token verification (`Google.Apis.Auth`), Apple ID token verification via OpenID Connect JWKS (`Microsoft.IdentityModel.Protocols.OpenIdConnect`), official Gmail API v1 (`Google.Apis.Gmail.v1`) for email verification, and Cloudinary media storage (`CloudinaryDotNet` via `Shared/Storage/CloudinaryMediaStorageService.cs`).

## Architecture & Directory Structure

- **Thin Entry Point (`Program.cs`):** Keep `Program.cs` minimal — it should primarily wire shared services (`AddSharedServices`), feature modules (`AddFeatureModules`), OpenAPI, middleware (`UseSharedPipeline`), and map controllers without embedding domain logic or endpoint handlers.
- **Shared Layer (`Shared/`):** Place cross-cutting and reusable building blocks here:
  - `Shared/Api/` — Base `ApiControllerBase`, global `GlobalExceptionHandler` (`IExceptionHandler`) returning RFC 7807 `ProblemDetails`, and shared HTTP/pagination contracts.
  - `Shared/Domain/` — Shared base entity types (`BaseEntity`, `AuditableEntity`) and domain exception primitives (`DomainException`, `NotFoundException`, `ConflictException`, `BusinessRuleException`).
  - `Shared/Extensions/` — `SharedServiceCollectionExtensions` (`AddSharedServices`, `UseSharedPipeline`) for registering cross-cutting services and middleware.
  - `Shared/Persistence/` — EF Core `AppDbContext`, shared model configurations, interceptors, and database migrations.
  - `Shared/Storage/` — Abstractions and adapters for external media/file storage (e.g., product images, swappable between local storage and Cloudinary/S3).
- **Feature Modules (`Features/<FeatureName>/`):** Keep domain logic, entities, DTOs, services, controllers, and DI registration isolated per vertical feature module (`Auth`, `Catalog`, `Cart`, `Favorites`, `Orders`, `Profile`, `Health`) to avoid merge conflicts and maintain clean boundaries:
  - `<FeatureName>Module.cs` — Feature DI extension (`Add<FeatureName>Module`) invoked from `Features/FeatureModulesExtensions.cs`.
  - `Controllers/` — Thin `[ApiController]` classes inheriting from `ApiControllerBase`, responsible only for routing, HTTP metadata, and delegating to services.
  - `Dtos/` — Dedicated Request/Response DTO `record`s so OpenAPI/Swagger accurately reflects the contract for `mobile/`.
  - `Services/` — Feature business logic, pricing/discount calculations, stock validation, and state transitions.
  - `Entities/` — Feature-owned EF Core entities and `IEntityTypeConfiguration<T>` mappings.
  - **Cross-Feature Data Access & Entities:** Use the classic shared `AppDbContext` with standard EF Core navigation properties across related entities (e.g., referencing `Catalog` `Product` / product variants from `Favorites`, `Cart`, or `Orders` entities) for simpler queries and less boilerplate, while keeping business logic, services, and controllers isolated per feature module (avoid tight coupling between feature `Services/` and `Controllers/`).

## API Contract & Data Rules

- **Separation of Concerns & Domain Ownership:** All business logic, validation, pricing calculations, discounts, stock checks, promo codes, and order status transitions must live exclusively on the backend (`api/`). The mobile client focuses only on UI/UX, client state, caching, and API consumption.
- **DTOs & Contracts:** Backend DTOs and Swagger/OpenAPI specifications define all data structures for `mobile/`. Never expose EF Core database entities directly in controller responses. Always use dedicated Request/Response DTOs in `Features/<FeatureName>/Dtos/` so OpenAPI/Swagger accurately reflects the contract.
- **Naming Conventions:** Keep ASP.NET Core's default `camelCase` JSON serialization to match the generated TypeScript types in `mobile/` without manual case mappers.
- **Error Handling:** Return standard RFC 7807 `ProblemDetails` (`Problem(...)`, `ValidationProblem(...)`, or throwing `DomainException` handled by `GlobalExceptionHandler`) for all validation, not-found, and business rule errors.
- **Localization & Currency:** Default to Ukrainian (`uk-UA`) and `UAH` (₴ / ISO 4217 `"UAH"`). Never hardcode UI strings or currency symbols inside business logic.
- **Database Migrations:** Whenever EF Core entities or configurations change, create a descriptive migration (`dotnet ef migrations add <MigrationName>`).

## Code Style & Formatting

- **Namespaces & Types:**
  - Use file-scoped namespaces (`namespace Api.Features.Catalog.Controllers;`) and keep one primary public type per file matching the filename.
  - Prefer immutable `sealed record` types for Request/Response DTOs.
- **Controllers & Services:**
  - Inherit feature controllers from `ApiControllerBase`, use explicit route prefixes (`[Route("api/<feature>")]`), and annotate actions with `[ProducesResponseType]` attributes for accurate OpenAPI schema generation.
  - Keep controller actions thin; move validation rules, calculations, and persistence calls into feature services.
- **Commit Messages:** Follow Conventional Commits (`feat:`, `fix:`, `docs:`, `chore:`, `refactor:`). If a commit includes multiple or large changes, leave a blank line after the subject header and list the key changes as bullet points (`- ...`).

## Development Workflow

- **Running Backend:** Navigate to `api/` and run `dotnet watch run` (Swagger UI / OpenAPI is enabled in Development).
- **Local Networking Note:** When physical devices or Android emulators connect to this API, clients must use the machine's LAN IP (`http://192.168.x.x:<port>`) or `10.0.2.2` (Android Emulator) instead of `localhost`.

## Implemented Features Log

> *Instruction for AI:* When you finish implementing a new feature module, integration, or endpoint, document its folder path, key endpoints/entities, and important server-side rules below.

- **Shared Infrastructure (`Shared/`):** Configured `BaseEntity` and `AuditableEntity` (`Shared/Domain/BaseEntity.cs`), `DomainException` hierarchy (`NotFoundException`, `ConflictException`, `BusinessRuleException`, `UnauthorizedException`, `ForbiddenException` in `Shared/Domain/DomainException.cs`), `GlobalExceptionHandler` (`Shared/Api/GlobalExceptionHandler.cs`) mapping domain and unhandled exceptions to RFC 7807 `ProblemDetails` with optional `errorCode` extension, `ApiControllerBase` (`Shared/Api/ApiControllerBase.cs`), `Shared/Auth/` contracts (`ICurrentUser`, `CurrentUser`, `IGuestSessionResolver`, `IGuestSessionMergeHandler`), `Shared/Persistence/` (`AppDbContext`, `AuditableEntitySaveChangesInterceptor`, `DatabaseSeeder` / `BogusCatalogGenerator`, `JsonbPropertyExtensions`, and migrations `InitialAuth`, `AddCatalogModule`, `RemoveProductSortOrderAndIsFeatured`, `AddDropsModule`, `AddCategoryShowOnHome`, `FlattenCategories`), `Shared/Storage/` (`IMediaStorageService`, `CloudinaryMediaStorageService`, `CloudinaryOptions`), and `Shared/Extensions/` (`SharedServiceCollectionExtensions`, `DotEnvLoader`).
- **Entry Point, CORS, Rate Limiting & Pipeline (`Program.cs`):** Added `"AllowSpecified"` CORS policy driven by `CorsOrigins` (`*` allows any origin in non-Production; semicolon-delimited origins enable credentials; **fails fast in Production** if empty or `*`) registered before `UseRateLimiter`/`UseAuthentication`/`UseAuthorization`, a global fixed-window rate limiter (`80 req/min` per IP returning RFC 7807 `429`), and `UseHttpsRedirection()` outside Development (Development runs HTTP-only on `http://0.0.0.0:5095`). Added `CloudinaryMediaStorageService` startup warning when credentials are missing, fixed Ukrainian product seed title bug in `DatabaseSeeder.cs`, and added tracked RBAC/permissions spec in `docs/permissions.md`. Developer-only notes/plans live in gitignored `dev_env/`.
- **Feature Modules Scaffolding (`Features/` & `Program.cs`):** Replaced the default `WeatherForecast` template with modular registration (`FeatureModulesExtensions.AddFeatureModules` in `Features/FeatureModulesExtensions.cs`) wired in `Program.cs` alongside `DotEnvLoader.LoadIfExists`, `AddSharedServices`, `UseSharedPipeline`, `UseAuthentication`, `UseAuthorization`, and `MapOpenApi` (Development). Scaffolded domain feature module folders (`Auth`, `Catalog`, `Cart`, `Favorites`, `Orders`, `Profile`), each with `<FeatureName>Module.cs` and `Controllers/`, `Dtos/`, `Services/`, `Entities/` subdirectories.
- **Health Check (`Features/Health/`):** Implemented `HealthModule` (`AddHealthModule`), `HealthStatusResponse` (`Features/Health/Dtos/HealthStatusResponse.cs`), and `HealthController` (`GET /api/health` returning `200 OK` with `status` and `timestampUtc`). Updated `Api.http` to target `/api/health`.
- **Auth (`Features/Auth/`):** Migrated to **ASP.NET Core Identity** (`AddIdentityCore<User>` preserving JWT Bearer default schemes, `IdentityRole<Guid>`, `UserManager<User>`, `RoleManager<IdentityRole<Guid>>`, `RequireUniqueEmail`, 15-min email confirmation tokens, lockout). Entities: `User : IdentityUser<Guid>, IAuditableEntity` (mapped to `users` table with unique filtered `PhoneNumber` index, `IsActive`, `BannedAtUtc`, `BanReason`, `BannedByUserId`), `ExternalLogin`, `RefreshToken`, `GuestSession`, `AdminAuditLog` (`admin_audit_logs`). Roles (`Roles.cs`): `SuperAdmin`, `Admin`, `Manager`, `User` (`docs/permissions.md`). Granular `Manager` permissions stored in `AspNetUserClaims` (`permission` claim) enforced via `Permissions`, `[RequirePermission]`, `PermissionPolicyProvider`, and `PermissionAuthorizationHandler`. Real-time ban/revocation enforced in `JwtBearerEvents.OnTokenValidated` via `UserSecurityStateCache` (`IsActive`, `LockoutEnd`, `SecurityStamp` claim `sst`, 30s TTL + immediate `Invalidate`). Email verification uses `IEmailVerificationService` → `GmailEmailVerificationService` (`Google.Apis.Gmail.v1`, skips with warning when `Email:Gmail:*` unset). Endpoints (`[Route("api/auth")]`): `POST register` (duplicate email + phone check, assigns `User` role, sends confirmation email), `POST login`, `POST oauth/google`, `POST oauth/apple`, `POST refresh`, `POST logout`, `POST logout-all` (rotates `SecurityStamp`), `GET me` (returns `roles`, `permissions`, `isActive`), `POST change-password` (rotates `SecurityStamp`), `POST confirm-email`, `POST resend-confirmation`, `POST guest`, and `POST guest/merge`. Startup seeding in `Shared/Persistence/IdentitySeeder.cs` seeds roles and optional `SuperAdmin` from `Seed:SuperAdmin:*` config (skipped in `Testing` env). Migration: `MigrateToAspNetIdentity`.
- **Tests (`tests/Api.Tests/`):** Added xUnit + `Microsoft.AspNetCore.Mvc.Testing` project to `Api.slnx` (excluded from `Api.csproj` globs). `ApiWebApplicationFactory` runs in `Testing` environment (skips startup seeding & hosted services) with `HealthEndpointTests` and `AuthRbacTests`.
- **Currencies (`Features/Currencies/`):** Implemented `CurrenciesModule` (`AddCurrenciesModule` registering `ExchangeRateOptions`, `NbuExchangeRateProvider` via `HttpClient`, `IExchangeRateSyncService`, `ICurrencyService`, and `ExchangeRateSyncBackgroundService`). Entity in `Features/Currencies/Entities/`: `ExchangeRate` (`BaseCurrency` UAH rates synced periodically from the NBU public API). Endpoint in `CurrenciesController` (`[Route("api/currencies")]`): `GET /` (returns supported currencies, symbols, and live exchange rates). Currency conversion reads the optional `X-Currency` request header and defaults to `Currencies:BaseCurrency` (`BASE_CURRENCY` / `CURRENCIES__BASECURRENCY` in `.env`, defaulting to `UAH`).
- **Categories (`Features/Categories/`):** Implemented `CategoriesModule` (`AddCategoriesModule` registering `ICategoriesService`). Entity in `Features/Categories/Entities/`: `Category` (flat structure with `ImageUrl` and `ShowOnHome`, no `ParentId` nesting; configured in `CategoryConfiguration`). DTO in `Features/Categories/Dtos/`: `CategoryDto`. Endpoint in `CategoriesController` (`[Route("api/categories")]`): `GET /` (flat list of active categories with optional `showOnHome` filter).
- **Drops (`Features/Drops/`):** Implemented `DropsModule` (`AddDropsModule` registering `IDropsService`). Entities in `Features/Drops/Entities/`: `Drop` and `ProductDrop` (many-to-many join with `Product`). DTO in `Features/Drops/Dtos/`: `DropDto`. Endpoints in `DropsController` (`[Route("api/drops")]`): `GET /` (active drops ordered by `ReleaseDateUtc` desc), `GET /current` (latest active drop by `ReleaseDateUtc` desc), and `GET /{idOrSlug}`.
- **Catalog (`Features/Catalog/`):** Implemented `CatalogModule` (`AddCatalogModule` registering `ICatalogService` and `IBestSellersStrategy` → `RandomCurrentDropBestSellersStrategy`). Entities in `Features/Catalog/Entities/`: `Product`, `ProductCategory`, `ProductPrice` (dedicated base-currency price table), `ProductColorVariant` (with gallery `Images`), and `ProductStockItem` (size, SKU, barcode, stock & reserved quantities). Endpoints in `CatalogController` (`[Route("api/catalog")]`): `GET products` (filtering by `categoryId`/`categorySlug`/`categories` array with AND logic, drop, search, sizes, colors, price range, `inStockOnly`, and sorting), `GET products/best-sellers` (swappable `IBestSellersStrategy`, currently random products from the current active drop with random catalog fallback, product IDs cached in `IMemoryCache` for 20 minutes), `GET products/{idOrSlug}`, `GET products/{idOrSlug}/price`, and `GET prices` (lightweight price-only lookup for currency switching).