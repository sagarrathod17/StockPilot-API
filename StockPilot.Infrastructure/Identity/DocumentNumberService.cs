using Microsoft.EntityFrameworkCore;
using StockPilot.Application.Common.Interfaces;
using StockPilot.Infrastructure.Persistence;

namespace StockPilot.Infrastructure.Identity;

public class DocumentNumberService : IDocumentNumberService
{
    private readonly ApplicationDbContext _context;
    private static readonly SemaphoreSlim _semaphore = new(1, 1);

    public DocumentNumberService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<string> GeneratePurchaseOrderNumberAsync()
        => await GenerateNumberAsync("PO", () => _context.PurchaseOrders.CountAsync());

    public async Task<string> GenerateGoodsReceiptNumberAsync()
        => await GenerateNumberAsync("GR", () => _context.GoodsReceipts.CountAsync());

    public async Task<string> GenerateSalesOrderNumberAsync()
        => await GenerateNumberAsync("SO", () => _context.SalesOrders.CountAsync());

    public async Task<string> GenerateTransferNumberAsync()
        => await GenerateNumberAsync("TRF", () => _context.StockTransfers.CountAsync());

    private static async Task<string> GenerateNumberAsync(string prefix, Func<Task<int>> getCount)
    {
        await _semaphore.WaitAsync();
        try
        {
            var count = await getCount();
            var date = DateTime.UtcNow.ToString("yyyyMMdd");
            return $"{prefix}-{date}-{(count + 1):D4}";
        }
        finally
        {
            _semaphore.Release();
        }
    }
}
