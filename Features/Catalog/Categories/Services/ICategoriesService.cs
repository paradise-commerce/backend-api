using Api.Features.Catalog.Categories.Dtos;

namespace Api.Features.Catalog.Categories.Services;

public interface ICategoriesService
{
    Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(
        Guid? parentId = null,
        bool topLevelOnly = false,
        CancellationToken cancellationToken = default);
}
