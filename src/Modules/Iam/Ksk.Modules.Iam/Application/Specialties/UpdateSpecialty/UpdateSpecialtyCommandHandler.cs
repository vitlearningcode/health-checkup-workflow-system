using Ksk.Modules.Iam.Application.Specialties.Dtos;
using Ksk.Modules.Iam.Domain.Repositories;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Iam.Application.Specialties.UpdateSpecialty;

internal sealed class UpdateSpecialtyCommandHandler(ISpecialtyRepository specialtyRepository)
    : IRequestHandler<UpdateSpecialtyCommand, Result<SpecialtyDto>>
{
    public async Task<Result<SpecialtyDto>> Handle(
        UpdateSpecialtyCommand request,
        CancellationToken cancellationToken)
    {
        var specialty = await specialtyRepository.GetByIdAsync(request.Id, cancellationToken);
        if (specialty is null)
        {
            return Error.NotFound(
                "Iam.SpecialtyNotFound",
                "Không tìm thấy chuyên khoa.");
        }

        if (request.ParentSpecialtyId.HasValue && request.ParentSpecialtyId.Value == request.Id)
        {
            return Error.Unprocessable(
                "Iam.SpecialtySelfParent",
                "Chuyên khoa không thể nhận chính mình làm chuyên khoa cha.");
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

        var code = request.Code.Trim().ToUpperInvariant();
        if (await specialtyRepository.ExistsByCodeAsync(code, request.Id, cancellationToken))
        {
            return Error.Conflict(
                "Iam.SpecialtyCodeAlreadyExists",
                $"Mã chuyên khoa '{code}' đã tồn tại.");
        }

        if (!specialty.IsLeaf && request.IsLeaf)
        {
            if (await specialtyRepository.HasChildrenAsync(request.Id, cancellationToken))
            {
                return Error.Unprocessable(
                    "Iam.SpecialtyHasChildren",
                    "Không thể chuyển nhóm chuyên khoa cha đang có chuyên khoa con thành chuyên khoa lá.");
            }
        }

        if (request.ParentSpecialtyId.HasValue)
        {
            if (await specialtyRepository.HasChildrenAsync(request.Id, cancellationToken))
            {
                return Error.Unprocessable(
                    "Iam.SpecialtyHasChildren",
                    "Không thể gán nhóm chuyên khoa đang có chuyên khoa con xuống cấp dưới.");
            }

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

        specialty.ParentSpecialtyId = request.ParentSpecialtyId;
        specialty.Code = code;
        specialty.Name = request.Name.Trim();
        specialty.IsLeaf = request.IsLeaf;
        specialty.DefaultPrice = request.DefaultPrice;
        specialty.DisplayOrder = request.DisplayOrder;
        specialty.IsActive = request.IsActive;

        await specialtyRepository.SaveChangesAsync(cancellationToken);

        return SpecialtyDto.FromEntity(specialty);
    }
}
