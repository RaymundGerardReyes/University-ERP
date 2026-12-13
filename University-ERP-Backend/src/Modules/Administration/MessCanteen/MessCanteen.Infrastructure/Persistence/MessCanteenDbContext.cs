namespace MessCanteen.Infrastructure.Persistence;

using MessCanteen.Domain.Aggregates;
using Microsoft.EntityFrameworkCore;

public sealed class MessCanteenDbContext : DbContext
{
    public MessCanteenDbContext(DbContextOptions<MessCanteenDbContext> options)
        : base(options)
    {
    }

    public DbSet<MealPlan> MealPlans => Set<MealPlan>();
    public DbSet<MealReservation> MealReservations => Set<MealReservation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("canteen");

        modelBuilder.Entity<MealPlan>(entity =>
        {
            entity.ToTable("MealPlans");
            entity.HasKey(p => p.Id);
            entity.Property(p => p.PlanName).IsRequired().HasMaxLength(150);
            entity.Property(p => p.DailyCost).HasColumnType("numeric(18,2)");
        });

        modelBuilder.Entity<MealReservation>(entity =>
        {
            entity.ToTable("MealReservations");
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Status).IsRequired().HasMaxLength(50);
            entity.HasIndex(r => new { r.StudentId, r.ReservationDate });
        });

        base.OnModelCreating(modelBuilder);
    }
}
