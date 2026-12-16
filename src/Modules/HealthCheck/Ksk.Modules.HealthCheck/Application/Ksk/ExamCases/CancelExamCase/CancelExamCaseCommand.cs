using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Ksk.ExamCases.CancelExamCase;

public sealed record CancelExamCaseCommand(Guid Id, string CancelReason) : IRequest<Result<ExamCaseDetailDto>>;
