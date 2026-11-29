using StockPilot.Domain.Common;
using StockPilot.Domain.Entities.Inventory;

namespace StockPilot.Domain.Entities.Masters;

/// <summary>Maps to MST_Product</summary>
public class Product : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;        // Unique
    public string? Barcode { get; set; }
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }

    // Pricing
    public decimal PurchasePrice { get; set; }
    public decimal SellingPrice { get; set; }

    // Reorder
    public decimal ReorderLevel { get; set; } = 0;
    public decimal MinimumStockLevel { get; set; } = 0;

    // Status
    public bool IsActive { get; set; } = true;

    // FKs
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public int? BrandId { get; set; }
    public Brand? Brand { get; set; }

    public int UnitOfMeasureId { get; set; }
    public UnitOfMeasure UnitOfMeasure { get; set; } = null!;

    // Navigation
    public ICollection<InventoryBalance> InventoryBalances { get; set; } = [];
    public ICollection<InventoryTransaction> InventoryTransactions { get; set; } = [];
}
