using System.Text.Json;
using Dapper;
using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Application.Ksk.Conclusions.Dtos;
using Ksk.Modules.HealthCheck.Application.Ksk.Conclusions.PatientHistory;
using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.Modules.Iam.Contracts;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace Ksk.Modules.HealthCheck.Infrastructure.Persistence.Queries;

/// <summary>
/// Dapper read-model querying strictly <c>ksk.*</c> and <c>catalog.service_packages</c> tables.
/// Resolves diagnostics via <see cref="IDiagnosticOrderGateway"/> and practitioners via <see cref="IPractitionerLookup"/>.
/// </summary>
internal sealed class DapperPatientHistoryReadQueries(
    IConfiguration configuration,
    IDiagnosticOrderGateway diagnosticOrderGateway,
    IPractitionerLookup practitionerLookup) : IPatientHistoryReadQueries
{
    public async Task<IReadOnlyList<PatientExamHistoryItemDto>> GetPatientExamHistoryAsync(
        Guid patientId,
        CancellationToken cancellationToken = default)
    {
        var connectionString = configuration.GetConnectionString("HealthCheckDb")
            ?? throw new InvalidOperationException("Connection string 'HealthCheckDb' is not configured.");

        await using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync(cancellationToken);

        const string casesSql = """
            SELECT
                ec.id AS ExamCaseId,
                ec.case_code AS CaseCode,
                ec.registered_at AS RegisteredAt,
                ec.concluded_at AS ConcludedAt,
                ec.valid_until_date AS ValidUntilDate,
                ec.exam_mode AS ExamMode,
                ec.purpose_type AS PurposeType,
                ec.status AS Status,
                ec.patient_snapshot_json::text AS PatientSnapshotJson,
                sp.package_name AS ServicePackageName,
                cc.contract_code AS CorporateContractCode,
                vs.bmi AS Bmi,
                vs.systolic_bp AS SystolicBp,
                vs.diastolic_bp AS DiastolicBp
            FROM ksk.exam_cases ec
            LEFT JOIN catalog.service_packages sp ON sp.id = ec.service_package_id
            LEFT JOIN ksk.corporate_contracts cc ON cc.id = ec.corporate_contract_id
            LEFT JOIN ksk.vital_signs vs ON vs.exam_case_id = ec.id
            WHERE ec.patient_id = @PatientId
            ORDER BY ec.registered_at DESC;
            """;

        var caseRows = (await conn.QueryAsync<PatientHistoryCaseRow>(
            new CommandDefinition(casesSql, new { PatientId = patientId }, cancellationToken: cancellationToken)))
            .ToList();

        if (caseRows.Count == 0)
        {
            return [];
        }

        var caseIds = caseRows.Select(c => c.ExamCaseId).ToArray();

        const string versionsSql = """
            SELECT
                id AS Id,
                exam_case_id AS ExamCaseId,
                version_no AS VersionNo,
                is_current AS IsCurrent,
                supersedes_id AS SupersedesId,
                suggested_classification AS SuggestedClassification,
                final_classification AS FinalClassification,
                override_reason AS OverrideReason,
                current_diseases_summary AS CurrentDiseasesSummary,
                recommendations AS Recommendations,
                amendment_reason AS AmendmentReason,
                concluded_by AS ConcludedBy,
                concluded_at AS ConcludedAt
            FROM ksk.conclusion_versions
            WHERE exam_case_id = ANY(@CaseIds)
            ORDER BY version_no DESC;
            """;

        const string abnormalStationsSql = """
            SELECT
                se.exam_case_id AS ExamCaseId,
                se.specialty_conclusion AS SpecialtyConclusion,
                se.specialty_classification AS SpecialtyClassification
            FROM ksk.station_executions se
            WHERE se.exam_case_id = ANY(@CaseIds)
              AND se.status = 'COMPLETED'
              AND (se.has_abnormal_finding = TRUE OR (se.specialty_classification IS NOT NULL AND se.specialty_classification >= 3));
            """;

        var versionRows = (await conn.QueryAsync<PatientHistoryVersionRow>(
            new CommandDefinition(versionsSql, new { CaseIds = caseIds }, cancellationToken: cancellationToken)))
            .ToList();

        var abnormalStationRows = (await conn.QueryAsync<AbnormalStationRow>(
            new CommandDefinition(abnormalStationsSql, new { CaseIds = caseIds }, cancellationToken: cancellationToken)))
            .ToList();

        var ordersByCase = await diagnosticOrderGateway.GetByExamCaseIdsAsync(caseIds, cancellationToken);
        var practitionerIds = versionRows.Select(v => v.ConcludedBy).Distinct().ToArray();
        var practitioners = await practitionerLookup.GetByIdsAsync(practitionerIds, cancellationToken);

        var versionsByCase = versionRows
            .GroupBy(v => v.ExamCaseId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var stationsByCase = abnormalStationRows
            .GroupBy(s => s.ExamCaseId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var result = new List<PatientExamHistoryItemDto>(caseRows.Count);
        foreach (var row in caseRows)
        {
            PatientSnapshotDto? snapshot = null;
            if (!string.IsNullOrWhiteSpace(row.PatientSnapshotJson))
            {
                try
                {
                    snapshot = JsonSerializer.Deserialize<PatientSnapshotDto>(row.PatientSnapshotJson, KskJsonOptions.CamelCase);
                }
                catch (JsonException)
                {
                    snapshot = null;
                }
            }

            var addressParts = new[]
            {
                snapshot?.CurrentStreetAddress,
                snapshot?.CurrentWard,
                snapshot?.CurrentProvince
            }.Where(s => !string.IsNullOrWhiteSpace(s));
            var historicalAddress = string.Join(", ", addressParts);

            var caseVersions = versionsByCase.TryGetValue(row.ExamCaseId, out var vList) ? vList : [];
            var versionDtos = caseVersions
                .Select(v =>
                {
                    practitioners.TryGetValue(v.ConcludedBy, out var doc);
                    return new PatientHistoryConclusionSummaryDto(
                        v.Id,
                        v.VersionNo,
                        v.IsCurrent,
                        v.SupersedesId,
                        v.SuggestedClassification,
                        v.FinalClassification,
                        v.OverrideReason,
                        v.CurrentDiseasesSummary,
                        v.Recommendations,
                        v.AmendmentReason,
                        v.ConcludedBy,
                        doc?.FullName,
                        v.ConcludedAt);
                })
                .ToList();

            var currentVersion = versionDtos.FirstOrDefault(v => v.IsCurrent) ?? versionDtos.FirstOrDefault();

            var abnormals = new List<string>();
            if (stationsByCase.TryGetValue(row.ExamCaseId, out var stList))
            {
                foreach (var st in stList)
                {
                    if (!string.IsNullOrWhiteSpace(st.SpecialtyConclusion))
                    {
                        abnormals.Add(st.SpecialtyConclusion.Trim());
                    }
                    else if (st.SpecialtyClassification.HasValue)
                    {
                        abnormals.Add($"Chuyên khoa Loại {st.SpecialtyClassification.Value}");
                    }
                }
            }

            if (ordersByCase.TryGetValue(row.ExamCaseId, out var orderList))
            {
                foreach (var order in orderList.Where(o => o.Status == "RESULTED" && o.AbnormalFlag != "NORMAL"))
                {
                    abnormals.Add($"{order.ServiceNameSnapshot} ({order.AbnormalFlag})");
                }
            }

            result.Add(new PatientExamHistoryItemDto(
                row.ExamCaseId,
                row.CaseCode,
                row.RegisteredAt,
                row.ConcludedAt,
                row.ValidUntilDate.HasValue ? DateOnly.FromDateTime(row.ValidUntilDate.Value) : null,
                row.ExamMode,
                row.PurposeType,
                row.Status,
                row.ServicePackageName,
                row.CorporateContractCode,
                snapshot?.WorkplaceName,
                string.IsNullOrWhiteSpace(historicalAddress) ? null : historicalAddress,
                row.Bmi,
                row.SystolicBp,
                row.DiastolicBp,
                currentVersion?.FinalClassification,
                versionDtos.Count,
                abnormals.Distinct(StringComparer.Ordinal).ToList(),
                versionDtos));
        }

        return result;
    }

    private sealed class PatientHistoryCaseRow
    {
        public Guid ExamCaseId { get; init; }
        public string CaseCode { get; init; } = string.Empty;
        public DateTimeOffset RegisteredAt { get; init; }
        public DateTimeOffset? ConcludedAt { get; init; }
        public DateTime? ValidUntilDate { get; init; }
        public string ExamMode { get; init; } = string.Empty;
        public string PurposeType { get; init; } = string.Empty;
        public string Status { get; init; } = string.Empty;
        public string? PatientSnapshotJson { get; init; }
        public string? ServicePackageName { get; init; }
        public string? CorporateContractCode { get; init; }
        public decimal? Bmi { get; init; }
        public short? SystolicBp { get; init; }
        public short? DiastolicBp { get; init; }
    }

    private sealed class PatientHistoryVersionRow
    {
        public Guid Id { get; init; }
        public Guid ExamCaseId { get; init; }
        public short VersionNo { get; init; }
        public bool IsCurrent { get; init; }
        public Guid? SupersedesId { get; init; }
        public short? SuggestedClassification { get; init; }
        public short? FinalClassification { get; init; }
        public string? OverrideReason { get; init; }
        public string? CurrentDiseasesSummary { get; init; }
        public string? Recommendations { get; init; }
        public string? AmendmentReason { get; init; }
        public Guid ConcludedBy { get; init; }
        public DateTimeOffset ConcludedAt { get; init; }
    }

    private sealed class AbnormalStationRow
    {
        public Guid ExamCaseId { get; init; }
        public string? SpecialtyConclusion { get; init; }
        public short? SpecialtyClassification { get; init; }
    }
}
