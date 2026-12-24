using Microsoft.AspNetCore.Authorization;

namespace Api.Features.Auth.Authorization;

/// <summary>
/// Declarative attribute gating an endpoint by a granular permission key.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class RequirePermissionAttribute : AuthorizeAttribute
{
    public const string PolicyPrefix = "permission:";

    public RequirePermissionAttribute(string permission)
        : base($"{PolicyPrefix}{permission}")
    {
    }
}
