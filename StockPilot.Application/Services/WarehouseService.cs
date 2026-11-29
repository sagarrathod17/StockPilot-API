using AutoMapper;
using Microsoft.EntityFrameworkCore;
using StockPilot.Application.Common.Exceptions;
using StockPilot.Application.Common.Interfaces;
using StockPilot.Application.Common.Models;
using StockPilot.Application.DTOs.Warehouses;
using StockPilot.Domain.Entities.Masters;

namespace StockPilot.Application.Services;

public interface IWarehouseService
{
    Task<PagedResult<WarehouseDto>> GetAllAsync(QueryParameters query);
    Task<WarehouseDto> GetByIdAsync(int id);
    Task<WarehouseDto> CreateAsync(CreateWarehouseDto dto);
    Task<WarehouseDto> UpdateAsync(int id, UpdateWarehouseDto dto);
    Task DeleteAsync(int id);
}

public class WarehouseService : IWarehouseService
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;

    public WarehouseService(
        IApplicationDbContext context,
        ICurrentUserService currentUserService,
        IAuditService auditService)
    {
        _context = context;
        _currentUserService = currentUserService;
        _auditService = auditService;
    }

    public async Task<PagedResult<WarehouseDto>> GetAllAsync(QueryParameters query)
    {
        var q = _context.Warehouses
            .AsNoTracking()
            .Include(w => w.City)
            .Include(w => w.State)
            .Include(w => w.Country)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            q = q.Where(w => w.Name.ToLower().Contains(term) || w.Code.ToLower().Contains(term));
        }

        q = query.SortDescending ? q.OrderByDescending(w => w.Name) : q.OrderBy(w => w.Name);

        var totalCount = await q.CountAsync();
        var items = await q.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToListAsync();

        return new PagedResult<WarehouseDto>
        {
            Items = items.Select(MapToDto).ToList(),
            Pagination = new PaginationMeta { Page = query.Page, PageSize = query.PageSize, TotalCount = totalCount }
        };
    }

    public async Task<WarehouseDto> GetByIdAsync(int id)
    {
        var warehouse = await _context.Warehouses
            .AsNoTracking()
            .Include(w => w.City)
            .Include(w => w.State)
            .Include(w => w.Country)
            .FirstOrDefaultAsync(w => w.Id == id)
            ?? throw new NotFoundException(nameof(Warehouse), id);

        return MapToDto(warehouse);
    }

    public async Task<WarehouseDto> CreateAsync(CreateWarehouseDto dto)
    {
        if (await _context.Warehouses.AnyAsync(w => w.Code == dto.Code))
            throw new ConflictException($"Warehouse code '{dto.Code}' already exists.");

        var warehouse = new Warehouse
        {
            Name = dto.Name,
            Code = dto.Code,
            Description = dto.Description,
            IsActive = dto.IsActive,
            AddressLine1 = dto.AddressLine1,
            AddressLine2 = dto.AddressLine2,
            PostalCode = dto.PostalCode,
            CityId = dto.CityId,
            StateId = dto.StateId,
            CountryId = dto.CountryId,
            Phone = dto.Phone,
            Email = dto.Email,
            ManagerUserId = dto.ManagerUserId,
            CreatedBy = _currentUserService.UserId ?? "system",
            CreatedAt = DateTime.UtcNow
        };

        _context.Warehouses.Add(warehouse);
        await _context.SaveChangesAsync();
        await _auditService.LogAsync("Create", nameof(Warehouse), warehouse.Id.ToString(), newValues: new { warehouse.Code, warehouse.Name });

        return await GetByIdAsync(warehouse.Id);
    }

    public async Task<WarehouseDto> UpdateAsync(int id, UpdateWarehouseDto dto)
    {
        var warehouse = await _context.Warehouses.FirstOrDefaultAsync(w => w.Id == id)
            ?? throw new NotFoundException(nameof(Warehouse), id);

        if (await _context.Warehouses.AnyAsync(w => w.Code == dto.Code && w.Id != id))
            throw new ConflictException($"Warehouse code '{dto.Code}' already exists.");

        warehouse.Name = dto.Name;
        warehouse.Code = dto.Code;
        warehouse.Description = dto.Description;
        warehouse.IsActive = dto.IsActive;
        warehouse.AddressLine1 = dto.AddressLine1;
        warehouse.AddressLine2 = dto.AddressLine2;
        warehouse.PostalCode = dto.PostalCode;
        warehouse.CityId = dto.CityId;
        warehouse.StateId = dto.StateId;
        warehouse.CountryId = dto.CountryId;
        warehouse.Phone = dto.Phone;
        warehouse.Email = dto.Email;
        warehouse.ManagerUserId = dto.ManagerUserId;
        warehouse.UpdatedBy = _currentUserService.UserId ?? "system";
        warehouse.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        await _auditService.LogAsync("Update", nameof(Warehouse), warehouse.Id.ToString(), newValues: new { warehouse.Code, warehouse.Name });

        return await GetByIdAsync(warehouse.Id);
    }

    public async Task DeleteAsync(int id)
    {
        var warehouse = await _context.Warehouses.FirstOrDefaultAsync(w => w.Id == id)
            ?? throw new NotFoundException(nameof(Warehouse), id);

        if (await _context.InventoryBalances.AnyAsync(b => b.WarehouseId == id && b.QuantityOnHand > 0))
            throw new ConflictException("Cannot delete warehouse while it has non-zero inventory.");

        warehouse.IsDeleted = true;
        warehouse.DeletedAt = DateTime.UtcNow;
        warehouse.DeletedBy = _currentUserService.UserId ?? "system";

        await _context.SaveChangesAsync();
        await _auditService.LogAsync("Delete", nameof(Warehouse), warehouse.Id.ToString(), oldValues: new { warehouse.Code, warehouse.Name });
    }

    private static WarehouseDto MapToDto(Warehouse w) => new()
    {
        Id = w.Id,
        Name = w.Name,
        Code = w.Code,
        Description = w.Description,
        IsActive = w.IsActive,
        AddressLine1 = w.AddressLine1,
        AddressLine2 = w.AddressLine2,
        PostalCode = w.PostalCode,
        CityId = w.CityId,
        CityName = w.City?.Name,
        StateId = w.StateId,
        StateName = w.State?.Name,
        CountryId = w.CountryId,
        CountryName = w.Country?.Name,
        Phone = w.Phone,
        Email = w.Email,
        ManagerUserId = w.ManagerUserId,
        CreatedAt = w.CreatedAt
    };
}
