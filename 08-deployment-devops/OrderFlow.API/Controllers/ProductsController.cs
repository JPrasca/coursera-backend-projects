using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderFlow.API.Data;
using OrderFlow.API.DTOs;
using OrderFlow.API.Models;
using OrderFlow.API.Services;

namespace OrderFlow.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class ProductsController(
    OrderFlowDbContext db,
    IProductCacheService cache,
    IConfiguration configuration) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResult<ProductResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ProductResponse>>> GetProducts(
        [FromQuery] string? category = null,
        [FromQuery] string? search = null,
        [FromQuery] bool includeInactive = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        // Solo los administradores pueden ver productos inactivos.
        var showInactive = includeInactive && User.IsAdmin();
        var cleanCategory = InputSanitizer.SanitizeText(category);
        var cleanSearch = InputSanitizer.SanitizeText(search);
        var cacheKey = $"list:cat={cleanCategory.ToLowerInvariant()}:q={cleanSearch.ToLowerInvariant()}:p={page}:s={pageSize}:all={showInactive}";

        var result = await cache.GetOrCreateAsync(cacheKey, async () =>
        {
            var query = db.Products.AsNoTracking();

            if (!showInactive)
            {
                query = query.Where(p => p.IsActive);
            }

            if (!string.IsNullOrEmpty(cleanCategory))
            {
                query = query.Where(p => p.Category == cleanCategory);
            }

            if (!string.IsNullOrEmpty(cleanSearch))
            {
                query = query.Where(p =>
                    EF.Functions.Like(p.Name, $"%{cleanSearch}%") ||
                    EF.Functions.Like(p.Sku, $"%{cleanSearch}%"));
            }

            var totalCount = await query.CountAsync(ct);
            var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);

            var items = await query
                .OrderBy(p => p.Name)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(p => new ProductResponse(
                    p.Id,
                    p.Sku,
                    p.Name,
                    p.Category,
                    p.Description,
                    p.Price,
                    p.Stock,
                    p.IsActive,
                    p.UpdatedAtUtc))
                .ToListAsync(ct);

            return new PagedResult<ProductResponse>(items, page, pageSize, totalCount, totalPages);
        });

        return Ok(result);
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ProductResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductResponse>> GetById(int id, CancellationToken ct)
    {
        var detailMinutes = configuration.GetValue<int?>("Cache:ProductDetailMinutes") ?? 10;
        var product = await cache.GetOrCreateAsync(
            $"id={id}",
            () => db.Products
                .AsNoTracking()
                .Where(p => p.Id == id)
                .Select(p => new ProductResponse(
                    p.Id,
                    p.Sku,
                    p.Name,
                    p.Category,
                    p.Description,
                    p.Price,
                    p.Stock,
                    p.IsActive,
                    p.UpdatedAtUtc))
                .FirstOrDefaultAsync(ct),
            TimeSpan.FromMinutes(detailMinutes));

        if (product is null || (!product.IsActive && !User.IsAdmin()))
        {
            throw new NotFoundException($"Producto {id} no encontrado.");
        }

        return Ok(product);
    }

    [HttpGet("cache-stats")]
    [Authorize(Roles = UserRoles.Admin)]
    public ActionResult<CacheStats> GetCacheStats() => Ok(cache.GetStats());

    [HttpPost]
    [Authorize(Roles = UserRoles.Admin)]
    [ProducesResponseType(typeof(ProductResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<ProductResponse>> Create(
        [FromBody] CreateProductRequest request,
        CancellationToken ct)
    {
        var sku = request.Sku.Trim().ToUpperInvariant();
        if (await db.Products.AsNoTracking().AnyAsync(p => p.Sku == sku, ct))
        {
            throw new ConflictException($"Ya existe un producto con el SKU '{sku}'.");
        }

        var now = DateTime.UtcNow;
        var product = new Product
        {
            Sku = sku,
            Name = InputSanitizer.SanitizeText(request.Name),
            Category = InputSanitizer.SanitizeText(request.Category),
            Description = InputSanitizer.SanitizeText(request.Description),
            Price = request.Price,
            Stock = request.Stock,
            IsActive = true,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        db.Products.Add(product);
        await db.SaveChangesAsync(ct);
        cache.InvalidateAll();

        var response = ToResponse(product);
        return CreatedAtAction(nameof(GetById), new { id = product.Id }, response);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = UserRoles.Admin)]
    [ProducesResponseType(typeof(ProductResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ProductResponse>> Update(
        int id,
        [FromBody] UpdateProductRequest request,
        CancellationToken ct)
    {
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new NotFoundException($"Producto {id} no encontrado.");

        product.Name = InputSanitizer.SanitizeText(request.Name);
        product.Category = InputSanitizer.SanitizeText(request.Category);
        product.Description = InputSanitizer.SanitizeText(request.Description);
        product.Price = request.Price;
        product.Stock = request.Stock;
        product.IsActive = request.IsActive;
        product.UpdatedAtUtc = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        cache.InvalidateAll();

        return Ok(ToResponse(product));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = UserRoles.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new NotFoundException($"Producto {id} no encontrado.");

        // Soft-delete para conservar integridad referencial de pedidos históricos.
        product.IsActive = false;
        product.UpdatedAtUtc = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        cache.InvalidateAll();

        return NoContent();
    }

    private static ProductResponse ToResponse(Product p) => new(
        p.Id,
        p.Sku,
        p.Name,
        p.Category,
        p.Description,
        p.Price,
        p.Stock,
        p.IsActive,
        p.UpdatedAtUtc);
}
