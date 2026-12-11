using System.ComponentModel.DataAnnotations;

namespace OrderFlow.API.DTOs;

public sealed record ProductResponse(
    int Id,
    string Sku,
    string Name,
    string Category,
    string Description,
    decimal Price,
    int Stock,
    bool IsActive,
    DateTime UpdatedAtUtc);

public sealed record CreateProductRequest
{
    [Required]
    [StringLength(32, MinimumLength = 3)]
    [RegularExpression(@"^[A-Z0-9-]+$", ErrorMessage = "El SKU solo admite letras mayúsculas, números y guiones.")]
    public string Sku { get; init; } = string.Empty;

    [Required]
    [StringLength(120, MinimumLength = 2)]
    public string Name { get; init; } = string.Empty;

    [Required]
    [StringLength(60, MinimumLength = 2)]
    public string Category { get; init; } = string.Empty;

    [StringLength(500)]
    public string Description { get; init; } = string.Empty;

    [Range(0.01, 1_000_000, ErrorMessage = "El precio debe ser mayor a 0.")]
    public decimal Price { get; init; }

    [Range(0, 100_000, ErrorMessage = "El stock no puede ser negativo.")]
    public int Stock { get; init; }
}

public sealed record UpdateProductRequest
{
    [Required]
    [StringLength(120, MinimumLength = 2)]
    public string Name { get; init; } = string.Empty;

    [Required]
    [StringLength(60, MinimumLength = 2)]
    public string Category { get; init; } = string.Empty;

    [StringLength(500)]
    public string Description { get; init; } = string.Empty;

    [Range(0.01, 1_000_000, ErrorMessage = "El precio debe ser mayor a 0.")]
    public decimal Price { get; init; }

    [Range(0, 100_000, ErrorMessage = "El stock no puede ser negativo.")]
    public int Stock { get; init; }

    public bool IsActive { get; init; } = true;
}

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);
