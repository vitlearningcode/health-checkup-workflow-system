using Ksk.Modules.Iam.Application.Practitioners.Dtos;
using Ksk.Modules.Iam.Domain.Entities;
using Ksk.Modules.Iam.Domain.Repositories;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Iam.Application.Practitioners.UpdatePractitioner;

internal sealed class UpdatePractitionerCommandHandler(
    IPractitionerRepository practitionerRepository,
    IUserAccountRepository userRepository)
    : IRequestHandler<UpdatePractitionerCommand, Result<PractitionerDto>>
{
    public async Task<Result<PractitionerDto>> Handle(
        UpdatePractitionerCommand request,
        CancellationToken cancellationToken)
    {
        var practitioner = await practitionerRepository.GetByIdWithDetailsAsync(request.Id, cancellationToken);
        if (practitioner is null)
        {
            return Error.NotFound(
                "Iam.PractitionerNotFound",
                "Không tìm thấy hồ sơ nhân sự y tế.");
        }

        var code = request.PractitionerCode.Trim();
        var licenseNumber = request.LicenseNumber.Trim();

        if (await practitionerRepository.ExistsByCodeAsync(code, request.Id, cancellationToken))
        {
            return Error.Conflict(
                "Iam.PractitionerCodeAlreadyExists",
                $"Mã nhân sự y tế '{code}' đã tồn tại.");
        }

        if (await practitionerRepository.ExistsByLicenseNumberAsync(licenseNumber, request.Id, cancellationToken))
        {
            return Error.Conflict(
                "Iam.LicenseNumberAlreadyExists",
                $"Số giấy phép hành nghề '{licenseNumber}' đã tồn tại.");
        }

        UserAccount? linkedUser = null;
        if (request.UserAccountId.HasValue)
        {
            linkedUser = await userRepository.GetByIdAsync(request.UserAccountId.Value, cancellationToken);
            if (linkedUser is null)
            {
                return Error.NotFound(
                    "Iam.UserNotFound",
                    "Không tìm thấy tài khoản người dùng được chọn để liên kết.");
            }

            if (await practitionerRepository.ExistsByUserAccountIdAsync(request.UserAccountId.Value, request.Id, cancellationToken))
            {
                return Error.Conflict(
                    "Iam.UserAlreadyLinkedToPractitioner",
                    "Tài khoản người dùng này đã được liên kết với một hồ sơ nhân sự y tế khác.");
            }
        }

        practitioner.UserAccountId = request.UserAccountId;
        practitioner.UserAccount = linkedUser;
        practitioner.PractitionerCode = code;
        practitioner.FullName = request.FullName.Trim();
        practitioner.ProfessionalTitle = request.ProfessionalTitle.Trim();
        practitioner.LicenseNumber = licenseNumber;
        practitioner.LicenseIssuedDate = request.LicenseIssuedDate;
        practitioner.LicenseExpiryDate = request.LicenseExpiryDate;
        practitioner.CanConcludeKsk = request.CanConcludeKsk;
        practitioner.SignatureImageUrl = string.IsNullOrWhiteSpace(request.SignatureImageUrl) ? null : request.SignatureImageUrl.Trim();
        practitioner.IsActive = request.IsActive;

        await practitionerRepository.SaveChangesAsync(cancellationToken);

        return PractitionerDto.FromEntity(practitioner);
    }
}
