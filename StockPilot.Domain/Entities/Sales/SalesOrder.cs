using StockPilot.Domain.Common;
using StockPilot.Domain.Entities.Masters;
using StockPilot.Domain.Enums;

namespace StockPilot.Domain.Entities.Sales;

/// <summary>Maps to TRN_SalesOrder</summary>
public class SalesOrder : BaseEntity
{
    public string SONumber { get; set; } = string.Empty;  // e.g. SO-20241201-001

    public int? CustomerId { get; set; }
    public Customer? Customer { get; set; }

    public int WarehouseId { get; set; }
    public Warehouse Warehouse { get; set; } = null!;

    public SalesOrderStatus Status { get; set; } = SalesOrderStatus.Draft;

    public DateTime OrderDate { get; set; } = DateTime.UtcNow;

    // Financials
    public decimal SubTotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalAmount { get; set; }

    public string? Notes { get; set; }

    public DateTime? ConfirmedAt { get; set; }
    public string? ConfirmedBy { get; set; }

    /// <summary>Concurrency token — protects against double-confirmation</summary>
    public byte[]? RowVersion { get; set; }

    // Navigation
    public ICollection<SalesOrderItem> Items { get; set; } = [];
}
