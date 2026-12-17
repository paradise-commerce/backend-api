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
    ITokenService tokenService,
    IGuestSessionService guestSessionService,
    IPasswordHasher<User> passwordHasher,
    IOptions<JwtOptions> jwtOptions,
    ILogger<AuthService> logger) : IAuthService
{
    public async Task<AuthResponse> RegisterAsync(
        RegisterRequest request,
        ClientRequestMetadata metadata,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim();
        var normalizedEmail = NormalizeEmail(email);

        ValidatePasswordStrength(request.Password);

        var emailExists = await dbContext.Users
            .AsNoTracking()
            .AnyAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken);

        if (emailExists)
        {
            throw new ConflictException("An account with this email already exists.", "email_already_exists");
        }

        var utcNow = DateTime.UtcNow;
        var user = new User
        {
            Email = email,
            NormalizedEmail = normalizedEmail,
            FirstName = NormalizeOptional(request.FirstName),
            LastName = NormalizeOptional(request.LastName),
            PhoneNumber = NormalizeOptional(request.PhoneNumber),
            EmailVerified = false,
            IsActive = true,
            LastLoginAtUtc = utcNow
        };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        dbContext.Users.Add(user);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            throw new ConflictException("An account with this email already exists.", "email_already_exists");
        }

        var guestMerge = await guestSessionService.TryMergeDuringAuthAsync(
            request.GuestToken,
            user.Id,
            cancellationToken);

        var response = IssueAuthTokens(user, authProvider: "password", metadata, guestMerge, utcNow);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return response;
    }

    public async Task<AuthResponse> LoginAsync(
        LoginRequest request,
        ClientRequestMetadata metadata,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = NormalizeEmail(request.Email);

        var user = await dbContext.Users
            .FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken);

        if (user is null || string.IsNullOrWhiteSpace(user.PasswordHash))
        {
            throw new UnauthorizedException("Invalid email or password.", "invalid_credentials");
        }

        var verificationResult = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (verificationResult == PasswordVerificationResult.Failed)
        {
            throw new UnauthorizedException("Invalid email or password.", "invalid_credentials");
        }

        if (!user.IsActive)
        {
            throw new ForbiddenException("This account has been deactivated.", "user_inactive");
        }

        if (verificationResult == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
        }

        var utcNow = DateTime.UtcNow;
        user.LastLoginAtUtc = utcNow;

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var guestMerge = await guestSessionService.TryMergeDuringAuthAsync(
            request.GuestToken,
            user.Id,
            cancellationToken);

        var response = IssueAuthTokens(user, authProvider: "password", metadata, guestMerge, utcNow);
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

        var accessToken = tokenService.CreateAccessToken(existingToken.User, authProvider: "refresh");
        await dbContext.SaveChangesAsync(cancellationToken);

        return new AuthResponse(
            AccessToken: accessToken.Token,
            AccessTokenExpiresAtUtc: accessToken.ExpiresAtUtc,
            RefreshToken: newRawRefreshToken,
            RefreshTokenExpiresAtUtc: refreshExpiresAtUtc,
            TokenType: "Bearer",
            User: MapUser(existingToken.User));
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

            await RevokeAllActiveTokensAsync(currentUserId.Value, utcNow, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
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
        await RevokeAllActiveTokensAsync(userId, DateTime.UtcNow, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<AuthUserResponse> GetCurrentUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException("User account was not found.", "user_not_found");

        EnsureUserIsActive(user);
        return MapUser(user);
    }

    public async Task ChangePasswordAsync(
        Guid userId,
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException("User account was not found.", "user_not_found");

        EnsureUserIsActive(user);
        ValidatePasswordStrength(request.NewPassword);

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

            var result = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword);
            if (result == PasswordVerificationResult.Failed)
            {
                throw new UnauthorizedException("Current password is incorrect.", "invalid_current_password");
            }
        }

        user.PasswordHash = passwordHasher.HashPassword(user, request.NewPassword);

        // Revoke active refresh tokens so existing sessions must re-authenticate after password change.
        await RevokeAllActiveTokensAsync(userId, DateTime.UtcNow, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private AuthResponse IssueAuthTokens(
        User user,
        string authProvider,
        ClientRequestMetadata metadata,
        GuestMergeSummaryResponse? guestMerge,
        DateTime utcNow)
    {
        var accessToken = tokenService.CreateAccessToken(user, authProvider);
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
            User: MapUser(user),
            GuestMerge: guestMerge);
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

    private static AuthUserResponse MapUser(User user)
    {
        return new AuthUserResponse(
            Id: user.Id,
            Email: user.Email,
            FirstName: user.FirstName,
            LastName: user.LastName,
            PhoneNumber: user.PhoneNumber,
            EmailVerified: user.EmailVerified,
            HasPassword: !string.IsNullOrWhiteSpace(user.PasswordHash),
            CreatedAtUtc: user.CreatedAtUtc,
            LastLoginAtUtc: user.LastLoginAtUtc);
    }

    private static void EnsureUserIsActive(User user)
    {
        if (!user.IsActive)
        {
            throw new ForbiddenException("This account has been deactivated.", "user_inactive");
        }
    }

    private static void ValidatePasswordStrength(string password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length is < 8 or > 128)
        {
            throw new BusinessRuleException(
                "Password must be between 8 and 128 characters long.",
                "weak_password");
        }

        var hasLetter = password.Any(char.IsLetter);
        var hasDigit = password.Any(char.IsDigit);

        if (!hasLetter || !hasDigit)
        {
            throw new BusinessRuleException(
                "Password must contain at least one letter and one digit.",
                "weak_password");
        }
    }

    private static string NormalizeEmail(string email) => email.Trim().ToUpperInvariant();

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
