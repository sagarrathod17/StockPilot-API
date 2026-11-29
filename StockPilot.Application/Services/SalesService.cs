using Microsoft.EntityFrameworkCore;
using StockPilot.Application.Common.Exceptions;
using StockPilot.Application.Common.Interfaces;
using StockPilot.Application.Common.Models;
using StockPilot.Application.DTOs.Sales;
using StockPilot.Domain.Entities.Masters;
using StockPilot.Domain.Entities.Sales;
using StockPilot.Domain.Enums;
using StockPilot.Domain.Exceptions;

namespace StockPilot.Application.Services;

public interface ISalesService
{
    Task<PagedResult<SalesOrderDto>> GetAllAsync(QueryParameters query);
    Task<SalesOrderDto> GetByIdAsync(int id);
    Task<SalesOrderDto> CreateAsync(CreateSalesOrderDto dto);
    Task<SalesOrderDto> ConfirmAsync(int id);
    Task<SalesOrderDto> CancelAsync(int id);
    Task<List<CustomerDto>> GetCustomersAsync();
    Task<CustomerDto> CreateCustomerAsync(CreateCustomerDto dto);
}

public class SalesService : ISalesService
{
    private readonly IApplicationDbContext _context;
    private readonly IInventoryService _inventoryService;
    private readonly IDocumentNumberService _docNumberService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;

    public SalesService(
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

    public async Task<PagedResult<SalesOrderDto>> GetAllAsync(QueryParameters query)
    {
        var q = _context.SalesOrders
            .AsNoTracking()
            .Include(s => s.Customer)
            .Include(s => s.Warehouse)
            .Include(s => s.Items).ThenInclude(i => i.Product)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            q = q.Where(s => s.SONumber.ToLower().Contains(term) || (s.Customer != null && s.Customer.Name.ToLower().Contains(term)));
        }

        q = q.OrderByDescending(s => s.OrderDate);

        var totalCount = await q.CountAsync();
        var items = await q.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToListAsync();

        return new PagedResult<SalesOrderDto>
        {
            Items = items.Select(MapToDto).ToList(),
            Pagination = new PaginationMeta { Page = query.Page, PageSize = query.PageSize, TotalCount = totalCount }
        };
    }

