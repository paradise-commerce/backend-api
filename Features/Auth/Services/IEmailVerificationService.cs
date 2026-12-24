namespace Api.Features.Auth.Services;

public interface IEmailVerificationService
{
    Task SendConfirmationEmailAsync(
        string recipientEmail,
        string confirmationToken,
        Guid userId,
        CancellationToken cancellationToken = default);
}
