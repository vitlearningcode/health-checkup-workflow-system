using Ksk.Modules.HealthCheck.Application.Ksk.Vitals.Dtos;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Ksk.Vitals.GetCaseVitalSigns;

public sealed record GetCaseVitalSignsQuery(Guid ExamCaseId) : IRequest<Result<VitalSignsDto>>;

internal sealed class GetCaseVitalSignsQueryHandler(
    IVitalSignsRepository vitalSignsRepository,
    IPractitionerLookup practitionerLookup)
    : IRequestHandler<GetCaseVitalSignsQuery, Result<VitalSignsDto>>
{
    public async Task<Result<VitalSignsDto>> Handle(
        GetCaseVitalSignsQuery request,
        CancellationToken cancellationToken)
    {
        var examCase = await vitalSignsRepository.GetCaseWithVitalsAndStationsAsync(
            request.ExamCaseId,
            cancellationToken);

        if (examCase is null)
        {
            return Error.NotFound(
                "ExamCase.NotFound",
                $"Không tìm thấy hồ sơ khám '{request.ExamCaseId}'.");
        }

        if (examCase.VitalSign is null)
        {
            return Error.NotFound(
                "VitalSigns.NotFound",
                $"Hồ sơ '{examCase.CaseCode}' chưa được đo thể lực và sinh hiệu.");
        }

        var practitioner = await practitionerLookup.GetByIdAsync(examCase.VitalSign.RecordedBy, cancellationToken);
        return VitalSignsMapper.ToDto(examCase.VitalSign, practitioner);
    }
}
