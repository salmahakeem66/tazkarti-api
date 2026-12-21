namespace Tazkarti.Api.Models;

/// <summary>
/// Demo payment recorded for a booking. Full card numbers and CVVs are never stored;
/// only the last four digits are kept for the receipt.
/// </summary>
public sealed class Payment
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Paid;
    public string? CardLast4 { get; set; }
    public string TransactionReference { get; set; } = string.Empty;
    public DateTimeOffset PaidAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? RefundedAt { get; set; }

    public Booking? Booking { get; set; }
}
