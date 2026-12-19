namespace Ksk.Modules.Diagnostics.Domain;

public static class DiagnosticCategories
{
    public const string Hematology = "HEMATOLOGY";
    public const string Biochemistry = "BIOCHEMISTRY";
    public const string Urinalysis = "URINALYSIS";
    public const string Imaging = "IMAGING";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Hematology,
        Biochemistry,
        Urinalysis,
        Imaging
    };
}

public static class DiagnosticResultDataTypes
{
    public const string Numeric = "NUMERIC";
    public const string Text = "TEXT";
    public const string Enum = "ENUM";
    public const string PanelJson = "PANEL_JSON";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Numeric,
        Text,
        Enum,
        PanelJson
    };
}

public static class DiagnosticOrderSources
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

public static class DiagnosticOrderStatuses
{
    public const string Ordered = "ORDERED";
    public const string Resulted = "RESULTED";
    public const string Cancelled = "CANCELLED";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Ordered,
        Resulted,
        Cancelled
    };
}

public static class DiagnosticAbnormalFlags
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
