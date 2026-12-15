namespace Ksk.Modules.HealthCheck.Domain.Catalog;

public static class TemplateStatuses
{
    public const string Draft = "DRAFT";
    public const string Active = "ACTIVE";
    public const string Retired = "RETIRED";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Draft,
        Active,
        Retired
    };
}

public static class ConclusionModes
{
    public const string Classification1To5 = "CLASSIFICATION_1_5";
    public const string DriverFitness = "DRIVER_FITNESS";
    public const string SpecialtyOnly = "SPECIALTY_ONLY";
    public const string PediatricUnder6 = "PEDIATRIC_UNDER_6";
    public const string PsychiatricIcd10 = "PSYCHIATRIC_ICD10";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Classification1To5,
        DriverFitness,
        SpecialtyOnly,
        PediatricUnder6,
        PsychiatricIcd10
    };
}

public static class ClinicalParameterDataTypes
{
    public const string Numeric = "NUMERIC";
    public const string Text = "TEXT";
    public const string Boolean = "BOOLEAN";
    public const string Enum = "ENUM";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Numeric,
        Text,
        Boolean,
        Enum
    };
}

public static class ApplicableGenders
{
    public const string All = "ALL";
    public const string Male = "MALE";
    public const string Female = "FEMALE";

    public static readonly IReadOnlySet<string> AllValues = new HashSet<string>(StringComparer.Ordinal)
    {
        All,
        Male,
        Female
    };
}

public static class ExamPurposeTypes
{
    public const string StudyOrWork = "STUDY_OR_WORK";
    public const string Periodic = "PERIODIC";
    public const string OnDemand = "ON_DEMAND";
    public const string DriverLicense = "DRIVER_LICENSE";
    public const string Psychiatric = "PSYCHIATRIC";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        StudyOrWork,
        Periodic,
        OnDemand,
        DriverLicense,
        Psychiatric
    };
}

public static class ServicePackageItemTypes
{
    public const string ClinicalSpecialty = "CLINICAL_SPECIALTY";
    public const string DiagnosticService = "DIAGNOSTIC_SERVICE";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        ClinicalSpecialty,
        DiagnosticService
    };
}
