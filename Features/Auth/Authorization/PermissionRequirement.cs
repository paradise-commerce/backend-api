using Microsoft.AspNetCore.Authorization;

namespace Api.Features.Auth.Authorization;

public sealed class PermissionRequirement(string permission) : IAuthorizationRequirement
{
    public string Permission { get; } = permission;
}
