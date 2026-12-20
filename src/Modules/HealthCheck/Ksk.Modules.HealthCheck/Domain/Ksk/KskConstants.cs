namespace Ksk.Modules.HealthCheck.Domain.Ksk;

public static class CitizenIdTypes
{
    public const string Cccd = "CCCD";
    public const string PersonalId = "PERSONAL_ID";
    public const string Passport = "PASSPORT";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Cccd,
        PersonalId,
        Passport
    };
}

public static class PatientGenders
{
    public const string Male = "MALE";
    public const string Female = "FEMALE";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Male,
        Female
    };
}

public static class BloodTypes
{
    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        "A+", "A-", "B+", "B-", "AB+", "AB-", "O+", "O-", "A", "B", "AB", "O"
    };
}

public static class ExamModes
{
    public const string Individual = "INDIVIDUAL";
    public const string CorporateBatch = "CORPORATE_BATCH";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Individual,
        CorporateBatch
    };
}

public static class ExamCaseStatuses
{
    public const string Registered = "REGISTERED";
    public const string InProgress = "IN_PROGRESS";
    public const string ReadyForConclusion = "READY_FOR_CONCLUSION";
    public const string ConcludedLocked = "CONCLUDED_LOCKED";
    public const string Amended = "AMENDED";
    public const string Cancelled = "CANCELLED";

    public static readonly IReadOnlySet<string> OpenStatuses = new HashSet<string>(StringComparer.Ordinal)
    {
        Registered,
        InProgress,
        ReadyForConclusion
    };

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Registered,
        InProgress,
        ReadyForConclusion,
        ConcludedLocked,
        Amended,
        Cancelled
    };
}

public static class CaseBillingStatuses
{
    public const string Unpaid = "UNPAID";
    public const string Paid = "PAID";
    public const string ContractDebt = "CONTRACT_DEBT";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Unpaid,
        Paid,
        ContractDebt
    };
}

public static class StationOrderSources
{
    public const string PackageMandatory = "PACKAGE_MANDATORY";
    public const string OnDemandSelected = "ON_DEMAND_SELECTED";
    public const string DoctorSupplemental = "DOCTOR_SUPPLEMENTAL";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        PackageMandatory,
        OnDemandSelected,
        DoctorSupplemental
    };
}

public static class StationStatuses
{
    public const string Pending = "PENDING";
    public const string InProgress = "IN_PROGRESS";
    public const string Completed = "COMPLETED";
    public const string Exempted = "EXEMPTED";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Pending,
        InProgress,
        Completed,
        Exempted
    };
}

public static class CorporateContractStatuses
{
    public const string Draft = "DRAFT";
    public const string Active = "ACTIVE";
    public const string Completed = "COMPLETED";
    public const string Cancelled = "CANCELLED";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Draft,
        Active,
        Completed,
        Cancelled
    };
}

public static class BatchImportJobStatuses
{
    public const string Uploaded = "UPLOADED";
    public const string Validated = "VALIDATED";
    public const string PartiallyImported = "PARTIALLY_IMPORTED";
    public const string Completed = "COMPLETED";
    public const string Failed = "FAILED";
    public const string Cancelled = "CANCELLED";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Uploaded,
        Validated,
        PartiallyImported,
        Completed,
        Failed,
        Cancelled
    };
}

public static class BatchImportRowStatuses
{
    public const string Valid = "VALID";
    public const string Invalid = "INVALID";
    public const string Imported = "IMPORTED";
    public const string SkippedDuplicate = "SKIPPED_DUPLICATE";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Valid,
        Invalid,
        Imported,
        SkippedDuplicate
    };
}

public static class ClinicalAbnormalFlags
{
    public const string Normal = "NORMAL";
    public const string Low = "LOW";
    public const string High = "HIGH";
    public const string Abnormal = "ABNORMAL";
    public const string Critical = "CRITICAL";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Normal,
        Low,
        High,
        Abnormal,
        Critical
    };
}
