namespace UniversityErp.Tests.EndToEnd;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Admissions.Domain.Aggregates;
using Admissions.Infrastructure.Persistence;
using Admissions.Infrastructure.Repositories;
using Contracts.IntegrationEvents.Administration;
using Finance.Application.Features.CashTransactions;
using Finance.Application.Features.PaymentSessions;
using Finance.Domain.Aggregates;
using Finance.Infrastructure.Persistence;
using Finance.Infrastructure.Repositories;
using FluentAssertions;
using IdentityAccess.Contracts.IntegrationEvents;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using StudentInformation.Application.Consumers;
using StudentInformation.Infrastructure.Persistence;
using StudentInformation.Infrastructure.Repositories;
using Xunit;
using AdmissionsPaymentVerifiedConsumer = Admissions.Application.Consumers.PaymentVerifiedIntegrationEventConsumer;
using FinancePaymentVerifiedConsumer = Finance.Application.Consumers.PaymentVerifiedIntegrationEventConsumer;

[Trait("Category", "EndToEnd")]
public sealed class PaymentCallbackToAdmissionsAndBillingFlow
{
    [Fact]
    public async Task BankingCallback_WithBothFinanceAndAdmissionsConsumers_CreditsBillingOnce_UnlocksAdmissions_AndIsIdempotentOnReplay()
    {
        var dbId = Guid.NewGuid().ToString();
        var financeDb = new FinanceDbContext(new DbContextOptionsBuilder<FinanceDbContext>()
            .UseInMemoryDatabase($"Finance_Callback_{dbId}").Options);
        var admissionsDb = new AdmissionsDbContext(new DbContextOptionsBuilder<AdmissionsDbContext>()
            .UseInMemoryDatabase($"Admissions_Callback_{dbId}").Options);

        var billingRepo = new StudentBillingRepository(financeDb);
        var sessionRepo = new PaymentSessionRepository(financeDb);
        var appRepo = new AdmissionApplicationRepository(admissionsDb);

        var applicantGuid = Guid.NewGuid();
        const string appId = "APP-2026-CB-01";

        var application = new AdmissionApplication(appId, applicantGuid.ToString(), "BSCS");
        admissionsDb.Set<AdmissionApplication>().Add(application);
        await admissionsDb.SaveChangesAsync();

        var billing = StudentBilling.IssueInvoice(applicantGuid, 3500.00m, "Admissions Assessment").Value;
        await billingRepo.AddAsync(billing);

        var session = PaymentSession.Create(appId, applicantGuid.ToString(), 3500.00m, "ApplicationFee").Value;
        await sessionRepo.AddAsync(session);
        await sessionRepo.SaveChangesAsync();

        // Dispatch to BOTH Finance and Admissions consumers just like live MediatR in UniversityErp.Api
        var publishedEvents = new List<object>();
        var publisher = new TestPublisher(publishedEvents, async (evt, ct) =>
        {
            if (evt is PaymentVerifiedIntegrationEvent verifiedEvt)
            {
                await new FinancePaymentVerifiedConsumer(
                    billingRepo, NullLogger<FinancePaymentVerifiedConsumer>.Instance).Handle(verifiedEvt, ct);
                await new AdmissionsPaymentVerifiedConsumer(appRepo).Handle(verifiedEvt, ct);
            }
        });

        var callbackHandler = new ProcessBankingCallbackCommandHandler(sessionRepo, billingRepo, publisher);

        var first = await callbackHandler.Handle(new ProcessBankingCallbackCommand(
            session.SessionId, "BNK-REF-9911", "SUCCESS", 3500.00m), CancellationToken.None);
        first.IsSuccess.Should().BeTrue();

        var replay = await callbackHandler.Handle(new ProcessBankingCallbackCommand(
            session.SessionId, "BNK-REF-9911", "SUCCESS", 3500.00m), CancellationToken.None);
        replay.IsSuccess.Should().BeTrue();

        var updatedSession = await sessionRepo.GetBySessionIdAsync(session.SessionId);
        updatedSession!.Status.Should().Be("Paid");
        updatedSession.BankReference.Should().Be("BNK-REF-9911");

        // P0-1 Regression Lock: Must be 3500.00m, NEVER 7000.00m from double-counting
        var updatedBilling = await billingRepo.GetByStudentIdAsync(applicantGuid);
        updatedBilling!.PaidAmount.Should().Be(3500.00m, "in-process Finance consumer and replayed webhook must never double-credit ledger");
        updatedBilling.Status.Should().Be("PAID");

        var updatedApp = await appRepo.GetByIdAsync(appId);
        updatedApp!.ApplicationFeeStatus.Should().Be("Paid");

        publishedEvents.Should().ContainSingle(e => e is PaymentVerifiedIntegrationEvent);
    }

