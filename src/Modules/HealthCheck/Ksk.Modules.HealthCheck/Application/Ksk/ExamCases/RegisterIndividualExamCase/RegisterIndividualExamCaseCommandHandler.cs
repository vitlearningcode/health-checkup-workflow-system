using System.Text.Json;
using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.Modules.HealthCheck.Domain.Catalog.Repositories;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Ksk.ExamCases.RegisterIndividualExamCase;

internal sealed class RegisterIndividualExamCaseCommandHandler(
    IPatientRepository patientRepository,
    IExamCaseRepository examCaseRepository,
    IServicePackageRepository packageRepository,
    IExamTemplateRepository templateRepository,
    ISpecialtyLookup specialtyLookup,
    IDiagnosticServiceLookup diagnosticServiceLookup,
    IDiagnosticOrderGateway diagnosticOrderGateway,
    IAuditLogWriter auditLogWriter,
    ICurrentUser currentUser,
    IClock clock)
    : IRequestHandler<RegisterIndividualExamCaseCommand, Result<ExamCaseDetailDto>>
{
    private const string DefaultAdultFormCode = "TT25_PL24_MAU03_ADULT";

    public async Task<Result<ExamCaseDetailDto>> Handle(
        RegisterIndividualExamCaseCommand request,
        CancellationToken cancellationToken)
    {
        var actorUserId = currentUser.UserId;
        if (!actorUserId.HasValue)
        {
            return Error.Unauthorized("Auth.Unauthorized", "Không xác định được người dùng đang thao tác.");
        }

        var patient = await patientRepository.GetByIdAsync(request.PatientId, cancellationToken);
        if (patient is null)
        {
            return Error.NotFound("Patient.NotFound", $"Không tìm thấy hồ sơ bệnh nhân '{request.PatientId}'.");
        }

        var purposeType = request.PurposeType.Trim().ToUpperInvariant();
        if (await examCaseRepository.HasOpenCaseForPurposeAsync(patient.Id, purposeType, cancellationToken))
        {
            return Error.Conflict(
                "ExamCase.OpenCaseExists",
                $"Người khám '{patient.FullName}' hiện đang có hồ sơ KSK chưa hoàn tất cho mục đích '{purposeType}'.");
        }

        ServicePackage? package = null;
        ExamTemplateVersion? template;

        if (purposeType == ExamPurposeTypes.OnDemand)
        {
            template = await templateRepository.GetActiveByFormCodeAsync(DefaultAdultFormCode, cancellationToken);
            if (template is null)
            {
                return Error.Unprocessable(
                    "ExamCase.NoActiveTemplate",
                    $"Chưa có biểu mẫu '{DefaultAdultFormCode}' đang ở trạng thái ACTIVE.");
            }
        }
        else
        {
            package = await packageRepository.GetByIdWithDetailsAsync(request.ServicePackageId!.Value, cancellationToken);
            if (package is null)
            {
                return Error.NotFound(
                    "Catalog.PackageNotFound",
                    $"Không tìm thấy gói khám '{request.ServicePackageId}'.");
            }

            if (!package.IsActive)
            {
                return Error.Unprocessable(
                    "Catalog.PackageInactive",
                    $"Gói khám '{package.PackageName}' đang ngừng hoạt động.");
            }

            if (package.PurposeType != purposeType)
            {
                return Error.Unprocessable(
                    "ExamCase.PackagePurposeMismatch",
                    $"Gói khám '{package.PackageName}' ({package.PurposeType}) không khớp với mục đích khám '{purposeType}'.");
            }

            if (package.ApplicableGender != ApplicableGenders.All &&
                package.ApplicableGender != patient.Gender)
            {
                return Error.Unprocessable(
                    "ExamCase.PackageGenderMismatch",
                    $"Gói khám '{package.PackageName}' chỉ áp dụng cho giới tính '{package.ApplicableGender}'.");
            }

            template = package.TemplateVersion;
            if (template.Status != TemplateStatuses.Active)
            {
                return Error.Unprocessable(
                    "ExamCase.TemplateNotActive",
                    $"Biểu mẫu '{template.FormCode}' v{template.VersionNo} gắn với gói khám hiện không ở trạng thái ACTIVE.");
            }
        }

        var now = clock.UtcNow;
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var age = patient.CalculateAge(today);

        if (age < template.MinAgeYears)
        {
            return Error.Unprocessable(
                "ExamCase.PatientUnderAge",
                $"Người khám ({age} tuổi) chưa đủ {template.MinAgeYears} tuổi theo biểu mẫu '{template.FormCode}'.");
        }

        if (template.MaxAgeYears.HasValue && age > template.MaxAgeYears.Value)
        {
            return Error.Unprocessable(
                "ExamCase.PatientOverAge",
                $"Người khám ({age} tuổi) vượt quá giới hạn {template.MaxAgeYears.Value} tuổi của biểu mẫu '{template.FormCode}'.");
        }

        // Collect package items filtered by patient gender (auto-exclude SAN_PK for MALE, etc.)
        var packageSpecialtyIds = new HashSet<Guid>();
        var packageDiagIds = new HashSet<Guid>();
        var stationSpecs = new List<(Guid SpecialtyId, string OrderSource, decimal Price, bool IsRequired, bool AllowExemption)>();
        var diagItems = new List<CreateInitialOrderItemRequest>();

        if (package is not null)
        {
            var pkgSpecLookupIds = package.Items
                .Where(i => i.ItemType == ServicePackageItemTypes.ClinicalSpecialty && i.SpecialtyId.HasValue)
                .Select(i => i.SpecialtyId!.Value)
                .Distinct()
                .ToArray();

            var pkgSpecialties = await specialtyLookup.GetByIdsAsync(pkgSpecLookupIds, cancellationToken);

            foreach (var item in package.Items)
            {
                if (item.ApplicableGender != ApplicableGenders.All &&
                    item.ApplicableGender != patient.Gender)
                {
                    continue;
                }

                if (item.ItemType == ServicePackageItemTypes.ClinicalSpecialty && item.SpecialtyId.HasValue)
                {
                    if (pkgSpecialties.TryGetValue(item.SpecialtyId.Value, out var pkgSpec) &&
                        pkgSpec.Code == "SAN_PK" &&
                        patient.Gender == PatientGenders.Male)
                    {
                        continue;
                    }

                    packageSpecialtyIds.Add(item.SpecialtyId.Value);
                    stationSpecs.Add((
                        item.SpecialtyId.Value,
                        StationOrderSources.PackageMandatory,
                        0m,
                        item.IsRequired,
                        item.AllowExemption));
                }
                else if (item.ItemType == ServicePackageItemTypes.DiagnosticService && item.DiagnosticServiceId.HasValue)
                {
                    packageDiagIds.Add(item.DiagnosticServiceId.Value);
                    diagItems.Add(new CreateInitialOrderItemRequest(
                        item.DiagnosticServiceId.Value,
                        StationOrderSources.PackageMandatory,
                        item.IsRequired,
                        0m));
                }
            }
        }

        // Process extra selected specialties (ON_DEMAND or extra add-on during package reception)
        var extraSpecialtyIds = (request.ExtraSpecialtyIds ?? [])
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToArray();

        if (extraSpecialtyIds.Length > 0)
        {
            var extraSpecsMap = await specialtyLookup.GetByIdsAsync(extraSpecialtyIds, cancellationToken);
            foreach (var specId in extraSpecialtyIds)
            {
                if (packageSpecialtyIds.Contains(specId))
                {
                    return Error.Conflict(
                        "ExamCase.DuplicatePackageSpecialty",
                        $"Chuyên khoa '{specId}' đã nằm trong gói khám được chọn.");
                }

                if (!extraSpecsMap.TryGetValue(specId, out var spec))
                {
                    return Error.NotFound("Catalog.SpecialtyNotFound", $"Không tìm thấy chuyên khoa '{specId}'.");
                }

                if (!spec.IsActive || !spec.IsLeaf)
                {
                    return Error.Unprocessable(
                        "Catalog.SpecialtyInvalid",
                        $"Chuyên khoa '{spec.Name}' phải là chuyên khoa lá đang hoạt động.");
                }

                if (spec.Code == "SAN_PK" && patient.Gender == PatientGenders.Male)
                {
                    return Error.Unprocessable(
                        "ExamCase.GenderRestrictedSpecialty",
                        "Không thể chỉ định chuyên khoa Sản phụ khoa cho bệnh nhân Nam.");
                }

                stationSpecs.Add((
                    spec.Id,
                    StationOrderSources.OnDemandSelected,
                    spec.DefaultPrice,
                    true,
                    false));
            }
        }

        // Process extra selected diagnostic services
        var extraDiagIds = (request.ExtraDiagnosticServiceIds ?? [])
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToArray();

        if (extraDiagIds.Length > 0)
        {
            var extraDiagMap = await diagnosticServiceLookup.GetByIdsAsync(extraDiagIds, cancellationToken);
            foreach (var diagId in extraDiagIds)
            {
                if (packageDiagIds.Contains(diagId))
                {
                    return Error.Conflict(
                        "ExamCase.DuplicatePackageDiagnostic",
                        $"Dịch vụ cận lâm sàng '{diagId}' đã nằm trong gói khám được chọn.");
                }

                if (!extraDiagMap.TryGetValue(diagId, out var diag))
                {
                    return Error.NotFound("Catalog.DiagnosticServiceNotFound", $"Không tìm thấy dịch vụ CLS '{diagId}'.");
                }

                if (!diag.IsActive)
                {
                    return Error.Unprocessable(
                        "Catalog.DiagnosticServiceInactive",
                        $"Dịch vụ cận lâm sàng '{diag.ServiceName}' đang ngừng hoạt động.");
                }

                diagItems.Add(new CreateInitialOrderItemRequest(
                    diag.Id,
                    StationOrderSources.OnDemandSelected,
                    true,
                    diag.DefaultPrice));
            }
        }

        var caseCodes = await examCaseRepository.GenerateNextCaseCodesAsync(now.Year, 1, cancellationToken);
        var patientSnapshotJson = JsonSerializer.Serialize(
            PatientSnapshotDto.FromPatient(patient),
            KskJsonOptions.CamelCase);

        string? guardianSnapshotJson = request.GuardianSnapshot is not null
            ? JsonSerializer.Serialize(request.GuardianSnapshot, KskJsonOptions.CamelCase)
            : null;

        var normalizedHistory = (request.MedicalHistory ?? MedicalHistoryPayloadDto.CreateDefault()).Normalize();
        var medicalHistoryJson = JsonSerializer.Serialize(normalizedHistory, KskJsonOptions.CamelCase);

        var examCaseId = Guid.NewGuid();
        var examCase = new ExamCase
        {
            Id = examCaseId,
            CaseCode = caseCodes[0],
            PatientId = patient.Id,
            PatientSnapshotJson = patientSnapshotJson,
            GuardianSnapshotJson = guardianSnapshotJson,
            PortraitImageUrl = TrimOrNull(request.PortraitImageUrl) ?? patient.LatestPortraitUrl,
            TemplateVersionId = template.Id,
            ServicePackageId = package?.Id,
            CorporateContractId = null,
            ExamMode = ExamModes.Individual,
            PurposeType = purposeType,
            RequiresVitals = purposeType == ExamPurposeTypes.OnDemand
                ? request.RequiresVitals ?? false
                : request.RequiresVitals ?? true,
            SubjectCategory = TrimOrNull(request.SubjectCategory),
            PaymentSource = TrimOrNull(request.PaymentSource) ?? "Tự chi trả",
            ExamReason = TrimOrNull(request.ExamReason),
            MedicalHistoryJson = medicalHistoryJson,
            HistoryDeclaredAt = now,
            ConsentAccepted = request.ConsentAccepted,
            PackagePriceSnapshot = package?.BasePrice ?? 0m,
            BillingStatus = CaseBillingStatuses.Unpaid,
            Status = ExamCaseStatuses.Registered,
            RegisteredBy = actorUserId.Value,
            RegisteredAt = now,
            RowVersion = 1,
            Patient = patient,
            TemplateVersion = template,
            ServicePackage = package
        };

        var stations = stationSpecs.Select(s => new StationExecution
        {
            Id = Guid.NewGuid(),
            ExamCaseId = examCaseId,
            SpecialtyId = s.SpecialtyId,
            OrderSource = s.OrderSource,
            PriceSnapshot = s.Price,
            IsRequired = s.IsRequired,
            AllowExemption = s.AllowExemption,
            Status = StationStatuses.Pending,
            OrderedBy = actorUserId.Value,
            OrderedAt = now,
            UpdatedAt = now,
            RowVersion = 1
        }).ToList();

        foreach (var station in stations)
        {
            examCase.Stations.Add(station);
        }

        IReadOnlyList<DiagnosticOrderSummaryDto> createdOrders = [];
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

            createdOrders = orderResult.Value;
        }

        examCaseRepository.Add(examCase);
        examCaseRepository.AddStations(stations);
        await examCaseRepository.SaveChangesAsync(cancellationToken);

        await auditLogWriter.WriteAsync(
            new AuditLogEntry(
                Action: "REGISTER_INDIVIDUAL_CASE",
                EntitySchema: "ksk",
                EntityName: "exam_cases",
                EntityId: examCase.Id,
                Reason: $"Tiếp nhận hồ sơ khám cá nhân {examCase.CaseCode} ({examCase.PurposeType})",
                BeforeSnapshot: null,
                AfterSnapshot: JsonSerializer.Serialize(new
                {
                    examCase.CaseCode,
                    examCase.PatientId,
                    examCase.ExamMode,
                    examCase.PurposeType,
                    examCase.ServicePackageId,
                    examCase.PackagePriceSnapshot,
                    examCase.BillingStatus,
                    examCase.Status,
                    StationCount = stations.Count,
                    DiagnosticOrderCount = createdOrders.Count
                }, KskJsonOptions.CamelCase)),
            cancellationToken);

        var specialtyIdsForDto = stations.Select(s => s.SpecialtyId).Distinct().ToArray();
        var specialtiesMap = await specialtyLookup.GetByIdsAsync(specialtyIdsForDto, cancellationToken);

        return ExamCaseMapper.ToDetailDto(examCase, specialtiesMap, createdOrders);
    }

    private static string? TrimOrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
