using Ksk.Modules.Iam.Application.Practitioners.Dtos;
using Ksk.Modules.Iam.Domain.Entities;
using Ksk.Modules.Iam.Domain.Repositories;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Iam.Application.Practitioners.CreatePractitioner;

internal sealed class CreatePractitionerCommandHandler(
    IPractitionerRepository practitionerRepository,
    IUserAccountRepository userRepository)
    : IRequestHandler<CreatePractitionerCommand, Result<PractitionerDto>>
{
    public async Task<Result<PractitionerDto>> Handle(
        CreatePractitionerCommand request,
        CancellationToken cancellationToken)
    {
        var code = request.PractitionerCode.Trim();
        var licenseNumber = request.LicenseNumber.Trim();

        if (await practitionerRepository.ExistsByCodeAsync(code, null, cancellationToken))
        {
            return Error.Conflict(
                "Iam.PractitionerCodeAlreadyExists",
                $"Mã nhân sự y tế '{code}' đã tồn tại.");
        }

        if (await practitionerRepository.ExistsByLicenseNumberAsync(licenseNumber, null, cancellationToken))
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

            if (await practitionerRepository.ExistsByUserAccountIdAsync(request.UserAccountId.Value, null, cancellationToken))
            {
                return Error.Conflict(
                    "Iam.UserAlreadyLinkedToPractitioner",
                    "Tài khoản người dùng này đã được liên kết với một hồ sơ nhân sự y tế khác.");
            }
        }

        var practitioner = new Practitioner
        {
            Id = Guid.NewGuid(),
            UserAccountId = request.UserAccountId,
            PractitionerCode = code,
            FullName = request.FullName.Trim(),
            ProfessionalTitle = request.ProfessionalTitle.Trim(),
            LicenseNumber = licenseNumber,
            LicenseIssuedDate = request.LicenseIssuedDate,
            LicenseExpiryDate = request.LicenseExpiryDate,
            CanConcludeKsk = request.CanConcludeKsk,
            SignatureImageUrl = string.IsNullOrWhiteSpace(request.SignatureImageUrl) ? null : request.SignatureImageUrl.Trim(),
            IsActive = request.IsActive
        };

        practitionerRepository.Add(practitioner);
        await practitionerRepository.SaveChangesAsync(cancellationToken);

        practitioner.UserAccount = linkedUser;
        return PractitionerDto.FromEntity(practitioner);
    }
}
