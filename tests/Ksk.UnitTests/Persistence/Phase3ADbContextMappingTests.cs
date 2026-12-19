using Ksk.Modules.Billing.Domain.Entities;
using Ksk.Modules.Billing.Infrastructure.Persistence;
using Ksk.Modules.Diagnostics.Domain.Entities;
using Ksk.Modules.Diagnostics.Infrastructure.Persistence;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Ksk.Modules.HealthCheck.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ksk.UnitTests.Persistence;

public sealed class Phase3ADbContextMappingTests
{
    private const string DummyConn = "Host=localhost;Database=health_check_db;Username=postgres;Password=test";

    [Fact]
    public void BillingDbContext_ShouldMapPaymentRecords_WithZeroForeignKeys_AndPartialUniqueIndex()
    {
        var options = new DbContextOptionsBuilder<BillingDbContext>()
            .UseNpgsql(DummyConn)
            .Options;

        using var dbContext = new BillingDbContext(options);

        var paymentEntity = dbContext.Model.FindEntityType(typeof(PaymentRecord));
        Assert.NotNull(paymentEntity);
        Assert.Equal("billing", paymentEntity!.GetSchema());
        Assert.Equal("payment_records", paymentEntity.GetTableName());
        Assert.Empty(paymentEntity.GetForeignKeys());

        Assert.Equal("exam_case_id", paymentEntity.FindProperty(nameof(PaymentRecord.ExamCaseId))!.GetColumnName());
        Assert.Equal("receipt_code", paymentEntity.FindProperty(nameof(PaymentRecord.ReceiptCode))!.GetColumnName());
        Assert.Equal("payment_method", paymentEntity.FindProperty(nameof(PaymentRecord.PaymentMethod))!.GetColumnName());
        Assert.Equal("numeric(14,2)", paymentEntity.FindProperty(nameof(PaymentRecord.Amount))!.GetColumnType());
        Assert.Equal("confirmed_by", paymentEntity.FindProperty(nameof(PaymentRecord.ConfirmedBy))!.GetColumnName());
        Assert.Contains(
            paymentEntity.GetIndexes(),
            ix => ix.GetDatabaseName() == "uq_billing_single_confirmed_case" && ix.IsUnique && ix.GetFilter() == "status = 'CONFIRMED'");
    }

    [Fact]
    public void DiagnosticsDbContext_ShouldMapDiagnosticOrders_WithRowVersion_Jsonb_AndZeroCrossSchemaFks()
    {
        var options = new DbContextOptionsBuilder<DiagnosticsDbContext>()
            .UseNpgsql(DummyConn)
            .Options;

        using var dbContext = new DiagnosticsDbContext(options);

        var orderEntity = dbContext.Model.FindEntityType(typeof(DiagnosticOrder));
        Assert.NotNull(orderEntity);
        Assert.Equal("diagnostics", orderEntity!.GetSchema());
        Assert.Equal("diagnostic_orders", orderEntity.GetTableName());
        Assert.All(orderEntity.GetForeignKeys(), fk => Assert.Equal("diagnostics", fk.PrincipalEntityType.GetSchema()));

        Assert.Equal("jsonb", orderEntity.FindProperty(nameof(DiagnosticOrder.ResultDetailsJson))!.GetColumnType());
        var rowVersionProp = orderEntity.FindProperty(nameof(DiagnosticOrder.RowVersion))!;
        Assert.Equal("row_version", rowVersionProp.GetColumnName());
        Assert.True(rowVersionProp.IsConcurrencyToken);
        Assert.Contains(
            orderEntity.GetIndexes(),
            ix => ix.GetDatabaseName() == "uq_diag_order_pending" && ix.IsUnique && ix.GetFilter() == "status = 'ORDERED'");
    }

    [Fact]
    public void HealthCheckDbContext_ShouldMapPhase3AKskTables_WithZeroCrossSchemaFks()
    {
        var options = new DbContextOptionsBuilder<HealthCheckDbContext>()
            .UseNpgsql(DummyConn)
            .Options;

        using var dbContext = new HealthCheckDbContext(options);

        var patientEntity = dbContext.Model.FindEntityType(typeof(Patient))!;
        var contractEntity = dbContext.Model.FindEntityType(typeof(CorporateContract))!;
        var batchJobEntity = dbContext.Model.FindEntityType(typeof(BatchImportJob))!;
        var batchRowEntity = dbContext.Model.FindEntityType(typeof(BatchImportRow))!;
        var examCaseEntity = dbContext.Model.FindEntityType(typeof(ExamCase))!;
        var stationEntity = dbContext.Model.FindEntityType(typeof(StationExecution))!;

        Assert.Equal(("ksk", "patients"), (patientEntity.GetSchema(), patientEntity.GetTableName()));
        Assert.Equal(("ksk", "corporate_contracts"), (contractEntity.GetSchema(), contractEntity.GetTableName()));
        Assert.Equal(("ksk", "batch_import_jobs"), (batchJobEntity.GetSchema(), batchJobEntity.GetTableName()));
        Assert.Equal(("ksk", "batch_import_rows"), (batchRowEntity.GetSchema(), batchRowEntity.GetTableName()));
        Assert.Equal(("ksk", "exam_cases"), (examCaseEntity.GetSchema(), examCaseEntity.GetTableName()));
        Assert.Equal(("ksk", "station_executions"), (stationEntity.GetSchema(), stationEntity.GetTableName()));

        // Ensure NO cross-schema navigations/FKs to iam, billing, or diagnostics
        var allKskEntities = new[] { patientEntity, contractEntity, batchJobEntity, batchRowEntity, examCaseEntity, stationEntity };
        foreach (var entity in allKskEntities)
        {
            Assert.All(entity.GetForeignKeys(), fk =>
            {
                var targetSchema = fk.PrincipalEntityType.GetSchema();
                Assert.True(targetSchema is "ksk" or "catalog", $"Unexpected FK target schema: {targetSchema}");
            });
        }

        Assert.Equal("jsonb", examCaseEntity.FindProperty(nameof(ExamCase.PatientSnapshotJson))!.GetColumnType());
        Assert.Equal("jsonb", examCaseEntity.FindProperty(nameof(ExamCase.MedicalHistoryJson))!.GetColumnType());
        Assert.True(examCaseEntity.FindProperty(nameof(ExamCase.RowVersion))!.IsConcurrencyToken);
        Assert.True(contractEntity.FindProperty(nameof(CorporateContract.RowVersion))!.IsConcurrencyToken);
        Assert.True(stationEntity.FindProperty(nameof(StationExecution.RowVersion))!.IsConcurrencyToken);

        Assert.Contains(
            batchJobEntity.GetIndexes(),
            ix => ix.GetDatabaseName() == "uq_batch_file_idempotency" && ix.IsUnique);

        // Ensure HealthCheckDbContext does NOT map billing or diagnostics tables
        Assert.Null(dbContext.Model.FindEntityType(typeof(PaymentRecord)));
        Assert.Null(dbContext.Model.FindEntityType(typeof(DiagnosticOrder)));
    }
}
