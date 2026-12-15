namespace Ksk.Modules.Iam.Contracts;

/// <summary>
/// Canonical Layer 1 RBAC roles constrained by <c>iam.user_accounts.ck_users_roles_valid</c>.
/// </summary>
public static class KskRoles
{
    public const string Admin = "ADMIN";
    public const string Receptionist = "RECEPTIONIST";
    public const string Cashier = "CASHIER";
    public const string Nurse = "NURSE";
    public const string SpecialtyDoctor = "SPECIALTY_DOCTOR";
    public const string LabTech = "LAB_TECH";
    public const string DiagnosticDoctor = "DIAGNOSTIC_DOCTOR";
    public const string ConcludingDoctor = "CONCLUDING_DOCTOR";
    public const string ClinicalDirector = "CLINICAL_DIRECTOR";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Admin,
        Receptionist,
        Cashier,
        Nurse,
        SpecialtyDoctor,
        LabTech,
        DiagnosticDoctor,
        ConcludingDoctor,
        ClinicalDirector
    };
}
