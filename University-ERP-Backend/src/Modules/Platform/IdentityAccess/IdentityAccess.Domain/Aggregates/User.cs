namespace IdentityAccess.Domain.Aggregates;

using SharedKernel.Domain.Primitives;
using System;

public sealed class User : AggregateRoot<Guid>
{
    public const string DefaultRole = "Applicant";

    public string Email { get; private set; } = string.Empty;
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public string Role { get; private set; } = DefaultRole;
    public bool IsActive { get; private set; }
    public DateTime CreatedOnUtc { get; private set; }

    private User() { }

    private User(Guid id, string email, string firstName, string lastName, string passwordHash, string role) : base(id)
    {
        Email = email;
        FirstName = firstName;
        LastName = lastName;
        PasswordHash = passwordHash;
        Role = string.IsNullOrWhiteSpace(role) ? DefaultRole : role.Trim();
        IsActive = true;
        CreatedOnUtc = DateTime.UtcNow;
    }

    public static Result<User> Register(
        string email,
        string firstName,
        string lastName,
        string passwordHash,
        string role = DefaultRole)
    {
        if (string.IsNullOrWhiteSpace(email))
            return Result<User>.Failure(new Error("User.InvalidEmail", "Email is required."));

        if (string.IsNullOrWhiteSpace(passwordHash))
            return Result<User>.Failure(new Error("User.InvalidPassword", "Password hash cannot be empty."));

        var normalizedRole = string.IsNullOrWhiteSpace(role) ? DefaultRole : role.Trim();
        return Result<User>.Success(new User(Guid.NewGuid(), email, firstName, lastName, passwordHash, normalizedRole));
    }

    public Result<bool> UpdateRole(string role)
    {
        if (string.IsNullOrWhiteSpace(role))
            return Result<bool>.Failure(new Error("User.InvalidRole", "Role is required."));

        Role = role.Trim();
        return Result<bool>.Success(true);
    }

    public void Deactivate()
    {
        IsActive = false;
    }
}
