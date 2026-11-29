using Microsoft.EntityFrameworkCore;
using StockPilot.Application.Common.Interfaces;
using StockPilot.Application.DTOs.Reports;

namespace StockPilot.Application.Services;

public interface IReportService
{
    Task<List<InventoryValuationReportDto>> GetInventoryValuationAsync(ReportFilterDto filter);
    Task<List<PurchaseReportDto>> GetPurchaseReportAsync(ReportFilterDto filter);
    Task<List<SalesReportDto>> GetSalesReportAsync(ReportFilterDto filter);
}

public class ReportService : IReportService
{
    private readonly IApplicationDbContext _context;

    public ReportService(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<InventoryValuationReportDto>> GetInventoryValuationAsync(ReportFilterDto filter)
    {
        var q = _context.InventoryBalances
            .AsNoTracking()
            .Include(b => b.Product).ThenInclude(p => p.Category)
            .Include(b => b.Warehouse)
            .AsQueryable();

        if (filter.WarehouseId.HasValue)
            q = q.Where(b => b.WarehouseId == filter.WarehouseId.Value);

        var items = await q.OrderBy(b => b.Product.Name).ToListAsync();

        return items.Select(b => new InventoryValuationReportDto
        {
            ProductId = b.ProductId,
            ProductName = b.Product.Name,
            SKU = b.Product.SKU,
            CategoryName = b.Product.Category.Name,
            WarehouseName = b.Warehouse.Name,
            QuantityOnHand = b.QuantityOnHand,
            AverageCost = b.AverageCost,
            TotalValue = Math.Round(b.QuantityOnHand * b.AverageCost, 2)
        }).ToList();
    }

    public async Task<List<PurchaseReportDto>> GetPurchaseReportAsync(ReportFilterDto filter)
    {
        var q = _context.PurchaseOrders
            .AsNoTracking()
            .Include(p => p.Supplier)
            .Include(p => p.Warehouse)
            .AsQueryable();

        if (filter.WarehouseId.HasValue)
            q = q.Where(p => p.WarehouseId == filter.WarehouseId.Value);

        if (filter.FromDate.HasValue)
            q = q.Where(p => p.OrderDate >= filter.FromDate.Value);

        if (filter.ToDate.HasValue)
            q = q.Where(p => p.OrderDate <= filter.ToDate.Value);

        var list = await q.OrderByDescending(p => p.OrderDate).ToListAsync();
        return list.Select(p => new PurchaseReportDto
        {
            PurchaseOrderId = p.Id,
            PONumber = p.PONumber,
            SupplierName = p.Supplier.Name,
            WarehouseName = p.Warehouse.Name,
            OrderDate = p.OrderDate,
            Status = p.Status.ToString(),
            TotalAmount = p.TotalAmount
        }).ToList();
    }

    public async Task<List<SalesReportDto>> GetSalesReportAsync(ReportFilterDto filter)
    {
        var q = _context.SalesOrders
            .AsNoTracking()
            .Include(s => s.Customer)
            .Include(s => s.Warehouse)
            .AsQueryable();

        if (filter.WarehouseId.HasValue)
            q = q.Where(s => s.WarehouseId == filter.WarehouseId.Value);

        if (filter.FromDate.HasValue)
            q = q.Where(s => s.OrderDate >= filter.FromDate.Value);

        if (filter.ToDate.HasValue)
            q = q.Where(s => s.OrderDate <= filter.ToDate.Value);

        var list = await q.OrderByDescending(s => s.OrderDate).ToListAsync();
        return list.Select(s => new SalesReportDto
        {
            SalesOrderId = s.Id,
            SONumber = s.SONumber,
            CustomerName = s.Customer?.Name ?? "Walk-in",
            WarehouseName = s.Warehouse.Name,
            OrderDate = s.OrderDate,
            Status = s.Status.ToString(),
            TotalAmount = s.TotalAmount
        }).ToList();
    }
}
