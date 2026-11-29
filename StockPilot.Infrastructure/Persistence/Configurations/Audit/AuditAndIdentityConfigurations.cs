using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockPilot.Domain.Entities.Audit;
using StockPilot.Domain.Entities.Identity;

namespace StockPilot.Infrastructure.Persistence.Configurations.Audit;

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("LOG_AuditLog");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).UseIdentityColumn();

        builder.Property(x => x.UserId).HasMaxLength(36).IsRequired();
        builder.Property(x => x.UserName).HasMaxLength(200);
        builder.Property(x => x.Action).HasMaxLength(100).IsRequired();
        builder.Property(x => x.EntityType).HasMaxLength(100).IsRequired();
        builder.Property(x => x.EntityId).HasMaxLength(50);
        builder.Property(x => x.IpAddress).HasMaxLength(50);
        builder.Property(x => x.UserAgent).HasMaxLength(500);
        builder.Property(x => x.ErrorMessage).HasMaxLength(1000);

        // Performance indexes for filtering
        builder.HasIndex(x => x.UserId);
        builder.HasIndex(x => x.CreatedAt);
        builder.HasIndex(x => new { x.EntityType, x.EntityId });
    }
}

public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("SEC_RefreshToken");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Token).HasMaxLength(200).IsRequired();
        builder.Property(x => x.JwtId).HasMaxLength(100).IsRequired();
        builder.Property(x => x.CreatedByIp).HasMaxLength(50);
        builder.Property(x => x.RevokedByIp).HasMaxLength(50);
        builder.Property(x => x.ReplacedByToken).HasMaxLength(200);

        builder.HasIndex(x => x.Token);
        builder.HasIndex(x => x.UserId);

        builder.HasOne(x => x.User)
               .WithMany(x => x.RefreshTokens)
               .HasForeignKey(x => x.UserId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
