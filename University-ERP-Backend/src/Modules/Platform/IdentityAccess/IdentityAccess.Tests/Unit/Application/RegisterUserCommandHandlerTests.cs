namespace IdentityAccess.Tests.Unit.Application;

using FluentAssertions;
using FluentValidation;
using IdentityAccess.Application;
using IdentityAccess.Application.Abstractions;
using IdentityAccess.Application.Features.RegisterUser;
using IdentityAccess.Domain.Aggregates;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NSubstitute;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

public class RegisterUserCommandHandlerTests
{
    private readonly ILogger<RegisterUserCommandHandler> _logger = Substitute.For<ILogger<RegisterUserCommandHandler>>();
    private readonly IUserRepository _repo = Substitute.For<IUserRepository>();

    [Fact]
    public async Task Handle_CreatesUserWithDefaultApplicantRole_AndPersists()
    {
        User? persisted = null;
        _repo.ExistsWithEmailAsync("new@university.edu", Arg.Any<CancellationToken>()).Returns(false);
        _repo.AddAsync(Arg.Do<User>(u => persisted = u), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);

        var handler = new RegisterUserCommandHandler(_logger, _repo);
        var result = await handler.Handle(new RegisterUserCommand("new@university.edu", "New", "Applicant", "SecurePass123!"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        persisted.Should().NotBeNull();
        persisted!.Role.Should().Be("Applicant");
        BCrypt.Net.BCrypt.Verify("SecurePass123!", persisted.PasswordHash).Should().BeTrue();
        await _repo.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_RejectsDuplicateEmail()
    {
        _repo.ExistsWithEmailAsync("taken@university.edu", Arg.Any<CancellationToken>()).Returns(true);

        var handler = new RegisterUserCommandHandler(_logger, _repo);
        var result = await handler.Handle(new RegisterUserCommand("taken@university.edu", "A", "B", "SecurePass123!"), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("User.DuplicateEmail");
        await _repo.DidNotReceive().AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public void AddIdentityAccessApplication_RegistersRegisterUserCommandValidator()
    {
        var services = new ServiceCollection();
        services.AddIdentityAccessApplication();
        using var sp = services.BuildServiceProvider();

        sp.GetService<IValidator<RegisterUserCommand>>().Should().BeOfType<RegisterUserCommandValidator>();
    }
}
