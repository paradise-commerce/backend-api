using Api.Features.Auth.Authorization;
using Api.Features.Auth.Dtos;
using Api.Features.Auth.Entities;
using Api.Features.Auth.Options;
using Api.Shared.Domain;
using Api.Shared.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;

namespace Api.Features.Auth.Services;

internal sealed class AuthService(
    AppDbContext dbContext,
    UserManager<User> userManager,
    ITokenService tokenService,
    IGuestSessionService guestSessionService,
    IUserSecurityStateCache securityStateCache,
    IEmailVerificationService emailVerificationService,
    IEnumerable<IOAuthTokenVerifier> oauthVerifiers,
    IOptions<JwtOptions> jwtOptions,
    ILogger<AuthService> logger) : IAuthService
{
    public async Task<AuthResponse> RegisterAsync(
        RegisterRequest request,
        ClientRequestMetadata metadata,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim();
        var phone = NormalizeOptional(request.PhoneNumber);

        ValidatePasswordStrength(request.Password);

        if (await userManager.FindByEmailAsync(email) is not null)
        {
            throw new ConflictException("An account with this email already exists.", "email_already_exists");
        }

        if (phone is not null)
        {
            var phoneExists = await dbContext.Users
                .AsNoTracking()
                .AnyAsync(u => u.PhoneNumber == phone, cancellationToken);

            if (phoneExists)
            {
                throw new ConflictException("An account with this phone number already exists.", "phone_already_exists");
            }
        }

        var utcNow = DateTime.UtcNow;
        var user = new User
        {
            UserName = email,
            Email = email,
            FirstName = NormalizeOptional(request.FirstName),
            LastName = NormalizeOptional(request.LastName),
            PhoneNumber = phone,
            EmailConfirmed = false,
            IsActive = true,
            LastLoginAtUtc = utcNow
        };

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        IdentityResult createResult;
        try
        {
            createResult = await userManager.CreateAsync(user, request.Password);
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            throw new ConflictException("An account with this email or phone number already exists.", "account_already_exists");
        }

        if (!createResult.Succeeded)
        {
            ThrowForIdentityFailure(createResult, "registration_failed");
        }

        var roleResult = await userManager.AddToRoleAsync(user, Roles.User);
        if (!roleResult.Succeeded)
        {
            ThrowForIdentityFailure(roleResult, "role_assignment_failed");
        }

        var guestMerge = await guestSessionService.TryMergeDuringAuthAsync(
            request.GuestToken,
            user.Id,
            cancellationToken);

        var response = await IssueAuthTokensAsync(user, authProvider: "password", metadata, guestMerge, utcNow, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        try
        {
            var confirmationToken = await userManager.GenerateEmailConfirmationTokenAsync(user);
            await emailVerificationService.SendConfirmationEmailAsync(email, confirmationToken, user.Id, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to dispatch confirmation email for newly registered user {UserId}.", user.Id);
        }

        return response;
    }

    public async Task<AuthResponse> LoginAsync(
        LoginRequest request,
        ClientRequestMetadata metadata,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null || string.IsNullOrWhiteSpace(user.PasswordHash))
        {
            throw new UnauthorizedException("Invalid email or password.", "invalid_credentials");
        }

        await dbContext.Entry(user).Collection(u => u.ExternalLogins).LoadAsync(cancellationToken);

        if (!await userManager.CheckPasswordAsync(user, request.Password))
        {
            throw new UnauthorizedException("Invalid email or password.", "invalid_credentials");
        }

        EnsureUserIsActive(user);

        var utcNow = DateTime.UtcNow;
        user.LastLoginAtUtc = utcNow;

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var guestMerge = await guestSessionService.TryMergeDuringAuthAsync(
            request.GuestToken,
            user.Id,
            cancellationToken);

        var response = await IssueAuthTokensAsync(user, authProvider: "password", metadata, guestMerge, utcNow, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return response;
    }

    public async Task<AuthResponse> OAuthLoginAsync(
        ExternalAuthProvider provider,
        OAuthLoginRequest request,
        ClientRequestMetadata metadata,
        CancellationToken cancellationToken = default)
    {
        var verifier = oauthVerifiers.FirstOrDefault(v => v.Provider == provider)
            ?? throw new BusinessRuleException($"Unsupported OAuth provider: {provider}.", "unsupported_oauth_provider");

        var payload = await verifier.VerifyAsync(request.IdToken, cancellationToken);
        var utcNow = DateTime.UtcNow;

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var externalLogin = await dbContext.ExternalLogins
            .Include(el => el.User)
            .ThenInclude(u => u.ExternalLogins)
            .FirstOrDefaultAsync(
                el => el.Provider == provider && el.ProviderSubject == payload.Subject,
                cancellationToken);

        User user;
        if (externalLogin is not null)
        {
            user = externalLogin.User;
            EnsureUserIsActive(user);

            if (string.IsNullOrWhiteSpace(user.Email) && !string.IsNullOrWhiteSpace(payload.Email))
            {
                var trimmedEmail = payload.Email.Trim();
                user.Email = trimmedEmail;
                user.NormalizedEmail = userManager.NormalizeEmail(trimmedEmail);
                user.UserName ??= trimmedEmail;
                user.NormalizedUserName ??= userManager.NormalizeName(trimmedEmail);
            }

            if (payload.EmailVerified)
            {
                user.EmailConfirmed = true;
            }

            user.FirstName ??= NormalizeOptional(request.FirstName) ?? NormalizeOptional(payload.FirstName);
            user.LastName ??= NormalizeOptional(request.LastName) ?? NormalizeOptional(payload.LastName);
        }
        else
        {
            user = await FindOrCreateUserForOAuthAsync(provider, payload, request, cancellationToken);
        }

        user.LastLoginAtUtc = utcNow;

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            throw new ConflictException(
                "An account conflict occurred during external sign-in. Please try again.",
                "oauth_account_conflict");
        }

        var guestMerge = await guestSessionService.TryMergeDuringAuthAsync(
            request.GuestToken,
            user.Id,
            cancellationToken);

        var response = await IssueAuthTokensAsync(
            user,
            authProvider: provider.ToString().ToLowerInvariant(),
            metadata,
            guestMerge,
            utcNow,
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return response;
    }

    public async Task<AuthResponse> RefreshAsync(
        RefreshTokenRequest request,
        ClientRequestMetadata metadata,
        CancellationToken cancellationToken = default)
    {
        var tokenHash = tokenService.HashToken(request.RefreshToken.Trim());
        var utcNow = DateTime.UtcNow;

        var existingToken = await dbContext.RefreshTokens
            .Include(rt => rt.User)
            .ThenInclude(u => u.ExternalLogins)
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, cancellationToken);

        if (existingToken is null)
        {
            throw new UnauthorizedException("Invalid refresh token.", "invalid_refresh_token");
        }

        if (existingToken.RevokedAtUtc is not null)
        {
            logger.LogWarning(
                "Refresh token reuse detected for user {UserId}. Revoking all active refresh tokens.",
                existingToken.UserId);

            await RevokeAllActiveTokensAsync(existingToken.UserId, utcNow, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
            securityStateCache.Invalidate(existingToken.UserId);

            throw new UnauthorizedException(
                "Refresh token has already been used or revoked.",
                "refresh_token_reuse_detected");
        }

        if (existingToken.ExpiresAtUtc <= utcNow)
        {
            throw new UnauthorizedException("Refresh token has expired.", "refresh_token_expired");
        }

        EnsureUserIsActive(existingToken.User);

        var newRawRefreshToken = tokenService.GenerateOpaqueToken();
        var newRefreshTokenHash = tokenService.HashToken(newRawRefreshToken);
        var refreshExpiresAtUtc = utcNow.AddDays(jwtOptions.Value.RefreshTokenDays);

        existingToken.RevokedAtUtc = utcNow;
        existingToken.ReplacedByTokenHash = newRefreshTokenHash;

        var replacementToken = new RefreshToken
        {
            UserId = existingToken.UserId,
            TokenHash = newRefreshTokenHash,
            ExpiresAtUtc = refreshExpiresAtUtc,
            DeviceInfo = Truncate(metadata.DeviceInfo, 256),
            CreatedByIp = Truncate(metadata.IpAddress, 64)
        };

        dbContext.RefreshTokens.Add(replacementToken);

        var (roles, permissions) = await GetRolesAndPermissionsAsync(existingToken.User);
        var accessToken = tokenService.CreateAccessToken(existingToken.User, authProvider: "refresh", roles);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new AuthResponse(
            AccessToken: accessToken.Token,
            AccessTokenExpiresAtUtc: accessToken.ExpiresAtUtc,
            RefreshToken: newRawRefreshToken,
            RefreshTokenExpiresAtUtc: refreshExpiresAtUtc,
            TokenType: "Bearer",
            User: MapUser(existingToken.User, roles, permissions));
    }

    public async Task LogoutAsync(
        LogoutRequest request,
        Guid? currentUserId,
        CancellationToken cancellationToken = default)
    {
        var utcNow = DateTime.UtcNow;

        if (request.RevokeAllSessions)
        {
            if (!currentUserId.HasValue)
            {
                throw new UnauthorizedException("Authentication is required to revoke all sessions.", "authentication_required");
            }

            await LogoutAllAsync(currentUserId.Value, cancellationToken);
            return;
        }

        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return;
        }

        var tokenHash = tokenService.HashToken(request.RefreshToken.Trim());
        var token = await dbContext.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, cancellationToken);

        if (token is null || token.RevokedAtUtc is not null)
        {
            return;
        }

        if (currentUserId.HasValue && token.UserId != currentUserId.Value)
        {
            throw new ForbiddenException("Cannot revoke another user's refresh token.", "forbidden");
        }

        token.RevokedAtUtc = utcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task LogoutAllAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is not null)
        {
            await userManager.UpdateSecurityStampAsync(user);
        }

        await RevokeAllActiveTokensAsync(userId, DateTime.UtcNow, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        securityStateCache.Invalidate(userId);
    }

    public async Task<AuthUserResponse> GetCurrentUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users
            .AsNoTracking()
            .Include(u => u.ExternalLogins)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException("User account was not found.", "user_not_found");

        EnsureUserIsActive(user);
        var (roles, permissions) = await GetRolesAndPermissionsAsync(user);
        return MapUser(user, roles, permissions);
    }

    public async Task ChangePasswordAsync(
        Guid userId,
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString())
            ?? throw new NotFoundException("User account was not found.", "user_not_found");

        EnsureUserIsActive(user);
        ValidatePasswordStrength(request.NewPassword);

        IdentityResult result;
        if (!string.IsNullOrWhiteSpace(user.PasswordHash))
        {
            if (string.IsNullOrWhiteSpace(request.CurrentPassword))
            {
                throw new DomainException(
                    "Current password is required.",
                    StatusCodes.Status400BadRequest,
                    "Validation error",
                    "current_password_required");
            }

            result = await userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
            if (!result.Succeeded && result.Errors.Any(e => e.Code == "PasswordMismatch"))
            {
                throw new UnauthorizedException("Current password is incorrect.", "invalid_current_password");
            }
        }
        else
        {
            result = await userManager.AddPasswordAsync(user, request.NewPassword);
        }

        if (!result.Succeeded)
        {
            ThrowForIdentityFailure(result, "password_change_failed");
        }

        await userManager.UpdateSecurityStampAsync(user);
        await RevokeAllActiveTokensAsync(userId, DateTime.UtcNow, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        securityStateCache.Invalidate(userId);
    }

    public async Task ConfirmEmailAsync(
        ConfirmEmailRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(request.UserId.ToString())
            ?? throw new BusinessRuleException("Invalid email confirmation link.", "invalid_confirmation_token");

        if (user.EmailConfirmed)
        {
            return;
        }

        var result = await userManager.ConfirmEmailAsync(user, request.Token);
        if (!result.Succeeded)
        {
            throw new BusinessRuleException("Invalid or expired email confirmation token.", "invalid_confirmation_token");
        }
    }

    public async Task ResendConfirmationEmailAsync(
        ResendConfirmationRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null || user.EmailConfirmed || string.IsNullOrWhiteSpace(user.Email))
        {
            return;
        }

        var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
        await emailVerificationService.SendConfirmationEmailAsync(user.Email, token, user.Id, cancellationToken);
    }

    private async Task<User> FindOrCreateUserForOAuthAsync(
        ExternalAuthProvider provider,
        OAuthUserPayload payload,
        OAuthLoginRequest request,
        CancellationToken cancellationToken)
    {
        User? user = null;
        var email = NormalizeOptional(payload.Email);

        if (payload.EmailVerified && email is not null)
        {
            user = await userManager.FindByEmailAsync(email);
            if (user is not null)
            {
                await dbContext.Entry(user).Collection(u => u.ExternalLogins).LoadAsync(cancellationToken);
            }
        }

        if (user is not null)
        {
            EnsureUserIsActive(user);
            user.EmailConfirmed = true;
            user.FirstName ??= NormalizeOptional(request.FirstName) ?? NormalizeOptional(payload.FirstName);
            user.LastName ??= NormalizeOptional(request.LastName) ?? NormalizeOptional(payload.LastName);
        }
        else
        {
            var userId = Guid.NewGuid();
            var userName = email ?? $"ext_{provider.ToString().ToLowerInvariant()}_{userId:N}";
            user = new User
            {
                Id = userId,
                UserName = userName,
                Email = email,
                EmailConfirmed = payload.EmailVerified,
                FirstName = NormalizeOptional(request.FirstName) ?? NormalizeOptional(payload.FirstName),
                LastName = NormalizeOptional(request.LastName) ?? NormalizeOptional(payload.LastName),
                IsActive = true
            };

            var createResult = await userManager.CreateAsync(user);
            if (!createResult.Succeeded)
            {
                ThrowForIdentityFailure(createResult, "oauth_registration_failed");
            }

            var roleResult = await userManager.AddToRoleAsync(user, Roles.User);
            if (!roleResult.Succeeded)
            {
                ThrowForIdentityFailure(roleResult, "role_assignment_failed");
            }
        }

        var externalLogin = new ExternalLogin
        {
            User = user,
            Provider = provider,
            ProviderSubject = payload.Subject,
            ProviderEmail = email
        };

        user.ExternalLogins.Add(externalLogin);
        dbContext.ExternalLogins.Add(externalLogin);

        return user;
    }

    private async Task<AuthResponse> IssueAuthTokensAsync(
        User user,
        string authProvider,
        ClientRequestMetadata metadata,
        GuestMergeSummaryResponse? guestMerge,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        var (roles, permissions) = await GetRolesAndPermissionsAsync(user);
        var accessToken = tokenService.CreateAccessToken(user, authProvider, roles);
        var rawRefreshToken = tokenService.GenerateOpaqueToken();
        var refreshTokenHash = tokenService.HashToken(rawRefreshToken);
        var refreshExpiresAtUtc = utcNow.AddDays(jwtOptions.Value.RefreshTokenDays);

        var refreshToken = new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refreshTokenHash,
            ExpiresAtUtc = refreshExpiresAtUtc,
            DeviceInfo = Truncate(metadata.DeviceInfo, 256),
            CreatedByIp = Truncate(metadata.IpAddress, 64)
        };

        dbContext.RefreshTokens.Add(refreshToken);

        return new AuthResponse(
            AccessToken: accessToken.Token,
            AccessTokenExpiresAtUtc: accessToken.ExpiresAtUtc,
            RefreshToken: rawRefreshToken,
            RefreshTokenExpiresAtUtc: refreshExpiresAtUtc,
            TokenType: "Bearer",
            User: MapUser(user, roles, permissions),
            GuestMerge: guestMerge);
    }

    private async Task<(IReadOnlyList<string> Roles, IReadOnlyList<string> Permissions)> GetRolesAndPermissionsAsync(User user)
    {
        var roles = (await userManager.GetRolesAsync(user)).ToArray();
        var claims = await userManager.GetClaimsAsync(user);
        var permissions = claims
            .Where(c => c.Type == Permissions.ClaimType)
            .Select(c => c.Value)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return (roles, permissions);
    }

    private async Task RevokeAllActiveTokensAsync(
        Guid userId,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        var activeTokens = await dbContext.RefreshTokens
            .Where(rt => rt.UserId == userId && rt.RevokedAtUtc == null && rt.ExpiresAtUtc > utcNow)
            .ToListAsync(cancellationToken);

        foreach (var token in activeTokens)
        {
            token.RevokedAtUtc = utcNow;
        }
    }

    private static AuthUserResponse MapUser(
        User user,
        IReadOnlyList<string> roles,
        IReadOnlyList<string> permissions)
    {
        var providers = user.ExternalLogins
            .Select(el => el.Provider.ToString())
            .Distinct(StringComparer.Ordinal)
            .OrderBy(p => p, StringComparer.Ordinal)
            .ToArray();

        return new AuthUserResponse(
            Id: user.Id,
            Email: user.Email,
            FirstName: user.FirstName,
            LastName: user.LastName,
            PhoneNumber: user.PhoneNumber,
            EmailVerified: user.EmailConfirmed,
            HasPassword: !string.IsNullOrWhiteSpace(user.PasswordHash),
            IsActive: user.IsActive,
            Roles: roles,
            Permissions: permissions,
            LinkedProviders: providers,
            CreatedAtUtc: user.CreatedAtUtc,
            LastLoginAtUtc: user.LastLoginAtUtc);
    }

    private static void EnsureUserIsActive(User user)
    {
        if (!user.IsActive || (user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTimeOffset.UtcNow))
        {
            throw new ForbiddenException("This account has been suspended or deactivated.", "user_inactive");
        }
    }

    private static void ThrowForIdentityFailure(IdentityResult result, string errorCode)
    {
        var duplicate = result.Errors.Any(e => e.Code is "DuplicateEmail" or "DuplicateUserName");
        var message = string.Join(" ", result.Errors.Select(e => e.Description));
        if (duplicate)
        {
            throw new ConflictException(message, "email_already_exists");
        }

        throw new BusinessRuleException(message, errorCode);
    }

    private static void ValidatePasswordStrength(string password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length is < 8 or > 128)
        {
            throw new BusinessRuleException(
                "Password must be between 8 and 128 characters long.",
                "weak_password");
        }

        if (!password.Any(char.IsLetter) || !password.Any(char.IsDigit))
        {
            throw new BusinessRuleException(
                "Password must contain at least one letter and one digit.",
                "weak_password");
        }
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception) =>
        exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}
