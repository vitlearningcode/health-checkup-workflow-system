namespace Ksk.Modules.HealthCheck.Domain.Ksk.Entities;

/// <summary>
/// Maps to <c>ksk.patients</c>.
/// </summary>
public sealed class Patient
{
    public Guid Id { get; set; }

    public string CitizenIdType { get; set; } = CitizenIdTypes.Cccd;

    public string NationalityCode { get; set; } = "VN";

    public string CitizenId { get; set; } = string.Empty;

    public DateOnly? CitizenIdIssuedDate { get; set; }

    public string? CitizenIdIssuedPlace { get; set; }

    public string FullName { get; set; } = string.Empty;

    public DateOnly DateOfBirth { get; set; }

    public string Gender { get; set; } = string.Empty;

    public string? Ethnicity { get; set; }

    public string? BloodType { get; set; }

    public string? PhoneNumber { get; set; }

    public string? CurrentProvince { get; set; }

    public string? CurrentWard { get; set; }

    public string? CurrentStreetAddress { get; set; }

    public string? Occupation { get; set; }

    public string? WorkplaceName { get; set; }

    public string? LatestPortraitUrl { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public int CalculateAge(DateOnly asOfDate)
    {
        var age = asOfDate.Year - DateOfBirth.Year;
        if (asOfDate < DateOfBirth.AddYears(age))
        {
            age--;
        }

        return age;
    }
}
