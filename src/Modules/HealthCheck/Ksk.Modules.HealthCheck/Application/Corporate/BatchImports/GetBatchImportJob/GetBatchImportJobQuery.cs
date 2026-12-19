using Ksk.Modules.HealthCheck.Application.Corporate.Dtos;
using Ksk.Modules.HealthCheck.Domain.Ksk.Repositories;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Corporate.BatchImports.GetBatchImportJob;

public sealed record GetBatchImportJobQuery(Guid BatchId) : IRequest<Result<BatchImportJobDto>>;

internal sealed class GetBatchImportJobQueryHandler(IBatchImportRepository batchImportRepository)
    : IRequestHandler<GetBatchImportJobQuery, Result<BatchImportJobDto>>
{
    public async Task<Result<BatchImportJobDto>> Handle(
        GetBatchImportJobQuery request,
        CancellationToken cancellationToken)
    {
        var job = await batchImportRepository.GetByIdWithDetailsAsync(request.BatchId, cancellationToken);
        if (job is null)
        {
            return Error.NotFound(
                "BatchImport.NotFound",
                $"Không tìm thấy lô import Excel '{request.BatchId}'.");
        }

        return CorporateMapper.ToDto(job);
    }
}
