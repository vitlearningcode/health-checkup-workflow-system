using Ksk.Modules.Iam.Contracts;
using Ksk.Modules.Iam.Domain.Entities;
using Ksk.Modules.Iam.Domain.Repositories;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;

namespace Ksk.Modules.Iam.Application.Authorization;

/// <summary>
/// Enforces Layer 2 clinical authorization: active GPHN/CCHN license,
/// 2-level specialty hierarchy (<c>NOI</c> parent authorizes 8 child specialties a-h),
/// and <c>can_conclude_ksk</c> privilege.
/// </summary>
public sealed class PractitionerAuthorizer(
    IIamAuthRepository iamRepository,
    IClock clock) : IPractitionerAuthorizer
{
    public async Task<Result<AuthorizedPractitionerDto>> AuthorizeActiveLicenseAsync(
        Guid userAccountId,
        CancellationToken cancellationToken = default)
    {
        var practitionerResult = await LoadAndValidateLicenseAsync(userAccountId, cancellationToken);
        return practitionerResult.IsFailure
            ? Result<AuthorizedPractitionerDto>.Failure(practitionerResult.Error)
            : ToDto(practitionerResult.Value);
    }

    public async Task<Result<AuthorizedPractitionerDto>> AuthorizeSpecialtyStationAsync(
        Guid userAccountId,
        Guid targetSpecialtyId,
        CancellationToken cancellationToken = default)
    {
        var practitionerResult = await LoadAndValidateLicenseAsync(userAccountId, cancellationToken);
        if (practitionerResult.IsFailure)
        {
            return practitionerResult.Error;
        }

        var practitioner = practitionerResult.Value;
        var targetSpecialty = await iamRepository.GetSpecialtyByIdAsync(targetSpecialtyId, cancellationToken);

        if (targetSpecialty is null)
        {
            return Error.NotFound(
                "Iam.SpecialtyNotFound",
                "Không tìm thấy chuyên khoa được chỉ định.");
        }

        if (!targetSpecialty.IsActive)
        {
            return Error.Forbidden(
                "Iam.SpecialtyInactive",
                $"Chuyên khoa '{targetSpecialty.Name}' hiện đang ngừng hoạt động.");
        }

        if (!targetSpecialty.IsLeaf)
        {
            return Error.Forbidden(
                "Iam.SpecialtyNotLeaf",
                $"Chuyên khoa '{targetSpecialty.Name}' là nhóm chuyên khoa cha, không thể ký khám trực tiếp.");
        }

        var today = clock.Today;
        var hasScope = practitioner.PractitionerSpecialties.Any(ps =>
            ps.IsActive &&
            ps.Specialty.IsActive &&
            ps.EffectiveFrom <= today &&
            (ps.EffectiveTo is null || ps.EffectiveTo >= today) &&
            (ps.SpecialtyId == targetSpecialty.Id ||
             (targetSpecialty.ParentSpecialtyId.HasValue &&
              ps.SpecialtyId == targetSpecialty.ParentSpecialtyId.Value)));

        if (!hasScope)
        {
            return Error.Forbidden(
                "Iam.SpecialtyNotAuthorized",
                $"Bác sĩ ({practitioner.FullName}) không có phân công hợp lệ cho chuyên khoa '{targetSpecialty.Name}'.");
        }

        return ToDto(practitioner);
    }

    public async Task<Result<AuthorizedPractitionerDto>> AuthorizeConclusionAsync(
        Guid userAccountId,
        CancellationToken cancellationToken = default)
    {
        var practitionerResult = await LoadAndValidateLicenseAsync(userAccountId, cancellationToken);
        if (practitionerResult.IsFailure)
        {
            return practitionerResult.Error;
        }

        var practitioner = practitionerResult.Value;
        if (!practitioner.CanConcludeKsk)
        {
            return Error.Forbidden(
                "Iam.CannotConcludeKsk",
                $"Nhân sự ({practitioner.FullName}) không có thẩm quyền ký kết luận hồ sơ khám sức khỏe.");
        }

        return ToDto(practitioner);
    }

    public async Task<Result<AuthorizedPractitionerDto>> AuthorizePractitionerByIdAsync(
        Guid practitionerId,
        CancellationToken cancellationToken = default)
    {
        var practitioner = await iamRepository.GetPractitionerByIdAsync(practitionerId, cancellationToken);
        if (practitioner is null)
        {
            return Error.NotFound(
                "Iam.PractitionerNotFound",
                $"Không tìm thấy nhân sự y tế '{practitionerId}'.");
        }

        if (!practitioner.IsActive)
        {
            return Error.Forbidden(
                "Iam.PractitionerInactive",
                $"Hồ sơ nhân sự y tế ({practitioner.PractitionerCode}) đang bị tạm khóa.");
        }

        if (practitioner.LicenseExpiryDate.HasValue && practitioner.LicenseExpiryDate.Value < clock.Today)
        {
            return Error.Forbidden(
                "Iam.LicenseExpired",
                $"Giấy phép hành nghề ({practitioner.LicenseNumber}) đã hết hạn từ ngày {practitioner.LicenseExpiryDate.Value:dd/MM/yyyy}.");
        }

        return ToDto(practitioner);
    }

    public async Task<Result<IReadOnlySet<Guid>>> GetAuthorizedLeafSpecialtyIdsAsync(
        Guid userAccountId,
        CancellationToken cancellationToken = default)
    {
        var practitionerResult = await LoadAndValidateLicenseAsync(userAccountId, cancellationToken);
        if (practitionerResult.IsFailure)
        {
            return practitionerResult.Error;
        }

        var today = clock.Today;
        var activeAssignments = practitionerResult.Value.PractitionerSpecialties
            .Where(ps =>
                ps.IsActive &&
                ps.Specialty.IsActive &&
                ps.EffectiveFrom <= today &&
                (ps.EffectiveTo is null || ps.EffectiveTo >= today))
            .ToList();

        var leafIds = activeAssignments
            .Where(ps => ps.Specialty.IsLeaf)
            .Select(ps => ps.SpecialtyId)
            .ToHashSet();

        var parentIds = activeAssignments
            .Where(ps => !ps.Specialty.IsLeaf)
            .Select(ps => ps.SpecialtyId)
            .Distinct()
            .ToArray();

        if (parentIds.Length > 0)
        {
            var expandedChildren = await iamRepository.GetActiveLeafSpecialtiesByParentIdsAsync(
                parentIds,
                cancellationToken);

            foreach (var child in expandedChildren)
            {
                leafIds.Add(child.Id);
            }
        }

        return Result.Success<IReadOnlySet<Guid>>(leafIds);
    }

    private async Task<Result<Practitioner>> LoadAndValidateLicenseAsync(
        Guid userAccountId,
        CancellationToken cancellationToken)
    {
        var practitioner = await iamRepository.GetPractitionerWithSpecialtiesByUserIdAsync(
            userAccountId,
            cancellationToken);

        if (practitioner is null)
        {
            return Error.Forbidden(
                "Iam.PractitionerNotLinked",
                "Tài khoản hiện tại chưa được liên kết với hồ sơ nhân sự y tế.");
        }

        if (!practitioner.IsActive)
        {
            return Error.Forbidden(
                "Iam.PractitionerInactive",
                $"Hồ sơ nhân sự y tế ({practitioner.PractitionerCode}) đang bị tạm khóa.");
        }

        if (practitioner.LicenseExpiryDate.HasValue && practitioner.LicenseExpiryDate.Value < clock.Today)
        {
            return Error.Forbidden(
                "Iam.LicenseExpired",
                $"Giấy phép hành nghề ({practitioner.LicenseNumber}) đã hết hạn từ ngày {practitioner.LicenseExpiryDate.Value:dd/MM/yyyy}.");
        }

        return practitioner;
    }

    private static AuthorizedPractitionerDto ToDto(Practitioner practitioner) =>
        new(
            practitioner.Id,
            practitioner.UserAccountId ?? Guid.Empty,
            practitioner.PractitionerCode,
            practitioner.FullName,
            practitioner.ProfessionalTitle,
            practitioner.LicenseNumber,
            practitioner.LicenseExpiryDate,
            practitioner.CanConcludeKsk);
}
