using Api.Features.Auth.Authorization;
using Api.Features.Auth.Entities;
using Microsoft.AspNetCore.Identity;

namespace Api.Shared.Persistence;

/// <summary>
/// Seeds ASP.NET Core Identity roles and an optional SuperAdmin account configured via environment/config.
/// Never hardcodes credentials in source control.
/// </summary>
public static class IdentitySeeder
{
    public static async Task SeedAsync(WebApplication app, CancellationToken cancellationToken = default)
    {
        var configuration = app.Configuration;
        var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("IdentitySeeder");

        using var scope = app.Services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();

        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var roleResult = await roleManager.CreateAsync(new IdentityRole<Guid>(role));
                if (!roleResult.Succeeded)
                {
                    var errors = string.Join(", ", roleResult.Errors.Select(e => e.Description));
                    throw new InvalidOperationException($"Role seeding failed for '{role}': {errors}");
                }
            }
        }

        var superAdminEmail = configuration["Seed:SuperAdmin:Email"]?.Trim();
        var superAdminPassword = configuration["Seed:SuperAdmin:Password"];

        if (string.IsNullOrWhiteSpace(superAdminEmail) || string.IsNullOrWhiteSpace(superAdminPassword))
        {
            logger.LogInformation("Seed:SuperAdmin:Email/Password not configured; skipping SuperAdmin seeding.");
            return;
        }

        var existing = await userManager.FindByEmailAsync(superAdminEmail);
        if (existing is not null)
        {
            if (!await userManager.IsInRoleAsync(existing, Roles.SuperAdmin))
            {
                await userManager.AddToRoleAsync(existing, Roles.SuperAdmin);
            }

            return;
        }

        var superAdmin = new User
        {
            UserName = superAdminEmail,
            Email = superAdminEmail,
            EmailConfirmed = true,
            IsActive = true
        };

        var result = await userManager.CreateAsync(superAdmin, superAdminPassword);
        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"SuperAdmin seeding failed: {errors}");
        }

        var assignResult = await userManager.AddToRoleAsync(superAdmin, Roles.SuperAdmin);
        if (!assignResult.Succeeded)
        {
            var errors = string.Join(", ", assignResult.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"SuperAdmin role assignment failed: {errors}");
        }
    }
}
