namespace Api.Features.Health.Dtos;

public sealed record HealthStatusResponse(string Status, DateTime TimestampUtc);
