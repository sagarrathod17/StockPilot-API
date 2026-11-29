using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using StockPilot.Domain.Entities.Identity;
using StockPilot.Domain.Entities.Inventory;
using StockPilot.Domain.Entities.Masters;
using StockPilot.Domain.Entities.Purchasing;
using StockPilot.Domain.Entities.Sales;
using StockPilot.Domain.Enums;

namespace StockPilot.Infrastructure.Persistence.Seeders;

public static class DbSeeder
{
    public static readonly string[] DefaultRoles =
    [
        "Super Admin",
        "Admin",
        "Warehouse Manager",
        "Employee",
        "Accountant"
    ];

    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;
        var logger = services.GetRequiredService<ILogger<ApplicationDbContext>>();

        try
        {
            var context = services.GetRequiredService<ApplicationDbContext>();
            var roleManager = services.GetRequiredService<RoleManager<ApplicationRole>>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

            await SeedRolesAsync(roleManager);
            await SeedAdminUserAsync(userManager);
            await SeedMasterDataAsync(context);
            await SeedSampleOperationsAsync(context);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while seeding the database.");
            throw;
        }
    }

    private static async Task SeedRolesAsync(RoleManager<ApplicationRole> roleManager)
    {
        foreach (var roleName in DefaultRoles)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new ApplicationRole(roleName)
                {
                    Description = $"{roleName} role",
                    IsActive = true
                });
            }
        }
    }

    private static async Task SeedAdminUserAsync(UserManager<ApplicationUser> userManager)
    {
        const string adminEmail = "admin@stockpilot.com";
        var adminUser = await userManager.FindByEmailAsync(adminEmail);

        if (adminUser == null)
        {
            adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                FirstName = "Super",
                LastName = "Admin",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var result = await userManager.CreateAsync(adminUser, "Admin@12345");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(adminUser, "Super Admin");
            }
        }
    }

    private static async Task SeedMasterDataAsync(ApplicationDbContext context)
    {
        if (!await context.UnitsOfMeasure.AnyAsync())
        {
            context.UnitsOfMeasure.AddRange(
                new UnitOfMeasure { Name = "Pieces", Abbreviation = "pcs", CreatedBy = "system" },
                new UnitOfMeasure { Name = "Kilogram", Abbreviation = "kg", CreatedBy = "system" },
                new UnitOfMeasure { Name = "Box", Abbreviation = "box", CreatedBy = "system" },
                new UnitOfMeasure { Name = "Litre", Abbreviation = "ltr", CreatedBy = "system" }
            );
            await context.SaveChangesAsync();
        }

        if (!await context.Countries.AnyAsync())
        {
            var india = new Country { Name = "India", Code = "IN", CreatedBy = "system" };
            var usa = new Country { Name = "United States", Code = "US", CreatedBy = "system" };
            context.Countries.AddRange(india, usa);
            await context.SaveChangesAsync();

            var mh = new State { Name = "Maharashtra", Code = "MH", CountryId = india.Id, CreatedBy = "system" };
            var gj = new State { Name = "Gujarat", Code = "GJ", CountryId = india.Id, CreatedBy = "system" };
            var ca = new State { Name = "California", Code = "CA", CountryId = usa.Id, CreatedBy = "system" };
            context.States.AddRange(mh, gj, ca);
            await context.SaveChangesAsync();

            context.Cities.AddRange(
                new City { Name = "Mumbai", StateId = mh.Id, CreatedBy = "system" },
                new City { Name = "Pune", StateId = mh.Id, CreatedBy = "system" },
                new City { Name = "Ahmedabad", StateId = gj.Id, CreatedBy = "system" },
                new City { Name = "San Francisco", StateId = ca.Id, CreatedBy = "system" }
            );
            await context.SaveChangesAsync();
        }

        if (!await context.Categories.AnyAsync())
        {
            context.Categories.AddRange(
                new Category { Name = "Electronics", Description = "Electronic devices and components", CreatedBy = "system" },
                new Category { Name = "Office Supplies", Description = "Stationery and office essentials", CreatedBy = "system" },
                new Category { Name = "Packaging", Description = "Boxes, tapes, and shipping materials", CreatedBy = "system" }
            );
            await context.SaveChangesAsync();
        }

        if (!await context.Brands.AnyAsync())
        {
            context.Brands.AddRange(
                new Brand { Name = "Generic", Description = "Standard unbranded items", CreatedBy = "system" },
                new Brand { Name = "Logitech", Description = "Computer peripherals", CreatedBy = "system" },
                new Brand { Name = "Dell", Description = "Enterprise hardware", CreatedBy = "system" }
            );
            await context.SaveChangesAsync();
        }
    }

    private static async Task SeedSampleOperationsAsync(ApplicationDbContext context)
    {
        // Warehouses
        if (!await context.Warehouses.AnyAsync())
        {
            var mumbai = await context.Cities.FirstOrDefaultAsync(c => c.Name == "Mumbai");
            var pune = await context.Cities.FirstOrDefaultAsync(c => c.Name == "Pune");
            var sf = await context.Cities.FirstOrDefaultAsync(c => c.Name == "San Francisco");
            var mh = await context.States.FirstOrDefaultAsync(s => s.Code == "MH");
            var ca = await context.States.FirstOrDefaultAsync(s => s.Code == "CA");
            var india = await context.Countries.FirstOrDefaultAsync(c => c.Code == "IN");
            var usa = await context.Countries.FirstOrDefaultAsync(c => c.Code == "US");

            context.Warehouses.AddRange(
                new Warehouse
                {
                    Name = "Mumbai Central Hub",
                    Code = "WH-MUM",
                    Description = "Primary distribution warehouse",
                    AddressLine1 = "Plot 42, MIDC Andheri East",
                    CityId = mumbai?.Id,
                    StateId = mh?.Id,
                    CountryId = india?.Id,
                    Phone = "+91-22-4000-1100",
                    Email = "mumbai.wh@stockpilot.com",
                    CreatedBy = "system"
                },
                new Warehouse
                {
                    Name = "Pune Distribution Center",
                    Code = "WH-PUN",
                    Description = "Regional fulfillment center",
                    AddressLine1 = "Sector 7, Hinjewadi Phase 2",
                    CityId = pune?.Id,
                    StateId = mh?.Id,
                    CountryId = india?.Id,
                    Phone = "+91-20-4000-2200",
                    Email = "pune.wh@stockpilot.com",
                    CreatedBy = "system"
                },
                new Warehouse
                {
                    Name = "San Francisco West Hub",
                    Code = "WH-SFO",
                    Description = "North America logistics hub",
                    AddressLine1 = "750 Harrison St",
                    CityId = sf?.Id,
                    StateId = ca?.Id,
                    CountryId = usa?.Id,
                    Phone = "+1-415-555-0140",
                    Email = "sfo.wh@stockpilot.com",
                    CreatedBy = "system"
                }
            );
            await context.SaveChangesAsync();
        }

        // Products
        if (!await context.Products.AnyAsync())
        {
            var electronics = await context.Categories.FirstAsync(c => c.Name == "Electronics");
            var office = await context.Categories.FirstAsync(c => c.Name == "Office Supplies");
            var packaging = await context.Categories.FirstAsync(c => c.Name == "Packaging");

            var dell = await context.Brands.FirstAsync(b => b.Name == "Dell");
            var logitech = await context.Brands.FirstAsync(b => b.Name == "Logitech");
            var generic = await context.Brands.FirstAsync(b => b.Name == "Generic");

            var pcs = await context.UnitsOfMeasure.FirstAsync(u => u.Abbreviation == "pcs");
            var box = await context.UnitsOfMeasure.FirstAsync(u => u.Abbreviation == "box");

            context.Products.AddRange(
                new Product { Name = "Dell Latitude 5540 Laptop", SKU = "ELEC-DEL-5540", Barcode = "8901001001", PurchasePrice = 850m, SellingPrice = 1150m, ReorderLevel = 10, MinimumStockLevel = 5, CategoryId = electronics.Id, BrandId = dell.Id, UnitOfMeasureId = pcs.Id, CreatedBy = "system" },
                new Product { Name = "Dell 27-inch 4K USB-C Monitor", SKU = "ELEC-DEL-274K", Barcode = "8901001002", PurchasePrice = 320m, SellingPrice = 449m, ReorderLevel = 8, MinimumStockLevel = 4, CategoryId = electronics.Id, BrandId = dell.Id, UnitOfMeasureId = pcs.Id, CreatedBy = "system" },
                new Product { Name = "Logitech MX Master 3S Mouse", SKU = "ELEC-LOG-MX3S", Barcode = "8901001003", PurchasePrice = 65m, SellingPrice = 99m, ReorderLevel = 15, MinimumStockLevel = 5, CategoryId = electronics.Id, BrandId = logitech.Id, UnitOfMeasureId = pcs.Id, CreatedBy = "system" },
                new Product { Name = "Logitech K380 Wireless Keyboard", SKU = "ELEC-LOG-K380", Barcode = "8901001004", PurchasePrice = 28m, SellingPrice = 45m, ReorderLevel = 20, MinimumStockLevel = 8, CategoryId = electronics.Id, BrandId = logitech.Id, UnitOfMeasureId = pcs.Id, CreatedBy = "system" },
                new Product { Name = "A4 Premium Copy Paper (5 Reams)", SKU = "OFF-PAP-A405", Barcode = "8902002001", PurchasePrice = 18m, SellingPrice = 28m, ReorderLevel = 30, MinimumStockLevel = 10, CategoryId = office.Id, BrandId = generic.Id, UnitOfMeasureId = box.Id, CreatedBy = "system" },
                new Product { Name = "Ergonomic Mesh Office Chair", SKU = "OFF-CHR-ERG1", Barcode = "8902002002", PurchasePrice = 140m, SellingPrice = 220m, ReorderLevel = 6, MinimumStockLevel = 2, CategoryId = office.Id, BrandId = generic.Id, UnitOfMeasureId = pcs.Id, CreatedBy = "system" },
                new Product { Name = "Corrugated Shipping Box (Medium)", SKU = "PKG-BOX-MED1", Barcode = "8903003001", PurchasePrice = 12m, SellingPrice = 20m, ReorderLevel = 50, MinimumStockLevel = 20, CategoryId = packaging.Id, BrandId = generic.Id, UnitOfMeasureId = box.Id, CreatedBy = "system" },
                new Product { Name = "Heavy Duty Packing Tape (6 Pack)", SKU = "PKG-TAP-HD06", Barcode = "8903003002", PurchasePrice = 8m, SellingPrice = 15m, ReorderLevel = 25, MinimumStockLevel = 10, CategoryId = packaging.Id, BrandId = generic.Id, UnitOfMeasureId = box.Id, CreatedBy = "system" }
            );
            await context.SaveChangesAsync();
        }

        // Suppliers
        if (!await context.Suppliers.AnyAsync())
        {
            context.Suppliers.AddRange(
                new Supplier { Name = "TechSource Distributors Pvt Ltd", ContactPerson = "Rajesh Mehta", Email = "orders@techsource.in", Phone = "+91-98201-11223", AddressLine1 = "Lamington Road, Mumbai", TaxNumber = "27AABCT1234A1Z5", CreatedBy = "system" },
                new Supplier { Name = "Global Office Essentials", ContactPerson = "Anita Sharma", Email = "supply@globaloffice.com", Phone = "+91-98201-44556", AddressLine1 = "Nariman Point, Mumbai", TaxNumber = "27AABCG5678B1Z2", CreatedBy = "system" },
                new Supplier { Name = "PackRight Industrial Solutions", ContactPerson = "Vikram Patel", Email = "sales@packright.co", Phone = "+91-98250-77889", AddressLine1 = "GIDC Estate, Ahmedabad", TaxNumber = "24AABCP9012C1Z9", CreatedBy = "system" }
            );
            await context.SaveChangesAsync();
        }

        // Customers
        if (!await context.Customers.AnyAsync())
        {
            context.Customers.AddRange(
                new Customer { Name = "Apex Enterprise Solutions", ContactPerson = "Neha Kapoor", Email = "procurement@apexent.com", Phone = "+91-98111-22334", AddressLine1 = "BKC, Mumbai", CreatedBy = "system" },
                new Customer { Name = "Nova Retail Corp", ContactPerson = "David Chen", Email = "buying@novaretail.io", Phone = "+1-415-555-0199", AddressLine1 = "Market St, San Francisco", CreatedBy = "system" }
            );
            await context.SaveChangesAsync();
        }

        // Inventory Balances & Transactions (if empty)
        if (!await context.InventoryBalances.AnyAsync())
        {
            var whMum = await context.Warehouses.FirstAsync(w => w.Code == "WH-MUM");
            var whPun = await context.Warehouses.FirstAsync(w => w.Code == "WH-PUN");
            var whSfo = await context.Warehouses.FirstAsync(w => w.Code == "WH-SFO");
            var products = await context.Products.ToListAsync();

            var seedBalances = new List<(Product p, Warehouse w, decimal qty, decimal cost, int daysAgo)>
            {
                (products[0], whMum, 28, 850m, 6),   // Dell Laptop - healthy
                (products[0], whPun, 4, 850m, 5),    // Dell Laptop - LOW STOCK (reorder 10)
                (products[1], whMum, 18, 320m, 5),   // Dell Monitor - healthy
                (products[1], whSfo, 0, 320m, 4),    // Dell Monitor - OUT OF STOCK
                (products[2], whMum, 45, 65m, 4),    // MX Master - healthy
                (products[3], whPun, 12, 28m, 3),    // K380 - LOW STOCK (reorder 20)
                (products[4], whMum, 120, 18m, 3),   // Copy Paper - healthy
                (products[5], whPun, 15, 140m, 2),   // Office Chair - healthy
                (products[6], whMum, 240, 12m, 2),   // Shipping Box - healthy
                (products[7], whSfo, 10, 8m, 1)      // Packing Tape - LOW STOCK (reorder 25)
            };

            foreach (var (p, w, qty, cost, daysAgo) in seedBalances)
            {
                context.InventoryBalances.Add(new InventoryBalance
                {
                    ProductId = p.Id,
                    WarehouseId = w.Id,
                    QuantityOnHand = qty,
                    AverageCost = cost,
                    CreatedBy = "system"
                });

                if (qty > 0)
                {
                    context.InventoryTransactions.Add(new InventoryTransaction
                    {
                        ProductId = p.Id,
                        WarehouseId = w.Id,
                        TransactionType = TransactionType.OpeningBalance,
                        Quantity = qty,
                        UnitCost = cost,
                        BalanceAfter = qty,
                        ReferenceType = "OpeningBalance",
                        ReferenceNumber = $"OB-{w.Code}-{p.Id}",
                        Notes = "Initial stock seed",
                        TransactionDate = DateTime.UtcNow.AddDays(-daysAgo),
                        CreatedBy = "system"
                    });
                }
            }

            // Add a few outbound transactions for chart variety
            context.InventoryTransactions.AddRange(
                new InventoryTransaction
                {
                    ProductId = products[2].Id,
                    WarehouseId = whMum.Id,
                    TransactionType = TransactionType.SalesDeduction,
                    Quantity = -12,
                    UnitCost = 65m,
                    BalanceAfter = 45,
                    ReferenceType = "SalesOrder",
                    ReferenceNumber = "SO-SEED-0001",
                    TransactionDate = DateTime.UtcNow.AddDays(-2),
                    CreatedBy = "system"
                },
                new InventoryTransaction
                {
                    ProductId = products[4].Id,
                    WarehouseId = whMum.Id,
                    TransactionType = TransactionType.StockOut,
                    Quantity = -25,
                    UnitCost = 18m,
                    BalanceAfter = 120,
                    ReferenceType = "ManualStockOut",
                    ReferenceNumber = "OUT-SEED-0001",
                    TransactionDate = DateTime.UtcNow.AddDays(-1),
                    CreatedBy = "system"
                }
            );

            await context.SaveChangesAsync();
        }

        // Purchase Orders & Goods Receipts (if empty)
        if (!await context.PurchaseOrders.AnyAsync())
        {
            var whMum = await context.Warehouses.FirstAsync(w => w.Code == "WH-MUM");
            var whPun = await context.Warehouses.FirstAsync(w => w.Code == "WH-PUN");
            var sup1 = await context.Suppliers.FirstAsync();
            var sup2 = await context.Suppliers.Skip(1).FirstAsync();
            var products = await context.Products.ToListAsync();

            var po1 = new PurchaseOrder
            {
                PONumber = "PO-20261125-0001",
                SupplierId = sup1.Id,
                WarehouseId = whMum.Id,
                Status = PurchaseOrderStatus.FullyReceived,
                OrderDate = DateTime.UtcNow.AddDays(-4),
                SubTotal = 8500m,
                TotalAmount = 8500m,
                ApprovedAt = DateTime.UtcNow.AddDays(-3),
                ApprovedBy = "system",
                CreatedBy = "system",
                Items =
                [
                    new PurchaseOrderItem
                    {
                        ProductId = products[0].Id,
                        OrderedQuantity = 10,
                        ReceivedQuantity = 10,
                        UnitCost = 850m,
                        LineTotal = 8500m,
                        CreatedBy = "system"
                    }
                ]
            };

            var po2 = new PurchaseOrder
            {
                PONumber = "PO-20261128-0002",
                SupplierId = sup2.Id,
                WarehouseId = whPun.Id,
                Status = PurchaseOrderStatus.Approved,
                OrderDate = DateTime.UtcNow.AddDays(-1),
                ExpectedDeliveryDate = DateTime.UtcNow.AddDays(3),
                SubTotal = 1400m,
                TotalAmount = 1400m,
                ApprovedAt = DateTime.UtcNow,
                ApprovedBy = "system",
                Notes = "Ready for Goods Receipt",
                CreatedBy = "system",
                Items =
                [
                    new PurchaseOrderItem
                    {
                        ProductId = products[5].Id,
                        OrderedQuantity = 10,
                        ReceivedQuantity = 0,
                        UnitCost = 140m,
                        LineTotal = 1400m,
                        CreatedBy = "system"
                    }
                ]
            };

            context.PurchaseOrders.AddRange(po1, po2);
            await context.SaveChangesAsync();

            context.GoodsReceipts.Add(new GoodsReceipt
            {
                ReceiptNumber = "GR-20261126-0001",
                PurchaseOrderId = po1.Id,
                WarehouseId = whMum.Id,
                Status = GoodsReceiptStatus.Confirmed,
                ReceiptDate = DateTime.UtcNow.AddDays(-3),
                IsProcessed = true,
                ProcessedAt = DateTime.UtcNow.AddDays(-3),
                ConfirmedAt = DateTime.UtcNow.AddDays(-3),
                ConfirmedBy = "system",
                CreatedBy = "system",
                Items =
                [
                    new GoodsReceiptItem
                    {
                        PurchaseOrderItemId = po1.Items.First().Id,
                        ProductId = products[0].Id,
                        ReceivedQuantity = 10,
                        RejectedQuantity = 0,
                        UnitCost = 850m,
                        CreatedBy = "system"
                    }
                ]
            });
            await context.SaveChangesAsync();
        }

        // Stock Transfers (if empty)
        if (!await context.StockTransfers.AnyAsync())
        {
            var whMum = await context.Warehouses.FirstAsync(w => w.Code == "WH-MUM");
            var whPun = await context.Warehouses.FirstAsync(w => w.Code == "WH-PUN");
            var prod = await context.Products.FirstAsync();

            context.StockTransfers.Add(new StockTransfer
            {
                TransferNumber = "TRF-20261128-0001",
                SourceWarehouseId = whMum.Id,
                DestinationWarehouseId = whPun.Id,
                Status = TransferStatus.Dispatched,
                TransferDate = DateTime.UtcNow.AddDays(-1),
                DispatchedAt = DateTime.UtcNow.AddDays(-1),
                DispatchedBy = "system",
                Notes = "Replenishing Pune hub",
                CreatedBy = "system",
                Items =
                [
                    new StockTransferItem
                    {
                        ProductId = prod.Id,
                        RequestedQuantity = 5,
                        DispatchedQuantity = 5,
                        CreatedBy = "system"
                    }
                ]
            });
            await context.SaveChangesAsync();
        }

        // Sales Orders (if empty)
        if (!await context.SalesOrders.AnyAsync())
        {
            var whMum = await context.Warehouses.FirstAsync(w => w.Code == "WH-MUM");
            var cust = await context.Customers.FirstAsync();
            var prod = await context.Products.Skip(2).FirstAsync();

            context.SalesOrders.Add(new SalesOrder
            {
                SONumber = "SO-20261127-0001",
                CustomerId = cust.Id,
                WarehouseId = whMum.Id,
                Status = SalesOrderStatus.Confirmed,
                OrderDate = DateTime.UtcNow.AddDays(-2),
                ConfirmedAt = DateTime.UtcNow.AddDays(-2),
                ConfirmedBy = "system",
                SubTotal = 1188m,
                TotalAmount = 1188m,
                CreatedBy = "system",
                Items =
                [
                    new SalesOrderItem
                    {
                        ProductId = prod.Id,
                        Quantity = 12,
                        UnitPrice = 99m,
                        LineTotal = 1188m,
                        CreatedBy = "system"
                    }
                ]
            });
            await context.SaveChangesAsync();
        }
    }
}
