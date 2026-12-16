using Ksk.Modules.HealthCheck.Application.Corporate.Dtos;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Corporate.CheckIn.GetCheckInQueue;

public sealed record GetCorporateCheckInQueueQuery(
    Guid CorporateContractId,
    string? Search,
    bool? CheckedIn) : IRequest<Result<IReadOnlyList<CorporateCheckInQueueItemDto>>>;

internal sealed class GetCorporateCheckInQueueQueryHandler(
    ICorporateContractRepository contractRepository,
    IExamCaseRepository examCaseRepository)
    : IRequestHandler<GetCorporateCheckInQueueQuery, Result<IReadOnlyList<CorporateCheckInQueueItemDto>>>
{
    public async Task<Result<IReadOnlyList<CorporateCheckInQueueItemDto>>> Handle(
        GetCorporateCheckInQueueQuery request,
        CancellationToken cancellationToken)
    {
        var contract = await contractRepository.GetByIdWithPackagesAsync(
            request.CorporateContractId,
            cancellationToken);

        if (contract is null)
        {
            return Error.NotFound(
                "CorporateContract.NotFound",
                $"Không tìm thấy hợp đồng khám đoàn '{request.CorporateContractId}'.");
        }

        var cases = await examCaseRepository.ListAsync(
            new ExamCaseListFilter(
                ExamMode: ExamModes.CorporateBatch,
                CorporateContractId: contract.Id,
                Search: request.Search),
            cancellationToken);

        var filtered = cases
            .Where(c => c.Status != ExamCaseStatuses.Cancelled)
            .Where(c => request.CheckedIn switch
            {
                true => c.Status != ExamCaseStatuses.Registered,
                false => c.Status == ExamCaseStatuses.Registered,
                null => true
            })
            .OrderBy(c => c.Status == ExamCaseStatuses.Registered ? 0 : 1)
            .ThenBy(c => c.Patient.FullName)
            .Select(c => new CorporateCheckInQueueItemDto(
                c.Id,
                c.CaseCode,
                c.PatientId,
                c.Patient.FullName,
                c.Patient.CitizenId,
                c.Patient.DateOfBirth,
                c.Patient.Gender,
                c.Patient.PhoneNumber,
                c.ServicePackageId,
                c.ServicePackage?.PackageName,
                c.PackagePriceSnapshot,
                c.BillingStatus,
                c.Status,
                c.RegisteredAt,
                c.HistoryDeclaredAt))
            .ToList();

        return Result.Success<IReadOnlyList<CorporateCheckInQueueItemDto>>(filtered);
    }
}
