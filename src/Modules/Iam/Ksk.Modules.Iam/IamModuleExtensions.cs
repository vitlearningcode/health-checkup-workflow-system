using FluentValidation;
using Ksk.Modules.Iam.Application.Abstractions;
using Ksk.Modules.Iam.Application.Auth.Dtos;
using Ksk.Modules.Iam.Application.Auth.Login;
using Ksk.Modules.Iam.Application.Authorization;
using Ksk.Modules.Iam.Contracts;
using Ksk.Modules.Iam.Domain.Repositories;
using Ksk.Modules.Iam.Infrastructure.Persistence;
using Ksk.Modules.Iam.Infrastructure.Persistence.Repositories;
using Ksk.Modules.Iam.Infrastructure.Security;
using Ksk.Modules.Iam.Presentation;
using Ksk.SharedKernel.Abstractions;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Ksk.Modules.Iam;

public static class IamModuleExtensions
{
    public static IServiceCollection AddIamModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));

        var connectionString = configuration.GetConnectionString("HealthCheckDb");
        services.AddDbContext<IamDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<IIamAuthRepository, EfIamAuthRepository>();
        services.AddSingleton<IPasswordHasher, Argon2PasswordHasher>();
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddScoped<IPractitionerAuthorizer, PractitionerAuthorizer>();
        services.AddScoped<AuthProfileMapper>();
        services.AddScoped<IValidator<LoginCommand>, LoginCommandValidator>();

        return services;
    }

    public static IEndpointRouteBuilder MapIamEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapAuthEndpoints();
        return app;
    }
}
