namespace Finance.Infrastructure.Persistence;

using Finance.Domain.Aggregates;
using Microsoft.EntityFrameworkCore;

public sealed class FinanceDbContext : DbContext
{
    public FinanceDbContext(DbContextOptions<FinanceDbContext> options)
        : base(options)
    {
    }

    public DbSet<StudentBilling> StudentBillings => Set<StudentBilling>();
    public DbSet<CashTransaction> CashTransactions => Set<CashTransaction>();
    public DbSet<PaymentSession> PaymentSessions => Set<PaymentSession>();
    public DbSet<PayrollDisbursement> PayrollDisbursements => Set<PayrollDisbursement>();
    public DbSet<DepartmentBudget> DepartmentBudgets => Set<DepartmentBudget>();
    public DbSet<BudgetLineItem> BudgetLineItems => Set<BudgetLineItem>();
    public DbSet<ScholarshipScheme> ScholarshipSchemes => Set<ScholarshipScheme>();
    public DbSet<ScholarshipApplication> ScholarshipApplications => Set<ScholarshipApplication>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("finance");

        modelBuilder.Entity<StudentBilling>(entity =>
        {
            entity.ToTable("StudentBillings");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.StudentId).IsRequired();
            entity.Property(e => e.TotalAmount).IsRequired().HasColumnType("numeric(18,2)");
            entity.Property(e => e.PaidAmount).IsRequired().HasColumnType("numeric(18,2)");
            entity.Property(e => e.Description).IsRequired();
            entity.Property(e => e.Status).IsRequired().HasMaxLength(50);
            entity.Property(e => e.IssuedOnUtc).IsRequired();
            entity.Property(e => e.TermId).IsRequired().HasMaxLength(50).HasDefaultValue("TERM-FALL-2026");
            entity.Property(e => e.IsFinalized).IsRequired().HasDefaultValue(false);
            entity.Property(e => e.FinalizedOnUtc).IsRequired(false);
            entity.Property(e => e.DueDateUtc).IsRequired();
        });

        modelBuilder.Entity<CashTransaction>(entity =>
        {
            entity.ToTable("CashTransactions");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.TransactionToken)
                  .IsRequired()
                  .HasMaxLength(50);

            entity.HasIndex(e => e.TransactionToken).IsUnique();

            entity.Property(e => e.ReferenceId)
                  .IsRequired()
                  .HasMaxLength(100);

            entity.Property(e => e.Amount)
                  .IsRequired()
                  .HasColumnType("numeric(18,2)");

            entity.Property(e => e.Status)
                  .IsRequired()
                  .HasMaxLength(30)
                  .HasDefaultValue("Pending");

            entity.Property(e => e.CreatedOnUtc)
                  .IsRequired();

            entity.Property(e => e.CompletedOnUtc)
                  .IsRequired(false);
        });

        modelBuilder.Entity<PaymentSession>(entity =>
        {
            entity.ToTable("PaymentSessions");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.SessionId)
                  .IsRequired()
                  .HasMaxLength(100);

            entity.HasIndex(e => e.SessionId).IsUnique();

            entity.Property(e => e.InvoiceId)
                  .IsRequired()
                  .HasMaxLength(100);

            entity.Property(e => e.ApplicantId)
                  .IsRequired()
                  .HasMaxLength(100);

            entity.Property(e => e.Amount)
                  .IsRequired()
                  .HasColumnType("numeric(18,2)");

            entity.Property(e => e.Purpose)
                  .IsRequired()
                  .HasMaxLength(100);

            entity.Property(e => e.Status)
                  .IsRequired()
                  .HasMaxLength(30)
                  .HasDefaultValue("Active");

            entity.Property(e => e.Currency)
                  .IsRequired()
                  .HasMaxLength(10)
                  .HasDefaultValue("PHP");

            entity.Property(e => e.CreatedAtUtc).IsRequired();
            entity.Property(e => e.ExpiresAtUtc).IsRequired();
            entity.Property(e => e.ConsumedAtUtc).IsRequired(false);
            entity.Property(e => e.ReturnUrl).IsRequired(false);
        });

        modelBuilder.Entity<PayrollDisbursement>(entity =>
        {
            entity.ToTable("PayrollDisbursements");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.PayrollBatchId).IsRequired();
            entity.HasIndex(e => e.PayrollBatchId)
                  .HasDatabaseName("IX_PayrollDisbursements_PayrollBatchId")
                  .IsUnique();

            entity.Property(e => e.EventId).IsRequired();
            entity.Property(e => e.TotalEmployeesProcessed).IsRequired();
            entity.Property(e => e.TotalDisbursementAmount).IsRequired().HasColumnType("numeric(18,2)");
            entity.Property(e => e.PayPeriod).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Status).IsRequired().HasMaxLength(30).HasDefaultValue("Recorded");
            entity.Property(e => e.TransactionReference).IsRequired(false).HasMaxLength(100);
            entity.Property(e => e.RecordedOnUtc).IsRequired();
            entity.Property(e => e.DisbursedOnUtc).IsRequired(false);
        });

        modelBuilder.Entity<DepartmentBudget>(entity =>
        {
            entity.ToTable("DepartmentBudgets");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.BudgetCode).IsRequired().HasMaxLength(50);
            entity.HasIndex(e => e.BudgetCode).IsUnique();

            entity.Property(e => e.DepartmentCode).IsRequired().HasMaxLength(50);
            entity.Property(e => e.DepartmentName).IsRequired().HasMaxLength(200);
            entity.Property(e => e.FiscalYear).IsRequired().HasMaxLength(30);
            entity.HasIndex(e => new { e.DepartmentCode, e.FiscalYear }).IsUnique();

            entity.Property(e => e.AllocatedAmount).IsRequired().HasColumnType("numeric(18,2)");
            entity.Property(e => e.SpentAmount).IsRequired().HasColumnType("numeric(18,2)");
            entity.Ignore(e => e.RemainingAmount);
            entity.Property(e => e.Status).IsRequired().HasMaxLength(30).HasDefaultValue("ON_TRACK");
            entity.Property(e => e.CreatedOnUtc).IsRequired();

            entity.HasMany(e => e.LineItems)
                  .WithOne()
                  .HasForeignKey(li => li.DepartmentBudgetId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.Navigation(e => e.LineItems).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<BudgetLineItem>(entity =>
        {
            entity.ToTable("BudgetLineItems");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();

            entity.Property(e => e.DepartmentBudgetId).IsRequired();
            entity.Property(e => e.LineItemCode).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Category).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Allocated).IsRequired().HasColumnType("numeric(18,2)");
            entity.Property(e => e.Spent).IsRequired().HasColumnType("numeric(18,2)");
            entity.Ignore(e => e.Remaining);
        });

        modelBuilder.Entity<ScholarshipScheme>(entity =>
        {
            entity.ToTable("ScholarshipSchemes");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.SchemeCode).IsRequired().HasMaxLength(50);
            entity.HasIndex(e => e.SchemeCode).IsUnique();

            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Type).IsRequired().HasMaxLength(50);
            entity.Property(e => e.DiscountType).IsRequired().HasMaxLength(30);
            entity.Property(e => e.Value).IsRequired().HasColumnType("numeric(18,2)");
            entity.Property(e => e.MinGpaRequired).IsRequired().HasColumnType("numeric(4,2)");
            entity.Property(e => e.Sponsor).IsRequired().HasMaxLength(200);
            entity.Property(e => e.IsActive).IsRequired().HasDefaultValue(true);
        });

        modelBuilder.Entity<ScholarshipApplication>(entity =>
        {
            entity.ToTable("ScholarshipApplications");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.ApplicationCode).IsRequired().HasMaxLength(50);
            entity.HasIndex(e => e.ApplicationCode).IsUnique();

            entity.Property(e => e.StudentId).IsRequired();
            entity.Property(e => e.StudentBillingId).IsRequired(false);
            entity.Property(e => e.StudentNumber).IsRequired().HasMaxLength(50);
            entity.Property(e => e.StudentName).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Program).IsRequired().HasMaxLength(200);
            entity.Property(e => e.YearLevel).IsRequired();
            entity.Property(e => e.SchemeId).IsRequired().HasMaxLength(50);
            entity.Property(e => e.SchemeName).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Sponsor).IsRequired().HasMaxLength(200);
            entity.Property(e => e.DiscountType).IsRequired().HasMaxLength(30);
            entity.Property(e => e.DiscountValue).IsRequired().HasColumnType("numeric(18,2)");
            entity.Property(e => e.AppliedDiscountAmount).IsRequired().HasColumnType("numeric(18,2)");
            entity.Property(e => e.Gpa).IsRequired().HasColumnType("numeric(4,2)");
            entity.Property(e => e.EnrolledUnits).IsRequired();
            entity.Property(e => e.TuitionFeeTotal).IsRequired().HasColumnType("numeric(18,2)");
            entity.Property(e => e.Status).IsRequired().HasMaxLength(30).HasDefaultValue("SUBMITTED");
            entity.Property(e => e.RejectionReason).IsRequired(false).HasMaxLength(500);
            entity.Property(e => e.SubmittedOnUtc).IsRequired();
            entity.Property(e => e.ReviewedOnUtc).IsRequired(false);
        });

        base.OnModelCreating(modelBuilder);
    }
}
