using Api.Features.Drops.Dtos;

namespace Api.Features.Drops.Services;

public interface IDropsService
{
    Task<IReadOnlyList<DropDto>> GetDropsAsync(
        CancellationToken cancellationToken = default);

    Task<DropDto> GetCurrentDropAsync(
        CancellationToken cancellationToken = default);

    Task<DropDto> GetDropAsync(
        string idOrSlug,
        CancellationToken cancellationToken = default);
}
