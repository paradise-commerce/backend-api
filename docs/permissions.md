# Roles, Permissions & Access Control

> **Tracked in git** — single source of truth for RBAC roles, customizable `Manager` permissions, and real-time access revocation.

## 1. Roles

Stored via **ASP.NET Core Identity** (`IdentityRole<Guid>` / `AspNetRoles`, `AspNetUserRoles`):

| Role | Summary | Default Assigned On |
| :--- | :--- | :--- |
| `SuperAdmin` | Full system access, manages `Admin`s, roles, global config, and emergency bans | Startup seeder (from `.env` / `Seed:SuperAdmin:*`) |
| `Admin` | Manages marketplace operations, `Manager` accounts & permissions, real-time bans, catalog, orders | Assigned by `SuperAdmin` |
| `Manager` | Operational staff with **explicit, granular permissions** (no implicit broad access) | Assigned by `SuperAdmin` / `Admin` |
| `User` | Authenticated customer (cart sync, favorites, checkout, orders, profile, reviews) | Default on register / OAuth sign-in |

> **Anonymous / guest policy:** Unauthenticated users may browse public catalog/categories/drops/currencies and assemble a cart **on device only**. Placing orders, viewing order history, managing favorites/profile, or calling protected endpoints requires an authenticated account (`User`).

## 2. Granular `Manager` Permissions Catalog

Permissions use `<domain>.<action>` constants stored in a `permissions` / `role_permissions` / `user_permissions` schema (or Identity role/user claims — final storage confirmed at implementation).

`SuperAdmin` and `Admin` hold all operational permissions by default (only `SuperAdmin` holds `admins.manage` and `system.config`).

### Catalog & Inventory
| Permission Key | Description |
| :--- | :--- |
| `catalog.products.read` | View products, drafts/inactive items, variants, and prices |
| `catalog.products.create` | Create new products and color variants |
| `catalog.products.update` | Edit product details, images, prices, active flag |
| `catalog.products.delete` | Archive / delete products |
| `catalog.stock.read` | View SKU stock and reserved quantities |
| `catalog.stock.update` | Adjust stock quantities (restock, corrections) |
| `catalog.categories.manage` | Create, edit, reorder, toggle `ShowOnHome` on categories |
| `catalog.drops.manage` | Create, edit, activate/schedule drops and assign products |

### Orders & Fulfillment
| Permission Key | Description |
| :--- | :--- |
| `orders.read` | View customer orders and status history |
| `orders.status.update` | Transition order statuses (`Paid` → `Processing` → `Shipped` → `Delivered` / `Cancelled`) |
| `orders.tracking.create` | Pre-create carrier tracking numbers (TTN/EN) and attach to orders |
| `orders.returns.manage` | Review, approve, reject, and complete return requests |
| `orders.payments.read` | View payment attempts and statuses |

### Customers & Support
| Permission Key | Description |
| :--- | :--- |
| `users.read` | Search/view customer profiles and order history for support |
| `users.ban` | Suspend/ban or unban `User` accounts in real time |
| `users.notes.manage` | Add internal support notes (planned) |

### Marketing, Content & Analytics
| Permission Key | Description |
| :--- | :--- |
| `promos.manage` | Create, edit, disable promo codes |
| `reviews.moderate` | Approve, hide, or delete product reviews |
| `gift_certificates.manage` | Issue, inspect, deactivate gift certificates |
| `analytics.read` | View sales, product, and operational analytics dashboards |

### Administration & Security (Restricted)
| Permission Key | Description | Allowed Roles |
| :--- | :--- | :--- |
| `managers.manage` | Create/revoke `Manager` role and assign/remove granular permissions | `SuperAdmin`, `Admin` |
| `managers.ban` | Suspend/ban `Manager` accounts in real time | `SuperAdmin`, `Admin` |
| `audit_log.read` | View admin/manager action audit trail | `SuperAdmin`, `Admin` |
| `admins.manage` | Promote/demote `Admin` accounts and ban `Admin`s | `SuperAdmin` only |
| `system.config` | Manage system-wide settings & delivery provider credentials | `SuperAdmin` only |

## 3. Real-Time Ban & Access Revocation

**Requirement:** `Admin` (for `User` / `Manager`) and `SuperAdmin` (for anyone except self) must be able to **immediately** ban an account or revoke `Manager` permissions — even while a JWT access token is still unexpired.

### Design
1. **State on `ApplicationUser`:**
   - `IsActive` (`bool`, default `true`)
   - `BannedAtUtc` (`DateTime?`), `BanReason` (`string?`), `BannedByUserId` (`Guid?`)
   - Identity's built-in `SecurityStamp` (rotated on ban, password change, role change, permission revocation) and `LockoutEnd`
2. **Enforcement (`JwtBearerEvents.OnTokenValidated`):**
   - Access tokens include `sub` and `sst` (`SecurityStamp`) claims (or version counter).
   - On every authenticated request, check a short-lived cache entry (`IMemoryCache`, e.g. 15–60 s TTL, **explicitly evicted immediately** when an admin bans a user or changes roles/permissions).
   - Reject with `401 Unauthorized` / `403 Forbidden` (`account_suspended` / `permissions_changed`) if `IsActive == false` or `SecurityStamp` mismatches.
3. **Token Revocation:**
   - Banning/revoking also revokes all active rows in `refresh_tokens` so no new access tokens can be minted.
4. **Privilege Guardrails:**
   - `Admin` cannot ban/modify `SuperAdmin` or other `Admin`s.
   - No user can ban themselves or remove their own `SuperAdmin` role.
   - Every ban, unban, role change, and permission change writes to `admin_audit_logs` (who, target, action, reason, timestamp).

## 4. Implementation Status

- [ ] Migrate `Features/Auth/` to ASP.NET Core Identity (`ApplicationUser : IdentityUser<Guid>`, `IdentityRole<Guid>`)
- [ ] Add permission entity/claim mapping + `IAuthorizationHandler` / `[RequirePermission("...")]` policy provider
- [ ] Implement `JwtBearerEvents.OnTokenValidated` real-time ban / `SecurityStamp` check + cache eviction
- [ ] Add audit log table for role, permission, and ban actions
- [ ] Add admin endpoints (see `dev_env/admin-panel-plan.md`)

## 5. Open Decisions

- **Permission storage:** Dedicated `user_permissions` table (flexible, queryable, supports custom presets) vs `AspNetUserClaims` (`permission` claim type, zero extra tables).
- **Multi-vendor / Seller role:** If this evolves into a multi-seller marketplace later, add a `Seller` role scoped by `StoreId` / `SellerId` row-level filters.
- **Permission presets (templates):** e.g., *Support Agent*, *Warehouse Manager*, *Content Manager* to speed up onboarding.
