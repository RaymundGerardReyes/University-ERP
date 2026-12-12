namespace LearningManagement.Infrastructure;

using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using LearningManagement.Application.Abstractions;
using LearningManagement.Infrastructure.Persistence;
using LearningManagement.Infrastructure.Repositories;
using LearningManagement.Infrastructure.Security;

public static class LearningManagementModuleRegistration
{
    private const string PlaceholderSecret = "REPLACE_WITH_STRONG_SECRET_IN_USER_SECRETS_OR_ENV";

    public static IServiceCollection AddLearningManagementModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Host=localhost;Port=5432;Database=university_erp;Username=postgres;Password=postgres";

        services.AddDbContext<LearningManagementDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__EFMigrationsHistory", "lms")));

        services.AddDbContext<LmsDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__EFMigrationsHistory", "lms")));

        var configuredLmsSecret = configuration["LmsOffline:ScheduleTokenSecret"];
        var tokenSecret = (!string.IsNullOrWhiteSpace(configuredLmsSecret) &&
                           !string.Equals(configuredLmsSecret, PlaceholderSecret, StringComparison.Ordinal))
            ? configuredLmsSecret
            : configuration["LMS_SCHEDULE_TOKEN_SECRET"]
                ?? configuration["JWT_SECRET_KEY"]
                ?? "dev-lms-schedule-token-secret-key-2026";

        services.AddSingleton<IScheduleTokenVerifier>(_ => new ScheduleTokenVerifier(tokenSecret));
        services.AddScoped<ILearningManagementRepository, LearningManagementRepository>();
        services.AddScoped<IOfflineSubmissionRepository, OfflineSubmissionRepository>();

        return services.AddLearningManagementInfrastructure();
    }

    public static IServiceCollection AddLearningManagementInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<ICourseSyllabusRepository, CourseSyllabusRepository>();

        return services;
    }
}
