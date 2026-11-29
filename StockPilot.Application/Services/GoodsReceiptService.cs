using Microsoft.EntityFrameworkCore;
using StockPilot.Application.Common.Exceptions;
using StockPilot.Application.Common.Interfaces;
using StockPilot.Application.Common.Models;
using StockPilot.Application.DTOs.GoodsReceipts;
using StockPilot.Domain.Entities.Purchasing;
using StockPilot.Domain.Enums;
using StockPilot.Domain.Exceptions;

namespace StockPilot.Application.Services;

public interface IGoodsReceiptService
{
    Task<PagedResult<GoodsReceiptDto>> GetAllAsync(QueryParameters query);
    Task<GoodsReceiptDto> GetByIdAsync(int id);
    Task<GoodsReceiptDto> CreateAsync(CreateGoodsReceiptDto dto);
    Task<GoodsReceiptDto> ConfirmAsync(int id);
}

public class GoodsReceiptService : IGoodsReceiptService
{
    private readonly IApplicationDbContext _context;
    private readonly IInventoryService _inventoryService;
    private readonly IDocumentNumberService _docNumberService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;

    public GoodsReceiptService(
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

    public async Task<PagedResult<GoodsReceiptDto>> GetAllAsync(QueryParameters query)
    {
        var q = _context.GoodsReceipts
            .AsNoTracking()
            .Include(g => g.PurchaseOrder)
            .Include(g => g.Warehouse)
            .Include(g => g.Items).ThenInclude(i => i.Product)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            q = q.Where(g => g.ReceiptNumber.ToLower().Contains(term) || g.PurchaseOrder.PONumber.ToLower().Contains(term));
        }

        q = q.OrderByDescending(g => g.ReceiptDate);

        var totalCount = await q.CountAsync();
        var items = await q.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToListAsync();

        return new PagedResult<GoodsReceiptDto>
        {
            Items = items.Select(MapToDto).ToList(),
            Pagination = new PaginationMeta { Page = query.Page, PageSize = query.PageSize, TotalCount = totalCount }
        };
    }

