namespace Payroll.Application.Features.GetPayslips;

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Payroll.Application.Abstractions;

public sealed record PayrollRecordDto(
    string Id,
    string EmployeeId,
    string EmployeeName,
    string Department,
    decimal BasicSalary,
    decimal Allowances,
    decimal Deductions,
    decimal NetPay,
    string PayPeriod,
    string Status,
    string GeneratedDate);

public sealed record GetPayslipsQuery(string? PayPeriod = null) : IRequest<IReadOnlyList<PayrollRecordDto>>;

public sealed class GetPayslipsQueryHandler : IRequestHandler<GetPayslipsQuery, IReadOnlyList<PayrollRecordDto>>
{
    private readonly IPayslipRepository _repository;

    public GetPayslipsQueryHandler(IPayslipRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyList<PayrollRecordDto>> Handle(GetPayslipsQuery request, CancellationToken cancellationToken)
    {
        var payslips = await _repository.GetAllAsync(request.PayPeriod, cancellationToken);
        return payslips
            .Select(p => new PayrollRecordDto(
                p.Id.ToString(),
                p.EmployeeId.ToString(),
                $"Employee {p.EmployeeId.ToString()[..8]}",
                "Administration",
                p.BasicSalary,
                p.Allowances,
                p.Deductions,
                p.NetPay,
                p.PayPeriod,
                "COMPUTED",
                p.IssuedOnUtc.ToString("yyyy-MM-dd")))
            .ToList();
    }
}
