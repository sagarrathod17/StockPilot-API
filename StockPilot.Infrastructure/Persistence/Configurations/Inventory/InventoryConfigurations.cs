using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockPilot.Domain.Entities.Inventory;

namespace StockPilot.Infrastructure.Persistence.Configurations.Inventory;

public class InventoryBalanceConfiguration : IEntityTypeConfiguration<InventoryBalance>
{
    public void Configure(EntityTypeBuilder<InventoryBalance> builder)
    {
        builder.ToTable("TRN_InventoryBalance");
        builder.HasKey(x => x.Id);

        // UNIQUE constraint: one balance record per product per warehouse
        builder.HasIndex(x => new { x.ProductId, x.WarehouseId }).IsUnique();

        builder.Property(x => x.QuantityOnHand).HasColumnType("decimal(18,4)");
        builder.Property(x => x.QuantityReserved).HasColumnType("decimal(18,4)");
        builder.Property(x => x.AverageCost).HasColumnType("decimal(18,4)");

        // Computed columns are not stored in DB - ignored
        builder.Ignore(x => x.QuantityAvailable);
        builder.Ignore(x => x.TotalValue);

        // RowVersion for optimistic concurrency
        builder.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();

        builder.HasOne(x => x.Product)
               .WithMany(x => x.InventoryBalances)
               .HasForeignKey(x => x.ProductId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Warehouse)
               .WithMany(x => x.InventoryBalances)
               .HasForeignKey(x => x.WarehouseId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}

public class InventoryTransactionConfiguration : IEntityTypeConfiguration<InventoryTransaction>
{
    public void Configure(EntityTypeBuilder<InventoryTransaction> builder)
    {
        builder.ToTable("TRN_InventoryTransaction");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Quantity).HasColumnType("decimal(18,4)");
        builder.Property(x => x.UnitCost).HasColumnType("decimal(18,4)");
        builder.Property(x => x.BalanceAfter).HasColumnType("decimal(18,4)");
        builder.Ignore(x => x.TotalCost); // computed

        builder.Property(x => x.ReferenceType).HasMaxLength(50);
        builder.Property(x => x.ReferenceNumber).HasMaxLength(50);
        builder.Property(x => x.Notes).HasMaxLength(500);

        // Performance indexes
        builder.HasIndex(x => x.ProductId);
        builder.HasIndex(x => x.WarehouseId);
        builder.HasIndex(x => x.TransactionDate);
        builder.HasIndex(x => new { x.ReferenceType, x.ReferenceId });

        builder.HasOne(x => x.Product)
               .WithMany(x => x.InventoryTransactions)
               .HasForeignKey(x => x.ProductId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Warehouse)
               .WithMany(x => x.InventoryTransactions)
               .HasForeignKey(x => x.WarehouseId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}

public class StockTransferConfiguration : IEntityTypeConfiguration<StockTransfer>
{
    public void Configure(EntityTypeBuilder<StockTransfer> builder)
    {
        builder.ToTable("TRN_StockTransfer");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => x.TransferNumber).IsUnique();
        builder.Property(x => x.TransferNumber).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(1000);
        builder.Property(x => x.RejectionReason).HasMaxLength(500);
        builder.Property(x => x.ApprovedBy).HasMaxLength(36);
        builder.Property(x => x.DispatchedBy).HasMaxLength(36);
        builder.Property(x => x.ReceivedBy).HasMaxLength(36);

        builder.HasOne(x => x.SourceWarehouse)
               .WithMany()
               .HasForeignKey(x => x.SourceWarehouseId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.DestinationWarehouse)
               .WithMany()
               .HasForeignKey(x => x.DestinationWarehouseId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Items)
               .WithOne(x => x.StockTransfer)
               .HasForeignKey(x => x.StockTransferId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}

public class StockTransferItemConfiguration : IEntityTypeConfiguration<StockTransferItem>
{
    public void Configure(EntityTypeBuilder<StockTransferItem> builder)
    {
        builder.ToTable("DTL_StockTransferItem");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.RequestedQuantity).HasColumnType("decimal(18,4)");
        builder.Property(x => x.DispatchedQuantity).HasColumnType("decimal(18,4)");
        builder.Property(x => x.ReceivedQuantity).HasColumnType("decimal(18,4)");
        builder.Property(x => x.RejectedQuantity).HasColumnType("decimal(18,4)");
        builder.Property(x => x.Notes).HasMaxLength(500);

        builder.HasOne(x => x.Product)
               .WithMany()
               .HasForeignKey(x => x.ProductId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
