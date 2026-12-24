using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Api.Features.Auth.Authorization;
using Api.Features.Auth.Entities;
using Api.Features.Auth.Options;
using Api.Features.Auth.Services;
using Api.Shared.Auth;
using Api.Shared.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

namespace Api.Features.Auth;

public static class AuthModule
{
    public static IServiceCollection AddAuthModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<OAuthOptions>(configuration.GetSection(OAuthOptions.SectionName));
        services.Configure<GuestSessionOptions>(configuration.GetSection(GuestSessionOptions.SectionName));
        services.Configure<EmailOptions>(configuration.GetSection(EmailOptions.SectionName));

        services.Configure<DataProtectionTokenProviderOptions>(opts =>
            opts.TokenLifespan = TimeSpan.FromMinutes(15));

        // AddIdentityCore keeps JWT Bearer as default scheme (unlike AddIdentity which overrides to cookies).
        services
            .AddIdentityCore<User>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.Lockout.MaxFailedAccessAttempts = 10;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();

        var jwtOptions = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtOptions.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtOptions.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = BuildSigningKey(jwtOptions.SecretKey),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(1),
                    NameClaimType = JwtRegisteredClaimNames.Sub,
                    RoleClaimType = "role"
                };

                // Real-time ban and SecurityStamp revocation check (backs immediate Admin bans/permission revokes).
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        var rawSub = context.Principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
                        if (!Guid.TryParse(rawSub, out var userId))
                        {
                            context.Fail("Invalid subject claim.");
                            return;
                        }

                        var securityCache = context.HttpContext.RequestServices
                            .GetRequiredService<IUserSecurityStateCache>();
                        var state = await securityCache.GetOrLoadAsync(userId, context.HttpContext.RequestAborted);

                        if (state is null || !state.IsEffectivelyActive(DateTimeOffset.UtcNow))
                        {
                            context.Fail("Account is suspended or does not exist.");
                            return;
                        }

                        var tokenStamp = context.Principal?.FindFirst(TokenService.SecurityStampClaimType)?.Value;
                        if (!string.Equals(tokenStamp, state.SecurityStamp, StringComparison.Ordinal))
                        {
                            context.Fail("Security stamp mismatch; session has been revoked.");
                        }
                    }
                };
            });

        services.AddAuthorization();
        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();

        services.AddSingleton<IUserSecurityStateCache, UserSecurityStateCache>();
        services.AddSingleton<ITokenService, TokenService>();
        services.AddSingleton<IOAuthTokenVerifier, GoogleOAuthTokenVerifier>();
        services.AddSingleton<IOAuthTokenVerifier, AppleOAuthTokenVerifier>();
        services.AddSingleton<IEmailVerificationService, GmailEmailVerificationService>();

        services.AddScoped<IGuestSessionService, GuestSessionService>();
        services.AddScoped<IGuestSessionResolver>(sp => sp.GetRequiredService<IGuestSessionService>());
        services.AddScoped<IAuthService, AuthService>();

        return services;
    }

    private static SymmetricSecurityKey BuildSigningKey(string secretKey)
    {
        if (string.IsNullOrWhiteSpace(secretKey) || secretKey.Length < 32)
        {
            throw new InvalidOperationException("Auth:Jwt:SecretKey must be configured with at least 32 characters.");
        }

        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
    }
}
