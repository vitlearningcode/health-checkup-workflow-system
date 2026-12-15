using Ksk.Modules.Diagnostics.Domain.Entities;
using Ksk.Modules.Diagnostics.Infrastructure.Persistence;
using Ksk.Modules.HealthCheck.Domain.Audit.Entities;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.Modules.HealthCheck.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

namespace Ksk.UnitTests.Persistence;

public sealed class Phase2DbContextMappingTests
{
    [Fact]
    public void HealthCheckDbContext_ShouldMapFourCatalogTables_AuditLogs_AndZeroCrossSchemaNavigations()
    {
        var options = new DbContextOptionsBuilder<HealthCheckDbContext>()
            .UseNpgsql("Host=localhost;Database=health_check_db;Username=postgres;Password=test")
            .Options;

        using var dbContext = new HealthCheckDbContext(options);

        var templateEntity = dbContext.Model.FindEntityType(typeof(ExamTemplateVersion));
        var paramEntity = dbContext.Model.FindEntityType(typeof(ClinicalParameterDef));
        var packageEntity = dbContext.Model.FindEntityType(typeof(ServicePackage));
        var packageItemEntity = dbContext.Model.FindEntityType(typeof(ServicePackageItem));
        var auditLogEntity = dbContext.Model.FindEntityType(typeof(AuditLog));

        Assert.NotNull(templateEntity);
        Assert.NotNull(paramEntity);
        Assert.NotNull(packageEntity);
        Assert.NotNull(packageItemEntity);
        Assert.NotNull(auditLogEntity);

        // 1. Verify schema and table names for 4 catalog tables
        Assert.Equal("catalog", templateEntity!.GetSchema());
        Assert.Equal("exam_template_versions", templateEntity.GetTableName());

        Assert.Equal("catalog", paramEntity!.GetSchema());
        Assert.Equal("clinical_parameter_defs", paramEntity.GetTableName());

        Assert.Equal("catalog", packageEntity!.GetSchema());
        Assert.Equal("service_packages", packageEntity.GetTableName());

        Assert.Equal("catalog", packageItemEntity!.GetSchema());
        Assert.Equal("service_package_items", packageItemEntity.GetTableName());

        // 2. Verify clinical_parameter_defs jsonb & zero cross-schema navigation to iam
        var enumOptionsProp = paramEntity.FindProperty(nameof(ClinicalParameterDef.EnumOptionsJson));
        Assert.NotNull(enumOptionsProp);
        Assert.Equal("enum_options_json", enumOptionsProp!.GetColumnName());
        Assert.Equal("jsonb", enumOptionsProp.GetColumnType());
        Assert.All(paramEntity.GetForeignKeys(), fk => Assert.Equal("catalog", fk.PrincipalEntityType.GetSchema()));

        // 3. Verify service_package_items has zero cross-schema FKs to iam or diagnostics
        Assert.All(packageItemEntity.GetForeignKeys(), fk => Assert.Equal("catalog", fk.PrincipalEntityType.GetSchema()));
        Assert.DoesNotContain(
            packageItemEntity.GetForeignKeys(),
            fk => fk.Properties.Any(p => p.Name is nameof(ServicePackageItem.SpecialtyId) or nameof(ServicePackageItem.DiagnosticServiceId)));

        // 4. Verify audit.audit_logs mapping (bigint GENERATED ALWAYS AS IDENTITY, varchar(40)[], jsonb, inet)
        Assert.Equal("audit", auditLogEntity!.GetSchema());
        Assert.Equal("audit_logs", auditLogEntity.GetTableName());

        var auditIdProp = auditLogEntity.FindProperty(nameof(AuditLog.Id));
        Assert.NotNull(auditIdProp);
        Assert.Equal("id", auditIdProp!.GetColumnName());
        Assert.Equal("bigint", auditIdProp.GetColumnType());
        Assert.Equal(NpgsqlValueGenerationStrategy.IdentityAlwaysColumn, auditIdProp.GetValueGenerationStrategy());

        var actorRolesProp = auditLogEntity.FindProperty(nameof(AuditLog.ActorRoles));
        Assert.NotNull(actorRolesProp);
        Assert.Equal("actor_roles", actorRolesProp!.GetColumnName());
        Assert.Equal("varchar(40)[]", actorRolesProp.GetColumnType());

        var beforeSnapshotProp = auditLogEntity.FindProperty(nameof(AuditLog.BeforeSnapshot));
        var afterSnapshotProp = auditLogEntity.FindProperty(nameof(AuditLog.AfterSnapshot));
        Assert.Equal("jsonb", beforeSnapshotProp!.GetColumnType());
        Assert.Equal("jsonb", afterSnapshotProp!.GetColumnType());

        var ipAddressProp = auditLogEntity.FindProperty(nameof(AuditLog.IpAddress));
        Assert.NotNull(ipAddressProp);
        Assert.Equal("ip_address", ipAddressProp!.GetColumnName());
        Assert.Equal("inet", ipAddressProp.GetColumnType());
    }

    [Fact]
    public void DiagnosticsDbContext_ShouldMapDiagnosticServices_WithExactColumnsAndZeroCrossSchemaForeignKeys()
    {
        var options = new DbContextOptionsBuilder<DiagnosticsDbContext>()
            .UseNpgsql("Host=localhost;Database=health_check_db;Username=postgres;Password=test")
            .Options;

        using var dbContext = new DiagnosticsDbContext(options);

        var diagEntity = dbContext.Model.FindEntityType(typeof(DiagnosticService));
        Assert.NotNull(diagEntity);
        Assert.Equal("diagnostics", diagEntity!.GetSchema());
        Assert.Equal("diagnostic_services", diagEntity.GetTableName());
        Assert.Empty(diagEntity.GetForeignKeys());

        Assert.Equal("service_code", diagEntity.FindProperty(nameof(DiagnosticService.ServiceCode))!.GetColumnName());
        Assert.Equal("service_name", diagEntity.FindProperty(nameof(DiagnosticService.ServiceName))!.GetColumnName());
        Assert.Equal("category", diagEntity.FindProperty(nameof(DiagnosticService.Category))!.GetColumnName());
        Assert.Equal("result_data_type", diagEntity.FindProperty(nameof(DiagnosticService.ResultDataType))!.GetColumnName());
        Assert.Equal("ref_min_male", diagEntity.FindProperty(nameof(DiagnosticService.RefMinMale))!.GetColumnName());
        Assert.Equal("ref_max_male", diagEntity.FindProperty(nameof(DiagnosticService.RefMaxMale))!.GetColumnName());
        Assert.Equal("ref_min_female", diagEntity.FindProperty(nameof(DiagnosticService.RefMinFemale))!.GetColumnName());
        Assert.Equal("ref_max_female", diagEntity.FindProperty(nameof(DiagnosticService.RefMaxFemale))!.GetColumnName());
        Assert.Equal("numeric(14,2)", diagEntity.FindProperty(nameof(DiagnosticService.DefaultPrice))!.GetColumnType());
        Assert.Equal("boolean", diagEntity.FindProperty(nameof(DiagnosticService.IsActive))!.GetColumnType());
    }
}
