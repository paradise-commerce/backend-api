using Api.Features.Catalog.Categories.Dtos;
using Api.Features.Catalog.Categories.Entities;
using Api.Shared.Dtos;
using Api.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Catalog.Categories.Services;

internal sealed class CategoriesService(
    AppDbContext dbContext) : ICategoriesService
{
    public async Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(
        Guid? parentId = null,
        bool topLevelOnly = false,
        CancellationToken cancellationToken = default)
    {
        var categories = await dbContext.Categories
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.Slug)
            .ToListAsync(cancellationToken);

        var childrenLookup = categories
            .Where(c => c.ParentId.HasValue)
            .GroupBy(c => c.ParentId!.Value)
            .ToDictionary(g => g.Key, g => g.ToList());

        CategoryDto MapCategory(Category category)
        {
            var children = !topLevelOnly && childrenLookup.TryGetValue(category.Id, out var childList)
                ? childList.Select(MapCategory).ToList()
                : [];

            return new CategoryDto(
                category.Id,
                category.Slug,
                category.Name.ToDto(),
                category.Description?.ToDto(),
                category.ImageUrl,
                category.ParentId,
                category.SortOrder,
                children);
        }

        var roots = parentId.HasValue
            ? categories.Where(c => c.ParentId == parentId.Value)
            : categories.Where(c => c.ParentId is null);

        return roots.Select(MapCategory).ToList();
    }
}