    public async Task<GoodsReceiptDto> GetByIdAsync(int id)
    {
        var gr = await _context.GoodsReceipts
            .AsNoTracking()
            .Include(g => g.PurchaseOrder)
            .Include(g => g.Warehouse)
            .Include(g => g.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(g => g.Id == id)
            ?? throw new NotFoundException(nameof(GoodsReceipt), id);

        return MapToDto(gr);
    }

    public async Task<GoodsReceiptDto> CreateAsync(CreateGoodsReceiptDto dto)
    {
        var po = await _context.PurchaseOrders
            .Include(p => p.Items)
            .FirstOrDefaultAsync(p => p.Id == dto.PurchaseOrderId)
            ?? throw new NotFoundException(nameof(PurchaseOrder), dto.PurchaseOrderId);

        if (po.Status != PurchaseOrderStatus.Approved && po.Status != PurchaseOrderStatus.PartiallyReceived)
            throw new BusinessRuleViolationException("POStatus", "Goods receipt can only be created for an Approved or Partially Received purchase order.");

        if (dto.Items.Count == 0)
            throw new ValidationException("Items", "Goods receipt must contain at least one item.");

        var grItems = new List<GoodsReceiptItem>();
        foreach (var itemDto in dto.Items)
        {
            var poItem = po.Items.FirstOrDefault(i => i.Id == itemDto.PurchaseOrderItemId)
                ?? throw new NotFoundException(nameof(PurchaseOrderItem), itemDto.PurchaseOrderItemId);

            if (itemDto.ReceivedQuantity <= 0)
                throw new ValidationException("ReceivedQuantity", "Received quantity must be greater than zero.");

            if (itemDto.RejectedQuantity < 0 || itemDto.RejectedQuantity > itemDto.ReceivedQuantity)
                throw new ValidationException("RejectedQuantity", "Rejected quantity must be between 0 and received quantity.");

            if (itemDto.ReceivedQuantity > poItem.PendingQuantity)
                throw new BusinessRuleViolationException("OverReceipt",
                    $"Received quantity ({itemDto.ReceivedQuantity}) exceeds pending PO quantity ({poItem.PendingQuantity}).");

            grItems.Add(new GoodsReceiptItem
            {
                PurchaseOrderItemId = poItem.Id,
                ProductId = poItem.ProductId,
                ReceivedQuantity = itemDto.ReceivedQuantity,
                RejectedQuantity = itemDto.RejectedQuantity,
                UnitCost = poItem.UnitCost,
                RejectionReason = itemDto.RejectionReason,
                Notes = itemDto.Notes,
                CreatedBy = _currentUserService.UserId ?? "system",
                CreatedAt = DateTime.UtcNow
            });
        }

        var gr = new GoodsReceipt
        {
            ReceiptNumber = await _docNumberService.GenerateGoodsReceiptNumberAsync(),
            PurchaseOrderId = po.Id,
            WarehouseId = po.WarehouseId,
            Status = GoodsReceiptStatus.Draft,
            ReceiptDate = DateTime.UtcNow,
            Notes = dto.Notes,
            IsProcessed = false,
            Items = grItems,
            CreatedBy = _currentUserService.UserId ?? "system",
            CreatedAt = DateTime.UtcNow
        };

        _context.GoodsReceipts.Add(gr);
        await _context.SaveChangesAsync();
        await _auditService.LogAsync("Create", nameof(GoodsReceipt), gr.Id.ToString(),
            newValues: new { gr.ReceiptNumber, po.PONumber });

        return await GetByIdAsync(gr.Id);
    }

    /// <summary>
    /// Confirms a Goods Receipt and increases inventory atomically.
    /// Idempotent: if IsProcessed is already true, throws DuplicateOperationException.
    /// </summary>
    public async Task<GoodsReceiptDto> ConfirmAsync(int id)
    {
        var gr = await _context.GoodsReceipts
            .Include(g => g.PurchaseOrder).ThenInclude(p => p.Items)
            .Include(g => g.Items)
            .FirstOrDefaultAsync(g => g.Id == id)
            ?? throw new NotFoundException(nameof(GoodsReceipt), id);

        if (gr.IsProcessed || gr.Status == GoodsReceiptStatus.Confirmed)
            throw new DuplicateOperationException("ConfirmGoodsReceipt", gr.ReceiptNumber);

        foreach (var item in gr.Items)
        {
            var poItem = gr.PurchaseOrder.Items.First(i => i.Id == item.PurchaseOrderItemId);

            if (item.ReceivedQuantity > poItem.PendingQuantity)
                throw new BusinessRuleViolationException("OverReceipt",
                    $"Cannot confirm receipt: received quantity ({item.ReceivedQuantity}) exceeds remaining PO quantity ({poItem.PendingQuantity}).");

            // Only AcceptedQuantity increases warehouse stock & updates Weighted Average Cost
            if (item.AcceptedQuantity > 0)
            {
                await _inventoryService.ApplyMovementAsync(
                    item.ProductId,
                    gr.WarehouseId,
                    item.AcceptedQuantity,
                    item.UnitCost,
                    TransactionType.PurchaseReceipt,
                    referenceType: nameof(GoodsReceipt),
                    referenceId: gr.Id,
                    referenceNumber: gr.ReceiptNumber,
                    notes: $"PO: {gr.PurchaseOrder.PONumber}",
                    saveChanges: false);
            }

            poItem.ReceivedQuantity += item.ReceivedQuantity;
        }

        // Update Purchase Order status (PartiallyReceived vs FullyReceived)
        var allReceived = gr.PurchaseOrder.Items.All(i => i.ReceivedQuantity >= i.OrderedQuantity);
        gr.PurchaseOrder.Status = allReceived ? PurchaseOrderStatus.FullyReceived : PurchaseOrderStatus.PartiallyReceived;
        gr.PurchaseOrder.UpdatedAt = DateTime.UtcNow;

        // Mark Goods Receipt as confirmed & processed (idempotency guard)
        gr.Status = GoodsReceiptStatus.Confirmed;
        gr.IsProcessed = true;
        gr.ProcessedAt = DateTime.UtcNow;
        gr.ConfirmedAt = DateTime.UtcNow;
        gr.ConfirmedBy = _currentUserService.UserId ?? "system";
        gr.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        await _auditService.LogAsync("Confirm", nameof(GoodsReceipt), gr.Id.ToString(),
            newValues: new { gr.ReceiptNumber, gr.PurchaseOrder.PONumber, POStatus = gr.PurchaseOrder.Status.ToString() });

        return await GetByIdAsync(gr.Id);
    }

    private static GoodsReceiptDto MapToDto(GoodsReceipt g) => new()
    {
        Id = g.Id,
        ReceiptNumber = g.ReceiptNumber,
        PurchaseOrderId = g.PurchaseOrderId,
        PONumber = g.PurchaseOrder.PONumber,
        WarehouseId = g.WarehouseId,
        WarehouseName = g.Warehouse.Name,
        Status = g.Status,
        ReceiptDate = g.ReceiptDate,
        IsProcessed = g.IsProcessed,
        ConfirmedAt = g.ConfirmedAt,
        Notes = g.Notes,
        Items = g.Items.Select(i => new GoodsReceiptItemDto
        {
            Id = i.Id,
            PurchaseOrderItemId = i.PurchaseOrderItemId,
            ProductId = i.ProductId,
            ProductName = i.Product.Name,
            SKU = i.Product.SKU,
            ReceivedQuantity = i.ReceivedQuantity,
            RejectedQuantity = i.RejectedQuantity,
            AcceptedQuantity = i.AcceptedQuantity,
            UnitCost = i.UnitCost,
            RejectionReason = i.RejectionReason,
            Notes = i.Notes
        }).ToList()
    };
}
