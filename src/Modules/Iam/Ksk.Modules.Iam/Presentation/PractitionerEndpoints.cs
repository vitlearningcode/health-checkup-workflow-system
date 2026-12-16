using Ksk.Modules.Iam.Application.Practitioners.AssignPractitionerSpecialty;
using Ksk.Modules.Iam.Application.Practitioners.CreatePractitioner;
using Ksk.Modules.Iam.Application.Practitioners.Dtos;
using Ksk.Modules.Iam.Application.Practitioners.ListPractitioners;
using Ksk.Modules.Iam.Application.Practitioners.ListPractitionerSpecialties;
using Ksk.Modules.Iam.Application.Practitioners.RemovePractitionerSpecialty;
using Ksk.Modules.Iam.Application.Practitioners.UpdatePractitioner;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Http;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Ksk.Modules.Iam.Presentation;

public sealed record CreatePractitionerRequest(
    Guid? UserAccountId,
    string PractitionerCode,
    string FullName,
    string ProfessionalTitle,
    string LicenseNumber,
    DateOnly LicenseIssuedDate,
    DateOnly? LicenseExpiryDate,
    bool CanConcludeKsk,
    string? SignatureImageUrl,
    bool IsActive = true);

public sealed record UpdatePractitionerRequest(
    Guid? UserAccountId,
    string PractitionerCode,
    string FullName,
    string ProfessionalTitle,
    string LicenseNumber,
    DateOnly LicenseIssuedDate,
    DateOnly? LicenseExpiryDate,
    bool CanConcludeKsk,
    string? SignatureImageUrl,
    bool IsActive);

public sealed record AssignPractitionerSpecialtyRequest(
    Guid SpecialtyId,
    string AssignmentDecisionNo,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    bool IsActive = true);

internal static class PractitionerEndpoints
{
    public static void MapPractitionerEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/practitioners")
            .WithTags("IAM — Practitioners & Specialty Assignments")
            .RequireAuthorization(policy => policy.RequireRole(KskRoles.Admin));

        group.MapGet("/", async (
            [FromQuery] bool? activeOnly,
            [FromQuery] bool? canConcludeKsk,
            [FromQuery] string? search,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new ListPractitionersQuery(activeOnly, canConcludeKsk, search),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .WithName("ListPractitioners")
        .WithSummary("Danh sách nhân sự hành nghề y tế và phân công chuyên khoa (chỉ ADMIN)")
        .Produces<IReadOnlyList<PractitionerDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPost("/", async (
            [FromBody] CreatePractitionerRequest request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new CreatePractitionerCommand(
                    request.UserAccountId,
                    request.PractitionerCode,
                    request.FullName,
                    request.ProfessionalTitle,
                    request.LicenseNumber,
                    request.LicenseIssuedDate,
                    request.LicenseExpiryDate,
                    request.CanConcludeKsk,
                    request.SignatureImageUrl,
                    request.IsActive),
                cancellationToken);

            return result.ToCreatedHttpResult(p => $"/api/v1/practitioners/{p.Id}", httpContext);
        })
        .WithName("CreatePractitioner")
        .WithSummary("Tạo hồ sơ nhân sự hành nghề GPHN/CCHN (chỉ ADMIN)")
        .Produces<PractitionerDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id:guid}", async (
            Guid id,
            [FromBody] UpdatePractitionerRequest request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new UpdatePractitionerCommand(
                    id,
                    request.UserAccountId,
                    request.PractitionerCode,
                    request.FullName,
                    request.ProfessionalTitle,
                    request.LicenseNumber,
                    request.LicenseIssuedDate,
                    request.LicenseExpiryDate,
                    request.CanConcludeKsk,
                    request.SignatureImageUrl,
                    request.IsActive),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .WithName("UpdatePractitioner")
        .WithSummary("Cập nhật hồ sơ nhân sự hành nghề GPHN/CCHN (chỉ ADMIN)")
        .Produces<PractitionerDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("/{id:guid}/specialties", async (
            Guid id,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new ListPractitionerSpecialtiesQuery(id),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .WithName("ListPractitionerSpecialties")
        .WithSummary("Danh sách văn bản phân công chuyên khoa của nhân sự (chỉ ADMIN)")
        .Produces<IReadOnlyList<PractitionerSpecialtyAssignmentDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{id:guid}/specialties", async (
            Guid id,
            [FromBody] AssignPractitionerSpecialtyRequest request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new AssignPractitionerSpecialtyCommand(
                    id,
                    request.SpecialtyId,
                    request.AssignmentDecisionNo,
                    request.EffectiveFrom,
                    request.EffectiveTo,
                    request.IsActive),
                cancellationToken);

            return result.ToCreatedHttpResult(
                a => $"/api/v1/practitioners/{id}/specialties/{a.Id}",
                httpContext);
        })
        .WithName("AssignPractitionerSpecialty")
        .WithSummary("Thêm văn bản phân công chuyên khoa cho nhân sự (chỉ ADMIN)")
        .Produces<PractitionerSpecialtyAssignmentDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapDelete("/{id:guid}/specialties/{assignmentId:guid}", async (
            Guid id,
            Guid assignmentId,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new RemovePractitionerSpecialtyCommand(id, assignmentId),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .WithName("RemovePractitionerSpecialty")
        .WithSummary("Thu hồi/xóa phân công chuyên khoa của nhân sự (chỉ ADMIN)")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
