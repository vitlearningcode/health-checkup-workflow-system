using Ksk.Modules.HealthCheck.Application.Ksk.Vitals.Dtos;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Ksk.Vitals.GetVitalsQueue;

public sealed record GetVitalsQueueQuery(
    bool? MeasuredOnly = null,
    bool? PendingOnly = null,
    string? Search = null) : IRequest<Result<IReadOnlyList<VitalSignsQueueItemDto>>>;

internal sealed class GetVitalsQueueQueryHandler(
    IVitalSignsRepository vitalSignsRepository,
    IPractitionerLookup practitionerLookup)
    : IRequestHandler<GetVitalsQueueQuery, Result<IReadOnlyList<VitalSignsQueueItemDto>>>
{
    public async Task<Result<IReadOnlyList<VitalSignsQueueItemDto>>> Handle(
        GetVitalsQueueQuery request,
        CancellationToken cancellationToken)
    {
        if (request.MeasuredOnly == true && request.PendingOnly == true)
        {
            return Error.Validation(
                "VitalSigns.ConflictingFilters",
                "Không thể đồng thời lọc cả measuredOnly=true và pendingOnly=true.");
        }

        var cases = await vitalSignsRepository.ListQueueCasesAsync(
            request.MeasuredOnly,
            request.PendingOnly,
            request.Search,
            cancellationToken);

        var recorderIds = cases
            .Where(c => c.VitalSign is not null)
            .Select(c => c.VitalSign!.RecordedBy)
            .Distinct()
            .ToArray();

        var practitioners = await practitionerLookup.GetByIdsAsync(recorderIds, cancellationToken);

        var items = cases.Select(ec =>
        {
            VitalSignsDto? vitalDto = null;
            if (ec.VitalSign is not null)
            {
                practitioners.TryGetValue(ec.VitalSign.RecordedBy, out var p);
                vitalDto = VitalSignsMapper.ToDto(ec.VitalSign, p);
            }

            return new VitalSignsQueueItemDto(
                ec.Id,
                ec.CaseCode,
                ec.PatientId,
                ec.Patient.FullName,
                ec.Patient.CitizenId,
                ec.Patient.DateOfBirth,
                ec.Patient.Gender,
                ec.PurposeType,
                ec.ServicePackage?.PackageName,
                ec.Status,
                ec.RequiresVitals,
                ec.VitalSign is not null,
                vitalDto,
                ec.RegisteredAt);
        }).ToList();

        return Result.Success<IReadOnlyList<VitalSignsQueueItemDto>>(items);
    }
}
