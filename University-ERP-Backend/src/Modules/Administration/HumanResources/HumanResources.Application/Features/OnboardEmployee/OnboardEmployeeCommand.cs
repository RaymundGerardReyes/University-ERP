namespace HumanResources.Application.Features.OnboardEmployee;

using System;
using System.Threading;
using System.Threading.Tasks;
using HumanResources.Application.Abstractions;
using HumanResources.Domain.Aggregates;
using MediatR;
using SharedKernel.Domain.Primitives;

public sealed record OnboardEmployeeCommand(string FirstName, string LastName, string Role, string DepartmentId) : IRequest<Result<Guid>>;

public sealed class OnboardEmployeeCommandHandler : IRequestHandler<OnboardEmployeeCommand, Result<Guid>>
{
    private readonly IEmployeeRepository _repository;

    public OnboardEmployeeCommandHandler(IEmployeeRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<Guid>> Handle(OnboardEmployeeCommand request, CancellationToken cancellationToken)
    {
        var employeeResult = Employee.Onboard(
            request.FirstName,
            request.LastName,
            request.Role,
            request.DepartmentId);

        if (employeeResult.IsFailure)
        {
            return Result<Guid>.Failure(employeeResult.Error);
        }

        await _repository.AddAsync(employeeResult.Value, cancellationToken);
        return Result<Guid>.Success(employeeResult.Value.Id);
    }
}
