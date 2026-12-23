using Api.Features.Categories.Dtos;
using Api.Features.Categories.Entities;
using Api.Shared.Dtos;
using Api.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Categories.Services;

internal sealed class CategoriesService(
    AppDbContext dbContext) : ICategoriesService
{
    public async Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(
        bool? showOnHome = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Categories
            .AsNoTracking()
            .Where(c => c.IsActive);

        if (showOnHome.HasValue)
        {
            query = query.Where(c => c.ShowOnHome == showOnHome.Value);
        }

        var categories = await query
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.Slug)
            .ToListAsync(cancellationToken);

        return categories
            .Select(category => new CategoryDto(
                category.Id,
                category.Slug,
                category.Name.ToDto(),
                category.Description?.ToDto(),
                category.ImageUrl,
                category.SortOrder,
                category.ShowOnHome))
            .ToList();
    }
}
