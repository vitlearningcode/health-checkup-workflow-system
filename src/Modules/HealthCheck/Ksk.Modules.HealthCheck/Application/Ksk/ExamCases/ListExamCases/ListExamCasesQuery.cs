using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Ksk.ExamCases.ListExamCases;

public sealed record ListExamCasesQuery(
    string? Status,
    string? ExamMode,
    string? PurposeType,
    string? BillingStatus,
    Guid? CorporateContractId,
    string? Search) : IRequest<Result<IReadOnlyList<ExamCaseListItemDto>>>;
