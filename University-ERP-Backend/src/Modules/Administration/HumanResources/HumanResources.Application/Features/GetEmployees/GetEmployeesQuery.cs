namespace HumanResources.Application.Features.GetEmployees;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HumanResources.Application.Abstractions;
using MediatR;

public sealed record EmployeeDto(
    Guid Id,
    string FirstName,
    string LastName,
    string Role,
    string DepartmentId,
    string Status,
    DateTime HiredOnUtc);

public sealed record GetEmployeesQuery : IRequest<IReadOnlyList<EmployeeDto>>;

public sealed class GetEmployeesQueryHandler : IRequestHandler<GetEmployeesQuery, IReadOnlyList<EmployeeDto>>
{
    private readonly IEmployeeRepository _repository;

    public GetEmployeesQueryHandler(IEmployeeRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyList<EmployeeDto>> Handle(GetEmployeesQuery request, CancellationToken cancellationToken)
    {
        var employees = await _repository.GetAllAsync(cancellationToken);
        return employees
            .Select(e => new EmployeeDto(
                e.Id,
                e.FirstName,
                e.LastName,
                e.Role,
                e.DepartmentId,
                e.Status,
                e.HiredOnUtc))
            .ToList();
    }
}
