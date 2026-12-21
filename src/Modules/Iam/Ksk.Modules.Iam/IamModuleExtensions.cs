using FluentValidation;
using Ksk.Modules.Iam.Application.Abstractions;
using Ksk.Modules.Iam.Application.Auth.Dtos;
using Ksk.Modules.Iam.Application.Auth.Login;
using Ksk.Modules.Iam.Application.Authorization;
using Ksk.Modules.Iam.Application.Practitioners.AssignPractitionerSpecialty;
using Ksk.Modules.Iam.Application.Practitioners.CreatePractitioner;
using Ksk.Modules.Iam.Application.Practitioners.UpdatePractitioner;
using Ksk.Modules.Iam.Application.Specialties.CreateSpecialty;
using Ksk.Modules.Iam.Application.Specialties.UpdateSpecialty;
using Ksk.Modules.Iam.Application.Specialties.UpdateSpecialtyPrice;
using Ksk.Modules.Iam.Application.Users.CreateUser;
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
        services.AddScoped<IUserAccountRepository, EfUserAccountRepository>();
        services.AddScoped<IPractitionerRepository, EfPractitionerRepository>();
        services.AddScoped<ISpecialtyRepository, EfSpecialtyRepository>();
        services.AddScoped<ISpecialtyLookup, EfSpecialtyLookup>();
        services.AddScoped<IPractitionerLookup, EfPractitionerLookup>();

        services.AddSingleton<IPasswordHasher, Argon2PasswordHasher>();
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddScoped<IPractitionerAuthorizer, PractitionerAuthorizer>();
        services.AddScoped<AuthProfileMapper>();

        services.AddScoped<IValidator<LoginCommand>, LoginCommandValidator>();
        services.AddScoped<IValidator<CreateUserCommand>, CreateUserCommandValidator>();
        services.AddScoped<IValidator<CreatePractitionerCommand>, CreatePractitionerCommandValidator>();
        services.AddScoped<IValidator<UpdatePractitionerCommand>, UpdatePractitionerCommandValidator>();
        services.AddScoped<IValidator<AssignPractitionerSpecialtyCommand>, AssignPractitionerSpecialtyCommandValidator>();
        services.AddScoped<IValidator<CreateSpecialtyCommand>, CreateSpecialtyCommandValidator>();
        services.AddScoped<IValidator<UpdateSpecialtyCommand>, UpdateSpecialtyCommandValidator>();
        services.AddScoped<IValidator<UpdateSpecialtyPriceCommand>, UpdateSpecialtyPriceCommandValidator>();

        return services;
    }

    public static IEndpointRouteBuilder MapIamEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapAuthEndpoints();
        app.MapUserEndpoints();
        app.MapPractitionerEndpoints();
        app.MapSpecialtyEndpoints();
        return app;
    }
}
