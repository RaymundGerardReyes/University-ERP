namespace Procurement.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Procurement.Domain.Aggregates;

public sealed class ProcurementDbContext : DbContext
{
    public ProcurementDbContext(DbContextOptions<ProcurementDbContext> options)
        : base(options)
    {
    }

    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("procurement");

        modelBuilder.Entity<PurchaseOrder>(entity =>
        {
            entity.ToTable("PurchaseOrders");
            entity.HasKey(o => o.Id);
            entity.Property(o => o.VendorId).IsRequired().HasMaxLength(120);
            entity.Property(o => o.Status).IsRequired().HasMaxLength(50);
            entity.Property(o => o.TotalAmount).HasColumnType("numeric(18,2)");
        });

        base.OnModelCreating(modelBuilder);
    }
}
