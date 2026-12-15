using Ksk.Modules.Iam.Application.Practitioners.Dtos;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.Modules.Iam.Application.Practitioners.UpdatePractitioner;

public sealed record UpdatePractitionerCommand(
    Guid Id,
    Guid? UserAccountId,
    string PractitionerCode,
    string FullName,
    string ProfessionalTitle,
    string LicenseNumber,
    DateOnly LicenseIssuedDate,
    DateOnly? LicenseExpiryDate,
    bool CanConcludeKsk,
    string? SignatureImageUrl,
    bool IsActive) : IRequest<Result<PractitionerDto>>;
