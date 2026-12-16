using FluentValidation;
using Ksk.Modules.HealthCheck.Application.Ksk.Patients.CreatePatient;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.SharedKernel.Abstractions;

namespace Ksk.Modules.HealthCheck.Application.Ksk.Patients.UpdatePatient;

internal sealed class UpdatePatientCommandValidator : AbstractValidator<UpdatePatientCommand>
{
    public UpdatePatientCommandValidator(IClock clock)
    {
        var today = DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);

        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Mã bệnh nhân không được để trống.");

        RuleFor(x => x.CitizenIdType)
            .NotEmpty().WithMessage("Loại giấy tờ tùy thân không được để trống.")
            .Must(v => CitizenIdTypes.All.Contains(v.Trim().ToUpperInvariant()))
            .WithMessage("Loại giấy tờ chỉ chấp nhận CCCD, PERSONAL_ID hoặc PASSPORT.");

        RuleFor(x => x.NationalityCode)
            .NotEmpty().WithMessage("Mã quốc tịch không được để trống.")
            .Must(v => PatientValidationRules.IsoCountryRegex().IsMatch(v.Trim().ToUpperInvariant()))
            .WithMessage("Mã quốc tịch phải gồm đúng 2 ký tự chữ cái (ví dụ: VN).");

        RuleFor(x => x.CitizenId)
            .NotEmpty().WithMessage("Số giấy tờ tùy thân không được để trống.")
            .MaximumLength(20).WithMessage("Số giấy tờ tùy thân không vượt quá 20 ký tự.");

        RuleFor(x => x)
            .Must(x =>
            {
                var idType = x.CitizenIdType.Trim().ToUpperInvariant();
                if (idType is not (CitizenIdTypes.Cccd or CitizenIdTypes.PersonalId))
                {
                    return true;
                }

                return x.NationalityCode.Trim().Equals("VN", StringComparison.OrdinalIgnoreCase) &&
                       PatientValidationRules.Vn12DigitRegex().IsMatch(x.CitizenId.Trim());
            })
            .WithName(nameof(UpdatePatientCommand.CitizenId))
            .WithMessage("CCCD / Số định danh cá nhân Việt Nam phải gồm đúng 12 chữ số.");

        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Họ và tên không được để trống.")
            .MaximumLength(150).WithMessage("Họ và tên không vượt quá 150 ký tự.");

        RuleFor(x => x.DateOfBirth)
            .GreaterThanOrEqualTo(new DateOnly(1900, 1, 1))
            .WithMessage("Ngày sinh không hợp lệ (từ năm 1900 trở đi).")
            .LessThanOrEqualTo(today)
            .WithMessage("Ngày sinh không được vượt quá ngày hiện tại.");

        RuleFor(x => x)
            .Must(x => !x.CitizenIdIssuedDate.HasValue || x.CitizenIdIssuedDate.Value >= x.DateOfBirth)
            .WithName(nameof(UpdatePatientCommand.CitizenIdIssuedDate))
            .WithMessage("Ngày cấp giấy tờ tùy thân phải lớn hơn hoặc bằng ngày sinh.");

        RuleFor(x => x.Gender)
            .NotEmpty().WithMessage("Giới tính không được để trống.")
            .Must(v => PatientGenders.All.Contains(v.Trim().ToUpperInvariant()))
            .WithMessage("Giới tính chỉ chấp nhận MALE hoặc FEMALE.");

        RuleFor(x => x.BloodType)
            .Must(v => string.IsNullOrWhiteSpace(v) || BloodTypes.All.Contains(v.Trim().ToUpperInvariant()))
            .WithMessage("Nhóm máu không hợp lệ (ví dụ: A+, O+, AB-, ...).");

        RuleFor(x => x.CurrentProvince)
            .NotEmpty().WithMessage("Tỉnh/Thành phố nơi ở hiện tại không được để trống.")
            .MaximumLength(100);

        RuleFor(x => x.CurrentWard)
            .NotEmpty().WithMessage("Xã/Phường nơi ở hiện tại không được để trống.")
            .MaximumLength(100);
    }
}