    public async Task<SalesOrderDto> GetByIdAsync(int id)
    {
        var so = await _context.SalesOrders
            .AsNoTracking()
            .Include(s => s.Customer)
            .Include(s => s.Warehouse)
            .Include(s => s.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(s => s.Id == id)
            ?? throw new NotFoundException(nameof(SalesOrder), id);

        return MapToDto(so);
    }

    public async Task<SalesOrderDto> CreateAsync(CreateSalesOrderDto dto)
    {
        if (dto.Items.Count == 0)
            throw new ValidationException("Items", "Sales order must have at least one item.");

        if (dto.CustomerId.HasValue && !await _context.Customers.AnyAsync(c => c.Id == dto.CustomerId.Value))
            throw new NotFoundException(nameof(Customer), dto.CustomerId.Value);

        if (!await _context.Warehouses.AnyAsync(w => w.Id == dto.WarehouseId))
            throw new NotFoundException(nameof(Warehouse), dto.WarehouseId);

        decimal subTotal = 0, taxTotal = 0, discountTotal = 0;
        var items = new List<SalesOrderItem>();

        foreach (var itemDto in dto.Items)
        {
            if (itemDto.Quantity <= 0)
                throw new ValidationException("Quantity", "Quantity must be greater than zero.");

            var lineGross = itemDto.Quantity * itemDto.UnitPrice;
            var lineDiscount = Math.Round(lineGross * (itemDto.DiscountPercent / 100m), 2);
            var taxable = lineGross - lineDiscount;
            var lineTax = Math.Round(taxable * (itemDto.TaxPercent / 100m), 2);
            var lineTotal = taxable + lineTax;

            subTotal += lineGross;
            discountTotal += lineDiscount;
            taxTotal += lineTax;

            items.Add(new SalesOrderItem
            {
                ProductId = itemDto.ProductId,
                Quantity = itemDto.Quantity,
                UnitPrice = itemDto.UnitPrice,
                TaxPercent = itemDto.TaxPercent,
                DiscountPercent = itemDto.DiscountPercent,
                LineTotal = lineTotal,
                Notes = itemDto.Notes,
                CreatedBy = _currentUserService.UserId ?? "system",
                CreatedAt = DateTime.UtcNow
            });
        }

        var so = new SalesOrder
        {
            SONumber = await _docNumberService.GenerateSalesOrderNumberAsync(),
            CustomerId = dto.CustomerId,
            WarehouseId = dto.WarehouseId,
            Status = SalesOrderStatus.Draft,
            OrderDate = DateTime.UtcNow,
            SubTotal = subTotal,
            TaxAmount = taxTotal,
            DiscountAmount = discountTotal,
            TotalAmount = (subTotal - discountTotal) + taxTotal,
            Notes = dto.Notes,
            Items = items,
            CreatedBy = _currentUserService.UserId ?? "system",
            CreatedAt = DateTime.UtcNow
        };

        _context.SalesOrders.Add(so);
        await _context.SaveChangesAsync();
        await _auditService.LogAsync("Create", nameof(SalesOrder), so.Id.ToString(), newValues: new { so.SONumber, so.TotalAmount });

        return await GetByIdAsync(so.Id);
    }

    public async Task<SalesOrderDto> ConfirmAsync(int id)
    {
        var so = await _context.SalesOrders
            .Include(s => s.Items)
            .FirstOrDefaultAsync(s => s.Id == id)
            ?? throw new NotFoundException(nameof(SalesOrder), id);

        if (so.Status != SalesOrderStatus.Draft)
            throw new BusinessRuleViolationException("SalesOrderStatus", "Only Draft sales orders can be confirmed.");

        foreach (var item in so.Items)
        {
            await _inventoryService.ApplyMovementAsync(
                item.ProductId,
                so.WarehouseId,
                -item.Quantity,
                unitCost: null,
                TransactionType.SalesDeduction,
                referenceType: nameof(SalesOrder),
                referenceId: so.Id,
                referenceNumber: so.SONumber,
                notes: $"Sales order {so.SONumber}",
                saveChanges: false);
        }

        so.Status = SalesOrderStatus.Confirmed;
        so.ConfirmedAt = DateTime.UtcNow;
        so.ConfirmedBy = _currentUserService.UserId ?? "system";
        so.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        await _auditService.LogAsync("Confirm", nameof(SalesOrder), so.Id.ToString(), newValues: new { so.SONumber });

        return await GetByIdAsync(so.Id);
    }

    public async Task<SalesOrderDto> CancelAsync(int id)
    {
        var so = await _context.SalesOrders.FirstOrDefaultAsync(s => s.Id == id)
            ?? throw new NotFoundException(nameof(SalesOrder), id);

        if (so.Status != SalesOrderStatus.Draft)
            throw new BusinessRuleViolationException("SalesOrderStatus", "Only Draft sales orders can be cancelled.");

        so.Status = SalesOrderStatus.Cancelled;
        so.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        await _auditService.LogAsync("Cancel", nameof(SalesOrder), so.Id.ToString());

        return await GetByIdAsync(so.Id);
    }

    public async Task<List<CustomerDto>> GetCustomersAsync()
    {
        var list = await _context.Customers.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
        return list.Select(c => new CustomerDto
        {
            Id = c.Id,
            Name = c.Name,
            ContactPerson = c.ContactPerson,
            Email = c.Email,
            Phone = c.Phone,
            AddressLine1 = c.AddressLine1,
            TaxNumber = c.TaxNumber,
            IsActive = c.IsActive
        }).ToList();
    }

    public async Task<CustomerDto> CreateCustomerAsync(CreateCustomerDto dto)
    {
        var customer = new Customer
        {
            Name = dto.Name,
            ContactPerson = dto.ContactPerson,
            Email = dto.Email,
            Phone = dto.Phone,
            AddressLine1 = dto.AddressLine1,
            TaxNumber = dto.TaxNumber,
            IsActive = dto.IsActive,
            CreatedBy = _currentUserService.UserId ?? "system",
            CreatedAt = DateTime.UtcNow
        };
        _context.Customers.Add(customer);
        await _context.SaveChangesAsync();

        return new CustomerDto
        {
            Id = customer.Id,
            Name = customer.Name,
            ContactPerson = customer.ContactPerson,
            Email = customer.Email,
            Phone = customer.Phone,
            AddressLine1 = customer.AddressLine1,
            TaxNumber = customer.TaxNumber,
            IsActive = customer.IsActive
        };
    }

    private static SalesOrderDto MapToDto(SalesOrder s) => new()
    {
        Id = s.Id,
        SONumber = s.SONumber,
        CustomerId = s.CustomerId,
        CustomerName = s.Customer?.Name,
        WarehouseId = s.WarehouseId,
        WarehouseName = s.Warehouse.Name,
        Status = s.Status,
        OrderDate = s.OrderDate,
        SubTotal = s.SubTotal,
        TaxAmount = s.TaxAmount,
        DiscountAmount = s.DiscountAmount,
        TotalAmount = s.TotalAmount,
        Notes = s.Notes,
        ConfirmedAt = s.ConfirmedAt,
        Items = s.Items.Select(i => new SalesOrderItemDto
        {
            Id = i.Id,
            ProductId = i.ProductId,
            ProductName = i.Product.Name,
            SKU = i.Product.SKU,
            Quantity = i.Quantity,
            UnitPrice = i.UnitPrice,
            TaxPercent = i.TaxPercent,
            DiscountPercent = i.DiscountPercent,
            LineTotal = i.LineTotal,
            Notes = i.Notes
        }).ToList()
    };
}
