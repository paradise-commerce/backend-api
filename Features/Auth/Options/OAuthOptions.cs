namespace Api.Features.Auth.Options;

public sealed class OAuthOptions
{
    public const string SectionName = "Auth:OAuth";

    public string[] GoogleClientIds { get; set; } = [];

    public string[] AppleClientIds { get; set; } = [];
}
