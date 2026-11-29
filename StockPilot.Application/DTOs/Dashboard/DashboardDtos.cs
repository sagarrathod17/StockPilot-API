using StockPilot.Application.DTOs.Inventory;
using StockPilot.Application.DTOs.PurchaseOrders;

namespace StockPilot.Application.DTOs.Dashboard;

public class DashboardSummaryDto
{
    public int TotalProducts { get; set; }
    public int TotalWarehouses { get; set; }
    public int TotalSuppliers { get; set; }
    public decimal TotalInventoryValue { get; set; }
    public int LowStockProductsCount { get; set; }
    public int OutOfStockProductsCount { get; set; }

    public List<StockInOutChartDto> StockInVsOut { get; set; } = [];
    public List<WarehouseStockChartDto> WarehouseDistribution { get; set; } = [];
    public List<CategoryValueChartDto> InventoryValueByCategory { get; set; } = [];
    public List<TopMovingProductDto> TopMovingProducts { get; set; } = [];

    public List<InventoryTransactionDto> RecentTransactions { get; set; } = [];
    public List<PurchaseOrderDto> RecentPurchaseOrders { get; set; } = [];
    public List<InventoryBalanceDto> LowStockItems { get; set; } = [];
}

public class StockInOutChartDto
{
    public string Date { get; set; } = string.Empty;
    public decimal StockIn { get; set; }
    public decimal StockOut { get; set; }
}

public class WarehouseStockChartDto
{
    public string WarehouseName { get; set; } = string.Empty;
    public decimal TotalQuantity { get; set; }
    public decimal TotalValue { get; set; }
}

public class CategoryValueChartDto
{
    public string CategoryName { get; set; } = string.Empty;
    public decimal TotalValue { get; set; }
}

public class TopMovingProductDto
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public decimal TotalMoved { get; set; }
}
