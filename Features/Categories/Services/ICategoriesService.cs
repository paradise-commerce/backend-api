using Api.Features.Categories.Dtos;

namespace Api.Features.Categories.Services;

public interface ICategoriesService
{
    Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(
        Guid? parentId = null,
        bool topLevelOnly = false,
        CancellationToken cancellationToken = default);
}
