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
