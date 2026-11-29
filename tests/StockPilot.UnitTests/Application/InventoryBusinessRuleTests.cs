using Microsoft.EntityFrameworkCore;
using Moq;
using StockPilot.Application.Common.Interfaces;
using StockPilot.Application.DTOs.GoodsReceipts;
using StockPilot.Application.DTOs.Inventory;
using StockPilot.Application.DTOs.PurchaseOrders;
using StockPilot.Application.DTOs.Transfers;
using StockPilot.Application.Services;
using StockPilot.Domain.Entities.Masters;
using StockPilot.Domain.Enums;
using StockPilot.Domain.Exceptions;
using StockPilot.Infrastructure.Identity;
using StockPilot.Infrastructure.Persistence;

namespace StockPilot.UnitTests.Application;

public class InventoryBusinessRuleTests
{
    private static ApplicationDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    private static (Mock<ICurrentUserService> user, Mock<IAuditService> audit) CreateMocks()
    {
        var user = new Mock<ICurrentUserService>();
        user.Setup(x => x.UserId).Returns("test-user");
        var audit = new Mock<IAuditService>();
        audit.Setup(x => x.LogAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(),
            It.IsAny<object?>(), It.IsAny<object?>(), It.IsAny<bool>(), It.IsAny<string?>()))
            .Returns(Task.CompletedTask);
        return (user, audit);
    }

    private static async Task<(Product product, Warehouse wh1, Warehouse wh2, Supplier supplier)> SeedBasicsAsync(ApplicationDbContext db)
    {
        var cat = new Category { Name = "Electronics", CreatedBy = "test" };
        var uom = new UnitOfMeasure { Name = "Pieces", Abbreviation = "pcs", CreatedBy = "test" };
        db.Categories.Add(cat);
        db.UnitsOfMeasure.Add(uom);
        await db.SaveChangesAsync();

        var product = new Product
        {
            Name = "Laptop",
            SKU = "LAP-001",
            PurchasePrice = 100m,
            SellingPrice = 150m,
            ReorderLevel = 5,
            CategoryId = cat.Id,
            UnitOfMeasureId = uom.Id,
            CreatedBy = "test"
        };
        var wh1 = new Warehouse { Name = "Main WH", Code = "WH-01", CreatedBy = "test" };
        var wh2 = new Warehouse { Name = "Branch WH", Code = "WH-02", CreatedBy = "test" };
        var supplier = new Supplier { Name = "TechSupply", CreatedBy = "test" };

        db.Products.Add(product);
        db.Warehouses.AddRange(wh1, wh2);
        db.Suppliers.Add(supplier);
        await db.SaveChangesAsync();

        return (product, wh1, wh2, supplier);
    }

    [Fact]
    public async Task StockOut_ThrowsInsufficientStock_WhenStockWouldGoNegative()
    {
        await using var db = CreateDbContext();
        var (product, wh1, _, _) = await SeedBasicsAsync(db);
        var (user, audit) = CreateMocks();
        var invService = new InventoryService(db, user.Object, audit.Object);

        await invService.StockInAsync(new StockMovementRequestDto
        {
            ProductId = product.Id,
            WarehouseId = wh1.Id,
            Quantity = 5,
            UnitCost = 100
        });

        await Assert.ThrowsAsync<InsufficientStockException>(() =>
            invService.StockOutAsync(new StockMovementRequestDto
            {
                ProductId = product.Id,
                WarehouseId = wh1.Id,
                Quantity = 10
            }));
    }

    [Fact]
    public async Task PurchaseOrder_CreateAndApprove_DoesNotIncreaseInventory()
    {
        await using var db = CreateDbContext();
        var (product, wh1, _, supplier) = await SeedBasicsAsync(db);
        var (user, audit) = CreateMocks();
        var docNum = new DocumentNumberService(db);
        var poService = new PurchaseOrderService(db, docNum, user.Object, audit.Object);

        var po = await poService.CreateAsync(new CreatePurchaseOrderDto
        {
            SupplierId = supplier.Id,
            WarehouseId = wh1.Id,
            Items = [new CreatePurchaseOrderItemDto { ProductId = product.Id, OrderedQuantity = 20, UnitCost = 120 }]
        });

        await poService.SubmitAsync(po.Id);
        var approved = await poService.ApproveAsync(po.Id);

        Assert.Equal(PurchaseOrderStatus.Approved, approved.Status);
        Assert.Empty(db.InventoryBalances);
        Assert.Empty(db.InventoryTransactions);
    }

    [Fact]
    public async Task GoodsReceipt_PartialAndConfirm_UpdatesStockAndWAC_AndBlocksDuplicate()
    {
        await using var db = CreateDbContext();
        var (product, wh1, _, supplier) = await SeedBasicsAsync(db);
        var (user, audit) = CreateMocks();
        var docNum = new DocumentNumberService(db);
        var invService = new InventoryService(db, user.Object, audit.Object);
        var poService = new PurchaseOrderService(db, docNum, user.Object, audit.Object);
        var grService = new GoodsReceiptService(db, invService, docNum, user.Object, audit.Object);

        // Initial stock: 10 units @ 100
        await invService.StockInAsync(new StockMovementRequestDto
        {
            ProductId = product.Id,
            WarehouseId = wh1.Id,
            Quantity = 10,
            UnitCost = 100m
        });

        // Create & approve PO for 20 units @ 130
        var po = await poService.CreateAsync(new CreatePurchaseOrderDto
        {
            SupplierId = supplier.Id,
            WarehouseId = wh1.Id,
            Items = [new CreatePurchaseOrderItemDto { ProductId = product.Id, OrderedQuantity = 20, UnitCost = 130m }]
        });
        await poService.ApproveAsync(po.Id);

        // Partial receipt: 10 units
        var gr = await grService.CreateAsync(new CreateGoodsReceiptDto
        {
            PurchaseOrderId = po.Id,
            Items = [new CreateGoodsReceiptItemDto { PurchaseOrderItemId = po.Items[0].Id, ReceivedQuantity = 10 }]
        });

        var confirmed = await grService.ConfirmAsync(gr.Id);
        Assert.True(confirmed.IsProcessed);

        var updatedPo = await poService.GetByIdAsync(po.Id);
        Assert.Equal(PurchaseOrderStatus.PartiallyReceived, updatedPo.Status);

        var balance = await db.InventoryBalances.FirstAsync(b => b.ProductId == product.Id && b.WarehouseId == wh1.Id);
        Assert.Equal(20m, balance.QuantityOnHand);
        // WAC = (10*100 + 10*130) / 20 = 115
        Assert.Equal(115m, balance.AverageCost);

        // Duplicate confirm must throw DuplicateOperationException
        await Assert.ThrowsAsync<DuplicateOperationException>(() => grService.ConfirmAsync(gr.Id));
    }

    [Fact]
    public async Task StockTransfer_DeductsSourceOnDispatch_AddsDestinationOnReceive()
    {
        await using var db = CreateDbContext();
        var (product, wh1, wh2, _) = await SeedBasicsAsync(db);
        var (user, audit) = CreateMocks();
        var docNum = new DocumentNumberService(db);
        var invService = new InventoryService(db, user.Object, audit.Object);
        var transferService = new StockTransferService(db, invService, docNum, user.Object, audit.Object);

        await invService.StockInAsync(new StockMovementRequestDto
        {
            ProductId = product.Id,
            WarehouseId = wh1.Id,
            Quantity = 15,
            UnitCost = 100m
        });

        var transfer = await transferService.CreateAsync(new CreateStockTransferDto
        {
            SourceWarehouseId = wh1.Id,
            DestinationWarehouseId = wh2.Id,
            Items = [new CreateStockTransferItemDto { ProductId = product.Id, RequestedQuantity = 6 }]
        });

        await transferService.ApproveAsync(transfer.Id);
        var dispatched = await transferService.DispatchAsync(transfer.Id);

        var wh1Bal = await db.InventoryBalances.FirstAsync(b => b.WarehouseId == wh1.Id);
        Assert.Equal(9m, wh1Bal.QuantityOnHand);
        Assert.Null(await db.InventoryBalances.FirstOrDefaultAsync(b => b.WarehouseId == wh2.Id));

        var received = await transferService.ReceiveAsync(transfer.Id, new ReceiveTransferDto
        {
            Items = [new ReceiveTransferItemDto { StockTransferItemId = dispatched.Items[0].Id, ReceivedQuantity = 6 }]
        });

        Assert.Equal(TransferStatus.Completed, received.Status);
        var wh2Bal = await db.InventoryBalances.FirstAsync(b => b.WarehouseId == wh2.Id);
        Assert.Equal(6m, wh2Bal.QuantityOnHand);
    }
}