    [Fact]
    [Trait("Category", "Regression")]
    public async Task Regression_PartialPaymentRejected_AndManualReconciliationDoesNotDoubleCountBilling()
    {
        var dbId = Guid.NewGuid().ToString();
        var financeDb = new FinanceDbContext(new DbContextOptionsBuilder<FinanceDbContext>()
            .UseInMemoryDatabase($"Finance_Reconcile_{dbId}").Options);
        var billingRepo = new StudentBillingRepository(financeDb);
        var sessionRepo = new PaymentSessionRepository(financeDb);

        var studentGuid = Guid.NewGuid();
        var billing = StudentBilling.IssueInvoice(studentGuid, 2000.00m, "Tuition").Value;
        await billingRepo.AddAsync(billing);

        var session = PaymentSession.Create(billing.Id.ToString(), studentGuid.ToString(), 2000.00m, "Tuition").Value;
        await sessionRepo.AddAsync(session);
        await sessionRepo.SaveChangesAsync();

        var publishedEvents = new List<object>();
        var publisher = new TestPublisher(publishedEvents, async (evt, ct) =>
        {
            if (evt is PaymentVerifiedIntegrationEvent verifiedEvt)
            {
                await new FinancePaymentVerifiedConsumer(
                    billingRepo, NullLogger<FinancePaymentVerifiedConsumer>.Instance).Handle(verifiedEvt, ct);
            }
        });

        var callbackHandler = new ProcessBankingCallbackCommandHandler(sessionRepo, billingRepo, publisher);
        var partial = await callbackHandler.Handle(new ProcessBankingCallbackCommand(
            session.SessionId, "BNK-PARTIAL", "SUCCESS", 1000.00m), CancellationToken.None);
        partial.IsFailure.Should().BeTrue();
        partial.Error.Code.Should().Be("PaymentSession.PartialPayment");
        publishedEvents.Should().BeEmpty();

        var reconcileHandler = new ReconcilePaymentSessionCommandHandler(sessionRepo, billingRepo, publisher);
        var firstRec = await reconcileHandler.Handle(new ReconcilePaymentSessionCommand(session.SessionId, "CASHIER-01", "Verified deposit slip"), CancellationToken.None);
        var secondRec = await reconcileHandler.Handle(new ReconcilePaymentSessionCommand(session.SessionId, "CASHIER-01", "Duplicate"), CancellationToken.None);

        firstRec.IsSuccess.Should().BeTrue();
        secondRec.IsFailure.Should().BeTrue();
        secondRec.Error.Code.Should().Be("PaymentSession.AlreadyPaid");

        var updatedBilling = await billingRepo.GetByIdAsync(billing.Id);
        updatedBilling!.PaidAmount.Should().Be(2000.00m, "manual reconciliation + Finance consumer must credit exactly once");
        publishedEvents.Should().ContainSingle(e => e is PaymentVerifiedIntegrationEvent);
    }

    [Fact]
    [Trait("Category", "Regression")]
    public async Task Regression_UserRegisteredConsumer_ProvisionsOnlyStudentEmails_AndFinanceConsumerIsIdempotentOnReplay()
    {
        var dbId = Guid.NewGuid().ToString();
        var studentDb = new StudentInformationDbContext(new DbContextOptionsBuilder<StudentInformationDbContext>()
            .UseInMemoryDatabase($"StudentInfo_UserReg_{dbId}").Options);
        var recordRepo = new StudentAcademicRecordRepository(studentDb);
        var consumer = new UserRegisteredIntegrationEventConsumer(recordRepo);

        await consumer.Handle(new UserRegisteredIntegrationEvent(
            Guid.NewGuid(), DateTime.UtcNow, Guid.NewGuid(), "student.stu-2026-7777@university.edu", "Jane Student"), CancellationToken.None);
        await consumer.Handle(new UserRegisteredIntegrationEvent(
            Guid.NewGuid(), DateTime.UtcNow, Guid.NewGuid(), "faculty.prof@university.edu", "Prof Doe"), CancellationToken.None);

        var allRecords = await recordRepo.GetAllAsync();
        allRecords.Should().ContainSingle();
        allRecords[0].StudentId.Should().Be("STU-2026-7777");

        var financeDb = new FinanceDbContext(new DbContextOptionsBuilder<FinanceDbContext>()
            .UseInMemoryDatabase($"Finance_Consumer_{dbId}").Options);
        var billingRepo = new StudentBillingRepository(financeDb);
        var billing = StudentBilling.IssueInvoice(Guid.NewGuid(), 1500m, "Lab Fee").Value;
        await billingRepo.AddAsync(billing);

        var financeConsumer = new FinancePaymentVerifiedConsumer(billingRepo, NullLogger<FinancePaymentVerifiedConsumer>.Instance);
        var verifiedEvent = new PaymentVerifiedIntegrationEvent(
            Guid.NewGuid(), DateTime.UtcNow, "APP-NON-GUID", $"INV-{billing.Id}", 1500m, "PHP", "REF-IDEM-1", DateTime.UtcNow);

        await financeConsumer.Handle(verifiedEvent, CancellationToken.None);
        await financeConsumer.Handle(verifiedEvent, CancellationToken.None);

        var settled = await billingRepo.GetByIdAsync(billing.Id);
        settled!.PaidAmount.Should().Be(1500m, "duplicate event replay with same PaymentReference must be idempotent");
        settled.Status.Should().Be("PAID");
    }

