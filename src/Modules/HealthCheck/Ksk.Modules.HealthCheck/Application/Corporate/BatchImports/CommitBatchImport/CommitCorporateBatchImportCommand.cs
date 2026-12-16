using System.Text.Json;
using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Application.Corporate.BatchImports.ValidateBatchImport;
using Ksk.Modules.HealthCheck.Application.Corporate.Dtos;
using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Corporate.BatchImports.CommitBatchImport;

public sealed record CommitCorporateBatchImportCommand(Guid BatchId) : IRequest<Result<BatchImportJobDto>>;

internal sealed class CommitCorporateBatchImportCommandHandler(
    IBatchImportRepository batchImportRepository,
    IPatientRepository patientRepository,
    IExamCaseRepository examCaseRepository,
    ISpecialtyLookup specialtyLookup,
    IDiagnosticOrderGateway diagnosticOrderGateway,
    IAuditLogWriter auditLogWriter,
    ICurrentUser currentUser,
    IClock clock)
    : IRequestHandler<CommitCorporateBatchImportCommand, Result<BatchImportJobDto>>
{
    public async Task<Result<BatchImportJobDto>> Handle(
        CommitCorporateBatchImportCommand request,
        CancellationToken cancellationToken)
    {
        var actorUserId = currentUser.UserId;
        if (!actorUserId.HasValue)
        {
            return Error.Unauthorized("Auth.Unauthorized", "Không xác định được người dùng đang thao tác.");
        }

        var job = await batchImportRepository.GetByIdWithDetailsAsync(request.BatchId, cancellationToken);
        if (job is null)
        {
            return Error.NotFound(
                "BatchImport.NotFound",
                $"Không tìm thấy lô import Excel '{request.BatchId}'.");
        }

        if (job.Status != BatchImportJobStatuses.Validated)
        {
            return Error.Unprocessable(
                "BatchImport.NotValidated",
                $"Chỉ cho phép Commit lô import ở trạng thái VALIDATED (trạng thái hiện tại: '{job.Status}').");
        }

        var contract = job.CorporateContract;
        if (contract.Status is CorporateContractStatuses.Cancelled or CorporateContractStatuses.Completed)
        {
            return Error.Unprocessable(
                "CorporateContract.Closed",
                $"Không thể Commit vào hợp đồng đang ở trạng thái '{contract.Status}'.");
        }

        var validRows = job.Rows
            .Where(r => r.Status == BatchImportRowStatuses.Valid)
            .OrderBy(r => r.RowNumber)
            .ToList();

        if (validRows.Count == 0)
        {
            return Error.Unprocessable(
                "BatchImport.NoValidRowsToCommit",
                "Lô import không có dòng VALID nào để tạo hồ sơ khám đoàn.");
        }

        var now = clock.UtcNow;
        var caseCodes = await examCaseRepository.GenerateNextCaseCodesAsync(now.Year, validRows.Count, cancellationToken);

        // Preload specialty codes for male/female packages so SAN_PK is cleanly filtered for MALE.
        var allSpecialtyIds = contract.DefaultPackageMale.Items
            .Concat(contract.DefaultPackageFemale.Items)
            .Where(i => i.ItemType == ServicePackageItemTypes.ClinicalSpecialty && i.SpecialtyId.HasValue)
            .Select(i => i.SpecialtyId!.Value)
            .Distinct()
            .ToArray();

        var specialtiesMap = await specialtyLookup.GetByIdsAsync(allSpecialtyIds, cancellationToken);
        var defaultHistoryJson = JsonSerializer.Serialize(
            MedicalHistoryPayloadDto.CreateDefault(),
            KskJsonOptions.CamelCase);

        var activeCitizenIds = (await examCaseRepository.GetActiveCitizenIdsInContractAsync(contract.Id, cancellationToken))
            .ToHashSet(StringComparer.Ordinal);

        var importedCount = 0;
        var codeIndex = 0;

        foreach (var row in validRows)
        {
            var payload = JsonSerializer.Deserialize<BatchRowRawPayload>(
                row.RawPayloadJson,
                KskJsonOptions.CamelCase);

            if (payload is null ||
                string.IsNullOrWhiteSpace(payload.CitizenId) ||
                string.IsNullOrWhiteSpace(payload.FullName) ||
                string.IsNullOrWhiteSpace(payload.Gender) ||
                !DateOnly.TryParse(payload.Dob, out var dob))
            {
                row.Status = BatchImportRowStatuses.Invalid;
                job.ValidRows = Math.Max(0, job.ValidRows - 1);
                job.InvalidRows++;
                continue;
            }

            if (activeCitizenIds.Contains(payload.CitizenId))
            {
                row.Status = BatchImportRowStatuses.SkippedDuplicate;
                row.ValidationErrorsJson = JsonSerializer.Serialize(
                    new[] { new BatchRowValidationErrorDto("citizenId", "Nhân sự đã có hồ sơ KSK trong hợp đồng này.") },
                    KskJsonOptions.CamelCase);
                job.ValidRows = Math.Max(0, job.ValidRows - 1);
                job.SkippedRows++;
                continue;
            }

            var patient = await patientRepository.GetByIdentityAsync(
                CitizenIdTypes.Cccd,
                "VN",
                payload.CitizenId,
                cancellationToken);

            if (patient is null)
            {
                patient = new Patient
                {
                    Id = Guid.NewGuid(),
                    CitizenIdType = CitizenIdTypes.Cccd,
                    NationalityCode = "VN",
                    CitizenId = payload.CitizenId,
                    FullName = payload.FullName,
                    DateOfBirth = dob,
                    Gender = payload.Gender,
                    PhoneNumber = TrimOrNull(payload.PhoneNumber),
                    CurrentProvince = TrimOrNull(payload.CurrentProvince),
                    CurrentWard = TrimOrNull(payload.CurrentWard),
                    CurrentStreetAddress = TrimOrNull(payload.CurrentStreetAddress),
                    Occupation = TrimOrNull(payload.Occupation),
                    WorkplaceName = contract.CompanyName,
                    CreatedAt = now,
                    UpdatedAt = now
                };
                patientRepository.Add(patient);
            }
            else
            {
                patient.FullName = payload.FullName;
                patient.DateOfBirth = dob;
                patient.Gender = payload.Gender;
                patient.PhoneNumber = TrimOrNull(payload.PhoneNumber) ?? patient.PhoneNumber;
                patient.CurrentProvince = TrimOrNull(payload.CurrentProvince) ?? patient.CurrentProvince;
                patient.CurrentWard = TrimOrNull(payload.CurrentWard) ?? patient.CurrentWard;
                patient.CurrentStreetAddress = TrimOrNull(payload.CurrentStreetAddress) ?? patient.CurrentStreetAddress;
                patient.Occupation = TrimOrNull(payload.Occupation) ?? patient.Occupation;
                patient.WorkplaceName = contract.CompanyName;
                patient.UpdatedAt = now;
            }

            var pkg = patient.Gender == PatientGenders.Female
                ? contract.DefaultPackageFemale
                : contract.DefaultPackageMale;

            if (await examCaseRepository.HasOpenCaseForPurposeAsync(patient.Id, pkg.PurposeType, cancellationToken))
            {
                row.Status = BatchImportRowStatuses.SkippedDuplicate;
                row.ValidationErrorsJson = JsonSerializer.Serialize(
                    new[] { new BatchRowValidationErrorDto("citizenId", $"Nhân sự đang có hồ sơ KSK chưa hoàn tất cho mục đích '{pkg.PurposeType}'.") },
                    KskJsonOptions.CamelCase);
                job.ValidRows = Math.Max(0, job.ValidRows - 1);
                job.SkippedRows++;
                continue;
            }

            var examCaseId = Guid.NewGuid();
            var examCase = new ExamCase
            {
                Id = examCaseId,
                CaseCode = caseCodes[codeIndex++],
                PatientId = patient.Id,
                PatientSnapshotJson = JsonSerializer.Serialize(PatientSnapshotDto.FromPatient(patient), KskJsonOptions.CamelCase),
                GuardianSnapshotJson = null,
                PortraitImageUrl = patient.LatestPortraitUrl,
                TemplateVersionId = pkg.TemplateVersionId,
                ServicePackageId = pkg.Id,
                CorporateContractId = contract.Id,
                ExamMode = ExamModes.CorporateBatch,
                PurposeType = pkg.PurposeType,
                RequiresVitals = true,
                SubjectCategory = "Nhân viên khám định kỳ theo đoàn",
                PaymentSource = $"Doanh nghiệp chi trả ({contract.ContractCode})",
                ExamReason = $"Khám sức khỏe theo hợp đồng đoàn {contract.ContractCode} — {contract.CompanyName}",
                MedicalHistoryJson = defaultHistoryJson,
                HistoryDeclaredAt = null,
                ConsentAccepted = true,
                PackagePriceSnapshot = pkg.BasePrice,
                BillingStatus = CaseBillingStatuses.ContractDebt,
                Status = ExamCaseStatuses.Registered,
                RegisteredBy = actorUserId.Value,
                RegisteredAt = now,
                RowVersion = 1,
                Patient = patient,
                TemplateVersion = pkg.TemplateVersion,
                ServicePackage = pkg,
                CorporateContract = contract
            };

            var stations = new List<StationExecution>();
            var diagItems = new List<CreateInitialOrderItemRequest>();

            foreach (var item in pkg.Items)
            {
                if (item.ApplicableGender != ApplicableGenders.All &&
                    item.ApplicableGender != patient.Gender)
                {
                    continue;
                }

                if (item.ItemType == ServicePackageItemTypes.ClinicalSpecialty && item.SpecialtyId.HasValue)
                {
                    if (specialtiesMap.TryGetValue(item.SpecialtyId.Value, out var spec) &&
                        spec.Code == "SAN_PK" &&
                        patient.Gender == PatientGenders.Male)
                    {
                        continue;
                    }

                    stations.Add(new StationExecution
                    {
                        Id = Guid.NewGuid(),
                        ExamCaseId = examCaseId,
                        SpecialtyId = item.SpecialtyId.Value,
                        OrderSource = StationOrderSources.PackageMandatory,
                        PriceSnapshot = 0m,
                        IsRequired = item.IsRequired,
                        AllowExemption = item.AllowExemption,
                        Status = StationStatuses.Pending,
                        OrderedBy = actorUserId.Value,
                        OrderedAt = now,
                        UpdatedAt = now,
                        RowVersion = 1
                    });
                }
                else if (item.ItemType == ServicePackageItemTypes.DiagnosticService && item.DiagnosticServiceId.HasValue)
                {
                    diagItems.Add(new CreateInitialOrderItemRequest(
                        item.DiagnosticServiceId.Value,
                        StationOrderSources.PackageMandatory,
                        item.IsRequired,
                        0m));
                }
            }

            if (diagItems.Count > 0)
            {
                var orderResult = await diagnosticOrderGateway.CreateInitialOrdersAsync(
                    new CreateInitialDiagnosticOrdersRequest(
                        examCaseId,
                        patient.Gender,
                        actorUserId.Value,
                        diagItems),
                    cancellationToken);

                if (orderResult.IsFailure)
                {
                    return orderResult.Error;
                }
            }

            examCaseRepository.Add(examCase);
            examCaseRepository.AddStations(stations);

            row.Status = BatchImportRowStatuses.Imported;
            row.CreatedExamCaseId = examCaseId;
            activeCitizenIds.Add(payload.CitizenId);
            importedCount++;
        }

        job.ImportedRows = importedCount;
        job.Status = importedCount == job.TotalRows
            ? BatchImportJobStatuses.Completed
            : BatchImportJobStatuses.PartiallyImported;

        await batchImportRepository.SaveChangesAsync(cancellationToken);

        await auditLogWriter.WriteAsync(
            new AuditLogEntry(
                Action: "COMMIT_CORPORATE_BATCH_IMPORT",
                EntitySchema: "ksk",
                EntityName: "batch_import_jobs",
                EntityId: job.Id,
                Reason: $"Commit lô import Excel '{job.FileName}' cho hợp đồng {contract.ContractCode}: tạo {importedCount} hồ sơ",
                BeforeSnapshot: JsonSerializer.Serialize(new { Status = BatchImportJobStatuses.Validated }, KskJsonOptions.CamelCase),
                AfterSnapshot: JsonSerializer.Serialize(new
                {
                    job.Status,
                    job.TotalRows,
                    job.ValidRows,
                    job.InvalidRows,
                    job.SkippedRows,
                    job.ImportedRows
                }, KskJsonOptions.CamelCase)),
            cancellationToken);

        return CorporateMapper.ToDto(job);
    }

    private static string? TrimOrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
