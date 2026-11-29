using StockPilot.Domain.Common;

namespace StockPilot.Domain.Entities.Masters;

/// <summary>Maps to MST_Brand</summary>
public class Brand : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? LogoUrl { get; set; }
    public bool IsActive { get; set; } = true;

    // Navigation
    public ICollection<Product> Products { get; set; } = [];
}
