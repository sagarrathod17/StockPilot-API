using Microsoft.EntityFrameworkCore;
using StockPilot.Application.Common.Exceptions;
using StockPilot.Application.Common.Interfaces;
using StockPilot.Application.Common.Models;
using StockPilot.Application.DTOs.PurchaseOrders;
using StockPilot.Domain.Entities.Masters;
using StockPilot.Domain.Entities.Purchasing;
using StockPilot.Domain.Enums;
using StockPilot.Domain.Exceptions;

namespace StockPilot.Application.Services;

public interface IPurchaseOrderService
{
    Task<PagedResult<PurchaseOrderDto>> GetAllAsync(QueryParameters query);
    Task<PurchaseOrderDto> GetByIdAsync(int id);
    Task<PurchaseOrderDto> CreateAsync(CreatePurchaseOrderDto dto);
    Task<PurchaseOrderDto> SubmitAsync(int id);
    Task<PurchaseOrderDto> ApproveAsync(int id);
    Task<PurchaseOrderDto> CancelAsync(int id);
}

public class PurchaseOrderService : IPurchaseOrderService
{
    private readonly IApplicationDbContext _context;
    private readonly IDocumentNumberService _docNumberService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;

    public PurchaseOrderService(
        IApplicationDbContext context,
        IDocumentNumberService docNumberService,
        ICurrentUserService currentUserService,
        IAuditService auditService)
    {
        _context = context;
        _docNumberService = docNumberService;
        _currentUserService = currentUserService;
        _auditService = auditService;
    }

    public async Task<PagedResult<PurchaseOrderDto>> GetAllAsync(QueryParameters query)
    {
        var q = _context.PurchaseOrders
            .AsNoTracking()
            .Include(po => po.Supplier)
            .Include(po => po.Warehouse)
            .Include(po => po.Items).ThenInclude(i => i.Product)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            q = q.Where(po => po.PONumber.ToLower().Contains(term) || po.Supplier.Name.ToLower().Contains(term));
        }

        q = q.OrderByDescending(po => po.OrderDate);

        var totalCount = await q.CountAsync();
        var items = await q.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToListAsync();

