using StockPilot.Domain.Common;

namespace StockPilot.Domain.Entities.Masters;

/// <summary>Maps to MST_UnitOfMeasure</summary>
public class UnitOfMeasure : BaseEntity
{
    public string Name { get; set; } = string.Empty;      // e.g. Kilogram
    public string Abbreviation { get; set; } = string.Empty; // e.g. kg
    public bool IsActive { get; set; } = true;

    // Navigation
    public ICollection<Product> Products { get; set; } = [];
}
