using FluentValidation;
using Ksk.Modules.Billing.Application.Payments.ConfirmPayment;
using Ksk.Modules.Billing.Contracts;
using Ksk.Modules.Billing.Domain.Repositories;
using Ksk.Modules.Billing.Infrastructure.Persistence;
using Ksk.Modules.Billing.Infrastructure.Persistence.Repositories;
using Ksk.Modules.Billing.Presentation;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Ksk.Modules.Billing;

public static class BillingModuleExtensions
{
    public static IServiceCollection AddBillingModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("HealthCheckDb");
        services.AddDbContext<BillingDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<IPaymentRecordRepository, EfPaymentRecordRepository>();
        services.AddScoped<IBillingGateway, EfBillingGateway>();
        services.AddScoped<IBillingReportingGateway, DapperBillingReportingGateway>();

        services.AddScoped<IValidator<ConfirmGatekeepingPaymentCommand>, ConfirmGatekeepingPaymentCommandValidator>();

        return services;
    }

    public static IEndpointRouteBuilder MapBillingEndpoints(this IEndpointRouteBuilder app)
    {
        BillingEndpoints.MapBillingEndpoints(app);
        return app;
    }
}
