namespace Payroll.Application.Features.GeneratePayslip;

using System;
using System.Threading;
using System.Threading.Tasks;
using Contracts.IntegrationEvents.Administration;
using MediatR;
using Payroll.Application.Abstractions;
using Payroll.Domain.Aggregates;
using SharedKernel.Domain.Primitives;

public sealed record GeneratePayslipCommand(
    Guid EmployeeId,
    decimal BasicSalary,
    decimal Allowances,
    decimal Deductions,
    string PayPeriod) : IRequest<Result<Guid>>;

public sealed class GeneratePayslipCommandHandler : IRequestHandler<GeneratePayslipCommand, Result<Guid>>
{
    private readonly IPayslipRepository _repository;
    private readonly IPublisher? _publisher;

    public GeneratePayslipCommandHandler(IPayslipRepository repository, IPublisher? publisher = null)
    {
        _repository = repository;
        _publisher = publisher;
    }

    public async Task<Result<Guid>> Handle(GeneratePayslipCommand request, CancellationToken cancellationToken)
    {
        var payslipResult = Payslip.Generate(
            request.EmployeeId,
            request.BasicSalary,
            request.Allowances,
            request.Deductions,
            request.PayPeriod);

        if (payslipResult.IsFailure)
        {
            return Result<Guid>.Failure(payslipResult.Error);
        }

        var payslip = payslipResult.Value;
        await _repository.AddAsync(payslip, cancellationToken);

        if (_publisher is not null)
        {
            await _publisher.Publish(
                new PayrollCalculatedIntegrationEvent(
                    Guid.NewGuid(),
                    DateTime.UtcNow,
                    payslip.Id,
                    1,
                    payslip.NetPay,
                    payslip.PayPeriod),
                cancellationToken);
        }

        return Result<Guid>.Success(payslip.Id);
    }
}
