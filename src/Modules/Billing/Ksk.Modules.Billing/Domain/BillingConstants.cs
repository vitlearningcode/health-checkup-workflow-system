namespace Ksk.Modules.Billing.Domain;

public static class PaymentMethods
{
    public const string Cash = "CASH";
    public const string BankTransfer = "BANK_TRANSFER";
    public const string CorporateDebt = "CORPORATE_DEBT";

    public static readonly IReadOnlySet<string> GatekeepingIndividualMethods = new HashSet<string>(StringComparer.Ordinal)
    {
        Cash,
        BankTransfer
    };

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Cash,
        BankTransfer,
        CorporateDebt
    };
}

public static class PaymentStatuses
{
    public const string Confirmed = "CONFIRMED";
    public const string Voided = "VOIDED";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Confirmed,
        Voided
    };
}
