using Microsoft.EntityFrameworkCore;
using StockPilot.Application.Common.Exceptions;
using StockPilot.Application.Common.Interfaces;
using StockPilot.Application.Common.Models;
using StockPilot.Application.DTOs.Inventory;
using StockPilot.Domain.Entities.Inventory;
using StockPilot.Domain.Entities.Masters;
using StockPilot.Domain.Enums;
using StockPilot.Domain.Exceptions;

namespace StockPilot.Application.Services;

public interface IInventoryService
{
    Task<PagedResult<InventoryBalanceDto>> GetBalancesAsync(InventoryQueryParameters query);
    Task<List<InventoryBalanceDto>> GetByProductIdAsync(int productId);
    Task<PagedResult<InventoryTransactionDto>> GetTransactionsAsync(TransactionQueryParameters query);
    Task<InventoryBalanceDto> StockInAsync(StockMovementRequestDto request);
    Task<InventoryBalanceDto> StockOutAsync(StockMovementRequestDto request);
    Task<InventoryBalanceDto> AdjustStockAsync(StockAdjustmentRequestDto request);

    /// <summary>
    /// Internal atomic helper used by GoodsReceipts, StockTransfers, and SalesOrders.
    /// Does NOT call SaveChangesAsync unless saveChanges = true, allowing caller to wrap in a transaction.
    /// </summary>
    Task<InventoryBalance> ApplyMovementAsync(
        int productId,
        int warehouseId,
        decimal quantityDelta,
        decimal? unitCost,
        TransactionType transactionType,
        string? referenceType = null,
        int? referenceId = null,
        string? referenceNumber = null,
        string? notes = null,
        bool saveChanges = true);
}

