using StockPilot.Domain.Entities.Audit;
using StockPilot.Domain.Entities.Identity;
using StockPilot.Domain.Entities.Inventory;
using StockPilot.Domain.Entities.Masters;
using StockPilot.Domain.Entities.Purchasing;
using StockPilot.Domain.Entities.Sales;
using Microsoft.EntityFrameworkCore;

namespace StockPilot.Application.Common.Interfaces;

/// <summary>
/// Abstraction over ApplicationDbContext used by Application layer services.
/// Infrastructure layer implements this. Allows unit testing without a real DB.
/// </summary>
public interface IApplicationDbContext
{
    // Masters
    DbSet<Country> Countries { get; }
    DbSet<State> States { get; }
    DbSet<City> Cities { get; }
    DbSet<Category> Categories { get; }
    DbSet<Brand> Brands { get; }
    DbSet<UnitOfMeasure> UnitsOfMeasure { get; }
    DbSet<Product> Products { get; }
    DbSet<Warehouse> Warehouses { get; }
    DbSet<Supplier> Suppliers { get; }
    DbSet<Customer> Customers { get; }

    // Identity
    DbSet<RefreshToken> RefreshTokens { get; }

    // Inventory
    DbSet<InventoryBalance> InventoryBalances { get; }
    DbSet<InventoryTransaction> InventoryTransactions { get; }
    DbSet<StockTransfer> StockTransfers { get; }
    DbSet<StockTransferItem> StockTransferItems { get; }

    // Purchasing
    DbSet<PurchaseOrder> PurchaseOrders { get; }
    DbSet<PurchaseOrderItem> PurchaseOrderItems { get; }
    DbSet<GoodsReceipt> GoodsReceipts { get; }
    DbSet<GoodsReceiptItem> GoodsReceiptItems { get; }

    // Sales
    DbSet<SalesOrder> SalesOrders { get; }
    DbSet<SalesOrderItem> SalesOrderItems { get; }

    // Audit
    DbSet<AuditLog> AuditLogs { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
