# Backend API Instructions (`api/`)

> **Rule:** The user's direct prompt overrides these instructions. Update this file whenever database schemas, integrations, architectural patterns, or implemented endpoints/features are added to `api/`.

## Tech Stack & Core Libraries

- **Framework:** C#, ASP.NET Core Web API.
- **Database & ORM:** PostgreSQL with Entity Framework Core (`Npgsql`).
- **API Documentation:** Swagger / OpenAPI (enabled in Development).
- **Media Storage & Auth:** Document external integrations here once configured (e.g., Cloudinary, JWT, OAuth).

## Architecture & Coding Conventions

- **Domain Ownership:** All pricing calculations, discounts, stock checks, promo codes, and order status transitions must live exclusively on the backend.
- **DTOs & Contracts:** Never expose EF Core database entities directly in controller responses. Always use dedicated Request/Response DTOs so Swagger accurately reflects the contract for `mobile/`.
- **JSON Serialization:** Keep default `camelCase` serialization.
- **Error Handling:** Return standard `ProblemDetails` (`Results.Problem` / `ValidationProblem` / `IExceptionHandler`) for all validation, not-found, and business rule errors.
- **Database Migrations:** Whenever EF Core entities or configurations change, create a descriptive migration (`dotnet ef migrations add <MigrationName>`).

## Implemented Features Log

> *Instruction for AI:* When you finish implementing a new domain module, controller, or integration, document its endpoints, entities, and key business rules below.

- *(No features documented yet — add entries here as modules are built, e.g., Auth, Products, Orders, etc.)*
