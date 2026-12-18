using Api.Shared.Domain;

namespace Api.Shared.Dtos;

public sealed record LocalizedTextDto(string En, string Uk);

public static class LocalizedTextMappingExtensions
{
    public static LocalizedTextDto ToDto(this LocalizedText value) => new(value.En, value.Uk);
}