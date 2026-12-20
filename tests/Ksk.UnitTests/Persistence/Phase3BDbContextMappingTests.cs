using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Ksk.Modules.HealthCheck.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Ksk.UnitTests.Persistence;

public sealed class Phase3BDbContextMappingTests
{
    private const string DummyConn = "Host=localhost;Database=health_check_db;Username=postgres;Password=test";

    [Fact]
    public void HealthCheckDbContext_ShouldMapVitalSigns_WithComputedBmi_ConcurrencyToken_AndZeroCrossSchemaFks()
    {
        var options = new DbContextOptionsBuilder<HealthCheckDbContext>()
            .UseNpgsql(DummyConn)
            .Options;

        using var dbContext = new HealthCheckDbContext(options);

        var vitalEntity = dbContext.Model.FindEntityType(typeof(VitalSign));
        Assert.NotNull(vitalEntity);
        Assert.Equal("vital_signs", vitalEntity!.GetTableName());
        Assert.Equal("ksk", vitalEntity.GetSchema());

        var bmiProp = vitalEntity.FindProperty(nameof(VitalSign.Bmi))!;
        Assert.Equal("bmi", bmiProp.GetColumnName());
        Assert.Equal("numeric(6,1)", bmiProp.GetColumnType());
        Assert.True(bmiProp.GetIsStored());
        Assert.Equal(ValueGenerated.OnAddOrUpdate, bmiProp.ValueGenerated);
        Assert.Equal(PropertySaveBehavior.Ignore, bmiProp.GetBeforeSaveBehavior());
        Assert.Equal(PropertySaveBehavior.Ignore, bmiProp.GetAfterSaveBehavior());

        var rowVersionProp = vitalEntity.FindProperty(nameof(VitalSign.RowVersion))!;
        Assert.Equal("row_version", rowVersionProp.GetColumnName());
        Assert.True(rowVersionProp.IsConcurrencyToken);

        Assert.Equal("jsonb", vitalEntity.FindProperty(nameof(VitalSign.ExtraMetricsJson))!.GetColumnType());
        Assert.Equal("recorded_by", vitalEntity.FindProperty(nameof(VitalSign.RecordedBy))!.GetColumnName());
        Assert.Contains(
            vitalEntity.GetIndexes(),
            ix => ix.GetDatabaseName() == "vital_signs_exam_case_id_key" && ix.IsUnique);

        // Zero cross-schema FKs to iam/billing/diagnostics
        Assert.All(vitalEntity.GetForeignKeys(), fk =>
            Assert.Equal("ksk", fk.PrincipalEntityType.GetSchema()));
    }

    [Fact]
    public void HealthCheckDbContext_ShouldMapClinicalObservations_WithUniqueIndex_AndZeroCrossSchemaFks()
    {
        var options = new DbContextOptionsBuilder<HealthCheckDbContext>()
            .UseNpgsql(DummyConn)
            .Options;

        using var dbContext = new HealthCheckDbContext(options);

        var obsEntity = dbContext.Model.FindEntityType(typeof(ClinicalObservation));
        Assert.NotNull(obsEntity);
        Assert.Equal("clinical_observations", obsEntity!.GetTableName());
        Assert.Equal("ksk", obsEntity.GetSchema());

        Assert.Equal("numeric(12,4)", obsEntity.FindProperty(nameof(ClinicalObservation.ValueNumeric))!.GetColumnType());
        Assert.Equal("text", obsEntity.FindProperty(nameof(ClinicalObservation.ValueText))!.GetColumnType());
        Assert.Equal("boolean", obsEntity.FindProperty(nameof(ClinicalObservation.ValueBool))!.GetColumnType());
        Assert.Equal("varchar(64)", obsEntity.FindProperty(nameof(ClinicalObservation.ValueCode))!.GetColumnType());
        Assert.Equal("varchar(20)", obsEntity.FindProperty(nameof(ClinicalObservation.AbnormalFlag))!.GetColumnType());

        Assert.Contains(
            obsEntity.GetIndexes(),
            ix => ix.GetDatabaseName() == "uq_obs_station_param" && ix.IsUnique);

        Assert.All(obsEntity.GetForeignKeys(), fk =>
        {
            var targetSchema = fk.PrincipalEntityType.GetSchema();
            Assert.True(targetSchema is "ksk" or "catalog", $"Unexpected FK target schema: {targetSchema}");
        });
    }
}
