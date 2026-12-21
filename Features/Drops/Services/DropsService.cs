using Api.Features.Drops.Dtos;
using Api.Features.Drops.Entities;
using Api.Shared.Domain;
using Api.Shared.Dtos;
using Api.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Drops.Services;

internal sealed class DropsService(
    AppDbContext dbContext) : IDropsService
{
    public async Task<IReadOnlyList<DropDto>> GetDropsAsync(
        CancellationToken cancellationToken = default)
    {
        var drops = await dbContext.Drops
            .AsNoTracking()
            .Where(d => d.IsActive)
            .OrderByDescending(d => d.ReleaseDateUtc)
            .ThenBy(d => d.Slug)
            .Select(d => new
            {
                Drop = d,
                ProductCount = d.ProductDrops.Count(pd => pd.Product.IsActive)
            })
            .ToListAsync(cancellationToken);

        return drops.Select(x => MapToDto(x.Drop, x.ProductCount)).ToList();
    }

    public async Task<DropDto> GetCurrentDropAsync(
        CancellationToken cancellationToken = default)
    {
        var current = await dbContext.Drops
            .AsNoTracking()
            .Where(d => d.IsActive)
            .OrderByDescending(d => d.ReleaseDateUtc)
            .Select(d => new
            {
                Drop = d,
                ProductCount = d.ProductDrops.Count(pd => pd.Product.IsActive)
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (current is null)
        {
            throw new NotFoundException("No active drop was found.", "current_drop_not_found");
        }

        return MapToDto(current.Drop, current.ProductCount);
    }

    public async Task<DropDto> GetDropAsync(
        string idOrSlug,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(idOrSlug))
        {
            throw new DomainException(
                "Drop identifier is required.",
                StatusCodes.Status400BadRequest,
                "Invalid identifier",
                "invalid_drop_identifier");
        }

        var trimmed = idOrSlug.Trim();
        var isGuid = Guid.TryParse(trimmed, out var dropId);
        var normalizedSlug = trimmed.ToLowerInvariant();

        var result = await dbContext.Drops
            .AsNoTracking()
            .Where(d => d.IsActive && (isGuid ? d.Id == dropId : d.Slug == normalizedSlug))
            .Select(d => new
            {
                Drop = d,
                ProductCount = d.ProductDrops.Count(pd => pd.Product.IsActive)
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (result is null)
        {
            throw new NotFoundException($"Drop '{trimmed}' was not found.", "drop_not_found");
        }

        return MapToDto(result.Drop, result.ProductCount);
    }

    private static DropDto MapToDto(Drop drop, int productCount) =>
        new(
            drop.Id,
            drop.Slug,
            drop.Title.ToDto(),
            drop.Description?.ToDto(),
            drop.BannerImageUrl,
            drop.ReleaseDateUtc,
            drop.IsActive,
            productCount);
}
