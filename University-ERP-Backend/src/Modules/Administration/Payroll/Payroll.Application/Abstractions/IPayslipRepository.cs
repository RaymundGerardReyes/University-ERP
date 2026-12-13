namespace Payroll.Application.Abstractions;

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Payroll.Domain.Aggregates;

public interface IPayslipRepository
{
    Task AddAsync(Payslip payslip, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Payslip>> GetAllAsync(string? payPeriod = null, CancellationToken cancellationToken = default);
}
