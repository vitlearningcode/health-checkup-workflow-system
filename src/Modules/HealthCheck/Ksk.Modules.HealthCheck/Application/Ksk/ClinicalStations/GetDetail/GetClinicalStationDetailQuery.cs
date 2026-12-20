using Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.Dtos;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.GetDetail;

public sealed record GetClinicalStationDetailQuery(
    Guid ExamCaseId,
    Guid StationId) : IRequest<Result<ClinicalStationDetailDto>>;

internal sealed class GetClinicalStationDetailQueryHandler(
    IClinicalStationRepository stationRepository,
    ISpecialtyLookup specialtyLookup,
    IPractitionerLookup practitionerLookup)
    : IRequestHandler<GetClinicalStationDetailQuery, Result<ClinicalStationDetailDto>>
{
    public async Task<Result<ClinicalStationDetailDto>> Handle(
        GetClinicalStationDetailQuery request,
        CancellationToken cancellationToken)
    {
        var examCase = await stationRepository.GetCaseWithStationsAndObservationsAsync(
            request.ExamCaseId,
            cancellationToken);

        if (examCase is null)
        {
            return Error.NotFound(
                "ExamCase.NotFound",
                $"Không tìm thấy hồ sơ khám '{request.ExamCaseId}'.");
        }

        var station = examCase.Stations.FirstOrDefault(s => s.Id == request.StationId);
        if (station is null)
        {
            return Error.NotFound(
                "ClinicalStation.NotFound",
                $"Không tìm thấy trạm khám '{request.StationId}' thuộc hồ sơ '{examCase.CaseCode}'.");
        }

        var specialty = await specialtyLookup.GetByIdAsync(station.SpecialtyId, cancellationToken);
        var practitioner = station.PractitionerId.HasValue
            ? await practitionerLookup.GetByIdAsync(station.PractitionerId.Value, cancellationToken)
            : null;

        var parameterDefs = await stationRepository.GetTemplateParametersAsync(
            examCase.TemplateVersionId,
            [station.SpecialtyId],
            examCase.Patient.Gender,
            cancellationToken);

        return ClinicalStationMapper.ToDetailDto(examCase, station, specialty, practitioner, parameterDefs);
    }
}
