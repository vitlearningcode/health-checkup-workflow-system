using FluentValidation;
using Ksk.Modules.HealthCheck.Domain.Ksk;

namespace Ksk.Modules.HealthCheck.Application.Corporate.Contracts.CreateContract;

internal sealed class CreateCorporateContractCommandValidator
    : AbstractValidator<CreateCorporateContractCommand>
{
    public CreateCorporateContractCommandValidator()
    {
        RuleFor(x => x.ContractCode)
            .NotEmpty().WithMessage("Mã hợp đồng không được để trống.")
            .MaximumLength(40).WithMessage("Mã hợp đồng không vượt quá 40 ký tự.");

        RuleFor(x => x.CompanyName)
            .NotEmpty().WithMessage("Tên doanh nghiệp không được để trống.")
            .MaximumLength(250).WithMessage("Tên doanh nghiệp không vượt quá 250 ký tự.");

        RuleFor(x => x.TaxCode)
            .NotEmpty().WithMessage("Mã số thuế không được để trống.")
            .MaximumLength(20).WithMessage("Mã số thuế không vượt quá 20 ký tự.");

        RuleFor(x => x.ContactPerson)
            .NotEmpty().WithMessage("Người liên hệ không được để trống.")
            .MaximumLength(150);

        RuleFor(x => x.ContactPhone)
            .NotEmpty().WithMessage("Số điện thoại liên hệ không được để trống.")
            .MaximumLength(20);

        RuleFor(x => x.DefaultPackageMaleId)
            .NotEmpty().WithMessage("Gói khám mặc định cho nhân sự Nam không được để trống.");

        RuleFor(x => x.DefaultPackageFemaleId)
            .NotEmpty().WithMessage("Gói khám mặc định cho nhân sự Nữ không được để trống.");

        RuleFor(x => x.ExpectedHeadcount)
            .GreaterThan(0).WithMessage("Số lượng nhân sự dự kiến phải lớn hơn 0.");

        RuleFor(x => x)
            .Must(x => x.EndDate >= x.StartDate)
            .WithName(nameof(CreateCorporateContractCommand.EndDate))
            .WithMessage("Ngày kết thúc hợp đồng phải lớn hơn hoặc bằng ngày bắt đầu.");

        RuleFor(x => x.Status)
            .NotEmpty()
            .Must(s => CorporateContractStatuses.All.Contains(s.Trim().ToUpperInvariant()))
            .WithMessage("Trạng thái hợp đồng chỉ chấp nhận DRAFT, ACTIVE, COMPLETED hoặc CANCELLED.");
    }
}
