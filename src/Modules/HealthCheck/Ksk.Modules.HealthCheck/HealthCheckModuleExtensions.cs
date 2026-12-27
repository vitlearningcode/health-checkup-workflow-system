using FluentValidation;
using Ksk.Modules.HealthCheck.Application.Catalog.Packages.AddServicePackageItem;
using Ksk.Modules.HealthCheck.Application.Catalog.Packages.CreateServicePackage;
using Ksk.Modules.HealthCheck.Application.Catalog.Packages.UpdateServicePackage;
using Ksk.Modules.HealthCheck.Application.Catalog.Templates.AddClinicalParameter;
using Ksk.Modules.HealthCheck.Application.Catalog.Templates.CreateTemplate;
using Ksk.Modules.HealthCheck.Application.Catalog.Templates.UpdateClinicalParameter;
using Ksk.Modules.HealthCheck.Application.Corporate.Abstractions;
using Ksk.Modules.HealthCheck.Application.Corporate.Contracts.CreateContract;
using Ksk.Modules.HealthCheck.Application.Corporate.Contracts.UpdateContract;
using Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.AddSupplementalStation;
using Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.BatchExamineInternalMedicine;
using Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.ExamineStation;
using Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.ExemptStation;
using Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.ReopenStation;
using Ksk.Modules.HealthCheck.Application.Ksk.Conclusions.ConcludeExamCase;
using Ksk.Modules.HealthCheck.Application.Ksk.Conclusions.OpenAmendment;
using Ksk.Modules.HealthCheck.Application.Ksk.Conclusions.PatientHistory;
using Ksk.Modules.HealthCheck.Application.Ksk.ExamCases.CancelExamCase;
using Ksk.Modules.HealthCheck.Application.Ksk.ExamCases.RegisterIndividualExamCase;
using Ksk.Modules.HealthCheck.Application.Ksk.Patients.CreatePatient;
using Ksk.Modules.HealthCheck.Application.Ksk.Patients.UpdatePatient;
using Ksk.Modules.HealthCheck.Application.Ksk.Readiness;
using Ksk.Modules.HealthCheck.Application.Ksk.RuleEngine;
using Ksk.Modules.HealthCheck.Application.Ksk.Vitals.UpsertVitalSigns;
using Ksk.Modules.HealthCheck.Application.Reporting.Dashboard;
using Ksk.Modules.HealthCheck.Application.Reporting.Excel;
using Ksk.Modules.HealthCheck.Application.Reporting.Pdf;
using Ksk.Modules.HealthCheck.Contracts;
using Ksk.Modules.HealthCheck.Domain.Catalog.Repositories;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.Modules.HealthCheck.Domain.Ksk.Services;
using Ksk.Modules.HealthCheck.Infrastructure.Excel;
using Ksk.Modules.HealthCheck.Infrastructure.Pdf;
using Ksk.Modules.HealthCheck.Infrastructure.Persistence;
using Ksk.Modules.HealthCheck.Infrastructure.Persistence.Queries;
using Ksk.Modules.HealthCheck.Infrastructure.Persistence.Repositories;
using Ksk.Modules.HealthCheck.Presentation;
using Ksk.SharedKernel.Abstractions;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using QuestPDF.Infrastructure;

namespace Ksk.Modules.HealthCheck;

public static class HealthCheckModuleExtensions
{
    public static IServiceCollection AddHealthCheckModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        var connectionString = configuration.GetConnectionString("HealthCheckDb");
        services.AddDbContext<HealthCheckDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<IAuditLogWriter, EfAuditLogWriter>();
        services.AddScoped<IExamTemplateRepository, EfExamTemplateRepository>();
        services.AddScoped<IServicePackageRepository, EfServicePackageRepository>();
        services.AddScoped<IPatientRepository, EfPatientRepository>();
        services.AddScoped<IExamCaseRepository, EfExamCaseRepository>();
        services.AddScoped<ICorporateContractRepository, EfCorporateContractRepository>();
        services.AddScoped<IBatchImportRepository, EfBatchImportRepository>();
        services.AddScoped<IVitalSignsRepository, EfVitalSignsRepository>();
        services.AddScoped<IClinicalStationRepository, EfClinicalStationRepository>();
        services.AddScoped<IConclusionRepository, EfConclusionRepository>();
        services.AddScoped<IPatientHistoryReadQueries, DapperPatientHistoryReadQueries>();
        services.AddScoped<IDashboardReadQueries, DapperDashboardReadQueries>();
        services.AddScoped<IExamCaseBillingGateway, EfExamCaseBillingGateway>();
        services.AddScoped<IExamCaseClinicalGateway, EfExamCaseClinicalGateway>();
        services.AddSingleton<ICorporateBatchExcelService, ClosedXmlCorporateBatchExcelService>();
        services.AddSingleton<ICorporateSummaryExcelService, ClosedXmlCorporateSummaryExcelService>();
        services.AddSingleton<IMau03PdfExportService, QuestPdfMau03ExportService>();

