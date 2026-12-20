using FluentValidation;
using Ksk.Modules.HealthCheck.Domain.Ksk;

namespace Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.ExamineStation;

internal sealed class ExamineStationCommandValidator : AbstractValidator<ExamineStationCommand>
{
    public ExamineStationCommandValidator()
    {
        RuleFor(x => x.ExamCaseId)
            .NotEmpty()
            .WithMessage("Mã hồ sơ khám không được để trống.");

        RuleFor(x => x.StationId)
            .NotEmpty()
            .WithMessage("Mã trạm khám không được để trống.");

        RuleFor(x => x.TargetStatus)
            .NotEmpty()
            .Must(s =>
            {
                var n = s.Trim().ToUpperInvariant();
                return n is StationStatuses.InProgress or StationStatuses.Completed;
            })
            .WithMessage("targetStatus chỉ chấp nhận IN_PROGRESS (lưu nháp) hoặc COMPLETED (hoàn tất).");

        RuleFor(x => x.SpecialtyClassification)
            .InclusiveBetween((short)1, (short)5)
            .When(x => x.SpecialtyClassification.HasValue)
            .WithMessage("Phân loại chuyên khoa phải từ Loại I (1) đến Loại V (5).");

        RuleFor(x => x.RowVersion)
            .GreaterThan(0)
            .WithMessage("rowVersion phải lớn hơn 0.");

        RuleFor(x => x.Observations)
            .NotNull()
            .WithMessage("Danh sách chỉ số lâm sàng không được null.");
    }
}
