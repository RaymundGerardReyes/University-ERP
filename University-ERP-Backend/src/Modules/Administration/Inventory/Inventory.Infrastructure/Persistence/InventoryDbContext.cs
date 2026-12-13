namespace Inventory.Infrastructure.Persistence;

using Inventory.Domain.Aggregates;
using Microsoft.EntityFrameworkCore;

public sealed class InventoryDbContext : DbContext
{
    public InventoryDbContext(DbContextOptions<InventoryDbContext> options)
        : base(options)
    {
    }

    public DbSet<StockItem> StockItems => Set<StockItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("inventory");

        modelBuilder.Entity<StockItem>(entity =>
        {
            entity.ToTable("StockItems");
            entity.HasKey(i => i.Id);
            entity.Property(i => i.ItemName).IsRequired().HasMaxLength(200);
            entity.Property(i => i.Category).HasMaxLength(100);
            entity.Property(i => i.StorageLocation).HasMaxLength(120);
        });

        base.OnModelCreating(modelBuilder);
    }
}