    [Fact]
    [Trait("Category", "Regression")]
    public async Task OtcCashTransactionCompletion_PublishesPaymentVerifiedEvent_UnlocksAdmissionsAndSettlesBilling()
    {
        var dbId = Guid.NewGuid().ToString();
        var financeDb = new FinanceDbContext(new DbContextOptionsBuilder<FinanceDbContext>()
            .UseInMemoryDatabase($"Finance_CashE2E_{dbId}").Options);
        var admissionsDb = new AdmissionsDbContext(new DbContextOptionsBuilder<AdmissionsDbContext>()
            .UseInMemoryDatabase($"Admissions_CashE2E_{dbId}").Options);

        var billingRepo = new StudentBillingRepository(financeDb);
        var cashRepo = new CashTransactionRepository(financeDb);
        var appRepo = new AdmissionApplicationRepository(admissionsDb);

        const string appId = "APP-2026-CASH-01";
        var application = new AdmissionApplication(appId, "CAND-CASH-01", "BSCS");
        admissionsDb.Set<AdmissionApplication>().Add(application);
        await admissionsDb.SaveChangesAsync();

        // Seed Finance billing using deterministic GUID matching Finance consumer resolution for non-GUID ReferenceId
        using var md5 = System.Security.Cryptography.MD5.Create();
        var deterministicGuid = new Guid(md5.ComputeHash(System.Text.Encoding.UTF8.GetBytes(appId)));
        var billing = StudentBilling.IssueInvoice(deterministicGuid, 500.00m, "Application Fee OTC").Value;
        await billingRepo.AddAsync(billing);

        var cashTx = CashTransaction.Create(appId, 500.00m).Value;
        await cashRepo.AddAsync(cashTx);
        await cashRepo.SaveChangesAsync();

        var publishedEvents = new List<object>();
        var publisher = new TestPublisher(publishedEvents, async (evt, ct) =>
        {
            if (evt is PaymentVerifiedIntegrationEvent verifiedEvt)
            {
                await new FinancePaymentVerifiedConsumer(
                    billingRepo, NullLogger<FinancePaymentVerifiedConsumer>.Instance).Handle(verifiedEvt, ct);
                await new AdmissionsPaymentVerifiedConsumer(appRepo).Handle(verifiedEvt, ct);
            }
        });

        var handler = new CompleteCashTransactionCommandHandler(cashRepo, publisher);
        var first = await handler.Handle(new CompleteCashTransactionCommand(cashTx.TransactionToken), CancellationToken.None);
        var duplicate = await handler.Handle(new CompleteCashTransactionCommand(cashTx.TransactionToken), CancellationToken.None);

        first.IsSuccess.Should().BeTrue();
        duplicate.IsFailure.Should().BeTrue();
        duplicate.Error.Code.Should().Be("CashTransaction.AlreadyProcessed");

        var updatedApp = await appRepo.GetByIdAsync(appId);
        updatedApp!.ApplicationFeeStatus.Should().Be("Paid");

        var updatedBilling = await billingRepo.GetByStudentIdAsync(deterministicGuid);
        updatedBilling!.PaidAmount.Should().Be(500.00m);
        updatedBilling.Status.Should().Be("PAID");

        publishedEvents.Should().ContainSingle(e => e is PaymentVerifiedIntegrationEvent);
    }
}
