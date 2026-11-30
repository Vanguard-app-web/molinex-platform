namespace Molinex.Platform.CommercialEngagement.Domain.Model.ValueObjects;

public enum PurchaseState
{
    PendingPayment,
    Paid,
    Active,
    Suspended,
    PaymentFailed,
    Expired
}

public static class PurchaseStateCodes
{
    public static string ToCode(this PurchaseState state) => state switch
    {
        PurchaseState.PendingPayment => "PENDING_PAYMENT",
        PurchaseState.Paid => "PAID",
        PurchaseState.Active => "ACTIVE",
        PurchaseState.Suspended => "SUSPENDED",
        PurchaseState.PaymentFailed => "PAYMENT_FAILED",
        PurchaseState.Expired => "EXPIRED",
        _ => throw new InvalidOperationException("Unknown purchase state.")
    };

    public static PurchaseState FromCode(string code) => code switch
    {
        "PENDING_PAYMENT" => PurchaseState.PendingPayment,
        "PAID" => PurchaseState.Paid,
        "ACTIVE" => PurchaseState.Active,
        "SUSPENDED" => PurchaseState.Suspended,
        "PAYMENT_FAILED" => PurchaseState.PaymentFailed,
        "EXPIRED" => PurchaseState.Expired,
        _ => throw new InvalidOperationException("Unknown purchase state.")
    };
}
