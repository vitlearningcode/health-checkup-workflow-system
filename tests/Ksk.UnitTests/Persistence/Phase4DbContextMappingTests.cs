using Ksk.Modules.Billing;
using Ksk.Modules.Diagnostics;
using Ksk.Modules.HealthCheck;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Ksk.Modules.HealthCheck.Infrastructure.Persistence;
using Ksk.Modules.Iam;
using Microsoft.EntityFrameworkCore;

namespace Ksk.UnitTests.Persistence;

public sealed class Phase4DbContextMappingTests
{
    private const string DummyConn = "Host=localhost;Database=health_check_db;Username=postgres;Password=test";

    [Fact]
    public void HealthCheckDbContext_ShouldMapConclusionVersions_WithExactColumnsIndexes_AndZeroCrossSchemaFks()
    {
        var options = new DbContextOptionsBuilder<HealthCheckDbContext>()
            .UseNpgsql(DummyConn)
            .Options;

        using var dbContext = new HealthCheckDbContext(options);

        var entity = dbContext.Model.FindEntityType(typeof(ConclusionVersion));
        Assert.NotNull(entity);
        Assert.Equal("conclusion_versions", entity!.GetTableName());
        Assert.Equal("ksk", entity.GetSchema());

        Assert.Equal("id", entity.FindProperty(nameof(ConclusionVersion.Id))!.GetColumnName());
        Assert.Equal("exam_case_id", entity.FindProperty(nameof(ConclusionVersion.ExamCaseId))!.GetColumnName());
        Assert.Equal("version_no", entity.FindProperty(nameof(ConclusionVersion.VersionNo))!.GetColumnName());
        Assert.Equal("smallint", entity.FindProperty(nameof(ConclusionVersion.VersionNo))!.GetColumnType());
        Assert.Equal("is_current", entity.FindProperty(nameof(ConclusionVersion.IsCurrent))!.GetColumnName());
        Assert.Equal("supersedes_id", entity.FindProperty(nameof(ConclusionVersion.SupersedesId))!.GetColumnName());
        Assert.Equal("suggested_classification", entity.FindProperty(nameof(ConclusionVersion.SuggestedClassification))!.GetColumnName());
        Assert.Equal("final_classification", entity.FindProperty(nameof(ConclusionVersion.FinalClassification))!.GetColumnName());
        Assert.Equal("override_reason", entity.FindProperty(nameof(ConclusionVersion.OverrideReason))!.GetColumnName());
        Assert.Equal("current_diseases_summary", entity.FindProperty(nameof(ConclusionVersion.CurrentDiseasesSummary))!.GetColumnName());
        Assert.Equal("recommendations", entity.FindProperty(nameof(ConclusionVersion.Recommendations))!.GetColumnName());
        Assert.Equal("jsonb", entity.FindProperty(nameof(ConclusionVersion.StructuredConclusionJson))!.GetColumnType());
        Assert.Equal("amendment_reason", entity.FindProperty(nameof(ConclusionVersion.AmendmentReason))!.GetColumnName());
        Assert.Equal("jsonb", entity.FindProperty(nameof(ConclusionVersion.RuleEvaluationSnapshotJson))!.GetColumnType());
        Assert.Equal("concluded_by", entity.FindProperty(nameof(ConclusionVersion.ConcludedBy))!.GetColumnName());
        Assert.Equal("approved_by", entity.FindProperty(nameof(ConclusionVersion.ApprovedBy))!.GetColumnName());
        Assert.Equal("concluded_at", entity.FindProperty(nameof(ConclusionVersion.ConcludedAt))!.GetColumnName());

        Assert.Contains(entity.GetIndexes(), ix => ix.GetDatabaseName() == "uq_conclusion_ver" && ix.IsUnique);
        Assert.Contains(entity.GetIndexes(), ix => ix.GetDatabaseName() == "uq_conclusion_case_id" && ix.IsUnique);
        Assert.Contains(entity.GetIndexes(), ix => ix.GetDatabaseName() == "conclusion_versions_supersedes_id_key" && ix.IsUnique);
        Assert.Contains(entity.GetIndexes(), ix =>
            ix.GetDatabaseName() == "uq_conclusion_single_current" &&
            ix.IsUnique &&
            ix.GetFilter() == "is_current = TRUE");

        // Zero cross-schema FKs to iam/billing/diagnostics
        Assert.All(entity.GetForeignKeys(), fk =>
            Assert.Equal("ksk", fk.PrincipalEntityType.GetSchema()));

        // Verify EF Core ChangeTracker handles tracking v1 (SupersedesId = null) + v2 (SupersedesId = v1.Id) cleanly
        var caseId = Guid.NewGuid();
        var v1 = new ConclusionVersion
        {
            Id = Guid.NewGuid(),
            ExamCaseId = caseId,
            VersionNo = 1,
            IsCurrent = false,
            SupersedesId = null,
            RuleEvaluationSnapshotJson = "{}",
            ConcludedBy = Guid.NewGuid()
        };
        var v2 = new ConclusionVersion
        {
            Id = Guid.NewGuid(),
            ExamCaseId = caseId,
            VersionNo = 2,
            IsCurrent = true,
            SupersedesId = v1.Id,
            AmendmentReason = "Đính chính kiểm tra mapping EF Core",
            RuleEvaluationSnapshotJson = "{}",
            ConcludedBy = Guid.NewGuid()
        };

        dbContext.ConclusionVersions.Add(v1);
        dbContext.ConclusionVersions.Add(v2);
        dbContext.ChangeTracker.DetectChanges();
    }

    [Fact]
    public void ModularMonolith_ShouldNotReferenceOtherModuleImplementationAssemblies()
    {
        var moduleAssemblies = new[]
        {
            typeof(HealthCheckModuleExtensions).Assembly,
            typeof(BillingModuleExtensions).Assembly,
            typeof(DiagnosticsModuleExtensions).Assembly,
            typeof(IamModuleExtensions).Assembly
        };

        var moduleNames = moduleAssemblies
            .Select(a => a.GetName().Name!)
            .ToHashSet(StringComparer.Ordinal);

        foreach (var assembly in moduleAssemblies)
        {
            var ownName = assembly.GetName().Name!;
            var forbiddenRefs = assembly.GetReferencedAssemblies()
                .Select(r => r.Name!)
                .Where(refName => refName != ownName && moduleNames.Contains(refName))
                .ToList();

            Assert.Empty(forbiddenRefs);
        }
    }
}
