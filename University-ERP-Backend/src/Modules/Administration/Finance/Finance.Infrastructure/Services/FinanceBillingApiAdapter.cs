namespace Finance.Infrastructure.Services;

using Contracts.PublicApiContracts.Administration;
using Finance.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

public sealed class FinanceBillingApiAdapter(FinanceDbContext dbContext) : IFinanceBillingApi
{
    public async Task<decimal> GetOutstandingBalanceAsync(
        Guid studentId,
        CancellationToken cancellationToken = default)
    {
        var billings = await dbContext.StudentBillings
            .AsNoTracking()
            .Where(b => b.StudentId == studentId)
            .ToListAsync(cancellationToken);

        return billings.Sum(b => Math.Max(0m, b.TotalAmount - b.PaidAmount));
    }

    public async Task<IReadOnlyCollection<InvoiceSummaryDto>> GetBillingHistoryAsync(
        Guid studentId,
        CancellationToken cancellationToken = default)
    {
        var billings = await dbContext.StudentBillings
            .AsNoTracking()
            .Where(b => b.StudentId == studentId)
            .OrderByDescending(b => b.IssuedOnUtc)
            .ToListAsync(cancellationToken);

        return billings
            .Select(b => new InvoiceSummaryDto(
                InvoiceId: b.Id,
                IssueDate: b.IssuedOnUtc,
                TotalAmount: b.TotalAmount,
                AmountPaid: b.PaidAmount,
                Status: b.Status))
            .ToList();
    }
}
