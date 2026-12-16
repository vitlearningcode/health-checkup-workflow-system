using System.Text.RegularExpressions;
using FluentValidation;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.SharedKernel.Abstractions;

namespace Ksk.Modules.HealthCheck.Application.Ksk.Patients.CreatePatient;

internal static partial class PatientValidationRules
{
    [GeneratedRegex(@"^\d{12}$")]
    public static partial Regex Vn12DigitRegex();

    [GeneratedRegex(@"^[A-Z]{2}$")]
    public static partial Regex IsoCountryRegex();
}

internal sealed class CreatePatientCommandValidator : AbstractValidator<CreatePatientCommand>
{
    public CreatePatientCommandValidator(IClock clock)
    {
        var today = DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);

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
            .WithName(nameof(CreatePatientCommand.CitizenId))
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
            .WithName(nameof(CreatePatientCommand.CitizenIdIssuedDate))
            .WithMessage("Ngày cấp giấy tờ tùy thân phải lớn hơn hoặc bằng ngày sinh.");

        RuleFor(x => x.Gender)
            .NotEmpty().WithMessage("Giới tính không được để trống.")
            .Must(v => PatientGenders.All.Contains(v.Trim().ToUpperInvariant()))
            .WithMessage("Giới tính chỉ chấp nhận MALE hoặc FEMALE.");

        RuleFor(x => x.BloodType)
            .Must(v => string.IsNullOrWhiteSpace(v) || BloodTypes.All.Contains(v.Trim().ToUpperInvariant()))
            .WithMessage("Nhóm máu không hợp lệ (ví dụ: A+, O+, AB-, ...).");

        RuleFor(x => x.PhoneNumber)
            .MaximumLength(20).WithMessage("Số điện thoại không vượt quá 20 ký tự.");

        RuleFor(x => x.CurrentProvince)
            .NotEmpty().WithMessage("Tỉnh/Thành phố nơi ở hiện tại không được để trống.")
            .MaximumLength(100).WithMessage("Tên Tỉnh/Thành phố không vượt quá 100 ký tự.");

        RuleFor(x => x.CurrentWard)
            .NotEmpty().WithMessage("Xã/Phường nơi ở hiện tại không được để trống.")
            .MaximumLength(100).WithMessage("Tên Xã/Phường không vượt quá 100 ký tự.");

        RuleFor(x => x.CurrentStreetAddress)
            .MaximumLength(255).WithMessage("Địa chỉ chi tiết không vượt quá 255 ký tự.");
    }
}
