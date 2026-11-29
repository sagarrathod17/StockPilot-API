using StockPilot.Domain.Enums;

namespace StockPilot.Application.DTOs.GoodsReceipts;

public class GoodsReceiptDto
{
    public int Id { get; set; }
    public string ReceiptNumber { get; set; } = string.Empty;
    public int PurchaseOrderId { get; set; }
    public string PONumber { get; set; } = string.Empty;
    public int WarehouseId { get; set; }
    public string WarehouseName { get; set; } = string.Empty;
    public GoodsReceiptStatus Status { get; set; }
    public string StatusName => Status.ToString();
    public DateTime ReceiptDate { get; set; }
    public bool IsProcessed { get; set; }
    public DateTime? ConfirmedAt { get; set; }
    public string? Notes { get; set; }
    public List<GoodsReceiptItemDto> Items { get; set; } = [];
}

public class GoodsReceiptItemDto
{
    public int Id { get; set; }
    public int PurchaseOrderItemId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public decimal ReceivedQuantity { get; set; }
    public decimal RejectedQuantity { get; set; }
    public decimal AcceptedQuantity { get; set; }
    public decimal UnitCost { get; set; }
    public string? RejectionReason { get; set; }
    public string? Notes { get; set; }
}

public class CreateGoodsReceiptDto
{
    public int PurchaseOrderId { get; set; }
    public string? Notes { get; set; }
    public List<CreateGoodsReceiptItemDto> Items { get; set; } = [];
}

public class CreateGoodsReceiptItemDto
{
    public int PurchaseOrderItemId { get; set; }
    public decimal ReceivedQuantity { get; set; }
    public decimal RejectedQuantity { get; set; } = 0;
    public string? RejectionReason { get; set; }
    public string? Notes { get; set; }
}
