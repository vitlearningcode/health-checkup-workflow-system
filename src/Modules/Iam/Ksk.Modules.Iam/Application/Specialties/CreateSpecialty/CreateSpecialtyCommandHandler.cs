using Ksk.Modules.Iam.Application.Specialties.Dtos;
using Ksk.Modules.Iam.Domain.Entities;
using Ksk.Modules.Iam.Domain.Repositories;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Iam.Application.Specialties.CreateSpecialty;

internal sealed class CreateSpecialtyCommandHandler(ISpecialtyRepository specialtyRepository)
    : IRequestHandler<CreateSpecialtyCommand, Result<SpecialtyDto>>
{
    public async Task<Result<SpecialtyDto>> Handle(
        CreateSpecialtyCommand request,
        CancellationToken cancellationToken)
    {
        var code = request.Code.Trim().ToUpperInvariant();

        if (await specialtyRepository.ExistsByCodeAsync(code, null, cancellationToken))
        {
            return Error.Conflict(
                "Iam.SpecialtyCodeAlreadyExists",
                $"Mã chuyên khoa '{code}' đã tồn tại.");
        }

        if (!request.IsLeaf && request.ParentSpecialtyId.HasValue)
        {
            return Error.Unprocessable(
                "Iam.ChildSpecialtyMustBeLeaf",
                "Chuyên khoa con bắt buộc phải là chuyên khoa lá (isLeaf = true).");
        }

        if (!request.IsLeaf && request.DefaultPrice > 0m)
        {
            return Error.Unprocessable(
                "Iam.NonLeafSpecialtyCannotHavePrice",
                "Nhóm chuyên khoa cha không thực hiện khám lẻ nên đơn giá mặc định phải bằng 0.");
        }

        if (request.ParentSpecialtyId.HasValue)
        {
            var parent = await specialtyRepository.GetByIdAsync(request.ParentSpecialtyId.Value, cancellationToken);
            if (parent is null)
            {
                return Error.NotFound(
                    "Iam.ParentSpecialtyNotFound",
                    "Không tìm thấy chuyên khoa cha được chỉ định.");
            }

            if (parent.IsLeaf || parent.ParentSpecialtyId.HasValue)
            {
                return Error.Unprocessable(
                    "Iam.InvalidParentSpecialty",
                    $"Chuyên khoa '{parent.Name}' không phải nhóm chuyên khoa cha gốc nên không thể thêm chuyên khoa con.");
            }
        }

        var specialty = new Specialty
        {
            Id = Guid.NewGuid(),
            ParentSpecialtyId = request.ParentSpecialtyId,
            Code = code,
            Name = request.Name.Trim(),
            IsLeaf = request.IsLeaf,
            DefaultPrice = request.DefaultPrice,
            DisplayOrder = request.DisplayOrder,
            IsActive = request.IsActive
        };

        specialtyRepository.Add(specialty);
        await specialtyRepository.SaveChangesAsync(cancellationToken);

        return SpecialtyDto.FromEntity(specialty);
    }
}
