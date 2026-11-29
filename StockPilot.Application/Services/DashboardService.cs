using Microsoft.EntityFrameworkCore;
using StockPilot.Application.Common.Interfaces;
using StockPilot.Application.DTOs.Dashboard;
using StockPilot.Application.DTOs.Inventory;
using StockPilot.Application.DTOs.PurchaseOrders;

namespace StockPilot.Application.Services;

public interface IDashboardService
{
    Task<DashboardSummaryDto> GetSummaryAsync();
}

public class DashboardService : IDashboardService
{
    private readonly IApplicationDbContext _context;

    public DashboardService(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<DashboardSummaryDto> GetSummaryAsync()
    {
        var totalProducts = await _context.Products.CountAsync(p => p.IsActive);
        var totalWarehouses = await _context.Warehouses.CountAsync(w => w.IsActive);
        var totalSuppliers = await _context.Suppliers.CountAsync(s => s.IsActive);

        var balances = await _context.InventoryBalances
            .AsNoTracking()
            .Include(b => b.Product).ThenInclude(p => p.Category)
            .Include(b => b.Warehouse)
            .ToListAsync();

        var totalInventoryValue = balances.Sum(b => b.QuantityOnHand * b.AverageCost);
        var lowStockItems = balances.Where(b => b.QuantityOnHand > 0 && b.QuantityOnHand <= b.Product.ReorderLevel).ToList();
        var outOfStockCount = balances.Count(b => b.QuantityOnHand <= 0);

        var warehouseDist = balances
            .GroupBy(b => b.Warehouse.Name)
            .Select(g => new WarehouseStockChartDto
            {
                WarehouseName = g.Key,
                TotalQuantity = g.Sum(x => x.QuantityOnHand),
                TotalValue = g.Sum(x => x.QuantityOnHand * x.AverageCost)
            })
            .ToList();

        var categoryValue = balances
            .GroupBy(b => b.Product.Category.Name)
            .Select(g => new CategoryValueChartDto
            {
                CategoryName = g.Key,
                TotalValue = g.Sum(x => x.QuantityOnHand * x.AverageCost)
            })
            .ToList();

        var sinceDate = DateTime.UtcNow.AddDays(-14);
        var recentTx = await _context.InventoryTransactions
            .AsNoTracking()
            .Include(t => t.Product)
            .Include(t => t.Warehouse)
            .OrderByDescending(t => t.TransactionDate)
            .Take(10)
            .ToListAsync();

        var last14Tx = await _context.InventoryTransactions
            .AsNoTracking()
            .Include(t => t.Product)
            .Where(t => t.TransactionDate >= sinceDate)
            .ToListAsync();

        var stockInVsOut = last14Tx
            .GroupBy(t => t.TransactionDate.ToString("yyyy-MM-dd"))
            .OrderBy(g => g.Key)
            .Select(g => new StockInOutChartDto
            {
                Date = g.Key,
                StockIn = g.Where(x => x.Quantity > 0).Sum(x => x.Quantity),
                StockOut = g.Where(x => x.Quantity < 0).Sum(x => Math.Abs(x.Quantity))
            })
            .ToList();

        var topMoving = last14Tx
            .GroupBy(t => new { t.ProductId, t.Product.Name, t.Product.SKU })
            .Select(g => new TopMovingProductDto
            {
                ProductId = g.Key.ProductId,
                ProductName = g.Key.Name,
                SKU = g.Key.SKU,
                TotalMoved = g.Sum(x => Math.Abs(x.Quantity))
            })
            .OrderByDescending(x => x.TotalMoved)
            .Take(5)
            .ToList();

        var recentPOs = await _context.PurchaseOrders
            .AsNoTracking()
            .Include(p => p.Supplier)
            .Include(p => p.Warehouse)
            .OrderByDescending(p => p.OrderDate)
            .Take(5)
            .ToListAsync();

        return new DashboardSummaryDto
        {
            TotalProducts = totalProducts,
            TotalWarehouses = totalWarehouses,
            TotalSuppliers = totalSuppliers,
            TotalInventoryValue = Math.Round(totalInventoryValue, 2),
            LowStockProductsCount = lowStockItems.Count,
            OutOfStockProductsCount = outOfStockCount,
            StockInVsOut = stockInVsOut,
            WarehouseDistribution = warehouseDist,
            InventoryValueByCategory = categoryValue,
            TopMovingProducts = topMoving,
            RecentTransactions = recentTx.Select(t => new InventoryTransactionDto
            {
                Id = t.Id,
                ProductId = t.ProductId,
                ProductName = t.Product.Name,
                SKU = t.Product.SKU,
                WarehouseId = t.WarehouseId,
                WarehouseName = t.Warehouse.Name,
                TransactionType = t.TransactionType,
                Quantity = t.Quantity,
                UnitCost = t.UnitCost,
                TotalCost = t.TotalCost,
                BalanceAfter = t.BalanceAfter,
                ReferenceType = t.ReferenceType,
                ReferenceNumber = t.ReferenceNumber,
                TransactionDate = t.TransactionDate,
                CreatedBy = t.CreatedBy
            }).ToList(),
            RecentPurchaseOrders = recentPOs.Select(po => new PurchaseOrderDto
            {
                Id = po.Id,
                PONumber = po.PONumber,
                SupplierId = po.SupplierId,
                SupplierName = po.Supplier.Name,
                WarehouseId = po.WarehouseId,
                WarehouseName = po.Warehouse.Name,
                Status = po.Status,
                OrderDate = po.OrderDate,
                TotalAmount = po.TotalAmount
            }).ToList(),
            LowStockItems = lowStockItems.Take(10).Select(b => new InventoryBalanceDto
            {
                Id = b.Id,
                ProductId = b.ProductId,
                ProductName = b.Product.Name,
                SKU = b.Product.SKU,
                WarehouseId = b.WarehouseId,
                WarehouseName = b.Warehouse.Name,
                QuantityOnHand = b.QuantityOnHand,
                QuantityAvailable = b.QuantityAvailable,
                AverageCost = b.AverageCost,
                TotalValue = b.TotalValue,
                ReorderLevel = b.Product.ReorderLevel
            }).ToList()
        };
    }
}
