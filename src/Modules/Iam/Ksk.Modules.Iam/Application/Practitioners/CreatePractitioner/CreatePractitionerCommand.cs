using Ksk.Modules.Iam.Application.Practitioners.Dtos;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Iam.Application.Practitioners.CreatePractitioner;

public sealed record CreatePractitionerCommand(
    Guid? UserAccountId,
    string PractitionerCode,
    string FullName,
    string ProfessionalTitle,
    string LicenseNumber,
    DateOnly LicenseIssuedDate,
    DateOnly? LicenseExpiryDate,
    bool CanConcludeKsk,
    string? SignatureImageUrl,
    bool IsActive = true) : IRequest<Result<PractitionerDto>>;
