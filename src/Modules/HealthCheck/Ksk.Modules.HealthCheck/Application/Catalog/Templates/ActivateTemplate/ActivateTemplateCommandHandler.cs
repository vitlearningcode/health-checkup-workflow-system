using System.Text.Json;
using Ksk.Modules.HealthCheck.Application.Catalog.Templates.Dtos;
using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.HealthCheck.Domain.Catalog.Repositories;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.HealthCheck.Application.Catalog.Templates.ActivateTemplate;

internal sealed class ActivateTemplateCommandHandler(
    IExamTemplateRepository templateRepository,
    ISpecialtyLookup specialtyLookup,
    IAuditLogWriter auditLogWriter)
    : IRequestHandler<ActivateTemplateCommand, Result<ExamTemplateDetailDto>>
{
    public async Task<Result<ExamTemplateDetailDto>> Handle(
        ActivateTemplateCommand request,
        CancellationToken cancellationToken)
    {
        var target = await templateRepository.GetByIdWithParametersAsync(
            request.TemplateId,
            cancellationToken);

        if (target is null)
        {
            return Error.NotFound(
                "Catalog.TemplateNotFound",
                "Không tìm thấy phiên bản biểu mẫu khám sức khỏe.");
        }

        if (target.Status == TemplateStatuses.Active)
        {
            return Error.Conflict(
                "Catalog.TemplateAlreadyActive",
                "Phiên bản biểu mẫu này hiện đã ở trạng thái đang áp dụng (ACTIVE).");
        }

        if (target.Status == TemplateStatuses.Retired)
        {
            return Error.Unprocessable(
                "Catalog.CannotActivateRetiredTemplate",
                "Không thể kích hoạt lại phiên bản biểu mẫu đã ngừng áp dụng (RETIRED). Vui lòng nhân bản sang phiên bản mới.");
        }

        await templateRepository.ExecuteInTransactionAsync(async ct =>
        {
            var previousActive = await templateRepository.GetActiveByFormCodeAsync(target.FormCode, ct);
            var previousStatus = target.Status;

            if (previousActive is not null && previousActive.Id != target.Id)
            {
                previousActive.Status = TemplateStatuses.Retired;
                await templateRepository.SaveChangesAsync(ct);
            }

            target.Status = TemplateStatuses.Active;
            await templateRepository.SaveChangesAsync(ct);

            var beforeSnapshot = JsonSerializer.Serialize(new
            {
                formCode = target.FormCode,
                versionNo = target.VersionNo,
                status = previousStatus,
                previousActiveTemplateId = previousActive?.Id,
                previousActiveVersionNo = previousActive?.VersionNo
            });

            var afterSnapshot = JsonSerializer.Serialize(new
            {
                formCode = target.FormCode,
                versionNo = target.VersionNo,
                status = target.Status,
                retiredTemplateId = previousActive?.Id,
                retiredVersionNo = previousActive?.VersionNo
            });

            await auditLogWriter.WriteAsync(
                new AuditLogEntry(
                    Action: "TEMPLATE_ACTIVATED",
                    EntitySchema: "catalog",
                    EntityName: "exam_template_versions",
                    EntityId: target.Id,
                    Reason: $"Kích hoạt biểu mẫu {target.FormCode} phiên bản v{target.VersionNo}",
                    BeforeSnapshot: beforeSnapshot,
                    AfterSnapshot: afterSnapshot),
                ct);
        }, cancellationToken);

        var specialtyIds = target.Parameters
            .Select(p => p.SpecialtyId)
            .Distinct()
            .ToArray();

        var specialtyMap = await specialtyLookup.GetByIdsAsync(specialtyIds, cancellationToken);

        return ExamTemplateDetailDto.FromEntity(target, specialtyMap);
    }
}
