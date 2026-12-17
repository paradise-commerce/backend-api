using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Api.Features.Auth.Entities;
using Api.Features.Auth.Options;
using Api.Features.Auth.Services;
using Api.Shared.Auth;
using Microsoft.AspNetCore.Authentication.JwtBearer;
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
                    NameClaimType = JwtRegisteredClaimNames.Sub
                };
            });

        services.AddAuthorization();

        services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddSingleton<ITokenService, TokenService>();
        services.AddSingleton<IOAuthTokenVerifier, GoogleOAuthTokenVerifier>();
        services.AddSingleton<IOAuthTokenVerifier, AppleOAuthTokenVerifier>();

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
