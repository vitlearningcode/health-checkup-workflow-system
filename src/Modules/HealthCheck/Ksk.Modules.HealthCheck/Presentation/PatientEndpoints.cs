using Ksk.Modules.HealthCheck.Application.Ksk.Conclusions.Dtos;
using Ksk.Modules.HealthCheck.Application.Ksk.Conclusions.PatientHistory;
using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.Modules.HealthCheck.Application.Ksk.Patients.CreatePatient;
using Ksk.Modules.HealthCheck.Application.Ksk.Patients.GetPatientById;
using Ksk.Modules.HealthCheck.Application.Ksk.Patients.ListPatients;
using Ksk.Modules.HealthCheck.Application.Ksk.Patients.UpdatePatient;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Http;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Ksk.Modules.HealthCheck.Presentation;

public sealed record UpsertPatientRequest(
    string CitizenIdType,
    string NationalityCode,
    string CitizenId,
    DateOnly? CitizenIdIssuedDate,
    string? CitizenIdIssuedPlace,
    string FullName,
    DateOnly DateOfBirth,
    string Gender,
    string? Ethnicity,
    string? BloodType,
    string? PhoneNumber,
    string CurrentProvince,
    string CurrentWard,
    string? CurrentStreetAddress,
    string? Occupation,
    string? WorkplaceName,
    string? LatestPortraitUrl)
{
    public UpsertPatientRequest() : this(
        CitizenIdTypes.Cccd,
        "VN",
        string.Empty,
        null,
        null,
        string.Empty,
        default,
        PatientGenders.Male,
        null,
        null,
        null,
        string.Empty,
        string.Empty,
        null,
        null,
        null,
        null)
    {
    }
}

internal static class PatientEndpoints
{
    public static void MapPatientEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/patients")
            .WithTags("KSK — Patients");

        group.MapGet("/", async (
            [FromQuery] string? search,
            [FromQuery] string? citizenId,
            [FromQuery] string? fullName,
            [FromQuery] string? phoneNumber,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new ListPatientsQuery(search, citizenId, fullName, phoneNumber),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(
            KskRoles.Receptionist,
            KskRoles.Admin,
            KskRoles.Cashier,
            KskRoles.Nurse,
            KskRoles.SpecialtyDoctor,
            KskRoles.ConcludingDoctor,
            KskRoles.ClinicalDirector))
        .WithName("ListPatients")
        .WithSummary("Tra cứu danh sách bệnh nhân theo CCCD, họ tên hoặc SĐT")
        .Produces<IReadOnlyList<PatientDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/{id:guid}", async (
            Guid id,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetPatientByIdQuery(id), cancellationToken);
            return result.ToHttpResult(httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(
            KskRoles.Receptionist,
            KskRoles.Admin,
            KskRoles.Cashier,
            KskRoles.Nurse,
            KskRoles.SpecialtyDoctor,
            KskRoles.ConcludingDoctor,
            KskRoles.ClinicalDirector))
        .WithName("GetPatientById")
        .WithSummary("Xem chi tiết hồ sơ bệnh nhân")
        .Produces<PatientDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", async (
            [FromBody] UpsertPatientRequest request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new CreatePatientCommand(
                    request.CitizenIdType,
                    request.NationalityCode,
                    request.CitizenId,
                    request.CitizenIdIssuedDate,
                    request.CitizenIdIssuedPlace,
                    request.FullName,
                    request.DateOfBirth,
                    request.Gender,
                    request.Ethnicity,
                    request.BloodType,
                    request.PhoneNumber,
                    request.CurrentProvince,
                    request.CurrentWard,
                    request.CurrentStreetAddress,
                    request.Occupation,
                    request.WorkplaceName,
                    request.LatestPortraitUrl),
                cancellationToken);

            return result.ToCreatedHttpResult(p => $"/api/v1/patients/{p.Id}", httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(KskRoles.Receptionist, KskRoles.Admin))
        .WithName("CreatePatient")
        .WithSummary("Tạo hồ sơ bệnh nhân mới (RECEPTIONIST / ADMIN)")
        .Produces<PatientDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id:guid}", async (
            Guid id,
            [FromBody] UpsertPatientRequest request,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new UpdatePatientCommand(
                    id,
                    request.CitizenIdType,
                    request.NationalityCode,
                    request.CitizenId,
                    request.CitizenIdIssuedDate,
                    request.CitizenIdIssuedPlace,
                    request.FullName,
                    request.DateOfBirth,
                    request.Gender,
                    request.Ethnicity,
                    request.BloodType,
                    request.PhoneNumber,
                    request.CurrentProvince,
                    request.CurrentWard,
                    request.CurrentStreetAddress,
                    request.Occupation,
                    request.WorkplaceName,
                    request.LatestPortraitUrl),
                cancellationToken);

            return result.ToHttpResult(httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(KskRoles.Receptionist, KskRoles.Admin))
        .WithName("UpdatePatient")
        .WithSummary("Cập nhật thông tin hành chính bệnh nhân (RECEPTIONIST / ADMIN)")
        .Produces<PatientDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("/{patientId:guid}/exam-history", async (
            Guid patientId,
            ISender sender,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetPatientExamHistoryQuery(patientId), cancellationToken);
            return result.ToHttpResult(httpContext);
        })
        .RequireAuthorization(policy => policy.RequireRole(
            KskRoles.Receptionist,
            KskRoles.Admin,
            KskRoles.Nurse,
            KskRoles.SpecialtyDoctor,
            KskRoles.ConcludingDoctor,
            KskRoles.ClinicalDirector))
        .WithName("GetPatientExamHistory")
        .WithSummary("Tra cứu lịch sử khám sức khỏe theo thời gian của bệnh nhân (gồm snapshot hành chính, BMI/HA, các phiên bản kết luận v1..vn và cảnh báo bất thường)")
        .Produces<IReadOnlyList<PatientExamHistoryItemDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
