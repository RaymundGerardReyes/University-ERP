---
name: backend-cqrs-scaffolder
description: >-
  Scaffolds a complete CQRS vertical feature slice (Command/Query, Handler, Validator, Minimal API endpoint, and companion Unit/Integration tests) within any of the 22 backend bounded contexts in University-ERP-Backend.
---

# Backend CQRS Feature Scaffolder Skill

This skill provides step-by-step instructions and compilable code templates for scaffolding a complete CQRS vertical feature slice in `University-ERP-Backend`.

Before scaffolding, check [module-maturity-baseline.md](./references/module-maturity-baseline.md) to verify whether the target module is live, Wave 2 stubbed, or dormant (`Assessments`, `Teaching`).

---

## 1. Directory Structure per Feature

When creating a new Command or Query in `src/Modules/<Domain>/<Module>/`:

```
src/Modules/<Domain>/<Module>/
├── <Module>.Application/
│   └── Features/
│       └── <FeatureName>/
│           ├── <FeatureName>Command.cs          # Command record or Query record
│           ├── <FeatureName>CommandHandler.cs   # MediatR IRequestHandler implementation
│           ├── <FeatureName>CommandValidator.cs # FluentValidation AbstractValidator
│           └── <FeatureName>ResponseDto.cs      # Optional output DTO
├── <Module>.Presentation/
│   └── Endpoints/
│       └── <FeatureName>Endpoint.cs             # Minimal API route definition
└── <Module>.Tests/
    ├── Unit/Application/
    │   └── <FeatureName>CommandHandlerTests.cs  # Isolated unit test
    └── Integration/Endpoints/
        └── <FeatureName>EndpointTests.cs        # End-to-end endpoint integration test
```

---

## 2. Command Code Templates

### A. `<FeatureName>Command.cs`
```csharp
using MediatR;
using SharedKernel.Domain.Primitives;

namespace <Module>.Application.Features.<FeatureName>;

public sealed record <FeatureName>Command(
    Guid AggregateId,
    string ParameterName,
    decimal Amount
) : IRequest<Result<<FeatureName>ResponseDto>>;
```

### B. `<FeatureName>CommandValidator.cs`
```csharp
using FluentValidation;

namespace <Module>.Application.Features.<FeatureName>;

public sealed class <FeatureName>CommandValidator : AbstractValidator<<FeatureName>Command>
{
    public <FeatureName>CommandValidator()
    {
        RuleFor(x => x.AggregateId)
            .NotEmpty().WithMessage("Aggregate ID is required.");

        RuleFor(x => x.ParameterName)
            .NotEmpty().MaximumLength(100).WithMessage("Parameter name must not exceed 100 characters.");

        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Amount must be greater than zero.");
    }
}
```

### C. `<FeatureName>CommandHandler.cs`
```csharp
using MediatR;
using <Module>.Application.Abstractions;
using SharedKernel.Domain.Primitives;

namespace <Module>.Application.Features.<FeatureName>;

public sealed class <FeatureName>CommandHandler
    : IRequestHandler<<FeatureName>Command, Result<<FeatureName>ResponseDto>>
{
    private readonly I<Module>Repository _repository;

    public <FeatureName>CommandHandler(I<Module>Repository repository)
    {
        _repository = repository;
    }

    public async Task<Result<<FeatureName>ResponseDto>> Handle(
        <FeatureName>Command request,
        CancellationToken cancellationToken)
    {
        var aggregate = await _repository.GetByIdAsync(request.AggregateId, cancellationToken);
        if (aggregate is null)
        {
            return Result<<FeatureName>ResponseDto>.Failure(
                new Error("<Module>.NotFound", $"Record '{request.AggregateId}' was not found."));
        }

        var result = aggregate.ExecuteBusinessLogic(request.ParameterName, request.Amount);
        if (result.IsFailure)
        {
            return Result<<FeatureName>ResponseDto>.Failure(result.Error);
        }

        await _repository.SaveChangesAsync(cancellationToken);

        return Result<<FeatureName>ResponseDto>.Success(
            new <FeatureName>ResponseDto(aggregate.Id, "Operation completed successfully."));
    }
}
```

---

## 3. Presentation Endpoint Mapping (MVC `[ApiController]`)

Create `<FeatureName>Endpoint.cs` in `<Module>.Presentation/Endpoints/`:

```csharp
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using <Module>.Application.Features.<FeatureName>;

namespace <Module>.Presentation.Endpoints;

[ApiController]
[Route("api/v1/<module-slug>/<feature-slug>")]
public sealed class <FeatureName>Endpoint : ControllerBase
{
    private readonly ISender _sender;

    public <FeatureName>Endpoint(ISender sender) => _sender = sender;

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Execute(
        [FromBody] <FeatureName>Command command,
        CancellationToken ct)
    {
        var result = await _sender.Send(command, ct);
        if (result.IsFailure)
        {
            return result.Error.Code.EndsWith(".NotFound", StringComparison.Ordinal)
                ? NotFound(new { code = result.Error.Code, message = result.Error.Description })
                : BadRequest(new { code = result.Error.Code, message = result.Error.Description });
        }

        return Ok(result.Value);
    }
}
```

### Mandatory Host-Wiring & Test Checklist
1. Register module Application & Infrastructure in `Bootstrap/UniversityErp.Api/ModuleRegistration/<Cluster>ModulesRegistration.cs`.
2. Ensure `<Module>.Presentation` is added via `.AddApplicationPart(...)` **once** in `Bootstrap/UniversityErp.Api/Program.cs`.
3. Verify RBAC policy coverage in `Bootstrap/UniversityErp.Api/Middleware/ModuleAuthorizationConvention.cs`.
4. Add idempotent PostgreSQL DDL in `Bootstrap/UniversityErp.Migrator/Program.cs` (and EF migration/config).
5. Ensure `<Module>.Tests.csproj` references `Microsoft.EntityFrameworkCore.InMemory` (`10.0.10`) for InMemory regression tests and `<Module>.Presentation.csproj` for controller tests.

---

## 4. Companion Unit Test

Create in `<Module>.Tests/Unit/Application/<FeatureName>CommandHandlerTests.cs`:

```csharp
using FluentAssertions;
using NSubstitute;
using <Module>.Application.Abstractions;
using <Module>.Application.Features.<FeatureName>;
using Xunit;

namespace <Module>.Tests.Unit.Application;

public class <FeatureName>CommandHandlerTests
{
    private readonly I<Module>Repository _repository = Substitute.For<I<Module>Repository>();
    private readonly <FeatureName>CommandHandler _handler;

    public <FeatureName>CommandHandlerTests()
    {
        _handler = new <FeatureName>CommandHandler(_repository);
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenAggregateNotFound()
    {
        // Arrange
        var command = new <FeatureName>Command(Guid.NewGuid(), "Test", 100);
        _repository.GetByIdAsync(command.AggregateId, Arg.Any<CancellationToken>())
            .Returns((AggregateRoot?)null);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("<Module>.NotFound");
    }
}
```

