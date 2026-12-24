using Api.Features.Auth.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;

namespace Api.Features.Auth.Services;

internal sealed class UserSecurityStateCache(
    IMemoryCache memoryCache,
    IServiceScopeFactory scopeFactory) : IUserSecurityStateCache
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromSeconds(30);

    public async Task<UserSecurityState?> GetOrLoadAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var key = BuildCacheKey(userId);
        if (memoryCache.TryGetValue(key, out UserSecurityState? cached))
        {
            return cached;
        }

        using var scope = scopeFactory.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();

        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            memoryCache.Set<UserSecurityState?>(key, null, TimeSpan.FromSeconds(10));
            return null;
        }

        var roles = await userManager.GetRolesAsync(user);
        var state = new UserSecurityState(
            IsActive: user.IsActive,
            SecurityStamp: user.SecurityStamp ?? string.Empty,
            LockoutEnd: user.LockoutEnd,
            Roles: roles.ToArray());

        memoryCache.Set(key, state, CacheTtl);
        return state;
    }

    public void Invalidate(Guid userId) => memoryCache.Remove(BuildCacheKey(userId));

    private static string BuildCacheKey(Guid userId) => $"auth:sec-state:{userId:N}";
}
