namespace IdentityAccess.Tests.Unit.Application;

using FluentAssertions;
using IdentityAccess.Application.Abstractions;
using IdentityAccess.Application.Features.AuthenticateUser;
using IdentityAccess.Domain.Aggregates;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using NSubstitute;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

public class AuthenticateUserQueryHandlerTests
{
    private readonly ILogger<AuthenticateUserQueryHandler> _logger = Substitute.For<ILogger<AuthenticateUserQueryHandler>>();
    private readonly IUserRepository _repo = Substitute.For<IUserRepository>();
    private readonly IConfiguration _config = new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["JWT_SECRET_KEY"] = "TrackA_SuperSecretTestSigningKey_AtLeast32Chars!",
            ["JWT_ISSUER"] = "https://auth.university.edu",
            ["JWT_AUDIENCE"] = "university-erp-api"
        }).Build();

    [Fact]
    public async Task Handle_UsesPersistedRole_NeverInfersAdminFromEmailPrefix()
    {
        var hash = BCrypt.Net.BCrypt.HashPassword("StrongPass123!", workFactor: 4);
        var user = User.Register("admin@university.edu", "Sneaky", "Applicant", hash, "Applicant").Value;
        _repo.FindByEmailAsync(user.Email, Arg.Any<CancellationToken>()).Returns(user);

        var handler = new AuthenticateUserQueryHandler(_logger, _repo, _config);
        var result = await handler.Handle(new AuthenticateUserQuery(user.Email, "StrongPass123!"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.User.Role.Should().Be("Applicant");
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.Value.Token);
        jwt.Claims.First(c => c.Type == "role").Value.Should().Be("Applicant");
    }

    [Fact]
    public async Task Handle_RejectsDeactivatedUser_EvenWithValidPassword()
    {
        var hash = BCrypt.Net.BCrypt.HashPassword("StrongPass123!", workFactor: 4);
        var user = User.Register("locked@university.edu", "Locked", "User", hash, "Admin").Value;
        user.Deactivate();
        _repo.FindByEmailAsync(user.Email, Arg.Any<CancellationToken>()).Returns(user);

        var handler = new AuthenticateUserQueryHandler(_logger, _repo, _config);
        var result = await handler.Handle(new AuthenticateUserQuery(user.Email, "StrongPass123!"), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Auth.AccountInactive");
    }

    [Fact]
    public async Task Handle_RejectsWrongPassword_WithInvalidCredentials()
    {
        var hash = BCrypt.Net.BCrypt.HashPassword("StrongPass123!", workFactor: 4);
        var user = User.Register("student@university.edu", "Jane", "Student", hash, "Student").Value;
        _repo.FindByEmailAsync(user.Email, Arg.Any<CancellationToken>()).Returns(user);

        var handler = new AuthenticateUserQueryHandler(_logger, _repo, _config);
        var result = await handler.Handle(new AuthenticateUserQuery(user.Email, "WrongPassword!"), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Auth.InvalidCredentials");
    }
}
