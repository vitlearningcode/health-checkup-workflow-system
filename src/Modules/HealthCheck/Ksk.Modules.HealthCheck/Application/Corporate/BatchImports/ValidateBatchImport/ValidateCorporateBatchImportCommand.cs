using System.Security.Cryptography;
using System.Text.Json;
using Ksk.Modules.HealthCheck.Application.Corporate.Abstractions;
using Ksk.Modules.HealthCheck.Application.Corporate.Dtos;
using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.Modules.HealthCheck.Application.Ksk.Patients.CreatePatient;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Corporate.BatchImports.ValidateBatchImport;

internal sealed record BatchRowRawPayload(
    string? CitizenId,
    string? FullName,
    string? Dob,
    string? DateOfBirthRaw,
    string? Gender,
    string? GenderRaw,
    string? PhoneNumber,
    string? CurrentProvince,
    string? CurrentWard,
    string? CurrentStreetAddress,
    string? Occupation);

public sealed record ValidateCorporateBatchImportCommand(
    Guid CorporateContractId,
    string FileName,
    byte[] FileBytes) : IRequest<Result<BatchImportJobDto>>;

internal sealed class ValidateCorporateBatchImportCommandHandler(
    ICorporateContractRepository contractRepository,
    IBatchImportRepository batchImportRepository,
    IExamCaseRepository examCaseRepository,
    ICorporateBatchExcelService excelService,
    ICurrentUser currentUser,
    IClock clock)
    : IRequestHandler<ValidateCorporateBatchImportCommand, Result<BatchImportJobDto>>
{
    public async Task<Result<BatchImportJobDto>> Handle(
        ValidateCorporateBatchImportCommand request,
        CancellationToken cancellationToken)
    {
        var actorUserId = currentUser.UserId;
        if (!actorUserId.HasValue)
        {
            return Error.Unauthorized("Auth.Unauthorized", "Không xác định được người dùng đang thao tác.");
        }

        const int maxFileBytes = 10 * 1024 * 1024;
        if (request.FileBytes is null || request.FileBytes.Length == 0)
        {
            return Error.Validation("BatchImport.EmptyFile", "Tệp Excel tải lên không có dữ liệu.");
        }

        if (request.FileBytes.Length > maxFileBytes)
        {
            return Error.Validation(
                "BatchImport.FileTooLarge",
                "Dung lượng tệp Excel vượt quá giới hạn cho phép (10 MB).");
        }

        var safeFileName = Path.GetFileName(request.FileName ?? string.Empty).Trim();
        var extension = Path.GetExtension(safeFileName);
        if (!string.Equals(extension, ".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            return Error.Validation(
                "BatchImport.InvalidExcelFormat",
                "Chỉ chấp nhận tệp bảng tính Excel định dạng .xlsx.");
        }

        // Verify OOXML ZIP magic header (PK\x03\x04) before passing bytes to ClosedXML.
        if (request.FileBytes.Length < 4 ||
            request.FileBytes[0] != 0x50 ||
            request.FileBytes[1] != 0x4B ||
            request.FileBytes[2] != 0x03 ||
            request.FileBytes[3] != 0x04)
        {
            return Error.Validation(
                "BatchImport.InvalidExcelFormat",
                "Nội dung tệp tải lên không phải định dạng Excel (.xlsx) hợp lệ.");
        }

        var contract = await contractRepository.GetByIdWithPackagesAsync(
            request.CorporateContractId,
            cancellationToken);

        if (contract is null)
        {
            return Error.NotFound(
                "CorporateContract.NotFound",
                $"Không tìm thấy hợp đồng khám đoàn '{request.CorporateContractId}'.");
        }

        if (contract.Status is CorporateContractStatuses.Cancelled or CorporateContractStatuses.Completed)
        {
            return Error.Unprocessable(
                "CorporateContract.Closed",
                $"Không thể import danh sách nhân sự cho hợp đồng đang ở trạng thái '{contract.Status}'.");
        }

        var fileHash = Convert.ToHexStringLower(SHA256.HashData(request.FileBytes));
        if (await batchImportRepository.ExistsActiveByHashAsync(contract.Id, fileHash, cancellationToken))
        {
            return Error.Conflict(
                "BatchImport.DuplicateFileHash",
                $"Tệp Excel '{request.FileName}' (SHA-256: {fileHash[..12]}...) đã được tải lên trước đó cho hợp đồng '{contract.ContractCode}'. Nếu cần import lại, hãy hủy lô cũ đang chờ.");
        }

        IReadOnlyList<ParsedCorporateExcelRow> parsedRows;
        try
        {
            using var stream = new MemoryStream(request.FileBytes, writable: false);
            parsedRows = excelService.ParseEmployeeSheet(stream);
        }
        catch (InvalidDataException ex) when (ex.Message.StartsWith("Tệp Excel vượt quá giới hạn", StringComparison.Ordinal))
        {
            return Error.Validation("BatchImport.TooManyRows", ex.Message);
        }
        catch (Exception)
        {
            return Error.Validation("BatchImport.InvalidExcelFormat", "Tệp tải lên không phải định dạng Excel (.xlsx) hợp lệ.");
        }

        if (parsedRows.Count == 0)
        {
            return Error.Validation(
                "BatchImport.NoRows",
                "Tệp Excel không chứa dòng dữ liệu nhân sự nào (dữ liệu bắt đầu từ dòng 2).");
        }

        var now = clock.UtcNow;
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var activeContractCitizenIds = await examCaseRepository.GetActiveCitizenIdsInContractAsync(
            contract.Id,
            cancellationToken);

        var seenInFile = new Dictionary<string, int>(StringComparer.Ordinal);
        var jobId = Guid.NewGuid();
        var batchRows = new List<BatchImportRow>(parsedRows.Count);
        int validCount = 0, invalidCount = 0, skippedCount = 0;

        foreach (var row in parsedRows)
        {
            var errors = new List<BatchRowValidationErrorDto>();
            var citizenId = row.CitizenId?.Trim();
            var fullName = row.FullName?.Trim();

            if (string.IsNullOrWhiteSpace(citizenId) ||
                !PatientValidationRules.Vn12DigitRegex().IsMatch(citizenId))
            {
                errors.Add(new BatchRowValidationErrorDto("citizenId", "CCCD Việt Nam phải gồm đúng 12 chữ số."));
            }

            if (string.IsNullOrWhiteSpace(fullName))
            {
                errors.Add(new BatchRowValidationErrorDto("fullName", "Họ và tên không được để trống."));
            }
            else if (fullName.Length > 150)
            {
                errors.Add(new BatchRowValidationErrorDto("fullName", "Họ và tên không vượt quá 150 ký tự."));
            }

            if (row.NormalizedGender is null)
            {
                errors.Add(new BatchRowValidationErrorDto("gender", "Giới tính phải là MALE (Nam) hoặc FEMALE (Nữ)."));
            }

            if (!row.DateOfBirth.HasValue)
            {
                errors.Add(new BatchRowValidationErrorDto("dob", "Ngày sinh không hợp lệ (định dạng dd/MM/yyyy)."));
            }
            else if (row.DateOfBirth.Value < new DateOnly(1900, 1, 1) || row.DateOfBirth.Value > today)
            {
                errors.Add(new BatchRowValidationErrorDto("dob", "Ngày sinh nằm ngoài phạm vi hợp lệ."));
            }
            else if (row.NormalizedGender is not null)
            {
                var targetPkg = row.NormalizedGender == PatientGenders.Male
                    ? contract.DefaultPackageMale
                    : contract.DefaultPackageFemale;
                var minAge = targetPkg.TemplateVersion.MinAgeYears;
                var age = CalculateAge(row.DateOfBirth.Value, today);
                if (age < minAge)
                {
                    errors.Add(new BatchRowValidationErrorDto(
                        "dob",
                        $"Người khám ({age} tuổi) chưa đủ {minAge} tuổi theo biểu mẫu {targetPkg.TemplateVersion.FormCode}."));
                }
            }

            if (string.IsNullOrWhiteSpace(row.CurrentProvince))
            {
                errors.Add(new BatchRowValidationErrorDto("currentProvince", "Tỉnh/Thành phố không được để trống."));
            }

            if (string.IsNullOrWhiteSpace(row.CurrentWard))
            {
                errors.Add(new BatchRowValidationErrorDto("currentWard", "Xã/Phường không được để trống."));
            }

            string rowStatus;
            if (errors.Count > 0)
            {
                rowStatus = BatchImportRowStatuses.Invalid;
                invalidCount++;
            }
            else if (seenInFile.TryGetValue(citizenId!, out var firstRow))
            {
                rowStatus = BatchImportRowStatuses.SkippedDuplicate;
                skippedCount++;
                errors.Add(new BatchRowValidationErrorDto(
                    "citizenId",
                    $"Trùng nhân sự với dòng {firstRow} trong cùng tệp Excel."));
            }
            else if (activeContractCitizenIds.Contains(citizenId!))
            {
                rowStatus = BatchImportRowStatuses.SkippedDuplicate;
                skippedCount++;
                errors.Add(new BatchRowValidationErrorDto(
                    "citizenId",
                    $"Nhân sự mang CCCD '{citizenId}' đã có hồ sơ KSK trong hợp đồng '{contract.ContractCode}'."));
            }
            else
            {
                seenInFile[citizenId!] = row.RowNumber;
                rowStatus = BatchImportRowStatuses.Valid;
                validCount++;
            }

            var rawPayload = new BatchRowRawPayload(
                CitizenId: citizenId,
                FullName: fullName,
                Dob: row.DateOfBirth?.ToString("yyyy-MM-dd"),
                DateOfBirthRaw: row.DateOfBirthRaw,
                Gender: row.NormalizedGender,
                GenderRaw: row.GenderRaw,
                PhoneNumber: row.PhoneNumber,
                CurrentProvince: row.CurrentProvince,
                CurrentWard: row.CurrentWard,
                CurrentStreetAddress: row.CurrentStreetAddress,
                Occupation: row.Occupation);

            batchRows.Add(new BatchImportRow
            {
                Id = Guid.NewGuid(),
                BatchJobId = jobId,
                RowNumber = row.RowNumber,
                RawPayloadJson = JsonSerializer.Serialize(rawPayload, KskJsonOptions.CamelCase),
                Status = rowStatus,
                ValidationErrorsJson = errors.Count > 0
                    ? JsonSerializer.Serialize(errors, KskJsonOptions.CamelCase)
                    : null
            });
        }

        var job = new BatchImportJob
        {
            Id = jobId,
            CorporateContractId = contract.Id,
            FileName = safeFileName,
            FileHashSha256 = fileHash,
            TotalRows = parsedRows.Count,
            ValidRows = validCount,
            InvalidRows = invalidCount,
            SkippedRows = skippedCount,
            ImportedRows = 0,
            Status = BatchImportJobStatuses.Validated,
            UploadedBy = actorUserId.Value,
            CreatedAt = now,
            CorporateContract = contract,
            Rows = batchRows
        };

        batchImportRepository.AddJob(job);
        batchImportRepository.AddRows(batchRows);
        await batchImportRepository.SaveChangesAsync(cancellationToken);

        return CorporateMapper.ToDto(job);
    }

    private static int CalculateAge(DateOnly dob, DateOnly asOfDate)
    {
        var age = asOfDate.Year - dob.Year;
        if (asOfDate < dob.AddYears(age))
        {
            age--;
        }

        return age;
    }
}
