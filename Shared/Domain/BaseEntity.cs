namespace Api.Shared.Domain;

/// <summary>
/// Base entity with a strongly-typed GUID primary key.
/// </summary>
public abstract class BaseEntity
{
    public Guid Id { get; protected set; } = Guid.NewGuid();
}

/// <summary>
/// Base entity tracking UTC creation and update timestamps.
/// </summary>
public abstract class AuditableEntity : BaseEntity
{
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }
}
