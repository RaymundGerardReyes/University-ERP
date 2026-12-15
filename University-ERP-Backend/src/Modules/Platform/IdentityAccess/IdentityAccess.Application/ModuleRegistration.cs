namespace IdentityAccess.Application;

using FluentValidation;
using IdentityAccess.Application.Features.RegisterUser;
using Microsoft.Extensions.DependencyInjection;

public static class IdentityAccessApplicationRegistration
{
    public static IServiceCollection AddIdentityAccessApplication(this IServiceCollection services)
    {
        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(RegisterUserCommand).Assembly));

        services.AddScoped<IValidator<RegisterUserCommand>, RegisterUserCommandValidator>();

        return services;
    }
}
