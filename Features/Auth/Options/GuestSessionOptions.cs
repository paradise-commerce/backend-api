namespace Api.Features.Auth.Options;

public sealed class GuestSessionOptions
{
    public const string SectionName = "Auth:Guest";

    public int ExpirationDays { get; set; } = 30;
}