public class InventoryService : IInventoryService
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;

    public InventoryService(
        IApplicationDbContext context,
        ICurrentUserService currentUserService,
        IAuditService auditService)
    {
        _context = context;
        _currentUserService = currentUserService;
        _auditService = auditService;
    }

    public async Task<PagedResult<InventoryBalanceDto>> GetBalancesAsync(InventoryQueryParameters query)
    {
        var q = _context.InventoryBalances
            .AsNoTracking()
            .Include(b => b.Product)
            .Include(b => b.Warehouse)
            .AsQueryable();

        if (query.WarehouseId.HasValue)
            q = q.Where(b => b.WarehouseId == query.WarehouseId.Value);

        if (query.ProductId.HasValue)
            q = q.Where(b => b.ProductId == query.ProductId.Value);

        if (query.LowStockOnly == true)
            q = q.Where(b => b.QuantityOnHand > 0 && b.QuantityOnHand <= b.Product.ReorderLevel);

        if (query.OutOfStockOnly == true)
            q = q.Where(b => b.QuantityOnHand <= 0);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            q = q.Where(b => b.Product.Name.ToLower().Contains(term) || b.Product.SKU.ToLower().Contains(term));
        }

        q = q.OrderBy(b => b.Product.Name).ThenBy(b => b.Warehouse.Name);

        var totalCount = await q.CountAsync();
        var items = await q.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToListAsync();

        return new PagedResult<InventoryBalanceDto>
        {
            Items = items.Select(MapBalanceToDto).ToList(),
            Pagination = new PaginationMeta { Page = query.Page, PageSize = query.PageSize, TotalCount = totalCount }
        };
    }

    public async Task<List<InventoryBalanceDto>> GetByProductIdAsync(int productId)
    {
        var list = await _context.InventoryBalances
            .AsNoTracking()
            .Include(b => b.Product)
            .Include(b => b.Warehouse)
            .Where(b => b.ProductId == productId)
            .ToListAsync();

        return list.Select(MapBalanceToDto).ToList();
    }

    public async Task<PagedResult<InventoryTransactionDto>> GetTransactionsAsync(TransactionQueryParameters query)
    {
        var q = _context.InventoryTransactions
            .AsNoTracking()
            .Include(t => t.Product)
            .Include(t => t.Warehouse)
            .AsQueryable();

        if (query.WarehouseId.HasValue)
            q = q.Where(t => t.WarehouseId == query.WarehouseId.Value);

        if (query.ProductId.HasValue)
            q = q.Where(t => t.ProductId == query.ProductId.Value);

        if (query.TransactionType.HasValue)
            q = q.Where(t => t.TransactionType == query.TransactionType.Value);

        if (query.FromDate.HasValue)
            q = q.Where(t => t.TransactionDate >= query.FromDate.Value);

        if (query.ToDate.HasValue)
            q = q.Where(t => t.TransactionDate <= query.ToDate.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            q = q.Where(t =>
                t.Product.Name.ToLower().Contains(term) ||
                t.Product.SKU.ToLower().Contains(term) ||
                (t.ReferenceNumber != null && t.ReferenceNumber.ToLower().Contains(term)));
        }

        q = q.OrderByDescending(t => t.TransactionDate).ThenByDescending(t => t.Id);

        var totalCount = await q.CountAsync();
        var items = await q.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToListAsync();

        return new PagedResult<InventoryTransactionDto>
        {
            Items = items.Select(t => new InventoryTransactionDto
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
                ReferenceId = t.ReferenceId,
                ReferenceNumber = t.ReferenceNumber,
                Notes = t.Notes,
                TransactionDate = t.TransactionDate,
                CreatedBy = t.CreatedBy
            }).ToList(),
            Pagination = new PaginationMeta { Page = query.Page, PageSize = query.PageSize, TotalCount = totalCount }
        };
    }

    public async Task<InventoryBalanceDto> StockInAsync(StockMovementRequestDto request)
    {
        if (request.Quantity <= 0)
            throw new ValidationException("Quantity", "Quantity must be greater than zero.");

        var balance = await ApplyMovementAsync(
            request.ProductId,
            request.WarehouseId,
            request.Quantity,
            request.UnitCost,
            TransactionType.StockIn,
            referenceType: "ManualStockIn",
            referenceNumber: request.ReferenceNumber,
            notes: request.Notes,
            saveChanges: true);

        await _auditService.LogAsync("StockIn", nameof(InventoryBalance), balance.Id.ToString(),
            newValues: new { request.ProductId, request.WarehouseId, request.Quantity, balance.QuantityOnHand });

        return await LoadBalanceDtoAsync(balance.Id);
    }

    public async Task<InventoryBalanceDto> StockOutAsync(StockMovementRequestDto request)
    {
        if (request.Quantity <= 0)
            throw new ValidationException("Quantity", "Quantity must be greater than zero.");

        var balance = await ApplyMovementAsync(
            request.ProductId,
            request.WarehouseId,
            -request.Quantity,
            request.UnitCost,
            TransactionType.StockOut,
            referenceType: "ManualStockOut",
            referenceNumber: request.ReferenceNumber,
            notes: request.Notes,
            saveChanges: true);

        await _auditService.LogAsync("StockOut", nameof(InventoryBalance), balance.Id.ToString(),
            newValues: new { request.ProductId, request.WarehouseId, request.Quantity, balance.QuantityOnHand });

        return await LoadBalanceDtoAsync(balance.Id);
    }

    public async Task<InventoryBalanceDto> AdjustStockAsync(StockAdjustmentRequestDto request)
    {
        if (request.Quantity <= 0)
            throw new ValidationException("Quantity", "Adjustment quantity must be greater than zero.");

        var delta = request.AdjustmentType == AdjustmentType.Increase ? request.Quantity : -request.Quantity;

        var balance = await ApplyMovementAsync(
            request.ProductId,
            request.WarehouseId,
            delta,
            request.UnitCost,
            TransactionType.Adjustment,
            referenceType: "Adjustment",
            notes: request.Notes,
            saveChanges: true);

        await _auditService.LogAsync("Adjustment", nameof(InventoryBalance), balance.Id.ToString(),
            newValues: new { request.ProductId, request.WarehouseId, Delta = delta, balance.QuantityOnHand });

        return await LoadBalanceDtoAsync(balance.Id);
    }

    public async Task<InventoryBalance> ApplyMovementAsync(
        int productId,
        int warehouseId,
        decimal quantityDelta,
        decimal? unitCost,
        TransactionType transactionType,
        string? referenceType = null,
        int? referenceId = null,
        string? referenceNumber = null,
        string? notes = null,
        bool saveChanges = true)
    {
        var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == productId)
            ?? throw new NotFoundException(nameof(Product), productId);

        if (!await _context.Warehouses.AnyAsync(w => w.Id == warehouseId))
            throw new NotFoundException(nameof(Warehouse), warehouseId);

        var balance = await _context.InventoryBalances
            .FirstOrDefaultAsync(b => b.ProductId == productId && b.WarehouseId == warehouseId);

        if (balance == null)
        {
            balance = new InventoryBalance
            {
                ProductId = productId,
                WarehouseId = warehouseId,
                QuantityOnHand = 0,
                QuantityReserved = 0,
                AverageCost = product.PurchasePrice,
                CreatedBy = _currentUserService.UserId ?? "system",
                CreatedAt = DateTime.UtcNow
            };
            _context.InventoryBalances.Add(balance);
        }

        // Prevent negative stock (Rule 5)
        var newQty = balance.QuantityOnHand + quantityDelta;
        if (newQty < 0)
        {
            throw new InsufficientStockException(productId, warehouseId, balance.QuantityOnHand, Math.Abs(quantityDelta));
        }

        // Weighted Average Cost (WAC) update on positive inbound movements (Rule 6)
        var effectiveCost = unitCost ?? balance.AverageCost;
        if (quantityDelta > 0 && effectiveCost > 0)
        {
            var currentValue = balance.QuantityOnHand * balance.AverageCost;
            var incomingValue = quantityDelta * effectiveCost;
            balance.AverageCost = newQty > 0 ? Math.Round((currentValue + incomingValue) / newQty, 4) : effectiveCost;
        }

        balance.QuantityOnHand = newQty;
        balance.UpdatedBy = _currentUserService.UserId ?? "system";
        balance.UpdatedAt = DateTime.UtcNow;

        // Write immutable ledger entry (Rule 1)
        var transaction = new InventoryTransaction
        {
            ProductId = productId,
            WarehouseId = warehouseId,
            TransactionType = transactionType,
            Quantity = quantityDelta,
            UnitCost = effectiveCost,
            BalanceAfter = newQty,
            ReferenceType = referenceType,
            ReferenceId = referenceId,
            ReferenceNumber = referenceNumber,
            Notes = notes,
            TransactionDate = DateTime.UtcNow,
            CreatedBy = _currentUserService.UserId ?? "system",
            CreatedAt = DateTime.UtcNow
        };
        _context.InventoryTransactions.Add(transaction);

        if (saveChanges)
        {
            await _context.SaveChangesAsync();
        }

        return balance;
    }

    private async Task<InventoryBalanceDto> LoadBalanceDtoAsync(int balanceId)
    {
        var b = await _context.InventoryBalances
            .AsNoTracking()
            .Include(x => x.Product)
            .Include(x => x.Warehouse)
            .FirstAsync(x => x.Id == balanceId);
        return MapBalanceToDto(b);
    }

    private static InventoryBalanceDto MapBalanceToDto(InventoryBalance b) => new()
    {
        Id = b.Id,
        ProductId = b.ProductId,
        ProductName = b.Product.Name,
        SKU = b.Product.SKU,
        WarehouseId = b.WarehouseId,
        WarehouseName = b.Warehouse.Name,
        QuantityOnHand = b.QuantityOnHand,
        QuantityReserved = b.QuantityReserved,
        QuantityAvailable = b.QuantityAvailable,
        AverageCost = b.AverageCost,
        TotalValue = b.TotalValue,
        ReorderLevel = b.Product.ReorderLevel
    };
}
