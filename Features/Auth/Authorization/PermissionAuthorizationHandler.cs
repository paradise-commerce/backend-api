using Api.Features.Auth.Entities;
using Api.Features.Auth.Services;
using Api.Shared.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

namespace Api.Features.Auth.Authorization;

/// <summary>
/// Evaluates <see cref="PermissionRequirement"/> against Identity roles and live AspNetUserClaims.
/// SuperAdmin bypasses all checks; Admin bypasses operational checks (except AdminsManage/SystemConfig).
/// </summary>
internal sealed class PermissionAuthorizationHandler(
    ICurrentUser currentUser,
    UserManager<User> userManager,
    IUserSecurityStateCache securityStateCache) : AuthorizationHandler<PermissionRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        var userId = currentUser.UserId;
        if (!userId.HasValue)
        {
            return;
        }

        var state = await securityStateCache.GetOrLoadAsync(userId.Value);
        if (state is null || !state.IsEffectivelyActive(DateTimeOffset.UtcNow))
        {
            return;
        }

        if (state.Roles.Contains(Roles.SuperAdmin, StringComparer.OrdinalIgnoreCase))
        {
            context.Succeed(requirement);
            return;
        }

        if (state.Roles.Contains(Roles.Admin, StringComparer.OrdinalIgnoreCase) &&
            requirement.Permission is not Permissions.AdminsManage and not Permissions.SystemConfig)
        {
            context.Succeed(requirement);
            return;
        }

        var user = await userManager.FindByIdAsync(userId.Value.ToString());
        if (user is null)
        {
            return;
        }

        var claims = await userManager.GetClaimsAsync(user);
        var hasPermission = claims.Any(c =>
            c.Type == Permissions.ClaimType &&
            string.Equals(c.Value, requirement.Permission, StringComparison.OrdinalIgnoreCase));

        if (hasPermission)
        {
            context.Succeed(requirement);
        }
    }
}
