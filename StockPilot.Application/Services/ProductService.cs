using AutoMapper;
using Microsoft.EntityFrameworkCore;
using StockPilot.Application.Common.Exceptions;
using StockPilot.Application.Common.Interfaces;
using StockPilot.Application.Common.Models;
using StockPilot.Application.DTOs.Products;
using StockPilot.Domain.Entities.Masters;

namespace StockPilot.Application.Services;

public interface IProductService
{
    Task<PagedResult<ProductDto>> GetAllAsync(ProductQueryParameters query);
    Task<ProductDto> GetByIdAsync(int id);
    Task<ProductDto> CreateAsync(CreateProductDto dto);
    Task<ProductDto> UpdateAsync(int id, UpdateProductDto dto);
    Task DeleteAsync(int id);
}

public class ProductService : IProductService
{
    private readonly IApplicationDbContext _context;
    private readonly IMapper _mapper;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;

    public ProductService(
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

    public async Task<PagedResult<ProductDto>> GetAllAsync(ProductQueryParameters query)
    {
        var q = _context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Brand)
            .Include(p => p.UnitOfMeasure)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            q = q.Where(p =>
                p.Name.ToLower().Contains(term) ||
                p.SKU.ToLower().Contains(term) ||
                (p.Barcode != null && p.Barcode.ToLower().Contains(term)));
        }

        if (query.CategoryId.HasValue)
            q = q.Where(p => p.CategoryId == query.CategoryId.Value);

        if (query.BrandId.HasValue)
            q = q.Where(p => p.BrandId == query.BrandId.Value);

        if (query.IsActive.HasValue)
            q = q.Where(p => p.IsActive == query.IsActive.Value);

        q = query.SortBy?.ToLower() switch
        {
            "sku" => query.SortDescending ? q.OrderByDescending(p => p.SKU) : q.OrderBy(p => p.SKU),
            "purchaseprice" => query.SortDescending ? q.OrderByDescending(p => p.PurchasePrice) : q.OrderBy(p => p.PurchasePrice),
            "sellingprice" => query.SortDescending ? q.OrderByDescending(p => p.SellingPrice) : q.OrderBy(p => p.SellingPrice),
            "createdat" => query.SortDescending ? q.OrderByDescending(p => p.CreatedAt) : q.OrderBy(p => p.CreatedAt),
            _ => query.SortDescending ? q.OrderByDescending(p => p.Name) : q.OrderBy(p => p.Name)
        };

        var totalCount = await q.CountAsync();
        var items = await q
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync();

        return new PagedResult<ProductDto>
        {
            Items = _mapper.Map<List<ProductDto>>(items),
            Pagination = new PaginationMeta
            {
                Page = query.Page,
                PageSize = query.PageSize,
                TotalCount = totalCount
            }
        };
    }

    public async Task<ProductDto> GetByIdAsync(int id)
    {
        var product = await _context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Brand)
            .Include(p => p.UnitOfMeasure)
            .FirstOrDefaultAsync(p => p.Id == id)
            ?? throw new NotFoundException(nameof(Product), id);

        return _mapper.Map<ProductDto>(product);
    }

    public async Task<ProductDto> CreateAsync(CreateProductDto dto)
    {
        var skuExists = await _context.Products.AnyAsync(p => p.SKU == dto.SKU);
        if (skuExists)
            throw new ConflictException($"A product with SKU '{dto.SKU}' already exists.");

        if (!await _context.Categories.AnyAsync(c => c.Id == dto.CategoryId))
            throw new NotFoundException(nameof(Category), dto.CategoryId);

        if (dto.BrandId.HasValue && !await _context.Brands.AnyAsync(b => b.Id == dto.BrandId.Value))
            throw new NotFoundException(nameof(Brand), dto.BrandId.Value);

        if (!await _context.UnitsOfMeasure.AnyAsync(u => u.Id == dto.UnitOfMeasureId))
            throw new NotFoundException(nameof(UnitOfMeasure), dto.UnitOfMeasureId);

        var product = _mapper.Map<Product>(dto);
        product.CreatedBy = _currentUserService.UserId ?? "system";
        product.CreatedAt = DateTime.UtcNow;

        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        await _auditService.LogAsync("Create", nameof(Product), product.Id.ToString(), newValues: new { product.SKU, product.Name, product.PurchasePrice, product.SellingPrice });

        return await GetByIdAsync(product.Id);
    }

    public async Task<ProductDto> UpdateAsync(int id, UpdateProductDto dto)
    {
        var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == id)
            ?? throw new NotFoundException(nameof(Product), id);

        var skuExists = await _context.Products.AnyAsync(p => p.SKU == dto.SKU && p.Id != id);
        if (skuExists)
            throw new ConflictException($"Another product with SKU '{dto.SKU}' already exists.");

        if (!await _context.Categories.AnyAsync(c => c.Id == dto.CategoryId))
            throw new NotFoundException(nameof(Category), dto.CategoryId);

        if (dto.BrandId.HasValue && !await _context.Brands.AnyAsync(b => b.Id == dto.BrandId.Value))
            throw new NotFoundException(nameof(Brand), dto.BrandId.Value);

        if (!await _context.UnitsOfMeasure.AnyAsync(u => u.Id == dto.UnitOfMeasureId))
            throw new NotFoundException(nameof(UnitOfMeasure), dto.UnitOfMeasureId);

        var oldSnapshot = new { product.SKU, product.Name, product.PurchasePrice, product.SellingPrice, product.IsActive };

        _mapper.Map(dto, product);
        product.UpdatedBy = _currentUserService.UserId ?? "system";
        product.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        await _auditService.LogAsync("Update", nameof(Product), product.Id.ToString(), oldValues: oldSnapshot, newValues: new { product.SKU, product.Name, product.PurchasePrice, product.SellingPrice, product.IsActive });

        return await GetByIdAsync(product.Id);
    }

    public async Task DeleteAsync(int id)
    {
        var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == id)
            ?? throw new NotFoundException(nameof(Product), id);

        var hasStock = await _context.InventoryBalances.AnyAsync(b => b.ProductId == id && b.QuantityOnHand > 0);
        if (hasStock)
            throw new ConflictException("Cannot delete product while it has non-zero inventory balance.");

        product.IsDeleted = true;
        product.DeletedAt = DateTime.UtcNow;
        product.DeletedBy = _currentUserService.UserId ?? "system";

        await _context.SaveChangesAsync();
        await _auditService.LogAsync("Delete", nameof(Product), product.Id.ToString(), oldValues: new { product.SKU, product.Name });
    }
}
