namespace Payroll.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Payroll.Domain.Aggregates;

public sealed class PayrollDbContext : DbContext
{
    public PayrollDbContext(DbContextOptions<PayrollDbContext> options)
        : base(options)
    {
    }

    public DbSet<Payslip> Payslips => Set<Payslip>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("payroll");

        modelBuilder.Entity<Payslip>(entity =>
        {
            entity.ToTable("Payslips");
            entity.HasKey(p => p.Id);
            entity.Property(p => p.BasicSalary).HasColumnType("numeric(18,2)");
            entity.Property(p => p.Allowances).HasColumnType("numeric(18,2)");
            entity.Property(p => p.Deductions).HasColumnType("numeric(18,2)");
            entity.Property(p => p.NetPay).HasColumnType("numeric(18,2)");
            entity.Property(p => p.PayPeriod).IsRequired().HasMaxLength(50);
            entity.HasIndex(p => new { p.EmployeeId, p.PayPeriod });
        });

        base.OnModelCreating(modelBuilder);
    }
}
