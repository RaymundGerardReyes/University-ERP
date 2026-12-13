namespace AssetManagement.Infrastructure.Persistence;

using AssetManagement.Domain.Aggregates;
using Microsoft.EntityFrameworkCore;

public sealed class AssetManagementDbContext : DbContext
{
    public AssetManagementDbContext(DbContextOptions<AssetManagementDbContext> options)
        : base(options)
    {
    }

    public DbSet<Asset> Assets => Set<Asset>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("assets");

        modelBuilder.Entity<Asset>(entity =>
        {
            entity.ToTable("Assets");
            entity.HasKey(a => a.Id);
            entity.Property(a => a.AssetName).IsRequired().HasMaxLength(200);
            entity.Property(a => a.Category).HasMaxLength(100);
            entity.Property(a => a.SerialNumber).HasMaxLength(100);
            entity.Property(a => a.Status).IsRequired().HasMaxLength(50);
            entity.Property(a => a.PurchaseValue).HasColumnType("numeric(18,2)");
        });

        base.OnModelCreating(modelBuilder);
    }
}
