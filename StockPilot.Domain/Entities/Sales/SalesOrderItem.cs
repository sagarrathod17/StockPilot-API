using StockPilot.Domain.Common;
using StockPilot.Domain.Entities.Masters;

namespace StockPilot.Domain.Entities.Sales;

/// <summary>Maps to DTL_SalesOrderItem</summary>
public class SalesOrderItem : BaseEntity
{
    public int SalesOrderId { get; set; }
    public SalesOrder SalesOrder { get; set; } = null!;

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TaxPercent { get; set; } = 0;
    public decimal DiscountPercent { get; set; } = 0;
    public decimal LineTotal { get; set; }

    public string? Notes { get; set; }
}
