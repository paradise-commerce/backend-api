using Api.Features.Categories.Dtos;

namespace Api.Features.Categories.Services;

public interface ICategoriesService
{
    Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(
        bool? showOnHome = null,
        CancellationToken cancellationToken = default);
}
