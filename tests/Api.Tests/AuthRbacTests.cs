using Api.Features.Auth.Authorization;
using Api.Features.Auth.Services;
using Xunit;

namespace Api.Tests;

public sealed class AuthRbacTests
{
    [Fact]
    public void Roles_ContainsExpectedMarketplaceRoles()
    {
        Assert.Equal(["SuperAdmin", "Admin", "Manager", "User"], Roles.All);
    }

    [Fact]
    public void Permissions_AllKeysAreUniqueAndNonEmpty()
    {
        Assert.All(Permissions.All, p => Assert.False(string.IsNullOrWhiteSpace(p)));
        Assert.Equal(Permissions.All.Count, Permissions.All.Distinct(StringComparer.Ordinal).Count());
    }

    [Theory]
    [InlineData(true, false, true)]
    [InlineData(false, false, false)]
    [InlineData(true, true, false)]
    public void UserSecurityState_IsEffectivelyActive_RespectsBanAndLockout(
        bool isActive,
        bool isLockedOut,
        bool expected)
    {
        var now = DateTimeOffset.UtcNow;
        var lockoutEnd = isLockedOut ? now.AddMinutes(10) : (DateTimeOffset?)null;
        var state = new UserSecurityState(isActive, "stamp-1", lockoutEnd, [Roles.User]);

        Assert.Equal(expected, state.IsEffectivelyActive(now));
    }
}
