using System.Text;
using Api.Features.Auth.Options;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Auth.OAuth2.Responses;
using Google.Apis.Gmail.v1;
using Google.Apis.Gmail.v1.Data;
using Google.Apis.Services;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

namespace Api.Features.Auth.Services;

/// <summary>
/// Sends ASP.NET Core Identity email confirmation messages via the official Google Gmail API v1.
/// Skips sending with a warning when Gmail OAuth credentials are not yet configured in .env/config.
/// </summary>
internal sealed class GmailEmailVerificationService(
    IOptions<EmailOptions> emailOptions,
    ILogger<GmailEmailVerificationService> logger) : IEmailVerificationService
{
    public async Task SendConfirmationEmailAsync(
        string recipientEmail,
        string confirmationToken,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var cfg = emailOptions.Value;
        if (!cfg.IsConfigured)
        {
            logger.LogWarning(
                "Gmail API credentials (Email:Gmail:*) are not configured. Skipping verification email for user {UserId}.",
                userId);
            return;
        }

        var encodedToken = Uri.EscapeDataString(confirmationToken);
        var confirmLink = string.IsNullOrWhiteSpace(cfg.ConfirmEmailBaseUrl)
            ? $"userId={userId}&token={encodedToken}"
            : $"{cfg.ConfirmEmailBaseUrl.TrimEnd('/')}?userId={userId}&token={encodedToken}";

        var flow = new GoogleAuthorizationCodeFlow(new GoogleAuthorizationCodeFlow.Initializer
        {
            ClientSecrets = new ClientSecrets
            {
                ClientId = cfg.ClientId,
                ClientSecret = cfg.ClientSecret
            },
            Scopes = [GmailService.Scope.GmailSend]
        });

        var credential = new UserCredential(flow, cfg.FromAddress, new TokenResponse
        {
            RefreshToken = cfg.RefreshToken
        });

        using var gmailService = new GmailService(new BaseClientService.Initializer
        {
            HttpClientInitializer = credential,
            ApplicationName = "PARADISE API"
        });

        var mimeMessage = new StringBuilder()
            .Append("From: ").Append(cfg.FromAddress).Append("\r\n")
            .Append("To: ").Append(recipientEmail).Append("\r\n")
            .Append("Subject: Подтвердите ваш email для аккаунта PARADISE\r\n")
            .Append("Content-Type: text/plain; charset=utf-8\r\n")
            .Append("\r\n")
            .Append("Подтвердите ваш email, открыв эту ссылку или отправив токен в приложении:\r\n")
            .Append(confirmLink)
            .ToString();

        var raw = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(mimeMessage));
        var message = new Message { Raw = raw };

        await gmailService.Users.Messages.Send(message, "me").ExecuteAsync(cancellationToken);
    }
}
