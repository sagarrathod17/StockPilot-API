using Microsoft.EntityFrameworkCore;
using StockPilot.Application.Common.Exceptions;
using StockPilot.Application.Common.Interfaces;
using StockPilot.Application.Common.Models;
using StockPilot.Application.DTOs.Suppliers;
using StockPilot.Domain.Entities.Masters;

namespace StockPilot.Application.Services;

public interface ISupplierService
{
    Task<PagedResult<SupplierDto>> GetAllAsync(QueryParameters query);
    Task<SupplierDto> GetByIdAsync(int id);
    Task<SupplierDto> CreateAsync(CreateSupplierDto dto);
    Task<SupplierDto> UpdateAsync(int id, UpdateSupplierDto dto);
    Task DeleteAsync(int id);
}

public class SupplierService : ISupplierService
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;

    public SupplierService(
        IApplicationDbContext context,
        ICurrentUserService currentUserService,
        IAuditService auditService)
    {
        _context = context;
        _currentUserService = currentUserService;
        _auditService = auditService;
    }

    public async Task<PagedResult<SupplierDto>> GetAllAsync(QueryParameters query)
    {
        var q = _context.Suppliers
            .AsNoTracking()
            .Include(s => s.City)
            .Include(s => s.State)
            .Include(s => s.Country)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            q = q.Where(s => s.Name.ToLower().Contains(term) || (s.Email != null && s.Email.ToLower().Contains(term)));
        }

        q = query.SortDescending ? q.OrderByDescending(s => s.Name) : q.OrderBy(s => s.Name);

        var totalCount = await q.CountAsync();
        var items = await q.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToListAsync();

        return new PagedResult<SupplierDto>
        {
            Items = items.Select(MapToDto).ToList(),
            Pagination = new PaginationMeta { Page = query.Page, PageSize = query.PageSize, TotalCount = totalCount }
        };
    }

    public async Task<SupplierDto> GetByIdAsync(int id)
    {
        var supplier = await _context.Suppliers
            .AsNoTracking()
            .Include(s => s.City)
            .Include(s => s.State)
            .Include(s => s.Country)
            .FirstOrDefaultAsync(s => s.Id == id)
            ?? throw new NotFoundException(nameof(Supplier), id);

        return MapToDto(supplier);
    }

    public async Task<SupplierDto> CreateAsync(CreateSupplierDto dto)
    {
        var supplier = new Supplier
        {
            Name = dto.Name,
            ContactPerson = dto.ContactPerson,
            Email = dto.Email,
            Phone = dto.Phone,
            Website = dto.Website,
            AddressLine1 = dto.AddressLine1,
            AddressLine2 = dto.AddressLine2,
            PostalCode = dto.PostalCode,
            CityId = dto.CityId,
            StateId = dto.StateId,
            CountryId = dto.CountryId,
            TaxNumber = dto.TaxNumber,
            IsActive = dto.IsActive,
            CreatedBy = _currentUserService.UserId ?? "system",
            CreatedAt = DateTime.UtcNow
        };

        _context.Suppliers.Add(supplier);
        await _context.SaveChangesAsync();
        await _auditService.LogAsync("Create", nameof(Supplier), supplier.Id.ToString(), newValues: new { supplier.Name });

        return await GetByIdAsync(supplier.Id);
    }

    public async Task<SupplierDto> UpdateAsync(int id, UpdateSupplierDto dto)
    {
        var supplier = await _context.Suppliers.FirstOrDefaultAsync(s => s.Id == id)
            ?? throw new NotFoundException(nameof(Supplier), id);

        supplier.Name = dto.Name;
        supplier.ContactPerson = dto.ContactPerson;
        supplier.Email = dto.Email;
        supplier.Phone = dto.Phone;
        supplier.Website = dto.Website;
        supplier.AddressLine1 = dto.AddressLine1;
        supplier.AddressLine2 = dto.AddressLine2;
        supplier.PostalCode = dto.PostalCode;
        supplier.CityId = dto.CityId;
        supplier.StateId = dto.StateId;
        supplier.CountryId = dto.CountryId;
        supplier.TaxNumber = dto.TaxNumber;
        supplier.IsActive = dto.IsActive;
        supplier.UpdatedBy = _currentUserService.UserId ?? "system";
        supplier.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        await _auditService.LogAsync("Update", nameof(Supplier), supplier.Id.ToString(), newValues: new { supplier.Name });

        return await GetByIdAsync(supplier.Id);
    }

    public async Task DeleteAsync(int id)
    {
        var supplier = await _context.Suppliers.FirstOrDefaultAsync(s => s.Id == id)
            ?? throw new NotFoundException(nameof(Supplier), id);

        if (await _context.PurchaseOrders.AnyAsync(po => po.SupplierId == id))
            throw new ConflictException("Cannot delete supplier with existing purchase orders.");

        supplier.IsDeleted = true;
        supplier.DeletedAt = DateTime.UtcNow;
        supplier.DeletedBy = _currentUserService.UserId ?? "system";

        await _context.SaveChangesAsync();
        await _auditService.LogAsync("Delete", nameof(Supplier), supplier.Id.ToString(), oldValues: new { supplier.Name });
    }

    private static SupplierDto MapToDto(Supplier s) => new()
    {
        Id = s.Id,
        Name = s.Name,
        ContactPerson = s.ContactPerson,
        Email = s.Email,
        Phone = s.Phone,
        Website = s.Website,
        AddressLine1 = s.AddressLine1,
        AddressLine2 = s.AddressLine2,
        PostalCode = s.PostalCode,
        CityId = s.CityId,
        CityName = s.City?.Name,
        StateId = s.StateId,
        StateName = s.State?.Name,
        CountryId = s.CountryId,
        CountryName = s.Country?.Name,
        TaxNumber = s.TaxNumber,
        IsActive = s.IsActive,
        CreatedAt = s.CreatedAt
    };
}
