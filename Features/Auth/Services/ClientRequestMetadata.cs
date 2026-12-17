namespace Api.Features.Auth.Services;

public sealed record ClientRequestMetadata(
    string? DeviceInfo,
    string? IpAddress);