        services.AddSingleton<IParameterDataTypeValidator, NumericParameterDataTypeValidator>();
        services.AddSingleton<IParameterDataTypeValidator, TextParameterDataTypeValidator>();
        services.AddSingleton<IParameterDataTypeValidator, BooleanParameterDataTypeValidator>();
        services.AddSingleton<IParameterDataTypeValidator, EnumParameterDataTypeValidator>();
        services.AddSingleton<IParameterValueValidator, CompositeParameterValueValidator>();

        services.AddScoped<ICaseReadinessEvaluator, CaseReadinessEvaluator>();
        services.AddSingleton<IHealthClassificationStrategy, OnDemandSkipClassificationStrategy>();
        services.AddSingleton<IHealthClassificationStrategy, RoutineWorstCaseClassificationStrategy>();
        services.AddSingleton<IHealthClassificationRuleEngine, HealthClassificationRuleEngine>();

        services.AddScoped<IValidator<CreateTemplateCommand>, CreateTemplateCommandValidator>();
        services.AddScoped<IValidator<AddClinicalParameterCommand>, AddClinicalParameterCommandValidator>();
        services.AddScoped<IValidator<UpdateClinicalParameterCommand>, UpdateClinicalParameterCommandValidator>();
        services.AddScoped<IValidator<CreateServicePackageCommand>, CreateServicePackageCommandValidator>();
        services.AddScoped<IValidator<UpdateServicePackageCommand>, UpdateServicePackageCommandValidator>();
        services.AddScoped<IValidator<AddServicePackageItemCommand>, AddServicePackageItemCommandValidator>();
        services.AddScoped<IValidator<CreatePatientCommand>, CreatePatientCommandValidator>();
        services.AddScoped<IValidator<UpdatePatientCommand>, UpdatePatientCommandValidator>();
        services.AddScoped<IValidator<RegisterIndividualExamCaseCommand>, RegisterIndividualExamCaseCommandValidator>();
        services.AddScoped<IValidator<CancelExamCaseCommand>, CancelExamCaseCommandValidator>();
        services.AddScoped<IValidator<CreateCorporateContractCommand>, CreateCorporateContractCommandValidator>();
        services.AddScoped<IValidator<UpdateCorporateContractCommand>, UpdateCorporateContractCommandValidator>();
        services.AddScoped<IValidator<UpsertVitalSignsCommand>, UpsertVitalSignsCommandValidator>();
        services.AddScoped<IValidator<ExamineStationCommand>, ExamineStationCommandValidator>();
        services.AddScoped<IValidator<BatchExamineInternalMedicineCommand>, BatchExamineInternalMedicineCommandValidator>();
        services.AddScoped<IValidator<ExemptStationCommand>, ExemptStationCommandValidator>();
        services.AddScoped<IValidator<ReopenStationCommand>, ReopenStationCommandValidator>();
        services.AddScoped<IValidator<AddSupplementalStationCommand>, AddSupplementalStationCommandValidator>();
        services.AddScoped<IValidator<ConcludeExamCaseCommand>, ConcludeExamCaseCommandValidator>();
        services.AddScoped<IValidator<OpenExamCaseAmendmentCommand>, OpenExamCaseAmendmentCommandValidator>();

        return services;
    }

    public static IEndpointRouteBuilder MapHealthCheckEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapTemplateEndpoints();
        app.MapServicePackageEndpoints();
        app.MapPatientEndpoints();
        app.MapExamCaseEndpoints();
        app.MapCorporateContractEndpoints();
        app.MapVitalSignsEndpoints();
        app.MapClinicalStationEndpoints();
        app.MapConclusionEndpoints();
        app.MapDashboardEndpoints();
        return app;
    }
}
