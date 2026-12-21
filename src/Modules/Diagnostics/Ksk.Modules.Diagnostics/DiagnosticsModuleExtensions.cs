using FluentValidation;
using Ksk.Modules.Diagnostics.Application.Orders.AddSupplementalOrder;
using Ksk.Modules.Diagnostics.Application.Orders.CancelOrder;
using Ksk.Modules.Diagnostics.Application.Orders.EnterResult;
using Ksk.Modules.Diagnostics.Application.Services.CreateDiagnosticService;
using Ksk.Modules.Diagnostics.Application.Services.UpdateDiagnosticService;
using Ksk.Modules.Diagnostics.Application.Services.UpdateDiagnosticServicePrice;
using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.Diagnostics.Domain.Repositories;
using Ksk.Modules.Diagnostics.Infrastructure.Persistence;
using Ksk.Modules.Diagnostics.Infrastructure.Persistence.Repositories;
using Ksk.Modules.Diagnostics.Presentation;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Ksk.Modules.Diagnostics;

public static class DiagnosticsModuleExtensions
{
    public static IServiceCollection AddDiagnosticsModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("HealthCheckDb");
        services.AddDbContext<DiagnosticsDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<IDiagnosticServiceRepository, EfDiagnosticServiceRepository>();
        services.AddScoped<IDiagnosticOrderRepository, EfDiagnosticOrderRepository>();
        services.AddScoped<IDiagnosticServiceLookup, EfDiagnosticServiceLookup>();
        services.AddScoped<IDiagnosticOrderGateway, EfDiagnosticOrderGateway>();
        services.AddScoped<IDiagnosticsReportingGateway, DapperDiagnosticsReportingGateway>();

        services.AddScoped<IValidator<CreateDiagnosticServiceCommand>, CreateDiagnosticServiceCommandValidator>();
        services.AddScoped<IValidator<UpdateDiagnosticServiceCommand>, UpdateDiagnosticServiceCommandValidator>();
        services.AddScoped<IValidator<UpdateDiagnosticServicePriceCommand>, UpdateDiagnosticServicePriceCommandValidator>();
        services.AddScoped<IValidator<AddSupplementalDiagnosticOrderCommand>, AddSupplementalDiagnosticOrderCommandValidator>();
        services.AddScoped<IValidator<EnterDiagnosticOrderResultCommand>, EnterDiagnosticOrderResultCommandValidator>();
        services.AddScoped<IValidator<CancelDiagnosticOrderCommand>, CancelDiagnosticOrderCommandValidator>();

        return services;
    }

    public static IEndpointRouteBuilder MapDiagnosticsEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapDiagnosticServiceEndpoints();
        app.MapDiagnosticOrderEndpoints();
        return app;
    }
}
