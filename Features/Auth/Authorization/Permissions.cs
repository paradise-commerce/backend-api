namespace Api.Features.Auth.Authorization;

/// <summary>
/// Granular permission keys stored in AspNetUserClaims (<see cref="ClaimType"/>).
/// Keep in sync with docs/permissions.md.
/// </summary>
public static class Permissions
{
    public const string ClaimType = "permission";

    public const string CatalogProductsRead = "catalog.products.read";
    public const string CatalogProductsCreate = "catalog.products.create";
    public const string CatalogProductsUpdate = "catalog.products.update";
    public const string CatalogProductsDelete = "catalog.products.delete";
    public const string CatalogStockRead = "catalog.stock.read";
    public const string CatalogStockUpdate = "catalog.stock.update";
    public const string CatalogCategoriesManage = "catalog.categories.manage";
    public const string CatalogDropsManage = "catalog.drops.manage";

    public const string OrdersRead = "orders.read";
    public const string OrdersStatusUpdate = "orders.status.update";
    public const string OrdersTrackingCreate = "orders.tracking.create";
    public const string OrdersReturnsManage = "orders.returns.manage";
    public const string OrdersPaymentsRead = "orders.payments.read";

    public const string UsersRead = "users.read";
    public const string UsersBan = "users.ban";
    public const string UsersNotesManage = "users.notes.manage";

    public const string PromosManage = "promos.manage";
    public const string ReviewsModerate = "reviews.moderate";
    public const string GiftCertificatesManage = "gift_certificates.manage";
    public const string AnalyticsRead = "analytics.read";

    public const string ManagersManage = "managers.manage";
    public const string ManagersBan = "managers.ban";
    public const string AuditLogRead = "audit_log.read";
    public const string AdminsManage = "admins.manage";
    public const string SystemConfig = "system.config";

    public static readonly IReadOnlyList<string> All =
    [
        CatalogProductsRead,
        CatalogProductsCreate,
        CatalogProductsUpdate,
        CatalogProductsDelete,
        CatalogStockRead,
        CatalogStockUpdate,
        CatalogCategoriesManage,
        CatalogDropsManage,
        OrdersRead,
        OrdersStatusUpdate,
        OrdersTrackingCreate,
        OrdersReturnsManage,
        OrdersPaymentsRead,
        UsersRead,
        UsersBan,
        UsersNotesManage,
        PromosManage,
        ReviewsModerate,
        GiftCertificatesManage,
        AnalyticsRead,
        ManagersManage,
        ManagersBan,
        AuditLogRead,
        AdminsManage,
        SystemConfig
    ];
}
