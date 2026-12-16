using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Ksk.ExamCases.GetExamCaseById;

public sealed record GetExamCaseByIdQuery(Guid Id) : IRequest<Result<ExamCaseDetailDto>>;
