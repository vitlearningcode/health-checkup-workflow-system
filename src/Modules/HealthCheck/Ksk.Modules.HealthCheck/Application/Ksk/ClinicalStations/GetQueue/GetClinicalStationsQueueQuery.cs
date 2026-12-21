using Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.Dtos;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.GetQueue;

public sealed record GetClinicalStationsQueueQuery(
    Guid? SpecialtyId = null,
    string? StationStatus = null,
    string? Search = null) : IRequest<Result<IReadOnlyList<ClinicalStationQueueItemDto>>>;

internal sealed class GetClinicalStationsQueueQueryHandler(
    IClinicalStationRepository stationRepository,
    IPractitionerAuthorizer practitionerAuthorizer,
    ISpecialtyLookup specialtyLookup,
    IPractitionerLookup practitionerLookup,
    ICurrentUser currentUser)
    : IRequestHandler<GetClinicalStationsQueueQuery, Result<IReadOnlyList<ClinicalStationQueueItemDto>>>
{
    public async Task<Result<IReadOnlyList<ClinicalStationQueueItemDto>>> Handle(
        GetClinicalStationsQueueQuery request,
        CancellationToken cancellationToken)
    {
        var actorUserId = currentUser.UserId;
        if (!actorUserId.HasValue)
        {
            return Error.Unauthorized("Auth.Unauthorized", "Không xác định được người dùng đang thao tác.");
        }

        IReadOnlyCollection<Guid>? authorizedSpecialtyIds = null;
        if (!currentUser.IsInRole(KskRoles.Admin))
        {
            var authResult = await practitionerAuthorizer.GetAuthorizedLeafSpecialtyIdsAsync(
                actorUserId.Value,
                cancellationToken);

            if (authResult.IsFailure)
            {
                return authResult.Error;
            }

            authorizedSpecialtyIds = authResult.Value;
            if (request.SpecialtyId.HasValue && !authResult.Value.Contains(request.SpecialtyId.Value))
            {
                return Error.Forbidden(
                    "Iam.SpecialtyNotAuthorized",
                    "Bác sĩ hiện tại không được phân công chuyên khoa đã chọn.");
            }
        }

        var stations = await stationRepository.ListQueueStationsAsync(
            authorizedSpecialtyIds,
            request.SpecialtyId,
            request.StationStatus,
            request.Search,
            cancellationToken);

        var specialtyIds = stations.Select(s => s.SpecialtyId).Distinct().ToArray();
        var specialties = await specialtyLookup.GetByIdsAsync(specialtyIds, cancellationToken);

        var practitionerIds = stations
            .Where(s => s.PractitionerId.HasValue)
            .Select(s => s.PractitionerId!.Value)
            .Distinct()
            .ToArray();
        var practitioners = await practitionerLookup.GetByIdsAsync(practitionerIds, cancellationToken);

        var items = stations.Select(s =>
        {
            specialties.TryGetValue(s.SpecialtyId, out var spec);
            PractitionerLookupDto? prac = null;
            if (s.PractitionerId.HasValue)
            {
                practitioners.TryGetValue(s.PractitionerId.Value, out prac);
            }

            return new ClinicalStationQueueItemDto(
                s.Id,
                s.ExamCaseId,
                s.ExamCase.CaseCode,
                s.ExamCase.Status,
                s.ExamCase.PurposeType,
                s.ExamCase.PatientId,
                s.ExamCase.Patient.FullName,
                s.ExamCase.Patient.CitizenId,
                s.ExamCase.Patient.DateOfBirth,
                s.ExamCase.Patient.Gender,
                s.SpecialtyId,
                spec?.Code ?? string.Empty,
                spec?.Name ?? string.Empty,
                spec?.ParentSpecialtyId,
                s.OrderSource,
                s.IsRequired,
                s.AllowExemption,
                s.Status,
                s.SpecialtyClassification,
                s.HasAbnormalFinding,
                s.PractitionerId,
                prac?.FullName,
                s.OrderedAt,
                s.CompletedAt,
                s.RowVersion);
        }).ToList();

        return Result.Success<IReadOnlyList<ClinicalStationQueueItemDto>>(items);
    }
}
