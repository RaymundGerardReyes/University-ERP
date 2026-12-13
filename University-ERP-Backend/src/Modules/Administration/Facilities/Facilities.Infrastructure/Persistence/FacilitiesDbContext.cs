namespace Facilities.Infrastructure.Persistence;

using Facilities.Domain.Aggregates;
using Microsoft.EntityFrameworkCore;

public sealed class FacilitiesDbContext : DbContext
{
    public FacilitiesDbContext(DbContextOptions<FacilitiesDbContext> options)
        : base(options)
    {
    }

    public DbSet<FacilityReservation> FacilityReservations => Set<FacilityReservation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("facilities");

        modelBuilder.Entity<FacilityReservation>(entity =>
        {
            entity.ToTable("FacilityReservations");
            entity.HasKey(r => r.Id);
            entity.Property(r => r.RoomName).IsRequired().HasMaxLength(120);
            entity.Property(r => r.ReservedBy).IsRequired().HasMaxLength(150);
            entity.Property(r => r.Status).IsRequired().HasMaxLength(50);
            entity.HasIndex(r => new { r.RoomName, r.StartTime, r.EndTime });
        });

        base.OnModelCreating(modelBuilder);
    }
}
