using Microsoft.EntityFrameworkCore;
using StockPilot.Application.Common.Exceptions;
using StockPilot.Application.Common.Interfaces;
using StockPilot.Application.Common.Models;
using StockPilot.Application.DTOs.Transfers;
using StockPilot.Domain.Entities.Inventory;
using StockPilot.Domain.Entities.Masters;
using StockPilot.Domain.Enums;
using StockPilot.Domain.Exceptions;

namespace StockPilot.Application.Services;

public interface IStockTransferService
{
    Task<PagedResult<StockTransferDto>> GetAllAsync(QueryParameters query);
    Task<StockTransferDto> GetByIdAsync(int id);
    Task<StockTransferDto> CreateAsync(CreateStockTransferDto dto);
    Task<StockTransferDto> ApproveAsync(int id);
    Task<StockTransferDto> DispatchAsync(int id);
    Task<StockTransferDto> ReceiveAsync(int id, ReceiveTransferDto dto);
    Task<StockTransferDto> CancelAsync(int id);
}

public class StockTransferService : IStockTransferService
{
    private readonly IApplicationDbContext _context;
    private readonly IInventoryService _inventoryService;
    private readonly IDocumentNumberService _docNumberService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;

    public StockTransferService(
        IApplicationDbContext context,
        IInventoryService inventoryService,
        IDocumentNumberService docNumberService,
        ICurrentUserService currentUserService,
        IAuditService auditService)
    {
        _context = context;
        _inventoryService = inventoryService;
        _docNumberService = docNumberService;
        _currentUserService = currentUserService;
        _auditService = auditService;
    }

    public async Task<PagedResult<StockTransferDto>> GetAllAsync(QueryParameters query)
    {
        var q = _context.StockTransfers
            .AsNoTracking()
            .Include(t => t.SourceWarehouse)
            .Include(t => t.DestinationWarehouse)
            .Include(t => t.Items).ThenInclude(i => i.Product)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            q = q.Where(t => t.TransferNumber.ToLower().Contains(term));
        }

        q = q.OrderByDescending(t => t.TransferDate);

        var totalCount = await q.CountAsync();
        var items = await q.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToListAsync();

