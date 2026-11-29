using AutoMapper;
using Microsoft.EntityFrameworkCore;
using StockPilot.Application.Common.Exceptions;
using StockPilot.Application.Common.Interfaces;
using StockPilot.Application.Common.Models;
using StockPilot.Application.DTOs.Brands;
using StockPilot.Domain.Entities.Masters;

namespace StockPilot.Application.Services;

public interface IBrandService
{
    Task<PagedResult<BrandDto>> GetAllAsync(QueryParameters query);
    Task<BrandDto> GetByIdAsync(int id);
    Task<BrandDto> CreateAsync(CreateBrandDto dto);
    Task<BrandDto> UpdateAsync(int id, UpdateBrandDto dto);
    Task DeleteAsync(int id);
}

public class BrandService : IBrandService
{
    private readonly IApplicationDbContext _context;
    private readonly IMapper _mapper;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;

    public BrandService(
        IApplicationDbContext context,
        IMapper mapper,
        ICurrentUserService currentUserService,
        IAuditService auditService)
    {
        _context = context;
        _mapper = mapper;
        _currentUserService = currentUserService;
        _auditService = auditService;
    }

    public async Task<PagedResult<BrandDto>> GetAllAsync(QueryParameters query)
    {
        var q = _context.Brands.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            q = q.Where(b => b.Name.ToLower().Contains(term));
        }

        q = query.SortDescending ? q.OrderByDescending(b => b.Name) : q.OrderBy(b => b.Name);

        var totalCount = await q.CountAsync();
        var items = await q.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToListAsync();

        return new PagedResult<BrandDto>
        {
            Items = _mapper.Map<List<BrandDto>>(items),
            Pagination = new PaginationMeta { Page = query.Page, PageSize = query.PageSize, TotalCount = totalCount }
        };
    }

    public async Task<BrandDto> GetByIdAsync(int id)
    {
        var brand = await _context.Brands.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id)
            ?? throw new NotFoundException(nameof(Brand), id);

        return _mapper.Map<BrandDto>(brand);
    }

    public async Task<BrandDto> CreateAsync(CreateBrandDto dto)
    {
        var brand = _mapper.Map<Brand>(dto);
        brand.CreatedBy = _currentUserService.UserId ?? "system";
        brand.CreatedAt = DateTime.UtcNow;

        _context.Brands.Add(brand);
        await _context.SaveChangesAsync();
        await _auditService.LogAsync("Create", nameof(Brand), brand.Id.ToString(), newValues: new { brand.Name });

        return _mapper.Map<BrandDto>(brand);
    }

    public async Task<BrandDto> UpdateAsync(int id, UpdateBrandDto dto)
    {
        var brand = await _context.Brands.FirstOrDefaultAsync(b => b.Id == id)
            ?? throw new NotFoundException(nameof(Brand), id);

        _mapper.Map(dto, brand);
        brand.UpdatedBy = _currentUserService.UserId ?? "system";
        brand.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        await _auditService.LogAsync("Update", nameof(Brand), brand.Id.ToString(), newValues: new { brand.Name });

        return _mapper.Map<BrandDto>(brand);
    }

    public async Task DeleteAsync(int id)
    {
        var brand = await _context.Brands.FirstOrDefaultAsync(b => b.Id == id)
            ?? throw new NotFoundException(nameof(Brand), id);

        if (await _context.Products.AnyAsync(p => p.BrandId == id))
            throw new ConflictException("Cannot delete brand because it has assigned products.");

        brand.IsDeleted = true;
        brand.DeletedAt = DateTime.UtcNow;
        brand.DeletedBy = _currentUserService.UserId ?? "system";

        await _context.SaveChangesAsync();
        await _auditService.LogAsync("Delete", nameof(Brand), brand.Id.ToString(), oldValues: new { brand.Name });
    }
}