        return new PagedResult<PurchaseOrderDto>
        {
            Items = items.Select(MapToDto).ToList(),
            Pagination = new PaginationMeta { Page = query.Page, PageSize = query.PageSize, TotalCount = totalCount }
        };
    }

    public async Task<PurchaseOrderDto> GetByIdAsync(int id)
    {
        var po = await _context.PurchaseOrders
            .AsNoTracking()
            .Include(x => x.Supplier)
            .Include(x => x.Warehouse)
            .Include(x => x.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new NotFoundException(nameof(PurchaseOrder), id);

        return MapToDto(po);
    }

    /// <summary>
    /// Creates a Purchase Order in Draft status.
    /// IMPORTANT BUSINESS RULE: Creating a PO NEVER increases inventory.
    /// </summary>
    public async Task<PurchaseOrderDto> CreateAsync(CreatePurchaseOrderDto dto)
    {
        if (dto.Items.Count == 0)
            throw new ValidationException("Items", "Purchase order must have at least one item.");

        if (!await _context.Suppliers.AnyAsync(s => s.Id == dto.SupplierId))
            throw new NotFoundException(nameof(Supplier), dto.SupplierId);

        if (!await _context.Warehouses.AnyAsync(w => w.Id == dto.WarehouseId))
            throw new NotFoundException(nameof(Warehouse), dto.WarehouseId);

        decimal subTotal = 0, taxTotal = 0, discountTotal = 0;
        var items = new List<PurchaseOrderItem>();

        foreach (var itemDto in dto.Items)
        {
            if (itemDto.OrderedQuantity <= 0)
                throw new ValidationException("OrderedQuantity", "Ordered quantity must be greater than zero.");

            var lineGross = itemDto.OrderedQuantity * itemDto.UnitCost;
            var lineDiscount = Math.Round(lineGross * (itemDto.DiscountPercent / 100m), 2);
            var taxable = lineGross - lineDiscount;
            var lineTax = Math.Round(taxable * (itemDto.TaxPercent / 100m), 2);
            var lineTotal = taxable + lineTax;

            subTotal += lineGross;
            discountTotal += lineDiscount;
            taxTotal += lineTax;

            items.Add(new PurchaseOrderItem
            {
                ProductId = itemDto.ProductId,
                OrderedQuantity = itemDto.OrderedQuantity,
                UnitCost = itemDto.UnitCost,
                TaxPercent = itemDto.TaxPercent,
                DiscountPercent = itemDto.DiscountPercent,
                LineTotal = lineTotal,
                Notes = itemDto.Notes,
                CreatedBy = _currentUserService.UserId ?? "system",
                CreatedAt = DateTime.UtcNow
            });
        }

        var po = new PurchaseOrder
        {
            PONumber = await _docNumberService.GeneratePurchaseOrderNumberAsync(),
            SupplierId = dto.SupplierId,
            WarehouseId = dto.WarehouseId,
            Status = PurchaseOrderStatus.Draft,
            OrderDate = DateTime.UtcNow,
            ExpectedDeliveryDate = dto.ExpectedDeliveryDate,
            SubTotal = subTotal,
            TaxAmount = taxTotal,
            DiscountAmount = discountTotal,
            TotalAmount = (subTotal - discountTotal) + taxTotal,
            Notes = dto.Notes,
            Items = items,
            CreatedBy = _currentUserService.UserId ?? "system",
            CreatedAt = DateTime.UtcNow
        };

        _context.PurchaseOrders.Add(po);
        await _context.SaveChangesAsync();
        await _auditService.LogAsync("Create", nameof(PurchaseOrder), po.Id.ToString(),
            newValues: new { po.PONumber, po.TotalAmount });

        return await GetByIdAsync(po.Id);
    }

    public async Task<PurchaseOrderDto> SubmitAsync(int id)
    {
        var po = await _context.PurchaseOrders.FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new NotFoundException(nameof(PurchaseOrder), id);

        if (po.Status != PurchaseOrderStatus.Draft)
            throw new BusinessRuleViolationException("POStatus", "Only Draft purchase orders can be submitted.");

        po.Status = PurchaseOrderStatus.Submitted;
        po.UpdatedAt = DateTime.UtcNow;
        po.UpdatedBy = _currentUserService.UserId ?? "system";

        await _context.SaveChangesAsync();
        await _auditService.LogAsync("Submit", nameof(PurchaseOrder), po.Id.ToString());
        return await GetByIdAsync(po.Id);
    }

    /// <summary>
    /// Approves a Purchase Order.
    /// IMPORTANT BUSINESS RULE: Approving a PO NEVER increases inventory.
    /// Only confirmed Goods Receipts increase inventory.
    /// </summary>
    public async Task<PurchaseOrderDto> ApproveAsync(int id)
    {
        var po = await _context.PurchaseOrders.FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new NotFoundException(nameof(PurchaseOrder), id);

        if (po.Status != PurchaseOrderStatus.Draft && po.Status != PurchaseOrderStatus.Submitted)
            throw new BusinessRuleViolationException("POStatus", "Purchase order cannot be approved from its current status.");

        po.Status = PurchaseOrderStatus.Approved;
        po.ApprovedAt = DateTime.UtcNow;
        po.ApprovedBy = _currentUserService.UserId ?? "system";
        po.UpdatedAt = DateTime.UtcNow;
        po.UpdatedBy = _currentUserService.UserId ?? "system";

        await _context.SaveChangesAsync();
        await _auditService.LogAsync("Approve", nameof(PurchaseOrder), po.Id.ToString());
        return await GetByIdAsync(po.Id);
    }

    public async Task<PurchaseOrderDto> CancelAsync(int id)
    {
        var po = await _context.PurchaseOrders.FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new NotFoundException(nameof(PurchaseOrder), id);

        if (po.Status == PurchaseOrderStatus.PartiallyReceived || po.Status == PurchaseOrderStatus.FullyReceived)
            throw new BusinessRuleViolationException("POStatus", "Cannot cancel a purchase order that has already received goods.");

        po.Status = PurchaseOrderStatus.Cancelled;
        po.UpdatedAt = DateTime.UtcNow;
        po.UpdatedBy = _currentUserService.UserId ?? "system";

        await _context.SaveChangesAsync();
        await _auditService.LogAsync("Cancel", nameof(PurchaseOrder), po.Id.ToString());
        return await GetByIdAsync(po.Id);
    }

    private static PurchaseOrderDto MapToDto(PurchaseOrder po) => new()
    {
        Id = po.Id,
        PONumber = po.PONumber,
        SupplierId = po.SupplierId,
        SupplierName = po.Supplier.Name,
        WarehouseId = po.WarehouseId,
        WarehouseName = po.Warehouse.Name,
        Status = po.Status,
        OrderDate = po.OrderDate,
        ExpectedDeliveryDate = po.ExpectedDeliveryDate,
        SubTotal = po.SubTotal,
        TaxAmount = po.TaxAmount,
        DiscountAmount = po.DiscountAmount,
        TotalAmount = po.TotalAmount,
        Notes = po.Notes,
        ApprovedAt = po.ApprovedAt,
        ApprovedBy = po.ApprovedBy,
        Items = po.Items.Select(i => new PurchaseOrderItemDto
        {
            Id = i.Id,
            ProductId = i.ProductId,
            ProductName = i.Product.Name,
            SKU = i.Product.SKU,
            OrderedQuantity = i.OrderedQuantity,
            ReceivedQuantity = i.ReceivedQuantity,
            PendingQuantity = i.PendingQuantity,
            UnitCost = i.UnitCost,
            TaxPercent = i.TaxPercent,
            DiscountPercent = i.DiscountPercent,
            LineTotal = i.LineTotal,
            Notes = i.Notes
        }).ToList()
    };
}
