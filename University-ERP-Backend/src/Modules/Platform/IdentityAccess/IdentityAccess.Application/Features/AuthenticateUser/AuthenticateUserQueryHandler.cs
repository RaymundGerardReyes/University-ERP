namespace IdentityAccess.Application.Features.AuthenticateUser;

using IdentityAccess.Application.Abstractions;
using IdentityAccess.Domain.Aggregates;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using SharedKernel.Domain.Primitives;
using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

public sealed partial class AuthenticateUserQueryHandler : IRequestHandler<AuthenticateUserQuery, Result<AuthResponseDto>>
{
    private readonly ILogger<AuthenticateUserQueryHandler> _logger;
    private readonly IUserRepository _userRepository;
    private readonly IConfiguration _configuration;

    public AuthenticateUserQueryHandler(
        ILogger<AuthenticateUserQueryHandler> logger,
        IUserRepository userRepository,
        IConfiguration configuration)
    {
        _logger = logger;
        _userRepository = userRepository;
        _configuration = configuration;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Authentication attempt for user email: {Email}")]
    private partial void LogAuthAttempt(string email);

    [LoggerMessage(Level = LogLevel.Information, Message = "Authentication successful for user: {UserId}")]
    private partial void LogAuthSuccess(string userId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Authentication failed for email: {Email} - {Reason}")]
    private partial void LogAuthFailed(string email, string reason);

    public async Task<Result<AuthResponseDto>> Handle(AuthenticateUserQuery request, CancellationToken cancellationToken)
    {
        LogAuthAttempt(request.Email);

        if (string.IsNullOrWhiteSpace(request.Email))
        {
            LogAuthFailed("Unknown", "Email cannot be empty.");
            return Result<AuthResponseDto>.Failure(new Error("Auth.Empty", "Email cannot be empty."));
        }

        var user = await _userRepository.FindByEmailAsync(request.Email, cancellationToken);
        if (user is null)
        {
            LogAuthFailed(request.Email, "User not found.");
            return Result<AuthResponseDto>.Failure(new Error("Auth.InvalidCredentials", "Invalid email or password."));
        }

        if (!user.IsActive)
        {
            LogAuthFailed(request.Email, "Account is deactivated.");
            return Result<AuthResponseDto>.Failure(new Error("Auth.AccountInactive", "This account has been deactivated."));
        }

        var passwordValid = BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash);
        if (!passwordValid)
        {
            LogAuthFailed(request.Email, "Invalid password.");
            return Result<AuthResponseDto>.Failure(new Error("Auth.InvalidCredentials", "Invalid email or password."));
        }

        LogAuthSuccess(user.Id.ToString());

        var role = string.IsNullOrWhiteSpace(user.Role) ? User.DefaultRole : user.Role;
        var fullName = $"{user.FirstName} {user.LastName}".Trim();

        var token = GenerateJwtToken(user.Id.ToString(), user.Email, fullName, role);
        var userDto = new UserDto(user.Id.ToString(), user.Email, fullName, role);

        return Result<AuthResponseDto>.Success(new AuthResponseDto(token, userDto));
    }

    private string GenerateJwtToken(string userId, string email, string name, string role)
    {
        var secretKey = _configuration["JWT_SECRET_KEY"]
            ?? throw new InvalidOperationException("JWT_SECRET_KEY is not configured.");
        var issuer = _configuration["JWT_ISSUER"] ?? "https://auth.university.edu";
        var audience = _configuration["JWT_AUDIENCE"] ?? "university-erp-api";

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, userId),
            new Claim(JwtRegisteredClaimNames.Email, email),
            new Claim(JwtRegisteredClaimNames.Name, name),
            new Claim("role", role),
            new Claim(ClaimTypes.Role, role),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        };

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(8),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