        return new PagedResult<StockTransferDto>
        {
            Items = items.Select(MapToDto).ToList(),
            Pagination = new PaginationMeta { Page = query.Page, PageSize = query.PageSize, TotalCount = totalCount }
        };
    }

    public async Task<StockTransferDto> GetByIdAsync(int id)
    {
        var transfer = await _context.StockTransfers
            .AsNoTracking()
            .Include(t => t.SourceWarehouse)
            .Include(t => t.DestinationWarehouse)
            .Include(t => t.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(t => t.Id == id)
            ?? throw new NotFoundException(nameof(StockTransfer), id);

        return MapToDto(transfer);
    }

    public async Task<StockTransferDto> CreateAsync(CreateStockTransferDto dto)
    {
        if (dto.SourceWarehouseId == dto.DestinationWarehouseId)
            throw new ValidationException("DestinationWarehouseId", "Source and destination warehouses must be different.");

        if (dto.Items.Count == 0)
            throw new ValidationException("Items", "At least one item is required for a stock transfer.");

        if (!await _context.Warehouses.AnyAsync(w => w.Id == dto.SourceWarehouseId))
            throw new NotFoundException(nameof(Warehouse), dto.SourceWarehouseId);

        if (!await _context.Warehouses.AnyAsync(w => w.Id == dto.DestinationWarehouseId))
            throw new NotFoundException(nameof(Warehouse), dto.DestinationWarehouseId);

        var transfer = new StockTransfer
        {
            TransferNumber = await _docNumberService.GenerateTransferNumberAsync(),
            SourceWarehouseId = dto.SourceWarehouseId,
            DestinationWarehouseId = dto.DestinationWarehouseId,
            Status = TransferStatus.Pending,
            Notes = dto.Notes,
            TransferDate = DateTime.UtcNow,
            CreatedBy = _currentUserService.UserId ?? "system",
            CreatedAt = DateTime.UtcNow,
            Items = dto.Items.Select(i => new StockTransferItem
            {
                ProductId = i.ProductId,
                RequestedQuantity = i.RequestedQuantity,
                Notes = i.Notes,
                CreatedBy = _currentUserService.UserId ?? "system",
                CreatedAt = DateTime.UtcNow
            }).ToList()
        };

        _context.StockTransfers.Add(transfer);
        await _context.SaveChangesAsync();

        await _auditService.LogAsync("Create", nameof(StockTransfer), transfer.Id.ToString(),
            newValues: new { transfer.TransferNumber, transfer.SourceWarehouseId, transfer.DestinationWarehouseId });

        return await GetByIdAsync(transfer.Id);
    }

    public async Task<StockTransferDto> ApproveAsync(int id)
    {
        var transfer = await _context.StockTransfers.FirstOrDefaultAsync(t => t.Id == id)
            ?? throw new NotFoundException(nameof(StockTransfer), id);

        if (transfer.Status != TransferStatus.Pending)
            throw new BusinessRuleViolationException("TransferStatus", "Only pending transfers can be approved.");

        transfer.Status = TransferStatus.Approved;
        transfer.ApprovedAt = DateTime.UtcNow;
        transfer.ApprovedBy = _currentUserService.UserId ?? "system";
        transfer.UpdatedAt = DateTime.UtcNow;
        transfer.UpdatedBy = _currentUserService.UserId ?? "system";

        await _context.SaveChangesAsync();
        await _auditService.LogAsync("Approve", nameof(StockTransfer), transfer.Id.ToString());

        return await GetByIdAsync(transfer.Id);
    }

    public async Task<StockTransferDto> DispatchAsync(int id)
    {
        var transfer = await _context.StockTransfers
            .Include(t => t.Items)
            .FirstOrDefaultAsync(t => t.Id == id)
            ?? throw new NotFoundException(nameof(StockTransfer), id);

        if (transfer.Status != TransferStatus.Approved && transfer.Status != TransferStatus.Pending)
            throw new BusinessRuleViolationException("TransferStatus", "Transfer cannot be dispatched from its current status.");

        // Deduct source warehouse stock on dispatch (Rule 4)
        foreach (var item in transfer.Items)
        {
            await _inventoryService.ApplyMovementAsync(
                item.ProductId,
                transfer.SourceWarehouseId,
                -item.RequestedQuantity,
                unitCost: null,
                TransactionType.TransferOut,
                referenceType: nameof(StockTransfer),
                referenceId: transfer.Id,
                referenceNumber: transfer.TransferNumber,
                notes: $"Dispatched to warehouse {transfer.DestinationWarehouseId}",
                saveChanges: false);

            item.DispatchedQuantity = item.RequestedQuantity;
        }

        transfer.Status = TransferStatus.Dispatched;
        transfer.DispatchedAt = DateTime.UtcNow;
        transfer.DispatchedBy = _currentUserService.UserId ?? "system";
        transfer.UpdatedAt = DateTime.UtcNow;
        transfer.UpdatedBy = _currentUserService.UserId ?? "system";

        await _context.SaveChangesAsync();
        await _auditService.LogAsync("Dispatch", nameof(StockTransfer), transfer.Id.ToString());

        return await GetByIdAsync(transfer.Id);
    }

    public async Task<StockTransferDto> ReceiveAsync(int id, ReceiveTransferDto dto)
    {
        var transfer = await _context.StockTransfers
            .Include(t => t.Items)
            .FirstOrDefaultAsync(t => t.Id == id)
            ?? throw new NotFoundException(nameof(StockTransfer), id);

        if (transfer.Status != TransferStatus.Dispatched && transfer.Status != TransferStatus.PartiallyReceived)
            throw new BusinessRuleViolationException("TransferStatus", "Only dispatched or partially received transfers can be received.");

        foreach (var recvItem in dto.Items)
        {
            var item = transfer.Items.FirstOrDefault(i => i.Id == recvItem.StockTransferItemId)
                ?? throw new NotFoundException(nameof(StockTransferItem), recvItem.StockTransferItemId);

            if (recvItem.ReceivedQuantity < 0 || recvItem.RejectedQuantity < 0)
                throw new ValidationException("Quantity", "Quantities cannot be negative.");

            var totalProcessed = item.ReceivedQuantity + item.RejectedQuantity + recvItem.ReceivedQuantity + recvItem.RejectedQuantity;
            if (totalProcessed > item.DispatchedQuantity)
                throw new BusinessRuleViolationException("OverReceipt",
                    $"Total received + rejected ({totalProcessed}) exceeds dispatched quantity ({item.DispatchedQuantity}).");

            if (recvItem.ReceivedQuantity > 0)
            {
                // Add destination warehouse stock on receipt confirmation (Rule 4)
                await _inventoryService.ApplyMovementAsync(
                    item.ProductId,
                    transfer.DestinationWarehouseId,
                    recvItem.ReceivedQuantity,
                    unitCost: null,
                    TransactionType.TransferIn,
                    referenceType: nameof(StockTransfer),
                    referenceId: transfer.Id,
                    referenceNumber: transfer.TransferNumber,
                    notes: dto.Notes ?? $"Received from warehouse {transfer.SourceWarehouseId}",
                    saveChanges: false);

                item.ReceivedQuantity += recvItem.ReceivedQuantity;
            }

            item.RejectedQuantity += recvItem.RejectedQuantity;
        }

        var allDone = transfer.Items.All(i => (i.ReceivedQuantity + i.RejectedQuantity) >= i.DispatchedQuantity);
        transfer.Status = allDone ? TransferStatus.Completed : TransferStatus.PartiallyReceived;
        transfer.ReceivedAt = DateTime.UtcNow;
        transfer.ReceivedBy = _currentUserService.UserId ?? "system";
        if (allDone) transfer.CompletedAt = DateTime.UtcNow;
        transfer.UpdatedAt = DateTime.UtcNow;
        transfer.UpdatedBy = _currentUserService.UserId ?? "system";

        await _context.SaveChangesAsync();
        await _auditService.LogAsync("Receive", nameof(StockTransfer), transfer.Id.ToString(),
            newValues: new { Status = transfer.Status.ToString() });

        return await GetByIdAsync(transfer.Id);
    }

    public async Task<StockTransferDto> CancelAsync(int id)
    {
        var transfer = await _context.StockTransfers.FirstOrDefaultAsync(t => t.Id == id)
            ?? throw new NotFoundException(nameof(StockTransfer), id);

        if (transfer.Status == TransferStatus.Dispatched || transfer.Status == TransferStatus.Completed || transfer.Status == TransferStatus.PartiallyReceived)
            throw new BusinessRuleViolationException("TransferStatus", "Cannot cancel a transfer that has already been dispatched or received.");

        transfer.Status = TransferStatus.Cancelled;
        transfer.UpdatedAt = DateTime.UtcNow;
        transfer.UpdatedBy = _currentUserService.UserId ?? "system";

        await _context.SaveChangesAsync();
        await _auditService.LogAsync("Cancel", nameof(StockTransfer), transfer.Id.ToString());

        return await GetByIdAsync(transfer.Id);
    }

    private static StockTransferDto MapToDto(StockTransfer t) => new()
    {
        Id = t.Id,
        TransferNumber = t.TransferNumber,
        SourceWarehouseId = t.SourceWarehouseId,
        SourceWarehouseName = t.SourceWarehouse.Name,
        DestinationWarehouseId = t.DestinationWarehouseId,
        DestinationWarehouseName = t.DestinationWarehouse.Name,
        Status = t.Status,
        Notes = t.Notes,
        TransferDate = t.TransferDate,
        ApprovedAt = t.ApprovedAt,
        DispatchedAt = t.DispatchedAt,
        ReceivedAt = t.ReceivedAt,
        CompletedAt = t.CompletedAt,
        Items = t.Items.Select(i => new StockTransferItemDto
        {
            Id = i.Id,
            ProductId = i.ProductId,
            ProductName = i.Product.Name,
            SKU = i.Product.SKU,
            RequestedQuantity = i.RequestedQuantity,
            DispatchedQuantity = i.DispatchedQuantity,
            ReceivedQuantity = i.ReceivedQuantity,
            RejectedQuantity = i.RejectedQuantity,
            Notes = i.Notes
        }).ToList()
    };
}
