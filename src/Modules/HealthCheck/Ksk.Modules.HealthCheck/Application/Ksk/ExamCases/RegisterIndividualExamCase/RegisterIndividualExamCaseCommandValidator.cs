using FluentValidation;
using Ksk.Modules.HealthCheck.Domain.Catalog;

namespace Ksk.Modules.HealthCheck.Application.Ksk.ExamCases.RegisterIndividualExamCase;

internal sealed class RegisterIndividualExamCaseCommandValidator
    : AbstractValidator<RegisterIndividualExamCaseCommand>
{
    public RegisterIndividualExamCaseCommandValidator()
    {
        RuleFor(x => x.PatientId)
            .NotEmpty().WithMessage("Mã bệnh nhân không được để trống.");

        RuleFor(x => x.PurposeType)
            .NotEmpty().WithMessage("Mục đích khám không được để trống.")
            .Must(v => ExamPurposeTypes.All.Contains(v.Trim().ToUpperInvariant()))
            .WithMessage("Mục đích khám chỉ chấp nhận STUDY_OR_WORK, PERIODIC, ON_DEMAND, DRIVER_LICENSE hoặc PSYCHIATRIC.");

        RuleFor(x => x.ConsentAccepted)
            .Equal(true).WithMessage("Người khám phải xác nhận đồng ý thực hiện khám sức khỏe.");

        RuleFor(x => x)
            .Must(x =>
            {
                var purpose = x.PurposeType.Trim().ToUpperInvariant();
                if (purpose == ExamPurposeTypes.OnDemand)
                {
                    return !x.ServicePackageId.HasValue;
                }

                return x.ServicePackageId.HasValue && x.ServicePackageId.Value != Guid.Empty;
            })
            .WithName(nameof(RegisterIndividualExamCaseCommand.ServicePackageId))
            .WithMessage("Khám theo gói bắt buộc chọn gói khám; khám theo yêu cầu (ON_DEMAND) không gắn gói khám.");

        RuleFor(x => x)
            .Must(x =>
            {
                var purpose = x.PurposeType.Trim().ToUpperInvariant();
                if (purpose != ExamPurposeTypes.OnDemand)
                {
                    return true;
                }

                var specCount = x.ExtraSpecialtyIds?.Count ?? 0;
                var diagCount = x.ExtraDiagnosticServiceIds?.Count ?? 0;
                return specCount + diagCount > 0;
            })
            .WithName(nameof(RegisterIndividualExamCaseCommand.ExtraSpecialtyIds))
            .WithMessage("Khám theo yêu cầu (ON_DEMAND) phải chọn ít nhất 1 chuyên khoa hoặc dịch vụ cận lâm sàng.");

        RuleFor(x => x.SubjectCategory)
            .MaximumLength(80).WithMessage("Phân loại đối tượng không vượt quá 80 ký tự.");

        RuleFor(x => x.PaymentSource)
            .MaximumLength(80).WithMessage("Nguồn chi trả không vượt quá 80 ký tự.");

        RuleFor(x => x.ExamReason)
            .MaximumLength(255).WithMessage("Lý do khám không vượt quá 255 ký tự.");
    }
}
