using Ksk.Modules.Iam.Application.Specialties.Dtos;
using Ksk.Modules.Iam.Domain.Repositories;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Iam.Application.Specialties.UpdateSpecialtyPrice;

internal sealed class UpdateSpecialtyPriceCommandHandler(ISpecialtyRepository specialtyRepository)
    : IRequestHandler<UpdateSpecialtyPriceCommand, Result<SpecialtyDto>>
{
    public async Task<Result<SpecialtyDto>> Handle(
        UpdateSpecialtyPriceCommand request,
        CancellationToken cancellationToken)
    {
        var specialty = await specialtyRepository.GetByIdAsync(request.Id, cancellationToken);
        if (specialty is null)
        {
            return Error.NotFound(
                "Iam.SpecialtyNotFound",
                "Không tìm thấy chuyên khoa.");
        }

        if (!specialty.IsLeaf && request.DefaultPrice > 0m)
        {
            return Error.Unprocessable(
                "Iam.NonLeafSpecialtyCannotHavePrice",
                "Nhóm chuyên khoa cha không thực hiện khám lẻ nên đơn giá mặc định phải bằng 0.");
        }

        specialty.DefaultPrice = request.DefaultPrice;
        await specialtyRepository.SaveChangesAsync(cancellationToken);

        return SpecialtyDto.FromEntity(specialty);
    }
}
