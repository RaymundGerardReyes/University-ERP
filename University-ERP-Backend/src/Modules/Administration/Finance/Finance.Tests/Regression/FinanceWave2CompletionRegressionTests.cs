namespace Finance.Tests.Regression;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Contracts.IntegrationEvents.Administration;
using Finance.Application.Abstractions;
using Finance.Application.Features.GetInvoices;
using Finance.Domain.Aggregates;
using Finance.Infrastructure.Persistence;
using Finance.Infrastructure.Repositories;
using Finance.Presentation.Endpoints;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

[Trait("Category", "Regression")]
public sealed class FinanceWave2CompletionRegressionTests
{
    private static ServiceProvider BuildFinanceServiceProvider(string dbName, List<object>? publishedEvents = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<FinanceDbContext>(o => o.UseInMemoryDatabase(dbName));
        services.AddScoped<IStudentBillingRepository, StudentBillingRepository>();
        services.AddScoped<ICashTransactionRepository, CashTransactionRepository>();
        services.AddScoped<IPaymentSessionRepository, PaymentSessionRepository>();
        services.AddScoped<IPayrollDisbursementRepository, PayrollDisbursementRepository>();
        services.AddScoped<IDepartmentBudgetRepository, DepartmentBudgetRepository>();
        services.AddScoped<IScholarshipRepository, ScholarshipRepository>();

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(Finance.Application.ModuleRegistration).Assembly);
        });

        if (publishedEvents is not null)
        {
            services.AddSingleton<IPublisher>(new RecordingPublisher(publishedEvents));
        }

        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task BudgetsEndpoint_PersistsToFinanceDbContext_EnforcesValidationAndUniqueness_WithoutStaticDefaults()
    {
        await using var sp = BuildFinanceServiceProvider($"Finance_Budgets_{Guid.NewGuid()}");
        using var scope = sp.CreateScope();
        var endpoint = ActivatorUtilities.CreateInstance<BudgetsEndpoint>(scope.ServiceProvider);

        // Fresh DB must return empty budgets and 0 summary (no static in-memory seed fallback)
        var emptyResult = (await endpoint.GetAllBudgets("FY2026-2027", CancellationToken.None))
            .Should().BeOfType<OkObjectResult>().Subject;
        emptyResult.Value.Should().BeAssignableTo<IEnumerable<DepartmentBudgetDto>>().Subject.Should().BeEmpty();

        // Invalid allocated amount rejected with 400
        var invalidResult = await endpoint.CreateBudget(
            new CreateBudgetRequest("CS-DEPT", "Computer Science", "FY2026-2027", 0m),
            CancellationToken.None);
        invalidResult.Should().BeOfType<BadRequestObjectResult>();

        // Valid create persists to FinanceDbContext
        var createdAction = await endpoint.CreateBudget(
            new CreateBudgetRequest("CS-DEPT", "Computer Science", "FY2026-2027", 5000000m),
            CancellationToken.None);
        var createdResult = createdAction.Should().BeAssignableTo<ObjectResult>().Subject;
        createdResult.StatusCode.Should().Be(201);
        var createdDto = createdResult.Value.Should().BeOfType<DepartmentBudgetDto>().Subject;
        createdDto.DepartmentCode.Should().Be("CS-DEPT");
        createdDto.AllocatedAmount.Should().Be(5000000m);

        // Duplicate (DepartmentCode, FiscalYear) rejected with 400
        var duplicateAction = await endpoint.CreateBudget(
            new CreateBudgetRequest("CS-DEPT", "Computer Science", "FY2026-2027", 1000000m),
            CancellationToken.None);
        duplicateAction.Should().BeOfType<BadRequestObjectResult>();

        // GetAllBudgets & GetBudgetSummary query persisted records
        var listResult = (await endpoint.GetAllBudgets("FY2026-2027", CancellationToken.None))
            .Should().BeOfType<OkObjectResult>().Subject;
        listResult.Value.Should().BeAssignableTo<IEnumerable<DepartmentBudgetDto>>().Subject
            .Should().ContainSingle(b => b.DepartmentCode == "CS-DEPT");

        var summaryResult = (await endpoint.GetBudgetSummary("FY2026-2027", CancellationToken.None))
            .Should().BeOfType<OkObjectResult>().Subject;
        var summary = summaryResult.Value.Should().BeOfType<BudgetSummaryDto>().Subject;
        summary.TotalAllocated.Should().Be(5000000m);
        summary.TotalRemaining.Should().Be(5000000m);
    }

    [Fact]
    public async Task ScholarshipsEndpoint_ApplyGrant_EnforcesDomainResultChecks_AndRejectsInvalidInputs()
    {
        await using var sp = BuildFinanceServiceProvider($"Finance_Scholarships_{Guid.NewGuid()}");
        using var scope = sp.CreateScope();
        var billingRepo = scope.ServiceProvider.GetRequiredService<IStudentBillingRepository>();
        var endpoint = ActivatorUtilities.CreateInstance<ScholarshipsEndpoint>(scope.ServiceProvider);

        var studentId = Guid.NewGuid();
        var billing = StudentBilling.IssueInvoice(studentId, 3000m, "Fall Tuition").Value;
        await billingRepo.AddAsync(billing);

        // Invalid student GUID -> 400
        (await endpoint.ApplyGrant(
            "sch-1",
            new ApplyGrantRequest("sch-1", "not-a-guid", 500m, "MERIT"),
            CancellationToken.None)).Should().BeOfType<BadRequestObjectResult>();

        // Unknown student -> 404
        (await endpoint.ApplyGrant(
            "sch-1",
            new ApplyGrantRequest("sch-1", Guid.NewGuid().ToString(), 500m, "MERIT"),
            CancellationToken.None)).Should().BeOfType<NotFoundObjectResult>();

        // Deduction exceeding remaining balance -> 400
        (await endpoint.ApplyGrant(
            "sch-1",
            new ApplyGrantRequest("sch-1", studentId.ToString(), 5000m, "MERIT"),
            CancellationToken.None)).Should().BeOfType<BadRequestObjectResult>();

        // Non-positive deduction -> 400
        (await endpoint.ApplyGrant(
            "sch-1",
            new ApplyGrantRequest("sch-1", studentId.ToString(), 0m, "MERIT"),
            CancellationToken.None)).Should().BeOfType<BadRequestObjectResult>();

        // Valid scholarship -> 200 and reduces billing total
        (await endpoint.ApplyGrant(
            "sch-1",
            new ApplyGrantRequest("sch-1", studentId.ToString(), 1000m, "MERIT"),
            CancellationToken.None)).Should().BeOfType<OkObjectResult>();

        var updated = await billingRepo.GetByIdAsync(billing.Id);
        updated!.TotalAmount.Should().Be(2000m);

        // Missing application ID on Approve/Reject -> 404
        (await endpoint.ApproveApplication("non-existent-app", new ApproveApplicationRequest(500m), CancellationToken.None))
            .Should().BeOfType<NotFoundObjectResult>();
        (await endpoint.RejectApplication("non-existent-app", new RejectApplicationRequest("Low GPA"), CancellationToken.None))
            .Should().BeOfType<NotFoundObjectResult>();
    }

    [Fact]
    public async Task ScholarshipsEndpoint_ApproveAndRejectApplications_PersistAtomically_AndUpdateBillingAndSummary()
    {
        await using var sp = BuildFinanceServiceProvider($"Finance_ScholarshipsApprove_{Guid.NewGuid()}");
        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FinanceDbContext>();
        var billingRepo = scope.ServiceProvider.GetRequiredService<IStudentBillingRepository>();
        var endpoint = ActivatorUtilities.CreateInstance<ScholarshipsEndpoint>(scope.ServiceProvider);

        var student1 = Guid.NewGuid();
        var billing1 = StudentBilling.IssueInvoice(student1, 40000m, "Fall 2026 Tuition").Value;
        await billingRepo.AddAsync(billing1);

        var appApprove = ScholarshipApplication.Submit(
            student1,
            "2026-0001",
            "Ada Lovelace",
            "BSCS",
            3,
            "sch-scheme-2",
            "Dean's Partial Merit Scholarship",
            "Academic Affairs",
            "PERCENTAGE",
            50m,
            3.85m,
            21,
            40000m,
            billing1.Id,
            "app-approve-1").Value;

        var appReject = ScholarshipApplication.Submit(
            Guid.NewGuid(),
            "2026-0002",
            "Alan Turing",
            "BSCS",
            2,
            "sch-scheme-1",
            "President's Grant",
            "Endowment",
            "PERCENTAGE",
            100m,
            3.10m,
            18,
            35000m,
            null,
            "app-reject-1").Value;

        db.ScholarshipApplications.AddRange(appApprove, appReject);
        await db.SaveChangesAsync();

        // Approve exceeding billing balance -> 400 and leaves billing/app untouched
        (await endpoint.ApproveApplication("app-approve-1", new ApproveApplicationRequest(45000m), CancellationToken.None))
            .Should().BeOfType<BadRequestObjectResult>();

        // Valid approve -> 200, updates application AND reduces linked StudentBilling atomically
        var approvedOk = (await endpoint.ApproveApplication("app-approve-1", new ApproveApplicationRequest(15000m), CancellationToken.None))
            .Should().BeOfType<OkObjectResult>().Subject;
        var approvedDto = approvedOk.Value.Should().BeOfType<GrantApplicationDto>().Subject;
        approvedDto.Status.Should().Be("APPROVED");
        approvedDto.AppliedDiscountAmount.Should().Be(15000m);

        var updatedBilling = await billingRepo.GetByIdAsync(billing1.Id);
        updatedBilling!.TotalAmount.Should().Be(25000m);

        // Repeat approve -> 400
        (await endpoint.ApproveApplication("app-approve-1", new ApproveApplicationRequest(1000m), CancellationToken.None))
            .Should().BeOfType<BadRequestObjectResult>();

        // Reject with blank reason -> 400
        (await endpoint.RejectApplication("app-reject-1", new RejectApplicationRequest(" "), CancellationToken.None))
            .Should().BeOfType<BadRequestObjectResult>();

        // Reject with valid reason -> 200
        var rejectedOk = (await endpoint.RejectApplication("app-reject-1", new RejectApplicationRequest("GPA below minimum"), CancellationToken.None))
            .Should().BeOfType<OkObjectResult>().Subject;
        rejectedOk.Value.Should().BeOfType<GrantApplicationDto>().Subject.Status.Should().Be("REJECTED");

        // Summary & GetGrants reflect persisted applications
        var summaryOk = (await endpoint.GetSummary(CancellationToken.None)).Should().BeOfType<OkObjectResult>().Subject;
        var summary = summaryOk.Value.Should().BeOfType<ScholarshipSummaryDto>().Subject;
        summary.TotalDisbursedAid.Should().Be(15000m);
        summary.ActiveRecipients.Should().Be(1);
        summary.PendingVerifications.Should().Be(0);

        var grantsOk = (await endpoint.GetGrants(CancellationToken.None)).Should().BeOfType<OkObjectResult>().Subject;
        grantsOk.Value.Should().BeAssignableTo<IEnumerable<ScholarshipGrantItemDto>>().Subject
            .Should().ContainSingle(g => g.StudentId == student1.ToString() && g.DiscountAmount == 15000m);
    }

    [Fact]
    public async Task ApproveScholarshipApplication_WhenStudentBillingIdIsNull_SelectsUnpaidTuitionOverSettledFee()
    {
        await using var sp = BuildFinanceServiceProvider($"Finance_ApproveMultiBilling_{Guid.NewGuid()}");
        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FinanceDbContext>();
        var billingRepo = scope.ServiceProvider.GetRequiredService<IStudentBillingRepository>();
        var endpoint = ActivatorUtilities.CreateInstance<ScholarshipsEndpoint>(scope.ServiceProvider);

        var studentId = Guid.NewGuid();
        var settledFee = StudentBilling.IssueInvoice(studentId, 50m, "Application Fee").Value;
        settledFee.ProcessPayment(50m);
        settledFee.ClearBalance();
        await billingRepo.AddAsync(settledFee);

        var unpaidTuition = StudentBilling.IssueInvoice(studentId, 4500m, "Fall 2026 Tuition").Value;
        await billingRepo.AddAsync(unpaidTuition);

        var app = ScholarshipApplication.Submit(
            studentId,
            "2026-0099",
            "Katherine Johnson",
            "BS Math",
            2,
            "sch-scheme-2",
            "Dean's Partial Merit Scholarship",
            "Academic Affairs",
            "PERCENTAGE",
            50m,
            3.95m,
            21,
            4500m,
            studentBillingId: null,
            applicationCode: "app-multi-1").Value;
        db.ScholarshipApplications.Add(app);
        await db.SaveChangesAsync();

        var result = await endpoint.ApproveApplication("app-multi-1", new ApproveApplicationRequest(1500m), CancellationToken.None);
        result.Should().BeOfType<OkObjectResult>();

        (await billingRepo.GetByIdAsync(settledFee.Id))!.TotalAmount.Should().Be(50m);
        (await billingRepo.GetByIdAsync(unpaidTuition.Id))!.TotalAmount.Should().Be(3000m);
    }

    [Fact]
    public async Task HundredPercentScholarship_MarksBillingPaid_AndProjectsPaidInInvoicesAndSemesterBilling()
    {
        await using var sp = BuildFinanceServiceProvider($"Finance_FullScholarship_{Guid.NewGuid()}");
        using var scope = sp.CreateScope();
        var billingRepo = scope.ServiceProvider.GetRequiredService<IStudentBillingRepository>();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var scholarshipsEndpoint = ActivatorUtilities.CreateInstance<ScholarshipsEndpoint>(scope.ServiceProvider);
        var semesterEndpoint = ActivatorUtilities.CreateInstance<SemesterBillingEndpoint>(scope.ServiceProvider);

        var studentId = Guid.NewGuid();
        var billing = StudentBilling.IssueInvoice(
            studentId,
            4000m,
            "Fall 2026 Tuition",
            "TERM-FALL-2026",
            new DateTime(2026, 10, 31, 0, 0, 0, DateTimeKind.Utc)).Value;
        billing.FinalizeAssessment().IsSuccess.Should().BeTrue();
        await billingRepo.AddAsync(billing);

        var grantResult = await scholarshipsEndpoint.ApplyGrant(
            "sch-full",
            new ApplyGrantRequest("sch-full", studentId.ToString(), 4000m, "FULL_TUITION"),
            CancellationToken.None);
        grantResult.Should().BeOfType<OkObjectResult>();

        var reloaded = await billingRepo.GetByIdAsync(billing.Id);
        reloaded!.TotalAmount.Should().Be(0m);
        reloaded.Status.Should().Be("PAID");

        var invoicesResult = await sender.Send(new GetInvoicesQuery("TERM-FALL-2026"), CancellationToken.None);
        invoicesResult.IsSuccess.Should().BeTrue();
        invoicesResult.Value.Should().ContainSingle(i => i.InvoiceId == billing.Id.ToString() && i.Status == "PAID" && i.AmountDue == 0m);

        var termInvoices = (await semesterEndpoint.GetTermInvoices("TERM-FALL-2026", CancellationToken.None))
            .Should().BeOfType<OkObjectResult>().Subject
            .Value.Should().BeAssignableTo<IEnumerable<SemesterInvoiceDto>>().Subject.ToList();
        termInvoices.Should().ContainSingle(i => i.Status == "PAID" && i.AmountDue == 0m);
    }

    [Fact]
    public async Task FinanceDbContext_NpgsqlModel_ConfiguresWave2TablesAndUniqueIndexes()
    {
        var options = new DbContextOptionsBuilder<FinanceDbContext>()
            .UseNpgsql("Host=localhost;Database=university_erp;Username=postgres;Password=postgres")
            .Options;

        await using var db = new FinanceDbContext(options);

        var payrollEntity = db.Model.FindEntityType(typeof(PayrollDisbursement));
        payrollEntity.Should().NotBeNull();
        payrollEntity!.GetSchema().Should().Be("finance");
        payrollEntity!.GetTableName().Should().Be("PayrollDisbursements");
        payrollEntity!.GetIndexes().Should().Contain(i => i.IsUnique && i.Properties.Any(p => p.Name == nameof(PayrollDisbursement.PayrollBatchId)));

        var budgetEntity = db.Model.FindEntityType(typeof(DepartmentBudget));
        budgetEntity.Should().NotBeNull();
        budgetEntity!.GetSchema().Should().Be("finance");
        budgetEntity!.GetTableName().Should().Be("DepartmentBudgets");
        budgetEntity!.GetIndexes().Should().Contain(i => i.IsUnique && i.Properties.Any(p => p.Name == nameof(DepartmentBudget.BudgetCode)));
        budgetEntity!.GetIndexes().Should().Contain(i => i.IsUnique && i.Properties.Count == 2);

        var lineItemEntity = db.Model.FindEntityType(typeof(BudgetLineItem));
        lineItemEntity.Should().NotBeNull();
        lineItemEntity!.GetTableName().Should().Be("BudgetLineItems");

        var schemeEntity = db.Model.FindEntityType(typeof(ScholarshipScheme));
        schemeEntity.Should().NotBeNull();
        schemeEntity!.GetTableName().Should().Be("ScholarshipSchemes");
        schemeEntity!.GetIndexes().Should().Contain(i => i.IsUnique && i.Properties.Any(p => p.Name == nameof(ScholarshipScheme.SchemeCode)));

        var appEntity = db.Model.FindEntityType(typeof(ScholarshipApplication));
        appEntity.Should().NotBeNull();
        appEntity!.GetTableName().Should().Be("ScholarshipApplications");
        appEntity!.GetIndexes().Should().Contain(i => i.IsUnique && i.Properties.Any(p => p.Name == nameof(ScholarshipApplication.ApplicationCode)));

        var billingEntity = db.Model.FindEntityType(typeof(StudentBilling));
        billingEntity.Should().NotBeNull();
        billingEntity!.FindProperty(nameof(StudentBilling.TermId)).Should().NotBeNull();
        billingEntity!.FindProperty(nameof(StudentBilling.IsFinalized)).Should().NotBeNull();
        billingEntity!.FindProperty(nameof(StudentBilling.FinalizedOnUtc)).Should().NotBeNull();
        billingEntity!.FindProperty(nameof(StudentBilling.DueDateUtc)).Should().NotBeNull();
    }

    [Fact]
    public async Task SemesterBillingEndpoint_PersistsFinalization_GuardsUnknownAndDuplicate_AndIncludesPartialTermInvoices()
    {
        var published = new List<object>();
        await using var sp = BuildFinanceServiceProvider($"Finance_SemBilling_{Guid.NewGuid()}", published);
        using var scope = sp.CreateScope();
        var billingRepo = scope.ServiceProvider.GetRequiredService<IStudentBillingRepository>();
        var endpoint = ActivatorUtilities.CreateInstance<SemesterBillingEndpoint>(scope.ServiceProvider);

        var billing = StudentBilling.IssueInvoice(
            Guid.NewGuid(),
            4000m,
            "Fall 2026 Tuition",
            "TERM-FALL-2026",
            new DateTime(2026, 10, 31, 0, 0, 0, DateTimeKind.Utc)).Value;
        billing.ProcessPayment(1500m);
        await billingRepo.AddAsync(billing);

        // Unknown assessment -> 404 (no fabricated $35,000 invoice)
        (await endpoint.FinalizeAssessment("ASS-00000000", CancellationToken.None))
            .Should().BeOfType<NotFoundObjectResult>();

        // Pending assessment starts as DRAFT
        var pendingBefore = (await endpoint.GetPendingAssessments("TERM-FALL-2026", CancellationToken.None))
            .Should().BeOfType<OkObjectResult>().Subject
            .Value.Should().BeAssignableTo<IEnumerable<SemesterAssessmentDto>>().Subject.ToList();
        pendingBefore.Should().ContainSingle(a => a.Status == "DRAFT");

        var assessmentId = pendingBefore[0].AssessmentId;

        // Finalize persists IsFinalized and returns PARTIAL invoice status
        var finalizedOk = (await endpoint.FinalizeAssessment(assessmentId, CancellationToken.None))
            .Should().BeOfType<OkObjectResult>().Subject;
        var finalizedDto = finalizedOk.Value.Should().BeOfType<SemesterInvoiceDto>().Subject;
        finalizedDto.Status.Should().Be("PARTIAL");
        finalizedDto.AmountDue.Should().Be(4000m);
        finalizedDto.AmountPaid.Should().Be(1500m);

        var reloaded = await billingRepo.GetByIdAsync(billing.Id);
        reloaded!.IsFinalized.Should().BeTrue();
        reloaded.FinalizedOnUtc.Should().NotBeNull();
        published.Should().ContainSingle(e => e is InvoiceIssuedIntegrationEvent);

        // Repeat finalization returns 400
        (await endpoint.FinalizeAssessment(assessmentId, CancellationToken.None))
            .Should().BeOfType<BadRequestObjectResult>();

        // Pending assessments now show FINALIZED, and GetTermInvoices includes PARTIAL
        var pendingAfter = (await endpoint.GetPendingAssessments("TERM-FALL-2026", CancellationToken.None))
            .Should().BeOfType<OkObjectResult>().Subject
            .Value.Should().BeAssignableTo<IEnumerable<SemesterAssessmentDto>>().Subject.ToList();
        pendingAfter.Should().ContainSingle(a => a.Status == "FINALIZED");

        var termInvoices = (await endpoint.GetTermInvoices("TERM-FALL-2026", CancellationToken.None))
            .Should().BeOfType<OkObjectResult>().Subject
            .Value.Should().BeAssignableTo<IEnumerable<SemesterInvoiceDto>>().Subject.ToList();
        termInvoices.Should().ContainSingle(i => i.Status == "PARTIAL");
    }

    [Fact]
    public async Task IssueInvoiceEndpoint_ValidatesStudentGuid_AndReturnsAlignedResponseShape()
    {
        await using var sp = BuildFinanceServiceProvider($"Finance_IssueEndpoint_{Guid.NewGuid()}");
        using var scope = sp.CreateScope();
        var endpoint = ActivatorUtilities.CreateInstance<IssueInvoiceEndpoint>(scope.ServiceProvider);

        var invalid = await endpoint.IssueInvoice(
            new IssueInvoiceRequest("invalid-guid", 1200m, "Lab Fee"),
            CancellationToken.None);
        invalid.Should().BeOfType<BadRequestObjectResult>();

        var valid = await endpoint.IssueInvoice(
            new IssueInvoiceRequest(Guid.NewGuid().ToString(), 1200m, "Lab Fee", "TERM-FALL-2026", new DateTime(2026, 10, 31, 0, 0, 0, DateTimeKind.Utc)),
            CancellationToken.None);
        var ok = valid.Should().BeOfType<OkObjectResult>().Subject;
        var json = JsonSerializer.Serialize(ok.Value, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        using var doc = JsonDocument.Parse(json);
        doc.RootElement.GetProperty("invoiceId").GetString().Should().NotBeNullOrWhiteSpace();
        doc.RootElement.GetProperty("status").GetString().Should().Be("UNPAID");
    }

    [Fact]
    public void DeadCodeStubs_PaymentGatewayServiceAndStudentEnrolledEventHandler_AreRemoved()
    {
        typeof(Finance.Infrastructure.FinanceModuleRegistration).Assembly
            .GetType("Finance.Infrastructure.ExternalAdapters.PaymentGatewayService")
            .Should().BeNull("stale unregistered PaymentGatewayService stub must be removed");

        typeof(Finance.Application.ModuleRegistration).Assembly
            .GetType("Finance.Application.Events.Handlers.StudentEnrolledEventHandler")
            .Should().BeNull("stale StudentEnrolledEventHandler TODO stub must be removed");
    }

    private sealed class RecordingPublisher(List<object> events) : IPublisher
    {
        public Task Publish(object notification, CancellationToken cancellationToken = default)
        {
            events.Add(notification);
            return Task.CompletedTask;
        }

        public Task Publish<TNotification>(TNotification notification, CancellationToken cancellationToken = default)
            where TNotification : INotification
        {
            events.Add(notification);
            return Task.CompletedTask;
        }
    }
}
