namespace Finance.Application.Abstractions;

using Finance.Domain.Aggregates;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

public interface IPayrollDisbursementRepository
{
    Task<PayrollDisbursement?> GetByPayrollBatchIdAsync(Guid payrollBatchId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PayrollDisbursement>> GetAllAsync(CancellationToken cancellationToken = default);
    Task AddAsync(PayrollDisbursement disbursement, CancellationToken cancellationToken = default);
    Task UpdateAsync(PayrollDisbursement disbursement, CancellationToken cancellationToken = default);
}
