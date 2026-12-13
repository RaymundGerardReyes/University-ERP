namespace Transport.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Transport.Domain.Aggregates;

public sealed class TransportDbContext : DbContext
{
    public TransportDbContext(DbContextOptions<TransportDbContext> options)
        : base(options)
    {
    }

    public DbSet<BusRoute> BusRoutes => Set<BusRoute>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("transport");

        modelBuilder.Entity<BusRoute>(entity =>
        {
            entity.ToTable("BusRoutes");
            entity.HasKey(r => r.Id);
            entity.Property(r => r.RouteName).IsRequired().HasMaxLength(150);
            entity.Property(r => r.VehiclePlateNumber).HasMaxLength(50);
            entity.Property(r => r.DriverId).HasMaxLength(100);
            entity.Property(r => r.Status).IsRequired().HasMaxLength(50);
        });

        base.OnModelCreating(modelBuilder);
    }
}
